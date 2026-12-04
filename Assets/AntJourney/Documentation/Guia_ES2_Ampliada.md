# Ant's Journey — ES2 ampliada

Esta guía describe los objetos y scripts realmente creados. La versión básica `AntJourney.unity` y sus recursos se conservan. La versión ampliada usa `MainMenu.unity` y `GameLevel.unity`, y scripts bajo `Assets/Scripts/ES2` con namespace `AntJourney.ES2` para evitar conflictos con la versión básica.

## Jugar y distribuir
- Primera escena: `Assets/Scenes/MainMenu.unity`.
- Nivel: `Assets/Scenes/GameLevel.unity`.
- Build Settings: MainMenu primero y GameLevel segundo, ambos habilitados.
- WASD: moverse; Shift izquierdo: correr; Espacio: saltar; ESC: pausa; R: reiniciar.
- Límite inicial: 8 minutos, configurable en GameSystems/GameTimer. El HUD muestra tiempo utilizado y tiempo restante en MM:SS.
- Ejecutable de esta versión: `Builds/AntJourney_ES2/AntJourney.exe`, relativo a la raíz del proyecto. Distribuir toda la carpeta, incluyendo DLLs y AntJourney_Data.

## Etapa 1 — Laberinto
`SaltMaze` contiene MazeGround y 115 muros. La cuadrícula tiene 9 × 11 celdas de 6 unidades, con bifurcaciones, callejones y conexiones alternativas. Hay una ruta comprobada por búsqueda de conectividad de 35 celdas; RouteMarkers contiene referencias invisibles para configurar checkpoints y pruebas, no una guía visible que resuelva el laberinto al jugador.

Los muros usan `Assets/Prefabs/Walls/SaltWall.prefab`, BoxCollider sólido y alturas entre 3.5 y 4 unidades. `Assets/Materials/SaltCrystal.mat` usa SaltGrain.png; los remates irregulares emplean SaltAccent.mat translúcido. Los núcleos son opacos para distinguir bien los pasillos. Las paredes normales no provocan daño.

`Platforms` contiene plataformas elevadas, la pasarela estrecha de salida y una plataforma móvil. La meta está en la isla final. No hay suelo infinito debajo del tramo de saltos.

## Etapa 2 — Movimiento físico
`AntPlayer` conserva el controlador propio del prototipo: `Assets/Scripts/Player/AntMovement.cs` y `AntJump.cs`. CharacterController: altura 1.1, radio 0.36, centro Y 0.55, Step Offset 0.2, Skin Width 0.025 y Slope Limit 48. No agregar Rigidbody al jugador.

AntMovement: Visual = AntVisual; Walk Speed 4; Run Speed 6; Acceleration 18; Turn Speed 12; Air Control 0.45; Fall Height -7; Ground Mask Default. El movimiento diagonal se limita a la misma velocidad. La animación recibe la velocidad horizontal realmente obtenida, no solamente la tecla presionada. Esto evita correr visualmente contra una pared.

AntJump: Jump Height 1.8; Gravity -20; Terminal Speed -35. Se salta solamente con apoyo; no hay saltos infinitos. AntMovement emite Jumped, Landed y Fell.

Capas: jugador Ignore Raycast, superficies sólidas Default. Estas capas siguen colisionando. Los triggers no se consideran suelo. No hacen falta Tags nuevos: los componentes identifican hazards, checkpoints y meta, y comparan directamente el jugador referenciado.

Main Camera usa `Assets/Scripts/Camera/CameraFollow.cs`: Target AntPlayer; Offset (0,9,-7); Look Offset (0,0.65,1); Smooth Time 0.16; FOV 60. La vista elevada sigue siendo tercera persona y permite ver varios corredores.

## Etapa 3 — Animaciones
Prefab: `Assets/Prefabs/Player/AntPlayer.prefab`.

Jerarquía: AntPlayer → AntVisual → BodyRig. BodyRig contiene cabeza, tórax, abdomen, antenas y seis articulaciones Leg_[lado]_[índice], con Knee hijo para cada pata. Los segmentos giran desde su articulación, no desde su centro geométrico. Los visuales no tienen Collider.

Animator está en AntVisual, con `Assets/Animations/Ant/Ant.controller`, Apply Root Motion desactivado y Always Animate. Es un personaje no humanoide; no utiliza Avatar Humanoid.

Clips completos en `Assets/Animations/Ant`: Idle, Walk, Run, Jump, Fall, Land y Victory. Son curvas creadas sobre Transform, no animaciones externas.
- Idle: antenas, postura y abdomen en movimiento suave.
- Walk: patrón alternado de trípodes y balanceo corporal.
- Run: mayor frecuencia, amplitud e inclinación hacia delante.
- Jump: flexión inicial del cuerpo y patas elevadas durante el ascenso.
- Fall: patas extendidas y postura distinta de descenso.
- Land: compresión y recuperación breve.
- Victory: patas delanteras elevadas y celebración en bucle.

`Assets/Scripts/ES2/Player/AntAnimationController.cs` está en AntPlayer. Movement = AntMovement; Animator = AntVisual/Animator.

Parámetros: Speed (float), Cadence (float), IsGrounded, IsJumping, IsFalling, IsRunning e IsVictorious (bool). Transiciones de locomoción por velocidad y carrera; Any State a Jump/Fall/Victory, sin autorrepetición; Fall/Jump a Land con apoyo; Land vuelve a Idle después de finalizar y puede transicionar a Walk/Run. Mezclas de 0.1–0.12 segundos. Cadence sincroniza el ciclo con la velocidad real; Walk dura 0.38 s y Run 0.25 s a su velocidad nominal.

