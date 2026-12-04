# Ajustes de audio y cámaras — Ant's Journey

## Escenas actualizadas
- `Assets/Scenes/MainMenu.unity`: botón AJUSTES en el menú principal.
- `Assets/game.unity`: el mismo sistema en la copia de menú actualmente usada en el proyecto.
- `Assets/Scenes/GameLevel.unity`: AJUSTES dentro de la pausa y dos perspectivas sobre el mismo personaje.

Se conservaron AntJump, los colliders, vidas, checkpoints, cronómetro y los clips de audio. Tras detectar el problema de orientación y elegir el usuario WASD + ratón, se adaptó AntMovement para usar la mirada como referencia estable. Se conservaron los volúmenes de balance de cada AudioSource. No se instaló ni cambió Cinemachine: se mantiene la cámara personalizada existente.

## 1. AudioMixer y grupos
Asset: `Assets/Audio/AntJourneySettings.mixer`.

En Unity 6.6 la creación manual está en **Assets → Create → Audio → Audio Mixer**. El mixer configurado tiene Master con dos hijos:
- Music: salida de MusicSource.
- SFX: EffectsSource, TanaxSprayer, sonidos del menú y sonidos de ajustes.

Cada grupo tiene su atenuación propia. Están expuestos `MusicVolume` y `SFXVolume`, enlazados a la atenuación de sus respectivos grupos. Ambos comienzan a 0 dB. Los sliders muestran 0–100%, convertido internamente a 0–1 y luego a decibelios: `20 * log10(volumen)`. El 0% se lleva a -80 dB.

El 100% significa que el mixer no atenúa el balance existente: música 0.16, efectos 0.55, spray 0.25 y botones 0.4. No se subieron los AudioSources a 1 ni se cambiaron clips.

## 2. Objetos y scripts
El prefab `Assets/Prefabs/UI/SettingsPanel.prefab` contiene un Canvas independiente, AudioSettingsManager, CameraSettingsManager, SettingsUI y AudioSource para el sonido de botón ya existente. Las instancias de escena se llaman SettingsRoot.

Archivos nuevos:
- `Assets/Scripts/Settings/AudioSettingsManager.cs`
- `Assets/Scripts/Settings/CameraSettingsManager.cs`
- `Assets/Scripts/Camera/CameraController.cs`
- `Assets/Scripts/UI/SettingsUI.cs`

Todos usan el namespace `AntJourney.Settings`.

Scripts existentes adaptados:
- `Assets/Scripts/Camera/CameraFollow.cs`: delega el seguimiento y Snap al CameraController opcional. Donde no está asignado, conserva el comportamiento anterior.
- `Assets/Scripts/ES2/Game/GameManager.cs`: sólo se agregó una integración de entrada de pausa para que ESC dentro de ajustes vuelva a pausa sin reanudar. Las reglas de juego y la lógica de vidas, tiempo y checkpoints permanecen intactas.

## 3. Inspector del audio
SettingsRoot/AudioSettingsManager:
- Mixer = AntJourneySettings.mixer.
- Music Parameter = MusicVolume.
- SFX Parameter = SFXVolume.

SettingsRoot/AudioSource:
- Output = SFX.
- Volume = 0.4.
- Play On Awake desactivado.

Los AudioSources de juego y menú ya están enrutados. Nuevos efectos deben usar SFX; nueva música debe usar Music.

## 4. Inspector de cámaras
En GameLevel/Main Camera permanecen Camera, AudioListener y CameraFollow. Se agregó CameraController. Hay una sola cámara física y un solo AudioListener, no dos controladores de personaje.

CameraFollow/Perspective Controller = Main Camera/CameraController.

CameraController:
- Player Root = AntPlayer.
- Orientation = AntPlayer/AntVisual: este es el transform que orienta el movimiento existente.
- Eyes = FirstPersonEyeAnchor, hijo de Head y colocado entre los ojos.
- Settings = SettingsRoot/CameraSettingsManager.
- Third Person Distance = 3.2.
- Third Person Height = 1.6.
- Look Ahead = 0.7.
- Pivot Height = 0.65.
- Transition Duration = 0.4.
- Position Smooth Time = 0.09.
- Rotation Damping = 14.
- Collision Radius = 0.12.
- Collision Padding = 0.025.
- Obstacle Mask = Default.

