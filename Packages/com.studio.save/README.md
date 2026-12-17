# Studio Save System

Módulo de Studio para Gameplay. Da a todos los juegos la misma forma de guardar y cargar partidas, en lugar de reescribirla en cada proyecto.

- Paquete UPM: `com.studio.save` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > Gameplay > Save System**
- Ajustes: **Project Settings > Studio > Save System**
- Es **independiente**: su código de juego vive en el ensamblado `Studio.Runtime.Save` y se incluye en las builds. La ventana y las herramientas de editor no.

![Ventana Save System](Documentation~/images/save-system.png)

## Qué trae

- **Ranuras de guardado** (`slot`): cada una es un archivo. El nombre solo admite letras, dígitos, `_` y `-`, así que un nombre escrito por un jugador o un comando de consola no puede salirse de la carpeta.
- **Autosave** con rotación: guarda cada cierto tiempo (tiempo real, también en pausa) y reparte entre varias ranuras, reutilizando primero las vacías o dañadas y después la más antigua.
- **JSON con versión de datos** y **migraciones**: cuando tu juego cambia la forma de los datos, subes la versión y registras un paso de migración; las partidas antiguas se actualizan al cargar. Una partida hecha por una versión **más nueva** del juego se rechaza en lugar de romperla.
- **Escritura segura**: la partida se guarda en un archivo temporal, se lee de vuelta para comprobar que se puede cargar, y el archivo anterior pasa a ser una copia `.bak`. Si el archivo principal se daña, la carga usa la copia.
- **Cifrado opcional**: AES-256 con HMAC. Detecta archivos dañados o alterados. **No** protege frente a un jugador decidido: la contraseña viaja dentro del juego.
- **Saveable**: un componente con un ID único para que un objeto de la escena guarde su estado.
- **Ventana de editor** para ver, editar, duplicar y borrar partidas sin entrar en el juego, y para vigilar los IDs de la escena.
- **Comandos de Debug Console** (`save`, `load`, `wipe`, `slots`) si el proyecto tiene `com.studio.debug`.

## Empezar

1. (Opcional) **Project Settings > Studio > Save System > Create settings asset**. Se crea en `Assets/_Project/Resources/StudioSaveSettings.asset`. Sin él se usan los valores por defecto: versión de datos 1, JSON sin cifrar, sin autosave. **Tiene que estar en una carpeta `Resources`**, o el juego no lo cargará.
2. Añade el componente **Saveable** (*Studio > Save*) a los objetos que deben guardarse, y junto a él un componente de estado, por ejemplo **Saveable Transform** (guarda posición, rotación y escala, y respeta `CharacterController` y `NavMeshAgent`).
3. Guarda y carga desde tu código:

```csharp
using Studio.Runtime.Save;

StudioSave.Save("slot1", "Antes del jefe");   // etiqueta opcional
var result = StudioSave.Load("slot1");
if (!result.Success) Debug.LogWarning(result.Message);

foreach (var slot in StudioSave.ListSlots())  // para un menú "Cargar partida"
    Debug.Log($"{slot.Id} - {slot.Label} - {slot.SavedAtUtc}");

StudioSave.Autosave();                         // rota entre las ranuras de autosave
```

## Guardar datos de un objeto

Deriva de `SaveableState<T>` y ponlo junto a un `Saveable`. `T` es una clase `[Serializable]` con campos que el JSON de Unity pueda guardar (números, textos, bools, vectores, listas de ellos).

```csharp
[Serializable] public class HealthData { public float Current; }

public class SaveableHealth : SaveableState<HealthData>
{
    [SerializeField] private Health _health;

    protected override HealthData Capture() => new HealthData { Current = _health.Current };
    protected override void Restore(HealthData data) => _health.Current = data.Current;
}
```

Si un objeto tiene dos componentes de estado, sobrescribe `StateKey` en uno para que no choquen. `Saveable` guarda además si el objeto estaba activo.

## Guardar datos que no son de un objeto

Inventario, misiones, ajustes... implementa `ISaveSection` y regístrala al arrancar:

```csharp
public sealed class QuestLog : ISaveSection
{
    public string SectionKey => "quests";
    public string Capture() => JsonUtility.ToJson(_data);
    public void Restore(string json) => _data = JsonUtility.FromJson<QuestData>(json);
}

StudioSave.RegisterSection(new QuestLog());
```

Los objetos **creados durante la partida** no se pueden guardar con `Saveable` (solo se restauran objetos que existen en la escena). Guárdalos en una sección y vuelve a crearlos al restaurarla.

## Cambiar el formato de los datos (migraciones)