## Etapa 4 — Plataformas y peligros
MovingPlatform tiene Rigidbody cinemático, sin gravedad, BoxCollider sólido y `Assets/Scripts/Platforms/MovingPlatform.cs`. Point A (24,0.5,74), Point B (24,0.5,78), Speed 1.2. Se actualiza antes del jugador y el desplazamiento del apoyo se incorpora a CharacterController.Move, sin emparentar la hormiga.

DangerSalt contiene tres bloques rojos/rosados. Sus colliders sólidos dificultan el paso; cada DamageZone usa trigger, Rigidbody cinemático y `Assets/Scripts/ES2/Obstacles/HazardZone.cs`. Game = GameSystems/GameManager. Las paredes blancas normales no llevan HazardZone.

## Etapa 5 — Vidas, checkpoints y migas
`GameSystems` tiene GameManager, LivesManager, CheckpointManager, GameTimer, ScoreManager y AudioManager de la carpeta ES2. Sus referencias están conectadas en la escena.

LivesManager: Starting Lives 3, Invulnerability Duration 1.4 s. El daño se procesa en LateUpdate, fuera de callbacks de CharacterController.Move. Si cae al vacío, se pierde una vida aunque hubiera protección temporal, para impedir una caída sin reaparición. Una zona de daño sostenida no consume varias vidas en el mismo frame.

CheckpointManager: Points[0] = SpawnPoint; los otros cuatro elementos son Respawn de cada checkpoint. Cada Checkpoint tiene trigger, Rigidbody cinemático, Beacon visual y `Assets/Scripts/ES2/Game/Checkpoint.cs`; Game = GameManager, Index = 1–4, Marker = Beacon/Renderer. El marcador cambia a verde y hay sonido al activarse. Volver a un checkpoint anterior no borra el progreso. La muerte no reinicia tiempo ni migas.

SugarCrumbs contiene once migas, instancias de `Assets/Prefabs/Collectibles/SugarCrumb.prefab`. Trigger, Rigidbody cinemático y `Assets/Scripts/ES2/Collectibles/SugarCollectible.cs`: Game = GameManager; Visual = CrumbVisual. Se desactivan al recoger y son opcionales. R o reintentar restaura todas.

SugarGoal/VictoryZone tiene trigger, Rigidbody cinemático y `Assets/Scripts/ES2/Game/SugarGoal.cs`, con Game = GameManager.

## Etapa 6 — Tiempo y récords
GameTimer mide tiempo de juego acumulado; no cuenta pausas. Se detiene al ganar, perder o agotar el límite. No se reinicia por daño ni checkpoint. Time Limit = 480 s; un valor no positivo desactiva el límite.

ScoreManager guarda mejor, último y cinco tiempos ordenados mediante PlayerPrefs: AntJourney.ES2.Best, AntJourney.ES2.Last y AntJourney.ES2.Times. Sólo GameManager al ganar registra el resultado. Las derrotas no alteran récords. Reiniciar el nivel no elimina los resultados guardados.

## Etapa 7 — Insecticida
`TanaxSprayer` contiene HandAndCan, nube, ActiveGasZone, indicador y AudioSource. Prefab: `Assets/Prefabs/Hazards/TanaxSprayer.prefab`.

`Assets/Scripts/ES2/Obstacles/InsecticideSprayer.cs`: Game = GameManager; Hand = HandAndCan; Cloud = GasCloud; Hazard Zone = ActiveGasZone; Spray Audio = AudioSource; Indicator = SafeDangerIndicator/Renderer. Spray Duration 3 s, Rest Duration 5 s, Between Cycles 0. Empieza en descanso. La zona daña únicamente cuando la nube está activa; una mano o lata cercana no daña por sí misma. El indicador cambia verde/rojo. La pausa congela el ciclo y pausa el sonido; el reinicio restaura descanso.

Mano, dedos y lata son primitivas temporales. TANAX es solamente una etiqueta visual. Sustituir el modelo dentro de HandAndCan sin eliminar referencias del controlador ni la zona de gas.

## Etapa 8 — Menú y HUD
MainMenu usa Canvas Overlay, CanvasScaler 1280 × 720 con Match 0.5, GraphicRaycaster y un EventSystem con InputSystemUIInputModule. MainMenuController referencia StartButton, ExitButton, AudioSource y Button.wav. Iniciar carga GameLevel; Salir cierra el ejecutable y en el editor sólo informa mediante un mensaje, sin cerrar Unity.

MenuAnt es una copia visual animada sin controlador físico. El panel de récords utiliza ScoreManager y LeaderboardUI.

GameLevel/UI: vidas con iconos de hormiga arriba a la izquierda; tiempo destacado en el centro; migas arriba a la derecha; controles y checkpoint abajo. Sprite de panel redondeado e iconos en `Assets/Prefabs/UI`. Colores crema, marrón y verde, sombras suaves y fondo translúcido. HUDManager tiene todas sus referencias conectadas. Hay flash de daño y un pequeño aumento de escala al recoger migas.

## Etapa 9 — Pausa y resultados
PauseMenu, VictoryScreen y DefeatScreen están en UI, no en paneles que se desactivan; cada script activa su panel y conecta sus botones en OnEnable. Pausa: continuar, reiniciar nivel y menú. Victoria: tiempo, mejor tiempo, migas, nuevo récord, Top 5, volver a jugar y menú. Derrota: motivo, tiempo, migas, reintentar y menú. El control y el cronómetro se bloquean al finalizar; la celebración continúa.

