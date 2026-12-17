# Studio Assets

Módulo de Studio para assets. Incluye el **Asset Validator** y el **Project Explorer**.

- Paquete UPM: `com.studio.assets` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > Assets > Asset Validator** y **Studio > Assets > Project Explorer**
- Ajustes: **Project Settings > Studio > Asset Validator** y **Project Settings > Studio > Project Explorer**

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

### Reglas de importación por plantilla

Las reglas anteriores son generales. Una **plantilla de importación** dice qué ajustes de importación deben tener los assets de un tipo dentro de una carpeta: por ejemplo, que todo lo que está en `_Project/UI/Sprites` sea un Sprite sin mip maps, o que los modelos no generen colliders ni importen cámaras y luces. Cada asset que no cumple la plantilla sale como un aviso con su botón **Fix**.

Se configuran en **Project Settings > Studio > Asset Validator > Import templates**. Cada plantilla tiene:

- **Name**: el nombre que sale en los mensajes.
- **Folder**: la carpeta a la que se aplica, con sus subcarpetas (por ejemplo `Assets/_Project/UI/Sprites`). Si dos plantillas cubren un asset, gana la de la carpeta más específica.
- **Kind**: `Texture`, `Model` o `Audio`. Los demás valores no hacen nada.
- **Expectations**: la lista de ajustes que se exigen. Cada fila es un ajuste y su valor (un interruptor, una lista de nombres o un tamaño). Un ajuste que no es del tipo de la plantilla se ignora, y si repites un ajuste cuenta el último.

El botón **Add example import templates** añade tres plantillas de partida (sprites de UI, modelos y efectos de sonido) con las carpetas de la estructura estándar de Project Setup. Ajústalas a tu proyecto.

| Tipo | Ajustes que se pueden exigir |
| --- | --- |
| Texture | Texture type (Default, Normal map, Sprite, Single channel), Generate mip maps, sRGB, Read/Write, Max size (32 a 16384, potencias de dos), Compression (None, Low, Normal, High quality), Filter mode (Point, Bilinear, Trilinear) |
| Model | Read/Write, Mesh compression (Off, Low, Medium, High), Generate colliders, Import cameras, Import lights |
| Audio | Force to mono, Load type (Decompress on load, Compressed in memory, Streaming), Compression format (PCM, Vorbis, ADPCM) |

Detalles que conviene saber:

- **Una plantilla sustituye a la regla general del mismo ajuste.** Si una plantilla exige `Max size` 8192 para los héroes, la regla general de 4096 no avisa en esa carpeta; si exige `Read/Write` activado, tampoco avisa el aviso general de Read/Write. Lo que la plantilla no menciona sigue con las reglas generales.
- **Un Fix aplica todos los ajustes de un asset de una sola vez** y lo reimporta una vez, aunque haya varias diferencias.
- Se ignoran las carpetas de **Ignored folders**, igual que en las demás reglas de importación.
- Los valores de Unity que la plantilla no sabe nombrar (por ejemplo un tipo de textura `Cursor`) no se comparan: la regla no dice nada en vez de adivinar.
- No hay reglas generales de audio: el audio solo se comprueba cuando una plantilla de audio lo cubre.

### Correcciones

- El botón **Fix** de una fila aplica esa corrección. Su efecto exacto está en el tooltip.
- **Fix all** aplica todas las correcciones de la lista visible, tras mostrar un resumen y pedir confirmación.
- Después de corregir se vuelve a validar el mismo alcance.
- Las correcciones de importación (tamaño, compresión y plantillas) reimportan el asset y las de nombre lo renombran; ninguna se puede deshacer con Undo. Nada se modifica si no pulsas esos botones.

### Ajustes

Los ajustes viven en `ProjectSettings/StudioAssetValidator.asset`, así se versionan con el proyecto y los comparte todo el equipo. Se editan en **Project Settings > Studio**: prefijos por tipo, nombres seguros, tamaño máximo de textura, avisos de compresión y Read/Write, carpetas raíz permitidas y carpetas ignoradas.

Las carpetas ignoradas (por defecto `Assets/ThirdParty`) se saltan las reglas de nombres e importación, pero sus referencias rotas se siguen avisando.

## Project Explorer

Responde a tres preguntas sobre los assets de `Assets/`: ¿dónde se usa este?, ¿cuáles no usa nadie? y ¿qué archivos están repetidos?

![Ventana Project Explorer](Documentation~/images/project-explorer.png)

Pulsa **Scan project** una vez: lee las referencias de cada asset (`AssetDatabase.GetDependencies`) y compara el contenido de los archivos que pesan lo mismo. Lo hace unos milisegundos por tick del editor, con barra de progreso y botón **Cancel**, así que puedes seguir trabajando. Si cambias assets, vuelve a escanear.

- **Used by.** Selecciona un asset en la ventana Project y verás qué assets lo usan y qué usa él (referencias directas). Cada fila tiene **Ping**.
- **Unused.** Los assets que ninguna escena alcanza siguiendo referencias, con su tamaño y un buscador. **Trash** mueve uno (o **Move all N to the trash**, todos los de la lista) a la papelera del sistema, siempre con confirmación; no se puede deshacer con Ctrl+Z, pero se recupera de la papelera.
- **Duplicates.** Grupos de archivos con exactamente el mismo contenido, cuánto espacio sobra y qué copia usan más assets (la sugerida para conservar). Studio no las fusiona: cambiaría tus escenas y prefabs. Conserva una, reapunta las referencias a mano y manda las otras a la papelera.

### Qué cuenta como "en uso"

- Todo lo que alcanzan las escenas de partida: por defecto **todas** las escenas del proyecto, o solo las activas en Build Settings si desmarcas *Every scene counts as used* en los ajustes.
- Todo lo que está en una carpeta `Resources` o en `StreamingAssets`, porque se carga por nombre.
- Lo que añadas en **Always in use** (por ejemplo la carpeta de la que carga Addressables).
- No se informa de scripts, plugins ni de carpetas `Editor`, `Plugins`, `Gizmos`, `Editor Default Resources` y `Settings` (los assets de URP de `_Project/Settings` los usa Unity desde los ajustes del proyecto, sin una referencia que se vea). Se cambia en **Project Settings > Studio > Project Explorer**.

### Límites

- Solo se siguen referencias que Unity ve. Un asset cargado por nombre desde código, o por Addressables, parece sin uso salvo que esté en `Resources` o en **Always in use**. Revisa la lista antes de borrar.
- Solo se escanea `Assets/`; los paquetes se ven como destino de referencias, no como candidatos.
- Los duplicados se comparan por contenido del archivo (SHA-256). Dos assets visualmente iguales pero con archivos distintos (otra compresión, otro `.meta`) no cuentan.
- Los archivos menores de 1 KB (configurable) no se comparan.

## Comprobación previa a la build

Si el [Build Manager](../com.studio.build/README.md) está instalado, valida todo el proyecto antes de cada build de un perfil con **Run pre-build checks** activado. Los errores (referencias rotas y componentes sin script) detienen la build; los avisos y la información solo se cuentan en el informe. No necesita configuración: se activa al instalar el módulo y usa los mismos ajustes que la ventana.

## Estructura del paquete

```
Editor/        Reglas puras, motor por fases, correcciones, ajustes y ventana UI Toolkit
Tests/Editor/  Tests de las reglas, el escáner de referencias, el motor y las correcciones
```
