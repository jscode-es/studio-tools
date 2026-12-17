# Studio Inventory

Módulo de Studio para Gameplay. Un inventario estándar para todos los juegos: objetos definidos como assets, una mochila limitada por huecos o por peso, objetos apilables, equipamiento y una pantalla lista para usar.

- Paquete UPM: `com.studio.inventory` (requiere el núcleo `com.studio.tools` 0.3.0 o superior y `com.unity.inputsystem`)
- Menú: **Studio > Gameplay > Inventory**
- Su código de juego se incluye en las builds.

![Ventana Inventory](Documentation~/images/inventory.png)

## Primeros pasos

1. Abre **Studio > Gameplay > Inventory**.
2. **Items**: escribe un nombre («Espada de hierro») y pulsa **New item**. Se crea el asset con el id `espada_de_hierro` (sin acentos ni espacios) y entra en la base de datos. Selecciónalo para rellenar icono, peso, tamaño de pila, rareza y categoría.
3. **The player**: selecciona al jugador y pulsa **Set up the selected player**. Añade el `Inventory`, la pantalla (Tab o I para abrirla) y, si el Save System está instalado, el guardado.
4. **Pickups** (necesita el Interaction System): elige un objeto, la cantidad y pulsa **Make the selected objects pickups**.

## Objetos

Cada objeto es un `ItemDefinition`:

| Campo | Para qué sirve |
|---|---|
| Id | Letras minúsculas, números, `_` y `-`. Se guarda en las partidas: **no lo cambies** cuando el juego ya se haya publicado. |
| Display Name, Description, Icon | Lo que ve el jugador. Sin icono se muestra la inicial del nombre. |
| Category, Rarity | Categoría y rareza (el color del marco). |
| Weight | Peso de una unidad. |
| Max Stack | Cuántos caben en una pila. 1 = no se apila. |
| Equip Slot | Dónde se equipa (por ejemplo `Weapon`). Vacío = no se puede equipar. |
| Value | Valor, para tiendas y botín. El inventario no lo usa. |

## El inventario

`Inventory` se pone en el jugador, en un cofre o en una tienda:

- **Slot Count**: huecos de la mochila. 0 = sin límite.
- **Max Weight**: peso máximo (mochila y equipo). 0 = sin límite. Puedes usar los dos límites a la vez, solo uno o ninguno.
- **Equipment Slots**: los sitios donde se equipa (Head, Body y Weapon por defecto).
- **Is Main**: marca el inventario del jugador. Es el que usan la pantalla, los comandos y las recogidas.
- **Starting Items**: objetos con los que se empieza.

Añadir devuelve cuántos caben: si no entra todo, entra una parte y el resto no se pierde, simplemente no se añade.

```csharp
var added = inventory.Add(potion, 7);                 // cuántos entraron
inventory.Remove(potion, 2);
if (inventory.Equip(sword, out var reason)) { ... }   // si no, "reason" dice por qué
inventory.Model.Move(0, 3);                           // mover, apilar o intercambiar huecos
inventory.Changed += () => Redraw();
```

## Pantalla

`InventoryView` construye su propio UI Toolkit y solo necesita un `UIDocument`. Con **Theme Sheet** asignado (el estilo del UI Kit) toma su aspecto. Para mover una pila: selecciónala, pulsa **Move** y haz clic en el hueco de destino (si es el mismo objeto se apila, si no se intercambian). `InventoryInput` abre y cierra con Tab, I o el botón select del mando, mueve la selección con las flechas o la cruceta y equipa con Enter o el botón sur.

## Integraciones opcionales

Sin dependencias duras: cada una existe solo si el otro paquete está instalado.

- **Interaction System**: `InventoryPickup` es un `Interactable` que mete un objeto en el inventario de quien lo usa. Si no cabe, se rechaza con «Inventory full» y el objeto se queda en el mundo.
- **Save System**: `InventorySaveState` guarda la mochila hueco a hueco y el equipo. Va junto a un `Saveable`. Si un objeto ya no existe o ya no cabe al cargar, se descarta y se avisa en la consola.
- **Debug Console**: comandos `give <id> [cantidad]`, `take <id> [cantidad]`, `clear`, `items` (lista los ids) y `bag` (qué lleva el jugador).

## Revisión de la base de datos

La ventana lista los objetos con un contador de avisos. Detecta ids vacíos, con caracteres no válidos o repetidos (solo se puede encontrar uno de los dos), objetos sin nombre o sin icono y equipo que se apila. También avisa de los objetos del proyecto que no están en la base de datos y de las entradas vacías.

## Arquitectura

- `InventoryModel` contiene todas las reglas con C# puro y tests: no usa objetos de Unity. `Inventory` lo envuelve para las escenas.
- Los objetos se buscan por id a través de `IItemInfo`, así que las reglas se prueban sin crear assets.
- La base de datos por defecto es el asset `StudioItemDatabase` de una carpeta `Resources`.
- Interaction, Save y Debug Console son ensamblados mínimos con `versionDefines`, sin referencias desde el núcleo del módulo. El editor alcanza los componentes opcionales por nombre.
