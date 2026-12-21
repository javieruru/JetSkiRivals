# Créditos de recursos 3D (estado: CANDIDATOS, ninguno descargado ni importado todavía)

| Recurso | Autor | Enlace | Licencia (verificada en la ficha) | Estado | Notas |
|---|---|---|---|---|---|
| Modular Wooden Pier | Rico Cilliers | https://polyhaven.com/a/modular_wooden_pier | CC0 | Descargado (FBX 1k + texturas PNG 1k), importado y probado en escena Bahia | Assets/Art/Pier. 85K tris: falta LOD/optimización para Android |
| Coast Rocks 01 | Rico Cilliers, Rob Tuytel | https://polyhaven.com/a/coast_rocks_01 | CC0 | Encontrado | 1M tris: requiere decimar/LOD para Android |
| Jet Ski (RWB) | KnightOwl | https://sketchfab.com/3d-models/jet-ski-rwb-5091bd9321cc420cabad353e98178c69 | CC BY 4.0 | Encontrado | 36.7k tris. Atribución obligatoria. Descarga puede exigir login en Sketchfab |
| Life Vest / Life Jacket (low poly) | Akimkhan | https://sketchfab.com/3d-models/life-vest-life-jacket-low-poly-f1e8b0bb85dd4abe866e2c8de7a91e95 | CC BY | Encontrado | Derivado de obra de @DPMA: licencia del original SIN verificar |
| Yacht | Sergei | https://sketchfab.com/3d-models/yacht-0dd451f295d049cea20c17d3ffa87ee3 | CC BY | Encontrado | 8.5k tris |
| Palm Tree Realistic | 00amza | https://sketchfab.com/3d-models/palm-tree-realistic-ced3b31f14f940d0b7480a83e6f8c9c0 | CC BY | Encontrado | 1.8k tris |
| Jet Ski 01 Red Generic (alternativa PAGA) | Eight Vertexx | https://assetstore.unity.com/packages/3d/vehicles/sea/jet-ski-01-red-generic-hdrp-urp-textures-383726 | Unity Asset Store EULA | No comprado | US$ 39.40; requiere cuenta Unity |
| Mixamo | Adobe | https://helpx.adobe.com/la/creative-cloud/faq/mixamo-faq.html | NO VERIFICADA (la página devolvió 403) | Pendiente | Revisar términos en navegador antes de usar |
| Free Jet-Ski (UNDERPOLY) | UNDERPOLY | https://sketchfab.com/3d-models/underpoly-free-jet-ski-trailer-c9e324b0a9284904b4a442080fc2a6ef | NO VERIFICADA (demo gratuita) | Candidato alternativo | ~29k tris |

Pendiente: piloto con bermudas (MPFB/Mixamo), segunda moto para comparar, boyas y rampas.


## Recursos integrados (probados en Windows)

