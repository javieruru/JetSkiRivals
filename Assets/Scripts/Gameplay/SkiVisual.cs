using UnityEngine;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Aspecto de la moto: color de equipo (pintura), color del chaleco y balanceo sobre las olas (cabeceo, alabeo en las curvas, saltos).</summary>
    public class SkiVisual : MonoBehaviour
    {
        public static readonly Color[] Team = { new Color(.07f, .60f, .66f), new Color(1f, .50f, .05f), new Color(.10f, .78f, .30f), new Color(.90f, .10f, .12f) };
        public Renderer[] hood, stripe, vest; public PilotRigs pilot;
        public Transform root;                 // la moto (con Rigidbody); este objeto es su hijo visual
        public float tiltGain = 2.2f;          // exagera la pendiente de la ola para que se note el balanceo

        Vector3 lastPos, nSmooth = Vector3.up; float lastYaw, roll, pitch, yawRate, vyS; bool init;

        public void Apply(int ci)
        {
            ci = Mathf.Clamp(ci, 0, Team.Length - 1);
            Paint(hood, Team[ci]); Paint(stripe, Color.Lerp(Team[ci], Color.black, .45f)); if (pilot) pilot.SetHat(Team[ci]);
        }
        public void ApplyVest(Color c) { if (pilot) pilot.SetVest(c); else Paint(vest, c); }
        public void ApplyLook(int look) { if (pilot) pilot.Apply(look); }

        static void Paint(Renderer[] rs, Color c)
        {
            if (rs == null) return;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in rs) { if (r == null) continue; r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb); }
        }

        void LateUpdate()
        {
            if (root == null) root = transform.parent; float dt = Time.deltaTime; if (dt <= 0f || root == null) return;
            var p = root.position; float yaw = root.eulerAngles.y;
            if (!init) { lastPos = p; lastYaw = yaw; init = true; return; }
            Vector3 vel = (p - lastPos) / dt; lastPos = p; float yr = Mathf.DeltaAngle(lastYaw, yaw) / dt; lastYaw = yaw;
            if (dt > .1f) return;
            yawRate = Mathf.Lerp(yawRate, yr, 1f - Mathf.Exp(-8f * dt)); vyS = Mathf.Lerp(vyS, vel.y, 1f - Mathf.Exp(-6f * dt));
            WaveField.Sample(p.x, p.z, out var n);
            n = Vector3.Slerp(Vector3.up, n, Mathf.Clamp01(tiltGain / 1.2f * .55f)).normalized;      // pendiente amplificada
            nSmooth = Vector3.Slerp(nSmooth, n, 1f - Mathf.Exp(-9f * dt));
            float speed = new Vector2(vel.x, vel.z).magnitude;
            float wantRoll = Mathf.Clamp(-yawRate * .16f * Mathf.Clamp01(speed / 10f), -24f, 24f);                       // se inclina hacia dentro de la curva
            float wantPitch = Mathf.Clamp(-Mathf.Atan2(vyS, Mathf.Max(speed, 4f)) * Mathf.Rad2Deg * 1.5f, -16f, 16f) - Mathf.Clamp01(speed / 20f) * 2.5f;   // proa arriba al planear y al subir la ola
            roll = Mathf.Lerp(roll, wantRoll, 1f - Mathf.Exp(-7f * dt)); pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-9f * dt));
            var align = Quaternion.FromToRotation(root.up, nSmooth);
            transform.rotation = align * root.rotation * Quaternion.Euler(pitch, 0, roll);
        }
    }
}
