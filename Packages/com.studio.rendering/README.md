# Studio Lighting and Rendering

Módulo de Studio para Lighting & Rendering. Sirve para que la iluminación y el render de todos los juegos del estudio se configuren de la misma forma, y para detectar los errores visuales **antes** de la build: un material rosa, un shader del pipeline antiguo, una malla estática sin UVs de lightmap o una escena a la que le falta el bake.

- Paquete UPM: `com.studio.rendering` (requiere el núcleo `com.studio.tools` 0.4.0 o superior; no depende de ningún otro paquete)
- Menú: **Studio > Lighting and Rendering > Lighting and Rendering**
- Usa solo las APIs nativas de Unity: `RenderSettings`, `Light`, `Lightmapping` y, de forma opcional, el `Volume` de URP.
- La parte de juego (presets, controlador, comandos) se incluye en las builds. Las herramientas del editor no.

![Ventana Lighting and Rendering](Documentation~/images/rendering.png)

## Primeros pasos

1. Deja una escena con el aspecto que quieres (skybox, luz ambiente, niebla, luz principal).
2. Abre **Studio > Lighting and Rendering > Lighting and Rendering**, pestaña **Lighting presets**, escribe un nombre y pulsa **Save current scene as preset**.
3. Repite con otros aspectos (noche, interior...) y pulsa **Apply** en cualquiera para verlo en la escena.
4. Pestaña **Bake**: añade las escenas y pulsa **Start bake**.
5. Pestaña **Render validator**: pulsa **Check open scenes**.

## Presets de iluminación

Un `LightingPreset` (**Assets > Create > Studio > Lighting Preset**, o el botón de la ventana) es un asset con:

- el **skybox** (material),
- la **luz ambiente** (modo Skybox, Trilight o Flat, colores e intensidad),
- la **niebla** (activada, modo, color, densidad y distancias),
- la intensidad de los **reflejos**,
- la **luz principal**: color, intensidad, dirección y sombras,
- y, opcionalmente, un **Volume Profile** de postproceso.

**Apply** lo aplica a la escena abierta y la marca como modificada. La luz principal es la que tenga la escena en *Lighting > Sun Source* o, si no hay, la primera luz direccional.

**Sobre Undo.** Unity no expone los ajustes de render de la escena (skybox, luz ambiente, niebla) al sistema de deshacer. Ctrl+Z deshace los cambios de la luz principal y de los objetos que cambian las partes opcionales; **Revert last apply** devuelve también el skybox, la luz ambiente y la niebla al aspecto que tenía la escena antes de la última aplicación (solo recuerda una).

## Cambiar de preset en partida

Pulsa **Add controller to the scene**, o añade `Lighting Preset Controller` (**Add Component > Studio > Lighting**) a un objeto, y arrastra a su lista los presets de la escena.

- `Start Preset` se aplica al empezar la escena.
- `Default Blend Seconds` es lo que tarda una mezcla si quien la pide no dice otra cosa.
- Sin código: llama a `BlendToByName(string)` desde un `UnityEvent`, una señal de Timeline o un botón.
- Con código:

```csharp
var lighting = FindAnyObjectByType<LightingPresetController>();
lighting.BlendTo("Night", 30f);   // mezcla en 30 segundos
lighting.Apply(dayPreset);        // cambio inmediato
lighting.PresetChanged += preset => Debug.Log(preset.name);
```

Los números y los colores se interpolan y la dirección del sol sigue el giro más corto. Lo que no se puede mezclar (el material del skybox, el modo de luz ambiente, la niebla activada o no, el tipo de sombra) cambia **a mitad** de la mezcla. Un ciclo día-noche suave, por tanto, funciona mejor con skyboxes procedurales o con el mismo material en todos los presets. Si el ambiente sale del skybox, Unity actualiza la iluminación ambiente al terminar la mezcla.

### Postproceso (Volume de URP)

Si el proyecto tiene URP (`com.unity.render-pipelines.core` 14 o superior), aparece `Lighting Volume Bridge`. Ponlo en el mismo objeto que el controlador y arrastra al campo **Volume** el `Volume` global de la escena. Si el preset tiene un Volume Profile, se asigna a ese Volume a mitad de la mezcla; si no lo tiene, el Volume no cambia. Con un cambio de profile, no se interpolan los parámetros: para fundidos suaves de postproceso usa dos Volumes y sus pesos.

