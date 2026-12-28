# Changelog

Cambios del monorepo. Cada paquete lleva además su propio `CHANGELOG.md` con el detalle.

## 2026-12-28: la cámara en tercera persona no atraviesa paredes ni techos

Character Controller 0.2.4. Al caminar pegado a una pared, la comprobación de obstáculos empezaba en el hombro, que ya estaba dentro de la pared, y desde ahí no la veía. En una cueva hecha de una sola malla eso apagaba toda la colisión y se veía el exterior. Ahora empieza dentro del jugador, el plano cercano de la cámara se ajusta para no cortar la pared que toca, la cámara vuelve a alejarse poco a poco y, si queda pegada al jugador, su cuerpo se oculta y conserva la sombra.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.controller` | 0.2.4 | `com.studio.controller-v0.2.4` |

## 2026-12-22: la cámara en tercera persona no choca con el jugador

Character Controller 0.2.3. En tercera persona, al correr hacia la cámara, la imagen se rompía: la cámara sigue al jugador con un pequeño retraso, la cápsula del propio jugador quedaba en medio y se tomaba por una pared. La comprobación de obstáculos ignora ahora al jugador, también con Cinemachine (por el tag del jugador, que pasa a ser `Player` si no tiene ninguno).

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.controller` | 0.2.3 | `com.studio.controller-v0.2.3` |

## 2026-12-18: Project Settings > Studio sin secciones solapadas

Núcleo 0.8.2. `Edit > Project Settings > Studio` dibujaba las secciones de los módulos unas sobre otras (campos, etiquetas y avisos montados, alturas colapsadas). Una página de Project Settings hecha con UI Toolkit tiene altura fija y Unity no la desplaza; con más de 15 módulos el contenido era más alto que la ventana y el layout lo encogía hasta que cabía. La página tiene ahora su propio scroll vertical y cada sección conserva su altura.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.tools` | 0.8.2 | `com.studio.tools-v0.8.2` |

## 2026-12-18: el Module Manager solo ofrece versiones con tag

Núcleo 0.8.1. Instalar un módulo desde `Studio > Settings > Module Manager` fallaba con «Could not clone ... Make sure [tag] is a valid branch name, tag or full commit hash» cuando el catálogo (que se lee de `main`) anunciaba una versión cuyo tag aún no estaba subido (Scene Loader 0.1.4, Debug Console 0.2.1 y Physics 0.1.1 hasta esta release). Ahora el Module Manager consulta los tags del remoto (`git ls-remote --tags`) e instala la versión más reciente que tenga tag; si la del catálogo no la tiene, lo indica en la tarjeta. `scripts/check-catalog-tags.sh` comprueba lo mismo desde la línea de comandos. Un fallo temporal de GitHub (HTTP 503 en `Logs/upm.log`) se arregla esperando y pulsando Refresh.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.tools` | 0.8.1 | `com.studio.tools-v0.8.1` |
| `com.studio.debug` | 0.2.1 | `com.studio.debug-v0.2.1` |
| `com.studio.physics` | 0.1.1 | `com.studio.physics-v0.1.1` |
| `com.studio.scenes` | 0.1.4 | `com.studio.scenes-v0.1.4` |

## 2026-12-18: comandos duplicados de la Debug Console

