# Jet Ski Rivals

Juego arcade de carreras de motos de agua en el Caribe, hecho con **Unity 6** (URP) para **Windows** y **Android**, con multijugador LAN entre los dos sistemas.

- **Carrera por circuito**: 4 circuitos (**Caribe** 839 m, **Manglar** 737 m corto y técnico, **Laguna** 1094 m sinuoso y **Arrecife** 1127 m veloz), 1/3/5 vueltas, contra 0–3 bots con 4 dificultades. Laguna y Arrecife se desbloquean al correrlos en la Copa. El anfitrión de una sala LAN elige el circuito.
- **Campeonato · Copa Caribe**: 4 carreras seguidas (una en cada circuito, 2 vueltas) contra Rayo, Coral y Tiburón; puntos 10-6-4-2, tabla acumulada, copa de oro/plata/bronce y gran premio de monedas al final (1.500 al campeón). El avance se guarda; hay 2 logros nuevos (campeón y copa perfecta).
- **3 modos de juego**: **NORMAL** (carrera pura), **TURBO** (cajas naranjas en la pista que te llenan todo el turbo) y **POWER-UPS** (estilo Mario Kart) con **15 objetos que se prenden y se apagan a gusto**: *impulso*, *torpedo* que persigue, *barril*, *escudo*, *oleada*, *recarga*, *turbo infinito*, *ceguera* (tinta en la pantalla del rival), *sordera* (el rival se queda sin sonido), *básico* (los de adelante pierden sus mejoras un rato), *rayo* al que va primero, *bolsa de monedas*, *ancla*, *mareo* (dirección al revés) y *3 barriles*.
- **Turbo sin parpadeo**: si se acaba con el botón apretado, se ignora hasta que lo sueltes y lo vuelvas a apretar (antes subía y bajaba solo).
- **Rampas**, plataformas de impulso, monedas y barriles flotantes; tienda y garaje; piloto editable; 4 momentos del día.
- **Escenarios temáticos**: Caribe (islas con arcos de roca y chozas), Manglar (acantilados de selva con cascadas), Laguna (puerto con yates y casas en la colina) y Arrecife (playa con sombrillas y ciudad al fondo); boyas cónicas y arco inflable de salida.
- **Pilotos** hombre y mujer editables: piel, peinado, barba, gorra, casco, vincha, lentes, bermuda y altura; 8 personajes listos y botón «al azar».
- **Multijugador LAN** Windows ↔ Android (misma Wi-Fi): crear sala, buscar salas o unirse por IP.
- **Controles**: teclado, mando y, en el celular, 5 sistemas táctiles para probar (clásico, flechas, inclinar, joystick, mitades).
- **Agua con física**: gotas con gravedad y ondas, corona al aterrizar, estela de espuma que crece con la velocidad (de color a elección en la tienda), fuegos artificiales al llegar a la meta.
- **Saltitos por las olas**: a buena velocidad la moto sale despedida un poco al pasar la cresta de una ola, y al caer levanta agua.
- **Meta automática**: al cruzar la meta la moto frena sola; si ya llegaron todas las personas la carrera termina a los pocos segundos.
- **Tienda**: 6 mejoras (velocidad, aceleración, turbo duración, turbo recarga, turbo potencia y manejo), estilo (8 llamas, 8 chalecos, 8 estelas) y **EXTRAS** (multiplicador de monedas hasta x2,0 y color de la estela). **30 logros**, **nivel de piloto** (experiencia por carrera y monedas al subir), **bono diario** con racha, **arranque perfecto** (turbo justo en el «¡YA!»), **A PISTA** (R) y **mirar atrás** (Q).
- **Botones táctiles redonditos** con íconos, brillo y anillo de turbo.
- **Menú principal nuevo**: botones inclinados JUGAR / GARAJE / AJUSTES / SALIR, que se manejan con ↑ ↓ y Enter, o con el ratón y el dedo. JUGAR abre CARRERA, CAMPEONATO, MULTIJUGADOR LAN y CONTRARRELOJ.
- **Misiones diarias y semanales** (3 de cada una, con premio extra por cumplir las 3) para ganar más monedas; se renuevan a medianoche y los lunes.
- **Ajustes con pestañas** (GENERAL · GRÁFICOS · SONIDO · PANTALLA · CÁMARA · CONTROLES): 8 calidades gráficas más resolución interna, sombras y brillo a gusto, límite de FPS, vsync, modo y resolución de ventana (PC), volumen general, campo de visión, **teclas configurables en PC** y, en el celular, **editor de botones táctiles** (mover, cambiar el tamaño, agregar o sacar botones, transparencia). Todo se guarda y sigue ahí al actualizar.

