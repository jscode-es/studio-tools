# Studio Project

Módulo de Studio para preparar proyectos. Incluye **Project Setup**.

- Paquete UPM: `com.studio.project` (requiere el núcleo `com.studio.tools` 0.1.0 o superior)
- Menú: **Studio > Project > Project Setup**

## Project Setup

Crea y valida la estructura de carpetas estándar del estudio en `Assets/`.

- Muestra cada carpeta del estándar como *Present* o *Missing*.
- El botón **Create N missing** crea solo las que faltan. Nunca borra, mueve ni sobrescribe nada.
- Si existe un archivo con el nombre de una carpeta del estándar, lo indica como *File in the way* y no lo toca.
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

Pulsa **Create editable copy**: crea `Assets/_Project/Settings/StudioProjectStructure.asset` con la estructura estándar. Edita la lista de carpetas (rutas relativas a `Assets`, las carpetas padre se crean solas) y Project Setup usará ese asset en lugar del estándar. También se puede crear desde `Assets > Create > Studio > Project Structure`.

Si hay varios assets de este tipo se usa el primero por ruta y se avisa del resto.

### Limpieza de plantilla

Un proyecto nuevo de Unity (plantilla URP) trae restos que no necesitamos. **Clean up template...** los limpia y deja el proyecto listo para trabajar en `_Project`:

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

## Estructura del paquete

```
Editor/        Lógica (definición, análisis, creación) y ventana UI Toolkit
Tests/Editor/  Tests de la definición, el análisis y la creación de carpetas
```
