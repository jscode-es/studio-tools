# Studio Level Design

Módulo de Studio para diseño de niveles. Incluye el **Blockout Kit**, el **Prefab Painter**, el **Dungeon Generator** y los **Decals**.

- Paquete UPM: `com.studio.leveldesign` (requiere el núcleo `com.studio.tools` 0.4.0 o superior y URP)
- Menú: **Studio > Level Design > Blockout Kit**
- Menú: **Studio > Level Design > Prefab Painter**
- Menú: **Studio > Level Design > Dungeon Generator** (o **GameObject > Studio > Level Design > Dungeon Builder**)
- Menú: **Studio > Level Design > Decals** (solo si el proyecto tiene URP 14 o superior)
- Ajustes: **Project Settings > Studio > Blockout Kit**

![Ventana Blockout Kit](Documentation~/images/blockout-kit.png)

## Blockout Kit

Sirve para montar rápido la **versión gris del nivel** y probar escala, recorridos y jugabilidad antes de invertir en arte.

### Piezas a escala real

Cada pieza (`BlockoutPiece`) genera su propia malla a partir de una **forma** y un **tamaño en metros**: caja, rampa, escalera, cilindro y pared con puerta o ventana. El pivote es el centro de la base. Como el tamaño se cambia en el componente y no con la escala del transform, la malla nunca se deforma. Si una pieza ya tiene escala, el botón **Bake scale into size** la pasa al tamaño.

Abre **Studio > Level Design > Blockout Kit**. Hay más de 50 piezas repartidas en seis grupos: **Structure** (suelos, techo, paredes, columnas, vigas), **Openings** (paredes con puertas, portón y ventanas de varios tamaños), **Circulation** (rampas, escaleras, puente, descansillo), **Cover** (plataformas, coberturas, barreras), **Props** (cajas, mesa, banco, armario, barril, depósito) y **Volumes** (zonas y triggers).

- **Buscador:** escribe una o varias palabras (por ejemplo `stairs`, `wall window` o `cylinder`). Busca en el nombre, el grupo y la forma, sin distinguir mayúsculas, y exige todas las palabras.
- **Paginación:** 12 piezas por página, con **Previous** y **Next** y el recuento de páginas y piezas.
- **Vista previa:** cada pieza es una tarjeta con una miniatura de su forma, dibujada en isométrica y sombreada, más su nombre y sus medidas en metros.

Hay dos formas de colocar una pieza, las dos con Undo:

- **Clic:** aparece en el centro de la vista de escena, ajustada a la rejilla.
- **Arrastrar y soltar:** arrastra la tarjeta a la vista de escena. Mientras arrastras ves un **fantasma** con el contorno, el color y las medidas, ajustado a la rejilla. La pieza se apoya en la superficie que haya bajo el ratón (suelo, plataforma...) y, si no hay nada, en el plano del suelo. Al soltar se crea dentro del objeto `Blockout`.

### Rejilla infinita que no se estira

El shader `Studio/Blockout Grid` proyecta la rejilla en **espacio mundo** desde los tres ejes. Una celda mide siempre lo mismo (1 m por defecto), da igual el tamaño o la rotación de la pieza, y las líneas continúan entre piezas vecinas. Cada cinco celdas hay una línea más marcada para leer distancias a simple vista. Se ve en URP; recibe la luz principal, sombras, luz ambiente y niebla (las luces adicionales no se evalúan, a propósito).

Los materiales (`M_BlockoutGrid` y `M_BlockoutVolume`) se crean solos la primera vez en `Assets/_Project/Art/Materials/Blockout`. La carpeta y el tamaño de celda se cambian en los ajustes.

### Color

