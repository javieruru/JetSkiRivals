using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.Race;

namespace JetSkiRivals.World
{
    /// <summary>Parte visible y «de bolsillo» de los extras del circuito (la física de rampas e impulsos la hace el servidor):
    /// barriles y plataformas que flotan con las olas, monedas que giran y se recogen (cada jugador junta las suyas; el premio se guarda en SU saldo),
    /// avisos de salto/impulso y sus sonidos. Los objetos los crea el constructor de escena en el mismo orden que TrackFeatures.</summary>
    public class TrackFeaturesView : MonoBehaviour
    {
        public static int Collected;                                   // monedas recogidas en esta carrera (se suman al premio)
        public static string BannerText = ""; public static float BannerUntil; public static Color BannerCol = Color.white;

        public Transform[] coinObjs, floaters; public float[] floatOffset; public bool[] floatTilt;

        bool[] taken; int lastLap = -1, lastPhase = -1, chain; float chainT, airT, airPeak; bool inPad, wasAir, jumpSnd, showing = true;

        /// <summary>Cada circuito trae su propio juego de monedas: al activarse (cambio de circuito) vuelve a evaluar la fase de la sala.</summary>
        void OnEnable() { lastPhase = -1; lastLap = -1; if (taken != null) { for (int i = 0; i < taken.Length; i++) taken[i] = false; ShowCoins(false); } }

        void Start()
        {
            TrackFeatures.Build(); if (coinObjs == null) coinObjs = new Transform[0]; int n = coinObjs.Length; taken = new bool[n];
            if (n != TrackFeatures.Coins.Length) { Debug.LogWarning($"[JSR] monedas: la escena tiene {n} y el circuito {TrackFeatures.Coins.Length}; reconstruí la escena."); coinObjs = new Transform[0]; taken = new bool[0]; }
            ShowCoins(false);
        }

        public static void Banner(string text, Color col, float secs = 1.6f) { BannerText = text; BannerCol = col; BannerUntil = Time.realtimeSinceStartup + secs; }

        void ShowCoins(bool on)
        {
            showing = on; for (int i = 0; i < coinObjs.Length; i++) if (coinObjs[i] != null) coinObjs[i].gameObject.SetActive(on && !taken[i]);
        }

        void Update()
        {
            float dt = Time.deltaTime; WaveFloat(dt);
            var rs = RoomState.Instance; int phase = rs != null ? rs.Phase.Value : 0;
            if (phase != lastPhase)
            {
                if (phase <= 1) { Collected = 0; lastLap = -1; for (int i = 0; i < taken.Length; i++) taken[i] = false; airT = 0; wasAir = false; }
                if (phase == 3 && lastPhase == 2) Debug.Log($"[JSR] MONEDAS recogidas en la carrera: {Collected}");
                lastPhase = phase; ShowCoins(phase == 1 || phase == 2);
            }
            if (showing) { float t = Time.time; for (int i = 0; i < coinObjs.Length; i++) { var c = coinObjs[i]; if (c == null || !c.gameObject.activeSelf) continue; var p = TrackFeatures.Coins[i]; c.position = new Vector3(p.x, p.y + Mathf.Sin(t * 2.2f + i) * .12f, p.z); c.rotation = Quaternion.Euler(0, t * 160f + i * 40f, 0); } }

            PlayerSki me = null; foreach (var s in PlayerSki.Registry.All) if (s != null && !s.IsBot && s.IsOwner) { me = s; break; }
            if (me == null || phase != 2 || rs == null || !rs.CanDrive || me.FinishTime.Value >= 0f) { if (me == null || phase != 2) { inPad = false; airT = 0; wasAir = false; } return; }
            var pos = me.transform.position; int N = TrackData.GateCount;

            // monedas (se vuelven a poner al empezar cada vuelta)
            int lap = me.RaceGates.Value / N; if (lap != lastLap) { lastLap = lap; for (int i = 0; i < taken.Length; i++) taken[i] = false; ShowCoins(true); }
            chainT -= dt; if (chainT <= 0) chain = 0;
            for (int i = 0; i < coinObjs.Length; i++)
            {
                if (taken[i]) continue; var cp = TrackFeatures.Coins[i]; float dx = cp.x - pos.x, dz = cp.z - pos.z;
                if (dx * dx + dz * dz > TrackFeatures.CoinRadius * TrackFeatures.CoinRadius || Mathf.Abs(cp.y - pos.y) > TrackFeatures.CoinDy) continue;
                taken[i] = true; coinObjs[i].gameObject.SetActive(false); Collected += TrackFeatures.CoinValue[i]; chain++; chainT = 1.2f;
                GameAudio.Play(GameAudio.Coin, .75f, 1f + .06f * Mathf.Min(chain, 8));
            }

            // plataforma de impulso (el empujón lo da el servidor; aquí el aviso y el sonido)
            bool pad = TrackFeatures.InPad(pos); if (pad && !inPad) { GameAudio.PlayBoost(); Banner("¡IMPULSO!", new Color(.3f, .95f, 1f), 1.1f); } inPad = pad;

            // saltos: tiempo en el aire por encima de la superficie (ola o rampa)
            float surf = Mathf.Max(WaveField.Height(pos.x, pos.z), TrackFeatures.GroundHeight(pos.x, pos.z, out _)); float up = pos.y - surf; bool air = up > 1.05f;
            if (air) { airT += dt; airPeak = Mathf.Max(airPeak, up); if (!jumpSnd && airT > .12f) { jumpSnd = true; GameAudio.PlayJump(); } }
            else if (wasAir)
            {
                if (airT > .55f) { int b = Mathf.Max(1, Mathf.RoundToInt(airT * 4f)); Collected += b; Banner($"¡SALTO!  +{b}", new Color(1f, .85f, .2f), 1.8f); GameAudio.PlayCoin(); Debug.Log($"[JSR] SALTO aire={airT:F2}s altura={airPeak:F1}m velocidad={me.SpeedKmh:F0}km/h bonus=+{b}"); }
                airT = 0; airPeak = 0; jumpSnd = false;
            }
            wasAir = air;
        }

        void WaveFloat(float dt)
        {
            if (floaters == null) return;
            for (int i = 0; i < floaters.Length; i++)
            {
                var t = floaters[i]; if (t == null) continue; var p = t.position; float h = WaveField.Sample(p.x, p.z, out var nrm);
                t.position = new Vector3(p.x, h + floatOffset[i], p.z);
                if (floatTilt[i]) { var fwd = Vector3.ProjectOnPlane(t.forward, nrm); if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(Vector3.forward, nrm); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(fwd, nrm), 1f - Mathf.Exp(-6f * dt)); }
            }
        }
    }
}
