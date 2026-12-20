using Unity.Netcode;
using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Las mismas olas que dibuja el shader del agua (JSRCommon.hlsl), calculadas en CPU para la física y la inclinación de las motos.
    /// El tiempo se alinea con el reloj del servidor para que todos los jugadores vean (y sientan) las mismas olas.</summary>
    public static class WaveField
    {
        // (dirX, dirZ, longitud de onda, amplitud). DEBE coincidir con JSR_W del shader.
        static readonly Vector4[] W =
        {
            new Vector4( 0.98f,  0.20f, 48f, 0.55f), new Vector4( 0.80f, -0.60f, 31f, 0.30f), new Vector4( 0.30f,  0.95f, 22f, 0.22f),
            new Vector4(-0.60f,  0.80f, 14f, 0.12f), new Vector4( 0.90f,  0.43f,  9f, 0.06f), new Vector4(-0.20f, -0.98f,  6f, 0.04f)
        };
        public static float Amp = 0.8f;      // escala global de altura (la fija TimeOfDay)
        public static double Time;           // tiempo de olas (continuo), alineado con el servidor
        static double offset;

        /// <summary>Se llama una vez por fotograma (WaterSurface). Mantiene un desfase suave entre el reloj local y el del servidor.</summary>
        public static void Tick()
        {
            double local = UnityEngine.Time.timeAsDouble; var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) { double want = nm.ServerTime.Time - local; offset = Mathf.Abs((float)(want - offset)) > 5 ? want : offset + (want - offset) * 0.05; }
            else offset = 0;
            Time = local + offset;
        }

        public static float Height(float x, float z) => Height(x, z, Time);

        public static float Height(float x, float z, double t)
        {
            float h = 0;
            for (int i = 0; i < W.Length; i++)
            {
                var w = W[i]; var d = new Vector2(w.x, w.y).normalized; float k = 6.2831853f / w.z, om = Mathf.Sqrt(9.81f * k) * 0.75f;
                float th = k * (d.x * x + d.y * z) - om * (float)(t % 100000.0) + i * 1.7f;
                h += w.w * Amp * (Mathf.Exp(Mathf.Sin(th) - 1f) - 0.4658f);
            }
            return h;
        }

        /// <summary>Altura y normal de la superficie en (x,z).</summary>
        public static float Sample(float x, float z, out Vector3 normal) => Sample(x, z, Time, out normal);

        public static float Sample(float x, float z, double t, out Vector3 normal)
        {
            float h = 0, gx = 0, gz = 0;
            for (int i = 0; i < W.Length; i++)
            {
                var w = W[i]; var d = new Vector2(w.x, w.y).normalized; float k = 6.2831853f / w.z, om = Mathf.Sqrt(9.81f * k) * 0.75f;
                float th = k * (d.x * x + d.y * z) - om * (float)(t % 100000.0) + i * 1.7f; float e = Mathf.Exp(Mathf.Sin(th) - 1f), A = w.w * Amp;
                h += A * (e - 0.4658f); float gs = A * e * Mathf.Cos(th) * k; gx += gs * d.x; gz += gs * d.y;
            }
            normal = new Vector3(-gx, 1f, -gz).normalized; return h;
        }
    }
}
