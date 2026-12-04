using UnityEngine;

namespace AntJourney
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 5f, -8f);
        [SerializeField] private Vector3 _lookOffset = new Vector3(0f, .7f, 2.5f);
        [SerializeField] private float _smoothTime = .16f;
        [SerializeField] private AntJourney.Settings.CameraController _perspectiveController;
        private Vector3 _velocity;
        private void Start() { Snap(); }
        private void LateUpdate()
        {
            if (_perspectiveController != null && _perspectiveController.isActiveAndEnabled)
            {
                _perspectiveController.Tick(Time.deltaTime);
                return;
            }
            if (_target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, _target.position + _offset, ref _velocity, _smoothTime);
            transform.LookAt(_target.position + _lookOffset);
        }
        public void Snap()
        {
            if (_perspectiveController != null && _perspectiveController.isActiveAndEnabled)
            {
                _perspectiveController.Snap();
                return;
            }
            if (_target == null) return;
            _velocity = Vector3.zero;
            transform.position = _target.position + _offset;
            transform.LookAt(_target.position + _lookOffset);
        }
    }
}