- **Todas las piezas parten del mismo gris base** (ajustable en los ajustes del proyecto). Las zonas y los triggers usan ese mismo gris, pero transparente, y no bloquean.
- Debajo del buscador, en **Colour**, hay una paleta de 25 colores: el primero es el gris base y el resto, la paleta del equipo (editable en los ajustes). **Al elegir uno, todas las miniaturas cambian a ese color y las piezas que coloques a partir de entonces salen con él.** Si tienes piezas seleccionadas, también las recolorea. El color elegido se recuerda por usuario y por proyecto, sin entrar en Git.
- **Colour** (el selector libre) hace lo mismo con cualquier color. **Apply to selection** aplica el color de trabajo a la selección y **Back to base grey** vuelve a él (miniaturas, piezas nuevas y selección).
- Las piezas en gris base **siguen** al gris base: si el equipo lo cambia en los ajustes y pulsa **Update colours and materials**, todas cambian. Las piezas con un color propio lo conservan.
- En el inspector de una pieza puedes darle un color propio (**Use custom colour**) o quitárselo.
- El color es una propiedad del renderer, así que no se crea un material por pieza.

### Medidas del jugador

En los ajustes defines las medidas del personaje: altura, radio, salto, escalón, pendiente máxima, puerta mínima y paso mínimo. El inspector de cada pieza avisa si algo no encaja: una rampa demasiado inclinada, escalones muy altos o muy estrechos, una puerta por la que no cabe el jugador, o si una cobertura se puede saltar. **Add reference to scene** dibuja en la vista de escena la cápsula del jugador, la altura de salto y la puerta mínima.

### Del blockout al arte

Selecciona piezas, elige un prefab en **Replace with final art** y pulsa **Replace selected**. El arte ocupa la posición y rotación de la pieza, con tres modos de ajuste: mantener su tamaño, **encajar sin deformar** o estirar. **Align to base** apoya la base del arte en la de la pieza. La pieza original queda en la escena, desactivada, y **Revert selected art** (o el botón del componente `Blockout Art Link`) la devuelve. En **Scene**, **Hide blockout** oculta todas las piezas en la vista de escena para juzgar el arte sin el greybox.

### Límites de esta versión

- Al arrastrar, la pieza se apoya en las superficies con colisión: las que no tienen collider (por ejemplo, un suelo ajeno al blockout) no se detectan y se usa el plano del suelo. La rotación se ajusta después con el transform.
- No usa ProBuilder: las formas libres se hacen con una malla propia. Si más adelante hace falta, se integra como paso aparte.
- Las piezas no son *static*: la malla se regenera al activarse, así que no entran en el batching estático ni en el baking de luz.
- Ya existe un blockout propio de Laila en `F:\game\packages\level_design`; este módulo es independiente y no lo sustituye ni lo modifica.

## Prefab Painter

Sirve para **vestir el nivel**: colocar rápido y con aspecto natural rocas, vegetación, props o enemigos, en lugar de uno a uno. Abre **Studio > Level Design > Prefab Painter**.

![Ventana Prefab Painter](Documentation~/images/prefab-painter.png)

### Paletas compartidas

Una **paleta** (`PrefabPalette`) es un asset (`Studio > Prefab Palette` en el menú Create, o **New palette** en la ventana) con una lista de prefabs, cada uno con su **peso** (cuántas veces sale respecto a los demás; 0 no sale nunca), el **contenedor** donde se guarda lo pintado y las reglas del pincel que mejor le van (las de unas rocas no son las de la hierba). Como es un asset, se versiona y lo usa todo el equipo; la paleta que usaste por última vez se recuerda por usuario y proyecto.

Añade prefabs **arrastrándolos desde la ventana Project** (también carpetas enteras) a la lista, o selecciónalos y pulsa **Add selected prefabs**. Cada prefab es una tarjeta con su miniatura; un clic lo **deja fuera o dentro** del pintado, el número es su peso y la **x** lo quita. La lista tiene **buscador** (nombre o carpeta) y **paginación** de 12 como el Blockout Kit.

### Pintar

Elige el modo en **Paint** (con una paleta que tenga prefabs):