## Etapa 10 — Audio y pruebas
AudioManager ES2 recibe SoundCue de GameManager. Clips en el orden Collect, Damage, Jump, Land, Checkpoint, Victory, Defeat, Button. Música 0.16; efectos 0.55; spray 0.25. Los pasos se disparan por distancia recorrida, no cada frame. Play On Awake desactivado salvo el inicio explícito de música por evento. El spray tiene su propio AudioSource en bucle que se activa y detiene con su ciclo.

Recursos temporales: Jump/Victory/Defeat en Assets/AntJourney/Audio; Checkpoint/Button/Spray en Assets/Audio/ES2; pasos, música y recolección reutilizan recursos existentes de SourceFiles. Se reemplazan mediante los campos del Inspector.

Verificaciones completadas: 42 comprobaciones de mecánicas en Play Mode; informe `PruebasMecanicas.json`. Caminar 4 u/s, correr aproximadamente 6 u/s, salto único, Jump/Fall/Land, transporte por plataforma, daño, checkpoint, pausa, derrota, reinicio, gas, victoria y persistencia entre escenas. Muestreo posterior de poses: los pies delanteros se elevan en Jump/Victory y se extienden al caer. Auditoría inicial sin scripts faltantes ni referencias vacías.

Limitaciones de verificación: el intento automático de recorrer todo el laberinto no produjo un resultado estable por problemas de arranque del runner del editor. No se afirma que una partida completa haya sido jugada de principio a fin. Las capturas MenuRuntime.png, GameRuntime.png y VictoryRuntime.png están guardadas, pero su revisión visual mediante las herramientas fue bloqueada por incompatibilidad de identificadores de imagen en esta versión de Unity. Revisar manualmente encuadre y legibilidad, y ajustar dificultad del recorrido con una partida humana.

## Etapa 11 — Ejecutable
StandaloneVerification se destruye al iniciar una partida normal y no modifica el juego. Sólo se utiliza cuando el ejecutable recibe `--ant-smoke-test`; comprueba menú, carga, teclado, pausa, checkpoint, recolección, victoria, Animator, récords, orden de Top 5 y derrota por tiempo. Escribe JSON mediante `--ant-results=ruta` y cierra el proceso con código 0 si pasa. Preserva y restaura los récords del usuario.

Resultado real: compilación Windows **Succeeded**, cero errores, 511 advertencias de shaders de paquetes existentes. El ejecutable se lanzó fuera del editor y completó **15 comprobaciones**, con success=true y errors=[] en `Builds/AntJourney_ES2/SmokeResult.json`. El registro PlayerSmoke.log no mostró errores ni excepciones de ejecución y confirmó el cierre del proceso. La auditoría final no encontró referencias nulas ni componentes faltantes. Las preferencias originales de Play Mode se restauraron; Unity quedó fuera de Play Mode.

La guía incluye también la utilidad `Assets/Editor/AntJourneyBuildVerification.cs`: menú AntJourney → Verificar ejecutable Windows para repetir la prueba y Leer resultado Windows para consultar el JSON. Estas pruebas de integración no sustituyen la partida completa ni la revisión visual pendientes indicadas arriba.

## Scripts completos
Todos los .cs guardados contienen implementaciones completas. Se adjunta a continuación una copia de los fuentes realmente existentes para consulta; editar los .cs originales, no esta copia documental.

### Assets/Scripts/ES2/Audio/AudioManager.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private AudioSource _musicSource, _effectsSource;
        [SerializeField] private AudioClip _music;
        [SerializeField] private AudioClip[] _clips;
        [SerializeField] private AudioClip _footstep;
        private float _stepDistance;
        private void OnEnable() { _game.SoundRequested += Play; _game.Restarted += RestartMusic; _game.Changed += RefreshMusic; }
        private void OnDisable() { _game.SoundRequested -= Play; _game.Restarted -= RestartMusic; _game.Changed -= RefreshMusic; }
        private void RestartMusic()
        {
            _effectsSource.Stop(); _stepDistance = 0f;
            _musicSource.clip = _music; _musicSource.loop = true; _musicSource.Play();
        }
        private void RefreshMusic()
        {
            if (_game.State != AntJourney.GameState.Playing) _musicSource.Stop();
            else if (_game.IsPaused) _musicSource.Pause();
            else _musicSource.UnPause();
        }
        private void Play(SoundCue cue)
        {
            int index = (int)cue;
            if (index < _clips.Length && _clips[index] != null) _effectsSource.PlayOneShot(_clips[index]);
        }
        private void Update()
        {
            if (!_game.IsPlaying || !_game.Player.Grounded || _game.Player.Speed < .2f) return;
            _stepDistance += _game.Player.Speed * Time.deltaTime;
            if (_stepDistance >= .8f) { _stepDistance = 0f; _effectsSource.PlayOneShot(_footstep, .15f); }
        }
    }
}

```

### Assets/Scripts/ES2/Collectibles/SugarCollectible.cs
```csharp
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

```

### Assets/Scripts/ES2/Game/Checkpoint.cs
```csharp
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

```

### Assets/Scripts/ES2/Game/CheckpointManager.cs
```csharp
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

