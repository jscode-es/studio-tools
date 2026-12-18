# Studio Terrain Toolkit

Módulo de Studio para World Building. Crea la base de los escenarios exteriores rápido y siempre igual: el terreno, su forma y sus capas de material.

- Paquete UPM: `com.studio.terrain` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > World Building > Terrain Toolkit**
- Es solo de **editor**: no añade nada a las builds. El terreno resultante es un `Terrain` normal de Unity.

![Ventana Terrain Toolkit](Documentation~/images/terrain-toolkit.png)

## Qué hace

Una ventana con seis secciones, de arriba abajo:

1. **Create**: crea un terreno con un tamaño y una resolución estándar (Small 500 m, Medium 1000 m, Large 2000 m, o Custom). Guarda su `TerrainData` en `Assets/_Project/Terrain` y coloca el terreno **centrado en el origen**.
2. **Shape**: da forma al terreno.
   - **Ruido con semilla**: presets *Plains*, *Hills* y *Mountains* y todos los parámetros (tamaño de rasgos, octavas, persistencia, lacunaridad, crestas, potencia, altura usada y borde de isla). La misma semilla da siempre el mismo terreno.
   - **Reliefs guardados**: guarda los ajustes de ruido con un nombre (**Save**), vuelve a cargarlos (**Load**) o bórralos (**Delete**). Guardar con un nombre que ya existe lo reemplaza. Se guardan para cada persona en `UserSettings`, no en el proyecto, así que no viajan por git.
   - **Importar un heightmap**: desde una textura legible, o desde un archivo **RAW de 16 bits** cuadrado (por ejemplo 1025 x 1025). Se reescala a la resolución del terreno. Un PNG de 8 bits da escalones visibles: usa RAW para terrenos buenos.
3. **Sculpt with rules**: esculpe con reglas, siempre sobre el terreno elegido.
   - **Flatten zone**: aplana un círculo alrededor de un objeto de la escena (radio y caída configurables), a la altura de su centro o a una altura fija.
   - **Smooth zone / Smooth all**: suaviza una zona o todo el terreno.
   - **Erode**: erosión simple por deslizamiento: el material cae donde la pendiente supera un ángulo estable. Conserva el material total.
   - **Erode with water**: erosión hidráulica por gotas. Cada gota rueda cuesta abajo, arranca tierra donde va rápida y la suelta donde frena: abre valles y forma abanicos de sedimento que la erosión simple no consigue. Se configuran las gotas (100000 sirven para 1000 m), la semilla (misma semilla, mismo resultado), la inercia (más alta, valles más anchos y suaves) y la capacidad de arrastre (más alta, cortes más profundos). El sedimento que sale del terreno se pierde, así que nunca se crea material.
   - **Carve path**: abre un camino a través de los hijos de un objeto (en el orden de la Jerarquía), con una curva suave. La anchura y la caída son configurables, y la altura del camino sigue la del terreno, promediada (*Levelling*) para que las pendientes sean suaves.
4. **Paint automatically**: reparte las capas del terreno según la **altura y la pendiente**. Las reglas se guardan en un asset (`TerrainPaintRules`) que el equipo comparte.
5. **Vegetation**: coloca árboles y arbustos sobre el sistema de árboles del propio terreno, con reglas de altura y pendiente. Las reglas se guardan en un asset (`TerrainVegetationRules`) que el equipo comparte.

6. **Layers (non-destructive)**: guarda la forma del terreno como una **base** más una pila de capas que puedes editar cuando quieras (ver abajo).

Toda operación que cambia el terreno es **un paso de Undo** (Ctrl+Z). Las que reemplazan el terreno entero (generar, importar, pintar) piden confirmación. La generación, la erosión y el pintado muestran una barra de progreso con **Cancelar**: si cancelas, el terreno no cambia.

## Capas no destructivas

Las secciones 2 y 3 cambian el terreno de forma definitiva (solo se deshacen con Undo). La sección 6 trabaja al revés: el terreno se **reconstruye** siempre a partir de una base guardada y de la lista de capas, así que puedes mover una colina, cambiar el ancho de un río o desactivar el ruido sin perder nada.

**Cómo se usa**

1. Con el terreno como lo quieras de base, pulsa **New stack from this terrain**. Crea un asset `TerrainLayerStack` en `Assets/_Project/Terrain` y, a su lado, un archivo `.base.bytes` con las alturas actuales (16 bits por celda, la misma precisión que usa Unity). Lleva los dos a git.
2. Elige el tipo en **Add layer** y pulsa **Add**. Cada capa tiene un interruptor, **Opacity**, y sube o baja con **Up** / **Down**: el orden importa, cada capa se aplica sobre el resultado de las anteriores.
3. Pulsa **Apply layers**: el terreno se vuelve a calcular desde la base (un solo paso de Undo, con barra de progreso y **Cancelar**). Con **Live update** se aplica solo, medio segundo después de cada cambio (hasta resolución 1025).

**Tipos de capa**

| Capa | Qué hace |
|---|---|
| **Noise** | Relieve procedural (los mismos parámetros que la sección 2) que se **suma**, se queda con el **máximo** o **reemplaza**. Puede limitarse a un área redonda. |
| **Hill** | Colina redonda (o foso con altura negativa): centro, radio, caída y altura en metros. |
| **Plateau** | Zona plana redonda para un pueblo o un campamento, a una altura fija o a la que ya tiene el centro. |
| **Smooth** | Suaviza todo el terreno o un área. |
| **Road** | Franja nivelada que sigue un camino (la misma que **Carve path**). |
| **River** | Cauce que **solo baja** a lo largo del camino, en el sentido en que lo trazaste: el fondo sigue el terreno suavizado menos la profundidad y se queda plano donde el terreno sube. Las orillas se funden con el suelo. |

