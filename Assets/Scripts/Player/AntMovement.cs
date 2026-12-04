using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AntJourney
{
    [RequireComponent(typeof(CharacterController), typeof(AntJump))]
    public sealed class AntMovement : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Transform _visual;
        [SerializeField] private AntJourney.Settings.CameraController _viewController;
        [Header("Movimiento")]
        [SerializeField] private float _walkSpeed = 4f;
        [SerializeField] private float _runSpeed = 6f;
        [SerializeField] private float _acceleration = 18f;
        [SerializeField] private float _turnSpeed = 12f;
        [SerializeField] private float _fallHeight = -7f;
        [SerializeField] private LayerMask _groundMask = 1;
        [SerializeField, Range(0f, 1f)] private float _airControl = .45f;
        private CharacterController _controller;
        private AntJump _jump;
        private UnityEngine.InputSystem.InputAction _moveAction, _jumpAction, _runAction;
        private Vector2 _input;
        private Vector3 _velocity;
        private bool _jumpRequested, _running, _controlEnabled = true, _fallReported;
        private Transform _support;
        private Vector3 _supportPosition;
        public event Action Jumped;
        public event Action Fell;
        public event Action Landed;
        public event Action<bool> ControlChanged;
        public bool Grounded { get; private set; }
        public bool ControlEnabled => _controlEnabled;
        public float Speed { get; private set; }
        public float VerticalSpeed => _jump.VerticalSpeed;
        public bool Running => _running;

        public void FaceTarget(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;
            if (_visual != null && direction.sqrMagnitude > .01f) _visual.rotation = Quaternion.LookRotation(direction);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _jump = GetComponent<AntJump>();
            _moveAction = new UnityEngine.InputSystem.InputAction("Move", UnityEngine.InputSystem.InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _jumpAction = new UnityEngine.InputSystem.InputAction("Jump", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/space");
            _runAction = new UnityEngine.InputSystem.InputAction("Run", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/leftShift");
            _moveAction.performed += ReadMovement;
            _moveAction.canceled += ReadMovement;
            _jumpAction.performed += RequestJump;
            _runAction.performed += ReadRun;
            _runAction.canceled += ReadRun;
        }
        private void OnEnable() { _moveAction.Enable(); _jumpAction.Enable(); _runAction.Enable(); }
        private void OnDisable() { _moveAction.Disable(); _jumpAction.Disable(); _runAction.Disable(); }
        private void OnDestroy() { _moveAction.Dispose(); _jumpAction.Dispose(); _runAction.Dispose(); }
        private void ReadMovement(UnityEngine.InputSystem.InputAction.CallbackContext context) { _input = context.ReadValue<Vector2>(); }
        private void RequestJump(UnityEngine.InputSystem.InputAction.CallbackContext context) { if (_controlEnabled) _jumpRequested = true; }
        private void ReadRun(UnityEngine.InputSystem.InputAction.CallbackContext context) { _running = context.ReadValueAsButton(); }

        private void Update()
        {
            if (!_controlEnabled || Time.deltaTime <= 0f) { Speed = 0f; return; }
            bool wasGrounded = Grounded;
            // Aplicar primero el desplazamiento del suelo: no se emparenta el jugador.
            if (_support != null && _jump.VerticalSpeed <= 0f)
                _controller.Move(_support.position - _supportPosition);
            bool hitGround = Physics.SphereCast(transform.position + Vector3.up * .3f, .24f, Vector3.down, out RaycastHit hit, .15f, _groundMask, QueryTriggerInteraction.Ignore);
            Grounded = (_controller.isGrounded || hitGround) && _jump.VerticalSpeed <= 0f;
            if (Grounded && !wasGrounded) Landed?.Invoke();
            _support = Grounded && hitGround ? hit.collider.transform : null;
            if (_support != null) _supportPosition = _support.position;
            bool jumped = _jump.Step(Grounded, _jumpRequested, Time.deltaTime);
            _jumpRequested = false;
            if (jumped) { _support = null; Grounded = false; Jumped?.Invoke(); }
            Vector3 direction = _viewController != null
                ? Vector3.ClampMagnitude(_viewController.PlanarRight * _input.x + _viewController.PlanarForward * _input.y, 1f)
                : Vector3.ClampMagnitude(new Vector3(_input.x, 0f, _input.y), 1f);
            _velocity = Vector3.MoveTowards(_velocity, direction * (_running ? _runSpeed : _walkSpeed), _acceleration * (Grounded ? 1f : _airControl) * Time.deltaTime);
            Vector3 facing = _viewController != null ? _viewController.PlanarForward : direction;
            // A/D son desplazamiento lateral y S retroceso: no cambian por sí solos la mirada.
            if (_visual != null && facing.sqrMagnitude > .01f)
                _visual.rotation = Quaternion.Slerp(_visual.rotation, Quaternion.LookRotation(facing), _turnSpeed * Time.deltaTime);
            Vector3 before = transform.position;
            CollisionFlags flags = _controller.Move((_velocity + Vector3.up * _jump.VerticalSpeed) * Time.deltaTime);
            Vector3 actual = transform.position - before;
            actual.y = 0f;
            Speed = actual.magnitude / Time.deltaTime;
            if ((flags & CollisionFlags.Above) != 0) _jump.HitCeiling();
            if (transform.position.y < _fallHeight && !_fallReported) { _fallReported = true; Fell?.Invoke(); }
        }
        public void SetControl(bool enabled)
        {
            bool changed = _controlEnabled != enabled;
            _controlEnabled = enabled;
            _velocity = Vector3.zero;
            _jumpRequested = false;
            if (changed) ControlChanged?.Invoke(enabled);
        }
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _velocity = Vector3.zero;
            _support = null;
            _fallReported = false;
            _jumpRequested = false;
            _jump.ResetJump();
            if (_visual != null) _visual.rotation = rotation;
            Physics.SyncTransforms();
        }
    }
}
