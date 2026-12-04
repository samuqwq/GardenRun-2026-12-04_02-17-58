using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class DefeatScreen : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMPro.TMP_Text _summary;
        [SerializeField] private UnityEngine.UI.Button _retryButton, _menuButton;
        private void OnEnable()
        {
            _game.Changed += Refresh; _retryButton.onClick.AddListener(_game.RestartGame); _menuButton.onClick.AddListener(_game.ReturnToMenu);
        }
        private void Start() { Refresh(); }
        private void OnDisable()
        {
            _game.Changed -= Refresh; _retryButton.onClick.RemoveListener(_game.RestartGame); _menuButton.onClick.RemoveListener(_game.ReturnToMenu);
        }
        private void Refresh()
        {
            bool lost = _game.State == AntJourney.GameState.Lost; _panel.SetActive(lost);
            if (lost) _summary.text = (_game.TimedOut ? "Se agotó el tiempo." : "Se agotaron las vidas.") + "\nTiempo: " + GameTimer.Format(_game.Timer.Elapsed) + "    Migas: " + _game.Crumbs + " / " + _game.TotalCrumbs;
        }
    }
}
