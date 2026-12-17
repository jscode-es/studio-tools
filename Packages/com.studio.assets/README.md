# Studio Assets

Módulo de Studio para assets. Incluye el **Asset Validator**.

- Paquete UPM: `com.studio.assets` (requiere el núcleo `com.studio.tools` 0.2.0 o superior)
- Menú: **Studio > Assets > Asset Validator**
- Ajustes: **Project Settings > Studio > Asset Validator**

## Asset Validator

Revisa los assets del proyecto y detecta problemas antes de que lleguen a una build. Se puede validar **todo el proyecto** o **la carpeta seleccionada** en la ventana Project. Los problemas salen ordenados por gravedad (Error, Warning, Info), se pueden filtrar y buscar, y al hacer clic en uno se selecciona el asset.

El análisis se hace por fases pequeñas, con barra de progreso y botón Cancel, para que el editor no se bloquee en proyectos grandes.

### Qué comprueba

| Regla | Gravedad | Corrección automática |
| --- | --- | --- |
| **Nombres.** Prefijo por tipo (`T_` texturas, `M_` materiales, `SM_` modelos por defecto) y solo letras, números y `_`. | Warning | Renombrar. El GUID no cambia, así que las referencias siguen funcionando. |
| **Texturas: tamaño.** `Max Size` de importación por encima del límite (4096 por defecto). | Warning | Bajar `Max Size` al límite. |
| **Texturas: compresión.** Compresión desactivada (los sprites y la UI quedan exentos). | Warning | Activar compresión (Normal Quality). |
| **Read/Write activado** en texturas y modelos. Duplica el asset en memoria. | Warning | No: depende de si algún script lo necesita. |
| **Referencias rotas.** Assets que apuntan a otros que ya no existen, y componentes con el script borrado. | Error | No: hay que decidir qué referencia poner. |
| **Carpetas raíz.** Entradas de `Assets/` que no son una de las carpetas permitidas (`_Project`, `ThirdParty`...). | Info | No: mover assets es cosa de Project Setup. |

Las referencias rotas se detectan leyendo la serialización de texto de prefabs, escenas, materiales y ScriptableObjects, sin cargar los assets. Los assets guardados en binario se omiten.

### Correcciones

- El botón **Fix** de una fila aplica esa corrección. Su efecto exacto está en el tooltip.
- **Fix all** aplica todas las correcciones de la lista visible, tras mostrar un resumen y pedir confirmación.
- Después de corregir se vuelve a validar el mismo alcance.
- Las correcciones no se pueden deshacer con Undo. Nada se modifica si no pulsas esos botones.

### Ajustes

Los ajustes viven en `ProjectSettings/StudioAssetValidator.asset`, así se versionan con el proyecto y los comparte todo el equipo. Se editan en **Project Settings > Studio**: prefijos por tipo, nombres seguros, tamaño máximo de textura, avisos de compresión y Read/Write, carpetas raíz permitidas y carpetas ignoradas.

Las carpetas ignoradas (por defecto `Assets/ThirdParty`) se saltan las reglas de nombres e importación, pero sus referencias rotas se siguen avisando.

## Estructura del paquete

```
Editor/        Reglas puras, motor por fases, correcciones, ajustes y ventana UI Toolkit
Tests/Editor/  Tests de las reglas, el escáner de referencias, el motor y las correcciones
```
