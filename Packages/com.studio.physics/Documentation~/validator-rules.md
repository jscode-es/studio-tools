# Reglas del validador de Physics

El validador de **Studio > Physics > Physics** (pestaña **Validator**) lee las escenas abiertas y aplica estas reglas. Los errores (rojo) bloquean la build si el Build Manager está instalado; los avisos y la información no.

| Regla | Gravedad | Qué detecta | Cómo arreglarlo |
|---|---|---|---|
| `ConcaveMeshCollider` | Error | `MeshCollider` sin **Convex** en un trigger, o en un objeto con `Rigidbody` que no es kinematic. Unity no lo simula. | Activa **Convex**, o usa colliders primitivos. |
| `RigidbodyWithoutCollider` | Aviso | `Rigidbody` sin ningún collider en él ni en sus hijos: cae a través de todo. | Añade un collider. |
| `NegativeScale` | Aviso | Collider con escala negativa en algún eje (espejado). | Voltea el modelo en el programa 3D en vez de escalar a -1. |
| `NonUniformScale` | Aviso | Esfera o cápsula con escala distinta por eje: no puede estirarse y no coincide con el modelo. | Usa escala uniforme, o un collider que sí se estire (caja, malla). |
| `MovingStaticCollider` | Aviso | Collider sin `Rigidbody` que se mueve con un `Animator` o `Animation`: Unity reconstruye sus datos cada frame. | Añade un `Rigidbody` kinematic. |
| `StaticWithRigidbody` | Aviso | `Rigidbody` que se mueve con la física pero está marcado **Batching Static**. | Quita **Batching Static** del objeto. |
| `TriggersNeverFire` | Aviso | Escena con triggers pero sin ningún `Rigidbody` ni Character Controller: ninguno puede dispararse. | Añade lo que debe entrar (o ignora el aviso si se crea en partida). |
| `TriggerWithoutBody` | Información | Trigger sin `Rigidbody` propio. Solo se muestra si lo activas en los ajustes. | Normal: el trigger solo avisa a un objeto con `Rigidbody` o Character Controller. |
| `ExtremeMass` | Aviso | `Rigidbody` que se mueve con una masa menor que el mínimo o mayor que el máximo (por defecto 0,01 y 10 000). | Ajusta la masa; los límites están en **Project Settings > Studio > Physics** (0 desactiva cada límite). |

## Notas

- Un `MeshCollider` cóncavo en un objeto sin `Rigidbody` (un nivel, por ejemplo) o kinematic es correcto y no se avisa.
- Los `Rigidbody` kinematic no se revisan por masa.
- Los triggers se comprueban escena por escena.
- El validador solo mira las escenas abiertas y los objetos activos e inactivos que contienen; no analiza prefabs que no estén en una escena.
