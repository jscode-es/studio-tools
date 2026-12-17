using UnityEngine;

namespace Studio.Runtime.Save
{
    /// <summary>Counts the play time and runs the autosave timer. Created by <see cref="StudioSave"/>; there is nothing to set up.</summary>
    internal sealed class SaveRunner : MonoBehaviour
    {
        private float _nextAutosave;
        private bool _scheduled;

        private void Update()
        {
            if (StudioSave.CountPlayTime)
            {
                StudioSave.PlayTimeSeconds += Time.unscaledDeltaTime;
            }

            var settings = StudioSave.Settings;
            if (settings == null || !settings.Autosave)
            {
                _scheduled = false;
                return;
            }

            if (!_scheduled)
            {
                _scheduled = true;
                _nextAutosave = Time.unscaledTime + settings.AutosaveIntervalSeconds;
                return;
            }

            if (Time.unscaledTime >= _nextAutosave)
            {
                _nextAutosave = Time.unscaledTime + settings.AutosaveIntervalSeconds;
                StudioSave.Autosave();
            }
        }
    }
}
