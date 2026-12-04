using UnityEngine;

namespace AntJourney
{
    [RequireComponent(typeof(Collider))]
    public sealed class SugarGoal : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.RequestWin();
        }
    }
}