Arreglo de la consola: al abrirse avisaba de dos comandos duplicados. `timescale` estaba en la Debug Console y en Physics (se quita el de Physics, que hacía lo mismo) y `load` estaba en el Save System y en el Scene Loader (el de escenas pasa a `loadscene`; `load [ranura]` sigue siendo del Save System). La consola abre también con el carácter `º` cuando el teclado no envía código de tecla. No hay más nombres repetidos en el monorepo.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.debug` | 0.2.1 | `com.studio.debug-v0.2.1` |
| `com.studio.physics` | 0.1.1 | `com.studio.physics-v0.1.1` |
| `com.studio.scenes` | 0.1.4 | `com.studio.scenes-v0.1.4` |

## 2026-12-18: comandos y CLI, Game Feel, poses, capas de terreno, mazmorras y decals

Núcleo 0.8.0: **Commands** (`Studio > QA and Debug > Commands`), operaciones de Studio que se ejecutan sin abrir sus ventanas, con `StudioBatch.Run` para la línea de comandos de Unity y un puente con la CLI de Unity (`unity command studio ...`, solo si `com.unity.pipeline` 1.0.0 o superior está instalado). Módulo nuevo `com.studio.gamefeel` 0.1.0 (Game Feel: temblor de cámara, hit-stop y cámara lenta). Interaction 0.3.0: poses, IK y agarre. Terrain 0.3.0: capas no destructivas, caminos y ríos. Level Design 0.5.0: generador de mazmorras y decals con URP. Debug Console 0.2.0: comandos `console.list` y `console.run`. Todos los paquetes llevan sus `.meta`.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.tools` | 0.8.0 | `com.studio.tools-v0.8.0` |
| `com.studio.debug` | 0.2.0 | `com.studio.debug-v0.2.0` |
| `com.studio.interaction` | 0.3.0 | `com.studio.interaction-v0.3.0` |
| `com.studio.gamefeel` | 0.1.0 | `com.studio.gamefeel-v0.1.0` |
| `com.studio.terrain` | 0.3.0 | `com.studio.terrain-v0.3.0` |
| `com.studio.leveldesign` | 0.5.0 | `com.studio.leveldesign-v0.5.0` |

- Debug Console exige el núcleo 0.8.0 o superior (`minCoreVersion`); Game Feel, Terrain y Level Design exigen 0.7.0 o superior; Interaction mantiene 0.4.0. No cambia ningún otro paquete.

## 2026-12-17: núcleo 0.7.0 y mejoras de módulos

Núcleo 0.7.0: avisos en el Inspector (`StudioInspector`), densidad de interfaz, estados de carga/vacío/error, barra de herramientas, filtro de secciones, recientes y presets por herramienta, y `Studio > Help > Shortcuts`. Módulo nuevo `com.studio.dialogue` 0.1.0 (Dialogue and Quests). Mejoras: Build Size (build), Workspace (project), Project Explorer y plantillas de importación (assets), puntos de interacción (interaction), menú de opciones (uikit), sensores y utilidad (behaviourtree), caminos, splines y límites de pendiente en el Prefab Painter (leveldesign), erosión por agua y vegetación (terrain), avisos en el Inspector (rendering, scenes, sound, streaming), correcciones CS0618 (dialogue, rendering) y nota sobre el cifrado (save). Todos los paquetes llevan sus `.meta`.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.tools` | 0.7.0 | `com.studio.tools-v0.7.0` |
| `com.studio.rendering` | 0.1.1 | `com.studio.rendering-v0.1.1` |
| `com.studio.scenes` | 0.1.3 | `com.studio.scenes-v0.1.3` |
| `com.studio.sound` | 0.1.3 | `com.studio.sound-v0.1.3` |
| `com.studio.streaming` | 0.1.2 | `com.studio.streaming-v0.1.2` |
| `com.studio.terrain` | 0.2.0 | `com.studio.terrain-v0.2.0` |
| `com.studio.leveldesign` | 0.4.0 | `com.studio.leveldesign-v0.4.0` |
| `com.studio.behaviourtree` | 0.2.0 | `com.studio.behaviourtree-v0.2.0` |
| `com.studio.dialogue` | 0.1.0 | `com.studio.dialogue-v0.1.0` |
| `com.studio.assets` | 0.3.0 | `com.studio.assets-v0.3.0` |
| `com.studio.build` | 0.2.0 | `com.studio.build-v0.2.0` |
| `com.studio.project` | 0.2.0 | `com.studio.project-v0.2.0` |
| `com.studio.interaction` | 0.2.0 | `com.studio.interaction-v0.2.0` |
| `com.studio.uikit` | 0.2.0 | `com.studio.uikit-v0.2.0` |
| `com.studio.save` | 0.1.3 | `com.studio.save-v0.1.3` |

- Rendering, Scenes, Sound, Streaming, Terrain, Level Design, Behaviour Tree y Dialogue exigen el núcleo 0.7.0 o superior (`minCoreVersion`); Project exige 0.6.0 o superior. Assets, Build, UI Kit e Interaction mantienen 0.4.0.

## 2026-12-17: panel de salud y búsqueda global

Núcleo 0.6.0: panel **Health** (`Studio > QA and Debug > Health`), con las comprobaciones previas de todos los módulos y reparaciones seguras (`IStudioPreflightFix`), y búsqueda global (proveedor `studio:` de la ventana Search de Unity). `com.studio.scenes` 0.1.2 y `com.studio.streaming` 0.1.1 ofrecen reparaciones en ese panel.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.tools` | 0.6.0 | `com.studio.tools-v0.6.0` |
| `com.studio.scenes` | 0.1.2 | `com.studio.scenes-v0.1.2` |
| `com.studio.streaming` | 0.1.1 | `com.studio.streaming-v0.1.1` |

