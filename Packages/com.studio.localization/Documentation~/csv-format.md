# Formato del CSV

La exportación escribe **un archivo por tabla**, pensado para que un traductor lo abra en una hoja de cálculo.

```
Key,en,es
menu.play,Play,Jugar
menu.quit,Quit,Salir
```

- La primera columna se llama siempre `Key` y contiene la clave.
- Hay una columna por idioma, con su código (`en`, `es`, `pt-BR`...).
- Los textos con comas, comillas o saltos de línea van entre comillas, como en cualquier CSV.
- El archivo se guarda en UTF-8 con marca de orden de bytes, para que Excel respete los acentos.
- Si tu hoja de cálculo solo abre bien los CSV con punto y coma (pasa en varios idiomas), elige **Semicolon** en **Separator** antes de exportar. Al importar, el separador se detecta solo: coma, punto y coma o tabulador.

## Importar

**Import into this table...** lee el archivo y muestra un informe **antes de escribir nada**:

- cuántos textos cambiarían y cuántos ya estaban igual;
- las columnas de idiomas que la tabla no tiene (se ignoran);
- las filas que se saltan: sin clave, claves repetidas (cuenta la primera) y claves que no existen en la tabla;
- los primeros cambios, con el texto de antes y el de después.

Después, **Apply** escribe los cambios en un solo paso que se puede deshacer con Edit > Undo.

Reglas que conviene conocer:

- **Una celda vacía nunca borra un texto** y tampoco crea uno. Para vaciar un texto, edítalo en la tabla.
- Las claves nuevas solo se crean si marcas **Create keys that are not in the table**.
- Los idiomas nuevos no se crean desde el CSV: añádelos antes en los ajustes de Localization de Unity.
- La clave se compara tal cual, sin cambiar mayúsculas: `Menu.Play` y `menu.play` son claves distintas.
