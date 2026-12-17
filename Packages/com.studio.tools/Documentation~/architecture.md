# Arquitectura de Studio

## Principios

- **Editor y Runtime separados.** El núcleo y casi todos los módulos son solo Editor (`includePlatforms: ["Editor"]`) y no entran en las compilaciones. El código Runtime existe solo cuando una funcionalidad lo requiere (hoy, la Debug Console) y sigue el ADR-006.
- **Un assembly por responsabilidad.** `Core`, `UI` y cada módulo tienen su propio `.asmdef`. La dependencia va siempre hacia el núcleo: `Modules → UI → Core`. Los módulos no se referencian entre sí.
- **`autoReferenced: false`.** Ningún assembly de Studio entra en el `Assembly-CSharp-Editor` del juego; el código del juego debe referenciarlos de forma explícita si los necesita.
- **Namespace raíz `Studio`.** `Studio.Editor.Core`, `Studio.Editor.UI`, `Studio.Editor.Modules.<Nombre>`.

## Decisiones

### ADR-001: el menú lo declara cada módulo

Unity no permite construir menús dinámicamente de forma soportada: `[MenuItem]` es estático. Cada módulo declara sus propios elementos con las constantes de `StudioMenuPaths` y `StudioMenuPriority`, que son la única fuente de verdad del layout. Consecuencia: una categoría aparece en el menú solo si algún módulo la usa, lo que evita categorías vacías. El Dashboard, que sí es dinámico, ofrece la vista completa.

Unity no admite `/` ni `&` en las etiquetas de menú, por eso `UI/UX` se muestra como `UI and UX` y `Lighting & Rendering` como `Lighting and Rendering`. Los nombres originales se mantienen en el Dashboard.

### ADR-002: descubrimiento de módulos con `TypeCache`

Los módulos implementan `IStudioModule` y se encuentran con `TypeCache.GetTypesDerivedFrom`, la API nativa y rápida de Unity. No hay registro manual ni reflexión sobre todos los assemblies. Reglas: clase pública, no abstracta, constructor público sin parámetros, `Id` único. Los fallos se acumulan en `StudioModuleRegistry.Errors` y se muestran en el Dashboard.

Como el descubrimiento recorre todos los assemblies cargados, un módulo puede vivir en este paquete o en cualquier otro paquete que referencie `Studio.Editor.Core`.

### ADR-003: paquete único, módulos como paquetes UPM en el mismo repositorio

**Decisión.** Un solo repositorio (`studio-tools`) con un paquete UPM por carpeta en `Packages/`. `com.studio.tools` (este paquete) es lo único que un proyecto añade a su `manifest.json`; el resto de módulos (`com.studio.<módulo>`) se instalan desde **Studio > Settings > Module Manager**.

**Por qué.**
- Un paquete UPM no puede declarar dependencias por URL de Git, así que no se pueden encadenar con `dependencies`. La instalación se hace desde el editor con `Client.Add`, la API del Package Manager.
- Cada módulo se instala por URL con `?path=/Packages/<paquete>` y queda fijado a un tag `<paquete>-v<versión>`, de modo que cada proyecto controla qué versión usa y las versiones son reproducibles.
- Un único repositorio facilita cambios coordinados entre núcleo y módulos, y una sola configuración de acceso para el equipo.

**Catálogo.** `catalog/modules.json` lista los módulos publicados (nombre de paquete, categoría, última versión, `minCoreVersion`). El Module Manager mantiene un clon superficial en `Library/StudioCatalog` con las credenciales Git del usuario, así funciona con el repositorio privado igual que el Package Manager, y lo lee en segundo plano sin bloquear el editor. Para pruebas, `EditorPrefs` `Studio.CatalogLocalPath` permite apuntar a un archivo local.

**Compatibilidad.** Los módulos no declaran dependencia del núcleo en su `package.json` (no se podría resolver). Referencian el assembly `Studio.Editor.Core` y declaran `minCoreVersion` en el catálogo; el Module Manager bloquea la instalación si el núcleo del proyecto es anterior.

