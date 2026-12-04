using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AntJourney.Settings.Testing
{
    public sealed class SettingsVerification : MonoBehaviour
    {
        private static bool _active;
        private bool _done;
        private string _output;
        private float _oldMusic, _oldSfx;
        private CameraPerspective _oldCamera;
        private Keyboard _keyboard;
        private Mouse _mouse;
        private readonly List<string> _checks = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "--ant-settings-test") < 0 || _active) { Destroy(gameObject); return; }
            _active = true; DontDestroyOnLoad(gameObject); Application.runInBackground = true;
            _output = Application.persistentDataPath;
            foreach (string arg in args) if (arg.StartsWith("--ant-settings-output=")) _output = arg.Substring("--ant-settings-output=".Length);
            System.IO.Directory.CreateDirectory(_output);
        }
        private GameObject Named(string name)
        {
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in roots) if (root.name == name) return root;
            foreach (var root in roots) foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
            throw new Exception("Objeto no encontrado: " + name);
        }
        private SettingsUI Settings()
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.GetComponent<SettingsUI>() != null) return root.GetComponent<SettingsUI>();
            throw new Exception("No existe SettingsUI en la escena.");
        }
        private T Control<T>(SettingsUI settings, string name) where T : Component
        {
            foreach (var t in settings.GetComponentsInChildren<T>(true)) if (t.name == name) return t;
            throw new Exception("Control no encontrado: " + name);
        }
        private void Check(bool condition, string label)
        {
            _checks.Add((condition ? "PASS " : "FAIL ") + label);
            Debug.Log("[SettingsTest] " + _checks[_checks.Count - 1]);
            if (!condition) _errors.Add(label);
        }
        private IEnumerator Click(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();
            Vector2 pos = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pos, buttons = 1 }); InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pos, buttons = 0 }); InputSystem.Update();
            yield return new WaitForSecondsRealtime(.12f);
        }
        private void Keys(params Key[] keys) { InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); InputSystem.Update(); }
        private IEnumerator WaitForScene(string name)
        {
            float limit = Time.realtimeSinceStartup + 8f;
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < limit) yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == name, "Carga de " + name);
        }
        private void CheckVolumes(SettingsUI settings, float music, float sfx)
        {
            float m = 0f, s = 0f;
            bool valid = settings.AudioSettings.Mixer.GetFloat("MusicVolume", out m) && settings.AudioSettings.Mixer.GetFloat("SFXVolume", out s);
            Check(valid && Mathf.Abs(m - AudioSettingsManager.ToDecibels(music)) < .02f && Mathf.Abs(s - AudioSettingsManager.ToDecibels(sfx)) < .02f, "Ganancias independientes Music/SFX");
        }
        private IEnumerator Start()
        {
            if (!_active || string.IsNullOrEmpty(_output)) yield break;
            var run = Run();
            while (!_done)
            {
                bool more = false; Exception failure = null;
                try { more = run.MoveNext(); } catch (Exception ex) { failure = ex; }
                if (failure != null) { Check(false, failure.ToString()); Finish(); yield break; }
                if (!more) yield break;
                yield return run.Current;
            }
        }
        private IEnumerator VerifyMovementAndLook(AntJourney.ES2.GameManager game, CameraController controller, Camera camera, string profile)
        {
            var spawn = Named("SpawnPoint").transform.position;
            var follow = camera.GetComponent<AntJourney.CameraFollow>();
            Key[] keys = { Key.W, Key.S, Key.A, Key.D };
            Vector3[] directions = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            for (int i = 0; i < keys.Length; i++)
            {
                Keys(); game.Player.Teleport(spawn, Quaternion.identity); follow.Snap();
                yield return new WaitForSecondsRealtime(.15f);
                float yaw = controller.LookYaw; Vector3 before = game.Player.transform.position;
                Keys(keys[i]); yield return new WaitForSecondsRealtime(.4f); Keys();
                Vector3 moved = game.Player.transform.position - before; moved.y = 0f;
                Check(Vector3.Dot(moved, directions[i]) > .25f && Mathf.Abs(Mathf.DeltaAngle(yaw, controller.LookYaw)) < 1f, profile + " " + keys[i] + " correcto sin girar cámara: delta=" + moved);
            }
            game.Player.Teleport(spawn, Quaternion.identity); follow.Snap();
            Keys(Key.W, Key.D); yield return new WaitForSecondsRealtime(.4f);
            Check(game.Player.Speed <= 4.15f && game.Player.Speed > 3.5f, profile + " diagonal sin velocidad extra=" + game.Player.Speed); Keys();
            game.Player.Teleport(spawn, Quaternion.identity); follow.Snap(); yield return new WaitForSecondsRealtime(.25f);
            // Dispositivo virtual: fijar cursor en el instante de la inyección evita depender del foco del editor padre.
            Cursor.lockState = CursorLockMode.Locked;
            InputSystem.QueueStateEvent(_mouse, new MouseState { delta = new Vector2(750f, 0f) }); InputSystem.Update();
            float yawAfterMouse = controller.LookYaw;
            Check(Mathf.Abs(Mathf.DeltaAngle(90f, yawAfterMouse)) < 2f, profile + " ratón cambia mirada=" + yawAfterMouse);
            game.Player.Teleport(spawn, Quaternion.LookRotation(controller.PlanarForward)); follow.Snap();
            Vector3 start = game.Player.transform.position;
            Keys(Key.W); yield return new WaitForSecondsRealtime(.4f); Keys();
            Vector3 displacement = game.Player.transform.position - start;
            Check(displacement.x > .25f && Mathf.Abs(displacement.z) < .15f, profile + " W avanza respecto a mirada girada: delta=" + displacement);
            game.Player.Teleport(spawn, Quaternion.identity); follow.Snap(); yield return new WaitForSecondsRealtime(.2f);
        }
        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.3f);
            var settings = Settings();
            _oldMusic = settings.AudioSettings.MusicVolume; _oldSfx = settings.AudioSettings.SfxVolume; _oldCamera = settings.CameraSettings.Selected;
            _keyboard = InputSystem.AddDevice<Keyboard>(); _mouse = InputSystem.AddDevice<Mouse>();
            settings.ResetDefaults();
            Check(settings.AudioSettings.MusicVolume == 1f && settings.AudioSettings.SfxVolume == 1f && settings.CameraSettings.Selected == CameraPerspective.ThirdPerson, "Predeterminados 100%, 100%, tercera persona");
            yield return Click(Named("SettingsButton").GetComponent<UnityEngine.UI.Button>());
            Check(settings.IsOpen && !Named("MainMenuPanel").activeSelf, "AJUSTES abre desde MainMenu mediante ratón");
            Control<UnityEngine.UI.Slider>(settings, "MusicSlider").value = 35;
            Control<UnityEngine.UI.Slider>(settings, "SfxSlider").value = 62;
            CheckVolumes(settings, .35f, .62f);
            Check(Control<TMPro.TMP_Text>(settings, "MusicPercentage").text == "35%" && Control<TMPro.TMP_Text>(settings, "SfxPercentage").text == "62%", "Porcentajes de sliders actualizados");
            Control<UnityEngine.UI.Toggle>(settings, "FirstPersonToggle").isOn = true;
            yield return Click(Control<UnityEngine.UI.Button>(settings, "SaveButton"));
            Check(Mathf.Approximately(PlayerPrefs.GetFloat(AudioSettingsManager.MusicKey), .35f) && PlayerPrefs.GetInt(CameraSettingsManager.PreferenceKey) == 0, "GUARDAR escribe volúmenes y perspectiva");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_output, "Settings_MainMenu.png")); yield return null;
            yield return Click(Control<UnityEngine.UI.Button>(settings, "BackButton"));
            Check(!settings.IsOpen && Named("MainMenuPanel").activeSelf, "VOLVER regresa al menú principal");
            UnityEngine.SceneManagement.SceneManager.LoadScene("game"); yield return WaitForScene("game");
            settings = Settings();
            Check(Mathf.Approximately(settings.AudioSettings.MusicVolume, .35f) && Mathf.Approximately(settings.AudioSettings.SfxVolume, .62f) && settings.CameraSettings.Selected == CameraPerspective.FirstPerson, "Preferencias cargadas en Assets/game.unity");
            yield return Click(Named("SettingsButton").GetComponent<UnityEngine.UI.Button>());
            Check(settings.IsOpen, "AJUSTES abre también en game.unity");
            yield return Click(Control<UnityEngine.UI.Button>(settings, "ResetButton"));
            CheckVolumes(settings, 1f, 1f);
            Check(settings.CameraSettings.Selected == CameraPerspective.ThirdPerson, "RESTABLECER recupera tercera persona");
            yield return Click(Control<UnityEngine.UI.Button>(settings, "BackButton"));
            Named("StartButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return WaitForScene("GameLevel");
            settings = Settings(); var game = Named("GameSystems").GetComponent<AntJourney.ES2.GameManager>();
            var cameraObject = Named("Main Camera"); var camera = cameraObject.GetComponent<Camera>(); var controller = cameraObject.GetComponent<CameraController>();
            var orientation = Named("AntVisual").transform; var eyes = Named("FirstPersonEyeAnchor").transform;
            yield return new WaitForSecondsRealtime(.3f);
            Vector3 offset = camera.transform.position - game.Player.transform.position;
            Check(Vector3.Dot(offset, orientation.forward) < -1f && Mathf.Abs(Vector3.Dot(offset, orientation.right)) < .15f && offset.y > .8f && offset.y < 2.5f, "Tercera persona detrás, elevada y sin vista lateral");
            Check(camera.transform.forward.y < -.05f, "Inclinación moderada hacia abajo");
            Check(Named("MusicSource").GetComponent<AudioSource>().outputAudioMixerGroup.name == "Music" && Named("EffectsSource").GetComponent<AudioSource>().outputAudioMixerGroup.name == "SFX" && Named("TanaxSprayer").GetComponent<AudioSource>().outputAudioMixerGroup.name == "SFX", "Música, efectos y pulverización en grupos correctos");
            yield return VerifyMovementAndLook(game, controller, camera, "Tercera persona");
            float time = game.Timer.Elapsed; int lives = game.Lives, crumbs = game.Crumbs, checkpoint = game.Checkpoints.CurrentIndex;
            game.TogglePause();
            yield return Click(Named("SettingsButton").GetComponent<UnityEngine.UI.Button>());
            Check(settings.IsOpen && game.IsPaused && Time.timeScale == 0f, "Ajustes desde pausa mantienen juego pausado");
            Control<UnityEngine.UI.Toggle>(settings, "FirstPersonToggle").isOn = true;
            Control<UnityEngine.UI.Slider>(settings, "MusicSlider").value = 50; Control<UnityEngine.UI.Slider>(settings, "SfxSlider").value = 25;
            yield return new WaitForSecondsRealtime(.25f);
            CheckVolumes(settings, .5f, .25f);
            Check(controller.FirstPersonWeight < .01f && Mathf.Abs(game.Timer.Elapsed - time) < .03f, "Cámara pendiente y cronómetro congelado durante pausa");
            Keys(Key.Escape); yield return null; Keys(); yield return new WaitForSecondsRealtime(.1f);
            Check(!settings.IsOpen && game.IsPaused && Named("PausePanel").activeSelf, "ESC vuelve a pausa sin reanudar");
            Named("Continue").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.8f);
            Check(controller.AppliedPerspective == CameraPerspective.FirstPerson && Vector3.Distance(camera.transform.position, eyes.position) < .2f && Vector3.Dot(camera.transform.forward, orientation.forward) > .98f, "Primera persona en los ojos y con orientación de hormiga");
            bool bodyHidden = true; foreach (var renderer in orientation.GetComponentsInChildren<Renderer>()) bodyHidden &= renderer.forceRenderingOff;
            Check(bodyHidden, "El cuerpo no obstruye la visión de primera persona");
            yield return VerifyMovementAndLook(game, controller, camera, "Primera persona");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_output, "Camera_FirstPerson.png")); yield return null;
            game.Player.Teleport(new Vector3(-26.31f,.04f,0f), Quaternion.identity); game.Player.FaceTarget(new Vector3(-35f,.04f,0f)); cameraObject.GetComponent<AntJourney.CameraFollow>().Snap(); yield return null;
            Check(!Physics.CheckSphere(camera.transform.position,.1f,1,QueryTriggerInteraction.Ignore) && camera.transform.position.x > -26.6f, "Cámara de ojos no atraviesa muro aunque cabeza sobresalga");
            game.Player.Teleport(Named("SpawnPoint").transform.position, Quaternion.identity); game.Player.FaceTarget(game.Player.transform.position + Vector3.forward * 10f); cameraObject.GetComponent<AntJourney.CameraFollow>().Snap();
            game.TogglePause(); yield return Click(Named("SettingsButton").GetComponent<UnityEngine.UI.Button>());
            Control<UnityEngine.UI.Toggle>(settings, "ThirdPersonToggle").isOn = true;
            yield return Click(Control<UnityEngine.UI.Button>(settings, "BackButton"));
            Check(game.IsPaused, "VOLVER no reanuda tras cambiar perspectiva");
            Named("Continue").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.8f);
            offset = camera.transform.position - game.Player.transform.position;
            Check(controller.AppliedPerspective == CameraPerspective.ThirdPerson && Vector3.Dot(offset,orientation.forward) < -1f && Mathf.Abs(Vector3.Dot(offset,orientation.right)) < .15f, "Transición de vuelta a tercera persona tras reanudar");
            bool visible = true; foreach (var renderer in orientation.GetComponentsInChildren<Renderer>()) visible &= !renderer.forceRenderingOff;
            Check(visible, "Hormiga vuelve a ser visible en tercera persona");
            Check(game.Lives == lives && game.Crumbs == crumbs && game.Checkpoints.CurrentIndex == checkpoint && game.Timer.Elapsed >= time, "Perspectivas no cambian vidas, migas, checkpoints ni reinician tiempo");
            Check(game.Player.GetComponent<CharacterController>() != null && game.Player.GetComponents<Collider>().Length == 1 && game.Player.GetComponent<Rigidbody>() == null, "Se mantiene el mismo controlador físico");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_output, "Camera_ThirdPerson.png")); yield return null;
            Control<UnityEngine.UI.Slider>(settings, "SfxSlider").value = 0; CheckVolumes(settings, .5f, 0f);
            Check(settings.AudioSettings.SfxVolume == 0f && Mathf.Approximately(settings.AudioSettings.MusicVolume,.5f), "Silenciar SFX no silencia la música");
            Finish();
        }
        [Serializable] private sealed class Result { public bool success; public string[] errors; public string[] checks; }
        private void Finish()
        {
            if (_done) return; _done = true; Time.timeScale = 1f;
            try { var settings = Settings(); settings.AudioSettings.SetMusicVolume(_oldMusic); settings.AudioSettings.SetSfxVolume(_oldSfx); settings.CameraSettings.Select(_oldCamera); settings.AudioSettings.Save(); settings.CameraSettings.Save(); } catch (Exception ex) { _errors.Add("Restaurar preferencias: " + ex.Message); }
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard); if (_mouse != null) InputSystem.RemoveDevice(_mouse);
            System.IO.File.WriteAllText(System.IO.Path.Combine(_output,"SettingsResult.json"), JsonUtility.ToJson(new Result { success = _errors.Count == 0, errors = _errors.ToArray(), checks = _checks.ToArray() }, true));
            Debug.Log("[SettingsTest] COMPLETE " + (_errors.Count == 0 ? "PASS" : "FAIL")); Application.Quit(_errors.Count == 0 ? 0 : 1);
        }
    }
}