- **Brush:** arrastra en la vista de escena sobre cualquier superficie. Ves un disco del tamaño del pincel y, al pintar, se reparten prefabs dentro de él. **Shift** borra, **Ctrl + rueda** cambia el tamaño del pincel y **Esc** sale. Todos los atajos del pincel están también en **Studio > Help > Shortcuts**.
- **Place:** colocación pieza a pieza. Un contorno muestra dónde y cómo caerá (con la rotación y la escala que tendrá de verdad); un clic la coloca, ajustada a la rejilla del Blockout Kit si lo activas. **R** la gira 90 grados.

Cada trazo (o colocación, o borrado) es **un solo paso de Undo** (Ctrl+Z). Mientras el modo está activo, un clic en la escena no selecciona objetos.

### Reglas del pincel (por paleta)

- **Radius**, **Density** (prefabs por m²) y **Min distance**: volver a pintar la misma zona no la satura, porque se tienen en cuenta los prefabs que ya hay.
- **Scale min/max:** escala uniforme aleatoria entre los dos valores (nunca deforma). **Random turn:** giro aleatorio sobre el eje vertical. **Max tilt:** inclinación aleatoria máxima.
- **Align to surface:** 0 los deja verticales (árboles), 1 los pone perpendiculares a la superficie (musgo, hierba en una pared).
- **Vertical offset:** mueve el prefab a lo largo de la normal; negativo, lo hunde (rocas).
- **Min slope / Max slope** (grados): solo se coloca donde el suelo tiene esa inclinación. 0 a 90 lo permite todo; baja el máximo para mantener los árboles fuera de las laderas y sube el mínimo para poner musgo o rocas solo en paredes.
- **Limit by height** con **Lowest height / Highest height** (metros, Y del mundo): solo se coloca entre esas dos alturas, por ejemplo la nieve por encima de 200 m.

### A lo largo de un camino

Para vallas, muros, farolas, árboles junto a una carretera o piedras en un río, abre **Along a path** en la ventana. Sirve con la paleta que ya tengas: los prefabs, sus pesos, la escala y el contenedor son los mismos.

1. **Crea el camino.** Con **Create a path** (o `GameObject > Studio > Level Design > Create Path`) se crea un objeto `Path` con tres hijos. Cada hijo es un punto: muévelos, añade más hijos o cámbialos de orden. Con el paquete **Splines** instalado también vale un objeto con `SplineContainer` (se usa su primera spline).
2. **Selecciónalo.** Mientras la ventana está abierta, una línea azul marca el camino y unos círculos muestran dónde caerá cada prefab.
3. **Pulsa Place along the selected path.** Todo es un solo paso de Undo.

| Regla | Qué hace |
|---|---|
| Spacing | Distancia en metros entre un prefab y el siguiente, medida a lo largo del camino. |
| Side offset | Lo mueve a la derecha del camino (negativo, a la izquierda). |
| Random side shift | Desvío aleatorio a cada lado, hasta ese valor. |
| Follow the path | Gira cada prefab para que su eje Z siga el camino. |
| Extra turn | Giro añadido, para prefabs que son largos en otro eje (90 si lo son en X). |
| Drop onto surface | Baja cada prefab hasta la superficie que tiene debajo. Sin superficie, cae al suelo (y = 0). |
| Close the loop | Une el último punto con el primero (solo en caminos de hijos; una spline cerrada ya viene cerrada). |

Si el camino tiene curvas, los prefabs se reparten por **distancia real**, no por punto: las curvas no los amontonan.

### Orden en la escena

Lo pintado va a un **contenedor** por capa, con la ruta que definas en la paleta (por ejemplo `Env/Rocks`); se crea solo, con Undo. Borrar con Shift solo afecta a los prefabs de ese contenedor, nunca al resto de la escena, y el pincel no se apoya en lo que ya pintó.

### Límites de esta versión