Primera persona sigue la posición de los ojos y la orientación de AntVisual. El cuerpo se oculta sólo para renderizado cuando la cámara entra en él; física y Animator siguen funcionando. Tercera persona usa cero desplazamiento lateral y se coloca detrás de la orientación de la hormiga, cerca y por encima. Mira hacia delante y abajo de forma moderada.

Se utilizan SphereCast tanto desde el pivote hasta el destino como sobre el desplazamiento de la cámara. Esto protege también la primera persona cuando la cabeza sobresale del CharacterController. Si una pared obliga a acercar mucho la cámara, se evita que el cuerpo tape la vista.

No hacen falta Tags ni Layers nuevos. Se conservan jugador Ignore Raycast y obstáculos Default. Los triggers no bloquean la cámara.

### Movimiento corregido: WASD + ratón
Antes, WASD se calculaba en ejes globales mientras la cámara seguía el giro del personaje. Esto hacía que W/S/A/D dejaran de corresponder con lo que se veía. Ahora la mirada tiene un yaw independiente y WASD usa sus direcciones horizontales. A/D desplazan lateralmente y S retrocede sin girar por sí solos la cámara; el ratón gira la mirada. No existe realimentación entre strafe y rotación de cámara.

- AntPlayer/AntMovement → View Controller = Main Camera/CameraController.
- Main Camera/CameraController → Movement = AntPlayer/AntMovement.
- Mouse Sensitivity = 0.12 grados por píxel; Minimum Pitch = -25; Maximum Pitch = 60. Ajustables en Inspector.
- El cursor se captura durante la partida y se libera inmediatamente al pausar o finalizar, para poder usar los botones.
- En escenas antiguas sin View Controller, se conserva el movimiento global anterior.
- `Assets/game.unity` es un menú: MenuAnt es decorativa. Para probar el personaje, pulsar INICIAR JUEGO o abrir GameLevel.unity; en el editor, dar foco a Game View.

## 5. Conexión del panel
SettingsRoot/SettingsUI:
- Audio Settings y Camera Settings = componentes del propio SettingsRoot.
- Panel = SettingsPanelGroup, que contiene oscurecimiento de fondo y ventana.
- Return Panel = MainMenuPanel en los menús; PausePanel en GameLevel.
- Open Button = SettingsButton del menú correspondiente.
- Save, Back y Reset = SaveButton, BackButton y ResetButton del panel.
- Music/SFX Slider = MusicSlider y SfxSlider, Min 0, Max 100, Whole Numbers activado.
- Porcentajes = MusicPercentage y SfxPercentage.
- Selector = FirstPersonToggle y ThirdPersonToggle, dentro del mismo ToggleGroup.
- Status = texto Status.
- UI Audio = AudioSource de SettingsRoot.
- Button Clip = `Assets/Audio/ES2/Button.wav`.
- Game = GameSystems/GameManager sólo en GameLevel; dejar vacío en los dos menús.

Las referencias ya están conectadas en las tres escenas. Si se arrastra el prefab a otra escena, asignar Open Button y Return Panel; en un nivel pausado, también Game y las referencias del CameraController. El prefab no debe instalar otro EventSystem: se reutiliza el existente.

El Canvas es Screen Space Overlay con sorting order 30, CanvasScaler 1280 × 720 y Match 0.5. Se reutilizan la tipografía y los paneles redondeados del juego, con crema, marrón y blanco. Los menús se ampliaron sólo para acomodar AJUSTES, sin eliminar botones.

## 6. Guardar y cargar
Claves PlayerPrefs:
- AntJourney.Settings.MusicVolume: float 0–1, predeterminado 1.
- AntJourney.Settings.SfxVolume: float 0–1, predeterminado 1.
- AntJourney.Settings.CameraPerspective: int 0 primera persona / 1 tercera persona, predeterminado 1.

El audio se carga y aplica al iniciar la escena. Los sliders cambian el mixer inmediatamente y actualizan PlayerPrefs en memoria. GUARDAR fuerza la escritura a disco; VOLVER también conserva los cambios. Al salir o cambiar de escena se conservan automáticamente. RESTABLECER aplica 100%, 100% y tercera persona, y guarda.

En pausa, el panel no reanuda el juego. El volumen se aplica inmediatamente; la perspectiva seleccionada espera a que se reanude. VOLVER o ESC regresa a PausePanel manteniendo Time.timeScale = 0. CONTINUAR reanuda y realiza la transición suavemente. Cambiar de perspectiva no reinicia el nivel.

