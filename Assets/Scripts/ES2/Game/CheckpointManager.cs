using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class CheckpointManager : MonoBehaviour
    {
        [SerializeField] private Transform[] _points;
        public int CurrentIndex { get; private set; }
        public Vector3 Position => _points[CurrentIndex].position;
        public Quaternion Rotation => _points[CurrentIndex].rotation;
        public bool Activate(int index)
        {
            if (index <= CurrentIndex || index >= _points.Length) return false;
            CurrentIndex = index;
            return true;
        }
        public void ResetCheckpoints() { CurrentIndex = 0; }
    }
}
