using UnityEngine;

namespace AntJourney
{
    [RequireComponent(typeof(Collider))]
    public sealed class SugarCollectible : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private Transform _visual;
        [SerializeField] private float _rotationSpeed = 65f;
        private void Update()
        {
            if (_game.State == GameState.Playing && _visual != null) _visual.Rotate(Vector3.up, _rotationSpeed * Time.deltaTime);
        }
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.Collect(gameObject);
        }
    }
}
