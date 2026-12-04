using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class SugarCollectible : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private Transform _visual;
        private void Update() { if (_game.IsPlaying) _visual.Rotate(0f, 65f * Time.deltaTime, 0f); }
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.Collect(gameObject);
        }
    }
}
