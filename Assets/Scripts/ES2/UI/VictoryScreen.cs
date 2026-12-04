using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class VictoryScreen : MonoBehaviour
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
            bool won = _game.State == AntJourney.GameState.Won;
            _panel.SetActive(won);
            if (won) _summary.text = "Tiempo: " + GameTimer.Format(_game.Timer.Elapsed) + "    Mejor: " + GameTimer.Format(_game.Scores.Best) + "\nMigas: " + _game.Crumbs + " / " + _game.TotalCrumbs + (_game.Scores.NewRecord ? "\n¡NUEVO RÉCORD PERSONAL!" : "");
        }
    }
}
