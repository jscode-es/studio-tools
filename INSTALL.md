# Instalar Studio

Studio se instala en dos pasos: **el núcleo** a mano, y **los módulos** desde el propio Editor.

Requisitos: Unity 6 (6000.0 o superior), Git instalado en el equipo y acceso al repositorio privado `jscode-es/studio-tools` con tus credenciales de GitHub (las mismas que usas con `git`).

## 1. Instalar el núcleo

1. Abre el proyecto en Unity.
2. `Window > Package Manager > + > Install package from git URL...`
3. Pega:

```
https://github.com/jscode-es/studio-tools.git?path=/Packages/com.studio.tools#com.studio.tools-v0.7.0
```

También puedes añadir esta línea a `Packages/manifest.json`:

```json
"com.studio.tools": "https://github.com/jscode-es/studio-tools.git?path=/Packages/com.studio.tools#com.studio.tools-v0.7.0"
```

Aparece el menú **Studio** en la barra superior de Unity.

## 2. Instalar los módulos

1. `Studio > Settings > Module Manager` abre el **Module Manager**.
2. Elige los módulos que necesitas y pulsa **Install**. Para actualizar o quitar uno, el mismo botón.

Si algún módulo no aparece o no se instala, mira la consola: el Module Manager indica el motivo (catálogo sin acceso, tag que no existe, versión del núcleo menor que la que pide el módulo).

## Módulos

| Módulo | Menú |
| --- | --- |
| Project Setup | `Studio > Project` |
| Asset Validator | `Studio > Assets` |
| Terrain Toolkit | `Studio > World Building` |
| Blockout Kit y Prefab Painter | `Studio > Level Design` |
| Character Setup | `Studio > Characters` |
| Character Controller, Save System, Interaction System e Inventory | `Studio > Gameplay` |
| Behaviour Tree | `Studio > AI` |
| UI Kit | `Studio > UI and UX` |
| Audio Manager | `Studio > Audio` |
| Scene Auditor | `Studio > Optimization` |
| Debug Console | `Studio > QA and Debug` |
| Build Manager | `Studio > Build and Deploy` |

Cada paquete tiene su `README.md` con el detalle de uso.

## Compatibilidad y paquetes de Unity

- Character Controller e Interaction System necesitan el **Input System** (`com.unity.inputsystem`); Unity lo instala solo como dependencia. Con *Active Input Handling* en `Input System Package (New)` o `Both` (Project Settings > Player).
- **Cinemachine** (3.1 o superior) es opcional: si está instalado, el Character Controller puede colocar su cámara con él.
- Los módulos se avisan entre sí solo si están instalados: Interaction System usa el Audio Manager y el Save System si existen, y Character Setup enlaza con el Character Controller.

## Trabajar en el repositorio (desarrollo)

Para probar los paquetes desde una carpeta local, añade al `manifest.json` del proyecto (ajusta la ruta relativa):

```json
"com.studio.tools": "file:../../studio/Packages/com.studio.tools"
```

Y lo mismo con cada módulo que quieras. Las **versiones** se publican con tags; ver `scripts/publish-tags.ps1` (Windows) o `scripts/publish-tags.sh`.

## Publicar una versión nueva

1. Sube la versión en el `package.json` del paquete y en su `CHANGELOG.md`.
2. Actualiza la misma versión en `catalog/modules.json`.
3. Merge a `main`.
4. Ejecuta el script de tags: crea los que falten (`<paquete>-v<versión>`) sobre el commit actual de `main` y los sube.
