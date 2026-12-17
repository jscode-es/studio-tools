# Studio

Ecosistema de herramientas propias del estudio para el editor de Unity. Un núcleo común, módulos independientes y una interfaz coherente basada en UI Toolkit, reutilizable en todos los videojuegos.

- Paquete UPM: `com.studio.tools`
- Unity: 6000.0 o superior
- Menú: **Studio** en la barra superior del editor

## Instalación

### Desarrollo local (carpeta en disco)

En `Packages/manifest.json` del proyecto Unity añade la ruta al clon del repositorio. La ruta es relativa a la carpeta `Packages` del proyecto:

```json
{
  "dependencies": {
    "com.studio.tools": "file:../../studio"
  }
}
```

Con el proyecto en `F:\game\studio-tools` y este repositorio en `F:\game\studio`, `../../studio` apunta correctamente.

### Desde Git

```json
{
  "dependencies": {
    "com.studio.tools": "https://github.com/jscode-es/studio-tools.git"
  }
}
```

## Estructura

```
Editor/
  Core/       Servicios comunes: registro de módulos, categorías, log, rutas
  UI/         Tema USS y componentes visuales compartidos
  Modules/    Un módulo por carpeta, cada uno con su propio .asmdef
  Resources/  (se crea cuando haga falta)
Runtime/      (solo cuando una funcionalidad lo requiera)
Tests/Editor  Tests del núcleo
Documentation~/
```

## Menú Studio

`Dashboard` abre el catálogo de módulos. Las categorías (`Project`, `Assets`, `World Building`, `Level Design`, `Characters`, `Animation`, `Gameplay`, `AI`, `Physics`, `UI and UX`, `Audio`, `Lighting and Rendering`, `Localization`, `Optimization`, `QA and Debug`, `Build and Deploy`, `Settings`, `Help`) aparecen en el menú solo cuando un módulo declara un elemento en ellas, así no hay categorías vacías.

## Documentación

- [Arquitectura y decisiones](Documentation~/architecture.md)
- [Cómo crear un módulo](Documentation~/creating-modules.md)
- [Changelog](CHANGELOG.md)
