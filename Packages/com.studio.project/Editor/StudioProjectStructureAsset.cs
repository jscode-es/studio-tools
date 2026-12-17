using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>
    /// Optional per-project override of the standard folder structure. When an asset of this type exists in
    /// the project, Project Setup uses it instead of <see cref="ProjectStructureStandard"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "StudioProjectStructure", menuName = "Studio/Project Structure")]
    public sealed class StudioProjectStructureAsset : ScriptableObject
    {
        [Tooltip("Folders relative to Assets, one per entry, for example _Project/Art/Textures. Parent folders are implied.")]
        [SerializeField]
        private List<string> _folders = new List<string>();

        public IReadOnlyList<string> Folders => _folders;

        public void SetFolders(IEnumerable<string> folders)
        {
            _folders = new List<string>(folders);
        }

        private void Reset()
        {
            _folders = new List<string>(ProjectStructureStandard.LeafFolders);
        }
    }
}