```

### Assets/Scripts/ES2/Game/GameManager.cs
```csharp
using System;
using UnityEngine;
namespace AntJourney.ES2
{
    public enum SoundCue { Collect, Damage, Jump, Land, Checkpoint, Victory, Defeat, Button }
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Referencias obligatorias del nivel")]
        [SerializeField] private AntJourney.AntMovement _player;
        [SerializeField] private AntAnimationController _animation;
        [SerializeField] private AntJourney.CameraFollow _camera;
        [SerializeField] private Transform _goal;
        [SerializeField] private GameTimer _timer;
        [SerializeField] private LivesManager _lives;
        [SerializeField] private CheckpointManager _checkpoints;
        [SerializeField] private ScoreManager _scores;
        [SerializeField] private GameObject[] _collectibles;
        [SerializeField] private AntJourney.MovingPlatform[] _platforms;
        private UnityEngine.InputSystem.InputAction _pauseAction, _restartAction;
        private bool _damagePending, _fallPending, _winPending, _timeoutPending, _restartPending;
        public AntJourney.GameState State { get; private set; } = AntJourney.GameState.Playing;
        public bool IsPaused { get; private set; }
        public bool IsPlaying => State == AntJourney.GameState.Playing && !IsPaused;
        public int Lives => _lives.Lives;
        public int Crumbs { get; private set; }
        public int TotalCrumbs => _collectibles.Length;
        public AntJourney.AntMovement Player => _player;
        public GameTimer Timer => _timer;
        public ScoreManager Scores => _scores;
        public CheckpointManager Checkpoints => _checkpoints;
        public bool Invulnerable => _lives.Invulnerable;
        public bool TimedOut { get; private set; }
        public event Action Changed;
        public event Action Restarted;
        public event Action<SoundCue> SoundRequested;
        private void Awake()
        {
            _pauseAction = new UnityEngine.InputSystem.InputAction("Pause", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/escape");
            _restartAction = new UnityEngine.InputSystem.InputAction("Restart", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/r");
            _pauseAction.performed += OnPause;
            _restartAction.performed += OnRestart;
        }
        private void OnEnable()
        {
            _pauseAction.Enable(); _restartAction.Enable();
            _player.Fell += OnFall; _player.Jumped += OnJump; _player.Landed += OnLand; _timer.Expired += OnTimeout;
        }
        private void OnDisable()
        {
            _pauseAction.Disable(); _restartAction.Disable();
            _player.Fell -= OnFall; _player.Jumped -= OnJump; _player.Landed -= OnLand; _timer.Expired -= OnTimeout;
        }
        private void OnDestroy() { _pauseAction.Dispose(); _restartAction.Dispose(); Time.timeScale = 1f; }
        private void Start() { RestartGame(); }
        private void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext context) { TogglePause(); }
        private void OnRestart(UnityEngine.InputSystem.InputAction.CallbackContext context) { _restartPending = true; }
        private void OnFall() { if (IsPlaying) _fallPending = true; }
        private void OnJump() { SoundRequested?.Invoke(SoundCue.Jump); }
        private void OnLand() { if (IsPlaying) SoundRequested?.Invoke(SoundCue.Land); }
        private void OnTimeout() { _timeoutPending = true; }
        public void RequestDamage() { if (IsPlaying && !_lives.Invulnerable) _damagePending = true; }
        public void RequestWin() { if (IsPlaying) _winPending = true; }
        private void LateUpdate()
        {
            if (_restartPending) { RestartGame(); return; }
            if (!IsPlaying) return;
            if (_timeoutPending) { TimedOut = true; Finish(AntJourney.GameState.Lost); return; }
            if (_damagePending || _fallPending)
            {
                bool damaged = _lives.TryDamage(_fallPending);
                _damagePending = _fallPending = false;
                if (damaged)
                {
                    _winPending = false;
                    SoundRequested?.Invoke(SoundCue.Damage);
                    if (Lives == 0) { Finish(AntJourney.GameState.Lost); return; }
                    _player.Teleport(_checkpoints.Position, _checkpoints.Rotation);
                    _animation.ResetAnimation();
                    _camera.Snap();
                    Changed?.Invoke();
                }
            }
            if (_winPending) { _winPending = false; Finish(AntJourney.GameState.Won); }
        }
        public bool Collect(GameObject crumb)
        {
            if (!IsPlaying || !crumb.activeSelf) return false;
            crumb.SetActive(false); Crumbs++; SoundRequested?.Invoke(SoundCue.Collect); Changed?.Invoke(); return true;
        }
        public bool ActivateCheckpoint(int index)
        {
            if (!IsPlaying || !_checkpoints.Activate(index)) return false;
            SoundRequested?.Invoke(SoundCue.Checkpoint); Changed?.Invoke(); return true;
        }
        private void Finish(AntJourney.GameState state)
        {
            State = state; _timer.Running = false; _player.SetControl(false);
            foreach (var p in _platforms) p.Running = false;
            if (state == AntJourney.GameState.Won)
            {
                _player.FaceTarget(_goal.position); _animation.Celebrate(); _scores.RecordVictory(_timer.Elapsed);
                SoundRequested?.Invoke(SoundCue.Victory);
            }
            else SoundRequested?.Invoke(SoundCue.Defeat);
            Changed?.Invoke();
        }
        public void TogglePause()
        {
            if (State != AntJourney.GameState.Playing) return;
            IsPaused = !IsPaused; Time.timeScale = IsPaused ? 0f : 1f;
            _timer.Running = !IsPaused; _player.SetControl(!IsPaused);
            SoundRequested?.Invoke(SoundCue.Button); Changed?.Invoke();
        }
        public void RestartGame()
        {
            Time.timeScale = 1f; IsPaused = false; State = AntJourney.GameState.Playing;
            _damagePending = _fallPending = _winPending = _timeoutPending = _restartPending = TimedOut = false;
            Crumbs = 0; _lives.ResetLives(); _checkpoints.ResetCheckpoints(); _scores.BeginAttempt();
            foreach (var c in _collectibles) c.SetActive(true);
            foreach (var p in _platforms) p.ResetPlatform();
            _player.Teleport(_checkpoints.Position, _checkpoints.Rotation); _player.SetControl(true);
            _animation.ResetAnimation(); _camera.Snap(); _timer.Begin(); Restarted?.Invoke(); Changed?.Invoke();
        }
        public void ReturnToMenu() { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); }
    }
}

