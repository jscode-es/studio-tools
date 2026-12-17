using System.Collections.Generic;
using System.IO;
using Studio.Runtime.Sound;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>Creates Sound Events from the audio clips selected in the Project window.</summary>
    internal static class SoundEventFactory
    {
        /// <summary>
        /// Groups the selected clips by name (<c>footstep_01</c>, <c>footstep_02</c> become one event) and creates one Sound Event per group
        /// next to its clips. It only creates new assets; nothing existing is changed.
        /// </summary>
        /// <returns>The events created, or an empty list when no audio clip is selected.</returns>
        internal static List<SoundEvent> CreateFromSelection()
        {
            var created = new List<SoundEvent>();
            var clips = Selection.GetFiltered<AudioClip>(SelectionMode.Assets);
            if (clips.Length == 0)
            {
                return created;
            }

            // Variations only belong together when they are in the same folder.
            var byFolder = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in clips)
            {
                var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(clip)).Replace('\\', '/');
                if (!byFolder.TryGetValue(folder, out var list))
                {
                    list = new List<AudioClip>();
                    byFolder[folder] = list;
                }

                list.Add(clip);
            }

            foreach (var pair in byFolder)
            {
                var names = new List<string>();
                foreach (var clip in pair.Value)
                {
                    names.Add(clip.name);
                }

                foreach (var group in SoundNaming.Group(names))
                {
                    var members = new List<AudioClip>();
                    foreach (var clip in pair.Value)
                    {
                        if (group.Value.Contains(clip.name))
                        {
                            members.Add(clip);
                        }
                    }

                    created.Add(Create(pair.Key, group.Key, members));
                }
            }

            AssetDatabase.SaveAssets();
            return created;
        }

        private static SoundEvent Create(string folder, string groupName, List<AudioClip> clips)
        {
            clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            var bus = SoundNaming.GuessBus(AssetDatabase.GetAssetPath(clips[0]));
            var asset = ScriptableObject.CreateInstance<SoundEvent>();

            var path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{SoundNaming.EventAssetName(groupName)}.asset");
            AssetDatabase.CreateAsset(asset, path);

            var serialized = new SerializedObject(asset);
            var list = serialized.FindProperty("_clips");
            list.arraySize = clips.Count;
            for (var i = 0; i < clips.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }

            serialized.FindProperty("_bus").enumValueIndex = (int)bus;
            serialized.FindProperty("_loop").boolValue = SoundNaming.LoopsByDefault(bus);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
