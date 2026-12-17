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

## Añadir ajustes al módulo

Implementa `IStudioSettingsSection` y aparecerá sola en **Project Settings > Studio**:

```csharp
public sealed class AssetValidatorSettingsSection : IStudioSettingsSection
{
    public string Id => "studio.assets.validator";
    public string Title => "Asset Validator";
    public int Order => 100;

    public VisualElement CreateContent()
    {
        var serialized = new SerializedObject(AssetValidatorSettings.instance);
        var container = new VisualElement();
        container.Add(new PropertyField(serialized.FindProperty("_maxTextureSize")));
        container.Bind(serialized);
        container.TrackSerializedObjectValue(serialized, _ => AssetValidatorSettings.instance.SaveSettings());
        return container;
    }
}
```

Para guardar los ajustes por proyecto usa un `ScriptableSingleton` con `[FilePath("ProjectSettings/...", FilePathAttribute.Location.ProjectFolder)]`. Ver ADR-004 en la [arquitectura](architecture.md).

El módulo aparece automáticamente en el Dashboard. No se necesita ningún registro manual.

## Responsive windows

A module window must adapt to its size: rows wrap, text wraps and there is no horizontal scroll. The core does the scroll handling and marks narrow windows with classes. See [responsive-windows.md](responsive-windows.md) for the rules and the shared classes.

## Documentación

Un módulo no está terminado hasta que está documentado: `README.md` con una captura de cada ventana y, si hace falta, páginas en `Documentation~`. Se ven en **Studio > Help > Documentation** y desde el botón **?** de cada ventana. Ver [writing-documentation.md](writing-documentation.md).
