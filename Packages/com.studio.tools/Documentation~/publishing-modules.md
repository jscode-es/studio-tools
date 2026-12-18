# Publicar módulos

## Crear el paquete de un módulo

1. Crea `Packages/com.studio.<nombre>/` en la raíz del repositorio con esta forma:

   ```
   Packages/com.studio.<nombre>/
     package.json
     Editor/ (+ .asmdef con referencia a Studio.Editor.Core)
     Tests/Editor/
     README.md
     CHANGELOG.md
   ```

2. `package.json`: `name` = `com.studio.<nombre>`, `version` SemVer, `unity` = `6000.0`. **No** declares `com.studio.tools` en `dependencies`: un paquete instalado por Git no puede resolverlo. La compatibilidad se declara en el catálogo con `minCoreVersion`.

3. Implementa `IStudioModule` y el `[MenuItem]` como se explica en [Crear un módulo](creating-modules.md).

## Añadirlo al catálogo

Añade una entrada en `catalog/modules.json`:

```json
{
  "schemaVersion": 1,
  "repository": "https://github.com/jscode-es/studio-tools.git",
  "modules": [
    {
      "packageName": "com.studio.assets",
      "displayName": "Assets",
      "description": "Validación y organización de recursos.",
      "category": "Assets",
      "version": "1.0.0",
      "minCoreVersion": "0.1.0"
    }
  ]
}
```

- `category` es el nombre exacto de `StudioCategory` (`Assets`, `WorldBuilding`, `UIUX`, `QADebug`...).
- `path` es opcional; por defecto es `Packages/<packageName>`.
- Las entradas inválidas se omiten y el Module Manager muestra un aviso con el motivo.

## Publicar una versión

1. Actualiza `version` en el `package.json` del paquete y su `CHANGELOG.md`.
2. Haz merge en `main`.
3. Crea el tag `<paquete>-v<versión>` sobre ese commit y súbelo, por ejemplo `com.studio.assets-v1.0.0`.
4. Actualiza `version` de la entrada en `catalog/modules.json` (en el mismo merge o después del tag). Hasta que el tag exista, instalar esa versión fallará: desde el núcleo 0.8.1 el Module Manager consulta los tags del remoto y solo ofrece la versión más reciente que ya tiene tag. Comprueba el resultado con `bash scripts/check-catalog-tags.sh` (falla si el catálogo anuncia una versión sin tag).

El Module Manager compone la instalación como `<repositorio>?path=/Packages/<paquete>#<paquete>-v<versión>`.