- Se pinta sobre colliders, sobre mallas sin collider (con la misma precisión que el resto de herramientas del editor) y, si no hay nada, sobre el plano del suelo (y = 0). Las máscaras de pendiente y de altura valen para el pincel y para un camino (en un camino, la pendiente solo cuenta con **Drop onto surface**, y el mensaje dice cuántos prefabs dejó fuera). **Place**, que coloca de uno en uno, no las aplica: ahí decides tú.
- Existe un `Scatter Brush` más completo en `F:\game\packages\level_design` (con máscaras, pinceles predefinidos y favoritos). Este módulo es independiente y no lo sustituye ni lo modifica.
- Los ajustes del pincel y del camino se guardan en la paleta: cambiarlos modifica el asset compartido.
- A lo largo de un camino se usa solo la primera spline del contenedor, y cada pulsación coloca un juego completo de prefabs: para repetir encima, deshaz primero.
- El paquete Splines es opcional: sin él el camino se hace con objetos hijos.

## Dungeon Generator

Genera mazmorras de **salas unidas por pasillos**, con puertas, paredes, una salida, un punto de inicio, puntos de aparición de enemigos y atrezo, a partir de una **semilla**. La misma semilla y los mismos ajustes dan siempre la misma mazmorra, en el editor y en una build.

### Cómo se usa

1. **Studio > Level Design > Dungeon Generator** crea (o selecciona) un objeto con el componente **Dungeon Builder**.
2. Asigna un **Dungeon Kit** (`Assets > Create > Studio > Dungeon Kit`), o pulsa **Create blockout kit** para obtener uno gris hecho con piezas del Blockout Kit en `Assets/_Project/Dungeons/BlockoutKit`. Sirve para probar el recorrido antes de tener arte.
3. Ajusta el tamaño del mapa, el número y el tamaño de las salas, la separación, el ancho de los pasillos y la probabilidad de **bucles**, y pulsa **Generate**. **New seed and generate** prueba otra variante. Es un solo paso de Undo y los objetos conservan el enlace con sus prefabs.
4. Con el objeto seleccionado, la Scene view dibuja las salas (azul), el inicio (verde), la salida (rojo) y los pasillos, aunque todavía no hayas generado nada.

### El kit

Cada pieza ocupa **una celda** (`Cell Size`, 4 m por defecto) y tiene el pivote en el centro de su base. **Floor** y **Wall** son obligatorios; el resto es opcional:

| Pieza | Dónde va |
|---|---|
| **Floor** | Una por celda. |
| **Wall** | En cada borde de una celda de suelo que da al vacío o a otra zona. Se extiende por su eje X y su espesor va en Z, centrado en el pivote; su **+Z mira hacia dentro** de la celda a la que pertenece. |
| **Door** | En cada paso entre una sala y un pasillo, con la misma orientación que la pared. Sin ella, el paso queda abierto. |
| **Ceiling** | Una por celda de suelo, a la altura `Wall Height`. |
| **Start Marker / Exit Marker** | En el centro de la sala inicial y de la sala de salida (la más lejana al inicio contando salas). |
| **Spawn Marker** | Puntos de aparición, según la densidad, en las salas que no son la inicial. |
| **Props** | Pegados a las paredes de las salas, según la densidad. La semilla elige cuál y hacia dónde miran (giros de 90°). |

### Cómo genera

Coloca salas al azar sin que se toquen, las une todas con un árbol de expansión mínima (así **siempre se puede llegar a todas**) y añade algunos pasillos extra que forman bucles. Los pasillos son en L, de centro a centro de sala, y se abre una puerta donde cruzan el borde de una sala. Con **Loop Chance** en cero la mazmorra es un árbol: un único camino entre dos salas.

### En el juego

`DungeonBuilder.Build()` funciona también con el juego en marcha: marca **Build On Start** (y **Random Seed On Start**) o llámalo con tu propia semilla. `TryGetStartPosition` y `TryGetExitPosition` dan las posiciones en el mundo, y el evento `Built` entrega el `DungeonLayout` (celdas, salas, conexiones, puertas, paredes y marcadores) para colocar al jugador, enemigos o un minimapa. El generador (`DungeonGenerator.Generate(settings, seed)`) es C# puro sin escena.