## 7. Comprobación
Se añadieron pruebas opcionales que sólo se ejecutan con el argumento `--ant-settings-test`. La utilidad de editor `Assets/Editor/AntJourneySettingsVerification.cs` permite usar **AntJourney → Verificar ajustes Windows**. Compila MainMenu, GameLevel y game en `Builds/AntJourney_Settings`, inicia el ejecutable, prueba botones con ratón simulado, sliders, guardado, pausa, posiciones de cámaras y colisiones, y termina el proceso. No modifica Build Settings ni las mecánicas.

Informe previsto: `Builds/AntJourney_Settings/SettingsResult.json`. Capturas previstas: Settings_MainMenu.png, Camera_FirstPerson.png y Camera_ThirdPerson.png. Las preferencias de volumen y perspectiva se restauran al terminar la prueba.

Auditoría: cero referencias faltantes en ajustes, una instancia de ajustes, un EventSystem y un AudioListener por escena. La nueva prueba independiente en `Builds/AntJourney_Settings/SettingsResult.json` completó **43 comprobaciones** con `success: true` y sin errores. Incluye W/S/A/D correctos en ambas perspectivas, strafe sin giro de cámara, diagonal a aproximadamente 4 unidades/s, giro de mirada de 90 grados mediante ratón y avance W en esa nueva dirección, además de audio, guardar/cargar, menús, pausa y protección frente a muros.

El ejecutable está en `Builds/AntJourney_Settings/AntJourney.exe`. Fue recompilado tras corregir el movimiento. Se mantienen advertencias de shaders de paquetes existentes. Las capturas están en la carpeta del ejecutable y en `Assets/AntJourney/Documentation`; queda pendiente la revisión visual manual y una partida completa del recorrido. Estas comprobaciones no equivalen a haber completado todo el laberinto.

## Código completo
Los siguientes fuentes son copias de los archivos reales; modificar los .cs originales, no esta copia documental.

### Assets/Scripts/Settings/AudioSettingsManager.cs
```csharp
using System;
using UnityEngine;

namespace AntJourney.Settings
{
    [DefaultExecutionOrder(-1000)]
    public sealed class AudioSettingsManager : MonoBehaviour
    {
        public const string MusicKey = "AntJourney.Settings.MusicVolume";
        public const string SfxKey = "AntJourney.Settings.SfxVolume";
        [SerializeField] private UnityEngine.Audio.AudioMixer _mixer;
        [SerializeField] private string _musicParameter = "MusicVolume";
        [SerializeField] private string _sfxParameter = "SFXVolume";
        private float _musicVolume = 1f, _sfxVolume = 1f;
        private bool _loaded;
        public event Action Changed;
        public float MusicVolume { get { LoadOnce(); return _musicVolume; } }
        public float SfxVolume { get { LoadOnce(); return _sfxVolume; } }
        public UnityEngine.Audio.AudioMixer Mixer => _mixer;
        private void Awake() { LoadOnce(); }
        // AudioMixer.SetFloat se aplica en Start, no durante Awake.
        private void Start() { Apply(); }
        private void OnApplicationQuit() { Save(); }
        private void OnDestroy() { if (_loaded) Save(); }
        private static float ValidVolume(float value) { return float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp01(value); }
        private void LoadOnce()
        {
            if (_loaded) return;
            _loaded = true;
            _musicVolume = ValidVolume(PlayerPrefs.GetFloat(MusicKey, 1f));
            _sfxVolume = ValidVolume(PlayerPrefs.GetFloat(SfxKey, 1f));
        }
        public static float ToDecibels(float volume) { return volume <= 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(volume)); }
        private void Apply()
        {
            if (!_mixer.SetFloat(_musicParameter, ToDecibels(_musicVolume))) Debug.LogError("Falta el parámetro MusicVolume del mixer.", this);
            if (!_mixer.SetFloat(_sfxParameter, ToDecibels(_sfxVolume))) Debug.LogError("Falta el parámetro SFXVolume del mixer.", this);
        }
        public void SetMusicVolume(float value)
        {
            LoadOnce(); _musicVolume = ValidVolume(value);
            PlayerPrefs.SetFloat(MusicKey, _musicVolume); Apply(); Changed?.Invoke();
        }
        public void SetSfxVolume(float value)
        {
            LoadOnce(); _sfxVolume = ValidVolume(value);
            PlayerPrefs.SetFloat(SfxKey, _sfxVolume); Apply(); Changed?.Invoke();
        }
        public void ResetDefaults() { SetMusicVolume(1f); SetSfxVolume(1f); }
        public void Save()
        {
            LoadOnce(); PlayerPrefs.SetFloat(MusicKey, _musicVolume); PlayerPrefs.SetFloat(SfxKey, _sfxVolume); PlayerPrefs.Save();
        }
    }
}

```

