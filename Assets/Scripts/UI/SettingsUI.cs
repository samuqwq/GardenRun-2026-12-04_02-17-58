using UnityEngine;

namespace AntJourney.Settings
{
    public sealed class SettingsUI : MonoBehaviour
    {
        [Header("Servicios")]
        [SerializeField] private AudioSettingsManager _audioSettings;
        [SerializeField] private CameraSettingsManager _cameraSettings;
        [SerializeField, Tooltip("Sólo se asigna cuando los ajustes se abren desde pausa.")] private AntJourney.ES2.GameManager _game;
        [Header("Panel y navegación")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private GameObject _returnPanel;
        [SerializeField] private UnityEngine.UI.Button _openButton, _saveButton, _backButton, _resetButton;
        [Header("Controles")]
        [SerializeField] private UnityEngine.UI.Slider _musicSlider, _sfxSlider;
        [SerializeField] private TMPro.TMP_Text _musicPercentage, _sfxPercentage, _status;
        [SerializeField] private UnityEngine.UI.Toggle _firstPerson, _thirdPerson;
        [Header("Sonido existente de botones")]
        [SerializeField] private AudioSource _uiAudio;
        [SerializeField] private AudioClip _buttonClip;
        public bool IsOpen => _panel.activeSelf;
        public AudioSettingsManager AudioSettings => _audioSettings;
        public CameraSettingsManager CameraSettings => _cameraSettings;
        private void OnEnable()
        {
            _openButton.onClick.AddListener(Open); _saveButton.onClick.AddListener(Save); _backButton.onClick.AddListener(Close); _resetButton.onClick.AddListener(ResetDefaults);
            _musicSlider.onValueChanged.AddListener(MusicChanged); _sfxSlider.onValueChanged.AddListener(SfxChanged);
            _firstPerson.onValueChanged.AddListener(FirstPersonChanged); _thirdPerson.onValueChanged.AddListener(ThirdPersonChanged);
            _audioSettings.Changed += Refresh; _cameraSettings.Changed += PerspectiveChanged;
            if (_game != null) { _game.SettingsPauseInputHandler = HandlePauseInput; _game.Restarted += OnRestart; }
        }
        private void Start() { _panel.SetActive(false); Refresh(); }
        private void OnDisable()
        {
            _openButton.onClick.RemoveListener(Open); _saveButton.onClick.RemoveListener(Save); _backButton.onClick.RemoveListener(Close); _resetButton.onClick.RemoveListener(ResetDefaults);
            _musicSlider.onValueChanged.RemoveListener(MusicChanged); _sfxSlider.onValueChanged.RemoveListener(SfxChanged);
            _firstPerson.onValueChanged.RemoveListener(FirstPersonChanged); _thirdPerson.onValueChanged.RemoveListener(ThirdPersonChanged);
            _audioSettings.Changed -= Refresh; _cameraSettings.Changed -= PerspectiveChanged;
            if (_game != null) { _game.SettingsPauseInputHandler = null; _game.Restarted -= OnRestart; }
        }
        private void PlayClick() { _uiAudio.PlayOneShot(_buttonClip); }
        public void Open()
        {
            if (_game != null && !_game.IsPaused) return;
            _returnPanel.SetActive(false); _panel.SetActive(true); _status.text = "Los cambios se aplican sin reiniciar la partida."; Refresh(); PlayClick();
        }
        public void Close()
        {
            SaveValues(); _panel.SetActive(false);
            _returnPanel.SetActive(_game == null || _game.IsPaused);
            PlayClick();
        }
        private bool HandlePauseInput()
        {
            if (!IsOpen) return false;
            Close(); return true; // ESC vuelve al menú de pausa, no reanuda la partida.
        }
        private void OnRestart() { if (IsOpen) { _panel.SetActive(false); _returnPanel.SetActive(false); } }
        private void SaveValues() { _audioSettings.Save(); _cameraSettings.Save(); }
        public void Save() { SaveValues(); _status.text = "AJUSTES GUARDADOS"; PlayClick(); }
        public void ResetDefaults()
        {
            _audioSettings.ResetDefaults(); _cameraSettings.ResetDefault(); SaveValues(); Refresh(); _status.text = "Audio 100% · Cámara en tercera persona"; PlayClick();
        }
        private void MusicChanged(float percent) { _audioSettings.SetMusicVolume(percent / 100f); }
        private void SfxChanged(float percent) { _audioSettings.SetSfxVolume(percent / 100f); }
        private void FirstPersonChanged(bool selected) { if (selected) _cameraSettings.Select(CameraPerspective.FirstPerson); }
        private void ThirdPersonChanged(bool selected) { if (selected) _cameraSettings.Select(CameraPerspective.ThirdPerson); }
        private void PerspectiveChanged(CameraPerspective perspective) { Refresh(); }
        private void Refresh()
        {
            float music = _audioSettings.MusicVolume * 100f, sfx = _audioSettings.SfxVolume * 100f;
            _musicSlider.SetValueWithoutNotify(music); _sfxSlider.SetValueWithoutNotify(sfx);
            _musicPercentage.text = Mathf.RoundToInt(music) + "%"; _sfxPercentage.text = Mathf.RoundToInt(sfx) + "%";
            _firstPerson.SetIsOnWithoutNotify(_cameraSettings.Selected == CameraPerspective.FirstPerson);
            _thirdPerson.SetIsOnWithoutNotify(_cameraSettings.Selected == CameraPerspective.ThirdPerson);
        }
    }
}
