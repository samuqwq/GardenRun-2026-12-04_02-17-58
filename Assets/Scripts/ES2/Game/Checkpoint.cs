using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private int _index;
        [SerializeField] private Renderer _marker;
        private MaterialPropertyBlock _block;
        private void Awake() { _block = new MaterialPropertyBlock(); }
        private void OnEnable() { _game.Changed += Refresh; }
        private void Start() { Refresh(); }
        private void OnDisable() { _game.Changed -= Refresh; }
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.ActivateCheckpoint(_index);
        }
        private void Refresh()
        {
            _block.SetColor("_BaseColor", _game.Checkpoints.CurrentIndex >= _index ? new Color(.25f,.9f,.2f) : new Color(1f,.65f,.15f));
            _marker.SetPropertyBlock(_block);
        }
    }
}