1. Sube **Data Version** en los ajustes (de 1 a 2, por ejemplo).
2. Registra un paso por cada versión que dejas atrás. Cada uno sube la partida **una** versión:

```csharp
StudioSave.RegisterMigration(1, file =>
{
    var block = file.FindSection("player");
    file.SetSection("player", Upgrade(block.Json));   // 1 -> 2
});
```

Si falta un paso, la carga falla con un mensaje claro. Registra las migraciones **antes** del primer `Load`.

## La ventana

**Studio > Gameplay > Save System**, con dos pestañas.

**Saves**: lista las partidas (más recientes primero) con su estado: *OK*, *Encrypted* (cifrada y sin contraseña configurada), *Newer version* o *Damaged*. Al seleccionar una puedes:
- **Duplicate** con otro nombre.
- **Delete** (pide confirmación; borra también la copia `.bak`).
- **Edit raw JSON**: modifica el archivo completo. Se comprueba y se lee de vuelta antes de reemplazar el archivo, y el anterior queda como copia. Las partidas muy grandes se editan directamente en la carpeta (**Open folder**).

**Scene**: lista los `Saveable` de las escenas abiertas y marca los que no tienen ID o lo comparten con otro. **Fix ids** da un ID nuevo a esos objetos (con Undo). Hazlo también si instancias varias veces un prefab con `Saveable`: cada instancia necesita su propio ID.

El **inspector** de `Saveable` muestra los componentes que se guardarán y avisa de IDs que faltan o se repiten. Cambiar un ID a mano o con *Regenerate id* hace que las partidas ya guardadas no encuentren ese objeto.

## Comandos de Debug Console

Si el proyecto tiene `com.studio.debug` 0.1.0 o superior, se añaden solos (ensamblado opcional `Studio.Runtime.Save.DebugCommands`):

| Comando | Qué hace |
|---|---|
| `save [ranura]` | Guarda (por defecto `quick`) |
| `load [ranura]` | Carga |
| `wipe [ranura]` / `wipe all` | Borra una ranura, o todas |
| `slots` | Lista las ranuras |

## Dónde se guardan las partidas

En `Application.persistentDataPath/<carpeta>/` (carpeta `Saves` por defecto), archivos `<ranura>.sav` con su copia `.bak`. En la ventana, **Open folder** abre esa carpeta.

## Comprobación previa a la build

Aporta una comprobación al Build Manager: error si el cifrado está activo con la contraseña vacía o si los ajustes están fuera de `Resources` con el cifrado activo (el juego guardaría sin cifrar), y error por cada `Saveable` sin ID o con ID repetido en las escenas abiertas.

## Qué protege el cifrado y qué no

El cifrado de las partidas (**AES-256 con HMAC**) sirve para dos cosas:

- **Frenar la edición casual.** Un jugador que abre el archivo con un editor de texto o de hexadecimal no ve el JSON ni puede cambiar un número a mano.
- **Detectar archivos dañados o alterados.** Si un solo byte cambia, la partida se rechaza en lugar de cargarse a medias.

**No protege frente a un jugador decidido.** La contraseña tiene que estar dentro del juego para poder abrir las partidas, así que quien desmonta el juego puede sacarla y cifrar o descifrar partidas a su gusto. Eso es así con cualquier cifrado de una partida local, no es un fallo de esta implementación.

Por eso:

- No guardes en una partida nada que no puedas permitirte que el jugador cambie, y no confíes en ella para decidir compras ni progresos de un juego con servidor: valídalos en el servidor.
- Usa una contraseña larga y propia de cada juego (la comprobación previa avisa si está vacía o es corta), pero no la trates como un secreto.
- Si el juego tiene partidas compartidas o competitivas, el cifrado local no basta: hace falta validación en el servidor.

## Límites conocidos

- El cifrado solo frena la edición casual de partidas (ver la sección «Qué protege el cifrado y qué no»).
- Solo se restauran los objetos que existen en la escena con el mismo ID. Los ID ausentes se avisan como *warnings* al cargar.
- Una carga no recarga escenas: cargar la escena correcta antes de `Load` es cosa del juego (la ranura guarda el nombre de la escena para que puedas hacerlo).
- Los datos de cada objeto usan `JsonUtility`: sin diccionarios ni tipos polimórficos.

## Tests

Tests de EditMode en `Tests/Editor`: nombres de ranura, cifrado, serialización, migraciones, servicio completo (guardar, cargar, copia de seguridad, versiones, cifrado, duplicar, borrar, eventos), rotación de autosave, validación de IDs, y objetos de escena (`Saveable`, `SaveableTransform`, `SceneEntityProvider` y la reparación de IDs).
