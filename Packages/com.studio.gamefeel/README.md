# Studio Game Feel

Módulo de Studio para Gameplay. Son las cosas pequeñas que hacen que un golpe se sienta como un golpe: la cámara tiembla y el juego se detiene un instante. Sirve para que todos los juegos del estudio tengan el mismo sistema, en vez de que cada uno escriba su propio temblor de cámara y su propio `Time.timeScale = 0`.

- Paquete UPM: `com.studio.gamefeel` (requiere el núcleo `com.studio.tools` 0.7.0 o superior; no depende de ningún otro paquete)
- Menú: **Studio > Gameplay > Game Feel**
- El temblor, el hit-stop, los presets y el disparador se incluyen en las builds. La ventana y los avisos del Inspector no.

![Ventana Game Feel](Documentation~/images/game-feel.png)

## Primeros pasos

1. Abre **Studio > Gameplay > Game Feel**. En la sección **1. The camera** pulsa **Add a Camera Shaker...** con la cámara seleccionada (o la principal).
2. En la sección **2. Presets** pulsa **Create example presets**: crea *Light Hit*, *Heavy Hit*, *Explosion* y *Slow Motion* en `Assets/_Project/GameFeel`.
3. Pulsa Play. En la sección **3. Try it** mueve los deslizadores y prueba **Shake** y **Hit-stop**.
4. Desde tu código: `GameFeel.Shake(0.4f)`, `GameFeel.HitStop(0.08f)` o `GameFeel.Play(preset)`.

## Temblor de cámara

`CameraShaker` usa el modelo de **trauma**: cada golpe suma trauma (de 0 a 1), que baja con el tiempo; el temblor crece con el cuadrado del trauma, así que un golpe suave apenas se nota y uno fuerte sacude la cámara. Valores orientativos: golpe ligero 0,2; golpe fuerte 0,5; explosión 0,8.

| Ajuste | Para qué sirve |
|---|---|
| **Max Offset** | Hasta dónde se desplaza la cámara con fuerza máxima, en metros (ejes locales respecto a su padre). |
| **Max Angle** | Hasta cuántos grados gira: pitch, yaw y roll. |
| **Frequency** | Lo nerviosa que es la sacudida. |
| **Decay** | Trauma que se pierde por segundo (1,5 por defecto). |
| **Exponent** | Potencia de la curva (2 por defecto). |
| **Seed** | Otra secuencia, para que dos cámaras no tiemblen igual. |

**Se aplica solo al renderizar.** El componente mueve la cámara justo antes de dibujarla y la devuelve a su sitio justo después. Ningún otro script ve nunca el temblor: una cámara que sigue al jugador, un script de mirada o Cinemachine siguen trabajando con la posición real. Funciona con el pipeline integrado y con URP o HDRP. El temblor sigue durante un hit-stop, que es justo cuando debe verse.

## Hit-stop y cámara lenta

`GameFeel.HitStop(segundos, velocidad)` congela el juego (velocidad 0) o lo ralentiza unos segundos **de tiempo real**, y devuelve la velocidad que tenía. `GameFeel.SlowMotion(segundos, 0.25f)` es lo mismo con un nombre más claro. Alrededor de 0,05 a 0,12 s se siente como un golpe; más de 0,3 s parece que el juego se ha colgado.

- Dos golpes seguidos no se cortan entre sí: dura lo que dure el más largo y va tan lento como el más lento.
- Con el juego en pausa (`Time.timeScale` a 0) no hace nada, para que un hit-stop no pueda quitar la pausa.
- Si otro código cambia `Time.timeScale` mientras dura (un menú de pausa), el hit-stop suelta el control en vez de pisar ese valor.
- Usa `Time.timeScale`, así que las físicas y las animaciones se paran con él; lo que use `unscaledDeltaTime` (la interfaz) sigue.

## Presets

`GameFeelPreset` (**Assets > Create > Studio > Game Feel > Preset**) guarda un temblor y un hit-stop con nombre, para que todos los golpes del mismo tipo se sientan igual. `GameFeel.Play(preset)` o `preset.Play()` lo ejecutan.

`GameFeelTrigger` sirve para no escribir código: conecta un UnityEvent (un evento de animación, un botón, el *On Interacted* de un interactuable) a `Play()` con el preset elegido, o marca *Play On Enable* en un prefab de explosión.

## Debug Console

Con el paquete Debug Console instalado hay dos comandos: `shake [trauma]` y `hitstop [segundos] [velocidad]`.

## Límites de esta versión

- El temblor es de cámara; no hay temblor de interfaz ni vibración de mando.
- No hay destello de pantalla ni distorsión: eso depende del pipeline de render y se hace mejor con el módulo Rendering.
- Solo mueve y gira la cámara, y no toca el campo de visión.

## Estructura del paquete

```
Runtime/   ShakeMath, HitStopTimer (puros), CameraShaker, HitStopper, GameFeel, GameFeelPreset, GameFeelTrigger
Runtime/DebugCommands/   shake y hitstop para la Debug Console (solo con ese paquete)
Editor/    ventana, avisos del Inspector, preparación de la cámara y presets de ejemplo
Tests/     matemática del temblor, reloj del hit-stop, presets y avisos
```
