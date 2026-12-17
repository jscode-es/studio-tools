# Studio Behaviour Tree

Módulo de Studio para IA. Define el comportamiento de los NPC (patrullar, perseguir, huir, atacar) de forma visual y reutilizable entre juegos, en lugar de programar cada IA a mano.

- Paquete UPM: `com.studio.behaviourtree` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > AI > Behaviour Tree**
- Es **independiente**: su código de juego vive en el ensamblado `Studio.Runtime.AI.BehaviourTree` y se incluye en las builds. El editor visual no.

![Ventana Behaviour Tree: el lienzo con los nodos y el panel del nodo seleccionado](Documentation~/images/behaviour-tree.png)

## Cómo funciona

Un **árbol de comportamiento** es un conjunto de nodos conectados. En cada tick se recorre desde la raíz, y cada nodo devuelve **Success**, **Failure** o **Running** (todavía está trabajando). Los nodos pueden ser:

- **Composites** (varios hijos): *Sequence* (hace todo en orden y falla al primer fallo), *Selector* (prueba hasta que uno funcione), *Random Selector* (igual, en orden aleatorio) y *Parallel* (todos a la vez).
- **Decorators** (un hijo): *Inverter*, *Succeeder*, *Repeater*, *Cooldown*, *Timeout* y *Retry*.
- **Condition** y **Action** (sin hijos): comprueban algo o hacen algo.

El **blackboard** es la memoria compartida del NPC: valores con nombre (el objetivo, un destino, una bandera) que los nodos leen y escriben.

## Crear un árbol

1. **Studio > AI > Behaviour Tree** y pulsa **New** (o usa *Assets > Create > Studio > AI > Behaviour Tree*).
2. Añade nodos con **Add node** o con clic derecho en el fondo.
3. Conecta arrastrando desde el círculo de **abajo** de un nodo hasta el nodo hijo. Los hijos se ejecutan **de izquierda a derecha**, según su posición.
4. Selecciona un nodo para editar sus ajustes en el panel de la derecha. Declara los valores iniciales del blackboard en la sección **Blackboard**.
5. Mira la lista **Problems**: avisa de raíz sin hijo, nodos sin conectar, bucles, claves del blackboard sin declarar, etc.

Atajos del lienzo: arrastrar el fondo o botón central para mover la vista, rueda para el zoom, **F** para encuadrar, **Supr** para borrar el nodo seleccionado, clic derecho en un nodo para desconectarlo o borrarlo.

## Usarlo en un NPC

Añade el componente **Behaviour Tree Runner** (*Studio > AI*) al objeto y asígnale el árbol. Cada runner trabaja con su **propia copia** del árbol y su propio blackboard, así que varios NPC pueden compartir el mismo asset.

- **Tick Interval**: segundos entre ticks. 0 es cada frame; unos pocos ticks por segundo bastan para la mayoría de NPC.
- Los nodos de movimiento necesitan un **NavMeshAgent** en el objeto y un NavMesh horneado.

### Nodos incluidos

| Nodo | Tipo | Para qué |
|---|---|---|
| Move To | Action | Camina con el NavMeshAgent a un Transform o Vector3 del blackboard |
| Look At | Action | Gira para mirar al objetivo |
| Wait / Log | Action | Espera unos segundos / escribe en la consola |
| Pick Random Point | Action | Elige un punto alcanzable cerca (patrullar, deambular) |
| Pick Flee Point | Action | Elige un punto alejado de una amenaza (huir) |
| Trigger | Action | Lanza un evento con nombre (por ejemplo `attack`) para que el juego haga algo |
| Set Flag | Action | Pone un valor verdadero/falso en el blackboard |
| Detect Target | Condition | Busca en un cono de visión con capas y línea de visión; guarda el objetivo |
| Check Distance | Condition | Éxito si el objetivo está más cerca (o más lejos) que una distancia |
| Has Value / Check Flag | Condition | Comprueba una clave del blackboard |
| Can See Target | Condition | Éxito mientras el objetivo del blackboard sigue dentro del cono de visión y sin obstáculos |
| Hear Noise | Condition | Éxito al oír un ruido nuevo; guarda su posición (y quién lo hizo) |
| Remember Target | Action | Guarda la última posición conocida del objetivo un tiempo después de perderlo |
| Chance | Condition | Éxito con una probabilidad (variedad en lo que hace el NPC) |
| Compare Number | Condition | Compara un número del blackboard (vida, munición) con un valor |
| Timeout | Decorator | Da un tiempo máximo al hijo; si se pasa, lo detiene y falla |
| Retry | Decorator | Vuelve a ejecutar el hijo cuando falla, hasta un número de intentos |
| Random Selector | Composite | Prueba los hijos en orden aleatorio |

### Sensores: vista y oído

