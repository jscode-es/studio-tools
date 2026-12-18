# Studio Scenes

Módulo de Studio para cargar escenas. Sirve para que todos los juegos del estudio carguen escenas de la misma forma, sin congelar el juego y con transición o pantalla de carga, en vez de llamar cada uno a `SceneManager` a su manera.

- Paquete UPM: `com.studio.scenes` (requiere el núcleo `com.studio.tools` 0.4.0 o superior; no depende de ningún otro paquete)
- Menú: **Studio > Project > Scenes**
- Usa solo el `SceneManager` nativo de Unity, sin Addressables.
- El cargador, los grupos y la escena Bootstrap se incluyen en las builds. La ventana, la sincronización de Build Settings y el validador no.

![Ventana Scenes](Documentation~/images/scenes.png)

## Primeros pasos

1. Abre **Studio > Project > Scenes**, pestaña **Setup**, y pulsa **Create Scene Loader settings**.
2. Pulsa **Create a Bootstrap scene**: crea una escena con el componente `Scene Bootstrap` y la marca como Bootstrap.
3. Abre las escenas de un nivel (la principal activa y las aditivas: interfaz, audio, iluminación), ve a la pestaña **Groups**, escribe un nombre y pulsa **Create group from open scenes**.
4. Elige ese grupo como **Start group** en la pestaña **Setup**.
5. Pestaña **Build Settings**: pulsa **Sync Build Settings...** para que la build contenga las escenas de los grupos y empiece por el Bootstrap.
6. Pestaña **Validator**: pulsa **Check the project**.
7. Pulsa Play desde cualquier escena: se arranca el Bootstrap, que carga la escena en la que estabas.

## Grupos de escenas

Un `SceneGroup` (**Assets > Create > Studio > Scene Group**, o el botón de la ventana) es un asset con:

- un **id** con el que se carga desde código, un `UnityEvent` o la Debug Console (letras, números, `-` y `_`),
- la **escena principal**, que pasa a ser la escena activa (su iluminación y los objetos nuevos son suyos),
- las **escenas aditivas** que se cargan con ella.

Cargar un grupo carga todas sus escenas y descarga las del grupo anterior. Las escenas que ya están cargadas y el nuevo grupo también necesita se dejan como están. Las **escenas persistentes** y el Bootstrap no se descargan nunca.

## Cargar escenas desde el juego

```csharp
using Studio.Runtime.SceneLoading;

StudioScenes.Load("level1");          // por id de grupo (o por ruta/nombre de escena)
StudioScenes.Load(groupAsset);        // con un SceneGroup
StudioScenes.Load("level1", true);    // recarga las escenas del grupo aunque ya estén cargadas
StudioScenes.LoadScene("Assets/Scenes/Credits.unity");
StudioScenes.Reload();
```

- La carga es asíncrona, de una en una. Si pides otra mientras hay una en marcha, se ignora y se avisa en consola (`StudioScenes.IsLoading`).
- Antes de cargar se comprueba que las escenas estén en las Build Settings; si falta alguna, la carga no empieza y se avisa.
- Sin escribir código: el componente **Scene Load Trigger** (Add Component > Studio > Scenes) tiene los métodos `LoadGroup()` (el grupo que le pongas), `Load(string)` y `Reload()`, que puedes conectar al On Click de un botón.

### Escenas que otros módulos cargan por su cuenta

Si un módulo carga escenas aditivas por su cuenta (las celdas de World Streaming, por ejemplo), debe llamar a `StudioScenes.KeepLoaded(rutaDeLaEscena)` al cargarla y a `StudioScenes.ReleaseKept(ruta)` al descargarla: mientras tanto, un cambio de grupo no la descarga, igual que a una escena persistente.

### Eventos

Para que otros módulos reaccionen (guardar, cambiar la música...):

