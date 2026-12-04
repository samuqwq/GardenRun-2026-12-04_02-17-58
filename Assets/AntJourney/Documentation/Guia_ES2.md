# Ant's Journey — Prototipo ES2

## Abrir y jugar
Escena: `Assets/Scenes/AntJourney.unity`. La escena del tutorial original permanece intacta.
Controles: W/S avance/retroceso, A/D desplazamiento lateral, Shift izquierdo correr, Espacio saltar y R reiniciar. El botón de resultado también reinicia.
Objetivo: llegar al cubo blanco del final. Las siete migas son opcionales. Los bloques rojos son peligrosos. La plataforma dorada se mueve entre dos puntos.

## Etapa 1 — Escenario y hormiga
- `Platforms`: siete cubos con BoxCollider sólido. Inicio amplio de 10 × 10, plataformas intermedias de 7 × 5 y llegada de 9 × 8; alturas progresivas. Los bordes dejan huecos reales; no hay suelo invisible bajo el recorrido.
- `AntPlayer`: CharacterController y visual hijo `AntVisual`. Cabeza, tórax y abdomen con esferas; seis patas segmentadas y dos antenas con cilindros. Los visuales no tienen Collider para evitar contactos duplicados.
- CharacterController: altura 1.1, radio 0.36, centro (0, 0.55, 0), Step Offset 0.2, Skin Width 0.025, Slope Limit 48. No agregar Rigidbody al jugador.
- `SpawnPoint`: (0, 0.04, -2). Es el punto de reaparición.
- `GardenDecoration`: césped, piedras, rama, hongo y flor construidos con primitivas. Decoración sin colisión.
- `SugarGoal`: cubo blanco grande al final. Tiene BoxCollider sólido y una zona de victoria hija.
- `Sun`: luz direccional con intensidad 1.7 y sombras suaves. Luz ambiental clara. Materiales URP guardados en `Assets/AntJourney/Materials`.
- Prefab de hormiga: `Assets/AntJourney/Prefabs/AntPlayer.prefab`.

## Etapa 2 — Movimiento, salto y cámara
- Guardar `AntMovement.cs` y `AntJump.cs` en `Assets/Scripts/Player`; ambos van en `AntPlayer`.
- AntMovement: Visual = AntVisual; Walk Speed = 4; Run Speed = 6; Acceleration = 18; Turn Speed = 12; Fall Height = -7; Ground Mask = Default.
- AntJump: Jump Height = 1.8; Gravity = -20; Terminal Speed = -35. El salto sólo se solicita al pulsar Espacio y sólo se ejecuta con apoyo.
- Se usa New Input System mediante InputActions y callbacks. No se usa Input.GetAxis ni el sistema antiguo.
- Jugador en capa integrada Ignore Raycast; plataformas sólidas en Default. Estas capas siguen colisionando. Los triggers se excluyen de la detección de apoyo. No se cambiaron capas ni matriz global del proyecto.
- `Main Camera`: Camera, AudioListener y `Assets/Scripts/Camera/CameraFollow.cs`. Target = AntPlayer; Offset = (0,5,-8); Look Offset = (0,0.7,2.5); Smooth Time = 0.16; FOV = 60.
- La cámara mantiene orientación hacia el avance del recorrido; no utiliza cámara orbital ni requiere cambiar Cinemachine.

## Etapa 3 — Plataforma móvil y peligros
- `Platforms/MovingPlatform`: BoxCollider sólido, Rigidbody cinemático sin gravedad y `Assets/Scripts/Platforms/MovingPlatform.cs`.
- Point A = (1,0.5,20); Point B = (1,0.5,23); Speed = 1.2.
- Se mueve antes del jugador; AntMovement añade el desplazamiento del apoyo. No se emparenta la hormiga ni se escala con la plataforma.
- `Hazards`: dos obstáculos rojos con BoxCollider sólido. Cada hijo `DamageZone` tiene BoxCollider trigger, Rigidbody cinemático y `Assets/Scripts/Obstacles/Hazard.cs`; Game = GameSystems/GameManager.
- La zona de daño es ligeramente mayor que el bloque sólido para detectar el contacto sin tener que atravesarlo.

