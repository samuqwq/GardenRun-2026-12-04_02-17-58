using System;
using UnityEngine;
namespace AntJourney.ES2
{
    public enum SoundCue { Collect, Damage, Jump, Land, Checkpoint, Victory, Defeat, Button }
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Referencias obligatorias del nivel")]
        [SerializeField] private AntJourney.AntMovement _player;
        [SerializeField] private AntAnimationController _animation;
        [SerializeField] private AntJourney.CameraFollow _camera;
        [SerializeField] private Transform _goal;
        [SerializeField] private GameTimer _timer;
        [SerializeField] private LivesManager _lives;
        [SerializeField] private CheckpointManager _checkpoints;
        [SerializeField] private ScoreManager _scores;
        [SerializeField] private GameObject[] _collectibles;
        [SerializeField] private AntJourney.MovingPlatform[] _platforms;
        private UnityEngine.InputSystem.InputAction _pauseAction, _restartAction;
        private bool _damagePending, _fallPending, _winPending, _timeoutPending, _restartPending;
        public AntJourney.GameState State { get; private set; } = AntJourney.GameState.Playing;
        public bool IsPaused { get; private set; }
        public bool IsPlaying => State == AntJourney.GameState.Playing && !IsPaused;
        public int Lives => _lives.Lives;
        public int Crumbs { get; private set; }
        public int TotalCrumbs => _collectibles.Length;
        public AntJourney.AntMovement Player => _player;
        public GameTimer Timer => _timer;
        public ScoreManager Scores => _scores;
        public CheckpointManager Checkpoints => _checkpoints;
        public bool Invulnerable => _lives.Invulnerable;
        public bool TimedOut { get; private set; }
        public event Action Changed;
        public event Action Restarted;
        public event Action<SoundCue> SoundRequested;
        public Func<bool> SettingsPauseInputHandler { get; set; }
        private void Awake()
        {
            _pauseAction = new UnityEngine.InputSystem.InputAction("Pause", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/escape");
            _restartAction = new UnityEngine.InputSystem.InputAction("Restart", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/r");
            _pauseAction.performed += OnPause;
            _restartAction.performed += OnRestart;
        }
        private void OnEnable()
        {
            _pauseAction.Enable(); _restartAction.Enable();
            _player.Fell += OnFall; _player.Jumped += OnJump; _player.Landed += OnLand; _timer.Expired += OnTimeout;
        }
        private void OnDisable()
        {
            _pauseAction.Disable(); _restartAction.Disable();
            _player.Fell -= OnFall; _player.Jumped -= OnJump; _player.Landed -= OnLand; _timer.Expired -= OnTimeout;
        }
        private void OnDestroy() { _pauseAction.Dispose(); _restartAction.Dispose(); Time.timeScale = 1f; }
        private void Start() { RestartGame(); }
        private void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (SettingsPauseInputHandler != null && SettingsPauseInputHandler()) return;
            TogglePause();
        }
        private void OnRestart(UnityEngine.InputSystem.InputAction.CallbackContext context) { _restartPending = true; }
        private void OnFall() { if (IsPlaying) _fallPending = true; }
        private void OnJump() { SoundRequested?.Invoke(SoundCue.Jump); }
        private void OnLand() { if (IsPlaying) SoundRequested?.Invoke(SoundCue.Land); }
        private void OnTimeout() { _timeoutPending = true; }
        public void RequestDamage() { if (IsPlaying && !_lives.Invulnerable) _damagePending = true; }
        public void RequestWin() { if (IsPlaying) _winPending = true; }
        private void LateUpdate()
        {
            if (_restartPending) { RestartGame(); return; }
            if (!IsPlaying) return;
            if (_timeoutPending) { TimedOut = true; Finish(AntJourney.GameState.Lost); return; }
            if (_damagePending || _fallPending)
            {
                bool damaged = _lives.TryDamage(_fallPending);
                _damagePending = _fallPending = false;
                if (damaged)
                {
                    _winPending = false;
                    SoundRequested?.Invoke(SoundCue.Damage);
                    if (Lives == 0) { Finish(AntJourney.GameState.Lost); return; }
                    _player.Teleport(_checkpoints.Position, _checkpoints.Rotation);
                    _animation.ResetAnimation();
                    _camera.Snap();
                    Changed?.Invoke();
                }
            }
            if (_winPending) { _winPending = false; Finish(AntJourney.GameState.Won); }
        }
        public bool Collect(GameObject crumb)
        {
            if (!IsPlaying || !crumb.activeSelf) return false;
            crumb.SetActive(false); Crumbs++; SoundRequested?.Invoke(SoundCue.Collect); Changed?.Invoke(); return true;
        }
        public bool ActivateCheckpoint(int index)
        {
            if (!IsPlaying || !_checkpoints.Activate(index)) return false;
            SoundRequested?.Invoke(SoundCue.Checkpoint); Changed?.Invoke(); return true;
        }
        private void Finish(AntJourney.GameState state)
        {
            State = state; _timer.Running = false; _player.SetControl(false);
            foreach (var p in _platforms) p.Running = false;
            if (state == AntJourney.GameState.Won)
            {
                _player.FaceTarget(_goal.position); _animation.Celebrate(); _scores.RecordVictory(_timer.Elapsed);
                SoundRequested?.Invoke(SoundCue.Victory);
            }
            else SoundRequested?.Invoke(SoundCue.Defeat);
            Changed?.Invoke();
        }
        public void TogglePause()
        {
            if (State != AntJourney.GameState.Playing) return;
            IsPaused = !IsPaused; Time.timeScale = IsPaused ? 0f : 1f;
            _timer.Running = !IsPaused; _player.SetControl(!IsPaused);
            SoundRequested?.Invoke(SoundCue.Button); Changed?.Invoke();
        }
        public void RestartGame()
        {
            Time.timeScale = 1f; IsPaused = false; State = AntJourney.GameState.Playing;
            _damagePending = _fallPending = _winPending = _timeoutPending = _restartPending = TimedOut = false;
            Crumbs = 0; _lives.ResetLives(); _checkpoints.ResetCheckpoints(); _scores.BeginAttempt();
            foreach (var c in _collectibles) c.SetActive(true);
            foreach (var p in _platforms) p.ResetPlatform();
            _player.Teleport(_checkpoints.Position, _checkpoints.Rotation); _player.SetControl(true);
            _animation.ResetAnimation(); _camera.Snap(); _timer.Begin(); Restarted?.Invoke(); Changed?.Invoke();
        }
        public void ReturnToMenu() { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); }
    }
}
