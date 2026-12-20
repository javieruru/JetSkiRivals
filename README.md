# Jet Ski Rivals

Juego arcade de carreras de motos de agua en el Caribe, hecho con **Unity 6** (URP) para **Windows** y **Android**, con multijugador LAN entre los dos sistemas.

- **Carrera por circuito** (Circuito Caribe, 839 m, 1/3/5 vueltas) contra 0–3 bots con 4 dificultades.
- **Modo POWER-UPS** (estilo Mario Kart): cajas de objetos en la pista con *impulso*, *torpedo* que persigue, *barril* explosivo, *escudo* y *oleada*.
- **Rampas**, plataformas de impulso, monedas y barriles flotantes; tienda y garaje; piloto editable; 4 momentos del día.
- **Multijugador LAN** Windows ↔ Android (misma Wi-Fi): crear sala, buscar salas o unirse por IP.
- **Controles**: teclado, mando y, en el celular, 5 sistemas táctiles para probar (clásico, flechas, inclinar, joystick, mitades).

## Descargar y jugar

Bajá la última versión desde **[Releases](../../releases/latest)**:

| Sistema | Archivo | Cómo se usa |
|---|---|---|
| Windows 64 bits | `JetSkiRivals-Windows.zip` | Descomprimí en una carpeta tuya (no en `Archivos de programa`) y abrí `JetSkiRivals.exe` |
| Android (ARM64) | `JetSkiRivals-Android.apk` | Abrilo en el celular y permití «instalar apps de esta fuente» |

> Las versiones de Windows y Android tienen que ser **la misma** para jugar juntos (si no, el juego avisa «Versión incompatible»).

### Actualizaciones automáticas

Al abrir el juego busca la última *release* de este repositorio. Si la versión es más nueva, compara **todos los archivos** del juego con la lista (`manifest-*.json`, SHA-256) de la release y, si hay diferencias, muestra **«PULSÁ ACÁ PARA ACTUALIZAR»**.

- **Windows**: descarga `JetSkiRivals-Windows.zip`, lo descomprime, cierra el juego, copia los archivos nuevos y lo vuelve a abrir.
- **Android**: abre la descarga de `JetSkiRivals-Android.apk` en el navegador; al terminar, tocá el archivo para instalar. El APK nuevo tiene que estar firmado con la misma clave que el instalado (si no, Android pide desinstalar el anterior).
- Cuando hay una versión nueva aparece una ventana en el centro de la pantalla (no deja tocar nada más): al pulsar **ACTUALIZAR AHORA** se ve una barra con el porcentaje.
- En **Ajustes → Actualizaciones** hay botones para *Buscar* y *Verificar archivos* a mano.

### Calidad gráfica

En **Ajustes** hay 6 niveles: **PATATA**, **MUY BAJA**, **BAJA**, **MEDIA**, **ALTA** y **ULTRA** (resolución interna, sombras, detalle de modelos y texturas, agua, brillo y antialiasing). En el celular se empieza en BAJA; si va lento, probá MUY BAJA o PATATA.

## Controles

| | Teclado | Mando | Celular |
|---|---|---|---|
| Acelerar / frenar | W S (o flechas) | gatillos | según el sistema elegido |
| Girar | A D | stick izquierdo | joystick, flechas, inclinar o mitades |
| Turbo | Shift | A (sur) | botón TURBO |
| Usar objeto | Espacio / E | X / RB | botón OBJETO |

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

Ver [CREDITOS.md](CREDITOS.md). Pilotos: *Universal Base Characters* de Quaternius (CC0). Muelle: *Modular Wooden Pier* de Rico Cilliers (Poly Haven, CC0). Agua, cielo, música, sonidos, interfaz y el resto de los elementos se generan por código.