- Scenes y Streaming exigen el núcleo 0.6.0 o superior (`minCoreVersion`). No cambia ningún otro paquete.

## 2026-12-17: World Streaming

Módulo nuevo `com.studio.streaming` 0.1.0 (World Streaming, con los `.meta` incluidos) y `com.studio.scenes` 0.1.1, que añade `StudioScenes.KeepLoaded` y `ReleaseKept` para el streaming.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.scenes` | 0.1.1 | `com.studio.scenes-v0.1.1` |
| `com.studio.streaming` | 0.1.0 | `com.studio.streaming-v0.1.0` |

- Exigen el núcleo 0.4.0 o superior (`minCoreVersion`). No cambia ningún otro paquete.

## 2026-12-17: Scenes

Módulo nuevo `com.studio.scenes` 0.1.0 (carga de escenas sobre el `SceneManager` nativo), con los `.meta` incluidos.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.scenes` | 0.1.0 | `com.studio.scenes-v0.1.0` |

- Exige el núcleo 0.4.0 o superior (`minCoreVersion`). No cambia ningún otro paquete.

## 2026-12-17: Physics

Módulo nuevo `com.studio.physics` 0.1.0 (herramientas sobre PhysX 3D nativo), con los `.meta` incluidos.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.physics` | 0.1.0 | `com.studio.physics-v0.1.0` |

- Exige el núcleo 0.4.0 o superior (`minCoreVersion`). No cambia ningún otro paquete.

## 2026-12-17: Lighting & Rendering

Módulo nuevo `com.studio.rendering` 0.1.0 (presets de iluminación, validador de render, bakes por escena, comprobación previa de la build y comandos de consola), con los `.meta` incluidos.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.rendering` | 0.1.0 | `com.studio.rendering-v0.1.0` |

- Exige el núcleo 0.4.0 o superior (`minCoreVersion`). No cambia ningún otro paquete.

## 2026-12-17: documentación, arreglos y dos módulos nuevos

