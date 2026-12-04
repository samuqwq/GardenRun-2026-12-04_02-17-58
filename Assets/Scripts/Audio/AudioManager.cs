using UnityEngine;

namespace AntJourney
{
    public sealed class AudioManager : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private GameManager _game;
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _effectsSource;
        [Header("Clips")]
        [SerializeField] private AudioClip _music;
        [SerializeField] private AudioClip _collect;
        [SerializeField] private AudioClip _victory;
        [SerializeField] private AudioClip _defeat;
        [SerializeField] private AudioClip _jump;
        [SerializeField] private AudioClip _damage;
        private GameState _lastState = GameState.Playing;
        private void OnEnable()
        {
            _game.Collected += PlayCollect;
            _game.Damaged += PlayDamage;
            _game.Restarted += StartMusic;
            _game.Changed += StateChanged;
            _game.Player.Jumped += PlayJump;
        }
        private void OnDisable()
        {
            _game.Collected -= PlayCollect;
            _game.Damaged -= PlayDamage;
            _game.Restarted -= StartMusic;
            _game.Changed -= StateChanged;
            _game.Player.Jumped -= PlayJump;
        }
        private void StartMusic()
        {
            _lastState = GameState.Playing;
            _effectsSource.Stop();
            _musicSource.clip = _music;
            _musicSource.loop = true;
            _musicSource.Play();
        }
        private void PlayCollect() { Play(_collect); }
        private void PlayDamage() { if (_game.Lives > 0) Play(_damage); }
        private void PlayJump() { Play(_jump); }
        private void Play(AudioClip clip) { if (clip != null) _effectsSource.PlayOneShot(clip); }
        private void StateChanged()
        {
            if (_game.State == _lastState) return;
            _lastState = _game.State;
            if (_lastState == GameState.Playing) return;
            _musicSource.Stop();
            Play(_lastState == GameState.Won ? _victory : _defeat);
        }
    }
}
