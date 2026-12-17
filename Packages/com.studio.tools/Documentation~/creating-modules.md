# Crear un módulo

Un módulo puede ser parte del propio núcleo (`Editor/Modules/<Nombre>/` de este paquete, solo para herramientas básicas de Studio) o, lo habitual, un **paquete UPM propio** en `Packages/com.studio.<nombre>/` del repositorio, que se publica en el catálogo y se instala desde el Module Manager. Ver [Publicar módulos](publishing-modules.md).

Los pasos siguientes valen para ambos casos.

1. Crea la carpeta `Editor/Modules/<Nombre>/` con su propio assembly. Referencia solo `Studio.Editor.Core` y, si usas UI compartida, `Studio.Editor.UI`:

   ```json
   {
       "name": "Studio.Editor.Modules.<Nombre>",
       "rootNamespace": "Studio.Editor.Modules.<Nombre>",
       "references": ["Studio.Editor.Core", "Studio.Editor.UI"],
       "includePlatforms": ["Editor"],
       "autoReferenced": false
   }
   ```

2. Implementa el descriptor del módulo:

   ```csharp
   using Studio.Editor.Core;

   namespace Studio.Editor.Modules.AssetValidator
   {
       public sealed class AssetValidatorModule : IStudioModule
       {
           public string Id => "studio.assets.validator";
           public string DisplayName => "Asset Validator";
           public string Description => "Checks naming, import settings and references.";
           public StudioCategory Category => StudioCategory.Assets;
           public void Open() => AssetValidatorWindow.Open();
       }
   }
   ```

3. Declara el elemento de menú en la ventana, usando las constantes de `StudioMenuPaths` y `StudioMenuPriority`:

   ```csharp
   [MenuItem(StudioMenuPaths.Assets + "Asset Validator", false, StudioMenuPriority.Assets)]
   public static void Open() { /* ... */ }
   ```

4. Usa UXML y USS, aplica `StudioTheme.Apply(rootVisualElement)` y los componentes de `Studio.Editor.UI` para mantener la coherencia visual.

5. Añade tests en `Tests/Editor/` y una entrada en `CHANGELOG.md`.

El módulo aparece automáticamente en el Dashboard. No se necesita ningún registro manual.