- **Vista:** *Detect Target* busca en un cono con capas y línea de visión. *Can See Target* comprueba si un objetivo que ya conoces sigue a la vista (cono de visión y capas que lo tapan): sirve para saber cuándo se pierde una persecución. *Remember Target* guarda su **última posición conocida** (`lastKnownPosition`) durante unos segundos y después la olvida: envía al NPC allí con *Move To* y, si no encuentra nada, vuelve a patrullar.
- **Oído:** cualquier cosa del juego puede hacer ruido con un componente **Noise Emitter** (`Studio > AI > Noise Emitter` en Add Component) llamando a `Emit()` desde un evento de animación, un UnityEvent o código (`NoiseBus.Emit(posición, radio, objeto)`). El radio es hasta dónde se oye con oído normal. El nodo *Hear Noise* oye cada ruido **una sola vez**, guarda su posición en `noisePosition` y puede guardar quién lo hizo. Con **Hearing** se hace al NPC sordo (menos de 1) o muy atento (más de 1), y con las capas de **Obstacle Layers** los muros apagan el sonido (un ruido tras un muro cuenta como si estuviera *Muffling* veces más lejos). Un ruido propio no lo oye el mismo objeto.

Ejemplo de guardia que investiga ruidos:

```
Selector
 ├─ Sequence
 │   ├─ Detect Target
 │   └─ ...persigue y ataca...
 ├─ Sequence
 │   ├─ Hear Noise
 │   ├─ Move To (noisePosition)
 │   └─ Wait 2
 └─ ...patrulla...
```

### Utilidades

- **Timeout:** una persecución o un camino que se atasca no dura para siempre.
- **Retry:** intentar abrir una puerta o encontrar un camino varias veces antes de rendirse.
- **Chance** y **Random Selector:** que dos guardias no hagan siempre lo mismo.
- **Compare Number:** huir con poca vida (`health` menor que 25) sin escribir código.

### Ejemplo: guardia que patrulla, persigue y ataca

```
Root
└─ Selector
   ├─ Sequence            (atacar)
   │  ├─ Detect Target
   │  ├─ Check Distance   (más cerca de 2 m)
   │  └─ Trigger "attack"
   ├─ Sequence            (perseguir)
   │  ├─ Detect Target
   │  └─ Move To          (target)
   └─ Sequence            (patrullar)
      ├─ Pick Random Point
      ├─ Move To          (destination)
      └─ Wait
```

### Atacar y otras acciones del juego

Studio no sabe qué es "atacar" en tu juego. El nodo **Trigger** avisa al runner y tu código decide:

```csharp
using Studio.Runtime.AI.BehaviourTree;

runner.Triggered += triggerName =>
{
    if (triggerName == "attack") weapon.Fire();
};
```

También hay un evento **On Trigger** en el Inspector del runner para conectarlo sin código.

## Crear tus propios nodos

```csharp
using System;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;

[Serializable]
[BtNode("Heal Self", "Action", "Recovers health while it runs.")]
public sealed class HealSelf : BtNode
{
    [SerializeField] private float _amount = 10f;

    protected override BtStatus OnUpdate(BtContext context)
    {
        var health = context.Get<Health>();
        if (health == null) return BtStatus.Failure;

        health.Heal(_amount * context.DeltaTime);
        return health.IsFull ? BtStatus.Success : BtStatus.Running;
    }
}
```

Aparece solo en el menú **Add node**. Sus campos serializados se editan en el panel del nodo. `OnStart` y `OnStop` sirven para preparar y limpiar; `BlackboardKeys` y `Validate` permiten que el validador avise de errores.

## Depurar

En Play Mode, abre el árbol con el NPC seleccionado (o cualquier NPC que lo use): los nodos se colorean según lo que hicieron en los últimos ticks (**amarillo** corriendo, **verde** éxito, **rojo** fallo) y el panel **Live values** lista el blackboard.

## Avisos en el Inspector

**Behaviour Tree Runner** avisa cuando no tiene árbol asignado (con Auto Start no hará nada hasta que se asigne desde código) y recuerda que con Auto Start apagado hay que llamar a `StartTree()`. Se actualiza solo. Necesita el núcleo 0.7.0 (`StudioInspector`).

## Límites conocidos

- No hay selección múltiple ni copiar y pegar nodos todavía.
- El doble clic sobre el asset no abre el editor: usa el botón de su Inspector o el menú.
- Si cambias el árbol en Play Mode, los NPC que ya están en marcha siguen con su copia: reiníciales (`StartTree()`).
- Sin tests de PlayMode: el movimiento, la visión y el editor visual hay que comprobarlos en Unity.
- El oído no tiene en cuenta las rutas por el NavMesh: usa la distancia en línea recta, con el muro como penalización.
- Los ruidos viven en un registro global de 64 entradas: en una escena muy ruidosa los más antiguos se descartan antes.
