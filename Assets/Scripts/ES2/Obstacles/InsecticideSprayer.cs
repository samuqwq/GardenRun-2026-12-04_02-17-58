using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class InsecticideSprayer : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private Transform _hand;
        [SerializeField] private GameObject _cloud;
        [SerializeField] private GameObject _hazardZone;
        [SerializeField] private AudioSource _sprayAudio;
        [SerializeField] private Renderer _indicator;
        [SerializeField] private float _sprayDuration = 3f;
        [SerializeField] private float _restDuration = 5f;
        [SerializeField] private float _betweenCycles = 0f;
        private float _elapsed;
        private Quaternion _restRotation;
        private MaterialPropertyBlock _block;
        public bool Spraying { get; private set; }
        private void Awake() { _restRotation = _hand.localRotation; _block = new MaterialPropertyBlock(); }
        private void OnEnable() { _game.Restarted += ResetCycle; }
        private void OnDisable() { _game.Restarted -= ResetCycle; _sprayAudio.Stop(); }
        private void Update()
        {
            if (_game.IsPaused) { _sprayAudio.Pause(); return; }
            if (!_game.IsPlaying) { if (Spraying) SetSpray(false); return; }
            if (Spraying && !_sprayAudio.isPlaying) _sprayAudio.UnPause();
            _elapsed += Time.deltaTime;
            float duration = Spraying ? _sprayDuration : _restDuration + _betweenCycles;
            if (_elapsed >= Mathf.Max(.1f, duration)) { _elapsed = 0f; SetSpray(!Spraying); }
            Quaternion target = _restRotation * Quaternion.Euler(Spraying ? -12f : 0f, 0f, Spraying ? Mathf.Sin(Time.time * 8f) * 2f : 0f);
            _hand.localRotation = Quaternion.Slerp(_hand.localRotation, target, Time.deltaTime * 6f);
            if (Spraying) _cloud.transform.localScale = Vector3.one * (1f + .07f * Mathf.Sin(Time.time * 5f));
        }
        private void SetSpray(bool active)
        {
            Spraying = active; _cloud.SetActive(active); _hazardZone.SetActive(active);
            if (active) _sprayAudio.Play(); else _sprayAudio.Stop();
            _block.SetColor("_BaseColor", active ? new Color(1f,.2f,.1f) : new Color(.15f,.9f,.3f));
            _indicator.SetPropertyBlock(_block);
        }
        public void ResetCycle() { _elapsed = 0f; SetSpray(false); _hand.localRotation = _restRotation; }
    }
}
