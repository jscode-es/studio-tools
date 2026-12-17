using System;
using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Studio.Editor.Modules.Help
{
    /// <summary>
    /// Opens every tool that declares a screenshot in its <c>Documentation~/screenshots.json</c> and saves a
    /// picture of its window into the package. It reads the pixels from the screen, so the window must be
    /// visible while it is captured and nothing may be placed over it. The pictures are saved as PNG files.
    /// </summary>
    public static class DocumentationCapture
    {
        private const int WaitFrames = 8;
        private const int OpenFrames = 3;

        private sealed class Job
        {
            public DocPackage Package;
            public DocScreenshotEntry Entry;
        }

        private static readonly Queue<Job> s_jobs = new Queue<Job>();
        private static readonly List<string> s_failures = new List<string>();

        private static Job s_current;
        private static EditorWindow s_window;
        private static List<EditorWindow> s_windowsBefore;
        private static int s_frames;
        private static int s_done;
        private static int s_total;
        private static bool s_running;

        public static bool IsRunning => s_running;

        /// <summary>Raised when the state changes, with a short sentence for the status line.</summary>
        public static event Action<string> StatusChanged;

        /// <summary>Raised when every capture has been tried. The text lists what failed, if anything.</summary>
        public static event Action<string> Finished;

        /// <summary>How many screenshots the packages declare.</summary>
        public static int CountDeclared(DocIndex index)
        {
            var count = 0;
            foreach (var package in index.Packages)
            {
                count += package.Screenshots.Count;
            }

            return count;
        }

        public static void Start(DocIndex index)
        {
            if (s_running)
            {
                return;
            }

            s_jobs.Clear();
            s_failures.Clear();
            foreach (var package in index.Packages)
            {
                foreach (var entry in package.Screenshots)
                {
                    s_jobs.Enqueue(new Job { Package = package, Entry = entry });
                }
            }

            s_total = s_jobs.Count;
            s_done = 0;
            if (s_total == 0)
            {
                Finished?.Invoke("No package declares screenshots.");
                return;
            }

            s_running = true;
            s_current = null;
            EditorApplication.update += Tick;
        }

        public static void Cancel()
        {
            Stop("Capture cancelled.");
        }

        private static void Tick()
        {
            if (s_current == null)
            {
                if (s_jobs.Count == 0)
                {
                    Stop(null);
                    return;
                }

                BeginJob(s_jobs.Dequeue());
                return;
            }

            s_frames++;
            if (s_window == null)
            {
                if (s_frames < OpenFrames)
                {
                    return;
                }

                s_window = EditorWindow.focusedWindow;
                if (s_window == null)
                {
                    Fail("the window did not open");
                    return;
                }

                ResizeForCapture(s_window, s_current.Entry);
                s_frames = 0;
                return;
            }

            s_window.Repaint();
            if (s_frames < WaitFrames)
            {
                return;
            }

            Save();
        }

        private static void BeginJob(Job job)
        {
            s_current = job;
            s_window = null;
            s_frames = 0;
            s_windowsBefore = new List<EditorWindow>(Resources.FindObjectsOfTypeAll<EditorWindow>());
            StatusChanged?.Invoke($"Capturing {s_done + 1} of {s_total}: {job.Package.Label}");

            if (!EditorApplication.ExecuteMenuItem(job.Entry.menu))
            {
                Fail($"no menu item '{job.Entry.menu}'");
            }
        }

        private static void ResizeForCapture(EditorWindow window, DocScreenshotEntry entry)
        {
            var position = window.position;
            window.position = new Rect(position.x, position.y, entry.width, entry.height);
        }

        private static void Save()
        {
            var job = s_current;
            try
            {
                var rect = s_window.position;
                var scale = EditorGUIUtility.pixelsPerPoint;
                var width = Mathf.RoundToInt(rect.width * scale);
                var height = Mathf.RoundToInt(rect.height * scale);
                var pixels = InternalEditorUtility.ReadScreenPixel(new Vector2(rect.x * scale, rect.y * scale), width, height);

                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.SetPixels(pixels);
                texture.Apply();
                var bytes = texture.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(texture);

                var path = Path.GetFullPath(Path.Combine(job.Package.Source.RootPath, job.Entry.image));
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? job.Package.Source.RootPath);
                File.WriteAllBytes(path, bytes);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Fail(exception.Message);
                return;
            }

            CloseWindowIfOpenedHere();
            s_done++;
            s_current = null;
        }

        private static void Fail(string reason)
        {
            s_failures.Add($"{s_current.Package.Label} ({s_current.Entry.image}): {reason}");
            CloseWindowIfOpenedHere();
            s_done++;
            s_current = null;
        }

        private static void CloseWindowIfOpenedHere()
        {
            if (s_window != null && s_windowsBefore != null && !s_windowsBefore.Contains(s_window))
            {
                s_window.Close();
            }

            s_window = null;
        }

        private static void Stop(string message)
        {
            EditorApplication.update -= Tick;
            CloseWindowIfOpenedHere();
            s_running = false;
            s_current = null;
            s_jobs.Clear();

            var summary = message ?? $"Captured {s_done - s_failures.Count} of {s_total} screenshots.";
            if (s_failures.Count > 0)
            {
                summary += "\nNot captured:\n- " + string.Join("\n- ", s_failures);
            }

            Finished?.Invoke(summary);
        }
    }
}
