using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace JetSkiRivals.Meta
{
    /// <summary>Actualizaciones desde GitHub (repositorio público). Al abrir el juego mira la última «release»; si su versión es más nueva, compara TODOS los archivos
    /// del juego contra el manifiesto de la release (SHA-256) y, si hay diferencias, muestra la ventana «ACTUALIZAR AHORA».
    /// Windows: el manifiesto lista TODOS los archivos y carpetas de la versión; el juego baja SOLO los archivos que faltan o son distintos (pidiendo a GitHub, con «Range»,
    /// justo esas partes del .zip), los deja en una carpeta temporal, se cierra, copia lo nuevo y se vuelve a abrir. Si GitHub no aceptara pedidos por partes (o algo falla),
    /// baja el .zip entero como respaldo. Android: baja el APK (JetSkiRivals-Android.apk) y abre el instalador.
    /// Cada sistema usa sus propios archivos de la release: JetSkiRivals-Windows.zip + manifest-windows.json, o JetSkiRivals-Android.apk + manifest-android.json.</summary>
    public class Updater : MonoBehaviour
    {
        public const string Owner = "javieruru", Repo = "JetSkiRivals";
        public static bool Disabled, AutoApply, ForceVerify, NoAuto; public static string UrlOverride, VersionOverride;   // solo pruebas: -noupdate, -updateurl, -updateversion, -noautoupdate
        public enum St { Idle, Checking, UpToDate, Available, Downloading, Working, Done, Error }
        public static bool ApplyStarted, Dismissed, NewVersion;   // ApplyStarted: el jugador ya tocó ACTUALIZAR (la ventana central muestra la barra)
        public static bool ModalOn => !Dismissed && (State == St.Available || (ApplyStarted && State != St.Idle && State != St.Checking && State != St.UpToDate));
        /// <summary>«Más tarde»: solo si falló la actualización, o si la versión es la misma y apenas hay archivos distintos (nunca para una versión nueva).</summary>
        public static bool CanDismiss => !ApplyStarted ? (State == St.Available && !NewVersion) : State == St.Error;
        public static void Dismiss() { if (CanDismiss || State == St.Error) { Dismissed = true; ApplyStarted = false; } }
        /// <summary>Windows con una versión nueva: la ventana cuenta 8 s y actualiza sola (el botón ACTUALIZAR AHORA lo adelanta). Las compilaciones de desarrollo no lo hacen.</summary>
        public static float AutoAt = -1f; public static bool AutoOn => !NoAuto && !IsAndroid && !Debug.isDebugBuild;
        static int retries; static bool lastVerify;
        public static St State = St.Idle; public static string Status = ""; public static string LatestVersion = ""; public static float Progress; public static int Differences; public static string ReleaseUrl = "";

        [Serializable] class AssetInfo { public string name; public long size; public string browser_download_url; }
        [Serializable] class Release { public string tag_name; public string html_url; public AssetInfo[] assets; }
        /// <summary>p = ruta · s = tamaño · h = SHA-256 · o, c, m, l = dónde está dentro del .zip (desplazamiento del encabezado local, bytes comprimidos, método 0/8, largo del encabezado).</summary>
        [Serializable] class FileEntry { public string p; public long s; public string h; public long o, c; public int m, l; }
        [Serializable] class Manifest { public string version; public string zipSha; public long zipSize; public string apkSha; public string[] dirs; public FileEntry[] files; }
        class Bad { public FileEntry e; public string why; }   // un archivo que falta o es distinto (e == null: el APK entero)

        static Updater inst; static AssetInfo pack; static Manifest man; static bool busy;
        static List<FileEntry> toGet = new List<FileEntry>();   // archivos que faltan o son distintos (Windows)
        public static long NeedBytes; public static int NewFiles;   // lo que hay que bajar (bytes comprimidos) y cuántos de los archivos son nuevos
        /// <summary>«7 archivos (2 nuevos) · 12,4 MB»: lo que se va a bajar (solo Windows).</summary>
        public static string NeedText
        {
            get
            {
                if (IsAndroid || toGet.Count == 0) return "";
                string size = NeedBytes < 1048576 ? Math.Max(1, NeedBytes / 1024) + " KB" : (NeedBytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " MB";
                return $"{toGet.Count} archivo{(toGet.Count == 1 ? "" : "s")}" + (NewFiles > 0 ? $" ({NewFiles} nuevo{(NewFiles == 1 ? "" : "s")})" : "") + " · " + size;
            }
        }
        public static string LocalVersion => VersionOverride ?? Application.version;
        static bool IsAndroid => Application.platform == RuntimePlatform.Android;
        static string PackName => IsAndroid ? "JetSkiRivals-Android.apk" : "JetSkiRivals-Windows.zip";
        static string ManName => IsAndroid ? "manifest-android.json" : "manifest-windows.json";
        public static bool CanApply => State == St.Available;
        public static bool IsBusy => busy;

        public static void Create(GameObject host) { if (inst == null) inst = host.AddComponent<Updater>(); }
        void Start() { if (!Disabled) Invoke(nameof(AutoCheck), 2.5f); }
        /// <summary>Al abrir el juego: mira la versión en GitHub y, en Windows, también compara TODOS los archivos instalados con la lista de la release (en un hilo aparte, no traba el menú).
        /// En Android al abrir solo se compara la versión (el APK instalado se verifica a mano con VERIFICAR ARCHIVOS). Las compilaciones de desarrollo no comparan archivos salvo con -verifyfiles.</summary>
        void AutoCheck() { CheckNow(!IsAndroid && (!Debug.isDebugBuild || ForceVerify)); }

        /// <summary>Busca una versión nueva. «verify»: verifica los archivos aunque la versión sea la misma (botón VERIFICAR ARCHIVOS).</summary>
        public static void CheckNow(bool verify) { if (inst == null || busy) return; inst.StartCoroutine(inst.CheckCo(verify)); }
        public static void Apply() { if (inst == null || busy || pack == null || !(State == St.Available || (State == St.Error && ApplyStarted))) return; ApplyStarted = true; Progress = 0; inst.StartCoroutine(IsAndroid ? inst.ApplyAndroid() : inst.ApplyWindows()); }

        static void Log(string s) { Debug.Log("[JSR] ACTUALIZADOR " + s); }
        static bool TryVer(string s, out Version v) { v = null; if (string.IsNullOrEmpty(s)) return false; s = s.Trim().TrimStart('v', 'V'); int dash = s.IndexOfAny(new[] { '-', '+', ' ' }); if (dash > 0) s = s.Substring(0, dash); return Version.TryParse(s, out v); }
        static string Hex(byte[] b) { var sb = new StringBuilder(b.Length * 2); foreach (var x in b) sb.Append(x.ToString("x2")); return sb.ToString(); }

        static string Sha256(string path, Action<float> progress = null)
        {
            using (var fs = File.OpenRead(path)) using (var sha = SHA256.Create())
            {
                var buf = new byte[1 << 20]; long done = 0, len = Math.Max(1, fs.Length); int n;
                while ((n = fs.Read(buf, 0, buf.Length)) > 0) { sha.TransformBlock(buf, 0, n, null, 0); done += n; progress?.Invoke(done / (float)len); }
                sha.TransformFinalBlock(buf, 0, 0); return Hex(sha.Hash);
            }
        }

        IEnumerator CheckCo(bool verify)
        {
            busy = true; State = St.Checking; Status = "Buscando actualizaciones…"; Progress = 0; Differences = 0; pack = null; man = null;
            string url = UrlOverride ?? $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest"; Release rel = null; string err = null; long code = 0; lastVerify = verify; AutoAt = -1f;
            for (int attempt = 0; attempt < 2 && rel == null; attempt++)   // un fallo suelto de red no debe dejar el juego sin revisar: se reintenta una vez
            {
                if (attempt > 0) yield return new WaitForSecondsRealtime(1.5f);
                err = null;
                using (var rq = UnityWebRequest.Get(url))
                {
                    rq.SetRequestHeader("User-Agent", "JetSkiRivals"); rq.SetRequestHeader("Accept", "application/vnd.github+json"); rq.timeout = 12; yield return rq.SendWebRequest(); code = rq.responseCode;
                    if (rq.result != UnityWebRequest.Result.Success) { err = code == 404 ? "Todavía no hay versiones publicadas en GitHub." : "No pude consultar GitHub (¿sin internet?)."; Log($"consulta fallida: código {code} · {rq.error}"); }
                    else { try { rel = JsonUtility.FromJson<Release>(rq.downloadHandler.text); } catch (Exception e) { err = "Respuesta de GitHub ilegible."; Log(e.Message); } }
                }
                if (code == 404) break;
            }
            // la API de GitHub tiene límite de consultas por IP (60 por hora): si falla, se lee la versión directo del archivo de la release (sin API, sin límite)
            if ((rel == null || string.IsNullOrEmpty(rel.tag_name)) && UrlOverride == null && code != 404) { yield return FallbackCo(); if (fbRel != null) { rel = fbRel; err = null; } }
            if (err == null && (rel == null || string.IsNullOrEmpty(rel.tag_name) || rel.assets == null)) err = "GitHub no devolvió una versión válida.";
            if (err != null) { State = St.Error; Status = err; Log("ERROR " + err); busy = false; if (code != 404 && ++retries <= 3) inst.Invoke(nameof(Retry), 25f); yield break; }
            retries = 0; LatestVersion = rel.tag_name.Trim().TrimStart('v', 'V'); ReleaseUrl = rel.html_url ?? "";
            bool newer = TryVer(LatestVersion, out var rv) && TryVer(LocalVersion, out var lv) && rv > lv; NewVersion = newer; Dismissed = false; ApplyStarted = false;
            Log($"local={LocalVersion} github={LatestVersion} mas_nueva={newer} sistema={(IsAndroid ? "Android" : "Windows")}");
            bool mine = TryVer(LatestVersion, out var rv2) && TryVer(LocalVersion, out var lv2) && lv2 > rv2;   // la tuya es MÁS nueva que la publicada (compilación propia): no hay nada que comparar
            if (mine) { State = St.UpToDate; Status = $"Tu versión ({LocalVersion}) es más nueva que la publicada en GitHub ({LatestVersion})."; busy = false; yield break; }
            if (!newer && !verify) { State = St.UpToDate; Status = $"Tenés la última versión ({LocalVersion})."; busy = false; yield break; }

            AssetInfo manAsset = null; foreach (var a in rel.assets) { if (a.name == PackName) pack = a; else if (a.name == ManName) manAsset = a; }
            if (IsAndroid && (pack == null || manAsset == null)) { State = St.UpToDate; Status = $"La versión {LatestVersion} es solo para Windows: todavía no hay un APK nuevo."; Log(Status); busy = false; yield break; }   // un release sin APK no es un error en el celular
            if (pack == null || manAsset == null) { State = St.Error; Status = $"La versión {LatestVersion} no trae los archivos para {(IsAndroid ? "Android" : "Windows")} ({PackName})."; Log("ERROR " + Status); busy = false; yield break; }
            using (var rq = UnityWebRequest.Get(manAsset.browser_download_url))
            {
                rq.SetRequestHeader("User-Agent", "JetSkiRivals"); rq.timeout = 20; yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success) { try { man = JsonUtility.FromJson<Manifest>(rq.downloadHandler.text); } catch { man = null; } }
            }
            if (man == null) { State = St.Error; Status = "No pude leer la lista de archivos de la versión nueva."; Log("ERROR manifiesto"); busy = false; yield break; }

            // la versión es distinta (o pidieron verificar): comparar todos los archivos del juego con la lista de GitHub
            Status = "Verificando los archivos del juego…"; float prog = 0; bool android = IsAndroid; string dataPath = Application.dataPath; var mf = man; var task = Task.Run(() => Verify(android, dataPath, mf, p => prog = p));
            while (!task.IsCompleted) { Progress = prog; yield return null; }
            if (task.IsFaulted) { State = St.Error; Status = "No pude verificar los archivos: " + task.Exception?.GetBaseException().Message; Log("ERROR " + Status); busy = false; yield break; }
            var diff = task.Result; Differences = diff.Count; Progress = 1;
            toGet = diff.Where(b => b.e != null).Select(b => b.e).ToList(); NewFiles = diff.Count(b => b.why == "falta"); NeedBytes = toGet.Sum(e => e.s == 0 ? 0 : (e.c > 0 ? e.c : e.s));
            foreach (var d in diff.GetRange(0, Math.Min(8, diff.Count))) Log("distinto: " + (d.e != null ? d.e.p : "APK") + " (" + d.why + ")");
            if (diff.Count == 0) { State = St.UpToDate; Status = newer ? $"La versión {LatestVersion} tiene exactamente tus mismos archivos: no hace falta actualizar." : $"Versión {LocalVersion} · todos los archivos están correctos."; }
            else { State = St.Available; Status = newer ? $"¡Hay una versión nueva ({LatestVersion})!" : $"Hay {diff.Count} archivo(s) distintos o dañados."; }
            Log($"resultado={State} diferencias={diff.Count} nuevos={NewFiles} bytes={NeedBytes}"); busy = false; if (AutoApply && State == St.Available) Apply();
        }

        static Release fbRel;
        void Retry() { if (!busy && State == St.Error && !ApplyStarted) { Log("reintentando la consulta…"); CheckNow(lastVerify); } }
        /// <summary>Respaldo sin la API de GitHub: baja manifest-*.json de «releases/latest/download» (una redirección, sin límite de consultas), saca la versión de ahí y arma las direcciones del .zip/.apk.</summary>
        IEnumerator FallbackCo()
        {
            fbRel = null;
            using (var rq = UnityWebRequest.Get($"https://github.com/{Owner}/{Repo}/releases/latest/download/{ManName}"))
            {
                rq.SetRequestHeader("User-Agent", "JetSkiRivals"); rq.timeout = 15; yield return rq.SendWebRequest();
                if (rq.result != UnityWebRequest.Result.Success) { Log($"el respaldo sin API también falló: código {rq.responseCode} · {rq.error}"); yield break; }
                Manifest m = null; try { m = JsonUtility.FromJson<Manifest>(rq.downloadHandler.text); } catch { }
                if (m == null || string.IsNullOrEmpty(m.version)) yield break;
                string tag = "v" + m.version, baseUrl = $"https://github.com/{Owner}/{Repo}/releases/download/{tag}/";
                fbRel = new Release { tag_name = tag, html_url = $"https://github.com/{Owner}/{Repo}/releases/tag/{tag}", assets = new[] { new AssetInfo { name = PackName, size = m.zipSize, browser_download_url = baseUrl + PackName }, new AssetInfo { name = ManName, size = 0, browser_download_url = baseUrl + ManName } } };
                Log("usando el respaldo sin API de GitHub: versión " + m.version);
            }
        }

        /// <summary>Archivos que faltan o son distintos a los de la release (en un hilo aparte). Recorre TODA la lista del manifiesto: un archivo nuevo de la versión aparece como «falta».</summary>
        static List<Bad> Verify(bool android, string dataPath, Manifest m, Action<float> progress)
        {
            var bad = new List<Bad>();
            if (android)   // el APK instalado (base.apk) contra el APK de la release
            {
                string apk = dataPath; if (string.IsNullOrEmpty(m.apkSha) || !File.Exists(apk)) { bad.Add(new Bad { why = "APK" }); return bad; }
                if (!string.Equals(Sha256(apk, progress), m.apkSha, StringComparison.OrdinalIgnoreCase)) bad.Add(new Bad { why = "distinto" });
                return bad;
            }
            string root = Path.GetDirectoryName(dataPath); int n = 0;
            foreach (var f in m.files)
            {
                string path = Path.Combine(root, f.p.Replace('/', Path.DirectorySeparatorChar)); n++; progress?.Invoke(n / (float)m.files.Length);
                if (!File.Exists(path)) { bad.Add(new Bad { e = f, why = "falta" }); continue; }
                if (new FileInfo(path).Length != f.s) { bad.Add(new Bad { e = f, why = "tamaño" }); continue; }
                if (!string.Equals(Sha256(path), f.h, StringComparison.OrdinalIgnoreCase)) bad.Add(new Bad { e = f, why = "distinto" });
            }
            return bad;
        }

        IEnumerator ApplyAndroid()
        {
            busy = true; State = St.Downloading; Progress = 0; string apk = Path.Combine(Application.temporaryCachePath, "JetSkiRivals-update.apk");
            try { if (File.Exists(apk)) File.Delete(apk); } catch { }
            Status = "Descargando la versión " + LatestVersion + "…"; Log("Android: descargando " + pack.browser_download_url);
            using (var rq = new UnityWebRequest(pack.browser_download_url, "GET") { downloadHandler = new DownloadHandlerFile(apk) { removeFileOnAbort = true } })
            {
                rq.SetRequestHeader("User-Agent", "JetSkiRivals"); var op = rq.SendWebRequest();
                while (!op.isDone) { Progress = DownloadFraction(rq) * .92f; Status = $"Descargando la versión {LatestVersion}…  {rq.downloadedBytes / 1048576} MB de {Math.Max(1, pack.size) / 1048576} MB"; yield return null; }
                if (rq.result != UnityWebRequest.Result.Success) { Fail("Falló la descarga: " + rq.error); yield break; }
            }
            State = St.Working; Status = "Comprobando la descarga…"; float prog = 0; var t1 = Task.Run(() => Sha256(apk, p => prog = p));
            while (!t1.IsCompleted) { Progress = .92f + prog * .06f; yield return null; }
            if (t1.IsFaulted || (!string.IsNullOrEmpty(man.apkSha) && !string.Equals(t1.Result, man.apkSha, StringComparison.OrdinalIgnoreCase))) { Fail("La descarga llegó dañada (no coincide el SHA-256). Probá de nuevo."); yield break; }
            Progress = .99f; Status = "Abriendo el instalador de Android…"; yield return null;
            bool ok = InstallApk(apk); Progress = 1f; State = St.Done;
            if (ok) Status = "Descarga lista. Tocá «Instalar» en la pantalla de Android (si pregunta, permití instalar apps de esta fuente).";
            else { Application.OpenURL(pack.browser_download_url); Status = "No pude abrir el instalador desde el juego: se abrió la descarga en tu navegador. Cuando termine, tocá el archivo para instalar."; }
            Log("Android: instalador " + (ok ? "abierto" : "no disponible, se abrió el navegador")); busy = false;
        }

        static float DownloadFraction(UnityWebRequest rq) { float f = rq.downloadProgress; if (pack != null && pack.size > 0) f = Mathf.Max(f, Mathf.Clamp01(rq.downloadedBytes / (float)pack.size)); return Mathf.Clamp01(f); }

        /// <summary>Abre el instalador de paquetes de Android con el APK descargado (FileProvider declarado en Assets/Plugins/Android). Devuelve false si algo falla.</summary>
        static bool InstallApk(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var file = new AndroidJavaObject("java.io.File", path))
                using (var fp = new AndroidJavaClass("androidx.core.content.FileProvider"))
                {
                    string authority = act.Call<string>("getPackageName") + ".jsrfiles";
                    using (var uri = fp.CallStatic<AndroidJavaObject>("getUriForFile", act, authority, file))
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
                    {
                        intent.Call<AndroidJavaObject>("setDataAndType", uri, "application/vnd.android.package-archive");
                        intent.Call<AndroidJavaObject>("addFlags", 1 | 0x10000000);   // FLAG_GRANT_READ_URI_PERMISSION | FLAG_ACTIVITY_NEW_TASK
                        act.Call("startActivity", intent); return true;
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[JSR] ACTUALIZADOR instalar APK: " + e.Message); return false; }
#else
            return false;
#endif
        }

        static bool partOk, fullOk;

        /// <summary>¿Conviene bajar solo los archivos distintos? Sí si el manifiesto sabe dónde está cada uno dentro del .zip y son bastante menos que el .zip entero.</summary>
        static bool CanPartial()
        {
            if (IsAndroid || man == null || pack == null || toGet.Count == 0 || toGet.Count > 300) return false;
            foreach (var e in toGet) if (e.s > 0 && (e.l <= 0 || e.c <= 0)) return false;   // manifiesto viejo (sin posiciones)
            long zipSize = man.zipSize > 0 ? man.zipSize : pack.size; return zipSize <= 0 || NeedBytes < zipSize * 0.7;
        }

        IEnumerator ApplyWindows()
        {
            busy = true; State = St.Downloading; Progress = 0; string root = Path.GetDirectoryName(Application.dataPath);
            string tmp = Path.Combine(Path.GetTempPath(), "JetSkiRivals_update"), zip = Path.Combine(tmp, "update.zip"), neu = Path.Combine(tmp, "nuevo");
            try
            {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp);
                string probe = Path.Combine(root, ".jsr_escritura"); File.WriteAllText(probe, "ok"); File.Delete(probe);
            }
            catch (Exception e) { Fail("No puedo escribir en la carpeta del juego (" + root + "). Movelo a una carpeta tuya (Escritorio, Documentos) e intentá de nuevo."); Log("ERROR " + e.Message); yield break; }

            bool ok = false;
            if (CanPartial())   // solo los archivos que faltan o son distintos
            {
                Log($"descargando SOLO los archivos distintos: {NeedText}"); yield return DownloadParts(tmp, neu); ok = partOk;
                if (!ok) { Log("no pude bajar por partes: bajo el juego entero"); try { if (Directory.Exists(neu)) Directory.Delete(neu, true); } catch { } Progress = 0; }
            }
            if (!ok) { yield return DownloadFull(tmp, zip, neu); ok = fullOk; if (!ok) yield break; }   // si falla, DownloadFull ya mostró el error

            try { if (man.dirs != null) foreach (var d in man.dirs) Directory.CreateDirectory(Path.Combine(neu, d.Replace('/', Path.DirectorySeparatorChar))); }   // carpetas nuevas (aunque estén vacías)
            catch (Exception e) { Log("carpetas: " + e.Message); }
            Progress = .97f;
            string exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName, bat = Path.Combine(tmp, "actualizar.bat"); int pid = System.Diagnostics.Process.GetCurrentProcess().Id;
            var sb = new StringBuilder();
            sb.AppendLine("@echo off"); sb.AppendLine("chcp 65001 >nul"); sb.AppendLine(":esperar");
            sb.AppendLine($"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul"); sb.AppendLine("if not errorlevel 1 ( ping -n 2 127.0.0.1 >nul & goto esperar )");
            sb.AppendLine($"robocopy \"{neu}\" \"{root}\" /E /R:5 /W:1 /NFL /NDL /NJH /NJS /NP >nul");
            sb.AppendLine($"start \"\" \"{exe}\""); sb.AppendLine($"rmdir /s /q \"{neu}\""); sb.AppendLine($"del \"{zip}\" 2>nul");
            File.WriteAllText(bat, sb.ToString(), new UTF8Encoding(false));
            Status = "Listo. Reiniciando el juego con la versión nueva…"; State = St.Done; Progress = 1f; Log($"aplicando: bat={bat} pid={pid}");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c \"\"{bat}\"\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = tmp });
            yield return new WaitForSecondsRealtime(.8f); Application.Quit();
        }

        /// <summary>Pide a GitHub (cabecera Range) solo los bytes de cada archivo distinto dentro del .zip, los descomprime en «nuevo» y comprueba su SHA-256. partOk = true si todo salió bien.</summary>
        IEnumerator DownloadParts(string tmp, string neu)
        {
            partOk = false; string part = Path.Combine(tmp, "parte.bin"); long total = Math.Max(1, NeedBytes), done = 0; int i = 0, n = toGet.Count;
            foreach (var e in toGet)
            {
                i++; string dest = Path.Combine(neu, e.p.Replace('/', Path.DirectorySeparatorChar)), nm = Path.GetFileName(e.p);
                if (e.s == 0) { try { Directory.CreateDirectory(Path.GetDirectoryName(dest)); File.WriteAllBytes(dest, new byte[0]); } catch (Exception ex) { Log("vacío " + e.p + ": " + ex.Message); yield break; } continue; }
                bool good = false; var entry = e;
                for (int attempt = 1; attempt <= 2 && !good; attempt++)
                {
                    Status = $"Descargando archivo {i} de {n}: {nm}"; try { if (File.Exists(part)) File.Delete(part); } catch { }
                    long a = entry.o + entry.l, b = a + entry.c - 1, code = 0; bool netOk = false;
                    using (var rq = new UnityWebRequest(pack.browser_download_url, "GET") { downloadHandler = new DownloadHandlerFile(part) { removeFileOnAbort = true } })
                    {
                        rq.SetRequestHeader("User-Agent", "JetSkiRivals"); rq.SetRequestHeader("Range", $"bytes={a}-{b}"); var op = rq.SendWebRequest(); ulong lastB = 0; float lastMove = Time.realtimeSinceStartup;
                        while (!op.isDone)
                        {
                            if (rq.responseCode == 200) rq.Abort();   // 200 = el servidor ignoró el Range (mandaría todo el .zip)
                            if (rq.downloadedBytes != lastB) { lastB = rq.downloadedBytes; lastMove = Time.realtimeSinceStartup; } else if (Time.realtimeSinceStartup - lastMove > 30f) { Log($"{entry.p}: 30 s sin recibir datos"); rq.Abort(); }   // conexión colgada
                            Progress = Mathf.Clamp01((done + (long)rq.downloadedBytes) / (float)total) * .88f; yield return null;
                        }
                        code = rq.responseCode; netOk = rq.result == UnityWebRequest.Result.Success;
                    }
                    if (!netOk || code != 206) { Log($"{entry.p}: pedido de partes → código {code}"); if (code == 200 || code == 416) yield break; continue; }
                    long got = File.Exists(part) ? new FileInfo(part).Length : -1; if (got != entry.c) { Log($"{entry.p}: llegaron {got} bytes y esperaba {entry.c}"); continue; }
                    var t = Task.Run(() => Inflate(part, dest, entry.m)); while (!t.IsCompleted) yield return null;
                    if (t.IsFaulted) { Log($"{entry.p}: no pude descomprimir: {t.Exception?.GetBaseException().Message}"); continue; }
                    if (!string.Equals(t.Result, entry.h, StringComparison.OrdinalIgnoreCase)) { Log($"{entry.p}: el SHA-256 no coincide"); continue; }
                    good = true;
                }
                if (!good) yield break;
                done += e.c; Progress = Mathf.Clamp01(done / (float)total) * .88f;
            }
            try { if (File.Exists(part)) File.Delete(part); } catch { }
            Status = "Comprobando la descarga…"; Progress = .9f; partOk = true;
        }

        /// <summary>Descomprime los bytes de una entrada del .zip (método 8 = deflate, 0 = sin comprimir) y devuelve el SHA-256 del archivo resultante.</summary>
        static string Inflate(string part, string dest, int method)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            using (var inp = File.OpenRead(part)) using (var outp = File.Create(dest))
            {
                if (method == 8) { using (var ds = new DeflateStream(inp, CompressionMode.Decompress)) ds.CopyTo(outp, 1 << 20); }
                else inp.CopyTo(outp, 1 << 20);
            }
            return Sha256(dest);
        }

        /// <summary>Respaldo: baja el .zip entero, comprueba su SHA-256 y lo descomprime en «nuevo». fullOk = false si falló (ya se mostró el error).</summary>
        IEnumerator DownloadFull(string tmp, string zip, string neu)
        {
            fullOk = false; State = St.Downloading; Status = "Descargando la versión " + LatestVersion + "…"; Log("descargando " + pack.browser_download_url);
            try { if (!Directory.Exists(tmp)) Directory.CreateDirectory(tmp); } catch { }
            using (var rq = new UnityWebRequest(pack.browser_download_url, "GET") { downloadHandler = new DownloadHandlerFile(zip) { removeFileOnAbort = true } })
            {
                rq.SetRequestHeader("User-Agent", "JetSkiRivals"); var op = rq.SendWebRequest();
                while (!op.isDone) { Progress = DownloadFraction(rq) * .80f; Status = $"Descargando la versión {LatestVersion}…  {rq.downloadedBytes / 1048576} MB de {Math.Max(1, pack.size) / 1048576} MB"; yield return null; }
                if (rq.result != UnityWebRequest.Result.Success) { Fail("Falló la descarga: " + rq.error); yield break; }
            }
            State = St.Working; Status = "Comprobando la descarga…"; Progress = .80f; float prog = 0; var t1 = Task.Run(() => Sha256(zip, p => prog = p));
            while (!t1.IsCompleted) { Progress = .80f + prog * .08f; yield return null; }
            if (t1.IsFaulted || (!string.IsNullOrEmpty(man.zipSha) && !string.Equals(t1.Result, man.zipSha, StringComparison.OrdinalIgnoreCase))) { Fail("La descarga llegó dañada (no coincide el SHA-256). Probá de nuevo."); yield break; }
            Status = "Descomprimiendo…"; Progress = .90f; var t2 = Task.Run(() => ZipFile.ExtractToDirectory(zip, neu)); while (!t2.IsCompleted) yield return null;
            if (t2.IsFaulted) { Fail("No pude descomprimir la actualización: " + t2.Exception?.GetBaseException().Message); yield break; }
            fullOk = true;
        }

        void Fail(string msg) { State = St.Error; Status = msg; Log("ERROR " + msg); busy = false; }
    }
}
