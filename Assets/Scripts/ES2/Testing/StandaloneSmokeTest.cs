using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace AntJourney.ES2.Testing
{
    public sealed class StandaloneSmokeTest : MonoBehaviour
    {
        private static bool _active;
        private readonly List<string> _logs = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private Keyboard _keyboard;
        private string _resultPath;
        private bool _hasBest, _hasLast, _hasTable;
        private float _best, _last;
        private string _table;
        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "--ant-smoke-test") < 0 || _active) { Destroy(gameObject); return; }
            _active = true; DontDestroyOnLoad(gameObject); Application.runInBackground = true;
            _resultPath = System.IO.Path.Combine(Application.persistentDataPath, "AntJourneySmoke.json");
            foreach (string arg in args) if (arg.StartsWith("--ant-results=")) _resultPath = arg.Substring("--ant-results=".Length);
        }
        private GameObject Named(string name)
        {
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in roots) if (root.name == name) return root;
            foreach (var root in roots) foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
            return null;
        }
        private void Check(bool value, string label)
        {
            string text = (value ? "PASS " : "FAIL ") + label; _logs.Add(text); Debug.Log("[StandaloneTest] " + text);
            if (!value) _errors.Add(label);
        }
        private void Keys(params Key[] keys) { InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); InputSystem.Update(); }
        private IEnumerator Start()
        {
            if (!_active || string.IsNullOrEmpty(_resultPath)) yield break;
            _hasBest = PlayerPrefs.HasKey("AntJourney.ES2.Best"); _hasLast = PlayerPrefs.HasKey("AntJourney.ES2.Last"); _hasTable = PlayerPrefs.HasKey("AntJourney.ES2.Times");
            _best = PlayerPrefs.GetFloat("AntJourney.ES2.Best"); _last = PlayerPrefs.GetFloat("AntJourney.ES2.Last"); _table = PlayerPrefs.GetString("AntJourney.ES2.Times");
            yield return null;
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu", "Inicio en menú fuera del editor");
            var start = Named("StartButton");
            if (start == null) { Check(false, "Botón iniciar presente"); Finish(); yield break; }
            start.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 8f;
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "GameLevel" && Time.realtimeSinceStartup < deadline) yield return null;
            var systems = Named("GameSystems");
            if (systems == null) { Check(false, "Carga de GameLevel"); Finish(); yield break; }
            var game = systems.GetComponent<GameManager>();
            yield return new WaitForSecondsRealtime(.2f);
            Check(game.Lives == 3 && game.Crumbs == 0, "Partida limpia");
            _keyboard = InputSystem.AddDevice<Keyboard>();
            Vector3 before = game.Player.transform.position;
            Keys(Key.D, Key.LeftShift);
            yield return new WaitForSecondsRealtime(.4f);
            Check(Vector3.Distance(before, game.Player.transform.position) > .5f, "Movimiento de teclado en ejecutable");
            Check(game.Player.Speed > 4.2f, "Carrera en ejecutable");
            Keys();
            game.TogglePause(); float paused = game.Timer.Elapsed;
            yield return new WaitForSecondsRealtime(.25f);
            Check(game.IsPaused && Mathf.Approximately(paused, game.Timer.Elapsed), "Pausa excluida del cronómetro");
            game.TogglePause();
            yield return new WaitForSecondsRealtime(1.5f);
            game.ActivateCheckpoint(1); game.RequestDamage();
            yield return null; yield return null;
            Check(game.Lives == 2 && Vector3.Distance(game.Player.transform.position, game.Checkpoints.Position) < .2f, "Daño y reaparición en checkpoint");
            var crumb = Named("SugarCrumb_0"); game.Collect(crumb);
            Check(game.Crumbs == 1 && !crumb.activeSelf, "Colección y contador");
            game.Player.Teleport(new Vector3(24f, 2.04f, 106f), Quaternion.identity);
            yield return new WaitForSecondsRealtime(.3f);
            Check(game.State == AntJourney.GameState.Won && !game.Player.ControlEnabled, "Victoria bloquea control");
            Check(!game.Timer.Running && Mathf.Approximately(game.Scores.Last, game.Timer.Elapsed), "Tiempo registrado sólo en victoria");
            var animator = Named("AntVisual").GetComponent<Animator>();
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Victory"), "Celebración Animator en ejecutable");
            game.Scores.RecordVictory(80f); game.Scores.RecordVictory(60f); game.Scores.RecordVictory(90f);
            bool sorted = true; for (int i = 1; i < game.Scores.Times.Count; i++) sorted &= game.Scores.Times[i-1] <= game.Scores.Times[i];
            Check(sorted && game.Scores.Times.Count <= 5, "Top 5 ordenado de menor a mayor");
            float bestBeforeTimeout = game.Scores.Best;
            game.RestartGame();
            typeof(GameTimer).GetField("_timeLimit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(game.Timer, .15f);
            yield return new WaitForSecondsRealtime(.35f);
            Check(game.State == AntJourney.GameState.Lost && game.TimedOut, "Límite de tiempo activa derrota");
            Check(Mathf.Approximately(game.Scores.Best, bestBeforeTimeout), "Derrota por tiempo no altera récord");
            game.ReturnToMenu(); yield return null; yield return null;
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu", "Regreso al menú");
            Check(Named("Records").GetComponent<ScoreManager>().Last > 0f, "PlayerPrefs persiste entre escenas");
            Finish();
        }
        [Serializable] private sealed class TestResult { public bool success; public string[] errors; public string[] logs; }
        private void Finish()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_hasBest) PlayerPrefs.SetFloat("AntJourney.ES2.Best",_best); else PlayerPrefs.DeleteKey("AntJourney.ES2.Best");
            if (_hasLast) PlayerPrefs.SetFloat("AntJourney.ES2.Last",_last); else PlayerPrefs.DeleteKey("AntJourney.ES2.Last");
            if (_hasTable) PlayerPrefs.SetString("AntJourney.ES2.Times",_table); else PlayerPrefs.DeleteKey("AntJourney.ES2.Times");
            PlayerPrefs.Save(); Time.timeScale = 1f;
            System.IO.File.WriteAllText(_resultPath, JsonUtility.ToJson(new TestResult { success = _errors.Count == 0, errors = _errors.ToArray(), logs = _logs.ToArray() }, true));
            Debug.Log("[StandaloneTest] COMPLETE " + (_errors.Count == 0 ? "PASS" : "FAIL"));
            Application.Quit(_errors.Count == 0 ? 0 : 1);
        }
    }
}
