# Studio UI Kit

Módulo de Studio para UI/UX. Da a todos los juegos la misma base de interfaz con **UI Toolkit**, en lugar de rehacer menús y estilos en cada proyecto.

- Paquete UPM: `com.studio.uikit` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > UI and UX > UI Kit**
- Es **independiente**: su código de juego vive en el ensamblado `Studio.Runtime.UIKit` y se incluye en las builds.

![Ventana UI Kit](Documentation~/images/ui-kit.png)

## Qué trae

- **Tema** (`Runtime/Styles/StudioKit.uss`): colores, espaciados, radios, alto de botón y tamaños de letra como variables `--sk-*`.
- **Componentes**: botones (`sk-button`, `--primary`, `--danger`, `--small`), slider, toggle, barra de progreso, barra de vida (`StudioHealthBar`), diálogo (`StudioDialog`) y tooltips.
- **Pantallas plantilla**: menú principal, pausa, opciones, carga y una galería con todos los componentes.
- **Navegación** con teclado y mando mediante los eventos de navegación de UI Toolkit.

## Crear una pantalla

1. Abre **Studio > UI and UX > UI Kit** y la pestaña **Screens**.
2. Escribe el nombre, elige si añadirla a la escena abierta y pulsa **Create** en la plantilla.
3. Se crea `Assets/_Project/UI/Screens/<Nombre>/<Nombre>.uxml`. Con "Add to the open scene" se añade además un objeto con **UI Document** y **Screen Controller** ya configurados.
4. En el **Screen Controller**, conecta los eventos de cada botón (Play, Quit, Resume...) en el Inspector: dependen de cada juego.

Para que funcione la navegación con teclado y mando, la escena necesita un **Event System** con un input module.

La herramienta **no sobrescribe**: si ya existe una pantalla con ese nombre, lo avisa y no cambia nada.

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

Los tests de Editor cubren el archivo de tema, las plantillas, el historial de pantallas y los cálculos de la barra de vida. El aspecto y la navegación hay que comprobarlos en Unity.
