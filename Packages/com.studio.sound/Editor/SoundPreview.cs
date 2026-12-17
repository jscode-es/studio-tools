using Studio.Runtime.Sound;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>
    /// Plays Sound Events inside the Editor without entering Play Mode, using one hidden audio source.
    /// It applies the same random volume, pitch and variation rules as the game, but ignores the bus volume.
    /// </summary>
    internal static class SoundPreview
    {
        private static GameObject s_host;
        private static AudioSource s_source;
        private static SoundEvent s_event;
        private static int s_remaining;
        private static int s_lastClip = -1;

        static SoundPreview()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
            EditorApplication.playModeStateChanged += _ => Stop();
        }

        internal static bool IsPlaying => s_source != null && (s_source.isPlaying || s_remaining > 0);

        /// <summary>Plays the event <paramref name="times"/> times in a row, each with its own random variation.</summary>
        internal static void Play(SoundEvent soundEvent, int times = 1)
        {
            Stop();

            if (soundEvent == null || !soundEvent.HasClips)
            {
                return;
            }

            EnsureSource();
            s_event = soundEvent;
            s_remaining = Mathf.Max(1, times);
            s_lastClip = -1;
            PlayNext();

            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        internal static void Stop()
        {
            EditorApplication.update -= Tick;
            s_remaining = 0;
            s_event = null;

            if (s_source != null)
            {
                s_source.Stop();
                s_source.clip = null;
            }
        }

        private static void Tick()
        {
            if (s_source == null || s_event == null)
            {
                Stop();
                return;
            }

            if (s_source.isPlaying)
            {
                return;
            }

            if (s_remaining > 0)
            {
                PlayNext();
            }
            else
            {
                Stop();
            }
        }

        private static void PlayNext()
        {
            var clip = s_event.PickClip(ref s_lastClip, Random.value);
            s_remaining--;

            if (clip == null)
            {
                s_remaining = 0;
                return;
            }

            s_source.clip = clip;
            s_source.volume = s_event.PickVolume(Random.value);
            s_source.pitch = s_event.PickPitch(Random.value);
            s_source.loop = s_event.Loop && s_remaining == 0;
            s_source.spatialBlend = 0f;
            s_source.Play();
        }

        private static void EnsureSource()
        {
            if (s_source != null)
            {
                return;
            }

            s_host = EditorUtility.CreateGameObjectWithHideFlags("Studio Sound Preview", HideFlags.HideAndDontSave, typeof(AudioSource));
            s_source = s_host.GetComponent<AudioSource>();
            s_source.playOnAwake = false;
        }

        private static void Dispose()
        {
            Stop();
            if (s_host != null)
            {
                Object.DestroyImmediate(s_host);
            }

            s_host = null;
            s_source = null;
        }
    }
}
