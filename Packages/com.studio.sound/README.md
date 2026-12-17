# Studio Sound

Módulo de Studio para audio. Incluye el **Audio Manager**.

- Paquete UPM: `com.studio.sound` (requiere el núcleo `com.studio.tools` 0.4.0 o superior)
- Menú: **Studio > Audio > Audio Manager**
- Ajustes: **Project Settings > Studio > Audio Manager**
- Es **independiente**: no depende de ningún otro paquete. Su código de juego vive en el ensamblado `Studio.Runtime.Sound` y se incluye en las builds.

![Ventana Audio Manager](Documentation~/images/audio-manager.png)

## Qué resuelve

Todos los proyectos reproducen el sonido igual, sin reinventar el sistema cada vez: un asset por sonido, un único punto de entrada y buses de mezcla estándar.

## Sound Event

Un **Sound Event** es un asset que describe un sonido, no un clip:

- **Clips**: una o varias variaciones. En cada reproducción se elige una, y por defecto nunca se repite la anterior.
- **Volumen y pitch** como rango: en cada reproducción sale un valor aleatorio entre mínimo y máximo.
- **Bus**: Music, SFX, Ambience o UI.
- **Loop**, **2D/3D** (spatial blend), distancias mínima y máxima, **prioridad** y **cooldown** (segundos que deben pasar para poder repetirlo).

Se crea con **Assets > Create > Studio > Audio > Sound Event**, o más rápido con **New from selected clips** (ver abajo).

## Reproducir desde código

```csharp
using Studio.Runtime.Sound;

StudioAudio.Play(footstep);                          // 2D, una línea
StudioAudio.Play(explosion, transform.position);     // en un punto del mundo
var handle = StudioAudio.Play(engine, transform);    // sigue a un objeto
handle.Stop(0.5f);                                   // con fundido de salida

StudioAudio.PlayMusic(levelTheme);                   // crossfade desde la música actual
StudioAudio.StopMusic(2f);

StudioAudio.SetBusVolume(SoundBus.Music, 0.5f);      // slider del menú de opciones
StudioAudio.SetBusMuted(SoundBus.Sfx, true);
StudioAudio.SaveVolumes();                           // se restauran la próxima vez
```

No necesita configuración ni objetos en la escena: la primera llamada crea el pool de fuentes. **Solo suena en Play Mode y en builds**; en el Editor sin jugar, `Play` devuelve un handle inválido y no hace nada.

Las asmdef de tu juego deben referenciar `Studio.Runtime.Sound` (el ensamblado es auto-referenciado, así que el código en `Assembly-CSharp` ya lo ve).

### Sound Emitter

El componente **Studio > Audio > Sound Emitter** reproduce un Sound Event sin escribir código: al empezar, al activarse o llamando a `Play()` desde un UnityEvent. Puede seguir al objeto y detener el sonido al desactivarlo.

## Pool, prioridad y buses

- El pool crece hasta **Max Voices** (32 por defecto). Cuando está lleno, un sonido nuevo **sustituye al menos importante** (mayor número de prioridad, luego el más bajo de volumen, luego el más antiguo). Nunca se sustituye uno más importante que el nuevo: en ese caso el sonido nuevo no suena.
- Cada bus tiene su volumen y su silencio, más un volumen **master**. Los cambios afectan también a los sonidos que ya están sonando.
- Opcionalmente cada bus se enruta a un **grupo de AudioMixer** (por ejemplo para añadir efectos). Sin ajustes, se reproduce directamente.

## Música

`PlayMusic` hace un **crossfade de potencia constante** entre la pista actual y la nueva (1,5 s por defecto; se cambia en los ajustes o por llamada). Volver a pedir la pista que ya suena no hace nada. Usa el volumen medio del rango del evento y su opción de loop, y siempre el bus Music.

## Ventana Audio Manager

- **Sound Events**: lista con buscador y filtro por bus. Al elegir uno, **Play** lo reproduce y **Play x5** lo reproduce cinco veces seguidas, con sus variaciones y rangos aleatorios, para oír si se repite. Debajo, el inspector para ajustarlo en el momento. La escucha ignora el volumen del bus.
- **Live mixer**: sliders de master y buses para equilibrar mientras el juego corre (solo en Play Mode).
- **New from selected clips**: selecciona clips en la ventana Project. Las variaciones (`footstep_01`, `footstep_02`...) de una misma carpeta se agrupan en un evento `SE_Footstep` junto a los clips. El bus se deduce del nombre de la carpeta (`Music`, `Ambience`, `UI`; el resto es SFX) y Music y Ambience salen con loop. Solo crea assets nuevos.
- **Problems**: valida todos los eventos del proyecto.

### Validación

| Regla | Gravedad | Corrección automática |
| --- | --- | --- |
| Evento **sin clips**. | Error | No. |
| Huecos vacíos en la lista de clips. | Warning | No. |
| Clip **largo (10 s o más) en Music o Ambience sin Streaming**: carga todo en memoria. | Warning | Poner Load Type en Streaming. |
| Clip **corto en SFX o UI con Streaming**: añade latencia y lecturas de disco. | Warning | Poner Compressed In Memory. |
| Clip **estéreo en SFX**: el doble de memoria y no se puede posicionar en 3D. | Warning | Activar Force To Mono. |

Las correcciones cambian el importador del clip y lo reimportan; **no se pueden deshacer con Undo**. **Fix all** pide confirmación. Se aplican a la configuración por defecto del importador: si un clip tiene una anulación por plataforma, esa tiene prioridad.

La validación se hace de una vez, no por fases: en proyectos con miles de clips puede tardar un momento.

## Comprobación previa a la build

Si el [Build Manager](../com.studio.build/README.md) está instalado, valida los Sound Events antes de cada build de un perfil con **Run pre-build checks** activado. Un evento sin clips **detiene** la build; los avisos de importación solo se cuentan en el informe.

## Ajustes

Los ajustes son **opcionales**. Sin ellos se usan 32 voces, 1,5 s de crossfade, todos los buses a volumen máximo y sin mezclador. En **Project Settings > Studio > Audio Manager** puedes crear el asset `StudioAudioSettings` (en `Assets/_Project/Resources`, para que el juego pueda cargarlo) y cambiar el máximo de voces, el crossfade y, por bus, el volumen por defecto y el grupo de mezclador.

Los volúmenes guardados con `SaveVolumes()` usan `PlayerPrefs` (claves `Studio.Audio.*`) y tienen prioridad sobre el volumen por defecto del asset hasta que llames a `ResetVolumes()`.

## Avisos en el Inspector

**Sound Emitter** avisa cuando no tiene Sound Event (Play no haría nada) o cuando el Volume Scale es 0. Se actualiza solo. Necesita el núcleo 0.7.0 (`StudioInspector`).

## Limitaciones conocidas

- No hay pausa por bus ni reverb/zonas de ambiente: el ambiente se resuelve con eventos en loop del bus Ambience.
- La escucha en el Editor usa una fuente de audio oculta; si el sonido del Editor está silenciado, no se oye.
