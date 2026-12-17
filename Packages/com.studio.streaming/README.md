# Studio World Streaming

Módulo de Studio para mundos grandes. Sirve para que un mapa enorme se cargue y descargue solo alrededor del jugador, sin pantallas de carga ni tirones, y para encontrar rápido qué celda falta, pesa demasiado o se rompe al descargarse.

- Paquete UPM: `com.studio.streaming` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > World Building > World Streaming**
- Usa solo el `SceneManager` y `TerrainData` nativos de Unity, sin Addressables.
- El cargador (`World Streamer`, el planificador y los eventos) se incluye en las builds. La ventana, el divisor de escenas y terrenos, el mapa y el validador no.
- Se conecta, si están instalados, con **Scene Loader** (`com.studio.scenes` 0.1.1 o superior), **Save System** (`com.studio.save`) y **Debug Console** (`com.studio.debug`). Ninguno es obligatorio.

![Ventana World Streaming](Documentation~/images/streaming.png)

## Cómo funciona

El mundo se divide en una **rejilla de celdas cuadradas** de tamaño fijo. Cada celda es una **escena aditiva**. El `World Streamer` mira dónde está el jugador (su **Focus**) cada cuarto de segundo y decide:

- **Cargar** una celda cuando su borde está a menos del **radio de carga**.
- **Descargarla** cuando está a más del **radio de descarga**. Ese radio es siempre igual o mayor que el de carga, así una celda en el borde no entra y sale sin parar (histéresis).
- **Prioridad:** primero lo más cercano; entre dos celdas igual de cerca, la que queda en la dirección en la que se mueve el jugador (**Look ahead**). Nunca hay más cargas a la vez que **Max concurrent loads**, contando las que ya están en marcha.

El cálculo es C# puro (`StreamingPlanner`), con tests, y no depende de ninguna escena.

### Capas por distancia

Cada celda puede tener **varias capas**, cada una con su propia escena y sus radios. Por ejemplo: `Terrain` (se ve de lejos, 600 m), `Buildings` (300 m) y `Details` (60 m, los objetos pequeños y los NPC). Así los detalles solo existen cerca y el terreno se ve a lo lejos. Para decidir a qué capa va un objeto al partir una escena, añade el componente **Streaming Layer Tag** (Add Component > Studio > World) a su raíz y escribe el nombre de la capa.

## Primeros pasos

1. Abre **Studio > World Building > World Streaming**, pestaña **World**, escribe un nombre y pulsa **Create**. Ajusta el **Cell size**, las **Layers** (al menos una, `Base`) y los radios.
2. Pulsa **Add a World Streamer to the open scene**. Hazlo en una escena que siempre esté cargada (por ejemplo la Bootstrap). Apunta su **Focus** al jugador; si hay una cámara principal, se asigna sola.
3. Abre la escena que quieres partir (guardada y sola, sin otras escenas abiertas), pestaña **Split**, **Preview** y **Split into cells**.
4. Pestaña **Validator**: **Check the world**.
5. Pulsa Play: las celdas cercanas se cargan y las lejanas se descargan.

## Partir el mundo

### Partir una escena

**Split > Split the open scene** reparte los objetos de primer nivel de la escena abierta en celdas:

- Cada objeto va a la celda que contiene el **centro de sus límites** (renderers, terrenos y, si no hay, colliders). Si tiene un **Streaming Layer Tag**, a esa capa; si no, a la primera.
- Se quedan fuera, en la escena original, las cámaras, los `Audio Listener`, las luces direccionales y los objetos cuyo nombre empieza por `_`.
- La **vista previa** dice cuántas celdas y objetos salen y avisa de:
  - objetos que **sobresalen** de su celda (desaparecen con ella aunque se vea su otro extremo),
  - **referencias entre celdas**: un campo que apunta a un objeto que irá a otra celda. Unity no guarda referencias entre escenas, así que ese campo quedaría vacío.
- Al confirmar se crean las escenas `Mundo_x_z_Capa.unity` en `Assets/_Project/Scenes/Streaming/<mundo>`, se registran en el mundo y, si lo dejas activado, se añaden a las Build Settings. **La escena original no se modifica en disco**: los objetos se mueven en memoria y la escena se vuelve a abrir. No se puede deshacer con Ctrl+Z; bórrala cuando estés conforme.

### Partir un terreno

**Split > Split a terrain** corta un terreno grande en teselas cuadradas con las mismas alturas, texturas y capas de terreno:

- El terreno debe ser cuadrado, y su resolución de alturas menos uno debe dividirse entre las teselas por igual, de modo que cada tesela quede en `2^n + 1` (33, 65, 129...). La ventana lo comprueba y dice qué falla.
- Cada tesela es su propio asset `TerrainData` y comparte el `Grouping ID` del original, así Unity las conecta.
- **No se copian** árboles, hierba ni detalles: píntalos de nuevo en las teselas.
- El terreno original se **oculta, no se borra**; Ctrl+Z recupera los objetos (los assets nuevos se quedan).
- Después usa **Split the open scene** para llevar cada tesela a su celda. Lo ideal es que la tesela mida lo mismo que la celda.

## El mapa de celdas

