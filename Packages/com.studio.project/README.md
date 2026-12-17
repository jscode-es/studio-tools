# Studio Project

Módulo de Studio para preparar proyectos y moverse por ellos. Incluye **Project Setup** y **Workspace**.

- Paquete UPM: `com.studio.project` (requiere el núcleo `com.studio.tools` 0.6.0 o superior)
- Menú: **Studio > Project > Project Setup** y **Studio > Project > Workspace**
- Ajustes de Workspace: **Project Settings > Studio > Workspace**

![Ventana Project Setup](Documentation~/images/project-setup.png)

## Project Setup

Prepara un proyecto nuevo con **un solo botón**, **Set up project**, que:

1. Crea las carpetas de la estructura estándar que falten en `Assets/`.
2. Limpia los restos de la plantilla de Unity (ver más abajo).

La ventana empieza con un resumen de estado (carpetas listas y cambios pendientes) y el botón. El detalle de cada parte está en secciones plegables: *Folder structure*, *Template cleanup* y *Options* (Re-scan y estructura editable).

- Crear carpetas nunca borra, mueve ni sobrescribe nada. Si hay un archivo con el nombre de una carpeta del estándar, lo indica como *File in the way* y no lo toca.
- Si hay limpieza de plantilla pendiente, antes de aplicar nada muestra la lista exacta de cambios y pide confirmación.
- Cuando todo está en su sitio, el botón indica "Project is up to date" y queda desactivado.
- No depende de ningún juego.

### Estructura estándar

```
Assets/
  _Project/
    Art/        Animations  Materials  Models  Textures
    Audio/      Ambience  Music  SFX
    Data/       ScriptableObjects de configuración
    Prefabs/
    Scenes/
    Scripts/    Editor  Runtime
    Settings/   assets de configuración (URP, Input System, Studio...)
    Tests/      EditMode  PlayMode
    UI/         Fonts  Sprites  USS  UXML
    VFX/
  ThirdParty/   assets y paquetes de terceros importados
```

### Ajustarla en un proyecto

En *Options*, pulsa **Create editable copy**: crea `Assets/_Project/Settings/StudioProjectStructure.asset` con la estructura estándar. Edita la lista de carpetas (rutas relativas a `Assets`, las carpetas padre se crean solas) y Project Setup usará ese asset en lugar del estándar. También se puede crear desde `Assets > Create > Studio > Project Structure`.

Si hay varios assets de este tipo se usa el primero por ruta y se avisa del resto.

### Limpieza de plantilla

Un proyecto nuevo de Unity (plantilla URP) trae restos que no necesitamos. Como parte de **Set up project**, se limpian y el proyecto queda listo para trabajar en `_Project`:

| Resto de la plantilla | Qué hace |
| --- | --- |
| `Assets/TutorialInfo` y `Assets/Readme.asset` | Los envía a la papelera del sistema (se pueden recuperar). Solo si `TutorialInfo/Readme.cs` existe, es decir, si son del tutorial de la plantilla. |
| `Assets/Scenes/*` | Los mueve a `Assets/_Project/Scenes` y quita la carpeta vacía. |
| `Assets/Settings/*` | Los mueve a `Assets/_Project/Settings` (assets de URP) y quita la carpeta vacía. |
| `Assets/InputSystem_Actions.inputactions` | Lo mueve a `Assets/_Project/Settings`. |

- Antes de tocar nada muestra la lista exacta de cambios y pide confirmación.
- Los movimientos usan `AssetDatabase.MoveAsset`, que conserva los GUID: Graphics, Quality y las escenas siguen apuntando a los mismos assets.
- Si en el destino ya existe un asset con el mismo nombre, no lo pisa: lo deja donde está y lo avisa.
- No se pueden deshacer con Undo (Unity no lo permite para mover assets), pero lo borrado va a la papelera.
- No toca ningún otro asset de la raíz de `Assets`.
- Si hay una escena abierta con cambios, pide guardarla antes. No funciona en Play Mode.

## Workspace

Una ventana para moverte por el proyecto sin buscar en el Project, y unas marcas en la Hierarchy para que una escena grande se lea de un vistazo.

![Ventana Workspace](Documentation~/images/workspace.png)

### Escenas

La pestaña **Scenes** lista todas las escenas de `Assets/` por nombre, con un buscador (todas las palabras tienen que estar en la ruta). Arriba salen las **Recent** (las últimas 8 que abriste desde aquí). Cada fila dice si la escena está en Build Settings (y su número) y se marca si está abierta. **Open** pregunta si guardar los cambios de las escenas abiertas y la abre; **Add** la añade a las abiertas sin cerrar nada; **Ping** la selecciona en el Project. No funciona en Play Mode.

### Favoritos

La pestaña **Favorites** guarda los assets que más usas: arrástralos a la ventana, pulsa **Add selection**, o haz clic derecho en un asset y elige **Studio > Toggle Favorite**. Cada favorito se abre (una escena se abre como arriba), se selecciona, sube, baja o se quita. Los favoritos y las escenas recientes son **personales**: viven en `UserSettings/StudioWorkspace.asset` y no se versionan.

### Marcas en la Hierarchy

- **Separadores.** Un objeto cuyo nombre empieza con dos o más de `-`, `=`, `_`, `#`, `*` o `~` (por ejemplo `--- Environment ---`) se dibuja como una cabecera de sección a todo el ancho. Créalos con **GameObject > Studio > Hierarchy Separator**: son objetos vacíos con el tag `EditorOnly`, así que Unity los deja fuera de las builds.
- **Reglas.** Cada regla busca por prefijo del nombre, parte del nombre, tag, layer o componente (por el nombre de su tipo, como `Camera`) y colorea la fila y añade un icono de Unity (por ejemplo `Camera Icon`). Gana la primera regla activa que coincide. De partida hay cuatro: cámaras, luces, fuentes de audio y canvas.
- Las reglas y los separadores son del proyecto y se versionan en `ProjectSettings/StudioWorkspace.asset`. Se editan en la pestaña **Hierarchy rules** o en **Project Settings > Studio > Workspace**.

### Búsqueda de Studio

Las escenas y los favoritos aparecen en la búsqueda global de Studio (**Open scene: …** y **Favorite: …**).

### Límites

- Solo las marcas visuales: Workspace nunca modifica ni guarda una escena por sí mismo, salvo crear el separador que pides.
- La Hierarchy se dibuja con la API de Unity de cada versión: `hierarchyWindowItemByEntityIdOnGUI` desde Unity 6000.5 y `hierarchyWindowItemOnGUI` antes.
- Solo se listan escenas de `Assets/`, no las de paquetes.
- Las reglas por componente leen los componentes de cada fila visible (se guardan medio segundo); si una jerarquía enorme se nota lenta, usa reglas de nombre, tag o layer.

## Estructura del paquete

```
Editor/            Lógica (definición, análisis, creación) y ventana UI Toolkit de Project Setup
Editor/Workspace/  Workspace: separadores, reglas, listas, ajustes, marcas de la Hierarchy y ventana
Tests/Editor/  Tests de la definición, el análisis y la creación de carpetas, y de Workspace
```