| Recurso | Autor / origen | Licencia | Cambios hechos |
|---|---|---|---|
| Moto de agua **MAREA R300** (`MAREA_R300.fbx`, Assets/Art/JetSki/Marea) | Archivo que aportó el usuario (Descargas). El archivo no trae autor ni licencia en sus metadatos. | **NO VERIFICADA.** Pendiente: que el usuario confirme de dónde la bajó y con qué licencia (antes de publicar el juego fuera de uso personal). | Se borró el «suelo de estudio»; se omitió el cordón espiral (61.440 tris); se fusionó por material (11 materiales URP «Marea_01..11») y se generaron 3 LOD por agrupación de vértices (227k / 49k / 12k tris). La pintura toma el color del equipo. |
| Moto de agua `model.glb` (Assets/Art/JetSki/Entrada) — **ya no se usa en el juego** | Archivo que aportó el usuario (Descargas). La etiqueta interna del archivo dice `3dassets.dev ingest`; no se encontró su ficha individual en ese sitio. | El catálogo de 3dassets.dev declara **CC0 1.0 para todo** (https://3dassets.dev/license), pero **no pude verificar la licencia de este modelo concreto ni su autor**. Pendiente: que el usuario confirme de dónde lo bajó. | 10 320 triángulos, 6 piezas con color plano (casco, capó, asiento, franja, metal, parabrisas), sin texturas. Se sustituyen los materiales por URP Lit; capó y franja toman el color del equipo (azul, naranja, verde, rojo) por código. |
| Universal Base Characters [Standard] (Superhero_Male, Superhero_Female, ojos, cejas, peinados Buzzed / BuzzedFemale / SimpleParted / Long / Buns, barba, texturas de piel clara y oscura) | Quaternius, https://quaternius.itch.io/universal-base-characters | CC0 1.0 | Cuerpos masculino y femenino, ojos, cejas, peinados, barba y texturas; el color de piel y de pelo se aplica con un tinte por código. Gorra, casco, vincha y lentes también son mallas **generadas por código** a partir del cráneo del piloto. Chaleco salvavidas y bermudas son mallas **generadas por código** a partir del cuerpo; el estampado es procedural. Pose por IK (`RiderIK.cs`). |
| Modular Wooden Pier | Rico Cilliers (Poly Haven), https://polyhaven.com/a/modular_wooden_pier | CC0 | Texturas 1k, caja de colisión simple |
| Agua, cielo, estrellas, nubes, olas, partículas, menús, botones, iconos, **música** (3 temas: menú, día, noche) y sonidos (motor con aceleración, turbina, turbo, petardeo, chapoteo, cuenta atrás, meta, oleaje, clics, hover, monedas) | Generados por código: shaders `JSRWater/JSRSky/JSRParticle`, `UiKit.cs`, `GameAudio.cs`, `GameMusic.cs` (síntesis, sin samples ni bibliotecas de audio) | Propios | No usan archivos ni bibliotecas externas: sin licencias que atribuir. |
| Circuitos: boyas cónicas, puertas, arco inflable de salida, islas, palmeras, arcos de roca, acantilados con cascadas, yates, veleros, casas mediterráneas, cipreses, sombrillas, torres de guardavidas, rascacielos, rampas, plataformas de impulso, monedas, barriles, faro | Generados por código (`BuildBayScene.cs`, `BuildDecor.cs`, `BuildFeatures.cs`) | Propios | Formas simples con colores planos y texturas procedurales (ventanas, flechas del arco) |
| Modo POWER-UPS: caja de objetos («?»), torpedo, barril explosivo, escudo y sus sonidos | Generados por código (`BuildPowerUps.cs`, `PowerUpManager.cs`, `GameAudio.cs`) | Propios | Texturas y sonidos procedurales; ningún recurso externo |
| Ícono del juego (`JSR_Icono.png`, acceso directo del escritorio y app de Android) | Imagen que aportó el usuario. No trae autor ni licencia verificados. | **NO VERIFICADA.** | Recortes y versión adaptativa (fondo azul + imagen al 62 %). **No está en el repositorio público** (`Assets/Art/Icono/` excluida); las versiones compiladas sí la llevan. |
| Teclado en pantalla, controles táctiles, niveles de calidad gráfica y actualizador desde GitHub | Código propio (`UiKit.Editor.cs`, `LocalInput.cs`, `Updater.cs`) | Propios | Sin bibliotecas externas |

Notas:
- **Retirada la moto anterior** (Mint, `jet-ski.glb`): era de origen IA y se borró del proyecto y de las compilaciones.
- El piloto gratuito de Quaternius solo trae proporciones «Superhéroe» (musculoso); las proporciones realistas («Regular») son de la versión de pago, que no se compró. Es sustituto temporal.
- La carpeta Assets/Art/Pilot incluye License_Standard.txt del paquete.
- Modo «Rey de la Ola» (corona): retirado del juego a pedido del usuario; el código queda desactivado en `KingOfTheWave.cs` (`#if JSR_REY_OLA`).
- **Repositorio público de GitHub:** NO incluye `Assets/Art/JetSki/` (los modelos `MAREA_R300.fbx` y `model.glb`, de licencia sin verificar). Las versiones compiladas de *Releases* sí llevan la moto MAREA R300 dentro; conviene confirmar su licencia antes de difundir el juego.