## Etapa 4 — Reglas y coleccionables
- `GameSystems`: `Assets/Scripts/Game/GameManager.cs`. `GameState.cs` contiene Playing, Won y Lost; no se agrega como componente.
- Player = AntPlayer/AntMovement; Spawn Point = SpawnPoint; Camera = Main Camera/CameraFollow; Collectibles = las siete migas; Platforms = MovingPlatform.
- Starting Lives = 3; Respawn Protection = 1 segundo. El daño se procesa al final del frame para no teletransportar dentro de CharacterController.Move. Un contacto sostenido no consume todas las vidas en un frame.
- Al caer por debajo de -7 o tocar un peligro se resta una vida. Con vidas restantes reaparece en inicio. Con cero vidas se bloquea el control y aparece derrota.
- `SugarCrumbs`: instancias de `Assets/AntJourney/Prefabs/SugarCrumb.prefab`, con SphereCollider trigger de radio 0.65, Rigidbody cinemático y `Assets/Scripts/Collectibles/SugarCollectible.cs`. Game = GameManager; Visual = CrumbVisual; Rotation Speed = 65.
- Al recoger se desactiva la instancia y se incrementa el contador. Las migas recogidas se conservan al perder una vida, pero se restauran al reiniciar toda la partida.
- `SugarGoal/VictoryZone`: BoxCollider trigger, Rigidbody cinemático y `Assets/Scripts/Game/SugarGoal.cs`; Game = GameManager.
- R restaura vidas, migas, posición, salto, control y plataforma móvil; oculta resultado y vuelve a iniciar música. Funciona durante partida y después de victoria o derrota.

## Etapa 5 — Interfaz y sonido
- `HUD`: Canvas Screen Space Overlay, CanvasScaler Scale With Screen Size (1280 × 720, Match 0.5), GraphicRaycaster y `Assets/Scripts/UI/HUDManager.cs`.
- TextMeshPro para vidas, migas, objetivo, controles y resultado. `ResultPanel` comienza oculto; muestra el mensaje correspondiente y las migas recogidas. Las referencias ya están conectadas en la escena.
- `EventSystem`: EventSystem e InputSystemUIInputModule. El botón añade y elimina su callback de reinicio en OnEnable/OnDisable.
- `GameSystems`: `Assets/Scripts/Audio/AudioManager.cs`. Music Source = MusicSource, Effects Source = EffectsSource, Game = GameManager.
- MusicSource: AudioSource 2D, Loop, Play On Awake desactivado, volumen 0.18. Música existente Music_Ethereal.ogg.
- EffectsSource: AudioSource 2D, Play On Awake desactivado, volumen 0.65. Sonido de recolección existente SFX_PositiveSound01; daño Player_Land.
- Victory.wav, Defeat.wav y Jump.wav en `Assets/AntJourney/Audio` son efectos tonales sencillos creados para el prototipo. No dependen de servicios de generación ni descargas.
- La música se detiene al finalizar. Los efectos sólo se disparan por sus eventos; el mensaje de resultado no repite el sonido cada frame.

## Etapa 6 — Pruebas y entrega
- Todos los scripts creados pasaron compilación al guardarse.
- Auditoría estática: cero scripts faltantes y cero referencias vacías en componentes de AntJourney.
- Se verificó visualmente la disposición del recorrido en cuatro vistas.
- Las pruebas automáticas de ejecución están pendientes: el proyecto tiene deshabilitada la recarga de dominio al entrar en Play Mode. Se requiere autorización para habilitarla; no se modifica silenciosamente esa preferencia.
- Comprobar manualmente: WASD, Shift, salto único, control aéreo, caída, daño y reaparición, transporte encima de la plataforma móvil, siete coleccionables, victoria, derrota y reinicio por R y botón.
- El salto de la plataforma inicial a la primera se realiza acercándose al borde. Para huecos mayores, mantener Shift antes de saltar. Esperar la plataforma dorada si está alejada.
- Ejecutable compilado: `Builds/AntJourney/AntJourney.exe` en la raíz del proyecto. BuildPipeline informó Succeeded, cero errores y 511 advertencias (principalmente shaders de paquetes existentes). Para distribuir, copiar toda la carpeta, no sólo el archivo .exe. No se ha verificado todavía una partida completa ni la presentación del HUD en ejecución.
- No se han implementado mecánicas ES3, menús avanzados, guardado ni red.

## Scripts completos
Los archivos .cs bajo `Assets/Scripts` contienen el código completo, no fragmentos ni métodos pendientes. Las carpetas Player, Camera, Platforms, Game, Collectibles, Obstacles, UI y Audio separan responsabilidades. El namespace AntJourney evita conflictos con los scripts del tutorial.
