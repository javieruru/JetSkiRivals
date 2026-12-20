using UnityEngine;
using JetSkiRivals.Race;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Conducción arcade con flotación sobre las olas. Física en FixedUpdate (independiente de FPS). Mismas órdenes para humano y bot.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class JetSkiController : MonoBehaviour
    {
        public struct Cmd { public float throttle, steer; public bool turbo; }
        public const float BaseMax = 22f, BaseTurbo = 32f, BaseAccel = 14f, BaseTurn = 85f, BaseDrain = .25f, BaseRegen = .08f;
        public float maxSpeed = BaseMax, turboSpeed = BaseTurbo, accel = BaseAccel, turnRate = BaseTurn, drain = BaseDrain, regen = BaseRegen;
        [HideInInspector] public Cmd cmd;
        public float turboEnergy = 1f;
        public bool turboActive;                 // el servidor lo publica (PlayerSki.TurboOn) para los efectos
        public bool inWater = true; public float airHeight;   // sobre el agua / altura sobre la ola (efectos y cámara)
        public bool onRamp;                      // rodando por una rampa (cuenta como «apoyado»)
        float boostT;                            // s que le quedan al impulso de una plataforma
        public bool Boosting => boostT > 0f;
        float stunT, immuneT, slowT;             // modo power-ups: girando por un golpe / protegida un rato / frenada por la oleada
        public bool Stunned => stunT > 0f; public bool Slowed => slowT > 0f; public bool Immune => stunT > 0f || immuneT > 0f;
        /// <summary>Golpe de torpedo o barril (solo servidor): la moto gira y pierde el control unos segundos. Devuelve false si estaba protegida.</summary>
        public bool Hit(float secs) { if (Immune) return false; stunT = secs; boostT = 0f; return true; }
        public void Slow(float secs) { slowT = Mathf.Max(slowT, secs); }
        public void ClearEffects() { stunT = immuneT = slowT = boostT = 0f; }

        // flotación: muelle amortiguado hacia la superficie de la ola
        public float restHeight = 0.4f, springK = 40f, springC = 8f;
        const float G = 9.81f;
        public int lvEngine, lvTurboDur, lvTurboRec, lvHandling;

        public void Impulse(Vector3 dv) { rb.AddForce(dv, ForceMode.VelocityChange); }
        /// <summary>Aplica las mejoras de la tienda (0–5). Solo las usa el servidor, que es quien simula.</summary>
        public void SetLevels(int engine, int turboDur, int turboRec, int handling)
        {
            lvEngine = engine; lvTurboDur = turboDur; lvTurboRec = turboRec; lvHandling = handling;
            maxSpeed = BaseMax * (1f + .04f * engine); turboSpeed = BaseTurbo * (1f + .04f * engine); accel = BaseAccel * (1f + .05f * engine);
            drain = BaseDrain / (1f + .2f * turboDur); regen = BaseRegen * (1f + .25f * turboRec); turnRate = BaseTurn * (1f + .04f * handling);
        }
        Rigidbody rb;

        // mini saltos: al pasar la cresta de una ola a buena velocidad la moto sale despedida un poco hacia arriba, como una de verdad sobre el oleaje
        public const float HopMinSpeed = 10f;
        float prevWy, hopRise, hopCd; bool prevInit;
        public static int TotalHops; public static bool LogHops;   // solo para el registro de pruebas

        /// <summary>Plataforma de impulso (solo servidor): empujón al entrar y más velocidad máxima y aceleración mientras dura.</summary>
        public void PadBoost(float secs)
        {
            if (boostT <= 0.02f && rb != null) rb.AddForce(transform.forward * 5f, ForceMode.VelocityChange);
            boostT = Mathf.Max(boostT, secs);
        }

        void Awake() { rb = GetComponent<Rigidbody>(); rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ; rb.linearDamping = 0.6f; rb.angularDamping = 3f; }

        void FixedUpdate()
        {
            if (rb.isKinematic) return;
            float dt = Time.fixedDeltaTime; var cm = cmd;
            if (stunT > 0f) { stunT -= dt; cm = default; if (stunT <= 0f) immuneT = 2f; } else if (immuneT > 0f) immuneT -= dt;
            if (slowT > 0f) slowT -= dt;
            bool turboOn = cm.turbo && cm.throttle > 0 && turboEnergy > 0.02f; turboActive = turboOn;
            turboEnergy = Mathf.Clamp01(turboEnergy + (turboOn ? -drain : regen) * dt);
            float top = turboOn ? turboSpeed : maxSpeed; bool boost = boostT > 0f; if (boost) { boostT -= dt; top = Mathf.Max(top, turboSpeed * 1.12f); }
            if (slowT > 0f) top = Mathf.Min(top, maxSpeed * .5f);
            Vector3 fwd = transform.forward; float v = Vector3.Dot(rb.linearVelocity, fwd);
            if (cm.throttle > 0 && v < top) rb.AddForce(fwd * (cm.throttle * accel * (turboOn ? 1.25f : 1f) * (boost ? 1.8f : 1f)), ForceMode.Acceleration);
            else if (cm.throttle < 0) rb.AddForce(fwd * (cm.throttle * accel * 0.7f), ForceMode.Acceleration);
            if (slowT > 0f && v > top) rb.AddForce(-fwd * (v - top) * 2.2f, ForceMode.Acceleration);   // la oleada frena de golpe a quien iba más rápido
            var lat = Vector3.Dot(rb.linearVelocity, transform.right); rb.AddForce(-transform.right * lat * 3f * (inWater ? 1f : .15f), ForceMode.Acceleration);
            if (stunT > 0f)   // golpeada: gira sobre sí misma y se frena
            {
                rb.MoveRotation(rb.rotation * Quaternion.Euler(0, 560f * dt, 0)); var hv = rb.linearVelocity; hv.y = 0; rb.AddForce(-hv * 2.6f, ForceMode.Acceleration);
            }
            else if (inWater) rb.MoveRotation(rb.rotation * Quaternion.Euler(0, cm.steer * turnRate * Mathf.Clamp01(Mathf.Abs(v) / 6f) * dt, 0));
            else rb.MoveRotation(rb.rotation * Quaternion.Euler(0, cm.steer * turnRate * .25f * dt, 0));   // en el aire casi no hay control

            // --- olas: gravedad + empuje del agua (nunca tira hacia abajo) + deslizamiento por la pendiente ---
            var p = rb.position; float wy = WaveField.Sample(p.x, p.z, out var n);
            float target = wy + restHeight + G / springK, depth = target - p.y; float vy = rb.linearVelocity.y;
            float ay = -G; inWater = depth > 0f; airHeight = Mathf.Max(0f, p.y - (wy + restHeight));
            // --- rampas: suelo sólido por encima del agua. Solo si la moto viene por arriba (por los costados y por detrás la frenan las barandas) ---
            onRamp = false; float gh = TrackFeatures.GroundHeight(p.x, p.z, out var gg);
            if (gh > 0.03f && p.y >= gh + restHeight - .5f)
            {
                float floorY = gh + restHeight;
                if (p.y <= floorY + .05f)
                {
                    var vel = rb.linearVelocity; float vg = vel.x * gg.x + vel.z * gg.y;   // velocidad vertical que pide la pendiente
                    if (p.y < floorY) { p = new Vector3(p.x, floorY, p.z); rb.position = p; }
                    if (vel.y < vg) { vel.y = vg; rb.linearVelocity = vel; vy = vg; }
                    onRamp = true; inWater = true; airHeight = 0f;
                }
            }
            // --- mini saltos por las olas: la superficie sube bajo la moto (sr) y, cuando deja de subir (cresta), sigue subiendo un rato ---
            float sr = prevInit ? (wy - prevWy) / dt : 0f; prevWy = wy; prevInit = true; hopCd -= dt;
            if (inWater && !onRamp && stunT <= 0f && v > HopMinSpeed)
            {
                if (sr > .5f) hopRise = Mathf.Max(hopRise, sr);
                else if (hopRise > 0f && sr < hopRise * .45f)
                {
                    if (hopCd <= 0f && hopRise >= .8f)
                    {
                        float k = Mathf.InverseLerp(HopMinSpeed, 30f, v), vyHop = Mathf.Clamp(1.9f + hopRise * .85f + k * 1.1f, 2.3f, 3.6f);
                        if (vy < vyHop) { var lv = rb.linearVelocity; lv.y = vyHop; rb.linearVelocity = lv; vy = vyHop; depth = Mathf.Min(depth, 0f); inWater = false; TotalHops++; if (LogHops) Debug.Log($"[JSR] HOP vy={vyHop:0.0} subida={hopRise:0.0} v={v:0.0}"); }
                        hopCd = .8f;
                    }
                    hopRise = 0f;
                }
            }
            else hopRise = 0f;
            if (inWater && !onRamp)
            {
                ay += Mathf.Clamp(springK * depth - springC * vy, 0f, 120f);
                rb.AddForce(new Vector3(n.x, 0, n.z) * (G * 0.6f), ForceMode.Acceleration);
            }
            rb.AddForce(Vector3.up * ay, ForceMode.Acceleration);
        }
    }
}
