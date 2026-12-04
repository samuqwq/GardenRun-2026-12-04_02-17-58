using System;
using UnityEngine;

namespace AntJourney
{
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Referencias de escena")]
        [SerializeField] private AntMovement _player;
        [SerializeField] private Transform _spawnPoint;
        [SerializeField] private CameraFollow _camera;
        [SerializeField] private GameObject[] _collectibles;
        [SerializeField] private MovingPlatform[] _platforms;
        [Header("Reglas")]
        [SerializeField] private int _startingLives = 3;
        [SerializeField] private float _respawnProtection = 1f;
        private UnityEngine.InputSystem.InputAction _restartAction;
        private float _protectedUntil;
        private bool _damagePending, _winPending, _restartPending;
        public int Lives { get; private set; }
        public int Crumbs { get; private set; }
        public int TotalCrumbs => _collectibles.Length;
        public GameState State { get; private set; } = GameState.Playing;
        public AntMovement Player => _player;
        public event Action Changed;
        public event Action Collected;
        public event Action Damaged;
        public event Action Restarted;

        private void Awake()
        {
            _restartAction = new UnityEngine.InputSystem.InputAction("Restart", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/r");
            _restartAction.performed += OnRestartInput;
        }
        private void OnEnable() { _restartAction.Enable(); _player.Fell += RequestDamage; }
        private void OnDisable() { _restartAction.Disable(); _player.Fell -= RequestDamage; }
        private void OnDestroy() { _restartAction.Dispose(); }
        private void Start() { RestartGame(); }
        private void OnRestartInput(UnityEngine.InputSystem.InputAction.CallbackContext context) { _restartPending = true; }
        public void RequestDamage()
        {
            if (State == GameState.Playing && Time.time >= _protectedUntil) _damagePending = true;
        }
        public void RequestWin()
        {
            if (State == GameState.Playing) _winPending = true;
        }
        private void LateUpdate()
        {
            // Los callbacks de física sólo solicitan cambios; nunca teletransportar dentro de Move.
            if (_restartPending) { RestartGame(); return; }
            if (_damagePending && State == GameState.Playing)
            {
                _damagePending = false;
                _winPending = false;
                Lives--;
                Damaged?.Invoke();
                if (Lives <= 0) Finish(GameState.Lost);
                else
                {
                    _protectedUntil = Time.time + _respawnProtection;
                    _player.Teleport(_spawnPoint.position, _spawnPoint.rotation);
                    _camera.Snap();
                    Changed?.Invoke();
                }
            }
            if (_winPending && State == GameState.Playing) { _winPending = false; Finish(GameState.Won); }
        }
        public bool Collect(GameObject collectible)
        {
            if (State != GameState.Playing || !collectible.activeSelf) return false;
            collectible.SetActive(false);
            Crumbs++;
            Collected?.Invoke();
            Changed?.Invoke();
            return true;
        }
        private void Finish(GameState state)
        {
            State = state;
            _player.SetControl(false);
            foreach (var platform in _platforms) platform.Running = false;
            Changed?.Invoke();
        }
        public void RestartGame()
        {
            _restartPending = _damagePending = _winPending = false;
            State = GameState.Playing;
            Lives = _startingLives;
            Crumbs = 0;
            foreach (var collectible in _collectibles) collectible.SetActive(true);
            foreach (var platform in _platforms) platform.ResetPlatform();
            _player.Teleport(_spawnPoint.position, _spawnPoint.rotation);
            _player.SetControl(true);
            _camera.Snap();
            _protectedUntil = Time.time + _respawnProtection;
            Restarted?.Invoke();
            Changed?.Invoke();
        }
    }
}
