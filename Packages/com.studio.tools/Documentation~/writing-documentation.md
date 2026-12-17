# Documentar un módulo

Todo paquete de Studio tiene que estar documentado, y la documentación se ve dentro del editor en **Studio > Help > Documentation**. Cada ventana de Studio también tiene un botón **?** en la esquina que abre la documentación de su paquete. No hace falta código: el visor lee los archivos del paquete.

## Qué se muestra

El visor lista los paquetes `com.studio.*` instalados en el proyecto, agrupados por la categoría de sus herramientas. De cada paquete lee:

| Archivo | Para qué sirve |
|---|---|
| `README.md` | La página principal del paquete. Es obligatoria. |
| `Documentation~/*.md` | Páginas adicionales, en orden alfabético por nombre de archivo. |
| `CHANGELOG.md` | La última página del paquete. |
| `Documentation~/screenshots.json` | Las capturas que deben tomarse (ver más abajo). |

El título de cada página es su primer encabezado `# Título`. La documentación solo aparece para los módulos que están instalados y se actualiza junto con el paquete.

## Qué debe contar el README

1. Una frase que diga para qué sirve y quién lo usa.
2. El nombre del paquete, lo que necesita y dónde está en el menú.
3. Una captura de cada ventana.
4. **Primeros pasos**: los pasos numerados para hacer lo más habitual.
5. Cada concepto o ajuste importante, con una tabla cuando haya muchos campos.
6. Lo que la herramienta **no** hace, para que nadie lo busque.

Escribe en español y deja el código y los nombres de la interfaz en inglés.

## Formato Markdown que entiende el visor

Encabezados `#`, `##` y `###`; párrafos; listas con `-` y numeradas; **negrita**, *cursiva* y `código`; bloques de código entre tres comillas invertidas; citas con `>`; tablas; líneas `---` e imágenes `![texto](ruta)` en una línea propia. Un elemento de lista que sea solo un enlace a otra página `.md` del paquete se muestra como un botón que abre esa página. No se usa HTML.

## Capturas

1. Escribe la imagen en el README: `![Ventana Inventory](Documentation~/images/inventory.png)`. La ruta es relativa al archivo y la carpeta `Documentation~` no la importa Unity, así que los PNG no generan `.meta`.
2. Declárala en `Documentation~/screenshots.json`:

```json
{
  "shots": [
    {
      "image": "Documentation~/images/inventory.png",
      "menu": "Studio/Gameplay/Inventory",
      "width": 900,
      "height": 720
    }
  ]
}
```

   `menu` es el elemento de menú que abre la ventana (con `and` en lugar de `&` y `/`, como en `StudioMenuPaths`) y `width` y `height` el tamaño en puntos.
3. Abre **Studio > Help > Documentation** y pulsa **Capture screenshots**. Studio cierra el visor, abre cada herramienta, guarda su captura en el paquete y vuelve a abrir el visor. Mientras captura no muevas otras ventanas sobre el editor.
4. Revisa las imágenes y súbelas con el resto del paquete.

Una imagen que todavía no existe se muestra como un recuadro con su nombre, así que se puede escribir la documentación antes de tomar las capturas.

## Comprobación automática

Los tests del núcleo comprueban, para cada paquete `com.studio.*` instalado, que tiene un README y que toda captura declarada en `screenshots.json` aparece en alguna de sus páginas. Un módulo nuevo sin documentación hace fallar ese test.
