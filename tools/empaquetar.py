#!/usr/bin/env python3
"""Prepara los archivos de una release de GitHub (Jet Ski Rivals).

Uso:  python tools/empaquetar.py            (lee la versión de version.txt)

Genera en Builds/Publicar/:
  JetSkiRivals-Windows.zip      compilación de Builds/Release
  manifest-windows.json         TODOS los archivos y carpetas de la versión, con SHA-256 y su posición dentro del .zip:
                                con eso el juego compara archivo por archivo al abrir y, si algo falta o es distinto,
                                baja SOLO esos archivos (pidiendo a GitHub esas partes del .zip)
  JetSkiRivals-Android.apk      copia de Builds/Android/JetSkiRivals.apk (si existe)
  manifest-android.json         SHA-256 del APK
"""
import hashlib, json, os, shutil, struct, sys, zipfile

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SALIDA = os.path.join(RAIZ, "Builds", "Publicar")


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for bloque in iter(lambda: f.read(1 << 20), b""):
            h.update(bloque)
    return h.hexdigest()


def listar(origen):
    """Todos los archivos y carpetas de una compilación (relativos, con «/»). Salen los símbolos de depuración de Unity."""
    archivos, carpetas = [], []
    for carpeta, dirs, nombres in os.walk(origen):
        dirs[:] = [d for d in dirs if "DoNotShip" not in d and "BackUpThisFolder" not in d]
        rel_c = os.path.relpath(carpeta, origen).replace("\\", "/")
        if rel_c != ".":
            carpetas.append(rel_c)
        for n in nombres:
            ruta = os.path.join(carpeta, n)
            archivos.append((os.path.relpath(ruta, origen).replace("\\", "/"), ruta))
    archivos.sort()
    carpetas.sort()
    return archivos, carpetas


def armar_windows(origen, zpath, version, compresion=zipfile.ZIP_DEFLATED):
    """Crea el .zip y devuelve el manifiesto: version, zipSha, zipSize, dirs (todas las carpetas) y files
    [{p ruta, s tamaño, h SHA-256, o desplazamiento del encabezado en el .zip, c bytes comprimidos, m método, l largo del encabezado}]."""
    archivos, carpetas = listar(origen)
    with zipfile.ZipFile(zpath, "w", compresion, compresslevel=6) as z:
        for rel, ruta in archivos:
            z.write(ruta, rel)
    pos = {}
    with zipfile.ZipFile(zpath) as z, open(zpath, "rb") as f:
        for zi in z.infolist():
            f.seek(zi.header_offset)
            cab = f.read(30)
            if cab[:4] != b"PK\x03\x04":
                raise RuntimeError("encabezado local inválido: " + zi.filename)
            n, e = struct.unpack("<HH", cab[26:30])
            pos[zi.filename] = (zi.header_offset, zi.compress_size, zi.compress_type, 30 + n + e)
    files = []
    for rel, ruta in archivos:
        o, c, m, l = pos[rel]
        files.append({"p": rel, "s": os.path.getsize(ruta), "h": sha256(ruta), "o": o, "c": c, "m": m, "l": l})
    return {"version": version, "zipSha": sha256(zpath), "zipSize": os.path.getsize(zpath), "dirs": carpetas, "files": files}


def main():
    version = open(os.path.join(RAIZ, "version.txt"), encoding="utf-8").read().strip()
    os.makedirs(SALIDA, exist_ok=True)

    origen = os.path.join(RAIZ, "Builds", "Release")
    if os.path.isdir(origen):
        zpath = os.path.join(SALIDA, "JetSkiRivals-Windows.zip")
        man = armar_windows(origen, zpath, version)
        with open(os.path.join(SALIDA, "manifest-windows.json"), "w", encoding="utf-8") as f:
            json.dump(man, f, ensure_ascii=False, separators=(",", ":"))
        print(f"Windows: {len(man['files'])} archivos en {len(man['dirs'])} carpetas, zip {man['zipSize'] / 1048576:.1f} MB")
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
