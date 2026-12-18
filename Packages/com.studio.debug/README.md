# Studio Debug

Módulo de Studio para QA y depuración. Incluye la **Debug Console**.

- Paquete UPM: `com.studio.debug` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > QA and Debug > Debug Console**
- Ajustes: **Project Settings > Studio > Debug Console**

![Ventana Debug Console](Documentation~/images/debug-console.png)

## Debug Console

Una consola que funciona **dentro del juego** para probar y diagnosticar sin tocar código. Está disponible en el Editor (Play Mode) y en las **builds de desarrollo**. En las builds de producción no existe.

### Cómo se usa

1. Pulsa **`º`** (la tecla a la izquierda del `1`, `BackQuote` en Unity; también se acepta el carácter `º` o `` ` `` si el teclado no envía código de tecla) en la vista Game o en una build de desarrollo. En móvil, el botón **Debug** de la esquina abre la consola.
2. Escribe un comando y pulsa **Enter**. **Tab** autocompleta, **Flecha arriba y abajo** recorren los comandos anteriores.
3. La misma tecla, o **Close**, la cierra.

La consola no bloquea la entrada del juego: mientras escribes, el juego sigue recibiendo teclas. Para pruebas largas, usa comandos como `timescale 0`.

### Qué muestra

- **Logs, avisos y errores** de Unity, también los que llegan desde otros hilos, con contadores, filtros por tipo y búsqueda por texto, y opción de ver el stack trace de los errores. Guarda las últimas 1000 líneas (configurable).
- **Rendimiento:** FPS, tiempo de frame (medio y peor de los últimos 120) y memoria gestionada y de Unity. Se puede mostrar también como un pequeño marcador con la consola cerrada.

### Comandos

Cualquier método **estático** se convierte en comando con un atributo:

```csharp
using Studio.Runtime.Diagnostics;

public static class Cheats
{
    [StudioCommand("god", Description = "Makes the player invulnerable.")]
    public static string GodMode(bool enabled = true)
    {
        Player.Invulnerable = enabled;
        return "God mode " + (enabled ? "on" : "off");
    }

    [StudioCommand("give")]
    public static void Give(string item, int amount = 1) { /* ... */ }
}
```

Se escribe `god off` o `give sword 3`. Los argumentos con espacios van entre comillas: `say "hola mundo"`.

- **Tipos de parámetro:** `string`, `bool` (`true/false/on/off/1/0/yes/no`), `int`, `long`, `float`, `double` y enums (sin distinguir mayúsculas). Los decimales llevan punto.
- **Parámetros opcionales** con valor por defecto.
- **Resultado:** lo que devuelve el método se imprime; si es `void`, sale `OK`. Si el comando lanza una excepción, se muestra el error sin romper la consola.
- Los comandos se descubren al arrancar. Si hay uno mal definido (no estático, tipo no soportado, nombre repetido) se avisa en la consola y en la ventana del Editor.
- **IL2CPP y stripping:** si el proyecto recorta código, añade `[UnityEngine.Scripting.Preserve]` al método para que no se elimine.
- El atributo `[StudioCommand]` se puede usar en **cualquier** build sin `#if`: vive en un ensamblado pequeño que siempre se compila. Solo la consola desaparece de producción.

Comandos incluidos: `help [comando]`, `clear`, `timescale [escala]`, `targetfps <fps>`, `gc` y `sysinfo` (dispositivo, sistema, GPU, memoria y pantalla).

### Ajustes

La consola funciona sin configurar nada. Para cambiar algo, pulsa **Create settings asset** en **Studio > QA and Debug > Debug Console** (queda en `Assets/_Project/Resources/StudioDebugConsole.asset`; tiene que estar dentro de una carpeta `Resources`). Se edita también en **Project Settings > Studio > Debug Console**.

| Ajuste | Para qué sirve |
| --- | --- |
| **Enabled** | Apaga la consola sin quitar el módulo. |
| **Toggle Key** | Tecla que abre y cierra (por defecto `BackQuote`). |
| **Show Toggle Button** | Botón Debug en pantalla. Siempre activo en móvil. |
| **Show Overlay When Closed** | FPS y memoria en una esquina con la consola cerrada. |
| **Show Stats** | FPS y memoria en la cabecera de la consola. |
| **Show Stack Traces** | Stack trace bajo los errores. |
| **Log Capacity** | Líneas que se guardan (50 a 10000). |
| **Height Percent** | Parte de la pantalla que ocupa (0.2 a 1). |
| **Ui Scale** | Tamaño de la interfaz. 0 lo calcula según los DPI. |

### Desde fuera del juego

Con el núcleo 0.8.0 o superior, **Studio > QA and Debug > Commands** (y la línea de comandos o un agente de IA a través del Unity CLI) ofrece `console.list` y `console.run`: listan y ejecutan comandos de esta consola en el juego que está en Play Mode, por ejemplo `console.run --args "line=\"quest-start find-the-key\""`. La línea también se escribe en la consola del juego para que se vea qué se hizo. Fuera de Play Mode, o con la consola desactivada, responden con un error claro. Ver [Comandos, CLI y MCP](../com.studio.tools/Documentation~/commands-and-cli.md).

### Por qué no está en producción

Todo el código de la consola está dentro de `#if UNITY_EDITOR || DEBUG`. En una build de producción el ensamblado `Studio.Runtime.Diagnostics` queda vacío, así que no hay nada que quitar a mano ni nada que ejecutar. Lo único con contenido que llega es el atributo y la clase de ajustes (unos pocos bytes), para que el código del juego compile igual en todas las builds. Detalles en la [arquitectura](../com.studio.tools/Documentation~/architecture.md) (ADR-006).

### Límites de esta versión

- Los comandos son métodos **estáticos**. Para tocar objetos de la escena, el comando busca lo que necesite (por ejemplo con `FindFirstObjectByType`).
- La consola se dibuja con IMGUI a propósito, para que funcione con el Input System nuevo o el antiguo y con cualquier pipeline. No hay gesto táctil; en móvil se usa el botón Debug.
- No hay envío remoto de logs ni consola por red.

## Estructura del paquete

```
Runtime/Attributes/   [StudioCommand]. Siempre compilado.
Runtime/Settings/     DebugConsoleSettings. Siempre compilado.
Runtime/              Consola, comandos, logs y UI. Solo Editor y builds de desarrollo.
Editor/               Módulo, ventana UI Toolkit y sección de Project Settings.
Tests/Editor/         Tests del tokenizador, comandos, servicio, buffer, filtros y estadísticas.
```
