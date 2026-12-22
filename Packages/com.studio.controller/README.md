# Studio Character Controller

Módulo de Studio para Gameplay. Crea un jugador que ya anda, salta y tiene su cámara, en un clic, para cinco tipos de juego, y deja ajustar cómo se siente con un asset compartido.

- Paquete UPM: `com.studio.controller` (requiere el núcleo `com.studio.tools` 0.4.0 o superior y `com.unity.inputsystem`)
- Menú: **Studio > Gameplay > Character Controller**
- Tiene **runtime**: los componentes del jugador van a las builds. La ventana y el inspector son solo de editor.

![Ventana Character Controller](Documentation~/images/character-controller.png)

## Qué hace

Una ventana crea el jugador completo en la escena abierta, en un solo paso de Undo:

1. Eliges el **tipo de jugador** y, si quieres, un **perfil** y un **modelo** (prefab).
2. Pulsas **Create player in the scene**.
3. Se crea el objeto `Player` con el cuerpo (`CharacterController`), la entrada (`StudioPlayerInput`), el movimiento (`PlayerController`) y su cámara (`PlayerCamera`). Si la escena ya tiene una cámara principal, se reutiliza en lugar de añadir otra.

| Tipo | Cámara | El cuerpo |
|---|---|---|
| First Person | Los ojos del jugador; ratón o stick derecho para mirar | Gira con la cámara |
| Third Person | Órbita por detrás con desplazamiento de hombro y colisión con paredes (nunca con el propio jugador) | Gira hacia donde camina |
| Top Down | Alta, casi vertical, ángulo fijo | Gira hacia donde camina |
| Isometric | Diagonal fija, ortográfica | Gira hacia donde camina; el movimiento sigue la diagonal de la cámara |
| Side Scroller (2.5D) | De lado, ángulo fijo | Solo se mueve en un eje |

Si no eliges perfil, se usa el primero del proyecto para ese tipo, o se crea uno en `Assets/_Project/Controller`. Si no eliges modelo, se pone una cápsula (ninguna en primera persona).

## Movimiento

Todo es configurable por perfil, en metros, segundos y grados:

- Andar, **correr** y **agacharse** (la cápsula baja y no se levanta si hay techo encima).
- **Salto** con altura en metros, **coyote time** (saltar un instante después de dejar el borde), **jump buffer** (recordar el salto pulsado justo antes de aterrizar), salto corto al soltar el botón y saltos extra en el aire.
- **Gravedad** con multiplicador de caída y velocidad máxima de caída.
- **Pendientes**: sube hasta un ángulo máximo; por encima resbala cuesta abajo.
- **Escalones**: altura de escalón configurable.
- **Plataformas móviles**: el jugador sigue a la plataforma sobre la que está, incluido su giro en primera y tercera persona.

El movimiento vive en `MotorSimulator`, una clase sin objetos de Unity que se prueba con tests. `PlayerController` solo le da la entrada y el suelo, y aplica la velocidad con el `CharacterController`.

## Entrada

`StudioPlayerInput` lee el **Input System** con acciones creadas por código, sin necesidad de un asset de Input Actions:

| Acción | Teclado y ratón | Mando |
|---|---|---|
| Mover | WASD o flechas | Stick izquierdo |
| Mirar | Ratón | Stick derecho |
| Saltar | Espacio | Botón sur (A) |
| Correr | Shift izquierdo | Pulsar stick izquierdo |
| Agacharse | Ctrl izquierdo o C | Botón este (B) |

Para otra fuente de entrada (una IA, un replay), implementa `IPlayerInput` y pásala con `PlayerController.SetInput`.

> En **Project Settings > Player > Active Input Handling** hay que elegir *Input System Package (New)* o *Both*.

## Perfiles

`ControllerProfile` es un asset (`Assets > Create > Studio > Controller > Controller Profile`, o el botón **New profile for this kind**) con tres bloques: movimiento, cápsula y cámara. Su inspector tiene un botón para volver a los valores recomendados del tipo (pide confirmación y se puede deshacer) y avisa de valores sospechosos, como correr más lento que andar.

## Para animar el personaje

`PlayerController` expone `Velocity`, `PlanarSpeed`, `NormalizedSpeed` (0 a 1 respecto a la velocidad de carrera), `IsGrounded`, `IsCrouching`, `IsSliding` y los eventos `Jumped` y `Landed`, que sirven para alimentar un Animator.

## Qué no incluye

- Un sistema de cámaras propio más allá de los cinco tipos: para cinemáticas o mezclas de cámaras usa Cinemachine (ver abajo).
- Escaleras de mano, nadar, agarrarse a bordes, ni disparar o interactuar: son otras herramientas.
- La conexión de las animaciones de locomoción con el controlador llega con Character Setup.

## Cinemachine (opcional)

Por defecto la cámara es la propia de Studio (`PlayerCamera`), sin dependencias. Si el proyecto tiene **Cinemachine 3.1 o superior** (`com.unity.cinemachine`), la ventana activa la casilla **Use Cinemachine**:

- Un pivote sigue al jugador a la altura del perfil y gira con la mirada que `PlayerCamera` lee de la entrada.
- Una **Cinemachine Camera** sigue ese pivote: *Hard Lock To Target* en primera persona y *Third Person Follow* en los demás tipos (sin colisión con techos y paredes en top-down, isométrico y 2.5D; con lente ortográfica en isométrico).
- En tercera persona, Cinemachine ignora al jugador como obstáculo por su **tag**. Si el jugador no tiene ninguno, se le pone `Player`.
- La cámara real lleva un **Cinemachine Brain** y `PlayerCamera` solo lee la entrada.

Cinemachine 3 trae como dependencia propia el paquete `com.unity.splines`, que Unity instala solo. Así puedes añadir mezclas, amortiguación y extensiones de Cinemachine. Sin Cinemachine el ensamblado del puente ni se compila y la casilla aparece desactivada.

## Código

- `Runtime/` (`Studio.Runtime.Controller`): perfiles, `MotorSimulator`, `PlayerController`, `PlayerCamera`, `CameraCollision` (obstáculos de la cámara), matemáticas puras (`PlayerMath`, `CameraMath`).
- `Runtime/Input/`: `StudioPlayerInput`, el único ensamblado que depende del Input System.
- `Runtime/Cinemachine/`: `PlayerCinemachineRig`, solo si existe `com.unity.cinemachine` (`versionDefines`).
- `Editor/` (`Studio.Editor.Modules.PlayerControl`): módulo, ventana, fábrica del jugador e inspector de perfiles.
- `Tests/Editor/`: movimiento, matemáticas, perfiles y fábrica.

## Verificación pendiente

El código se escribió sin compilador a mano: se comprueba en Unity. Los puntos a vigilar son `InspectorElement.FillDefaultInspector` y `TrackSerializedObjectValue` en el inspector del perfil, el `SphereCast` del suelo contra el propio jugador, los nombres de las clases de Cinemachine 3 usadas por el puente (`CinemachineThirdPersonFollow`, `CinemachineRotateWithFollowTarget`, `LensSettings.OverrideModes`) y que `Active Input Handling` incluya el Input System.
