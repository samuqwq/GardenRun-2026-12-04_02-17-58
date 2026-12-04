using System;
using UnityEngine;

namespace AntJourney.Settings
{
    public enum CameraPerspective { FirstPerson = 0, ThirdPerson = 1 }

    [DefaultExecutionOrder(-1000)]
    public sealed class CameraSettingsManager : MonoBehaviour
    {
        public const string PreferenceKey = "AntJourney.Settings.CameraPerspective";
        private CameraPerspective _selected = CameraPerspective.ThirdPerson;
        private bool _loaded;
        public event Action<CameraPerspective> Changed;
        public CameraPerspective Selected { get { LoadOnce(); return _selected; } }
        private void Awake() { LoadOnce(); }
        private void LoadOnce()
        {
            if (_loaded) return;
            _loaded = true;
            int value = PlayerPrefs.GetInt(PreferenceKey, (int)CameraPerspective.ThirdPerson);
            _selected = value == 0 ? CameraPerspective.FirstPerson : CameraPerspective.ThirdPerson;
        }
        public void Select(CameraPerspective perspective)
        {
            LoadOnce(); _selected = perspective == CameraPerspective.FirstPerson ? CameraPerspective.FirstPerson : CameraPerspective.ThirdPerson;
            PlayerPrefs.SetInt(PreferenceKey, (int)_selected); Changed?.Invoke(_selected);
        }
        public void ResetDefault() { Select(CameraPerspective.ThirdPerson); }
        public void Save() { LoadOnce(); PlayerPrefs.SetInt(PreferenceKey, (int)_selected); PlayerPrefs.Save(); }
        private void OnApplicationQuit() { Save(); }
        private void OnDestroy() { if (_loaded) Save(); }
    }
}