Núcleo 0.5.0: visor `Studio > Help > Documentation` y botón **?** en cada ventana. Los módulos incorporan su documentación y capturas, y se corrigen los avisos y errores de compilación (`PackageInfo` ambiguo, símbolo `DEVELOPMENT_BUILD` obsoleto y APIs obsoletas del Debug Console). Módulos nuevos: Localization y Animation.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.animation` | 0.1.1 | `com.studio.animation-v0.1.1` |
| `com.studio.assets` | 0.2.3 | `com.studio.assets-v0.2.3` |
| `com.studio.behaviourtree` | 0.1.2 | `com.studio.behaviourtree-v0.1.2` |
| `com.studio.build` | 0.1.2 | `com.studio.build-v0.1.2` |
| `com.studio.characters` | 0.1.2 | `com.studio.characters-v0.1.2` |
| `com.studio.controller` | 0.2.2 | `com.studio.controller-v0.2.2` |
| `com.studio.debug` | 0.1.2 | `com.studio.debug-v0.1.2` |
| `com.studio.interaction` | 0.1.2 | `com.studio.interaction-v0.1.2` |
| `com.studio.inventory` | 0.1.1 | `com.studio.inventory-v0.1.1` |
| `com.studio.leveldesign` | 0.2.2 | `com.studio.leveldesign-v0.2.2` |
| `com.studio.localization` | 0.1.0 | `com.studio.localization-v0.1.0` |
| `com.studio.optimization` | 0.1.2 | `com.studio.optimization-v0.1.2` |
| `com.studio.project` | 0.1.2 | `com.studio.project-v0.1.2` |
| `com.studio.save` | 0.1.2 | `com.studio.save-v0.1.2` |
| `com.studio.sound` | 0.1.2 | `com.studio.sound-v0.1.2` |
| `com.studio.terrain` | 0.1.2 | `com.studio.terrain-v0.1.2` |
| `com.studio.tools` | 0.5.0 | `com.studio.tools-v0.5.0` |
| `com.studio.uikit` | 0.1.2 | `com.studio.uikit-v0.1.2` |

- Los módulos nuevos (`com.studio.localization`, `com.studio.animation`) y todos los demás exigen el núcleo 0.4.0 o superior (`minCoreVersion`).
- `com.studio.animation-v0.1.0` salió sin los `.meta` del paquete: usa `com.studio.animation-v0.1.1`. Los tags publicados no se mueven.

## 2026-12-17: primera publicación

Primera versión publicada del ecosistema Studio: el núcleo (0.4.0) y 15 módulos. Incluye las ventanas adaptables a cualquier ancho (núcleo 0.4.0, `minCoreVersion` 0.4.0 en todos los módulos) y el módulo Inventory.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.assets` | 0.2.2 | `com.studio.assets-v0.2.2` |
| `com.studio.behaviourtree` | 0.1.1 | `com.studio.behaviourtree-v0.1.1` |
| `com.studio.build` | 0.1.1 | `com.studio.build-v0.1.1` |
| `com.studio.characters` | 0.1.1 | `com.studio.characters-v0.1.1` |
| `com.studio.controller` | 0.2.1 | `com.studio.controller-v0.2.1` |
| `com.studio.debug` | 0.1.1 | `com.studio.debug-v0.1.1` |
| `com.studio.interaction` | 0.1.1 | `com.studio.interaction-v0.1.1` |
| `com.studio.inventory` | 0.1.0 | `com.studio.inventory-v0.1.0` |
| `com.studio.leveldesign` | 0.2.1 | `com.studio.leveldesign-v0.2.1` |
| `com.studio.optimization` | 0.1.1 | `com.studio.optimization-v0.1.1` |
| `com.studio.project` | 0.1.1 | `com.studio.project-v0.1.1` |
| `com.studio.save` | 0.1.1 | `com.studio.save-v0.1.1` |
| `com.studio.sound` | 0.1.1 | `com.studio.sound-v0.1.1` |
| `com.studio.terrain` | 0.1.1 | `com.studio.terrain-v0.1.1` |
| `com.studio.tools` | 0.4.0 | `com.studio.tools-v0.4.0` |
| `com.studio.uikit` | 0.1.1 | `com.studio.uikit-v0.1.1` |

- El núcleo (`com.studio.tools`) es lo único que se instala a mano. El resto se instala, actualiza y quita desde el **Module Manager** (`Studio > Settings`), que lee `catalog/modules.json`.
- Las versiones del catálogo coinciden con el `package.json` de cada paquete.
- Ningún módulo declara `com.studio.tools` como dependencia (un paquete instalado por Git no puede resolverla): la compatibilidad se declara en el catálogo con `minCoreVersion`.
- Dependencias entre módulos: ninguna es obligatoria. Character Setup, Interaction System, Behaviour Tree y el puente de Cinemachine del Character Controller se activan solos si el otro paquete está instalado (`versionDefines`).
- Dependencias de Unity: `com.unity.inputsystem` (Character Controller e Interaction System). Cinemachine y Splines son opcionales.
- Los módulos se probaron solo por revisión de código; la verificación en el Editor la hace el equipo (ver `INSTALL.md`).
