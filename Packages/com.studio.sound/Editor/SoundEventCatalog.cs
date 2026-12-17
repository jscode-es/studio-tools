using System;
using System.Collections.Generic;
using Studio.Runtime.Sound;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>Finds the Sound Events of the project and describes them for the validator.</summary>
    internal static class SoundEventCatalog
    {
        /// <summary>Every Sound Event in the project, ordered by path.</summary>
        internal static List<SoundEvent> FindAll()
        {
            var found = new List<KeyValuePair<string, SoundEvent>>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(SoundEvent)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<SoundEvent>(path);
                if (asset != null)
                {
                    found.Add(new KeyValuePair<string, SoundEvent>(path, asset));
                }
            }

            found.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));

            var events = new List<SoundEvent>(found.Count);
            foreach (var pair in found)
            {
                events.Add(pair.Value);
            }

            return events;
        }

        internal static SoundEventInfo Describe(SoundEvent soundEvent)
        {
            var info = new SoundEventInfo(soundEvent.name, AssetDatabase.GetAssetPath(soundEvent), soundEvent.Bus);

            foreach (var clip in soundEvent.Clips)
            {
                if (clip == null)
                {
                    info.EmptySlots++;
                    continue;
                }

                info.Clips.Add(DescribeClip(clip));
            }

            return info;
        }

        internal static List<SoundEventInfo> DescribeAll(IEnumerable<SoundEvent> events)
        {
            var infos = new List<SoundEventInfo>();
            foreach (var soundEvent in events)
            {
                infos.Add(Describe(soundEvent));
            }

            return infos;
        }

        private static SoundClipInfo DescribeClip(AudioClip clip)
        {
            var path = AssetDatabase.GetAssetPath(clip);
            var importer = string.IsNullOrEmpty(path) ? null : AssetImporter.GetAtPath(path) as AudioImporter;

            if (importer == null)
            {
                // Not an importable audio file (for example a clip inside another asset): it cannot be fixed.
                return new SoundClipInfo(clip.name, null, clip.channels, clip.length, ToSoundLoadType(clip.loadType), false);
            }

            return new SoundClipInfo(
                clip.name,
                path,
                clip.channels,
                clip.length,
                ToSoundLoadType(importer.defaultSampleSettings.loadType),
                importer.forceToMono);
        }

        private static SoundLoadType ToSoundLoadType(AudioClipLoadType loadType)
        {
            switch (loadType)
            {
                case AudioClipLoadType.Streaming:
                    return SoundLoadType.Streaming;
                case AudioClipLoadType.CompressedInMemory:
                    return SoundLoadType.CompressedInMemory;
                default:
                    return SoundLoadType.DecompressOnLoad;
            }
        }
    }

    /// <summary>Changes the import settings of a clip. This is the only place that writes to importers.</summary>
    internal sealed class UnitySoundFixOperations : ISoundFixOperations
    {
        public bool Apply(string clipPath, SoundFixKind kind, out string error)
        {
            error = null;

            var importer = AssetImporter.GetAtPath(clipPath) as AudioImporter;
            if (importer == null)
            {
                error = "It is not an audio file that can be reimported.";
                return false;
            }

            try
            {
                switch (kind)
                {
                    case SoundFixKind.ForceToMono:
                        importer.forceToMono = true;
                        break;
                    case SoundFixKind.SetStreaming:
                        SetLoadType(importer, AudioClipLoadType.Streaming);
                        break;
                    case SoundFixKind.SetCompressedInMemory:
                        SetLoadType(importer, AudioClipLoadType.CompressedInMemory);
                        break;
                    default:
                        error = "There is nothing to apply.";
                        return false;
                }

                importer.SaveAndReimport();
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static void SetLoadType(AudioImporter importer, AudioClipLoadType loadType)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = loadType;
            importer.defaultSampleSettings = settings;
        }
    }
}
