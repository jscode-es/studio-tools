# Arquitectura de Studio

## Principios

- **Editor y Runtime separados.** Todo el código actual es Editor (`includePlatforms: ["Editor"]`) y no entra en las compilaciones. `Runtime/` se creará solo cuando una funcionalidad lo requiera.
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

### ADR-003 (propuesta): paquete único que instala el resto

Studio será el único paquete que hay que añadir al proyecto. Los demás módulos serán paquetes UPM independientes que se instalan desde Studio (por ejemplo desde `Studio/Settings`) con `UnityEditor.PackageManager.Client.Add`. Un `package.json` no puede declarar dependencias por URL de Git, por eso la instalación se hace desde el editor con un catálogo de módulos disponibles. Pendiente de definir: dónde vive el catálogo, si cada módulo tiene su repositorio y cómo se resuelven versiones compatibles con el núcleo.
