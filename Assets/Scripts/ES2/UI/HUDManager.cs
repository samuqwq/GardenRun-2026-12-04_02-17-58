using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class HUDManager : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private UnityEngine.UI.Image[] _lifeIcons;
        [SerializeField] private TMPro.TMP_Text _timerText;
        [SerializeField] private TMPro.TMP_Text _crumbsText;
        [SerializeField] private TMPro.TMP_Text _checkpointText;
        [SerializeField] private UnityEngine.UI.Image _damageFlash;
        private int _previousLives = 3, _previousCrumbs, _previousCheckpoint;
        private float _flash, _punch;
        private void OnEnable() { _game.Changed += Refresh; }
        private void Start() { Refresh(); }
        private void OnDisable() { _game.Changed -= Refresh; }
        private void Refresh()
        {
            if (_game.Lives < _previousLives) _flash = .4f;
            if (_game.Crumbs != _previousCrumbs) _punch = .22f;
            for (int i = 0; i < _lifeIcons.Length; i++) _lifeIcons[i].color = i < _game.Lives ? new Color(.75f,.25f,.12f) : new Color(.45f,.4f,.35f,.25f);
            _crumbsText.text = "MIGAS\n" + _game.Crumbs + " / " + _game.TotalCrumbs;
            _checkpointText.text = "CHECKPOINT " + _game.Checkpoints.CurrentIndex + " / 4";
            if (_game.Checkpoints.CurrentIndex > _previousCheckpoint) _checkpointText.text += "  ¡ACTIVADO!";
            _previousLives = _game.Lives; _previousCrumbs = _game.Crumbs; _previousCheckpoint = _game.Checkpoints.CurrentIndex;
        }
        private void Update()
        {
            _timerText.text = "TIEMPO " + GameTimer.Format(_game.Timer.Elapsed) + "\nLÍMITE " + GameTimer.Format(_game.Timer.Remaining);
            _flash = Mathf.Max(0f, _flash - Time.unscaledDeltaTime);
            _punch = Mathf.Max(0f, _punch - Time.unscaledDeltaTime);
            _damageFlash.color = new Color(.9f,.08f,.04f,_flash * .55f);
            _crumbsText.transform.localScale = Vector3.one * (1f + Mathf.Sin(_punch / .22f * Mathf.PI) * .1f);
        }
    }
}
