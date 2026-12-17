using System;
using Studio.Runtime.Save;
using UnityEngine;

namespace Studio.Runtime.Localization
{
    /// <summary>The language as it is saved.</summary>
    [Serializable]
    public sealed class LanguageSaveData
    {
        public string Code = string.Empty;
    }

    /// <summary>
    /// Saves the chosen language with the Studio Save System, so loading a save brings back the language it was made
    /// in. It only exists when the Save System (com.studio.save) is installed. Put it next to a Saveable, for example
    /// on the object that holds the settings. Without it the language is still remembered between sessions.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Saveable))]
    [AddComponentMenu("Studio/Localization/Language Save State")]
    public sealed class LanguageSaveState : SaveableState<LanguageSaveData>
    {
        protected override LanguageSaveData Capture()
        {
            return new LanguageSaveData { Code = LanguageSelector.Current };
        }

        protected override void Restore(LanguageSaveData state)
        {
            if (!string.IsNullOrEmpty(state.Code))
            {
                LanguageSelector.TrySet(state.Code);
            }
        }
    }
}
