using UnityEngine;

namespace AntJourney.ES2
{
    public sealed class AntAnimationController : MonoBehaviour
    {
        [SerializeField] private AntJourney.AntMovement _movement;
        [SerializeField] private Animator _animator;
        private bool _victorious;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Ground = Animator.StringToHash("IsGrounded");
        private static readonly int Jump = Animator.StringToHash("IsJumping");
        private static readonly int Fall = Animator.StringToHash("IsFalling");
        private static readonly int Run = Animator.StringToHash("IsRunning");
        private static readonly int Victory = Animator.StringToHash("IsVictorious");
        private static readonly int Cadence = Animator.StringToHash("Cadence");
        private void Update()
        {
            _animator.SetFloat(Speed, _movement.Speed, .08f, Time.deltaTime);
            _animator.SetBool(Ground, _movement.Grounded);
            _animator.SetBool(Jump, !_movement.Grounded && _movement.VerticalSpeed > 0f);
            _animator.SetBool(Fall, !_movement.Grounded && _movement.VerticalSpeed <= 0f);
            _animator.SetBool(Run, _movement.Running && _movement.Speed > .2f);
            _animator.SetBool(Victory, _victorious);
            // Cada ciclo recorre aproximadamente 1.5 unidades: las patas no patinan al acelerar.
            _animator.SetFloat(Cadence, Mathf.Clamp(_movement.Speed / (_movement.Running ? 6f : 4f), .2f, 1.5f));
        }
        public void Celebrate() { _victorious = true; _animator.SetBool(Victory, true); }
        public void ResetAnimation()
        {
            _victorious = false;
            _animator.Rebind();
            _animator.Play("Idle", 0, 0f);
            _animator.Update(0f);
        }
    }
}
