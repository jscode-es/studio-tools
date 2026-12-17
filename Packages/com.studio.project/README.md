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

## Estructura del paquete

```
Editor/        Lógica (definición, análisis, creación) y ventana UI Toolkit
Tests/Editor/  Tests de la definición, el análisis y la creación de carpetas
```