## Descargar y jugar

Bajá la última versión desde **[Releases](../../releases/latest)**:

| Sistema | Archivo | Cómo se usa |
|---|---|---|
| Windows 64 bits | `JetSkiRivals-Windows.zip` | Descomprimí en una carpeta tuya (no en `Archivos de programa`) y abrí `JetSkiRivals.exe` |
| Android (ARM64) | `JetSkiRivals-Android.apk` | Abrilo en el celular y permití «instalar apps de esta fuente» |

> Las versiones de Windows y Android tienen que ser **la misma** para jugar juntos (si no, el juego avisa «Versión incompatible»).

### Unirse a una sala (LAN)

1. El anfitrión toca **CREAR SALA**. Los demás ven la sala en **SALAS EN TU WI-FI** y tocan **ENTRAR** (o escriben la IP y tocan **UNIRME**).
2. Al anfitrión le aparece una ventana con el **nombre** de quien quiere entrar y dos botones: **ACEPTAR** o **RECHAZAR**. Tiene 30 segundos; si no contesta, se rechaza solo.
3. Quien pidió ve «esperando que el anfitrión te acepte…» y entra a la sala cuando lo aceptan, o ve el motivo si lo rechazan.
4. Una sala con bots también se puede entrar: la persona ocupa el lugar de un bot.

En Windows, la primera vez que alguien crea una sala el Firewall pregunta si permite el juego: elegí **redes privadas**. Si no, los demás no la van a ver ni van a poder entrar.

### Actualizaciones automáticas

Cada sistema tiene su propio paquete en la *release* de este repositorio, con su lista de archivos (SHA-256):

| Sistema | Paquete | Lista | Qué se compara al abrir el juego |
|---|---|---|---|
| Windows | `JetSkiRivals-Windows.zip` | `manifest-windows.json` | la versión **y todos los archivos instalados** (en segundo plano; el menú muestra «Verificando archivos…» y el resultado) |
| Android | `JetSkiRivals-Android.apk` | `manifest-android.json` | la versión |

- La lista (`manifest-windows.json`) trae **todos los archivos y carpetas** de la versión, cada uno con tamaño, SHA-256 y su posición dentro del `.zip`. Así el juego se entera de los archivos **nuevos** (le «faltan») y de los que cambiaron o están dañados.
- Si hay una **versión nueva**, aparece una ventana en el centro de la pantalla que no deja tocar nada más: al pulsar **ACTUALIZAR AHORA** se ve una barra con el porcentaje.
- Si la versión es la misma pero **algún archivo falta o es distinto** (Windows), la ventana dice **HAY ARCHIVOS DISTINTOS** con **ACTUALIZAR AHORA** y **MÁS TARDE**.
- **Windows**: baja **solo los archivos que faltan o son distintos** (le pide a GitHub únicamente esas partes del `.zip`, con la cabecera `Range`), comprueba el SHA-256 de cada uno, cierra el juego, copia lo nuevo (y crea las carpetas nuevas) y lo vuelve a abrir. Si GitHub no aceptara pedidos por partes, o algo falla, baja el `.zip` entero como respaldo.
- **Android**: un APK es un solo archivo, así que descarga el APK nuevo dentro del juego y abre el instalador de Android (si no puede, abre la descarga en el navegador). El APK nuevo tiene que estar firmado con la misma clave que el instalado.
- Las compilaciones de desarrollo no comparan archivos al abrir (solo con `-verifyfiles`), y si tu versión es más nueva que la publicada no se compara nada.
- En **Ajustes** ya no hay sección de actualizaciones: el juego las revisa solo cada vez que se abre.