```

### Assets/Scripts/ES2/Game/GameTimer.cs
```csharp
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

```

### Assets/Scripts/ES2/Game/LivesManager.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class LivesManager : MonoBehaviour
    {
        [SerializeField] private int _startingLives = 3;
        [SerializeField] private float _invulnerabilityDuration = 1.4f;
        private float _protectedUntil;
        public int Lives { get; private set; }
        public bool Invulnerable => Time.time < _protectedUntil;
        public bool TryDamage(bool fallIntoVoid = false)
        {
            if (Lives <= 0 || (Invulnerable && !fallIntoVoid)) return false;
            Lives--;
            Protect();
            return true;
        }
        public void Protect() { _protectedUntil = Time.time + _invulnerabilityDuration; }
        public void ResetLives() { Lives = _startingLives; Protect(); }
    }
}

```

### Assets/Scripts/ES2/Game/ScoreManager.cs
```csharp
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

```

### Assets/Scripts/ES2/Game/SugarGoal.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class SugarGoal : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.RequestWin();
        }
    }
}

```

### Assets/Scripts/ES2/Obstacles/HazardZone.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    [RequireComponent(typeof(Collider))]
    public sealed class HazardZone : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        private void OnTriggerEnter(Collider other) { Touch(other); }
        private void OnTriggerStay(Collider other) { Touch(other); }
        private void Touch(Collider other)
        {
            if (other.gameObject == _game.Player.gameObject) _game.RequestDamage();
        }
    }
}

```

### Assets/Scripts/ES2/Obstacles/InsecticideSprayer.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class InsecticideSprayer : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private Transform _hand;
        [SerializeField] private GameObject _cloud;
        [SerializeField] private GameObject _hazardZone;
        [SerializeField] private AudioSource _sprayAudio;
        [SerializeField] private Renderer _indicator;
        [SerializeField] private float _sprayDuration = 3f;
        [SerializeField] private float _restDuration = 5f;
        [SerializeField] private float _betweenCycles = 0f;
        private float _elapsed;
        private Quaternion _restRotation;
        private MaterialPropertyBlock _block;
        public bool Spraying { get; private set; }
        private void Awake() { _restRotation = _hand.localRotation; _block = new MaterialPropertyBlock(); }
        private void OnEnable() { _game.Restarted += ResetCycle; }
        private void OnDisable() { _game.Restarted -= ResetCycle; _sprayAudio.Stop(); }
        private void Update()
        {
            if (_game.IsPaused) { _sprayAudio.Pause(); return; }
            if (!_game.IsPlaying) { if (Spraying) SetSpray(false); return; }
            if (Spraying && !_sprayAudio.isPlaying) _sprayAudio.UnPause();
            _elapsed += Time.deltaTime;
            float duration = Spraying ? _sprayDuration : _restDuration + _betweenCycles;
            if (_elapsed >= Mathf.Max(.1f, duration)) { _elapsed = 0f; SetSpray(!Spraying); }
            Quaternion target = _restRotation * Quaternion.Euler(Spraying ? -12f : 0f, 0f, Spraying ? Mathf.Sin(Time.time * 8f) * 2f : 0f);
            _hand.localRotation = Quaternion.Slerp(_hand.localRotation, target, Time.deltaTime * 6f);
            if (Spraying) _cloud.transform.localScale = Vector3.one * (1f + .07f * Mathf.Sin(Time.time * 5f));
        }
        private void SetSpray(bool active)
        {
            Spraying = active; _cloud.SetActive(active); _hazardZone.SetActive(active);
            if (active) _sprayAudio.Play(); else _sprayAudio.Stop();
            _block.SetColor("_BaseColor", active ? new Color(1f,.2f,.1f) : new Color(.15f,.9f,.3f));
            _indicator.SetPropertyBlock(_block);
        }
        public void ResetCycle() { _elapsed = 0f; SetSpray(false); _hand.localRotation = _restRotation; }
    }
}

```

### Assets/Scripts/ES2/Player/AntAnimationController.cs
```csharp
using UnityEngine;

namespace AntJourney.ES2
{
    public sealed class AntAnimationController : MonoBehaviour
    {
        [SerializeField] private AntJourney.AntMovement _movement;
        [SerializeField] private Animator _animator;
        private bool _victorious;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Ground = Animator.StringToHash("IsGrounded");
        private static readonly int Jump = Animator.StringToHash("IsJumping");
        private static readonly int Fall = Animator.StringToHash("IsFalling");
        private static readonly int Run = Animator.StringToHash("IsRunning");
        private static readonly int Victory = Animator.StringToHash("IsVictorious");
        private static readonly int Cadence = Animator.StringToHash("Cadence");
        private void Update()
        {
            _animator.SetFloat(Speed, _movement.Speed, .08f, Time.deltaTime);
            _animator.SetBool(Ground, _movement.Grounded);
            _animator.SetBool(Jump, !_movement.Grounded && _movement.VerticalSpeed > 0f);
            _animator.SetBool(Fall, !_movement.Grounded && _movement.VerticalSpeed <= 0f);
            _animator.SetBool(Run, _movement.Running && _movement.Speed > .2f);
            _animator.SetBool(Victory, _victorious);
            // Cada ciclo recorre aproximadamente 1.5 unidades: las patas no patinan al acelerar.
            _animator.SetFloat(Cadence, Mathf.Clamp(_movement.Speed / (_movement.Running ? 6f : 4f), .2f, 1.5f));
        }
        public void Celebrate() { _victorious = true; _animator.SetBool(Victory, true); }
        public void ResetAnimation()
        {
            _victorious = false;
            _animator.Rebind();
            _animator.Play("Idle", 0, 0f);
            _animator.Update(0f);
        }
    }
}