El Inspector avisa si falta el kit, si faltan suelo o pared, si con esos ajustes caben menos de dos salas (o menos de las pedidas) y si la mazmorra crearía demasiados objetos (más de 20000).

### Límites de esta versión

- Todo es una cuadrícula en planta: un solo piso, sin escaleras ni desniveles. Las salas son rectángulos y los pasillos van en L.
- No hay habitaciones prefabricadas ni "plantillas" de sala, ni llaves y puertas cerradas: solo el inicio, la salida, los enemigos y el atrezo.
- Cada celda, pared y puerta es un objeto: para mazmorras muy grandes conviene combinar mallas o usar *static batching* después de generar.
- Las piezas del kit de bloqueo guardan su malla fuera del prefab (se regenera al activarse), igual que el resto del Blockout Kit.

## Decals

Suciedad, grietas, sangre o carteles proyectados sobre cualquier superficie con el **Decal Projector de URP**. Studio no trae un sistema propio: usa el de Unity y quita el trabajo repetitivo. Abre **Studio > Level Design > Decals**. El módulo solo existe si el proyecto tiene `com.unity.render-pipelines.universal` 14.0.0 o superior.

### Qué comprueba

La parte de arriba de la ventana dice si los decals van a verse:

- **Decal Renderer Feature**: sin ella en el *Universal Renderer* los proyectores no dibujan nada. **Enable decals** la añade a todos los renderers de URP que no la tengan (con Undo), igual que el botón *Add Renderer Feature* del renderer.
- **Materiales**: un decal necesita un material hecho con un **Decal Shader Graph** (`Create > Shader Graph > URP > Decal Shader Graph`). Si seleccionas un material que no sirve, la ventana avisa.

### Prefabs de decal para el Prefab Painter

1. Selecciona uno o varios materiales de decal en la ventana Project.
2. Ajusta el tamaño (ancho, alto y **profundidad**), la distancia de dibujado, dónde empieza a desvanecerse y el desvanecimiento por ángulo.
3. Pulsa **Create prefabs from selected materials**: crea un prefab por material en `Assets/_Project/Decals`. Si arrastras una paleta del Prefab Painter a **Palette**, los añade y deja su **Align to Normal** en 1 y su inclinación máxima en 0.

Cada prefab es una raíz vacía con el proyector debajo, girado para proyectar hacia el `-Y` de la raíz. Con Align to Normal en 1 el pincel orienta la raíz según la normal de la superficie, así que el decal queda **plano sobre cualquier superficie**, con giro aleatorio y el tamaño aleatorio de la paleta (el proyector hereda la escala de la raíz). Se pintan con el pincel, con un clic o a lo largo de un camino, como cualquier otro prefab.

### Un decal suelto

Elige un material y pulsa **Place in the Scene view**: se coloca sobre la superficie del centro de la vista (o sobre el plano del suelo si no hay nada), mirando hacia dentro de ella y con un giro al azar. Después se mueve y se escala como cualquier objeto.

### La profundidad

La caja de proyección empieza justo encima de la superficie (un 25 % de la profundidad) y entra el resto. Una profundidad pequeña da decals nítidos sobre suelo plano; una mayor cubre baches y escalones, pero también "mancha" lo que haya detrás o debajo.

### Límites de esta versión

- No crea materiales de decal: hace falta un Shader Graph de decal (o un material de decal que ya tengas).
- Los proyectores no se agrupan ni se limpian solos: un nivel con miles de decals cuesta rendimiento. Usa la distancia de dibujado y no los pegues en superficies que nadie ve.
- Con el Prefab Painter, los decals pintados sobre superficies muy curvas se ven como placas planas: la proyección no se deforma con la malla.
