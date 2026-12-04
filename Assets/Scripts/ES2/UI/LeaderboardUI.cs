using System.Text;
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class LeaderboardUI : MonoBehaviour
    {
        [SerializeField] private ScoreManager _scores;
        [SerializeField] private TMPro.TMP_Text _text;
        private void OnEnable() { Refresh(); }
        private void Start() { Refresh(); }
        public void Refresh()
        {
            var builder = new StringBuilder("MEJORES TIEMPOS\n");
            if (_scores.Times.Count == 0) builder.Append("Aún no hay partidas completadas.\n");
            for (int i = 0; i < _scores.Times.Count; i++) builder.Append(i + 1).Append(".  ").Append(GameTimer.Format(_scores.Times[i])).Append('\n');
            builder.Append("Último: ").Append(_scores.Last > 0f ? GameTimer.Format(_scores.Last) : "--:--");
            _text.text = builder.ToString();
        }
    }
}
