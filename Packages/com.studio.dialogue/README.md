# Studio Dialogue and Quests

Módulo de Studio para Gameplay. Conversaciones con ramas y un diario de misiones que sirven para todos los juegos: los diálogos y las misiones son assets, y las condiciones y acciones los conectan con objetos, misiones y marcas de historia. No hace falta escribir código.

- Paquete UPM: `com.studio.dialogue` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > Gameplay > Dialogue and Quests**
- Su código de juego se incluye en las builds.
- Integraciones **opcionales** (se activan solas si el paquete está instalado): Inventory, Unity Localization, Save System, Interaction System y Debug Console.

![Ventana Dialogue and Quests](Documentation~/images/dialogue-and-quests.png)

## Primeros pasos

1. Abre **Studio > Gameplay > Dialogue and Quests**.
2. En la pestaña **Setup** pulsa **Add Quest Manager**, **Add Dialogue** y, si quieres un resumen en pantalla, **Add Quest Tracker**. Cada botón se puede deshacer con Ctrl+Z.
3. En **Dialogues** crea un diálogo, ábrelo en el Inspector y añade nodos.
4. En **Quests** crea una misión con sus objetivos y recompensas.
5. Pon un `Dialogue Trigger` en cualquier objeto (o un `Dialogue Interactable` si usas el Interaction System) y arrastra el diálogo.

Los diálogos y las misiones se registran en un `DialogueDatabase` (`Assets/_Project/Resources/StudioDialogueDatabase.asset`) para poder buscarlos por id en partida. La ventana lo crea y lo mantiene al día.

## Diálogos

Un `DialogueGraph` es una lista de nodos con un id, un nodo inicial y, de forma opcional, una tabla de Localization.

| Nodo | Qué hace |
|---|---|
| Line | Muestra un texto de un personaje y pasa al siguiente. |
| Choice | Ofrece opciones al jugador. Cada opción puede tener condiciones, acciones y ocultarse si no se cumple. |
| Branch | Elige entre dos caminos según unas condiciones (`next` si se cumplen, `elseNext` si no). |
| Action | Ejecuta acciones sin mostrar nada y continúa. |
| End | Termina la conversación. |

**Condiciones:** `HasItem`, `QuestNotStarted`, `QuestActive`, `QuestReady`, `QuestCompleted`, `ObjectiveDone`, `FlagSet`, `FlagNotSet`.

**Acciones:** `GiveItem`, `TakeItem`, `StartQuest`, `CompleteQuest`, `AdvanceObjective`, `SetFlag`, `ClearFlag`, `RaiseEvent`.

Los ids usan minúsculas, números, `.`, `-` y `_` (máximo 64 caracteres). Si un diálogo entra en un bucle sin mostrar nada, la sesión se corta tras 200 pasos y avisa del problema.

## Misiones

Una `QuestDefinition` tiene un id, un título, una descripción, objetivos y recompensas.

| Objetivo | Cómo avanza |
|---|---|
| Manual | Lo avanza una acción de diálogo, un comando o tu código (`AdvanceObjective`). |
| Collect | Cuenta los objetos de un id en el inventario. El progreso solo sube. |
| Counter | Cuenta eventos de juego (`RaiseEvent` o `quest-event`). |

Por defecto la misión se completa sola al terminar sus objetivos y da sus recompensas. Con **Auto Complete** desactivado queda *lista para entregar* y la cierra una acción `CompleteQuest` (por ejemplo, hablar con quien la dio).

## Qué se añade a la escena

| Componente | Para qué |
|---|---|
| `Quest Manager` | Guarda el diario de misiones y reparte las recompensas. |
| `Dialogue Runner` | Reproduce los diálogos (`Play`, `Advance`, `Choose`, `Cancel`). |
| `Dialogue View` | Muestra el diálogo en pantalla con UI Toolkit: personaje, texto, opciones y botón de continuar. |
| `Quest Tracker View` | Lista las misiones activas y sus objetivos. |
| `Dialogue Trigger` | Lanza un diálogo al empezar o desde un evento, opcionalmente una sola vez. |
| `Dialogue Interactable` | Hace que el objeto sea un interactuable de tipo *Talk*. |

El teclado y el mando necesitan un `EventSystem` en la escena, como el resto de UI Toolkit en partida.

## Integraciones opcionales

| Paquete | Qué añade |
|---|---|
| Inventory (`com.studio.inventory`) | `HasItem`, `GiveItem`, `TakeItem`, objetivos *Collect* y recompensas usan el inventario real. Sin él, esas condiciones no se cumplen. |
| Unity Localization (`com.unity.localization`) | Con una tabla en el diálogo y una clave en cada nodo, el texto se traduce. Si falta la clave, Unity muestra su texto «No translation found». |
| Save System (`com.studio.save`) | **Add Quest Manager** añade `Saveable` y `QuestSaveState`: las misiones y las marcas se guardan y restauran con la partida. |
| Interaction System (`com.studio.interaction`) | `Dialogue Interactable` hereda de `Interactable`: aviso en pantalla, distancia y prioridad. |
| Debug Console (`com.studio.debug`) | Comandos para probar sin tocar nada (ver abajo). |

## Comandos de la Debug Console

| Comando | Qué hace |
|---|---|
| `quests` | Lista las misiones en curso y sus objetivos. |
| `quest-start <id>` | Empieza una misión. |
| `quest-complete <id>` | Termina una misión y da sus recompensas. |
| `quest-fail <id>` | Falla una misión en curso. |
| `quest-progress <misión> <objetivo> [cantidad]` | Avanza un objetivo. |
| `quest-event <nombre> [cantidad]` | Lanza un evento para los objetivos *Counter*. |
| `flag <nombre> [on\|off]` | Muestra, activa o borra una marca de historia. |
| `talk <id>` | Lanza un diálogo por su id. |

## Validador y comprobación previa

La pestaña **Problems** y el inspector de cada diálogo comprueban:

- ids vacíos, mal formados o duplicados;
- nodo inicial inexistente, enlaces rotos y nodos inalcanzables;
- diálogos que no pueden terminar o que dan vueltas sin mostrar nada;
- misiones, objetivos u objetos desconocidos;
- líneas u opciones vacías y claves sin tabla;
- misiones sin objetivos o con recompensas incorrectas.

La comprobación previa de la build (activable en **Studio > Settings**) falla si hay errores y avisa del resto. También aparece en **Studio > QA and Debug > Health**.

## Avisos en el Inspector

**Dialogue Trigger** avisa cuando no tiene nada que reproducir (ni Dialogue ni id), cuando busca por id en la base de datos y cuando no hay Dialogue Runner en la escena. Se actualiza solo. Necesita el núcleo 0.7.0 (`StudioInspector`).

## Limitaciones

- No hay editor de grafos visual: los nodos se editan en el Inspector, con un resumen del diálogo para seguir el hilo.
- El texto no tiene formato enriquecido propio; se muestra tal como esté en el asset o en la tabla.
- Los ids de objetos son cadenas: tienen que coincidir con los del inventario.