### Assets/Scripts/Settings/CameraSettingsManager.cs
```csharp
using System;
using UnityEngine;

namespace AntJourney.Settings
{
    public enum CameraPerspective { FirstPerson = 0, ThirdPerson = 1 }

    [DefaultExecutionOrder(-1000)]
    public sealed class CameraSettingsManager : MonoBehaviour
    {
        public const string PreferenceKey = "AntJourney.Settings.CameraPerspective";
        private CameraPerspective _selected = CameraPerspective.ThirdPerson;
        private bool _loaded;
        public event Action<CameraPerspective> Changed;
        public CameraPerspective Selected { get { LoadOnce(); return _selected; } }
        private void Awake() { LoadOnce(); }
        private void LoadOnce()
        {
            if (_loaded) return;
            _loaded = true;
            int value = PlayerPrefs.GetInt(PreferenceKey, (int)CameraPerspective.ThirdPerson);
            _selected = value == 0 ? CameraPerspective.FirstPerson : CameraPerspective.ThirdPerson;
        }
        public void Select(CameraPerspective perspective)
        {
            LoadOnce(); _selected = perspective == CameraPerspective.FirstPerson ? CameraPerspective.FirstPerson : CameraPerspective.ThirdPerson;
            PlayerPrefs.SetInt(PreferenceKey, (int)_selected); Changed?.Invoke(_selected);
        }
        public void ResetDefault() { Select(CameraPerspective.ThirdPerson); }
        public void Save() { LoadOnce(); PlayerPrefs.SetInt(PreferenceKey, (int)_selected); PlayerPrefs.Save(); }
        private void OnApplicationQuit() { Save(); }
        private void OnDestroy() { if (_loaded) Save(); }
    }
}

```

