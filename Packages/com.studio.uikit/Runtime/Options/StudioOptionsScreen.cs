using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// Connects an options screen to <see cref="StudioOptions"/> by element name. Every control is optional: the ones
    /// the UXML does not have are skipped, and the language menu hides itself when the game has no language system.
    /// Changes apply at once and are saved when the screen closes.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/UI/Options Screen")]
    public sealed class StudioOptionsScreen : MonoBehaviour
    {
        public const string MasterVolumeName = "master-volume";
        public const string MusicVolumeName = "music-volume";
        public const string SfxVolumeName = "sfx-volume";
        public const string SensitivityName = "sensitivity";
        public const string FullscreenName = "fullscreen";
        public const string VsyncName = "vsync";
        public const string SubtitlesName = "subtitles";
        public const string InvertYName = "invert-y";
        public const string ResolutionName = "resolution";
        public const string QualityName = "quality";
        public const string LanguageName = "language";
        public const string ResetName = "reset";

        private readonly List<Action> _unbinders = new List<Action>();
        private readonly List<Action> _refreshers = new List<Action>();
        private VisualElement _root;

        /// <summary>Shows the saved values in every control again.</summary>
        public void Refresh()
        {
            for (var i = 0; i < _refreshers.Count; i++)
            {
                _refreshers[i]();
            }
        }

        private void OnEnable()
        {
            var document = GetComponent<UIDocument>();
            _root = document.rootVisualElement;
            if (_root == null)
            {
                return;
            }

            BindSlider(MasterVolumeName, data => data.masterVolume, (data, value) => data.masterVolume = value);
            BindSlider(MusicVolumeName, data => data.musicVolume, (data, value) => data.musicVolume = value);
            BindSlider(SfxVolumeName, data => data.sfxVolume, (data, value) => data.sfxVolume = value);
            BindSlider(SensitivityName, data => data.sensitivity, (data, value) => data.sensitivity = value);

            BindToggle(FullscreenName, data => data.fullscreen, (data, value) => data.fullscreen = value);
            BindToggle(VsyncName, data => data.vsync, (data, value) => data.vsync = value);
            BindToggle(SubtitlesName, data => data.subtitles, (data, value) => data.subtitles = value);
            BindToggle(InvertYName, data => data.invertY, (data, value) => data.invertY = value);

            BindResolution();
            BindQuality();
            BindLanguage();
            BindReset();

            StudioOptions.Changed += OnOptionsChanged;
        }

        private void OnDisable()
        {
            StudioOptions.Changed -= OnOptionsChanged;

            foreach (var unbind in _unbinders)
            {
                unbind();
            }

            _unbinders.Clear();
            _refreshers.Clear();
            StudioOptions.Flush();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                StudioOptions.Flush();
            }
        }

        private void OnOptionsChanged(StudioOptionsData data)
        {
            Refresh();
        }

        private void BindSlider(string elementName, Func<StudioOptionsData, float> read, Action<StudioOptionsData, float> write)
        {
            var slider = _root.Q<Slider>(elementName);
            if (slider == null)
            {
                return;
            }

            EventCallback<ChangeEvent<float>> callback = evt => StudioOptions.Update(data => write(data, evt.newValue));
            slider.RegisterValueChangedCallback(callback);
            _unbinders.Add(() => slider.UnregisterValueChangedCallback(callback));
            _refreshers.Add(() => slider.SetValueWithoutNotify(read(StudioOptions.Data)));
            slider.SetValueWithoutNotify(read(StudioOptions.Data));
        }

        private void BindToggle(string elementName, Func<StudioOptionsData, bool> read, Action<StudioOptionsData, bool> write)
        {
            var toggle = _root.Q<Toggle>(elementName);
            if (toggle == null)
            {
                return;
            }

            EventCallback<ChangeEvent<bool>> callback = evt => StudioOptions.Update(data => write(data, evt.newValue));
            toggle.RegisterValueChangedCallback(callback);
            _unbinders.Add(() => toggle.UnregisterValueChangedCallback(callback));
            _refreshers.Add(() => toggle.SetValueWithoutNotify(read(StudioOptions.Data)));
            toggle.SetValueWithoutNotify(read(StudioOptions.Data));
        }

        private void BindResolution()
        {
            var dropdown = _root.Q<DropdownField>(ResolutionName);
            if (dropdown == null)
            {
                return;
            }

            var reported = new List<ScreenSize>();
            foreach (var resolution in Screen.resolutions)
            {
                reported.Add(new ScreenSize(resolution.width, resolution.height));
            }

            var sizes = ResolutionList.Build(reported, new ScreenSize(Screen.width, Screen.height));
            var labels = new List<string>(sizes.Count);
            foreach (var size in sizes)
            {
                labels.Add(size.Label);
            }

            dropdown.choices = labels;

            EventCallback<ChangeEvent<string>> callback = evt =>
            {
                var index = labels.IndexOf(evt.newValue);
                if (index < 0)
                {
                    return;
                }

                var chosen = sizes[index];
                StudioOptions.Update(data =>
                {
                    data.width = chosen.Width;
                    data.height = chosen.Height;
                });
            };

            dropdown.RegisterValueChangedCallback(callback);
            _unbinders.Add(() => dropdown.UnregisterValueChangedCallback(callback));

            Action show = () =>
            {
                var data = StudioOptions.Data;
                var current = data.width > 0 ? new ScreenSize(data.width, data.height) : new ScreenSize(Screen.width, Screen.height);
                var index = ResolutionList.IndexOf(sizes, current);
                if (index >= 0)
                {
                    dropdown.SetValueWithoutNotify(labels[index]);
                }
            };

            _refreshers.Add(show);
            show();
        }

        private void BindQuality()
        {
            var dropdown = _root.Q<DropdownField>(QualityName);
            if (dropdown == null)
            {
                return;
            }

            var labels = new List<string>(QualitySettings.names);
            dropdown.choices = labels;

            EventCallback<ChangeEvent<string>> callback = evt =>
            {
                var index = labels.IndexOf(evt.newValue);
                if (index >= 0)
                {
                    StudioOptions.Update(data => data.qualityLevel = index);
                }
            };

            dropdown.RegisterValueChangedCallback(callback);
            _unbinders.Add(() => dropdown.UnregisterValueChangedCallback(callback));

            Action show = () =>
            {
                var level = StudioOptions.Data.qualityLevel;
                if (level < 0 || level >= labels.Count)
                {
                    level = QualitySettings.GetQualityLevel();
                }

                if (level >= 0 && level < labels.Count)
                {
                    dropdown.SetValueWithoutNotify(labels[level]);
                }
            };

            _refreshers.Add(show);
            show();
        }

        private void BindLanguage()
        {
            var dropdown = _root.Q<DropdownField>(LanguageName);
            if (dropdown == null)
            {
                return;
            }

            var source = StudioOptions.LanguageSource;
            var languages = source != null ? source.GetLanguages() : null;
            if (languages == null || languages.Count == 0)
            {
                dropdown.style.display = DisplayStyle.None;
                return;
            }

            var labels = new List<string>(languages.Count);
            for (var i = 0; i < languages.Count; i++)
            {
                labels.Add(languages[i].Name);
            }

            dropdown.choices = labels;

            EventCallback<ChangeEvent<string>> callback = evt =>
            {
                var index = labels.IndexOf(evt.newValue);
                if (index >= 0)
                {
                    var code = languages[index].Code;
                    StudioOptions.Update(data => data.language = code);
                }
            };

            dropdown.RegisterValueChangedCallback(callback);
            _unbinders.Add(() => dropdown.UnregisterValueChangedCallback(callback));

            Action show = () =>
            {
                var code = StudioOptions.Data.language;
                if (string.IsNullOrEmpty(code) && source != null)
                {
                    code = source.CurrentLanguage;
                }

                for (var i = 0; i < languages.Count; i++)
                {
                    if (languages[i].Code == code)
                    {
                        dropdown.SetValueWithoutNotify(labels[i]);
                        return;
                    }
                }
            };

            _refreshers.Add(show);
            show();
        }

        private void BindReset()
        {
            var button = _root.Q<Button>(ResetName);
            if (button == null)
            {
                return;
            }

            Action callback = StudioOptions.ResetToDefaults;
            button.clicked += callback;
            _unbinders.Add(() => button.clicked -= callback);
        }
    }
}
