# Reglas del validador de render

Cómo decide cada aviso el validador de render, para que puedas fiarte de él (o ignorarlo con criterio).

## Qué lee

- Todos los `Renderer` de las escenas cargadas (también los desactivados) y sus materiales compartidos.
- Las luces activas de esas escenas, con su modo de bake (*Realtime*, *Baked*, *Mixed*).
- Los ajustes de render de la escena activa (modo de luz ambiente y skybox).
- Si lo marcas, todos los materiales dentro de `Assets`.

No modifica nada ni ejecuta la escena. Los materiales y mallas se leen una vez aunque los usen muchos objetos.

## Shader roto

Un material tiene el shader roto si no tiene shader, si el shader no está soportado en esta máquina o si Unity lo ha sustituido por `Hidden/InternalErrorShader`. Es un **error** porque el material se ve rosa. No se comprueban los demás avisos de ese material.

## Shader del pipeline antiguo

Solo si el proyecto renderiza con URP (el asset de render pipeline activo es de tipo Universal). Se consideran del pipeline antiguo `Standard`, `Standard (...)`, `Legacy Shaders/*`, `Mobile/*`, `Nature/*` y `Particles/Standard*`. Los shaders `Universal Render Pipeline/*`, de Shader Graph, `Sprites/*`, `UI/*` y TextMeshPro no se avisan. Se puede apagar en los ajustes.

## Slot de material vacío

Un `Renderer` con un hueco sin material (por ejemplo, un modelo con tres submallas y dos materiales).

## Luces en tiempo real

Se cuentan las luces activas con modo *Realtime* que no sean direccionales (el sol casi siempre es en tiempo real y no cuenta), por escena. Se avisa cuando hay **más** que el límite; con 0 el aviso se desactiva. Las luces de las escenas cargadas de forma aditiva se cuentan en la suya.

## Luces con sombras

Se cuentan las luces activas *Realtime* o *Mixed* con sombras distintas de *No Shadows*, por escena. Una luz *Baked* no proyecta sombras en tiempo real, así que no cuenta.

## Malla estática sin UVs de lightmap

Se avisa de un `MeshRenderer` cuando:

1. el objeto tiene **Contribute GI** en *Static* y recibe lightmaps (*Receive Global Illumination: Lightmaps*), y
2. su malla es un asset del proyecto (no una malla integrada de Unity ni generada por código) y
3. la malla no tiene el segundo canal de UV (`TexCoord1`).

La solución habitual es activar **Generate Lightmap UVs** en el modelo. Las mallas integradas y las generadas por código no se avisan porque no se pueden juzgar desde el asset.

## Falta el bake

La escena tiene luces *Baked* o *Mixed* y Unity no tiene datos de iluminación guardados para ella (`Lightmapping.GetLightingDataAssetForScene`). Una escena solo con luces *Realtime* no necesita bake.

## Falta el skybox

La luz ambiente de la escena activa viene del skybox pero no hay material de skybox asignado. Los ajustes de render pertenecen a la escena activa, así que solo se comprueba esa.

## Base Map vacío

Opcional. Un material con `_BaseMap` (o `_MainTex`) sin textura. Está apagado por defecto porque un color liso es completamente normal.

## Límites

Es un análisis estático de lo que hay en las escenas abiertas: no sabe qué cámaras ven qué luces ni cuántas luces afectan a la vez a un mismo objeto. Úsalo como red de seguridad antes de la build, no como sustituto del Frame Debugger.
