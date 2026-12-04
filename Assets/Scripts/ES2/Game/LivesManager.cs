using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class LivesManager : MonoBehaviour
    {
        [SerializeField] private int _startingLives = 3;
        [SerializeField] private float _invulnerabilityDuration = 1.4f;
        private float _protectedUntil;
        public int Lives { get; private set; }
        public bool Invulnerable => Time.time < _protectedUntil;
        public bool TryDamage(bool fallIntoVoid = false)
        {
            if (Lives <= 0 || (Invulnerable && !fallIntoVoid)) return false;
            Lives--;
            Protect();
            return true;
        }
        public void Protect() { _protectedUntil = Time.time + _invulnerabilityDuration; }
        public void ResetLives() { Lives = _startingLives; Protect(); }
    }
}
