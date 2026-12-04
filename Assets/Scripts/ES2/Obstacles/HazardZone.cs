using UnityEngine;
namespace AntJourney.ES2
{
    [RequireComponent(typeof(Collider))]
    public sealed class HazardZone : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        private void OnTriggerEnter(Collider other) { Touch(other); }
        private void OnTriggerStay(Collider other) { Touch(other); }
        private void Touch(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.RequestDamage();
        }
    }
}
