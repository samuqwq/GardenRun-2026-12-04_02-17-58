using UnityEngine;

namespace AntJourney
{
    public sealed class HUDManager : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private TMPro.TMP_Text _livesText;
        [SerializeField] private TMPro.TMP_Text _crumbsText;
        [SerializeField] private GameObject _resultPanel;
        [SerializeField] private TMPro.TMP_Text _resultTitle;
        [SerializeField] private TMPro.TMP_Text _resultSummary;
        [SerializeField] private UnityEngine.UI.Button _restartButton;
        private void OnEnable()
        {
            _game.Changed += Refresh;
            _restartButton.onClick.AddListener(_game.RestartGame);
        }
        private void Start() { Refresh(); }
        private void OnDisable()
        {
            _game.Changed -= Refresh;
            _restartButton.onClick.RemoveListener(_game.RestartGame);
        }
        private void Refresh()
        {
            _livesText.text = $"VIDAS  {_game.Lives} / 3";
            _crumbsText.text = $"MIGAS  {_game.Crumbs} / {_game.TotalCrumbs}";
            bool finished = _game.State != GameState.Playing;
            _resultPanel.SetActive(finished);
            if (!finished) return;
            _resultTitle.text = _game.State == GameState.Won ? "¡Llegaste al azúcar!" : "¡La hormiga no logró llegar!";
            _resultSummary.text = $"Migas recolectadas: {_game.Crumbs} / {_game.TotalCrumbs}\nPulsa R o utiliza el botón para volver a jugar.";
        }
    }
}
