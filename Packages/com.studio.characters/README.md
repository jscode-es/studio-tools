# Studio Character Setup

Módulo de Studio para Characters. Importar y configurar un personaje deja de llevar una tarde: desde el archivo del modelo hasta un prefab listo para jugar, siempre igual.

- Paquete UPM: `com.studio.characters` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > Characters > Character Setup**
- Es solo de **editor**, salvo un componente opcional (`PlayerAnimatorDriver`, ver abajo).

![Ventana Character Setup](Documentation~/images/character-setup.png)

## Flujo

Una ventana con cinco secciones, de arriba abajo:

1. **Model**: eliges el FBX del personaje. Si las animaciones están en otros FBX (por ejemplo uno por clip), eliges también la **carpeta de animaciones**.
2. **Import rules**: aplica las reglas de importación al modelo y a los FBX de animaciones. Las reglas son un asset compartido (`CharacterImportRules`), que se crea con **New rules asset** en `Assets/_Project/Data`.
3. **Animations**: agrupa los clips por rol y genera el Animator Controller.
4. **Prefab**: crea el prefab del personaje como jugador o como NPC.
5. **Validation**: comprueba el modelo y avisa de problemas.

## Reglas de importación

Se aplican con confirmación, porque Unity reimporta los archivos (los archivos en sí no se tocan):

| Regla | Qué hace |
|---|---|
| Rig | **Auto** prueba Humanoid y vuelve a Generic si Unity no puede mapear los huesos; también se puede fijar Humanoid o Generic |
| Escala | Usa la unidad del archivo y un factor extra |
| Compresión | Compresión de animaciones (Optimal por defecto) |
| Blend shapes, cámaras, luces | Se importan o no |
| Root motion | **In place** (los clips no mueven al personaje: lo mueve el controlador) o **From clips** |
| Nombres | Renombra los clips a la convención del estudio (`Walk_Forward`). Los clips con un nombre inútil (`mixamo.com`, `Take 001`) toman el nombre de su archivo. Los repetidos se numeran |
| Loops | Idle, Walk, Run, Crouch y Fall hacen loop; Jump, Land, Attack, Hit, Death e Interact no |

## Roles de los clips

El rol sale de las palabras del nombre, sin importar mayúsculas ni separadores (`Idle_01`, `Hero@Walk`, `WalkForward`):

`Idle`, `Walk`, `Run` (también Jog y Sprint), `CrouchIdle`, `CrouchWalk`, `Jump`, `Fall`, `Land`, `Attack` (Punch, Kick, Slash...), `Hit` (Hurt, Damage), `Death` e `Interact` (Pickup, Open). Lo demás queda como "(not used)".

## Animator Controller

Se genera desde una plantilla, solo con los estados para los que hay clips, y nunca sobrescribe un controlador existente (guarda en `Assets/_Project/Art/Animations/Controllers`):

- **Locomotion**: blend tree sobre `Speed` con Idle, Walk y Run. La posición del Walk en el blend sale de las velocidades del controlador: puedes arrastrar un perfil de **Character Controller** para leerlas, o escribirlas.
- **Crouch**: blend tree propio, al activar `Crouching`.
- **Jump / Fall / Land**: saltos y caídas según `Jump`, `Grounded` y `VerticalSpeed`.
- **Acciones** (Attack, Hit, Death, Interact): un trigger con el nombre del rol, desde cualquier estado. Death no vuelve.

Los parámetros son `Speed`, `Grounded`, `Crouching`, `VerticalSpeed` y `Jump`. El controlador resultante es un asset normal: cada juego puede abrirlo y ampliarlo.

## Prefab

- **Modelo** como hijo `Model`, con su Animator, el avatar y el controlador. El root motion del Animator queda apagado.
- **Jugador**: `CharacterController` o `CapsuleCollider`, con la cápsula calculada por proporciones de la altura del modelo.
- **NPC**: `CapsuleCollider`, `NavMeshAgent` y, si está el paquete Behaviour Tree y se marca, `Behaviour Tree Runner`.
- Se guarda en `Assets/_Project/Prefabs/Characters`. El prefab se monta en un espacio privado: la escena abierta no cambia.

## Conexión con el Character Controller

Si `com.studio.controller` está instalado, el prefab de jugador incluye `PlayerAnimatorDriver` en el `Model`. Ese componente alimenta el Animator con la velocidad, el suelo, el agachado, la velocidad vertical y el salto del `PlayerController` que encuentra en un padre.

Para usarlo: en la ventana **Character Controller**, pon este prefab en **Model (optional)**. Los colliders del prefab se desactivan solos (el cuerpo es el del controlador) y las animaciones se enlazan sin más pasos.

Sin el Character Controller el driver no se compila y el módulo funciona igual; la ventana avisa en el resultado de la creación.

## Validación

Para el modelo elegido comprueba: avatar válido, huesos humanoides obligatorios sin mapear, altura fuera del rango de las reglas (solo en Humanoid) y clips que hacen loop cuando no deben, o al revés.

## Qué no hace

- No genera animaciones ni retargeta fuera de lo que hace Unity con un rig Humanoid.
- No aplica las reglas automáticamente al importar (solo con el botón): así no cambia nada sin que lo decidas.
- No crea el árbol del Behaviour Tree: añade el runner; el árbol lo asignas tú.

## Código

- `Editor/` (`Studio.Editor.Modules.CharacterSetup`): reglas, detección de roles y nombres, plan de locomoción, importación, generador del controlador, fábrica del prefab, validador y ventana. La lógica sin Unity (`ClipRoleDetector`, `ClipNamer`, `LocomotionPlanner`, `CharacterChecks`, `CharacterBodyFit`) se prueba con tests.
- `Runtime/` (`Studio.Runtime.Characters`): los nombres de parámetros del Animator, compartidos con el editor.
- `Runtime/Controller/`: `PlayerAnimatorDriver`, solo si existe `com.studio.controller` (`versionDefines`).
- `Tests/Editor/`: nombres, roles, plan, comprobaciones, cápsula y generación real del controlador.

## Verificación pendiente

El código se escribió sin compilador a mano: se comprueba en Unity. A vigilar: el mapeo Humanoid en modo Auto (`avatar.isHuman` tras reimportar), `ModelImporter.clipAnimations` con los bloqueos de root, `PrefabUtility.InstantiatePrefab` en una escena de previsualización y los tests que crean assets en `Assets/_StudioCharacterTests` (se borran al terminar).
