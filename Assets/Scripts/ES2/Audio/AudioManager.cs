using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private AudioSource _musicSource, _effectsSource;
        [SerializeField] private AudioClip _music;
        [SerializeField] private AudioClip[] _clips;
        [SerializeField] private AudioClip _footstep;
        private float _stepDistance;
        private void OnEnable() { _game.SoundRequested += Play; _game.Restarted += RestartMusic; _game.Changed += RefreshMusic; }
        private void OnDisable() { _game.SoundRequested -= Play; _game.Restarted -= RestartMusic; _game.Changed -= RefreshMusic; }
        private void RestartMusic()
        {
            _effectsSource.Stop(); _stepDistance = 0f;
            _musicSource.clip = _music; _musicSource.loop = true; _musicSource.Play();
        }
        private void RefreshMusic()
        {
            if (_game.State != AntJourney.GameState.Playing) _musicSource.Stop();
            else if (_game.IsPaused) _musicSource.Pause();
            else _musicSource.UnPause();
        }
        private void Play(SoundCue cue)
        {
            int index = (int)cue;
            if (index < _clips.Length && _clips[index] != null) _effectsSource.PlayOneShot(_clips[index]);
        }
        private void Update()
        {
            if (!_game.IsPlaying || !_game.Player.Grounded || _game.Player.Speed < .2f) return;
            _stepDistance += _game.Player.Speed * Time.deltaTime;
            if (_stepDistance >= .8f) { _stepDistance = 0f; _effectsSource.PlayOneShot(_footstep, .15f); }
        }
    }
}
