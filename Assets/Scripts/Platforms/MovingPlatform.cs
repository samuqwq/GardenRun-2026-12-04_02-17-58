using UnityEngine;

namespace AntJourney
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [Header("Recorrido en coordenadas del mundo")]
        [SerializeField] private Vector3 _pointA = new Vector3(1f, .5f, 20f);
        [SerializeField] private Vector3 _pointB = new Vector3(1f, .5f, 23f);
        [SerializeField] private float _speed = 1.2f;
        private bool _towardsB = true;
        private Rigidbody _body;
        public bool Running { get; set; } = true;
        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
        }
        private void Update()
        {
            if (!Running) return;
            Vector3 target = _towardsB ? _pointB : _pointA;
            // El CharacterController se mueve en Update; ambos usan el mismo reloj.
            _body.position = Vector3.MoveTowards(_body.position, target, _speed * Time.deltaTime);
            Physics.SyncTransforms();
            if ((_body.position - target).sqrMagnitude < .0001f) _towardsB = !_towardsB;
        }
        public void ResetPlatform()
        {
            _towardsB = true;
            transform.position = _pointA;
            if (_body != null) _body.position = _pointA;
            Running = true;
            Physics.SyncTransforms();
        }
    }
}