```

### Assets/Scripts/ES2/Testing/StandaloneSmokeTest.cs
```csharp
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

```

### Assets/Scripts/ES2/UI/DefeatScreen.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class DefeatScreen : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMPro.TMP_Text _summary;
        [SerializeField] private UnityEngine.UI.Button _retryButton, _menuButton;
        private void OnEnable()
        {
            _game.Changed += Refresh; _retryButton.onClick.AddListener(_game.RestartGame); _menuButton.onClick.AddListener(_game.ReturnToMenu);
        }
        private void Start() { Refresh(); }
        private void OnDisable()
        {
            _game.Changed -= Refresh; _retryButton.onClick.RemoveListener(_game.RestartGame); _menuButton.onClick.RemoveListener(_game.ReturnToMenu);
        }
        private void Refresh()
        {
            bool lost = _game.State == AntJourney.GameState.Lost; _panel.SetActive(lost);
            if (lost) _summary.text = (_game.TimedOut ? "Se agotó el tiempo." : "Se agotaron las vidas.") + "\nTiempo: " + GameTimer.Format(_game.Timer.Elapsed) + "    Migas: " + _game.Crumbs + " / " + _game.TotalCrumbs;
        }
    }
}

```

### Assets/Scripts/ES2/UI/HUDManager.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class HUDManager : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private UnityEngine.UI.Image[] _lifeIcons;
        [SerializeField] private TMPro.TMP_Text _timerText;
        [SerializeField] private TMPro.TMP_Text _crumbsText;
        [SerializeField] private TMPro.TMP_Text _checkpointText;
        [SerializeField] private UnityEngine.UI.Image _damageFlash;
        private int _previousLives = 3, _previousCrumbs, _previousCheckpoint;
        private float _flash, _punch;
        private void OnEnable() { _game.Changed += Refresh; }
        private void Start() { Refresh(); }
        private void OnDisable() { _game.Changed -= Refresh; }
        private void Refresh()
        {
            if (_game.Lives < _previousLives) _flash = .4f;
            if (_game.Crumbs != _previousCrumbs) _punch = .22f;
            for (int i = 0; i < _lifeIcons.Length; i++) _lifeIcons[i].color = i < _game.Lives ? new Color(.75f,.25f,.12f) : new Color(.45f,.4f,.35f,.25f);
            _crumbsText.text = "MIGAS\n" + _game.Crumbs + " / " + _game.TotalCrumbs;
            _checkpointText.text = "CHECKPOINT " + _game.Checkpoints.CurrentIndex + " / 4";
            if (_game.Checkpoints.CurrentIndex > _previousCheckpoint) _checkpointText.text += "  ¡ACTIVADO!";
            _previousLives = _game.Lives; _previousCrumbs = _game.Crumbs; _previousCheckpoint = _game.Checkpoints.CurrentIndex;
        }
        private void Update()
        {
            _timerText.text = "TIEMPO " + GameTimer.Format(_game.Timer.Elapsed) + "\nLÍMITE " + GameTimer.Format(_game.Timer.Remaining);
            _flash = Mathf.Max(0f, _flash - Time.unscaledDeltaTime);
            _punch = Mathf.Max(0f, _punch - Time.unscaledDeltaTime);
            _damageFlash.color = new Color(.9f,.08f,.04f,_flash * .55f);
            _crumbsText.transform.localScale = Vector3.one * (1f + Mathf.Sin(_punch / .22f * Mathf.PI) * .1f);
        }
    }
}

```

### Assets/Scripts/ES2/UI/LeaderboardUI.cs
```csharp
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

```

### Assets/Scripts/ES2/UI/MainMenuController.cs
```csharp
using System.Collections;
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button _startButton, _exitButton;
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _buttonClip;
        private void OnEnable() { _startButton.onClick.AddListener(StartGame); _exitButton.onClick.AddListener(ExitGame); }
        private void OnDisable() { _startButton.onClick.RemoveListener(StartGame); _exitButton.onClick.RemoveListener(ExitGame); }
        private void StartGame() { StartCoroutine(LoadLevel()); }
        private IEnumerator LoadLevel()
        {
            _startButton.interactable = false; _audio.PlayOneShot(_buttonClip); Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(.1f);
            UnityEngine.SceneManagement.SceneManager.LoadScene("GameLevel");
        }
        private void ExitGame()
        {
            _audio.PlayOneShot(_buttonClip);
#if UNITY_EDITOR
            Debug.Log("SALIR: en el ejecutable cierra la aplicación. El editor permanece abierto para seguir probando.");
#else
            Application.Quit();
#endif
        }
    }
}

```

### Assets/Scripts/ES2/UI/PauseMenu.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private GameObject _panel;
        [SerializeField] private UnityEngine.UI.Button _continueButton, _restartButton, _menuButton;
        private void OnEnable()
        {
            _game.Changed += Refresh;
            _continueButton.onClick.AddListener(_game.TogglePause);
            _restartButton.onClick.AddListener(_game.RestartGame);
            _menuButton.onClick.AddListener(_game.ReturnToMenu);
        }
        private void Start() { Refresh(); }
        private void OnDisable()
        {
            _game.Changed -= Refresh;
            _continueButton.onClick.RemoveListener(_game.TogglePause);
            _restartButton.onClick.RemoveListener(_game.RestartGame);
            _menuButton.onClick.RemoveListener(_game.ReturnToMenu);
        }
        private void Refresh() { _panel.SetActive(_game.IsPaused); }
    }
}

```