### Calidad gráfica

En **Ajustes** hay 8 niveles (con ◄ ► o tocando cualquiera de las 8 barras): **MUY PATATA**, **PATATA**, **MUY BAJA**, **BAJA**, **MEDIA**, **ALTA**, **ULTRA** y **MUY ULTRA** (resolución interna, sombras, detalle de modelos y texturas, agua, brillo y antialiasing). La primera vez en el celular se elige según la memoria que tenga (BAJA en uno normal, MUY PATATA en uno viejo); en PC se empieza en ALTA. Si va lento, bajá un nivel; si sobra potencia, subí. **MUY ULTRA** dibuja la imagen a 1,5× y es solo para PC muy potentes. En Ajustes también se puede mostrar el **contador de FPS** para comparar niveles.

## Controles

En PC las teclas se cambian en **Ajustes → CONTROLES** (cada acción tiene dos teclas; si repetís una, se intercambian). En el celular, **Ajustes → CONTROLES → PERSONALIZAR BOTONES** abre el editor: arrastrás cada botón, le cambiás el tamaño, agregás los que falten (por ejemplo un GAS en otro lugar) y guardás; cada uno de los 5 sistemas guarda su propio diseño. Las tablas de abajo muestran las teclas de fábrica.

| | Teclado | Mando | Celular |
|---|---|---|---|
| Acelerar / frenar | W S (o flechas) | gatillos | según el sistema elegido |
| Girar | A D | stick izquierdo | joystick, flechas, inclinar o mitades |
| Turbo | Shift | A (sur) | botón TURBO |
| Usar objeto | Espacio / E | X / RB | botón OBJETO |
| Mirar atrás (mantener) | Q | LB | botón ATRÁS |
| Volver a la pista (cada 5 s) | R | Y (norte) | botón A PISTA |

## Compilar desde el código

Requisitos: Unity **6000.6.3f1** con los módulos Windows y Android (IL2CPP). Paquetes: URP 17.6, Netcode for GameObjects 2.14, glTFast, Input System.

> **Importante:** abrí Unity siempre con la plataforma que vas a compilar (`-buildTarget Win64` o `-buildTarget Android`). URP descarta variantes de shader según la plataforma activa al empezar; si no, el juego sale con pantalla blanca o negra.

```powershell
# 1) escena (genera Assets/Scenes/Bahia.unity)
Unity.exe -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod BuildBayScene.Build
# 2) Windows
Unity.exe -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod BuildPlayers.WindowsRelease
# 3) Android
Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod BuildPlayers.Android
# 4) archivos de la release (zip, APK y manifiestos con SHA-256)
python tools/empaquetar.py
```

La versión sale de `version.txt`. Para publicar: subí los archivos de `Builds/Publicar/` a una *release* con la etiqueta `v<versión>`.

**Este repositorio no incluye los modelos de la moto** (`Assets/Art/JetSki/`: `MAREA_R300.fbx` y `model.glb`): son archivos aportados por el autor cuya licencia no está verificada. Para compilar desde el código poné tu propio modelo de moto en esa carpeta (ver `Assets/Editor/ModelAssembler.cs`). Las versiones compiladas de *Releases* sí los llevan dentro.

## Créditos

Ver [CREDITOS.md](CREDITOS.md). Pilotos: *Universal Base Characters* de Quaternius (CC0). Escenarios: generados por código. Muelle: *Modular Wooden Pier* de Rico Cilliers (Poly Haven, CC0). Agua, cielo, música, sonidos, interfaz y el resto de los elementos se generan por código.
