using System;
using System.Collections.Generic;
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class ScoreManager : MonoBehaviour
    {
        [Serializable] private sealed class TimesData { public List<float> times = new List<float>(); }
        private const string TableKey = "AntJourney.ES2.Times";
        private const string BestKey = "AntJourney.ES2.Best";
        private const string LastKey = "AntJourney.ES2.Last";
        private TimesData _data = new TimesData();
        public float Best { get; private set; }
        public float Last { get; private set; }
        public bool NewRecord { get; private set; }
        public IReadOnlyList<float> Times => _data.times;
        private void Awake() { Load(); }
        public void Load()
        {
            Best = PlayerPrefs.GetFloat(BestKey, 0f);
            Last = PlayerPrefs.GetFloat(LastKey, 0f);
            try { _data = JsonUtility.FromJson<TimesData>(PlayerPrefs.GetString(TableKey, "")) ?? new TimesData(); }
            catch (ArgumentException) { _data = new TimesData(); }
            if (_data.times == null) _data.times = new List<float>();
            _data.times.RemoveAll(t => t <= 0f || float.IsNaN(t) || float.IsInfinity(t));
            _data.times.Sort();
        }
        public void BeginAttempt() { NewRecord = false; }
        // Sólo GameManager llama este método al ganar, nunca al perder.
        public void RecordVictory(float elapsed)
        {
            if (elapsed <= 0f || float.IsNaN(elapsed) || float.IsInfinity(elapsed)) return;
            Last = elapsed;
            NewRecord = Best <= 0f || elapsed < Best;
            if (NewRecord) Best = elapsed;
            _data.times.Add(elapsed);
            _data.times.Sort();
            if (_data.times.Count > 5) _data.times.RemoveRange(5, _data.times.Count - 5);
            PlayerPrefs.SetFloat(BestKey, Best);
            PlayerPrefs.SetFloat(LastKey, Last);
            PlayerPrefs.SetString(TableKey, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }
    }
}
