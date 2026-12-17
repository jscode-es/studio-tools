# Studio UI Kit

Módulo de Studio para UI/UX. Da a todos los juegos la misma base de interfaz con **UI Toolkit**, en lugar de rehacer menús y estilos en cada proyecto.

- Paquete UPM: `com.studio.uikit` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > UI and UX > UI Kit**
- Es **independiente**: su código de juego vive en el ensamblado `Studio.Runtime.UIKit` y se incluye en las builds.

![Ventana UI Kit](Documentation~/images/ui-kit.png)

## Qué trae

- **Tema** (`Runtime/Styles/StudioKit.uss`): colores, espaciados, radios, alto de botón y tamaños de letra como variables `--sk-*`.
- **Componentes**: botones (`sk-button`, `--primary`, `--danger`, `--small`), slider, toggle, desplegable, barra de progreso, barra de vida (`StudioHealthBar`), diálogo (`StudioDialog`) y tooltips.
- **Pantallas plantilla**: menú principal, pausa, opciones (conectadas a Studio Options), carga y una galería con todos los componentes.
- **Navegación** con teclado y mando mediante los eventos de navegación de UI Toolkit.

## Crear una pantalla

1. Abre **Studio > UI and UX > UI Kit** y la pestaña **Screens**.
2. Escribe el nombre, elige si añadirla a la escena abierta y pulsa **Create** en la plantilla.
3. Se crea `Assets/_Project/UI/Screens/<Nombre>/<Nombre>.uxml`. Con "Add to the open scene" se añade además un objeto con **UI Document** y **Screen Controller** ya configurados.
4. En el **Screen Controller**, conecta los eventos de cada botón (Play, Quit, Resume...) en el Inspector: dependen de cada juego.

Para que funcione la navegación con teclado y mando, la escena necesita un **Event System** con un input module.

La herramienta **no sobrescribe**: si ya existe una pantalla con ese nombre, lo avisa y no cambia nada.

## Menú de opciones

La plantilla **Options** viene conectada a **Studio Options** (`StudioOptions`), así que el jugador cambia sus opciones, se guardan solas y se aplican cada vez que arranca el juego. Al crearla con "Add to the open scene" se añade el componente **Options Screen**, que enlaza los controles por el nombre del elemento (todos son opcionales: los que falten en el UXML se ignoran).

| Control | Nombre | Qué cambia |
|---|---|---|
| Slider | `master-volume`, `music-volume`, `sfx-volume` | Volumen general, de música y de efectos (el de efectos también mueve ambiente e interfaz). |
| Desplegable | `resolution` | Tamaño de pantalla, con las resoluciones del monitor. |
| Desplegable | `quality` | Nivel de calidad del proyecto. |
| Toggle | `fullscreen`, `vsync` | Pantalla completa y sincronización vertical. |
| Desplegable | `language` | Idioma. Se oculta si el juego no tiene sistema de idiomas. |
| Toggle | `subtitles`, `invert-y` | Subtítulos e inversión del eje Y. |
| Slider | `sensitivity` | Multiplicador de la velocidad de la cámara (0,1 a 5). |
| Botón | `reset` | Vuelve a los valores por defecto. |

Los cambios se aplican al momento y se guardan en `PlayerPrefs` al cerrar la pantalla, al pausar la aplicación y al salir.

**Leer las opciones desde el juego:**

```csharp
using Studio.Runtime.UIKit;

var options = StudioOptions.Data;
if (options.subtitles) ShowSubtitle(text);
lookSpeed *= options.sensitivity;
StudioOptions.Changed += data => Debug.Log("Volumen: " + data.masterVolume);
```

**Integraciones opcionales** (se activan solas si el paquete está instalado):

- **Audio Manager** (`com.studio.sound`): los tres sliders de volumen controlan el volumen general y los buses.
- **Localization** (`com.studio.localization`): el desplegable de idioma lista los idiomas del proyecto, aplica el elegido y se mantiene al día si el idioma cambia en otro sitio.
- Sin ellos el menú sigue funcionando; los volumenes y el idioma simplemente no tienen efecto.

Para guardar las opciones en otro sitio (un perfil en la nube, un archivo) asigna un `IOptionsStore` propio a `StudioOptions.Store`. Para que otra parte del juego reaccione, implementa `IOptionsBridge` y regístrala con `StudioOptions.AddBridge`.

La sensibilidad y la inversión del eje Y se guardan, pero cada juego decide cómo usarlas: léelas de `StudioOptions.Data` en su control de cámara.

## Cambiar el tema del proyecto

En la pestaña **Theme** se editan los colores y los tamaños. **Apply** guarda solo lo que difiere de los valores por defecto en `Assets/_Project/UI/Theme/StudioThemeOverrides.uss`, entre las marcas `studio-uikit:begin` y `studio-uikit:end`. El paquete nunca se modifica, y lo que el equipo escriba fuera de las marcas se conserva. Todas las pantallas generadas cargan ese archivo después del tema del kit.

- **Revert changes** descarta lo no guardado.
- **Reset to defaults** vuelve a los valores de Studio (pide confirmación).

## Usar los componentes en código

```csharp
using Studio.Runtime.UIKit;

var health = controller.Find<StudioHealthBar>("health");
health.SetValue(35f);
```

- **StudioDialog**: `Open(...)` y `Close()`; eventos `Confirmed` y `Cancelled`. Con `open-button="quit"` se abre al pulsar ese botón.
- **StudioScreenSwitcher**: `Push("Options")`, `Pop()` y `Replace("Menu")` mantienen un historial de pantallas.
- **StudioScreenActions**: `Quit`, `LoadScene`, `ReloadScene` y `OpenUrl` (solo http/https), pensadas para enlazarlas desde los eventos del controlador.

## Límites conocidos

- El diálogo no atrapa el foco: con teclado o mando se puede navegar a los botones de debajo.
- No usa los temas claro y oscuro del editor: es un tema de juego, no de editor.

## Pruebas

Los tests de Editor cubren el archivo de tema, las plantillas, el historial de pantallas, los cálculos de la barra de vida y las opciones (valores, JSON, lista de resoluciones y puentes). El aspecto y la navegación hay que comprobarlos en Unity.