El preset guarda el profile como un `ScriptableObject` genérico, así que el asset no necesita URP: el puente es lo único que lo convierte en `VolumeProfile`.

## Gestor de bake

Hornea varias escenas una tras otra sin bloquear el editor: abre la escena, lanza `Lightmapping.BakeAsync` (que hornea lightmaps, light probes y reflection probes), espera a que acabe, guarda la escena y pasa a la siguiente. Mientras tanto puedes seguir trabajando.

- **Add open scenes** y **Add scenes in Build Settings** rellenan la cola, que se guarda en `ProjectSettings/StudioRendering.asset` y se comparte con el equipo.
- Cada escena necesita un asset de **Lighting Settings** con **Auto Generate desactivado** (el bake asíncrono solo funciona bajo demanda). Si no, esa escena se marca como fallida con el motivo y el resto sigue.
- Antes de empezar pide guardar las escenas abiertas con cambios, y no funciona en Play mode.
- **Cancel** detiene el bake en marcha y salta las escenas que no habían empezado.
- Si Unity recompila scripts mientras hornea, la cola se pierde (el bake de Unity sigue, pero el resto de escenas no).

## Validador de render

Revisa las escenas abiertas (y, si lo marcas, todos los materiales de `Assets`):

| Aviso | Gravedad | Qué significa |
|---|---|---|
| Shader roto | Error | El material no tiene shader, no compila o no está soportado: se ve rosa. |
| Shader del pipeline antiguo | Warning | `Standard`, `Legacy Shaders/*`, `Mobile/*`, `Nature/*` o `Particles/Standard*` en un proyecto con URP. |
| Slot de material vacío | Warning | Un `Renderer` tiene un hueco sin material. |
| Demasiadas luces en tiempo real | Warning | Más luces *Realtime* (sin contar la direccional) que el límite de los ajustes (8 por defecto). |
| Demasiadas luces con sombras | Warning | Más luces *Realtime* o *Mixed* con sombras que el límite (4 por defecto). |
| Malla estática sin UVs de lightmap | Warning | Un objeto con *Contribute GI* que recibe lightmaps tiene una malla (de un asset) sin segundo canal de UV. Activa **Generate Lightmap UVs** en el modelo. |
| Falta el bake | Warning | La escena tiene luces *Baked* o *Mixed* y ningún dato de iluminación. |
| Falta el skybox | Warning | La luz ambiente sale del skybox y la escena no tiene material de skybox. |
| Base Map vacío | Info | Opcional (apagado por defecto): un color liso sin textura es normal. |

Pulsa un material con asset para seleccionarlo. Cada regla se explica en [reglas del validador](Documentation~/validator-rules.md). Las escenas se leen por tandas, sin congelar el editor.

## Comprobación previa de la build

Con el Build Manager instalado, la build ejecuta el validador sobre las escenas abiertas: los **errores** (materiales rosa) bloquean la build; los avisos no. Se puede apagar, o ampliar a todos los materiales del proyecto, en **Project Settings > Studio > Lighting and Rendering**.

## Comandos de la Debug Console

Con `com.studio.debug` instalado, y solo en el editor y en builds de desarrollo:

| Comando | Qué hace |
|---|---|
| `lighting` | Lista los presets del controlador y el actual. |
| `lighting-set <preset> [segundos]` | Mezcla a un preset. Sin segundos usa el valor por defecto del controlador; `0` es inmediato. |
| `render-stats` | Muestra pipeline, calidad, luces, renderers y tiempo del último frame. La primera vez arranca las mediciones; **desde la segunda llamada** añade draw calls, SetPass calls y triángulos (en el editor son los del editor). |

## Avisos en el Inspector

**Lighting Preset Controller** avisa de una lista de presets vacía, de un Start Preset que no está en la lista y de Apply On Start sin Start Preset. Se actualiza solo. Necesita el núcleo 0.7.0 (`StudioInspector`).

## Qué no hace

- No sustituye a la ventana Lighting de Unity: edita los ajustes de la escena, no los de bake (resolución de lightmaps, samples...).
- No interpola el postproceso entre dos presets ni cambia el skybox suavemente (ver arriba).
- No mira los prefabs ni los materiales de paquetes: solo los objetos de las escenas abiertas y, si lo pides, los materiales de `Assets`.
- No cuenta las luces de otras escenas aditivas que no estén cargadas.

## Más información

- [Reglas del validador](Documentation~/validator-rules.md)
- Los cambios de cada versión están en `CHANGELOG.md`.
