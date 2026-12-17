# Guía de interfaz

Todas las ventanas de Studio comparten los mismos elementos para que se comporten igual. Esta página dice qué hay, cómo se usa y cómo lo usa un módulo nuevo.

## Lo que ve quien usa Studio

- **Densidad.** En **Project Settings > Studio > Interface** puedes elegir `Comfortable` o `Compact`. Compact reduce los espaciados de todas las ventanas de Studio y se aplica al momento a las que están abiertas. Es una preferencia personal: se guarda en las preferencias del editor, no en el proyecto, así que no cambia lo que ve el resto del equipo.
- **Favoritos y recientes.** En el **Dashboard**, la estrella de cada tarjeta marca el módulo como favorito. Los favoritos y los cinco abiertos más recientes salen arriba, antes de las categorías. Mientras buscas no se muestran.
- **Reliefs guardados.** En el Terrain Toolkit, la sección Shape guarda los ajustes de ruido con un nombre para volver a usarlos en otro terreno o proyecto.
- **Buscador en Project Settings.** La página **Studio** tiene un buscador que oculta las secciones que no coinciden y abre las que sí. Al borrar el texto, cada sección vuelve a estar abierta o cerrada como la tenías.
- **Estados con acción.** Cuando una lista está vacía, carga o falla, la ventana lo dice y ofrece el botón que lo arregla (por ejemplo, **Open Module Manager** cuando no hay módulos). Una tarea larga muestra un botón **Cancel**.
- **Barra fija.** Las ventanas con muchas filas, como Health, dejan los botones y el buscador arriba mientras la lista se desplaza.

![Atajos de Studio](Documentation~/images/shortcuts.png)

- **Atajos.** **Studio > Help > Shortcuts** lista los atajos de teclado y ratón de todas las herramientas instaladas, con buscador. Cada herramienta declara los suyos; si no tiene ninguno, no aparece.

### Dónde se guarda

Los favoritos, los recientes y los reliefs guardados están en `UserSettings/StudioToolState.json`, dentro de la carpeta del proyecto pero **fuera de Assets y de git**. Cada persona del equipo tiene los suyos. Si el archivo se estropea, Studio lo conserva como `StudioToolState.json.bad` y empieza con uno vacío en lugar de sobrescribirlo.

## Para quien crea un módulo

Todo está en el núcleo (`Studio.Editor.Core` y `Studio.Editor.UI`) y requiere el núcleo **0.7.0** o superior: declara `minCoreVersion` en el catálogo.

### Estados: `StudioStateView`

```csharp
var state = new StudioStateView();
root.Add(state);

state.ShowLoading("Reading assets", onCancel: Cancel, progress01: 0.25f);
state.SetProgress(0.5f);
state.ShowEmpty("No results", "Nothing matches the filter.", "Clear filter", ClearFilter);
state.ShowError("The file is missing.", "Retry", Retry);
state.Hide();
```

El botón de acción solo aparece si das la etiqueta **y** la acción. `Cancel` solo aparece en `ShowLoading` cuando pasas `onCancel`. Cancelar es cosa de quien llama: el control solo avisa.

### Barra: `StudioToolbar`

```csharp
var bar = new StudioToolbar();
bar.AddButton("Run", Run);
bar.AddSearch(query => Rebuild(query));
bar.AddSpacer();
bar.AddToggle("Problems only", false, value => Rebuild());
root.Add(bar);          // antes del ScrollView, para que no se desplace
root.Add(scrollView);
```

### Secciones con buscador: `StudioSections`

Pon los `Foldout` como hijos directos de un contenedor y filtra con `StudioSections.Filter(container, query)`. Devuelve cuántas secciones quedan visibles, para enseñar un estado vacío si es cero. Busca en el título de la sección y en las etiquetas y botones que contiene.

### Recientes, favoritos y presets: `StudioToolStateStore`

```csharp
var state = StudioToolStateStore.Default.For("studio.mytool"); // un id estable por herramienta
state.Touch("last-used-thing");
state.ToggleFavorite("thing");
state.SavePreset("My preset", JsonUtility.ToJson(settings), out var replaced);
StudioToolStateStore.Default.Save();
```

- Los recientes guardan los 12 últimos; hay como máximo 50 presets por herramienta, con nombres de hasta 60 caracteres. Guardar con un nombre que ya existe lo reemplaza (sin distinguir mayúsculas).
- Guarda solo valores que puedan perderse sin daño. Lo que el proyecto necesita va en un ScriptableObject o en `ProjectSettings`.

### Atajos: `IStudioShortcutSource`

```csharp
public sealed class MyToolShortcuts : IStudioShortcutSource
{
    public IEnumerable<StudioShortcut> GetShortcuts()
    {
        yield return new StudioShortcut("My Tool", "Ctrl/Cmd + wheel", "Change the brush radius.");
    }
}
```

Studio las descubre solo. Un atajo con la herramienta, las teclas o la descripción vacías se descarta con un aviso, y una fuente que lanza una excepción no impide ver las demás. Describe solo atajos que el código realmente atiende.

### Densidad

`StudioTheme.Apply(root)` ya engancha la ventana a la densidad elegida; no hace falta hacer nada más. Si dibujas con estilos propios, usa los márgenes de `studio-root` y de las clases `studio-*` en lugar de valores fijos, y así Compact también te afecta.
