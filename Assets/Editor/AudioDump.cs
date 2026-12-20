using System.IO;
using UnityEditor;
using UnityEngine;
using JetSkiRivals.World;

/// <summary>Vuelca la música y los efectos a archivos WAV para revisarlos numéricamente (nivel, recorte, cortes en el bucle, espectro) sin necesidad de oírlos.</summary>
public static class AudioDump
{
    static void Wav(string path, float[] d, int ch, int sr)
    {
        using (var f = new BinaryWriter(File.Create(path)))
        {
            int n = d.Length; f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 2); f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)ch); f.Write(sr); f.Write(sr * ch * 2); f.Write((short)(ch * 2)); f.Write((short)16);
            f.Write(System.Text.Encoding.ASCII.GetBytes("data")); f.Write(n * 2); foreach (var x in d) f.Write((short)Mathf.Clamp(Mathf.RoundToInt(x * 32767f), -32768, 32767));
        }
    }
    public static void Run()
    {
        string dir = "Screenshots/audio"; Directory.CreateDirectory(dir);
        string[] names = { "menu", "dia", "noche" }; for (int t = 0; t < 3; t++) { var sw = System.Diagnostics.Stopwatch.StartNew(); var d = GameMusic.RenderTrack(t); Wav($"{dir}/musica_{names[t]}.wav", d, 2, GameMusic.SR); Debug.Log($"AUDIO musica_{names[t]} {d.Length / 2 / (float)GameMusic.SR:F1}s generada en {sw.ElapsedMilliseconds} ms"); }
        var clips = new (string, AudioClip)[] { ("motor", GameAudio.Engine), ("agua", GameAudio.Rush), ("turbo_whoosh", GameAudio.Whoosh), ("clic", GameAudio.Click), ("hover", GameAudio.Hover), ("moneda", GameAudio.Coin), ("error", GameAudio.Deny), ("pop", GameAudio.Pop),
            ("turbina", GameAudio.Whine), ("rugido", GameAudio.Roar), ("petardeo", GameAudio.Backfire), ("chapoteo", GameAudio.Splash), ("meta", GameAudio.Chime), ("pip", GameAudio.BeepLo), ("ya", GameAudio.BeepHi), ("oleaje", GameAudio.Waves) };
        foreach (var (n, c) in clips) { var d = new float[c.samples * c.channels]; c.GetData(d, 0); Wav($"{dir}/sfx_{n}.wav", d, c.channels, c.frequency); }
        Debug.Log("AUDIO listo");
    }
}
