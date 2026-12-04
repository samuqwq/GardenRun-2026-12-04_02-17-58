using UnityEngine;

namespace AntJourney.Settings
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-50)]
    public sealed class CameraController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Transform _playerRoot;
        [SerializeField] private Transform _orientation;
        [SerializeField] private Transform _eyes;
        [SerializeField] private CameraSettingsManager _settings;
        [SerializeField] private AntJourney.AntMovement _movement;
        [Header("Mirada con ratón")]
        [SerializeField] private float _mouseSensitivity = .12f;
        [SerializeField] private float _minimumPitch = -25f;
        [SerializeField] private float _maximumPitch = 60f;
        [Header("Tercera persona, sin desplazamiento lateral")]
        [SerializeField] private float _thirdPersonDistance = 3.2f;
        [SerializeField] private float _thirdPersonHeight = 1.6f;
        [SerializeField] private float _lookAhead = .7f;
        [SerializeField] private float _pivotHeight = .65f;
        [Header("Suavidad y seguridad")]
        [SerializeField] private float _transitionDuration = .4f;
        [SerializeField] private float _positionSmoothTime = .09f;
        [SerializeField] private float _rotationDamping = 14f;
        [SerializeField] private float _collisionRadius = .12f;
        [SerializeField] private float _collisionPadding = .025f;
        [SerializeField] private LayerMask _obstacleMask = 1;
        private Camera _camera;
        private Renderer[] _renderers;
        private bool[] _originalRenderingOff;
        private Vector3 _velocity;
        private float _firstPersonWeight;
        private float _yaw, _pitch;
        private int _discardLookFrames;
        private UnityEngine.InputSystem.InputAction _lookAction;
        public Vector3 PlanarForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        public float LookYaw => _yaw;
        public float LookPitch => _pitch;
        public float FirstPersonWeight => _firstPersonWeight;
        public CameraPerspective AppliedPerspective => _firstPersonWeight > .99f ? CameraPerspective.FirstPerson : CameraPerspective.ThirdPerson;
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _renderers = _orientation.GetComponentsInChildren<Renderer>(true);
            _originalRenderingOff = new bool[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++) _originalRenderingOff[i] = _renderers[i].forceRenderingOff;
            _camera.nearClipPlane = .03f;
            _yaw = _orientation.eulerAngles.y;
            _lookAction = new UnityEngine.InputSystem.InputAction("Look", UnityEngine.InputSystem.InputActionType.PassThrough, "<Mouse>/delta");
            _lookAction.performed += ReadLook;
        }
        private void OnEnable()
        {
            _lookAction.Enable();
            _movement.ControlChanged += OnControlChanged;
            SetCursor(_movement.ControlEnabled && Time.timeScale > 0f);
        }
        private void Update()
        {
            if (_discardLookFrames > 0) _discardLookFrames--;
            SetCursor(_movement.ControlEnabled && Time.timeScale > 0f && Application.isFocused);
            if (!_movement.ControlEnabled && Time.timeScale > 0f) _yaw = _orientation.eulerAngles.y;
        }
        private void ReadLook(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (!_movement.ControlEnabled || Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked || _discardLookFrames > 0) return;
            Vector2 delta = context.ReadValue<Vector2>();
            // Mouse.delta ya mide píxeles del frame; no se multiplica por deltaTime.
            _yaw = Mathf.Repeat(_yaw + delta.x * _mouseSensitivity, 360f);
            _pitch = Mathf.Clamp(_pitch - delta.y * _mouseSensitivity, _minimumPitch, _maximumPitch);
        }
        private void SetCursor(bool locked)
        {
            var desired = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != desired) { Cursor.lockState = desired; _discardLookFrames = 2; }
            Cursor.visible = !locked;
        }
        private void OnControlChanged(bool enabled) { SetCursor(enabled && Time.timeScale > 0f); }
        private void OnDisable()
        {
            _lookAction.Disable(); _movement.ControlChanged -= OnControlChanged;
            RestoreRendering(); SetCursor(false);
        }
        private void OnDestroy() { _lookAction.Dispose(); RestoreRendering(); SetCursor(false); }
        private void RestoreRendering()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) _renderers[i].forceRenderingOff = _originalRenderingOff[i];
        }
        private Vector3 Forward()
        {
            return PlanarForward;
        }
        private Vector3 ResolveCollision(Vector3 from, Vector3 destination)
        {
            Vector3 displacement = destination - from;
            float distance = displacement.magnitude;
            if (distance <= .001f) return destination;
            if (Physics.SphereCast(from, _collisionRadius, displacement / distance, out RaycastHit hit, distance, _obstacleMask, QueryTriggerInteraction.Ignore))
                return from + displacement / distance * Mathf.Max(0f, hit.distance - _collisionPadding);
            return destination;
        }
        private void Pose(out Vector3 pivot, out Vector3 position, out Quaternion rotation)
        {
            Vector3 forward = Forward();
            Quaternion viewRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 viewForward = viewRotation * Vector3.forward;
            pivot = _playerRoot.position + Vector3.up * _pivotHeight;
            // La cabeza sobresale del collider: también se protege el desplazamiento hasta los ojos.
            Vector3 first = ResolveCollision(pivot, _eyes.position);
            Vector3 third = ResolveCollision(pivot, _playerRoot.position + Vector3.up * _thirdPersonHeight - viewForward * _thirdPersonDistance);
            float blend = Mathf.SmoothStep(0f, 1f, _firstPersonWeight);
            position = ResolveCollision(pivot, Vector3.Lerp(third, first, blend));
            Vector3 look = _playerRoot.position + Vector3.up * _pivotHeight + viewForward * _lookAhead;
            Vector3 thirdDirection = look - position;
            Quaternion thirdRotation = thirdDirection.sqrMagnitude > .001f ? Quaternion.LookRotation(thirdDirection) : viewRotation;
            rotation = Quaternion.Slerp(thirdRotation, viewRotation, blend);
        }
        private void SetBodyVisibility(Vector3 pivot)
        {
            bool hide = _firstPersonWeight > .65f || Vector3.Distance(transform.position, pivot) < .5f;
            for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) _renderers[i].forceRenderingOff = _originalRenderingOff[i] || hide;
        }
        // CameraFollow es el único encargado de llamar Tick: no hay dos scripts escribiendo la cámara.
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return; // Cambios hechos en pausa se aplican al reanudar.
            float target = _settings.Selected == CameraPerspective.FirstPerson ? 1f : 0f;
            _firstPersonWeight = Mathf.MoveTowards(_firstPersonWeight, target, deltaTime / Mathf.Max(.05f, _transitionDuration));
            Pose(out Vector3 pivot, out Vector3 targetPosition, out Quaternion rotation);
            Vector3 smooth = Vector3.SmoothDamp(transform.position, targetPosition, ref _velocity, _positionSmoothTime, Mathf.Infinity, deltaTime);
            smooth = ResolveCollision(pivot, smooth);
            transform.position = ResolveCollision(transform.position, smooth);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-_rotationDamping * deltaTime));
            SetBodyVisibility(pivot);
        }
        public void Snap()
        {
            if (_camera == null) return;
            _yaw = _orientation.eulerAngles.y;
            _pitch = 0f;
            _firstPersonWeight = _settings.Selected == CameraPerspective.FirstPerson ? 1f : 0f;
            _velocity = Vector3.zero;
            Pose(out Vector3 pivot, out Vector3 position, out Quaternion rotation);
            transform.SetPositionAndRotation(position, rotation);
            SetBodyVisibility(pivot);
        }
    }
}
