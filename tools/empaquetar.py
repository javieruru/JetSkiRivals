#!/usr/bin/env python3
"""Prepara los archivos de una release de GitHub (Jet Ski Rivals).

Uso:  python tools/empaquetar.py            (lee la versión de version.txt)

Genera en Builds/Publicar/:
  JetSkiRivals-Windows.zip      compilación de Builds/Release
  manifest-windows.json         lista de archivos con SHA-256 (la usa el actualizador del juego)
  JetSkiRivals-Android.apk      copia de Builds/Android/JetSkiRivals.apk (si existe)
  manifest-android.json         SHA-256 del APK
"""
import hashlib, json, os, shutil, sys, zipfile

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SALIDA = os.path.join(RAIZ, "Builds", "Publicar")


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for bloque in iter(lambda: f.read(1 << 20), b""):
            h.update(bloque)
    return h.hexdigest()


def main():
    version = open(os.path.join(RAIZ, "version.txt"), encoding="utf-8").read().strip()
    os.makedirs(SALIDA, exist_ok=True)

    origen = os.path.join(RAIZ, "Builds", "Release")
    if os.path.isdir(origen):
        archivos = []
        for carpeta, dirs, nombres in os.walk(origen):
            dirs[:] = [d for d in dirs if "DoNotShip" not in d and "BackUpThisFolder" not in d]   # símbolos de depuración de Unity: no se publican
            for n in nombres:
                ruta = os.path.join(carpeta, n)
                rel = os.path.relpath(ruta, origen).replace("\\", "/")
                archivos.append((rel, ruta))
        archivos.sort()
        zpath = os.path.join(SALIDA, "JetSkiRivals-Windows.zip")
        with zipfile.ZipFile(zpath, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
            for rel, ruta in archivos:
                z.write(ruta, rel)
        man = {"version": version, "zipSha": sha256(zpath),
               "files": [{"p": rel, "s": os.path.getsize(ruta), "h": sha256(ruta)} for rel, ruta in archivos]}
        with open(os.path.join(SALIDA, "manifest-windows.json"), "w", encoding="utf-8") as f:
            json.dump(man, f, ensure_ascii=False, separators=(",", ":"))
        print(f"Windows: {len(archivos)} archivos, zip {os.path.getsize(zpath) / 1048576:.1f} MB")
    else:
        print("Aviso: no existe Builds/Release (falta compilar Windows)")

    apk = os.path.join(RAIZ, "Builds", "Android", "JetSkiRivals.apk")
    if os.path.isfile(apk):
        destino = os.path.join(SALIDA, "JetSkiRivals-Android.apk")
        shutil.copyfile(apk, destino)
        with open(os.path.join(SALIDA, "manifest-android.json"), "w", encoding="utf-8") as f:
            json.dump({"version": version, "apkSha": sha256(destino)}, f, separators=(",", ":"))
        print(f"Android: APK {os.path.getsize(destino) / 1048576:.1f} MB")
    else:
        print("Aviso: no existe Builds/Android/JetSkiRivals.apk (falta compilar Android)")
    print("Listo en", SALIDA)


if __name__ == "__main__":
    sys.exit(main())