### Assets/Scripts/ES2/UI/VictoryScreen.cs
```csharp
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class VictoryScreen : MonoBehaviour
    {
        [SerializeField] private GameManager _game;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMPro.TMP_Text _summary;
        [SerializeField] private UnityEngine.UI.Button _retryButton, _menuButton;
        private void OnEnable()
        {
            _game.Changed += Refresh; _retryButton.onClick.AddListener(_game.RestartGame); _menuButton.onClick.AddListener(_game.ReturnToMenu);
        }
        private void Start() { Refresh(); }
        private void OnDisable()
        {
            _game.Changed -= Refresh; _retryButton.onClick.RemoveListener(_game.RestartGame); _menuButton.onClick.RemoveListener(_game.ReturnToMenu);
        }
        private void Refresh()
        {
            bool won = _game.State == AntJourney.GameState.Won;
            _panel.SetActive(won);
            if (won) _summary.text = "Tiempo: " + GameTimer.Format(_game.Timer.Elapsed) + "    Mejor: " + GameTimer.Format(_game.Scores.Best) + "\nMigas: " + _game.Crumbs + " / " + _game.TotalCrumbs + (_game.Scores.NewRecord ? "\n¡NUEVO RÉCORD PERSONAL!" : "");
        }
    }
}

```

### Assets/Scripts/Player/AntMovement.cs
```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AntJourney
{
    [RequireComponent(typeof(CharacterController), typeof(AntJump))]
    public sealed class AntMovement : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Transform _visual;
        [Header("Movimiento")]
        [SerializeField] private float _walkSpeed = 4f;
        [SerializeField] private float _runSpeed = 6f;
        [SerializeField] private float _acceleration = 18f;
        [SerializeField] private float _turnSpeed = 12f;
        [SerializeField] private float _fallHeight = -7f;
        [SerializeField] private LayerMask _groundMask = 1;
        [SerializeField, Range(0f, 1f)] private float _airControl = .45f;
        private CharacterController _controller;
        private AntJump _jump;
        private UnityEngine.InputSystem.InputAction _moveAction, _jumpAction, _runAction;
        private Vector2 _input;
        private Vector3 _velocity;
        private bool _jumpRequested, _running, _controlEnabled = true, _fallReported;
        private Transform _support;
        private Vector3 _supportPosition;
        public event Action Jumped;
        public event Action Fell;
        public event Action Landed;
        public bool Grounded { get; private set; }
        public bool ControlEnabled => _controlEnabled;
        public float Speed { get; private set; }
        public float VerticalSpeed => _jump.VerticalSpeed;
        public bool Running => _running;

        public void FaceTarget(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;
            if (_visual != null && direction.sqrMagnitude > .01f) _visual.rotation = Quaternion.LookRotation(direction);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _jump = GetComponent<AntJump>();
            _moveAction = new UnityEngine.InputSystem.InputAction("Move", UnityEngine.InputSystem.InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _jumpAction = new UnityEngine.InputSystem.InputAction("Jump", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/space");
            _runAction = new UnityEngine.InputSystem.InputAction("Run", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/leftShift");
            _moveAction.performed += ReadMovement;
            _moveAction.canceled += ReadMovement;
            _jumpAction.performed += RequestJump;
            _runAction.performed += ReadRun;
            _runAction.canceled += ReadRun;
        }
        private void OnEnable() { _moveAction.Enable(); _jumpAction.Enable(); _runAction.Enable(); }
        private void OnDisable() { _moveAction.Disable(); _jumpAction.Disable(); _runAction.Disable(); }
        private void OnDestroy() { _moveAction.Dispose(); _jumpAction.Dispose(); _runAction.Dispose(); }
        private void ReadMovement(UnityEngine.InputSystem.InputAction.CallbackContext context) { _input = context.ReadValue<Vector2>(); }
        private void RequestJump(UnityEngine.InputSystem.InputAction.CallbackContext context) { if (_controlEnabled) _jumpRequested = true; }
        private void ReadRun(UnityEngine.InputSystem.InputAction.CallbackContext context) { _running = context.ReadValueAsButton(); }

        private void Update()
        {
            if (!_controlEnabled || Time.deltaTime <= 0f) { Speed = 0f; return; }
            bool wasGrounded = Grounded;
            // Aplicar primero el desplazamiento del suelo: no se emparenta el jugador.
            if (_support != null && _jump.VerticalSpeed <= 0f)
                _controller.Move(_support.position - _supportPosition);
            bool hitGround = Physics.SphereCast(transform.position + Vector3.up * .3f, .24f, Vector3.down, out RaycastHit hit, .15f, _groundMask, QueryTriggerInteraction.Ignore);
            Grounded = (_controller.isGrounded || hitGround) && _jump.VerticalSpeed <= 0f;
            if (Grounded && !wasGrounded) Landed?.Invoke();
            _support = Grounded && hitGround ? hit.collider.transform : null;
            if (_support != null) _supportPosition = _support.position;
            bool jumped = _jump.Step(Grounded, _jumpRequested, Time.deltaTime);
            _jumpRequested = false;
            if (jumped) { _support = null; Grounded = false; Jumped?.Invoke(); }
            Vector3 direction = Vector3.ClampMagnitude(new Vector3(_input.x, 0f, _input.y), 1f);
            _velocity = Vector3.MoveTowards(_velocity, direction * (_running ? _runSpeed : _walkSpeed), _acceleration * (Grounded ? 1f : _airControl) * Time.deltaTime);
            if (_visual != null && direction.sqrMagnitude > .01f)
                _visual.rotation = Quaternion.Slerp(_visual.rotation, Quaternion.LookRotation(direction), _turnSpeed * Time.deltaTime);
            Vector3 before = transform.position;
            CollisionFlags flags = _controller.Move((_velocity + Vector3.up * _jump.VerticalSpeed) * Time.deltaTime);
            Vector3 actual = transform.position - before;
            actual.y = 0f;
            Speed = actual.magnitude / Time.deltaTime;
            if ((flags & CollisionFlags.Above) != 0) _jump.HitCeiling();
            if (transform.position.y < _fallHeight && !_fallReported) { _fallReported = true; Fell?.Invoke(); }
        }
        public void SetControl(bool enabled)
        {
            _controlEnabled = enabled;
            _velocity = Vector3.zero;
            _jumpRequested = false;
        }
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _velocity = Vector3.zero;
            _support = null;
            _fallReported = false;
            _jumpRequested = false;
            _jump.ResetJump();
            if (_visual != null) _visual.rotation = rotation;
            Physics.SyncTransforms();
        }
    }
}

```

