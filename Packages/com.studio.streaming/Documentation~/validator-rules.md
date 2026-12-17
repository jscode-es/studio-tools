# Reglas del validador de World Streaming

El validador de **Studio > World Building > World Streaming** (pestaña **Validator**) lee el `Streaming World`, los archivos de escena de las celdas y las Build Settings. Las celdas que están **abiertas en el editor** se inspeccionan además por dentro. Los errores (rojo) bloquean la build si el Build Manager está instalado; los avisos no.

| Regla | Gravedad | Qué detecta | Cómo arreglarlo |
|---|---|---|---|
| `CellSizeInvalid` | Error | El tamaño de celda es 0 o negativo. | Ponlo por encima de 0 en la pestaña **World**. |
| `NoLayers` | Error | El mundo no tiene capas. | Añade al menos una (por ejemplo `Base`). |
| `LayerRadiusInvalid` | Error | Una capa con radio de carga 0 o con radio de descarga menor que el de carga. | Haz el de descarga igual o mayor que el de carga. |
| `MaxConcurrentInvalid` | Error | Max concurrent loads es menor que 1: nada se cargaría nunca. | Ponlo en 1 o más. |
| `CellLayerInvalid` | Error | Una celda usa una capa que no existe (se borró la capa). | Borra esa celda o recrea la capa. |
| `DuplicateCell` | Error | La misma celda y capa está listada dos veces. | Quita una. |
| `CellSceneMissing` | Error | Una celda sin escena, o con una escena que ya no existe. | Vuelve a partir esa zona o asigna otra escena. |
| `CellNotInBuild` | Error | La escena de una celda no está activada en las Build Settings: en una build fallaría al cargar. | Actívala en **File > Build Profiles**, o parte la escena con la opción de añadirlas a la build. |
| `SceneUsedTwice` | Error | Una misma escena asignada a dos celdas: solo se puede cargar una vez. | Deja cada escena en una sola celda. |
| `LayerNameDuplicate` | Aviso | Dos capas con el mismo nombre (sin distinguir mayúsculas): el `Streaming Layer Tag` solo encuentra la primera. | Renombra una. |
| `LoadRadiusSmall` | Aviso | El radio de carga es menor que media celda: la celda donde estás puede no estar cargada. | Súbelo a media celda o más. |
| `NoCells` | Aviso | El mundo no tiene celdas todavía. | Parte una escena o un terreno en la pestaña **Split**. |
| `CellEnormous` | Aviso | El archivo de escena de una celda pesa más del límite (50 MB por defecto). | Usa celdas más pequeñas o más capas. Se cambia (o se apaga con 0) en **Project Settings > Studio > World Streaming**. |
| `CellEmpty` | Aviso | Una celda abierta no tiene ningún objeto: se carga para nada. | Quítala del mundo. |
| `ObjectCrossesCells` | Aviso | Un objeto de una celda abierta sobresale de ella más de la tolerancia (1 m por defecto): desaparece con la celda aunque se vea su otro extremo. | Divídelo en piezas, muévelo, o acepta que se vea cortado. |

## Notas

- Una escena cuenta como "en la build" solo si está **activada** en las Build Settings.
- Las reglas de contenido (`CellEmpty`, `ObjectCrossesCells`) solo miran las celdas **abiertas**: ábrelas en la pestaña **Map** antes de comprobar. No abre escenas por su cuenta.
- La vista previa de **Split the open scene** avisa además de los objetos que sobresalen y de las **referencias entre celdas** antes de crear nada.
