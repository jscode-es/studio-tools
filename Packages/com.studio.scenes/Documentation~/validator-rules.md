# Reglas del validador de Scenes

El validador de **Studio > Project > Scenes** (pestaña **Validator**) lee los grupos, el Bootstrap, las escenas persistentes y las Build Settings. Los errores (rojo) bloquean la build si el Build Manager está instalado; los avisos y la información no.

| Regla | Gravedad | Qué detecta | Cómo arreglarlo |
|---|---|---|---|
| `GroupWithoutMain` | Error | Un grupo sin escena principal: no se puede cargar. | Elige la escena principal en el grupo. |
| `SceneFileMissing` | Error | Un grupo, el Bootstrap o las escenas persistentes usan una escena que ya no existe (se movió, renombró o borró). | Vuelve a elegir la escena en el grupo o en **Setup**. |
| `SceneNotInBuild` | Error | Una escena que usa un grupo, el Bootstrap o las persistentes no está activada en las Build Settings: en una build fallaría al cargar. | **Sync Build Settings...** en la pestaña **Build Settings**. |
| `DuplicateGroupId` | Error | Dos grupos con el mismo id (sin distinguir mayúsculas): solo el primero se carga por nombre. | Cambia el id de uno. |
| `GroupBadId` | Aviso | Un id con caracteres que no son letras, números, `-` o `_` (por ejemplo, espacios): la Debug Console no puede escribirlo. | Cambia el id del grupo. |
| `DuplicateSceneInGroup` | Aviso | Una escena repetida en un grupo, o la principal repetida como aditiva. | Quita la repetición. |
| `BuildEntryFileMissing` | Aviso | Las Build Settings listan una escena que ya no existe. | Quítala de **File > Build Profiles**. |
| `BootstrapNotFirst` | Aviso | El Bootstrap está en la build pero no es la primera escena: la build no empezaría con él. | **Sync Build Settings...** lo pone primero. |
| `NoStartGroup` | Información | Hay grupos y Bootstrap, pero no hay grupo inicial en los ajustes. | Elígelo en **Setup**, o en el componente `Scene Bootstrap`. |
| `SceneInNoGroup` | Información | Una escena que ningún grupo ni el Bootstrap usa. Solo se muestra si lo activas en **Project Settings > Studio > Scenes**. | Normal en escenas de prueba. |

## Notas

- Una escena cuenta como "en la build" solo si está **activada** en las Build Settings.
- El validador solo mira las escenas de la carpeta `Assets`.
- No abre las escenas: no comprueba objetos ni referencias dentro de ellas, solo qué escenas hay y cómo se conectan.