| Evento | Cuándo |
|---|---|
| `StudioScenes.LoadStarted(string)` | Empieza una carga (id del grupo o ruta de la escena). |
| `StudioScenes.ProgressChanged(float)` | Progreso global de 0 a 1. |
| `StudioScenes.LoadCompleted(string)` | Las escenas nuevas están activas y la transición terminó. |
| `StudioScenes.LoadFailed(string, string)` | La carga no pudo terminar: qué se cargaba y el motivo. |

## Transiciones

- **Fundido** (por defecto): un fundido a negro con una barra de progreso fina, dibujado con IMGUI, así que no necesita assets ni otros paquetes. La duración está en la pestaña **Setup** (**Fade seconds**); con 0 no hay fundido.
- **Pantalla de carga del UI Kit** (si `com.studio.uikit` está instalado): crea una pantalla con la plantilla **Loading** del UI Kit en la escena Bootstrap, márcala como oculta al empezar y añade el componente **UI Kit Loading Screen** (Add Component > Studio > Scenes). Durante la carga muestra la pantalla, mueve la barra `loading-bar` y escribe en `loading-hint` qué se está cargando.
- **Minimum load seconds**: una carga nunca termina antes, para que una pantalla de carga no parpadee.

Para tu propia transición implementa `ISceneTransition` y asígnala a `StudioScenes.Transition` mientras esté activa.

## La escena Bootstrap

Es la primera escena de la build y se queda cargada siempre: ahí viven los servicios que necesita cualquier escena (el cargador, el audio, las pantallas). Su componente `Scene Bootstrap` carga el grupo inicial al arrancar el juego.

En el editor, con **Play always starts the Bootstrap scene** activado (por defecto), el botón Play arranca siempre el Bootstrap y este carga **la escena desde la que pulsaste Play** (o su grupo, si esa escena es la principal de un grupo). Así puedes probar cualquier escena con sus servicios. Desactívalo en la pestaña **Setup** o en **Project Settings > Studio > Scenes** para jugar la escena abierta directamente. Esto usa `EditorSceneManager.playModeStartScene`, que Unity pide guardar si hay cambios sin guardar.

## Ventana Scenes

- **Scenes:** todas las escenas del proyecto con buscador, si están en la build y en qué posición; **Open** y **Add** (aditiva).
- **Groups:** crea grupos desde las escenas abiertas y ábrelos con un clic (la principal en solitario, las demás aditivas).
- **Build Settings:** vista previa de lo que cambiaría (añadir, activar, mover el Bootstrap al primer puesto) y **Sync Build Settings...** con confirmación. No quita nada.
- **Validator:** ver [validator-rules.md](Documentation~/validator-rules.md).
- **Setup:** Bootstrap, escenas persistentes, grupo inicial, tiempos y el botón de Play.

## Comprobación previa de la build

Con el **Build Manager** instalado, la comprobación `studio.scenes` ejecuta el validador antes de cada build: los errores (una escena que falta en la build o en el proyecto, un grupo sin escena principal) la bloquean; los avisos no.

## Comandos de la Debug Console

Con `com.studio.debug` instalado:

- `scene`: escenas cargadas, escena activa, grupo actual y grupos disponibles.
- `loadscene <idOrScene> [reload]`: carga un grupo por id, o una escena por ruta o nombre.

## Avisos en el Inspector

**Scene Load Trigger** avisa cuando no tiene Group asignado (Load Group no haría nada, aunque Load y Reload siguen valiendo). Se actualiza solo. Necesita el núcleo 0.7.0 (`StudioInspector`).

## Qué no hace

- No usa Addressables ni AssetBundles: las escenas están en las Build Settings.
- No carga en segundo plano varias escenas a la vez ni muestra el progreso de cada una por separado; el progreso es global.
- No guarda ni restaura el estado de una escena al descargarla (eso es del Save System).
- Con una sola escena cargada y sin escena persistente, Unity no puede descargarla: mantén siempre el Bootstrap cargado.

## Más información

- [validator-rules.md](Documentation~/validator-rules.md): cada regla del validador y cómo arreglarla.
- [CHANGELOG.md](CHANGELOG.md)