### Assets/Scripts/Player/AntJump.cs
```csharp
using UnityEngine;

namespace AntJourney
{
    public sealed class AntJump : MonoBehaviour
    {
        [Header("Salto y gravedad")]
        [SerializeField] private float _jumpHeight = 1.8f;
        [SerializeField] private float _gravity = -20f;
        [SerializeField] private float _terminalSpeed = -35f;
        private float _verticalSpeed;
        public float VerticalSpeed => _verticalSpeed;

        public bool Step(bool grounded, bool jumpRequested, float deltaTime)
        {
            if (grounded && _verticalSpeed < 0f) _verticalSpeed = -2f;
            bool jumped = grounded && jumpRequested;
            if (jumped) _verticalSpeed = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            _verticalSpeed = Mathf.Max(_terminalSpeed, _verticalSpeed + _gravity * deltaTime);
            return jumped;
        }

        public void HitCeiling() { if (_verticalSpeed > 0f) _verticalSpeed = 0f; }
        public void ResetJump() { _verticalSpeed = 0f; }
    }
}

```

### Assets/Scripts/Camera/CameraFollow.cs
```csharp
using UnityEngine;

namespace AntJourney
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 5f, -8f);
        [SerializeField] private Vector3 _lookOffset = new Vector3(0f, .7f, 2.5f);
        [SerializeField] private float _smoothTime = .16f;
        private Vector3 _velocity;
        private void Start() { Snap(); }
        private void LateUpdate()
        {
            if (_target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, _target.position + _offset, ref _velocity, _smoothTime);
            transform.LookAt(_target.position + _lookOffset);
        }
        public void Snap()
        {
            if (_target == null) return;
            _velocity = Vector3.zero;
            transform.position = _target.position + _offset;
            transform.LookAt(_target.position + _lookOffset);
        }
    }
}

```

### Assets/Scripts/Platforms/MovingPlatform.cs
```csharp
using UnityEngine;

namespace AntJourney
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [Header("Recorrido en coordenadas del mundo")]
        [SerializeField] private Vector3 _pointA = new Vector3(1f, .5f, 20f);
        [SerializeField] private Vector3 _pointB = new Vector3(1f, .5f, 23f);
        [SerializeField] private float _speed = 1.2f;
        private bool _towardsB = true;
        private Rigidbody _body;
        public bool Running { get; set; } = true;
        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
        }
        private void Update()
        {
            if (!Running) return;
            Vector3 target = _towardsB ? _pointB : _pointA;
            // El CharacterController se mueve en Update; ambos usan el mismo reloj.
            _body.position = Vector3.MoveTowards(_body.position, target, _speed * Time.deltaTime);
            Physics.SyncTransforms();
            if ((_body.position - target).sqrMagnitude < .0001f) _towardsB = !_towardsB;
        }
        public void ResetPlatform()
        {
            _towardsB = true;
            transform.position = _pointA;
            if (_body != null) _body.position = _pointA;
            Running = true;
            Physics.SyncTransforms();
        }
    }
}

```

### Assets/Editor/AntJourneyBuildVerification.cs
```csharp
using UnityEditor;
using UnityEngine;

internal static class AntJourneyBuildVerification
{
    [MenuItem("AntJourney/Verificar ejecutable Windows")]
    private static void Launch()
    {
        string folder = System.IO.Path.GetFullPath("Builds/AntJourney_ES2");
        string executable = System.IO.Path.Combine(folder, "AntJourney.exe");
        if (!System.IO.File.Exists(executable)) { Debug.LogError("No existe el ejecutable: " + executable); return; }
        var info = new System.Diagnostics.ProcessStartInfo
        {
            FileName = executable,
            Arguments = "--ant-smoke-test --ant-results=\"" + System.IO.Path.Combine(folder, "SmokeResult.json") + "\" -logFile \"" + System.IO.Path.Combine(folder, "PlayerSmoke.log") + "\" -screen-width 1280 -screen-height 720 -popupwindow",
            WorkingDirectory = folder,
            UseShellExecute = false
        };
        var process = System.Diagnostics.Process.Start(info);
        SessionState.SetInt("AntJourney.SmokePID", process.Id);
        Debug.Log("Ejecutable iniciado fuera del editor. PID=" + process.Id);
    }

    [MenuItem("AntJourney/Leer resultado Windows")]
    private static void ReadResult()
    {
        string path = System.IO.Path.GetFullPath("Builds/AntJourney_ES2/SmokeResult.json");
        Debug.Log(System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : "Resultado del ejecutable todavía no disponible.");
    }
}

```
