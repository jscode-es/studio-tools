# Studio Level Design

Módulo de Studio para diseño de niveles. Incluye el **Blockout Kit**.

- Paquete UPM: `com.studio.leveldesign` (requiere el núcleo `com.studio.tools` 0.3.0 o superior y URP)
- Menú: **Studio > Level Design > Blockout Kit**
- Ajustes: **Project Settings > Studio > Blockout Kit**

## Blockout Kit

Sirve para montar rápido la **versión gris del nivel** y probar escala, recorridos y jugabilidad antes de invertir en arte.

### Piezas a escala real

Cada pieza (`BlockoutPiece`) genera su propia malla a partir de una **forma** y un **tamaño en metros**: caja, rampa, escalera, cilindro y pared con puerta o ventana. El pivote es el centro de la base. Como el tamaño se cambia en el componente y no con la escala del transform, la malla nunca se deforma. Si una pieza ya tiene escala, el botón **Bake scale into size** la pasa al tamaño.

Abre **Studio > Level Design > Blockout Kit**. Cada preset (suelo, pared, pared con puerta, pared con ventana, columna, rampa, escalera, plataforma, cobertura, caja, zona y trigger) se muestra con una **vista previa** de su forma, dibujada en perspectiva isométrica con el color de su rol, y con sus medidas en metros. Hay dos formas de colocarlo, las dos con Undo:

- **Clic:** la pieza aparece en el centro de la vista de escena, ajustada a la rejilla.
- **Arrastrar y soltar:** arrastra el preset a la vista de escena. Mientras arrastras ves un **fantasma** con el contorno, el color y las medidas de la pieza, ajustado a la rejilla. La pieza se apoya en la superficie que haya bajo el ratón (suelo, plataforma...) y, si no hay nada, en el plano del suelo. Al soltar se crea dentro del objeto `Blockout`.

### Rejilla infinita que no se estira

El shader `Studio/Blockout Grid` proyecta la rejilla en **espacio mundo** desde los tres ejes. Una celda mide siempre lo mismo (1 m por defecto), da igual el tamaño o la rotación de la pieza, y las líneas continúan entre piezas vecinas. Cada cinco celdas hay una línea más marcada para leer distancias a simple vista. Se ve en URP; recibe la luz principal, sombras, luz ambiente y niebla (las luces adicionales no se evalúan, a propósito).

Los materiales (`M_BlockoutGrid` y `M_BlockoutVolume`) se crean solos la primera vez en `Assets/_Project/Art/Materials/Blockout`. La carpeta y el tamaño de celda se cambian en los ajustes.

### Color por pieza

- Cada **rol** tiene su color: suelo gris claro, pared gris medio, cobertura casi blanca, **interactivo naranja**, **zona verde** y **trigger rojo** (estos dos, transparentes y sin colisión sólida).
- Para dar a una pieza **un color propio**, actívalo en su inspector (**Use custom colour**) o selecciona piezas y elige un color de la paleta o uno libre en la ventana (**Apply to selection**). **Use role colour** la devuelve al color de su rol.
- La paleta del equipo se edita en los ajustes. Si cambias los colores de rol, pulsa **Update colours and materials** para aplicarlos a toda la escena.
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
