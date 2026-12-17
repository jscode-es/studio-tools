# Health y búsqueda global

## Health

**Studio > QA and Debug > Health** reúne en una sola ventana las comprobaciones previas a la build de todos los módulos (Asset Validator, Scenes, Rendering, Physics, Animation...). Son las mismas que ejecuta el Build Manager antes de compilar.

- **Run all checks** las ejecuta de una en una, una por tick del editor: una comprobación lenta no congela el editor más que lo que tarde ella misma, y **Cancel** detiene la serie entre dos comprobaciones.
- **Run** ejecuta solo una. **Open** abre la herramienta que la posee (se busca el módulo cuyo id empieza por el de la comprobación, o con su mismo nombre).
- Cada fila dice el estado (`OK`, `WARN`, `FAIL`, `CRASH`, `-` si aún no se ha ejecutado), el resumen y lo que tardó.
- **Un fallo bloquea una build** hecha con el Build Manager; los avisos no. `CRASH` significa que la comprobación lanzó una excepción: se registra en la consola y cuenta como fallo.
- El buscador filtra por nombre o por texto del resumen; **Problems only** oculta las que están bien.

### Botón de arreglar

Si una comprobación puede reparar lo que encuentra, enseña un botón con su acción (por ejemplo **Sync Build Settings** en Scenes o **Enable cell scenes in the build** en World Streaming). Al pulsarlo se aplica la reparación y la comprobación se ejecuta de nuevo. Solo se ofrece para arreglos seguros: añaden o activan cosas y nunca borran; lo que destruye algo se hace en la ventana del módulo, con su confirmación.

Un módulo lo añade implementando `IStudioPreflightFix` en la misma clase de su comprobación:

```csharp
public sealed class MyPreflightCheck : IStudioPreflightCheck, IStudioPreflightFix
{
    public string FixLabel => "Fix it";
    public string Fix() { /* aplicar */ return "What was done."; }
    // ... Id, Title, Order, Run
}
```

Requiere el núcleo 0.6.0 o superior: declara `minCoreVersion` en el catálogo.

## Búsqueda global

Las herramientas de Studio aparecen en la búsqueda de Unity (**Edit > Search All**, o **Ctrl+K** según tu atajo). Escribe lo que buscas ("terrain", "guardar", "build") y salen, junto con el resto de resultados:

- los **módulos** (se abren con Enter),
- los **ajustes** de cada módulo (abren **Project Settings > Studio**),
- la **documentación** de cada paquete (abre el visor en ese paquete),
- las **comprobaciones** (abren Health).

Escribe `studio:` al principio para ver solo estos resultados. Todas las palabras de la búsqueda deben aparecer en el nombre, las palabras clave o la descripción; el nombre pesa más que la descripción y el principio de una palabra más que el medio.

### Añadir resultados desde un módulo

Un paquete añade los suyos (comandos, assets, presets) implementando `IStudioSearchSource`; el núcleo lo descubre solo:

```csharp
public sealed class MySearchSource : IStudioSearchSource
{
    public IEnumerable<StudioSearchEntry> GetEntries()
    {
        yield return new StudioSearchEntry(StudioSearchKind.Command, "my.command", "Rebuild the index", "Does what it says", "reindex");
    }

    public bool Execute(StudioSearchEntry entry) { /* abrir o ejecutar */ return true; }
}
```

## Qué no hace

- Health no ejecuta comprobaciones por su cuenta al abrir el editor: pulsa **Run all checks**. Los resultados se guardan mientras no se recompile.
- La búsqueda no indexa el contenido de los proyectos, solo las herramientas de Studio.
