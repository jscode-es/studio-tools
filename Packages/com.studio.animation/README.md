# Studio Animation

Módulo de Studio para Animation. Sirve para montar y revisar los Animators de cualquier juego de la misma forma, y para detectar errores **antes** de que aparezcan en partida: un personaje congelado porque un estado no tiene clip, una transición que nunca se cumple o una animación de caminar que no hace bucle.

- Paquete UPM: `com.studio.animation` (requiere el núcleo `com.studio.tools` 0.4.0 o superior; no depende de ningún otro paquete)
- Menú: **Studio > Animation > Animation**
- Todo se basa en el Animator y los assets de animación nativos de Unity.
- La parte de juego (eventos de animación, comandos) se incluye en las builds. Las herramientas del editor no.

![Ventana Animation](Documentation~/images/animation.png)

## Primeros pasos

1. Abre **Studio > Animation > Animation**.
2. **Controllers**: pulsa **Scan project**. Revisa todos los Animator Controllers del proyecto y lista los problemas. Pulsa un controller para seleccionarlo.
3. **Events**: pulsa **Scan clips**, busca un clip o una función y edita sus eventos.
4. **Import presets**: crea un preset, elige las carpetas o los FBX en la ventana Project y pulsa **Preview**.
5. Para sonidos y efectos sin código, añade `Animation Event Actions` junto al Animator (ver más abajo).

## Validador de Animator Controllers

Lee cada controller (capas, estados, subestados, transiciones y blend trees) y avisa de:

| Aviso | Gravedad | Qué significa |
|---|---|---|
| Estado sin clip | Warning | El estado no tiene clip ni blend tree. Los estados llamados `Empty`, `None`... se ignoran porque suelen estar vacíos a propósito. |
| Parámetro inexistente | Error | Una transición, un blend tree o un estado usa un parámetro que el controller no tiene. |
| Parámetro sin usar | Warning | Ninguna transición, blend tree ni estado lo usa. Si lo cambia código, ignora el aviso. |
| Condiciones imposibles | Error | Las condiciones de una transición se contradicen: `Speed > 5` y `Speed < 3`, `true` y `false` a la vez, o un entero que no cabe entre los límites. Esa transición nunca ocurre. |
| Estado inalcanzable | Warning | Ninguna transición lleva al estado y no es de entrada. |
| Transición sin condiciones ni Exit Time | Warning | Revísala: probablemente no hace lo que esperas. |
| Clip sin bucle | Warning | La animación no hace bucle y el nombre del estado sugiere que sigue activo (`Idle`, `Walk`, `Run`, `Swim`...). |
| Clip con bucle | Info | Hace bucle y el nombre sugiere una acción que ocurre una vez (`Jump`, `Attack`, `Die`...). |

Las transiciones silenciadas (*mute*) se ignoran. Las capas sincronizadas se saltan, porque reutilizan los estados de otra capa. La lista de palabras de los nombres es una pista, no una regla: si un aviso no aplica, ignóralo. Cada regla se explica con más detalle en [reglas del validador](Documentation~/validator-rules.md).

## Eventos de animación

Busca en todos los clips por nombre del clip, nombre de la función o parámetro de texto, y edita sus eventos: tiempo, función y parámetros de texto, número y entero. Antes de guardar comprueba que cada evento tenga función, que su tiempo esté dentro del clip y que no haya eventos repetidos.

Un clip guardado como `.anim` guarda sus eventos en el propio clip (se puede deshacer con Edit > Undo). Un clip que viene de un FBX guarda sus eventos en los ajustes de importación del modelo, así que al guardar se reimporta el modelo.

## Eventos a sonidos y efectos, sin código

1. En el clip, añade un Animation Event que llame a `OnAnimationEvent` y pon una clave en su parámetro de texto (`footstep`, `swing`...). El botón **Add OnAnimationEvent key** de la ventana lo hace.
2. Añade `Animation Event Actions` (**Add Component > Studio > Animation**) en el mismo objeto que el `Animator`. Unity entrega los eventos a los componentes de ese objeto.
3. Por cada clave, define qué pasa: un **efecto** que aparece en un punto (con tiempo de vida o pegado al punto), y/o un `UnityEvent`.
4. Con el Audio Manager (`com.studio.sound`) instalado, añade `Animation Event Sound` y elige un Sound Event por clave.

Una clave que nadie atiende avisa una vez en la consola (solo en el editor y en builds de desarrollo). Los efectos se crean y se destruyen, no se reutilizan: para efectos muy frecuentes usa uno que se destruya solo y un tiempo de vida de 0, o escucha `EventFired` desde tu propio sistema.

```csharp
var actions = GetComponent<AnimationEventActions>();
actions.EventFired += key => Debug.Log(key);   // para tu propia lógica
actions.Fire("footstep");                      // también se puede lanzar por código
```

## Importación por lotes

Un `AnimationImportPreset` (**Assets > Create > Studio > Animation Import Preset**, o el botón **Create preset**) guarda lo que el estudio quiere para sus FBX:

- **Rig**: Keep, None, Generic o Humanoid.
- **Reglas por nombre de clip**: palabras separadas por comas (`idle, walk, run`) y, para los clips que las contienen, **Loop** y **In Place** (On, Off o Keep). Gana la primera regla que coincide.
- **Valores por defecto** para los clips que no coinciden con ninguna regla.

*In Place* **On** hornea el movimiento de la raíz en la pose, así que el personaje se queda quieto; **Off** conserva el *root motion*. **Preview** muestra qué cambiaría en cada archivo sin tocar nada; **Apply** pide confirmación, modifica los ajustes de importación (los `.meta`) y reimporta. No se puede deshacer con Edit > Undo: usa control de versiones.

Para el flujo completo de un personaje (prefab, controlador de locomoción, validación) usa **Character Setup** del módulo Characters; este importador sirve para animaciones sueltas y para aplicar los mismos criterios a cualquier FBX.

## Integraciones opcionales

Existen solo si el otro paquete está instalado.

- **Audio Manager** (`com.studio.sound`): `Animation Event Sound`.
- **Debug Console** (`com.studio.debug`): `anim` lista los Animators de la escena o muestra uno, `anim-play <estado> [objeto] [capa] [fundido]` fuerza un estado y `anim-set <parámetro> <valor> [objeto]` cambia un parámetro. Sin objeto, usan el primer Animator de la escena.
- **Build Manager**: la comprobación previa valida todos los controllers; los errores bloquean y los avisos no.

## Qué no hace

- No crea Animator Controllers ni edita sus estados: para eso está la ventana Animator de Unity.
- No comprueba el uso de parámetros desde código.
- No corrige solo: el validador informa, no cambia nada.
- No valida Animator Override Controllers ni clips de Timeline.

## Más información

- [Reglas del validador](Documentation~/validator-rules.md)