### Assets/Scripts/Camera/CameraController.cs
```csharp
using UnityEngine;

namespace AntJourney.Settings
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-50)]
    public sealed class CameraController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Transform _playerRoot;
        [SerializeField] private Transform _orientation;
        [SerializeField] private Transform _eyes;
        [SerializeField] private CameraSettingsManager _settings;
        [SerializeField] private AntJourney.AntMovement _movement;
        [Header("Mirada con ratón")]
        [SerializeField] private float _mouseSensitivity = .12f;
        [SerializeField] private float _minimumPitch = -25f;
        [SerializeField] private float _maximumPitch = 60f;
        [Header("Tercera persona, sin desplazamiento lateral")]
        [SerializeField] private float _thirdPersonDistance = 3.2f;
        [SerializeField] private float _thirdPersonHeight = 1.6f;
        [SerializeField] private float _lookAhead = .7f;
        [SerializeField] private float _pivotHeight = .65f;
        [Header("Suavidad y seguridad")]
        [SerializeField] private float _transitionDuration = .4f;
        [SerializeField] private float _positionSmoothTime = .09f;
        [SerializeField] private float _rotationDamping = 14f;
        [SerializeField] private float _collisionRadius = .12f;
        [SerializeField] private float _collisionPadding = .025f;
        [SerializeField] private LayerMask _obstacleMask = 1;
        private Camera _camera;
        private Renderer[] _renderers;
        private bool[] _originalRenderingOff;
        private Vector3 _velocity;
        private float _firstPersonWeight;
        private float _yaw, _pitch;
        private int _discardLookFrames;
        private UnityEngine.InputSystem.InputAction _lookAction;
        public Vector3 PlanarForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        public float LookYaw => _yaw;
        public float LookPitch => _pitch;
        public float FirstPersonWeight => _firstPersonWeight;
        public CameraPerspective AppliedPerspective => _firstPersonWeight > .99f ? CameraPerspective.FirstPerson : CameraPerspective.ThirdPerson;
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _renderers = _orientation.GetComponentsInChildren<Renderer>(true);
            _originalRenderingOff = new bool[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++) _originalRenderingOff[i] = _renderers[i].forceRenderingOff;
            _camera.nearClipPlane = .03f;
            _yaw = _orientation.eulerAngles.y;
            _lookAction = new UnityEngine.InputSystem.InputAction("Look", UnityEngine.InputSystem.InputActionType.PassThrough, "<Mouse>/delta");
            _lookAction.performed += ReadLook;
        }
        private void OnEnable()
        {
            _lookAction.Enable();
            _movement.ControlChanged += OnControlChanged;
            SetCursor(_movement.ControlEnabled && Time.timeScale > 0f);
        }
        private void Update()
        {
            if (_discardLookFrames > 0) _discardLookFrames--;
            SetCursor(_movement.ControlEnabled && Time.timeScale > 0f && Application.isFocused);
            if (!_movement.ControlEnabled && Time.timeScale > 0f) _yaw = _orientation.eulerAngles.y;
        }
        private void ReadLook(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (!_movement.ControlEnabled || Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked || _discardLookFrames > 0) return;
            Vector2 delta = context.ReadValue<Vector2>();
            // Mouse.delta ya mide píxeles del frame; no se multiplica por deltaTime.
            _yaw = Mathf.Repeat(_yaw + delta.x * _mouseSensitivity, 360f);
            _pitch = Mathf.Clamp(_pitch - delta.y * _mouseSensitivity, _minimumPitch, _maximumPitch);
        }
        private void SetCursor(bool locked)
        {
            var desired = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != desired) { Cursor.lockState = desired; _discardLookFrames = 2; }
            Cursor.visible = !locked;
        }
        private void OnControlChanged(bool enabled) { SetCursor(enabled && Time.timeScale > 0f); }
        private void OnDisable()
        {
            _lookAction.Disable(); _movement.ControlChanged -= OnControlChanged;
            RestoreRendering(); SetCursor(false);
        }
        private void OnDestroy() { _lookAction.Dispose(); RestoreRendering(); SetCursor(false); }
        private void RestoreRendering()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) _renderers[i].forceRenderingOff = _originalRenderingOff[i];
        }
        private Vector3 Forward()
        {
            return PlanarForward;
        }
        private Vector3 ResolveCollision(Vector3 from, Vector3 destination)
        {
            Vector3 displacement = destination - from;
            float distance = displacement.magnitude;
            if (distance <= .001f) return destination;
            if (Physics.SphereCast(from, _collisionRadius, displacement / distance, out RaycastHit hit, distance, _obstacleMask, QueryTriggerInteraction.Ignore))
                return from + displacement / distance * Mathf.Max(0f, hit.distance - _collisionPadding);
            return destination;
        }
        private void Pose(out Vector3 pivot, out Vector3 position, out Quaternion rotation)
        {
            Vector3 forward = Forward();
            Quaternion viewRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 viewForward = viewRotation * Vector3.forward;
            pivot = _playerRoot.position + Vector3.up * _pivotHeight;
            // La cabeza sobresale del collider: también se protege el desplazamiento hasta los ojos.
            Vector3 first = ResolveCollision(pivot, _eyes.position);
            Vector3 third = ResolveCollision(pivot, _playerRoot.position + Vector3.up * _thirdPersonHeight - viewForward * _thirdPersonDistance);
            float blend = Mathf.SmoothStep(0f, 1f, _firstPersonWeight);
            position = ResolveCollision(pivot, Vector3.Lerp(third, first, blend));
            Vector3 look = _playerRoot.position + Vector3.up * _pivotHeight + viewForward * _lookAhead;
            Vector3 thirdDirection = look - position;
            Quaternion thirdRotation = thirdDirection.sqrMagnitude > .001f ? Quaternion.LookRotation(thirdDirection) : viewRotation;
            rotation = Quaternion.Slerp(thirdRotation, viewRotation, blend);
        }
        private void SetBodyVisibility(Vector3 pivot)
        {
            bool hide = _firstPersonWeight > .65f || Vector3.Distance(transform.position, pivot) < .5f;
            for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) _renderers[i].forceRenderingOff = _originalRenderingOff[i] || hide;
        }
        // CameraFollow es el único encargado de llamar Tick: no hay dos scripts escribiendo la cámara.
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return; // Cambios hechos en pausa se aplican al reanudar.
            float target = _settings.Selected == CameraPerspective.FirstPerson ? 1f : 0f;
            _firstPersonWeight = Mathf.MoveTowards(_firstPersonWeight, target, deltaTime / Mathf.Max(.05f, _transitionDuration));
            Pose(out Vector3 pivot, out Vector3 targetPosition, out Quaternion rotation);
            Vector3 smooth = Vector3.SmoothDamp(transform.position, targetPosition, ref _velocity, _positionSmoothTime, Mathf.Infinity, deltaTime);
            smooth = ResolveCollision(pivot, smooth);
            transform.position = ResolveCollision(transform.position, smooth);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-_rotationDamping * deltaTime));
            SetBodyVisibility(pivot);
        }
        public void Snap()
        {
            if (_camera == null) return;
            _yaw = _orientation.eulerAngles.y;
            _pitch = 0f;
            _firstPersonWeight = _settings.Selected == CameraPerspective.FirstPerson ? 1f : 0f;
            _velocity = Vector3.zero;
            Pose(out Vector3 pivot, out Vector3 position, out Quaternion rotation);
            transform.SetPositionAndRotation(position, rotation);
            SetBodyVisibility(pivot);
        }
    }
}

```

