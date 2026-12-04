using UnityEngine;

namespace AntJourney
{
    public sealed class AntJump : MonoBehaviour
    {
        [Header("Salto y gravedad")]
        [SerializeField] private float _jumpHeight = 1.8f;
        [SerializeField] private float _gravity = -20f;
        [SerializeField] private float _terminalSpeed = -35f;
        private float _verticalSpeed;
        public float VerticalSpeed => _verticalSpeed;

        public bool Step(bool grounded, bool jumpRequested, float deltaTime)
        {
            if (grounded && _verticalSpeed < 0f) _verticalSpeed = -2f;
            bool jumped = grounded && jumpRequested;
            if (jumped) _verticalSpeed = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            _verticalSpeed = Mathf.Max(_terminalSpeed, _verticalSpeed + _gravity * deltaTime);
            return jumped;
        }

        public void HitCeiling() { if (_verticalSpeed > 0f) _verticalSpeed = 0f; }
        public void ResetJump() { _verticalSpeed = 0f; }
    }
}
