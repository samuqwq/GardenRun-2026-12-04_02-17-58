using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private GameObject _panel;
        [SerializeField] private UnityEngine.UI.Button _continueButton, _restartButton, _menuButton;
        private void OnEnable()
        {
            _game.Changed += Refresh;
            _continueButton.onClick.AddListener(_game.TogglePause);
            _restartButton.onClick.AddListener(_game.RestartGame);
            _menuButton.onClick.AddListener(_game.ReturnToMenu);
        }
        private void Start() { Refresh(); }
        private void OnDisable()
        {
            _game.Changed -= Refresh;
            _continueButton.onClick.RemoveListener(_game.TogglePause);
            _restartButton.onClick.RemoveListener(_game.RestartGame);
            _menuButton.onClick.RemoveListener(_game.ReturnToMenu);
        }
        private void Refresh() { _panel.SetActive(_game.IsPaused); }
    }
}
