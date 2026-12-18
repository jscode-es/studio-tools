# Studio Tools

Monorepo de las herramientas de Unity del estudio. Cada paquete vive en `Packages/` y es un paquete UPM independiente.

Para instalar Studio en un proyecto, lee [`INSTALL.md`](INSTALL.md). Los cambios del conjunto están en [`CHANGELOG.md`](CHANGELOG.md).

| Paquete | Descripción |
| --- | --- |
| [`com.studio.tools`](Packages/com.studio.tools/README.md) | Núcleo de Studio: menú, Dashboard, Module Manager y servicios comunes. Es el único paquete que hay que instalar a mano. |
| [`com.studio.project`](Packages/com.studio.project/README.md) | Project Setup y Workspace: crea y valida la estructura de carpetas estándar, y mueve entre escenas y favoritos. Se instala desde el Module Manager. |
| [`com.studio.assets`](Packages/com.studio.assets/README.md) | Asset Validator y Project Explorer: detecta problemas de nombres, importación y referencias rotas, y muestra dónde se usa cada asset, cuáles sobran y cuáles están repetidos. Se instala desde el Module Manager. |
| [`com.studio.build`](Packages/com.studio.build/README.md) | Build Manager: perfiles de build, numeración automática, informe y tamaño de la build (Build Size). Se instala desde el Module Manager. |
| [`com.studio.debug`](Packages/com.studio.debug/README.md) | Debug Console: consola dentro del juego con logs, FPS, memoria y comandos. Solo en el Editor y en builds de desarrollo. Se instala desde el Module Manager. |
| [`com.studio.leveldesign`](Packages/com.studio.leveldesign/README.md) | Level Design: Blockout Kit (blockout a escala real con rejilla infinita, color y medidas del jugador) y Prefab Painter (pintar o colocar prefabs con paletas compartidas, también a lo largo de un camino o una spline). Se instala desde el Module Manager. |
| [`com.studio.optimization`](Packages/com.studio.optimization/README.md) | Scene Auditor: qué hace pesada una escena (triángulos, draw calls, memoria, luces) frente a presupuestos por plataforma. Se instala desde el Module Manager. |
| [`com.studio.sound`](Packages/com.studio.sound/README.md) | Audio Manager: Sound Events con variaciones aleatorias y buses de mezcla, música con crossfade y ventana para escuchar y validar. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.uikit`](Packages/com.studio.uikit/README.md) | UI Kit: tema de UI Toolkit con variables, componentes (botón, slider, toggle, diálogo, tooltip, barra de vida), plantillas de pantalla (menú, pausa, opciones, carga) y navegación con teclado y mando. El menú de opciones guarda y aplica volumen, resolución, calidad, idioma y controles, con puentes opcionales al Audio Manager y a Localization. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.behaviourtree`](Packages/com.studio.behaviourtree/README.md) | Behaviour Tree: árboles de comportamiento visuales para NPC, con blackboard, acciones de NavMesh, sensores de vista y oído, nodos de utilidad (tiempo límite, reintentos, azar, comparar números) y depuración en vivo en Play Mode. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.save`](Packages/com.studio.save/README.md) | Save System: ranuras de guardado, autosave, JSON con versión y migraciones, cifrado opcional, componente Saveable y una ventana para ver, editar, duplicar y borrar partidas. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.terrain`](Packages/com.studio.terrain/README.md) | Terrain Toolkit: crea terrenos con tamaño estándar, los modela con ruido con semilla o un heightmap, esculpe con reglas (aplanar, suavizar, erosión, caminos) y pinta las capas automáticamente por altura y pendiente. Solo de editor. Se instala desde el Module Manager. |
| [`com.studio.controller`](Packages/com.studio.controller/README.md) | Character Controller: crea un jugador listo para jugar en primera persona, tercera persona, top-down, isométrico o 2.5D, con su cámara, movimiento (correr, agacharse, salto con coyote time, pendientes, plataformas móviles) y entrada con el Input System, configurado con perfiles. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.characters`](Packages/com.studio.characters/README.md) | Character Setup: importa un personaje con las reglas del estudio, agrupa sus clips por rol, genera el Animator Controller desde una plantilla de locomoción, crea el prefab de jugador o de NPC y lo valida. Solo de editor, con un componente opcional que enlaza las animaciones con el Character Controller. Se instala desde el Module Manager. |
| [`com.studio.interaction`](Packages/com.studio.interaction/README.md) | Interaction System: el jugador usa el mundo igual en todos los juegos. Un componente `Interactable` convierte cualquier objeto en puerta, recogida, palanca, conversación o evento propio, con llaves, mantener pulsado, resaltado y un aviso en pantalla («E · Abrir»). Puntos de interacción que dan a cada objeto una altura y un lado de uso, aviso en pantalla o sobre el objeto, detección por mirada (primera persona) o por proximidad, y una ventana que lista los interactuables de la escena con sus avisos. Integraciones opcionales con el Audio Manager y el Save System. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.dialogue`](Packages/com.studio.dialogue/README.md) | Dialogue and Quests: conversaciones con ramas y un diario de misiones para todos los juegos. Diálogos y misiones son assets, con condiciones y acciones que los conectan con objetos, misiones y marcas de historia. Un runner, una vista en pantalla y un seguimiento de misiones funcionan sin código, y un validador encuentra enlaces rotos e ids desconocidos. Integraciones opcionales con Inventory, Localization, Save System, Interaction System y Debug Console. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.gamefeel`](Packages/com.studio.gamefeel/README.md) | Game Feel: las cosas pequeñas que hacen que un golpe se sienta como un golpe. Temblor de cámara con el modelo de trauma (se aplica solo mientras la cámara se dibuja, así que funciona con cualquier script de cámara o Cinemachine), hit-stop y cámara lenta que nunca dejan el juego atascado, presets como assets, un disparador para UnityEvents y una llamada desde código. Comandos opcionales de la Debug Console (`shake`, `hitstop`). Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.inventory`](Packages/com.studio.inventory/README.md) | Inventory: objetos como assets (icono, peso, apilado, rareza, categoría), mochila limitada por huecos o por peso, equipamiento y una pantalla lista para usar, con una ventana para crear objetos y revisar la base de datos. Integraciones opcionales con el Interaction System (recogidas), el Save System y la Debug Console (`give`, `take`). Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.localization`](Packages/com.studio.localization/README.md) | Localization: herramientas sobre el paquete oficial de Unity (`com.unity.localization`): porcentaje traducido por idioma, importar y exportar CSV para traductores, buscador de claves y claves sin usar, detección de textos sin localizar en las escenas, un componente que conecta los textos de UI Toolkit con sus claves y un selector de idioma que se recuerda. Integraciones opcionales con el Save System y la Debug Console. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.animation`](Packages/com.studio.animation/README.md) | Animation: herramientas sobre el Animator nativo de Unity: validador de Animator Controllers (estados sin clip, parámetros sin usar, transiciones imposibles, loops), editor de eventos de animación con buscador, importador por lotes de FBX con presets (rig, loop, root motion) y un componente que conecta eventos de animación con sonidos y efectos sin código. Comprobación previa de la build y comandos de consola. Integraciones opcionales con el Audio Manager y la Debug Console. Se instala desde el Module Manager. |
| [`com.studio.rendering`](Packages/com.studio.rendering/README.md) | Lighting & Rendering: presets de iluminación como assets (skybox, luz ambiente, niebla, luz principal y postproceso opcional) que se aplican a la escena o se mezclan en partida, gestor de bake en segundo plano para varias escenas y validador de render (materiales rosa, shaders del pipeline antiguo, slots vacíos, luces de más, mallas estáticas sin UVs de lightmap). Comprobación previa de la build y comandos de consola opcionales. Su código de juego se incluye en las builds. Se instala desde el Module Manager. |
| [`com.studio.physics`](Packages/com.studio.physics/README.md) | Physics: presets de capas y matriz de colisiones con vista previa y vuelta atrás, validador de físicas (colliders cóncavos, Rigidbodies sin collider, escalas, triggers que no se disparan, masas), materiales físicos, depurador de colliders y comandos de consola. Solo PhysX nativo (3D). |
| [`com.studio.scenes`](Packages/com.studio.scenes/README.md) | Scenes: carga asíncrona de escenas con progreso y transición (fundido o pantalla de carga del UI Kit), grupos de escenas, escena Bootstrap, sincronización de Build Settings y validador de escenas. Solo `SceneManager` nativo. |
| [`com.studio.streaming`](Packages/com.studio.streaming/README.md) | World Streaming: mundos grandes divididos en celdas (escenas aditivas) que se cargan y descargan alrededor del jugador, con capas por distancia, origen flotante opcional, divisor de escenas y terrenos, mapa de celdas y validador. Se conecta con Scene Loader, Save System y la Debug Console. Menú: **Studio > World Building > World Streaming** |
| `com.studio.<módulo>` | Otros módulos (iluminación...). Se instalan desde el Module Manager. |

