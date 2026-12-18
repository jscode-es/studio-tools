# Comandos de Studio, CLI y herramientas MCP

Un **comando** es una operación de Studio que se ejecuta sin abrir su ventana: comprobar la salud del proyecto, listar los módulos, buscar. Se escribe una sola vez y se puede lanzar desde tres sitios: la ventana **Studio > QA and Debug > Commands**, la línea de comandos de Unity (una máquina de builds, un script) y un agente de IA a través del Unity CLI. Todo es solo del editor: no entra en las builds del juego.

![Ventana Commands](Documentation~/images/commands.png)

## La ventana Commands

Elige un comando de la lista (el buscador filtra por id y descripción), escribe sus argumentos y pulsa **Run**. La respuesta sale debajo, con su estado y el JSON completo; **Copy JSON** lo copia. Los comandos destructivos piden marcar **Confirm**; **Dry run** solo dice lo que harían.

## Argumentos

Se escriben como `nombre=valor`, separados por espacios. Un valor con espacios va entre comillas dobles (`\"` y `\\` son los escapes). `--nombre` solo, sin valor, vale `true`. Las mayúsculas no importan y `_` cuenta como `-` (`dry_run` es `dry-run`). Un argumento que el comando no conoce es un error, para que una errata no se pase por alto.

Todos los comandos aceptan además `confirm` y `dry-run`. Un comando **destructivo** se rechaza si no lleva `confirm=true` o `dry-run=true`; su efecto (`ReadOnly`, `Additive` o `Destructive`) sale en la lista y en la ayuda.

## Comandos incluidos

| Id | Qué hace | Efecto |
|---|---|---|
| `commands.list` | Lista los comandos con sus argumentos (`filter`). | ReadOnly |
| `modules.list` | Lista los módulos instalados (`category`). | ReadOnly |
| `health.run` | Ejecuta las comprobaciones previas a la build (`check` para una sola). Falla si alguna falla. | ReadOnly |
| `health.fix` | Aplica el arreglo automático de una comprobación (`check`) y la vuelve a ejecutar. Con `dry-run` solo dice cuál es. | Additive |
| `search` | Busca módulos, ajustes, documentación, comprobaciones y comandos (`query`, `limit`). | ReadOnly |
| `console.list` y `console.run` | Lista y ejecuta comandos de la Debug Console del juego que está en Play Mode (`line`). Vienen con el paquete Debug Console. | ReadOnly / Additive |

Los comandos también salen en la búsqueda global (`studio:`): los de solo lectura y sin argumentos obligatorios se ejecutan al elegirlos y escriben su respuesta en la consola; los demás abren la ventana.

## Desde la línea de comandos de Unity

No necesita ningún paquete extra:

```
Unity -batchmode -nographics -projectPath <proyecto> ^
  -executeMethod Studio.Editor.Core.StudioBatch.Run ^
  -studio-command health.run ^
  -studio-args "check=studio.scenes" ^
  -studio-output Builds/health.json
```

La respuesta se escribe como JSON en `-studio-output` (y en el log), y el código de salida de Unity dice cómo fue: **0** correcto, **1** falló (por ejemplo una comprobación), **2** uso incorrecto (argumentos), **3** no encontrado. Es lo que hace falta para parar una build en CI cuando `health.run` falla.

El JSON siempre tiene `success`, `status`, `message` y `data`.

## Con el Unity CLI y el Unity Pipeline package

El [Unity CLI](https://docs.unity.com/en-us/unity-cli) controla un Editor abierto, y su modo `unity mcp` expone esos comandos como herramientas MCP. Unity ha marcado como obsoleto el servidor MCP que venía dentro del Editor (`com.unity.ai.assistant`) y recomienda este camino. Con el paquete **Unity Pipeline** (`com.unity.pipeline` 1.0.0 o superior, experimental en el momento de escribir esto) instalado, Studio añade tres comandos:

```
unity command studio list
unity command studio describe --id health.run
unity command studio run --id health.run --args "check=studio.scenes"
unity command studio run --id health.fix --args "check=studio.scenes" --dry-run
```

Un agente que use `unity mcp configure <cliente>` ve las herramientas `studio_list`, `studio_describe` y `studio_run`. La respuesta trae `data` como texto JSON. Studio no declara cada comando como herramienta aparte a propósito: así un comando nuevo de cualquier paquete aparece sin tocar el puente, y el puente depende de muy poca API de Unity Pipeline (que todavía cambia).

El puente (`Editor/Pipeline`) se compila solo si el paquete está instalado; sin él no hay ninguna dependencia. Studio no instala Unity Pipeline por su cuenta.

## Añadir comandos desde un módulo

Implementa `IStudioCommand` en una clase pública con constructor sin parámetros; el núcleo la descubre solo. Requiere el núcleo 0.8.0 o superior: declara `minCoreVersion` en el catálogo.

```csharp
public sealed class RebuildIndexCommand : IStudioCommand
{
    public string Id => "assets.reindex";
    public string Description => "Rebuilds the asset index.";
    public StudioCommandEffect Effect => StudioCommandEffect.Additive;
    public IReadOnlyList<StudioCommandArgument> Arguments { get; } = new[]
    {
        new StudioCommandArgument("folder", "Only this folder.", required: false)
    };

    public StudioCommandResult Execute(StudioCommandRequest request)
    {
        var folder = request.GetString("folder", "Assets");
        if (request.DryRun)
        {
            return StudioCommandResult.Ok("Would rebuild " + folder + ".");
        }

        // ... trabajo ...
        return StudioCommandResult.Ok("Rebuilt.", new StudioRecord().Add("folder", folder));
    }
}
```

Reglas:

- El id va en minúsculas con puntos entre palabras (`assets.reindex`); dos comandos con el mismo id no se registran los dos.
- Un comando se ejecuta en el hilo principal: que sea rápido y devuelva el resultado en vez de abrir diálogos.
- Un comando `Destructive` debe respetar `request.DryRun`: el núcleo ya exige `confirm`, pero solo el comando sabe qué cambiaría.
- Un valor mal escrito se lee con `GetInt` o `GetBool`, que lanzan un error de uso claro; el núcleo lo devuelve como `InvalidUsage` sin que el comando lo capture.
- `StudioCommandResult.Fail` es para "he corrido y he encontrado un problema" (el CI debe parar); `Usage` para una llamada incorrecta y `NotFound` para algo que no existe.
- `data` se escribe con `StudioJson`: `StudioRecord` para objetos (conserva el orden), listas para arrays, texto, números, booleanos y enums.
