# Studio Assets

Módulo de Studio para assets. Incluye el **Asset Validator**.

- Paquete UPM: `com.studio.assets` (requiere el núcleo `com.studio.tools` 0.3.0 o superior)
- Menú: **Studio > Assets > Asset Validator**
- Ajustes: **Project Settings > Studio > Asset Validator**

![Ventana Asset Validator](Documentation~/images/asset-validator.png)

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

Para no dar falsos positivos en un proyecto recién creado, se ignoran a propósito dos casos que las plantillas y paquetes de Unity dejan con datos obsoletos pero inofensivos:

- **Objetos ocultos** (`m_ObjectHideFlags` distinto de 0), como los componentes de test que la plantilla URP guarda dentro del Volume Profile, y los stubs *stripped* de instancias de prefab.
- **ScriptableObjects cuyo script es de un paquete de Unity** (por ejemplo el Renderer Data de URP): el propio paquete refresca los recursos que referencian.

Los componentes de un GameObject, y los objetos con scripts del proyecto, se comprueban siempre.

### Correcciones

- El botón **Fix** de una fila aplica esa corrección. Su efecto exacto está en el tooltip.
- **Fix all** aplica todas las correcciones de la lista visible, tras mostrar un resumen y pedir confirmación.
- Después de corregir se vuelve a validar el mismo alcance.
- Las correcciones no se pueden deshacer con Undo. Nada se modifica si no pulsas esos botones.

### Ajustes

Los ajustes viven en `ProjectSettings/StudioAssetValidator.asset`, así se versionan con el proyecto y los comparte todo el equipo. Se editan en **Project Settings > Studio**: prefijos por tipo, nombres seguros, tamaño máximo de textura, avisos de compresión y Read/Write, carpetas raíz permitidas y carpetas ignoradas.

Las carpetas ignoradas (por defecto `Assets/ThirdParty`) se saltan las reglas de nombres e importación, pero sus referencias rotas se siguen avisando.

## Comprobación previa a la build

Si el [Build Manager](../com.studio.build/README.md) está instalado, valida todo el proyecto antes de cada build de un perfil con **Run pre-build checks** activado. Los errores (referencias rotas y componentes sin script) detienen la build; los avisos y la información solo se cuentan en el informe. No necesita configuración: se activa al instalar el módulo y usa los mismos ajustes que la ventana.

## Estructura del paquete

```
Editor/        Reglas puras, motor por fases, correcciones, ajustes y ventana UI Toolkit
Tests/Editor/  Tests de las reglas, el escáner de referencias, el motor y las correcciones
```
