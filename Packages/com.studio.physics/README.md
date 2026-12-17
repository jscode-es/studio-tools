# Studio Physics

Módulo de Studio para Physics. Sirve para que las físicas de todos los juegos del estudio se configuren de la misma forma (capas y matriz de colisiones) y para encontrar rápido por qué algo atraviesa una pared o choca con lo que no debe: un `Rigidbody` sin collider, un `MeshCollider` cóncavo en un objeto que se mueve, una escala negativa o un trigger que nunca se dispara.

- Paquete UPM: `com.studio.physics` (requiere el núcleo `com.studio.tools` 0.4.0 o superior; no depende de ningún otro paquete)
- Menú: **Studio > Physics > Physics**
- Usa solo la física nativa de Unity (PhysX, 3D): `Physics`, `Rigidbody`, `Collider` y `PhysicsMaterial`. La física 2D no está incluida.
- El depurador de colliders y los comandos son código de juego, pero **solo dibujan en el Editor**; en una build no hacen nada. Las herramientas del editor no entran en las builds.

![Ventana Physics](Documentation~/images/physics.png)

## Primeros pasos

1. Abre **Studio > Physics > Physics**, pestaña **Layers and collisions**, y pulsa **Create starter preset** (o **Save this project as a preset** para guardar las capas que ya tiene tu proyecto).
2. Revisa el preset, elígelo en el campo **Layer preset** y mira la vista previa.
3. Pulsa **Apply to the project...** y confirma.
4. Pestaña **Validator**: pulsa **Check open scenes**.
5. Pestaña **Debugger**: pulsa **Add Physics Debugger to the scene** para ver los colliders.

## Capas y matriz de colisiones

Un `PhysicsLayerPreset` (**Assets > Create > Studio > Physics Layer Preset**, o los botones de la ventana) es un asset con los **nombres de las capas 8 a 31** y la **matriz de colisiones completa**. Las capas 0 a 7 las usa Unity y el preset no las toca.

- La capa de un preset con nombre vacío se **borra**; la que no tiene nombre (null) **no se toca**.
- **Vista previa:** antes de aplicar, la ventana lista cada capa que se añade, se renombra o se borra y cada par de capas que empieza o deja de colisionar, con avisos. Si dos capas acabarían con el mismo nombre, o un nombre es solo espacios, hay un error y no se puede aplicar.
- **Apply to the project...** pide confirmación porque cambia la configuración del proyecto: los objetos, prefabs y scripts que usan esas capas cambian de significado.
- **Revert last apply** devuelve las capas y la matriz a como estaban justo antes de la última aplicación (solo recuerda una, y se pierde al recompilar). Unity no mete estos ajustes en Undo (Ctrl+Z no los deshace).
- Los cambios se escriben en `ProjectSettings`. Usa **File > Save Project** para guardarlos.
- El preset inicial (**Create starter preset**) es una sugerencia general: Player, Enemy, NPC, Environment, Prop, Projectile, Pickup y Trigger en las capas 8 a 15, con 9 pares ignorados (proyectiles entre sí, pickups con enemigos, NPC y proyectiles, triggers con entorno y props...). Edítalo a tu gusto.

## Validador

Revisa las escenas abiertas, pocos objetos por tick del editor para no bloquearlo. Las reglas están en [validator-rules.md](Documentation~/validator-rules.md). Los límites de masa y la opción de avisar de los triggers sin `Rigidbody` están en **Project Settings > Studio > Physics**.

## Materiales físicos

La pestaña **Materials** crea como asset (en `Assets/_Project/Settings/Physics`, o `Assets/Physics` si no existe `_Project`) materiales de ejemplo: **Ice, Rubber, Metal, Wood, Concrete, Mud y Frictionless**. **Assign to selection** se los pone a todos los colliders de los objetos seleccionados (se puede deshacer con Ctrl+Z). Los números son un punto de partida para afinar, no mediciones.

## Depurador de colliders

El componente **Physics Debugger** (**Add Component > Studio > Physics**, o el botón de la pestaña **Debugger**) dibuja con Gizmos:

| Color | Qué es |
|---|---|
| Verde | Collider estático |
| Azul | `Rigidbody` dinámico despierto |
| Gris azulado | `Rigidbody` dinámico dormido |
| Amarillo | `Rigidbody` kinematic o Character Controller |
| Violeta | Trigger |
| Magenta | Trigger con algo dentro |
| Rojo | Punto de contacto y normal (solo en Play) |

Tiene filtro por capa, por tipo (estático, dinámico, kinematic, triggers) y un máximo de colliders dibujados. Se ve en la vista de escena y, con Gizmos activados, en la de juego.

**Raycasts.** Unity no permite ver las consultas que hace otro código. Para dibujarlas, llama a `PhysicsDebug.Raycast`, `SphereCast` o `Linecast` (mismos argumentos que los de `Physics`) en el código que quieras inspeccionar: en el Editor dejan marcada la línea y en una build son la consulta normal.

## Comprobación previa de la build

Con el **Build Manager** instalado, la comprobación `studio.physics` ejecuta el validador antes de cada build: los errores la bloquean y los avisos no. Si lo activas en los ajustes, también avisa cuando el preset de capas del proyecto no coincide con el preset elegido.

## Comandos de la Debug Console

Con `com.studio.debug` instalado:

- `physics`: gravedad, iteraciones del solver, número de cuerpos y de colliders de la escena.
- `timescale [valor]`: muestra o cambia la escala de tiempo (0 pausa, 1 normal, máximo 100).
- `colliders [on|off]`: activa o desactiva el depurador de colliders.

## Qué no hace

- No cubre la física 2D ni otros ajustes de PhysX más allá de capas y matriz.
- No ve los raycasts que no pasen por `PhysicsDebug`.
- No detecta qué atraviesa qué en tiempo real: señala configuraciones que no pueden funcionar y dibuja lo que hay.

## Más información

- [validator-rules.md](Documentation~/validator-rules.md): cada regla del validador, por qué importa y cómo arreglarla.
- [CHANGELOG.md](CHANGELOG.md)
