# Avisos en el Inspector

Un componente de Studio puede decir lo que le falta **encima de sus campos**, con el mismo aspecto en todos los módulos: una referencia sin asignar, un ajuste que no tiene efecto, un duplicado en la escena. Los avisos se actualizan solos (dos veces por segundo mientras el Inspector está abierto) y desaparecen en cuanto se arregla el problema.

Hay tres niveles, que salen ordenados del más grave al menos grave:

| Nivel | Cuándo se usa |
|---|---|
| **Error** | Así no puede funcionar (por ejemplo, un World Streamer sin Streaming World). |
| **Warning** | Probablemente no hará lo que se espera (por ejemplo, un Sound Emitter sin Sound Event). |
| **Info** | Es bueno saberlo, pero no hay nada mal (por ejemplo, Auto Start desactivado). |

## Componentes que ya los muestran

- **World Streamer** (World Streaming): sin Streaming World, sin Focus, Floating Origin sin objetos que desplazar, o más de un streamer en la escena.
- **Scene Load Trigger** (Scenes): sin Group.
- **Lighting Preset Controller** (Lighting and Rendering): lista de presets vacía, Start Preset que no está en la lista, Apply On Start sin Start Preset.
- **Sound Emitter** (Audio Manager): sin Sound Event, o Volume Scale a 0.

## Añadirlos a un componente

Un módulo escribe solo sus comprobaciones. La parte que dibuja y refresca la pone el núcleo (requiere `com.studio.tools` 0.7.0 o superior: declara `minCoreVersion` en el catálogo).

Separa las reglas, que son C# puro y se prueban sin editor, del Inspector, que solo lee los valores:

```csharp
public static class MyComponentChecks
{
    public static void Evaluate(StudioInspectorReport report, bool hasTarget, float speed)
    {
        report
            .When(!hasTarget, StudioMessageSeverity.Error, "No Target is assigned, so nothing moves.")
            .When(hasTarget && speed <= 0f, StudioMessageSeverity.Warning, "Speed is 0, so the target never moves.");
    }
}

[CustomEditor(typeof(MyComponent))]
internal sealed class MyComponentInspector : UnityEditor.Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        return StudioInspector.Build(this, report =>
        {
            var target = serializedObject.FindProperty("_target");
            var speed = serializedObject.FindProperty("_speed");
            MyComponentChecks.Evaluate(report, target.objectReferenceValue != null, speed.floatValue);
        });
    }
}
```

Reglas para escribir buenos avisos:

- **Di qué falta y qué pasa**, no solo que algo está mal: "No Target is assigned, so nothing moves".
- **Di cómo arreglarlo** si no es obvio: qué menú abrir o qué asignar.
- **Usa Error solo si no puede funcionar.** Un aviso que no es cierto enseña a ignorarlos todos.
- Las comprobaciones se ejecutan cada medio segundo: que sean baratas. Buscar un objeto en la escena con `FindFirstObjectByType` está bien; recorrer todos los assets, no.
- Si la comprobación lanza una excepción, el Inspector enseña un aviso en vez de romperse.

`StudioInspectorReport` no depende de Unity: el módulo prueba `Evaluate` con valores simples y comprueba el número de mensajes y su nivel.
