# Studio Terrain Toolkit

Módulo de Studio para World Building. Crea la base de los escenarios exteriores rápido y siempre igual: el terreno, su forma y sus capas de material.

- Paquete UPM: `com.studio.terrain` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > World Building > Terrain Toolkit**
- Es solo de **editor**: no añade nada a las builds. El terreno resultante es un `Terrain` normal de Unity.

![Ventana Terrain Toolkit](Documentation~/images/terrain-toolkit.png)

## Qué hace

Una ventana con cuatro secciones, de arriba abajo:

1. **Create**: crea un terreno con un tamaño y una resolución estándar (Small 500 m, Medium 1000 m, Large 2000 m, o Custom). Guarda su `TerrainData` en `Assets/_Project/Terrain` y coloca el terreno **centrado en el origen**.
2. **Shape**: da forma al terreno.
   - **Ruido con semilla**: presets *Plains*, *Hills* y *Mountains* y todos los parámetros (tamaño de rasgos, octavas, persistencia, lacunaridad, crestas, potencia, altura usada y borde de isla). La misma semilla da siempre el mismo terreno.
   - **Importar un heightmap**: desde una textura legible, o desde un archivo **RAW de 16 bits** cuadrado (por ejemplo 1025 x 1025). Se reescala a la resolución del terreno. Un PNG de 8 bits da escalones visibles: usa RAW para terrenos buenos.
3. **Sculpt with rules**: esculpe con reglas, siempre sobre el terreno elegido.
   - **Flatten zone**: aplana un círculo alrededor de un objeto de la escena (radio y caída configurables), a la altura de su centro o a una altura fija.
   - **Smooth zone / Smooth all**: suaviza una zona o todo el terreno.
   - **Erode**: erosión simple por deslizamiento: el material cae donde la pendiente supera un ángulo estable. Conserva el material total.
   - **Carve path**: abre un camino a través de los hijos de un objeto (en el orden de la Jerarquía), con una curva suave. La anchura y la caída son configurables, y la altura del camino sigue la del terreno, promediada (*Levelling*) para que las pendientes sean suaves.
4. **Paint automatically**: reparte las capas del terreno según la **altura y la pendiente**. Las reglas se guardan en un asset (`TerrainPaintRules`) que el equipo comparte.

Toda operación que cambia el terreno es **un paso de Undo** (Ctrl+Z). Las que reemplazan el terreno entero (generar, importar, pintar) piden confirmación. La generación, la erosión y el pintado muestran una barra de progreso con **Cancelar**: si cancelas, el terreno no cambia.

## Flujo recomendado

1. Crea el terreno (sección 1).
2. Genera el relieve con un preset y ajústalo (sección 2). Cambia la semilla hasta que te guste.
3. Coloca un objeto vacío donde vaya una zona de juego o un pueblo y aplánala. Pon varios objetos hijos de un padre para trazar un camino y córtalo (sección 3).
4. Crea el asset de reglas, asigna un **Terrain Layer** a cada una y pulsa **Apply paint** (sección 4).

## Reglas de pintado

`Assets > Create > Studio > Terrain > Paint Rules` o el botón **New rules asset** (crea uno con cuatro reglas: hierba como base, arena, nieve y roca). Cada regla tiene:

| Campo | Qué hace |
|---|---|
| Layer | El `TerrainLayer` que se pinta. **Obligatorio** (los asigna el proyecto: Studio no incluye texturas) |
| Min/Max Height (m) y Height Falloff | Banda de alturas donde aparece, y metros de transición fuera de la banda |
| Min/Max Slope (grados) y Slope Falloff | Igual, con la pendiente |
| Noise Amount y Scale | Rompe los bordes con ruido para que no sigan líneas limpias |

La **primera regla es la base**: cubre todo y sus rangos se ignoran. Cada regla siguiente se pinta **encima** de las anteriores, así que el orden es la prioridad (por defecto: hierba, arena, nieve y, al final, roca, que gana en las pendientes). Las alturas están en **metros**, así que las reglas dependen del tamaño del terreno: las de ejemplo están pensadas para un terreno de 300 m de alto.

El pintado **reemplaza** las capas del terreno por las del asset.

## Cómo está hecho

El cálculo vive en clases puras sin escena (`HeightmapOps`, `HeightmapGenerator`, `PathCarver`, `SplatCalculator`...), trabajan sobre `float[,]` con el mismo orden que `TerrainData.GetHeights` y tienen sus tests. La ventana y `TerrainEditing` son la capa fina que habla con Unity.

## Límites conocidos

- **No incluye todavía la conexión con el Prefab Painter** (repartir vegetación y rocas siguiendo las mismas reglas). Es el siguiente paso natural y se añadiría como integración opcional.
- Los caminos se definen con los hijos de un objeto, no con splines de Unity. Para un trazado largo basta con colocar más hijos.
- Las operaciones se calculan de una vez, con barra de progreso y cancelación, no repartidas en varios frames. Una erosión larga sobre un terreno de 2049 puede tardar unos segundos.
- El terreno se supone sin rotar. El pintado funciona con un solo terreno (sin mosaicos de terrenos vecinos).
- Los terrenos grandes ocupan memoria en el Undo: cada paso guarda una copia del `TerrainData`.
- No crea ciudades ni interiores: eso va con el Blockout Kit.

## Tests

Tests de EditMode en `Tests/Editor`: operaciones de heightmap (normalizar, muestreo, reescalado, máscaras, aplanado, suavizado, erosión), generador (determinismo, rangos, isla, cancelación), importación (RAW en los dos órdenes de bytes, texturas), curva y carving de caminos, cálculo del pintado (bandas, pendiente, prioridad, suma 1, ruido repetible), reglas de pintado, tamaños y resoluciones válidos, y la lectura y escritura sobre un `TerrainData` real.
