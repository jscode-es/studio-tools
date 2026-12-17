# Changelog

Cambios del monorepo. Cada paquete lleva además su propio `CHANGELOG.md` con el detalle.

## 2026-12-17: primera publicación

Primera versión publicada del ecosistema Studio: el núcleo (0.4.0) y 15 módulos. Incluye las ventanas adaptables a cualquier ancho (núcleo 0.4.0, `minCoreVersion` 0.4.0 en todos los módulos) y el módulo Inventory.

| Paquete | Versión | Tag |
| --- | --- | --- |
| `com.studio.assets` | 0.2.2 | `com.studio.assets-v0.2.2` |
| `com.studio.behaviourtree` | 0.1.1 | `com.studio.behaviourtree-v0.1.1` |
| `com.studio.build` | 0.1.1 | `com.studio.build-v0.1.1` |
| `com.studio.characters` | 0.1.1 | `com.studio.characters-v0.1.1` |
| `com.studio.controller` | 0.2.1 | `com.studio.controller-v0.2.1` |
| `com.studio.debug` | 0.1.1 | `com.studio.debug-v0.1.1` |
| `com.studio.interaction` | 0.1.1 | `com.studio.interaction-v0.1.1` |
| `com.studio.inventory` | 0.1.0 | `com.studio.inventory-v0.1.0` |
| `com.studio.leveldesign` | 0.2.1 | `com.studio.leveldesign-v0.2.1` |
| `com.studio.optimization` | 0.1.1 | `com.studio.optimization-v0.1.1` |
| `com.studio.project` | 0.1.1 | `com.studio.project-v0.1.1` |
| `com.studio.save` | 0.1.1 | `com.studio.save-v0.1.1` |
| `com.studio.sound` | 0.1.1 | `com.studio.sound-v0.1.1` |
| `com.studio.terrain` | 0.1.1 | `com.studio.terrain-v0.1.1` |
| `com.studio.tools` | 0.4.0 | `com.studio.tools-v0.4.0` |
| `com.studio.uikit` | 0.1.1 | `com.studio.uikit-v0.1.1` |

- El núcleo (`com.studio.tools`) es lo único que se instala a mano. El resto se instala, actualiza y quita desde el **Module Manager** (`Studio > Settings`), que lee `catalog/modules.json`.
- Las versiones del catálogo coinciden con el `package.json` de cada paquete.
- Ningún módulo declara `com.studio.tools` como dependencia (un paquete instalado por Git no puede resolverla): la compatibilidad se declara en el catálogo con `minCoreVersion`.
- Dependencias entre módulos: ninguna es obligatoria. Character Setup, Interaction System, Behaviour Tree y el puente de Cinemachine del Character Controller se activan solos si el otro paquete está instalado (`versionDefines`).
- Dependencias de Unity: `com.unity.inputsystem` (Character Controller e Interaction System). Cinemachine y Splines son opcionales.
- Los módulos se probaron solo por revisión de código; la verificación en el Editor la hace el equipo (ver `INSTALL.md`).
