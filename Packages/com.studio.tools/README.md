# Studio

Ecosistema de herramientas propias del estudio para el editor de Unity. Un núcleo común, módulos independientes y una interfaz coherente basada en UI Toolkit, reutilizable en todos los videojuegos.

- Paquete UPM: `com.studio.tools`
- Unity: 6000.0 o superior
- Menú: **Studio** en la barra superior del editor

![Dashboard: los módulos instalados, agrupados por categoría](Documentation~/images/dashboard.png)

## Instalación

Studio es el único paquete que se añade a mano. Los demás módulos se instalan desde el editor.

### Desde Git (equipos y proyectos)

El repositorio es privado: hace falta Git y acceso a `jscode-es/studio-tools`.

```json
{
  "dependencies": {
    "com.studio.tools": "https://github.com/jscode-es/studio-tools.git?path=/Packages/com.studio.tools#com.studio.tools-v0.8.1"
  }
}
```

Usa `#main` mientras no exista el tag de la versión.

### Desarrollo local (carpeta en disco)

La ruta es relativa a la carpeta `Packages` del proyecto Unity. Con el proyecto en `F:\game\studio-tools` y el repositorio en `F:\game\studio`:

```json
{
  "dependencies": {
    "com.studio.tools": "file:../../studio/Packages/com.studio.tools"
  }
}
```

### Instalar módulos

Abre **Studio > Settings > Module Manager**. Lista el catálogo (`catalog/modules.json` del repositorio), indica la versión instalada y permite instalar, actualizar y quitar módulos en el proyecto actual. Ver [arquitectura](Documentation~/architecture.md) (ADR-003).

![Module Manager: instalar, actualizar y quitar módulos](Documentation~/images/module-manager.png)

## Estructura

```
Editor/
  Core/       Servicios comunes: registro de módulos, categorías, log, rutas
  UI/         Tema USS y componentes visuales compartidos
  Modules/    Módulos incluidos (Dashboard, Help, ModuleManager), cada uno con su .asmdef
  Resources/  (se crea cuando haga falta)
Runtime/      (solo cuando una funcionalidad lo requiera)
Tests/Editor  Tests del núcleo
Documentation~/
```

## Menú Studio

`Dashboard` muestra los módulos instalados. `Settings > Module Manager` instala los disponibles. `Settings > Studio Settings` abre **Project Settings > Studio**, donde cada módulo añade sus ajustes. Las categorías (`Project`, `Assets`, `World Building`, `Level Design`, `Characters`, `Animation`, `Gameplay`, `AI`, `Physics`, `UI and UX`, `Audio`, `Lighting and Rendering`, `Localization`, `Optimization`, `QA and Debug`, `Build and Deploy`, `Settings`, `Help`) aparecen en el menú solo cuando un módulo declara un elemento en ellas, así no hay categorías vacías.

`Help > Documentation` abre esta documentación dentro del editor, con las capturas de cada herramienta. Cada ventana de Studio tiene además un botón **?** en la esquina que abre la documentación de su paquete.

## Interfaz común

Todas las ventanas comparten densidad (**Project Settings > Studio > Interface**), estados vacío, de carga y de error con acción, y una barra fija con buscador. El Dashboard recuerda tus favoritos y recientes, y **Studio > Help > Shortcuts** lista los atajos de todas las herramientas. Ver [Guía de interfaz](Documentation~/interface-guidelines.md).

## Health y búsqueda global

**Studio > QA and Debug > Health** ejecuta las comprobaciones previas a la build de todos los módulos en un solo sitio, con un botón para abrir la herramienta que posee cada una y, cuando la comprobación sabe repararlo, un botón de arreglar. Las herramientas de Studio (módulos, ajustes, documentación y comprobaciones) aparecen también en la búsqueda de Unity; escribe `studio:` para ver solo esas. Ver [Health y búsqueda global](Documentation~/health-and-search.md).

## Comandos, CLI y MCP

**Studio > QA and Debug > Commands** ejecuta operaciones de Studio sin abrir sus ventanas (`health.run`, `modules.list`, `search`...). Los mismos comandos se lanzan desde la línea de comandos de Unity (`-executeMethod Studio.Editor.Core.StudioBatch.Run`, con código de salida para CI) y, con el paquete Unity Pipeline instalado, desde el Unity CLI y sus herramientas MCP. Cualquier paquete añade los suyos implementando `IStudioCommand`. Ver [Comandos, CLI y MCP](Documentation~/commands-and-cli.md).

## Documentación

- [Arquitectura y decisiones](Documentation~/architecture.md)
- [Cómo crear un módulo](Documentation~/creating-modules.md)
- [Health y búsqueda global](Documentation~/health-and-search.md)
- [Comandos, CLI y MCP](Documentation~/commands-and-cli.md)
- [Publicar módulos](Documentation~/publishing-modules.md)
- [Documentar un módulo](Documentation~/writing-documentation.md)
- [Ventanas adaptables](Documentation~/responsive-windows.md)
- [Guía de interfaz](Documentation~/interface-guidelines.md)
- [Changelog](CHANGELOG.md)
