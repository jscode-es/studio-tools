# Studio Interaction System

Módulo de Studio para Gameplay. El jugador usa el mundo de la misma forma en todos los juegos: abre puertas, recoge objetos, tira de palancas y habla con personajes, con un aviso en pantalla del tipo **E · Abrir**.

- Paquete UPM: `com.studio.interaction` (requiere el núcleo `com.studio.tools` 0.4.0 o superior y `com.unity.inputsystem`)
- Menú: **Studio > Gameplay > Interaction System**
- Su código de juego se incluye en las builds.

![Ventana Interaction System](Documentation~/images/interaction-system.png)

## Primeros pasos

1. Abre **Studio > Gameplay > Interaction System**.
2. Selecciona al jugador en la escena y pulsa **Set up the selected player**. Añade el `Interactor`, el botón (E en teclado, X en mando) y el aviso en pantalla.
3. Selecciona una puerta, un objeto o una palanca, elige el tipo y pulsa **Make the selected objects interactable**.
4. Dale a Play: apunta al objeto (primera persona) o acércate a él (tercera persona, top-down, isométrico).

## Tipos

| Tipo | Qué hace |
|---|---|
| Door | Abre y cierra: mueve un objeto entre dos poses, girando o deslizando. |
| Lever | Igual que la puerta, con otro texto. Asigna la palanca en *Motion Target*; si no, se mueve todo el objeto. |
| Pickup | Da una llave al jugador y desaparece. |
| Talk | Lanza sus eventos. El diálogo lo pones tú. |
| Custom | Lanza sus eventos: conecta lo que quieras en *On Interacted*. |

La pose que tiene el objeto en la escena es la de **cerrado**; el giro o el desplazamiento se aplican desde ahí.

## Condiciones y extras

- **Hold Duration**: mantener pulsado para usarlo (0 = al pulsar). El aviso muestra una barra de progreso.
- **Required Keys**: nombres de llaves que el jugador debe llevar (las da un *Pickup*). Con **Consume Keys** se gastan al usarlas. **Locked Message** cambia el texto cuando faltan; vacío muestra `Needs <nombre de la llave>`.
- **One Shot**: solo se puede usar una vez.
- **Priority**: si hay varios candidatos, gana el de mayor prioridad y después el más cercano y mejor centrado.
- **Highlight**: tiñe el objeto mientras se apunta a él. No modifica los materiales (usa un `MaterialPropertyBlock`).
- **Reglas propias**: hereda de `Interactable` y sobrescribe `CheckCustomCondition` para añadir tu condición (una misión, la hora del día...).

## Puntos de interacción

Un objeto puede tener uno o varios `InteractionPoint`: un hijo colocado donde va la mano (el pomo de una puerta, una palanca, una balda). Sin puntos, el objeto se usa entero y el aviso sale arriba, como antes; con puntos, cada uno aporta:

- **Altura**: la del punto respecto a los pies del jugador. Se clasifica como `Low`, `Mid`, `High` u `Overhead` según la altura del cuerpo (*Body Height* del `Interactor`), así que un mismo punto es "alto" para un jugador bajo y "medio" para uno alto. Los umbrales se ajustan en *Height Thresholds*.
- **Lado**: la flecha azul del punto marca por dónde se usa. *Approach Angle* limita desde qué lado puede acercarse el jugador (180 = cualquiera, 90 = solo la mitad de delante). El contexto distingue `Front`, `Back`, `Left` y `Right`.
- **Alcance vertical**: el jugador solo puede usar puntos entre *Min Reach Height* y *Max Reach Height* respecto a sus pies (por defecto de -0,6 a 2,4 m). Un punto más alto o más bajo no se puede usar.
- **Radio**: distancia máxima desde ese punto (0 usa *Max Distance* del interactuable).
- **Aviso**: con *Anchors Prompt* el aviso se muestra sobre el punto. *Prompt Offset* del interactuable lo desplaza.

Si hay varios candidatos con la misma prioridad, gana el que está más cerca, mejor centrado y a una altura más natural (cerca de la cintura).

El `Interactor` expone lo que ve: `CurrentContext` (altura, banda, lado, distancia), `CurrentPoint` y `CurrentAnchor`. Son la base para animar al personaje según la altura (agacharse, estirar el brazo) y para que otros módulos reaccionen.

Para añadir un punto: en el Inspector del `Interactable`, **Add interaction point**, o `GameObject > Studio > Interaction > Add Interaction Point`. Colócalo con el gizmo de movimiento; en la Scene view se ve como una esfera amarilla con una flecha azul.

### Aviso sobre el objeto

`InteractionPromptView` tiene dos modos en *Placement*:

| Modo | Dónde sale |
|---|---|
| Screen | En un sitio fijo cerca del borde inferior de la pantalla (el comportamiento de siempre). |
| World | Encima del objeto, siguiéndolo al mover la cámara. Usa la cámara de *Camera* o, si está vacía, la principal. Se oculta si el objeto queda detrás de la cámara. |

*Set up the selected player* crea el aviso en modo World; los avisos que ya tenías siguen en Screen hasta que lo cambies.

## Poses por altura y mano con IK

Con `InteractionAnimator` el personaje reacciona a lo que usa: se agacha ante un punto bajo y estira el brazo ante uno alto, y la interacción **se aplica cuando la mano llega**, no al pulsar. Es opcional: sin él todo sigue ocurriendo al instante.

