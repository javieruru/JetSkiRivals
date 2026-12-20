using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Sonido de cada moto, por capas: motor (las vueltas suben al acelerar y bajan al soltar), silbido de turbina según el gas, chorro de agua, rugido y «whoosh» del turbo,
    /// petardeo al soltar el acelerador a toda velocidad y chapoteo al caer de un salto. Sonido 3D: se oye más fuerte mi moto y las cercanas.</summary>
    public class SkiAudio : MonoBehaviour
    {
        AudioSource eng, whine, rush, roar, fx; PlayerSki ps;
        float rev, lastKmh, accel, lastThr, nextPop, airTime, vyS, lastY; bool lastTurbo, inited;
        public bool preview, previewTurbo; public float previewKmh;

        void Start()
        {
            ps = GetComponent<PlayerSki>(); GameAudio.Init();
            eng = Make(GameAudio.Engine, 6f, 45f); whine = Make(GameAudio.Whine, 5f, 38f); rush = Make(GameAudio.Rush, 4f, 30f); roar = Make(GameAudio.Roar, 6f, 50f);
            fx = gameObject.AddComponent<AudioSource>(); fx.spatialBlend = 1f; fx.minDistance = 6f; fx.maxDistance = 55f; fx.rolloffMode = AudioRolloffMode.Linear; fx.dopplerLevel = 0; fx.playOnAwake = false;
        }
        AudioSource Make(AudioClip c, float min, float max)
        {
            var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.spatialBlend = 1f; s.minDistance = min; s.maxDistance = max; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0; s.playOnAwake = false; s.volume = 0; s.Play(); return s;
        }

        float gain;   // 0 = callado (muelle, menús, podio), 1 = sonando

        /// <summary>El motor solo suena en la cuenta regresiva y la carrera. En el muelle/lobby, los menús y el podio no se oye; en la vitrina solo al «probar el turbo».</summary>
        bool Audible()
        {
            if (preview) return previewTurbo;
            var rs = RoomState.Instance; return ps != null && rs != null && (rs.Phase.Value == 1 || rs.Phase.Value == 2);
        }

        void Update()
        {
            if (eng == null || (ps == null && !preview)) return; float dt = Time.deltaTime; if (dt <= 0f) return;
            gain = Mathf.MoveTowards(gain, Audible() ? 1f : 0f, dt * 5f);
            if (gain <= 0.001f) { eng.volume = whine.volume = rush.volume = roar.volume = 0f; if (ps != null) { lastKmh = ps.SpeedKmh; lastTurbo = ps.TurboOn.Value; lastThr = 0f; } airTime = 0f; return; }   // callado: nada de motor ni de efectos
            bool mine = ps != null && ps.IsOwner && !ps.IsBot; float kmh = ps != null ? ps.SpeedKmh : previewKmh; float sp = Mathf.Clamp01(kmh / 90f);
            bool turbo = ps != null ? ps.TurboOn.Value : previewTurbo;
            if (!inited) { lastKmh = kmh; lastY = transform.position.y; inited = true; }
            accel = Mathf.Lerp(accel, (kmh - lastKmh) / dt / 3.6f, 1f - Mathf.Exp(-6f * dt)); lastKmh = kmh;   // m/s² (suavizada)

            // acelerador: real si lo conozco (yo / servidor), estimado por la aceleración en las motos remotas
            float thr = preview ? (previewTurbo ? 1f : 0f) : 0f;
            if (ps != null) { float t = ps.ThrottleNow; thr = float.IsNaN(t) ? Mathf.Clamp01(accel / 1.8f + sp * .2f) : Mathf.Max(0f, t); }

            // revoluciones: suben rápido al pisar, bajan despacio al soltar
            float target = Mathf.Clamp01(.10f + .48f * sp + .48f * thr + (turbo ? .14f : 0f)); float k = target > rev ? 6.5f : 2.0f; rev += (target - rev) * (1f - Mathf.Exp(-k * dt));
            float who = (mine ? 1f : .7f) * gain;
            eng.pitch = Mathf.Lerp(.55f, 2.05f, rev); eng.volume = who * (.18f + .36f * rev + .12f * thr);
            whine.pitch = Mathf.Lerp(.65f, 1.7f, rev); whine.volume = who * Mathf.Clamp01(thr) * Mathf.Clamp01(rev * 1.4f - .1f) * .15f;
            bool air = ps != null && Mathf.Abs(transform.position.y - WaveField.Height(transform.position.x, transform.position.z)) > 1.05f;
            rush.volume = Mathf.Clamp01(sp * sp * 1.1f) * (air ? .2f : 1f) * (mine ? .5f : .35f) * gain; rush.pitch = .8f + sp * .5f;
            roar.volume = Mathf.MoveTowards(roar.volume, turbo ? (mine ? .42f : .28f) * gain : 0f, dt * 4f); roar.pitch = 1f + sp * .25f;

            if (turbo && !lastTurbo) { fx.pitch = Random.Range(.96f, 1.04f); fx.PlayOneShot(GameAudio.Whoosh, 1f); }
            if (!turbo && lastTurbo) fx.PlayOneShot(GameAudio.Backfire, .35f);
            lastTurbo = turbo;
            if (lastThr > .75f && thr < .08f && kmh > 35f && Time.time > nextPop) { nextPop = Time.time + .9f; fx.pitch = Random.Range(.9f, 1.1f); fx.PlayOneShot(GameAudio.Backfire, mine ? .5f : .3f); }
            lastThr = thr;

            // saltos: al volver al agua después de estar en el aire, chapoteo proporcional a la caída
            vyS = Mathf.Lerp(vyS, (transform.position.y - lastY) / dt, 1f - Mathf.Exp(-12f * dt)); lastY = transform.position.y;
            if (air) airTime += dt;
            else { if (airTime > .18f) { fx.pitch = Random.Range(.9f, 1.05f); fx.PlayOneShot(GameAudio.Splash, Mathf.Clamp01(.35f + Mathf.Abs(vyS) * .12f) * (mine ? 1f : .7f)); } airTime = 0f; }
        }
    }
}
