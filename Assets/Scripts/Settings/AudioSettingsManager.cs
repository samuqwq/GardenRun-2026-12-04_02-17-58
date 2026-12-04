using System;
using UnityEngine;

namespace AntJourney.Settings
{
    [DefaultExecutionOrder(-1000)]
    public sealed class AudioSettingsManager : MonoBehaviour
    {
        public const string MusicKey = "AntJourney.Settings.MusicVolume";
        public const string SfxKey = "AntJourney.Settings.SfxVolume";
        [SerializeField] private UnityEngine.Audio.AudioMixer _mixer;
        [SerializeField] private string _musicParameter = "MusicVolume";
        [SerializeField] private string _sfxParameter = "SFXVolume";
        private float _musicVolume = 1f, _sfxVolume = 1f;
        private bool _loaded;
        public event Action Changed;
        public float MusicVolume { get { LoadOnce(); return _musicVolume; } }
        public float SfxVolume { get { LoadOnce(); return _sfxVolume; } }
        public UnityEngine.Audio.AudioMixer Mixer => _mixer;
        private void Awake() { LoadOnce(); }
        // AudioMixer.SetFloat se aplica en Start, no durante Awake.
        private void Start() { Apply(); }
        private void OnApplicationQuit() { Save(); }
        private void OnDestroy() { if (_loaded) Save(); }
        private static float ValidVolume(float value) { return float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp01(value); }
        private void LoadOnce()
        {
            if (_loaded) return;
            _loaded = true;
            _musicVolume = ValidVolume(PlayerPrefs.GetFloat(MusicKey, 1f));
            _sfxVolume = ValidVolume(PlayerPrefs.GetFloat(SfxKey, 1f));
        }
        public static float ToDecibels(float volume) { return volume <= 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(volume)); }
        private void Apply()
        {
            if (!_mixer.SetFloat(_musicParameter, ToDecibels(_musicVolume))) Debug.LogError("Falta el parámetro MusicVolume del mixer.", this);
            if (!_mixer.SetFloat(_sfxParameter, ToDecibels(_sfxVolume))) Debug.LogError("Falta el parámetro SFXVolume del mixer.", this);
        }
        public void SetMusicVolume(float value)
        {
            LoadOnce(); _musicVolume = ValidVolume(value);
            PlayerPrefs.SetFloat(MusicKey, _musicVolume); Apply(); Changed?.Invoke();
        }
        public void SetSfxVolume(float value)
        {
            LoadOnce(); _sfxVolume = ValidVolume(value);
            PlayerPrefs.SetFloat(SfxKey, _sfxVolume); Apply(); Changed?.Invoke();
        }
        public void ResetDefaults() { SetMusicVolume(1f); SetSfxVolume(1f); }
        public void Save()
        {
            LoadOnce(); PlayerPrefs.SetFloat(MusicKey, _musicVolume); PlayerPrefs.SetFloat(SfxKey, _sfxVolume); PlayerPrefs.Save();
        }
    }
}
