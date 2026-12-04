using UnityEngine;

namespace AntJourney
{
    [RequireComponent(typeof(Collider))]
    public sealed class Hazard : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        private void OnTriggerEnter(Collider other) { Damage(other); }
        private void OnTriggerStay(Collider other) { Damage(other); }
        private void Damage(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.RequestDamage();
        }
    }
}