`catalog/modules.json` es el catálogo de módulos disponibles, que lee el Module Manager.

## Usar Studio en un proyecto

Añade solo el núcleo a `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.studio.tools": "https://github.com/jscode-es/studio-tools.git?path=/Packages/com.studio.tools#com.studio.tools-v0.8.1"
  }
}
```

El repositorio es privado: cada miembro del equipo necesita Git instalado y acceso a `jscode-es/studio-tools` con sus credenciales. Después, el resto de módulos se instalan desde **Studio > Settings > Module Manager**.

Mientras no exista el tag `com.studio.tools-v0.8.1`, usa `#main` para seguir la rama principal.

## Desarrollo local

Con este repositorio clonado en `F:\game\studio`, enlaza el paquete desde el `manifest.json` del proyecto de pruebas (la ruta es relativa a su carpeta `Packages`):

```json
"com.studio.tools": "file:../../studio/Packages/com.studio.tools"
```

Para probar un catálogo local sin publicar, en el editor ejecuta `EditorPrefs.SetString("Studio.CatalogLocalPath", @"F:\game\studio\catalog\modules.json")`.

## Versionado y publicación

Cada paquete se versiona de forma independiente con SemVer. La versión publicada se marca con un tag `<paquete>-v<versión>` (por ejemplo `com.studio.tools-v0.1.0`). Detalles en [Publicar módulos](Packages/com.studio.tools/Documentation~/publishing-modules.md).