### Assets/Scripts/UI/SettingsUI.cs
```csharp
using UnityEngine;

namespace AntJourney.Settings
{
    public sealed class SettingsUI : MonoBehaviour
    {
        [Header("Servicios")]
        [SerializeField] private AudioSettingsManager _audioSettings;
        [SerializeField] private CameraSettingsManager _cameraSettings;
        [SerializeField, Tooltip("Sólo se asigna cuando los ajustes se abren desde pausa.")] private AntJourney.ES2.GameManager _game;
        [Header("Panel y navegación")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private GameObject _returnPanel;
        [SerializeField] private UnityEngine.UI.Button _openButton, _saveButton, _backButton, _resetButton;
        [Header("Controles")]
        [SerializeField] private UnityEngine.UI.Slider _musicSlider, _sfxSlider;
        [SerializeField] private TMPro.TMP_Text _musicPercentage, _sfxPercentage, _status;
        [SerializeField] private UnityEngine.UI.Toggle _firstPerson, _thirdPerson;
        [Header("Sonido existente de botones")]
        [SerializeField] private AudioSource _uiAudio;
        [SerializeField] private AudioClip _buttonClip;
        public bool IsOpen => _panel.activeSelf;
        public AudioSettingsManager AudioSettings => _audioSettings;
        public CameraSettingsManager CameraSettings => _cameraSettings;
        private void OnEnable()
        {
            _openButton.onClick.AddListener(Open); _saveButton.onClick.AddListener(Save); _backButton.onClick.AddListener(Close); _resetButton.onClick.AddListener(ResetDefaults);
            _musicSlider.onValueChanged.AddListener(MusicChanged); _sfxSlider.onValueChanged.AddListener(SfxChanged);
            _firstPerson.onValueChanged.AddListener(FirstPersonChanged); _thirdPerson.onValueChanged.AddListener(ThirdPersonChanged);
            _audioSettings.Changed += Refresh; _cameraSettings.Changed += PerspectiveChanged;
            if (_game != null) { _game.SettingsPauseInputHandler = HandlePauseInput; _game.Restarted += OnRestart; }
        }
        private void Start() { _panel.SetActive(false); Refresh(); }
        private void OnDisable()
        {
            _openButton.onClick.RemoveListener(Open); _saveButton.onClick.RemoveListener(Save); _backButton.onClick.RemoveListener(Close); _resetButton.onClick.RemoveListener(ResetDefaults);
            _musicSlider.onValueChanged.RemoveListener(MusicChanged); _sfxSlider.onValueChanged.RemoveListener(SfxChanged);
            _firstPerson.onValueChanged.RemoveListener(FirstPersonChanged); _thirdPerson.onValueChanged.RemoveListener(ThirdPersonChanged);
            _audioSettings.Changed -= Refresh; _cameraSettings.Changed -= PerspectiveChanged;
            if (_game != null) { _game.SettingsPauseInputHandler = null; _game.Restarted -= OnRestart; }
        }
        private void PlayClick() { _uiAudio.PlayOneShot(_buttonClip); }
        public void Open()
        {
            if (_game != null && !_game.IsPaused) return;
            _returnPanel.SetActive(false); _panel.SetActive(true); _status.text = "Los cambios se aplican sin reiniciar la partida."; Refresh(); PlayClick();
        }
        public void Close()
        {
            SaveValues(); _panel.SetActive(false);
            _returnPanel.SetActive(_game == null || _game.IsPaused);
            PlayClick();
        }
        private bool HandlePauseInput()
        {
            if (!IsOpen) return false;
            Close(); return true; // ESC vuelve al menú de pausa, no reanuda la partida.
        }
        private void OnRestart() { if (IsOpen) { _panel.SetActive(false); _returnPanel.SetActive(false); } }
        private void SaveValues() { _audioSettings.Save(); _cameraSettings.Save(); }
        public void Save() { SaveValues(); _status.text = "AJUSTES GUARDADOS"; PlayClick(); }
        public void ResetDefaults()
        {
            _audioSettings.ResetDefaults(); _cameraSettings.ResetDefault(); SaveValues(); Refresh(); _status.text = "Audio 100% · Cámara en tercera persona"; PlayClick();
        }
        private void MusicChanged(float percent) { _audioSettings.SetMusicVolume(percent / 100f); }
        private void SfxChanged(float percent) { _audioSettings.SetSfxVolume(percent / 100f); }
        private void FirstPersonChanged(bool selected) { if (selected) _cameraSettings.Select(CameraPerspective.FirstPerson); }
        private void ThirdPersonChanged(bool selected) { if (selected) _cameraSettings.Select(CameraPerspective.ThirdPerson); }
        private void PerspectiveChanged(CameraPerspective perspective) { Refresh(); }
        private void Refresh()
        {
            float music = _audioSettings.MusicVolume * 100f, sfx = _audioSettings.SfxVolume * 100f;
            _musicSlider.SetValueWithoutNotify(music); _sfxSlider.SetValueWithoutNotify(sfx);
            _musicPercentage.text = Mathf.RoundToInt(music) + "%"; _sfxPercentage.text = Mathf.RoundToInt(sfx) + "%";
            _firstPerson.SetIsOnWithoutNotify(_cameraSettings.Selected == CameraPerspective.FirstPerson);
            _thirdPerson.SetIsOnWithoutNotify(_cameraSettings.Selected == CameraPerspective.ThirdPerson);
        }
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
        [SerializeField] private AntJourney.Settings.CameraController _perspectiveController;
        private Vector3 _velocity;
        private void Start() { Snap(); }
        private void LateUpdate()
        {
            if (_perspectiveController != null && _perspectiveController.isActiveAndEnabled)
            {
                _perspectiveController.Tick(Time.deltaTime);
                return;
            }
            if (_target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, _target.position + _offset, ref _velocity, _smoothTime);
            transform.LookAt(_target.position + _lookOffset);
        }
        public void Snap()
        {
            if (_perspectiveController != null && _perspectiveController.isActiveAndEnabled)
            {
                _perspectiveController.Snap();
                return;
            }
            if (_target == null) return;
            _velocity = Vector3.zero;
            transform.position = _target.position + _offset;
            transform.LookAt(_target.position + _lookOffset);
        }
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
        public Func<bool> SettingsPauseInputHandler { get; set; }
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
        private void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (SettingsPauseInputHandler != null && SettingsPauseInputHandler()) return;
            TogglePause();
        }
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
        [SerializeField] private AntJourney.Settings.CameraController _viewController;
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
        public event Action<bool> ControlChanged;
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
            Vector3 direction = _viewController != null
                ? Vector3.ClampMagnitude(_viewController.PlanarRight * _input.x + _viewController.PlanarForward * _input.y, 1f)
                : Vector3.ClampMagnitude(new Vector3(_input.x, 0f, _input.y), 1f);
            _velocity = Vector3.MoveTowards(_velocity, direction * (_running ? _runSpeed : _walkSpeed), _acceleration * (Grounded ? 1f : _airControl) * Time.deltaTime);
            Vector3 facing = _viewController != null ? _viewController.PlanarForward : direction;
            // A/D son desplazamiento lateral y S retroceso: no cambian por sí solos la mirada.
            if (_visual != null && facing.sqrMagnitude > .01f)
                _visual.rotation = Quaternion.Slerp(_visual.rotation, Quaternion.LookRotation(facing), _turnSpeed * Time.deltaTime);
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
            bool changed = _controlEnabled != enabled;
            _controlEnabled = enabled;
            _velocity = Vector3.zero;
            _jumpRequested = false;
            if (changed) ControlChanged?.Invoke(enabled);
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