**Consecuencias.** Hay que publicar tags por paquete (ver [Publicar módulos](publishing-modules.md)). Quitar o actualizar un módulo provoca una recarga de dominio, como cualquier cambio de paquetes.

### ADR-004: ajustes de los módulos en una única página de Project Settings

**Decisión.** El núcleo registra la página **Project Settings > Studio**. Cada módulo aporta su bloque implementando `IStudioSettingsSection` (descubierto con `TypeCache`, como los módulos). El núcleo solo lista las secciones por `Order` y título; no conoce los ajustes de ningún módulo.

**Dónde se guardan.** Cada módulo decide el almacenamiento de lo suyo. La opción recomendada para ajustes por proyecto es un `ScriptableSingleton` con `[FilePath("ProjectSettings/<Módulo>.asset", ...)]`: queda en `ProjectSettings/`, se versiona con el proyecto y lo comparte todo el equipo. El módulo se encarga de guardar al cambiar.

**Por qué.** Una sola página evita que cada herramienta tenga su propia ventana de configuración, y mantiene el desacoplamiento: instalar o quitar un módulo añade o quita su sección sin tocar el núcleo.

### ADR-005: comprobaciones previas a la build como punto de extensión del núcleo

**Decisión.** El núcleo define `IStudioPreflightCheck` (y su resultado `StudioPreflightResult`). Cualquier módulo puede aportar una comprobación; se descubren con `TypeCache` igual que los módulos y las secciones de ajustes. El Build Manager las ejecuta antes de compilar y detiene la build si alguna devuelve errores.

**Por qué.** Un paquete UPM no puede declarar dependencias de Git, y no queremos que el Asset Validator dependa del Build Manager ni al revés. Con la interfaz en el núcleo, `com.studio.assets` aporta su comprobación sin conocer el Build Manager, y el Build Manager ejecuta lo que haya instalado sin conocer ningún módulo. Si el Asset Validator no está instalado, simplemente no hay comprobación.

**Consecuencias.** Una comprobación se ejecuta en el hilo principal mientras se prepara la build, así que debe ser rápida y avisar del progreso. Compatibilidad: los módulos que aportan comprobaciones requieren el núcleo 0.3.0 o superior (`minCoreVersion` del catálogo).

### ADR-006: código Runtime solo en el Editor y en builds de desarrollo

**Decisión.** Un módulo con parte Runtime separa su código en ensamblados distintos según lo que debe llegar al jugador:

- Un ensamblado mínimo y **siempre compilado** con lo que el código del juego necesita referenciar (por ejemplo el atributo `[StudioCommand]`) y con los datos serializados (por ejemplo el ScriptableObject de ajustes). Sin lógica.
- El ensamblado con la lógica y la UI, con todo su código dentro de `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. En una build de producción queda vacío, así que no hay consola en el juego final. No se usa `defineConstraints` porque la documentación de Unity solo describe restricciones que se suman (todas deben cumplirse) y la negación con `!`; no hay forma documentada de expresar "Editor o build de desarrollo".
- El ensamblado de Editor, que lo usa todo.

**Por qué.** Quitar la herramienta de las builds de producción no puede depender de que alguien acuerde envolver su código en `#if`. Con el código bajo `#if`, el código del juego que usa el atributo compila igual en todas las builds y la consola simplemente no está. Los ajustes viven en el ensamblado siempre compilado para que el asset de `Resources` nunca tenga un script perdido en producción. Cada archivo del ensamblado de lógica debe llevar su `#if`.

**Consecuencias.** El código del juego solo debe referenciar el ensamblado de atributos, nunca el que lleva la lógica (por eso este último no se referencia automáticamente). El Runtime de Studio no depende del núcleo `com.studio.tools`. Las herramientas en pantalla se dibujan con IMGUI cuando deben funcionar con cualquier Input System y cualquier pipeline sin dependencias extra.
