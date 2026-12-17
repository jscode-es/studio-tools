# Studio Build

Módulo de Studio para builds. Incluye el **Build Manager** y el **Build Size**.

- Paquete UPM: `com.studio.build` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > Build and Deploy > Build Manager** y **Studio > Build and Deploy > Build Size**
- Ajustes: **Project Settings > Studio > Build Manager**

![Ventana Build Manager](Documentation~/images/build-manager.png)

## Build Manager

Hace las builds igual para todo el equipo, sin depender de quién las lance. Defines **perfiles** (plataforma, escenas, defines y opciones) y lanzas cualquiera con un clic.

### Cómo se usa

1. Abre **Studio > Build and Deploy > Build Manager**.
2. Elige un perfil en el desplegable. Hay dos de partida, **Windows Dev** y **Windows Release**. Con **New** y **Duplicate** creas más, con **Delete** borras el seleccionado (pide confirmación).
3. Revisa la versión. Los botones **Patch +1**, **Minor +1** y **Major +1** cambian la versión del juego (`PlayerSettings.bundleVersion`).
4. Pulsa **Build**. Si hay escenas sin guardar, Unity pregunta antes de empezar.
5. El resultado aparece debajo, y **Show last build** abre la carpeta de la última build correcta.

### Qué tiene un perfil

| Campo | Para qué sirve |
| --- | --- |
| **Name** | Nombre del perfil. También es lo que se usa desde la línea de comandos. |
| **Platform** | Windows, macOS, Linux, Android, iOS o WebGL. |
| **Use Build Settings scenes** | Compila las escenas activas en Build Settings. Si lo desmarcas, puedes listar escenas solo para este perfil. |
| **Scripting defines** | Defines extra solo para esta build, separados por `;`. No se modifican los ajustes del proyecto. |
| **Development build / Script debugging** | Build de desarrollo y depurador de scripts (solo con Development). |
| **Auto-increment build number** | Usa el siguiente número de build y lo avanza si la build sale bien. |
| **Run pre-build checks** | Ejecuta las comprobaciones previas y frena la build si hay errores. |

### Qué automatiza

- **Versión y número de build.** La versión es la de `PlayerSettings.bundleVersion` (formato `1.2.3`). El número de build es un contador del proyecto y se pone también en `bundleVersionCode` (Android) y en el número de build de iOS y macOS.
- **Carpeta estándar.** `Builds/<Plataforma>/<versión>-b<número>`, por ejemplo `Builds/Windows/0.1.0-b3/`. Nunca se sobrescribe una build anterior: si la carpeta existe, se añade `-2`, `-3`... El ejecutable se llama como el producto.
- **Comprobaciones previas.** Antes de compilar se ejecutan las comprobaciones que haya instaladas. Con el [Asset Validator](../com.studio.assets/README.md), un error (por ejemplo una referencia rota) detiene la build; los avisos solo se cuentan.
- **Informe.** Cada build deja `studio-build-report.json` en su carpeta con perfil, plataforma, versión, número, tamaño, duración, avisos, errores y resultado de las comprobaciones. Los últimos 20 informes del equipo local se ven en **Recent builds** (se guardan en `Library/`, no se versionan).

### Línea de comandos

```
Unity -batchmode -quit -projectPath <ruta> ^
      -executeMethod Studio.Editor.Modules.BuildManager.BuildCommandLine.Build ^
      -studioProfile "Windows Release"
```

Códigos de salida: `0` build correcta, `1` build fallida o detenida por las comprobaciones, `2` argumentos incorrectos o perfil inexistente. No se muestra ninguna ventana ni diálogo.

### Ajustes

Los perfiles y el contador viven en `ProjectSettings/StudioBuildManager.asset`, así que se versionan con el proyecto. En **Project Settings > Studio > Build Manager** se cambia la carpeta de salida (relativa al proyecto, por defecto `Builds`) y el siguiente número de build.

### Decisiones y límites

- **El número de build está versionado.** Si dos personas hacen builds locales, `StudioBuildManager.asset` cambia y puede dar conflicto en Git. Para evitarlo, desactiva **Auto-increment build number** en los perfiles de prueba y deja que cuente solo el perfil de release (o la integración continua).
- **Una build bloquea el editor.** Es inherente a `BuildPipeline.BuildPlayer`. La preparación (comprobaciones previas) muestra progreso; la compilación la muestra Unity.
- **Cambio de plataforma.** Si el perfil es de otra plataforma que la activa, Unity la cambia dentro de la build. La primera vez puede tardar, y el módulo de la plataforma debe estar instalado en Unity Hub.
- **Añade `Builds/` al `.gitignore`.** El módulo no toca el `.gitignore` del proyecto.
- **No sube nada** a tiendas ni a servidores. Eso sería un paso aparte.

## Build Size

Responde a "¿por qué pesa tanto la build?" sin abrir el Editor.log. Cada build correcta hecha con el Build Manager guarda cuánto ocupa cada asset dentro del juego, y la ventana **Studio > Build and Deploy > Build Size** lo muestra.

![Ventana Build Size](Documentation~/images/build-size.png)

- **Categories.** Texturas, mallas, audio, animación, shaders, materiales, escenas y prefabs, etc., con su porcentaje. La primera línea es lo que no son assets empaquetados: motor, código compilado y datos de ejecución.
- **Folders.** Lo mismo por carpeta. El campo **Folder depth** decide cuántos niveles se agrupan (3 da `Assets/_Project/Art`).
- **Assets.** Los assets más pesados, con buscador (todas las palabras tienen que coincidir con la ruta, el tipo o la categoría).
- **Files.** Los archivos que escribió la build (ejecutable, datos, bibliotecas).
- **Changes.** Aparece al elegir otra build en **Compare with**. Muestra qué categorías y qué assets han crecido o bajado, y cuáles son nuevos o han desaparecido, ordenados por el tamaño del cambio.

Los tamaños son los que Unity da en `BuildReport.packedAssets` y `BuildReport.GetFiles()`: lo que ocupa cada asset ya empaquetado (comprimido o convertido para la plataforma), no el archivo original de `Assets/`. Un mismo archivo puede salir en varias líneas, una por tipo de dato (por ejemplo, un FBX con malla y animaciones).

### Dónde se guarda

- `Library/StudioBuildSize/` guarda las últimas 30 builds de la máquina local (no se versiona). **Delete** quita la seleccionada; la build en sí no se toca.
- Una copia, `studio-build-size.json`, queda dentro de la carpeta de cada build para poder guardarla con ella.
- Al terminar una build, la consola dice cuánto ha crecido o bajado respecto a la anterior del mismo perfil y plataforma.

### Límites

- La lista guarda los 2000 assets más grandes; el resto se suma en los totales y se avisa en la ventana. En una comparación, un asset pequeño puede salir como nuevo o desaparecido por eso.
- Solo se miden builds hechas desde el Build Manager. Las que se lanzan desde **File > Build Settings** no dejan informe de tamaño.
- Las builds fallidas o detenidas por las comprobaciones previas no guardan tamaños.

## Estructura del paquete

```
Editor/        Modelo (perfiles, planificador, ejecución, informe, historial), ajustes y ventana UI Toolkit
Editor/Size/   Build Size: análisis, comparación, almacén de informes y ventana
Tests/Editor/  Tests de versiones, planificador, ejecución, informes, historial, perfiles, argumentos y tamaños
```
