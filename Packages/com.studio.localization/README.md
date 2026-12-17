# Studio Localization

Módulo de Studio para Localization. Una forma común de traducir textos en todos los juegos del estudio, construida **encima del paquete oficial de Unity** (`com.unity.localization`): Unity aporta las tablas, los idiomas y el cambio de idioma en tiempo real, y Studio añade lo que le falta para trabajar con traductores y para no olvidarse de nada.

- Paquete UPM: `com.studio.localization` (requiere el núcleo `com.studio.tools` 0.4.0 o superior y `com.unity.localization`, que se instala solo como dependencia)
- Menú: **Studio > Localization > Localization**
- La parte de juego (selector de idioma, componentes de interfaz) se incluye en las builds. Las herramientas del editor no.

![Ventana Localization](Documentation~/images/localization.png)

## Primeros pasos

1. Crea tus idiomas y tus tablas con las herramientas de Unity: **Project Settings > Localization** (idiomas) y **Window > Asset Management > Localization Tables** (tablas de texto).
2. Abre **Studio > Localization > Localization**. Si todavía no hay tablas, la ventana lo dice y te lleva a los ajustes.
3. **Languages**: mira qué porcentaje está traducido en cada idioma y qué textos faltan o están vacíos. Pulsa un texto para seleccionar su tabla.
4. **CSV**: exporta una tabla, mándala al traductor e impórtala cuando vuelva (ver [formato del CSV](Documentation~/csv-format.md)).
5. En la escena: pon `Localized UI Text` junto al `UIDocument` y asigna una clave a cada texto de la interfaz.

## La ventana

| Pestaña | Para qué sirve |
|---|---|
| Languages | Porcentaje traducido por idioma, claves **missing** (sin entrada) y **empty** (entrada vacía), con filtro por idioma. |
| Keys | Buscador de claves: busca en la clave y en todos los textos, con filtro por tabla. **Find unused keys** revisa escenas, prefabs, assets y scripts y marca las claves que nadie usa. |
| CSV | Exportar una tabla o todas, e importar con un informe de lo que cambiaría antes de escribir nada. Se puede deshacer con Edit > Undo. |
| Scene texts | Busca en las escenas abiertas los textos escritos a mano: uGUI y TextMeshPro sin `Localize String Event`, y etiquetas de UI Toolkit escritas en un UXML que ningún `Localized UI Text` cubre. |

Las claves sin usar se buscan leyendo texto: una clave que se construye en código (`"menu_" + nombre`) puede parecer sin usar aunque se use. Por eso la ventana dice «parece sin usar» y nunca borra nada.

## Textos de UI Toolkit

`Localized UI Text` (menú **Add Component > Studio > Localization**) va junto al `UIDocument`. Cada entrada tiene:

- **Element Name**: el *Name* del elemento en el UXML (un `Label`, un `Button` o cualquier elemento con texto).
- **Text**: la tabla y la clave, con el selector de Unity.

El texto se actualiza solo cuando cambia el idioma, y también si la pantalla se reconstruye. Con el UI Kit de Studio funciona igual: es UI Toolkit normal.

```csharp
// También por código:
var text = GetComponent<LocalizedUiText>();
text.Add("play-button", new LocalizedString("UI", "menu.play"));
```

## Selector de idioma

`LanguageSelector` cambia el idioma y **lo recuerda** entre sesiones (por defecto en PlayerPrefs; se puede cambiar con `LanguageSelector.Store`). Al arrancar el juego restaura el idioma guardado.

```csharp
foreach (var language in LanguageSelector.GetAvailable()) { /* language.Code, language.Name */ }
LanguageSelector.TrySet("es");        // también acepta "es-ES"; false si no existe
LanguageSelector.Cycle();             // el siguiente idioma de la lista
LanguageSelector.Changed += code => Debug.Log(code);
```

`Language Dropdown` convierte un `DropdownField` del UXML en un selector listo: lista los idiomas, muestra el actual y cambia el juego al elegir otro.

## Integraciones opcionales

Existen solo si el otro paquete está instalado.

- **Save System** (`com.studio.save`): `Language Save State`, junto a un `Saveable`, guarda el idioma en la partida, así que cargar una partida devuelve el idioma en que se hizo. Sin él, el idioma se sigue recordando entre sesiones.
- **Debug Console** (`com.studio.debug`): `lang` lista los idiomas o cambia a uno (`lang es`) y `missing-keys [tabla] [idioma]` lista las claves sin traducir. Sin tabla, revisa las que usan los `Localized UI Text` activos.
- **Build Manager**: la comprobación previa avisa (nunca bloquea) de los idiomas incompletos.

## Qué no hace

- No sustituye al paquete de Unity: las tablas, los idiomas, los textos con variables (Smart Strings) y los assets traducidos se crean con las herramientas de Unity.
- No traduce de forma automática.
- No importa Google Sheets ni XLIFF (Unity ya los trae); aquí solo CSV.
- No detecta textos de UI Toolkit creados por código, ni las claves de las tablas de assets (imágenes, audio).

## Más información

- [Formato del CSV](Documentation~/csv-format.md)
