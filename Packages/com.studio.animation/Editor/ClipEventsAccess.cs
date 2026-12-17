using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>
    /// Reads and writes the animation events of a clip. A clip saved as its own .anim asset keeps its events in the
    /// clip; a clip that comes from a model file (FBX) keeps them in the model's import settings, so they are written
    /// there and the model is reimported.
    /// </summary>
    public static class ClipEventsAccess
    {
        public static List<AnimationClip> FindClips()
        {
            var clips = new List<AnimationClip>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!seen.Add(path))
                {
                    continue;
                }

                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    var clip = asset as AnimationClip;
                    if (clip != null && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    {
                        clips.Add(clip);
                    }
                }
            }

            return clips;
        }

        /// <summary>True when the clip is a part of a model file.</summary>
        public static bool IsImported(AnimationClip clip)
        {
            return AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) is ModelImporter;
        }

        public static List<ClipEventData> Read(AnimationClip clip)
        {
            var result = new List<ClipEventData>();
            foreach (var source in AnimationUtility.GetAnimationEvents(clip))
            {
                result.Add(new ClipEventData
                {
                    Time = source.time,
                    Function = source.functionName ?? string.Empty,
                    StringParameter = source.stringParameter ?? string.Empty,
                    FloatParameter = source.floatParameter,
                    IntParameter = source.intParameter,
                    ObjectParameter = source.objectReferenceParameter,
                    MessageOptions = (int)source.messageOptions
                });
            }

            return result;
        }

        /// <summary>Writes the events. Returns an error message, or null when it worked.</summary>
        public static string Write(AnimationClip clip, IReadOnlyList<ClipEventData> events)
        {
            var converted = Convert(events);
            var path = AssetDatabase.GetAssetPath(clip);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Undo.RecordObject(clip, "Edit animation events");
                AnimationUtility.SetAnimationEvents(clip, converted);
                EditorUtility.SetDirty(clip);
                AssetDatabase.SaveAssetIfDirty(clip);
                return null;
            }

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            for (var i = 0; i < clips.Length; i++)
            {
                if (clips[i].name == clip.name)
                {
                    clips[i].events = converted;
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                    return null;
                }
            }

            return "The model " + path + " has no clip named '" + clip.name + "' in its import settings.";
        }

        private static AnimationEvent[] Convert(IReadOnlyList<ClipEventData> events)
        {
            var result = new AnimationEvent[events.Count];
            for (var i = 0; i < events.Count; i++)
            {
                var item = events[i];
                result[i] = new AnimationEvent
                {
                    time = item.Time,
                    functionName = item.Function ?? string.Empty,
                    stringParameter = item.StringParameter ?? string.Empty,
                    floatParameter = item.FloatParameter,
                    intParameter = item.IntParameter,
                    objectReferenceParameter = item.ObjectParameter,
                    messageOptions = (SendMessageOptions)item.MessageOptions
                };
            }

            return result;
        }
    }
}