Se añade con *Add a pose to the selected player* en la ventana, o `GameObject > Studio > Interaction > Add Interaction Animator`. Va en el objeto que tiene el `Animator` (el modelo), porque los eventos de animación y el IK solo llegan a ese objeto. El `Interactor` puede estar en ese objeto o en un padre.

| Modo | Cómo elige la pose |
|---|---|
| Parameters | Activa el trigger `Interact` y pone los enteros `InteractBand` (0 Low, 1 Mid, 2 High, 3 Overhead) y `InteractSide` (0 Front, 1 Back, 2 Left, 3 Right). El Animator Controller decide con sus transiciones. |
| States | Reproduce el estado de una lista (altura → nombre de estado). Si falta una altura se usa la más cercana. |

**Tiempos.** La animación llama a `OnInteractionGrab` (evento de animación) cuando la mano toca el objeto, y a `OnInteractionEnd` al terminar. Si faltan, *Grab Timeout* (0,6 s) y *Max Duration* (2,5 s) lo resuelven solos: la interacción nunca se pierde ni deja al jugador bloqueado. Mientras suena la pose no se puede usar otra cosa.

**IK de mano.** En personajes humanoides la mano más cercana se mueve al punto (`OnAnimatorIK`), con un fundido según la distancia al hombro (*Full Reach* / *Max Reach*) y, si quieres, la cabeza mira al punto. Hace falta activar **IK Pass** en la capa del Animator Controller. En un avatar no humanoide se ignora.

**Ayudas.**
- *Create an example Animator Controller* (Inspector del componente) crea el controlador con el trigger, los enteros, IK Pass y un estado por altura (`Interact Low/Mid/High/Overhead`). Los estados no traen clips: asigna tus animaciones. El módulo Animation avisará de los estados vacíos hasta entonces.
- *Create a test room with a lever at each height* crea en la escena una sala con una palanca por altura y un jugador listo (o usa el seleccionado si ya tiene `Interactor`). La palanca se mueve en el momento del agarre, aunque no haya clips. Mueve al jugador en Play, arrastrándolo en la Scene view o con tu controlador.
- Gizmos: al seleccionar el componente se ven las alturas de cada banda a los pies del jugador y las esferas de alcance de los hombros; al seleccionar un `InteractionPoint` se ven los límites de *Approach Angle*.
- Eventos: `PoseStarted(InteractionContext)`, `Grabbed` y `PoseEnded`.

No se incluye una escena de ejemplo escrita a mano: la sala de pruebas se genera con la API de Unity de tu versión, así que nunca queda desfasada.

## Detección

| Modo | Para qué | Cómo |
|---|---|---|
| Look | Primera persona | Un rayo desde el *Origin* (la cámara). Lo primero que toca es el objetivo; si hay una pared delante, no se puede usar lo de detrás. |
| Proximity | Tercera persona, top-down, isométrico | El mejor candidato en el radio, prefiriendo hacia donde mira el jugador (*Max Angle*). |

Cada `Interactable` tiene además su propio alcance (*Max Distance*).

## Aviso en pantalla

`InteractionPromptView` construye su propio UI Toolkit y solo necesita un `UIDocument`. Con **Theme Sheet** asignado (el estilo del UI Kit) toma su aspecto; sin él usa uno neutro. Comparte los *Panel Settings* del UI Kit (`Assets/_Project/UI/StudioPanelSettings.asset`) cuando existen.

## Integraciones opcionales

No hay dependencias duras. Cada una existe solo si el otro paquete está instalado, y el Inspector del `Interactable` ofrece añadirla:

- **Audio Manager** (`com.studio.sound`): `InteractableSound` reproduce Sound Events al usarlo, al negarlo y al abrir o cerrar.
- **Save System** (`com.studio.save`): `InteractableSaveState` guarda si está abierto o gastado, para que las puertas sigan abiertas y los objetos recogidos no vuelvan. Con él, desactiva *Destroy On Pickup*: los objetos se desactivan en lugar de destruirse, que es lo que permite restaurarlos.

## Desde código

```csharp
interactor.Keys.Add("Red Key");
interactable.TryInteract(interactor, out var reason);
interactable.SetActive(true, instant: true);   // abrir una puerta sin animar
interactor.Focused += interactable => Debug.Log(interactable.name);
```

## Arquitectura

- Lógica pura y con tests: `HoldTracker`, `InteractionScoring`, `KeySet`, `InteractionPrompts`, `DoorMotion`, `InteractionPoseMath`, `InteractionPoseTimeline`.
- Las poses entran por `IInteractionGate`: el `Interactor` pregunta a su puerta si aplaza la interacción y la puerta llama a `Interactor.Complete` cuando toca.
- `Interactable` y `Interactor` son finos: deciden con esa lógica y usan Unity para detectar y mover.
- El botón entra por `IInteractionInput`; `StudioInteractionInput` lo lee del Input System en un ensamblado aparte.
- Audio y Save son ensamblados mínimos con `versionDefines`, sin referencias desde el núcleo del módulo.
- El editor alcanza los componentes opcionales por nombre (reflexión) para no depender de ellos.

## Revisión de la escena

La ventana lista todos los interactuables de las escenas abiertas con un contador de avisos. Detecta, entre otros: objetos sin collider, puertas o palancas que no se mueven, recogidas que no dan nada, interacciones sin eventos y recogidas guardadas que se destruyen.
