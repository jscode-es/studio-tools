# Reglas del validador

Cómo decide cada aviso el validador de Animator Controllers, para que puedas fiarte de él (o ignorarlo con criterio).

## Qué lee

Capas, estados, subestados, transiciones (de estado, de *Any State* y de entrada) y blend trees, directamente de los assets del controller. Solo mira controllers dentro de `Assets`. No ejecuta nada.

## Alcanzable

Un estado es alcanzable si se llega a él desde un estado inicial (el estado por defecto y los destinos de las transiciones de entrada), o desde una transición de *Any State*, siguiendo transiciones que no estén silenciadas. Una transición hacia un subestado cuenta como llegar a su estado por defecto y a los destinos de sus transiciones de entrada. Las transiciones que salen de un subestado se tratan como si salieran de cualquiera de sus estados. Es una aproximación: prefiere no avisar a avisar de más.

## Condiciones imposibles

Se comprueban parámetro a parámetro dentro de una misma transición:

- Bool y Trigger: `true` y `false` a la vez.
- Float: el mayor de los `Greater` debe ser menor que el menor de los `Less`.
- Int: además tiene que haber un número entero entre los límites que no esté excluido por un `NotEqual`.
- Con `Equals`: todos los valores deben coincidir, no estar excluidos y caber entre los límites.

## Parámetros

Un parámetro cuenta como usado si lo emplea una condición, el parámetro de velocidad, espejo, tiempo o desfase de ciclo de un estado, o un blend tree (el de 1D, los dos de 2D o los directos). Los parámetros que solo cambia el código aparecen como «sin usar»: es un aviso, no un error.

## Bucle según el nombre

El nombre del estado se divide en palabras (`RunJump_01` es `run`, `jump`). Si solo hay palabras de estado continuo (`idle`, `walk`, `run`, `sprint`, `swim`, `crouch`...) se espera bucle; si solo hay de acción puntual (`jump`, `attack`, `hit`, `die`, `roll`, `reload`...) se espera que no lo haga. Con palabras de los dos tipos, o de ninguno, no se opina.

Para cambiar el bucle de un clip de un FBX usa la importación por lotes (o el inspector del modelo); un clip `.anim` se cambia en su propio inspector.
