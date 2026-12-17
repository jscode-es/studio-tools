# Studio Level Design

Módulo de Studio para diseño de niveles. Incluye el **Blockout Kit**.

- Paquete UPM: `com.studio.leveldesign` (requiere el núcleo `com.studio.tools` 0.3.0 o superior y URP)
- Menú: **Studio > Level Design > Blockout Kit**
- Ajustes: **Project Settings > Studio > Blockout Kit**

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
