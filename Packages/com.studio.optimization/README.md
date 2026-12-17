# Studio Optimization

Módulo de Studio para optimización. Incluye el **Scene Auditor**.

- Paquete UPM: `com.studio.optimization` (requiere el núcleo `com.studio.tools` 0.3.0 o superior)
- Menú: **Studio > Optimization > Scene Auditor**
- Ajustes: **Project Settings > Studio > Scene Auditor**

![Ventana Scene Auditor](Documentation~/images/scene-auditor.png)

## Scene Auditor

Muestra de un vistazo qué hace pesada una escena, sin abrir el Profiler. **Solo lee: no modifica nada** de la escena ni de los assets.

### Cómo se usa

1. Abre la escena que quieres revisar (o varias, en aditivo).
2. Abre **Studio > Optimization > Scene Auditor**, elige la **plataforma** (PC, Mobile, Console...) y pulsa **Analyze open scene**.
3. Verás cada métrica con una barra y su límite: **verde** (dentro del presupuesto), **amarillo** (al 75 % del límite o más) y **rojo** (por encima).
4. Debajo, las **sugerencias** y el listado de **objetos más costosos**. Al hacer clic en un objeto, o en **Select**, se selecciona en la escena.

El informe es una instantánea: si cambias la escena, vuelve a analizar. Cambiar de plataforma, el orden del listado o los presupuestos **no** vuelve a leer la escena, solo reevalúa lo ya leído. La lectura se hace por fases pequeñas, con barra de progreso y botón Cancel.

### Qué mide

| Métrica | Cómo se calcula |
| --- | --- |
| **Triangles** | Triángulos de todas las mallas activas. En un grupo LOD solo cuenta el primer nivel, porque solo se dibuja uno a la vez. |
| **Draw calls (estimated)** | Una por cada hueco de material de cada objeto. Los objetos marcados *Batching Static* cuentan una por material, no una por objeto. Es una **estimación**: no tiene en cuenta el SRP Batcher, la instanciación ni la división de lotes por tamaño. |
| **Materials** | Materiales distintos en uso. |
| **Texture memory** | Memoria de las texturas distintas que usan los materiales. Una textura compartida cuenta una sola vez. |
| **Mesh memory** | Memoria de las mallas distintas. Una malla compartida cuenta una sola vez. |
| **Real-time lights** | Luces en modo Realtime. |
| **Lights with real-time shadows** | Luces Realtime, o Mixed, con sombras activadas. |

Las memorias son las que el Editor informa para los assets cargados, así que dependen de la plataforma elegida en Build Settings. Úsalas para comparar y detectar excesos, no como cifra exacta de la build.

**No cuenta:** partículas, sprites, terreno, UI, trails y líneas. Las luces, mallas y colliders desactivados tampoco.

### Sugerencias

| Sugerencia | Cuándo aparece |
| --- | --- |
| **Sin LOD** | Objetos con muchos triángulos (5 000 por defecto) que no están en un grupo LOD. |
| **Batching Static** | Objetos que no se mueven (sin Rigidbody, Animator ni Animation, y no skinned) y comparten material con otros. La ganancia es menor si el SRP Batcher ya los gestiona. |
| **Mesh collider simple** | Mesh colliders sobre mallas de 24 triángulos o menos: un collider primitivo sale más barato. |
| **Mesh collider pesado** | Mesh colliders no convexos con más de 10 000 triángulos. |
| **Sombras en tiempo real** | Solo cuando la métrica de luces con sombras está al límite o por encima. |

Los umbrales se ajustan en los ajustes; un valor de `0` desactiva esa sugerencia.

### Presupuestos por plataforma

Cada plataforma tiene su propio conjunto de límites. Vienen tres de ejemplo (PC, Mobile y Console) y se pueden editar, quitar o ampliar en **Project Settings > Studio > Scene Auditor**. **Un límite de `0` significa "no medir"**: la métrica se muestra, pero nunca se pone amarilla ni roja.

Los valores por defecto son un punto de partida razonable, no una norma: ajústalos a los dispositivos reales del juego. Los ajustes viven en `ProjectSettings/StudioSceneAuditor.asset`, así que se versionan con el proyecto y los comparte todo el equipo.

## Comprobación previa a la build

Si el [Build Manager](../com.studio.build/README.md) está instalado, audita **las escenas abiertas en el Editor** antes de cada build de un perfil con **Run pre-build checks** activado, y las compara con el presupuesto de la **plataforma por defecto** de los ajustes.

- Por defecto **solo avisa**: la build sigue y el informe cuenta las métricas pasadas de presupuesto.
- Con **Stop the build when over budget** activado, pasarse de presupuesto en cualquier métrica detiene la build.
- Se puede desactivar con **Audit before a build**.
- **No abre ni cambia escenas**: si la escena que vas a compilar no está abierta, no se revisa. Si no hay ninguna abierta, la comprobación lo dice y pasa.

## Relación con otras herramientas

El ecosistema Laila (`F:\game\packages\qa\performance_budget`) ya tiene un **Performance Budget** con presupuestos por plataforma y contadores en Play Mode. Este módulo es independiente y no lo sustituye ni lo modifica: se hizo propio para que Studio no dependa de `com.studio.editor-foundation`. Si en el futuro se unifican, bastará con sustituir el origen de los datos.