La pestaña **Map** dibuja la rejilla (hasta 40 × 40 celdas): gris = cerrada, azul = abierta en el editor, amarillo = cargando y verde = cargada en Play. Se actualiza cada medio segundo en Play. El tooltip de cada celda lista sus escenas y su **tamaño en disco**, que es lo más parecido a su memoria que se puede saber sin cargarla.

- Haz clic en celdas para seleccionarlas y **Open selected** las abre juntas, de forma aditiva, para editar a ambos lados de un borde. **Close selected** las cierra (guarda antes: no se conservan los cambios).
- En la **Scene view** se dibuja la cuadrícula con las coordenadas de cada celda y su estado, solo las cercanas al pivote de la vista. Se puede apagar en la pestaña **World** o en **Project Settings > Studio > World Streaming**. En Play, el `World Streamer` dibuja además el radio de carga y de descarga como gizmos.

## Origen flotante

Muy lejos del origen, los números de coma flotante pierden precisión y las físicas y la cámara tiemblan. Con **Floating origin** en el `World Streamer`, cuando el Focus pasa de **Origin threshold** metros, el mundo se recoloca: se desplazan las celdas cargadas, los objetos de **Shifted with origin** (el jugador, la cámara, efectos) y la raíz del Focus, siempre en múltiplos del tamaño de celda, y se llama a `Physics.SyncTransforms`. Las celdas que se cargan después ya entran desplazadas.

- Para avisar a otros módulos: `WorldStreaming.OriginShifted(Vector3)`. La posición de mundo real es la de la escena más `WorldStreamer.OriginOffset`.
- Hay que listar en **Shifted with origin** todo lo que esté fuera de las celdas y deba moverse con el mundo. Un `CharacterController` puede dar un tirón al recolocarse; si te pasa, desactívalo un fotograma en tu propio manejador de `OriginShifted`.
- Está **apagado** por defecto. Actívalo solo si el mundo es de varios kilómetros.

## Eventos

```csharp
using Studio.Runtime.Streaming;

WorldStreaming.CellLoaded    += (cell, layer, scene) => { /* la escena de la celda ya está activa */ };
WorldStreaming.CellUnloading += (cell, layer, scene) => { /* última oportunidad de leer la escena */ };
WorldStreaming.CellUnloaded  += (cell, layer, path)  => { };
WorldStreaming.OriginShifted += offset => { };
WorldStreaming.AddBlocker(() => miCargaEnCurso);   // pausa el streaming mientras devuelva true
```

`WorldStreamer.Active` es el streamer de la escena (o `null`); tiene `LoadedCount`, `LoadingCount`, `GetCells`, `RefreshNow`, `UnloadAll` y `InitialLoadCompleted` (las celdas de alrededor del jugador ya están cargadas: útil para quitar una pantalla de carga).

## Integraciones opcionales

- **Scene Loader** (`com.studio.scenes` 0.1.1+): añade **Streaming Scene Loader Bridge** (Add Component > Studio > World) junto al streamer. El streaming se **pausa mientras el Scene Loader carga un grupo**, y las celdas cargadas se marcan con `StudioScenes.KeepLoaded` para que un cambio de grupo no las descargue.
- **Save System** (`com.studio.save`): añade **Cell State Store** (necesita un `Saveable` en el mismo objeto). Al descargarse una celda guarda el estado de todos sus `Saveable` con id; al volver a cargarse lo restaura, así una puerta abierta sigue abierta. El almacén entra en el archivo de guardado. El guardado global también captura los `Saveable` de las celdas que están cargadas, no de las descargadas: de eso se encarga este componente.
- **Debug Console** (`com.studio.debug`): `cells` (celdas cargadas o cargando, su estado y el desplazamiento del origen) y `stream [on|off]` (pausa o reanuda el streaming; sin argumento muestra el estado).

## Validador

Pestaña **Validator**: ver [validator-rules.md](Documentation~/validator-rules.md).

## Comprobación previa de la build

Con el **Build Manager** instalado, la comprobación `studio.streaming` ejecuta el validador antes de cada build: una celda sin escena, con una escena que no existe o que no está en las Build Settings la bloquea, porque fallaría al cargarse en el juego. Los avisos no bloquean. Se puede apagar en **Project Settings > Studio > World Streaming**.

## Avisos en el Inspector

El componente **World Streamer** muestra encima de sus campos lo que le falta o no encaja: sin Streaming World (error), sin Focus (aviso), Floating Origin sin objetos que desplazar, o más de un World Streamer en la escena. Los avisos se actualizan solos al arreglar el problema. Necesita el núcleo 0.7.0 (`StudioInspector`).

## Qué no hace

- Es 2D en planta (X y Z): no divide el mundo en altura.
- No usa Addressables: las escenas de las celdas están en las Build Settings.
- No parte objetos por la mitad: un objeto que cruza un borde vive en una sola celda.
- No copia árboles, hierba ni detalles al partir un terreno.
- No mide la memoria real de una celda: muestra el tamaño del archivo de escena.
- Si una celda falla al cargarse (escena que falta o fuera de la build), se avisa una vez en consola y se salta hasta reiniciar el streamer.

## Más información

- [validator-rules.md](Documentation~/validator-rules.md): cada regla del validador y cómo arreglarla.
- [CHANGELOG.md](CHANGELOG.md)