**Caminos y áreas en la escena.** Una capa Road o River toma su trazado con **Path from selected object**: de los hijos del objeto seleccionado (en el orden de la Jerarquía) o, si tienes el paquete **Splines** (`com.unity.splines` 2.0 o superior), de su primer spline. Los puntos se guardan en la capa en metros del terreno, así que el camino no depende de ningún objeto de la escena. Mientras la capa está abierta se dibuja en la Scene view y sus puntos se **arrastran** con un manipulador (también el centro de las áreas, con su radio y su caída). Con **Centre on selected object** llevas un área al objeto elegido.

**Si tocas el terreno a mano.** El stack recuerda lo último que escribió. Si el terreno ya no coincide (esculpiste, erosionaste o pintaste las alturas con otra herramienta), **Apply layers** avisa antes de descartar esos cambios y deja elegir: descartarlos, cancelar o **Keep as new base** (el terreno actual pasa a ser la base y las capas se aplican encima). **Restore base** devuelve el terreno a la base sin capas, y **Use terrain as base** sustituye la base guardada por el terreno actual (no se puede deshacer, pide confirmación). La resolución del heightmap debe ser la misma que cuando se guardó la base.

La pintura automática (sección 4) y la vegetación (sección 5) siguen siendo pasos aparte: vuelve a aplicarlas después de cambiar la forma.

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

## Vegetación

`Assets > Create > Studio > Terrain > Vegetation Rules` o el botón **New rules asset** de la sección 5 (crea uno con árboles, arbustos y rocas, sin prefabs: los asigna el proyecto). Cada regla tiene:

| Campo | Qué hace |
|---|---|
| Prefab | El árbol o arbusto. **Obligatorio.** Vale cualquier prefab con malla; con un LOD Group tiene niveles de detalle |
| Density | Instancias por 1000 m2 en terreno que cumple la regla del todo |
| Min/Max Height (m) y Height Falloff | Banda de alturas donde crece, y metros de transición fuera de ella |
| Min/Max Slope (grados) y Slope Falloff | Igual, con la pendiente |
| Scale Min/Max | Escala aleatoria uniforme |
| Min Distance (m) | Distancia mínima entre dos instancias de la misma regla. 0 permite cualquiera |
| Cluster Amount y Scale | Agrupa las instancias en manchas con claros entre ellas. 0 las reparte por igual |

En el asset: la **semilla** (misma semilla, mismo bosque), el **máximo de instancias** (cada árbol cuesta tiempo de render; si se alcanza el límite, las últimas reglas quedan con menos) y si **reemplaza** los árboles que ya hay o añade a ellos. Las reglas de arriba van primero y ganan cuando se llega al límite.

**Scatter vegetation** pide confirmación si va a reemplazar árboles, y es un solo paso de Undo. **Remove all trees** quita todos los del terreno, también con Undo.

## Cómo está hecho

El cálculo vive en clases puras sin escena (`HeightmapOps`, `HeightmapGenerator`, `PathCarver`, `SplatCalculator`...), trabajan sobre `float[,]` con el mismo orden que `TerrainData.GetHeights` y tienen sus tests. La ventana y `TerrainEditing` son la capa fina que habla con Unity.

## Límites conocidos

- La vegetación usa el sistema de **árboles** del Terrain: no reparte hierba ni detalles (`DetailPrototype`), y las rocas o props sueltos se colocan mejor con el Prefab Painter. Un prefab con un solo material y sin LOD funciona, pero un bosque grande pide prefabs con LOD.
- Con **Replace existing** desactivado, los árboles nuevos se añaden a los que ya hay sin comprobar solapes con ellos.
- Los caminos de la sección 3 se definen con los hijos de un objeto. Las capas Road y River aceptan además un spline si el paquete Splines está instalado (es opcional: sin él todo sigue funcionando con hijos).
- Las capas Road y River no pintan el suelo ni colocan agua: solo modelan el relieve. El agua se pone con un plano o un shader de agua a la altura del cauce.
- Las capas trabajan sobre un solo terreno y solo con áreas redondas: no hay máscaras pintadas ni capas que dependan de otra capa.
- Las operaciones se calculan de una vez, con barra de progreso y cancelación, no repartidas en varios frames. Una erosión larga sobre un terreno de 2049 puede tardar unos segundos.
- El terreno se supone sin rotar. El pintado funciona con un solo terreno (sin mosaicos de terrenos vecinos).
- Los terrenos grandes ocupan memoria en el Undo: cada paso guarda una copia del `TerrainData`.
- No crea ciudades ni interiores: eso va con el Blockout Kit.

## Tests

Tests de EditMode en `Tests/Editor`: operaciones de heightmap (normalizar, muestreo, reescalado, máscaras, aplanado, suavizado, erosión), erosión hidráulica (misma semilla, mismo resultado; nunca crea material; alturas entre 0 y 1; cancelación), reparto de vegetación (densidad, bandas de altura y pendiente, distancia mínima, grupos, límite de instancias, prioridad entre reglas, cancelación), generador (determinismo, rangos, isla, cancelación), importación (RAW en los dos órdenes de bytes, texturas), curva y carving de caminos, cálculo del pintado (bandas, pendiente, prioridad, suma 1, ruido repetible), reglas de pintado, tamaños y resoluciones válidos, la lectura y escritura sobre un `TerrainData` real y las capas (orden y opacidad de las capas, colinas, mesetas, ruido con área, carreteras, ríos que nunca suben, formato de la base, detección de cambios a mano y lectura de caminos).
