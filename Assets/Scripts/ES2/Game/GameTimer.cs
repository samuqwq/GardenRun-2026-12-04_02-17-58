using System;
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class GameTimer : MonoBehaviour
    {
        [SerializeField] private float _timeLimit = 480f;
        public float Elapsed { get; private set; }
        public float Remaining => Mathf.Max(0f, _timeLimit - Elapsed);
        public bool Running { get; set; }
        public event Action Expired;
        private void Update()
        {
            if (!Running) return;
            Elapsed += Time.deltaTime;
            if (_timeLimit > 0f && Elapsed >= _timeLimit) { Running = false; Expired?.Invoke(); }
        }
        public void Begin() { Elapsed = 0f; Running = true; }
        public static string Format(float seconds)
        {
            int whole = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return string.Format("{0:00}:{1:00}", whole / 60, whole % 60);
        }
    }
}
