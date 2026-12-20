using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.Inputs;
using JetSkiRivals.World;
namespace JetSkiRivals.Gameplay
{
    public class FollowCamera : MonoBehaviour
    {
        public Transform target; public Vector3 offset = new Vector3(0, 2.2f, -6f);
        float smoothY, heldYaw; bool init, wasBack; Transform lastTarget; Vector3 lastTp; float fov = 60f; PlayerSki ps; Camera cam;
        static float Exp(float k) => 1f - Mathf.Exp(-k * Time.deltaTime);
        void Awake() { cam = GetComponent<Camera>(); if (cam) fov = cam.fieldOfView; }
        void LateUpdate()
        {
            if (!target) { init = false; return; }
            if (ps == null || ps.transform != target) ps = target.GetComponent<PlayerSki>();
            // la cámara sigue la altura de la ola suavizada: así no «salta» con cada oleaje
            var tp = target.position; if (!init) { smoothY = tp.y; init = true; }
            smoothY = Mathf.Lerp(smoothY, tp.y, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            bool turbo = ps != null && ps.TurboOn.Value; var off = offset + (turbo ? new Vector3(0, .15f, -1.0f) : Vector3.zero);
            float dm = Settings.CamDist == 0 ? .8f : Settings.CamDist == 2 ? 1.35f : 1f; off = new Vector3(off.x, off.y * Mathf.Lerp(1f, dm, .6f), off.z * dm);   // distancia elegida en Ajustes
            // golpeada y girando: la cámara mantiene el rumbo de antes del golpe (si no, la pantalla entera da vueltas)
            bool stun = ps != null && ps.Stunned.Value; if (!stun) heldYaw = target.eulerAngles.y; var trot = stun ? Quaternion.Euler(0, heldYaw, 0) : target.rotation;
            var anchor = new Vector3(tp.x, smoothY, tp.z);
            // MIRAR ATRÁS (Q / hombro del mando / botón ATRÁS): la cámara pasa delante de la moto y mira hacia atrás, para ver quién te sigue. Al cambiar de vista salta de golpe (no atraviesa la moto)
            bool back = (LocalInput.LookBack && ps != null && ps.IsOwner) || LocalInput.ForceLookBack; bool snap = back != wasBack; wasBack = back;
            // moto nueva a seguir o teletransportada (parrilla, revancha, vuelta al muelle): la cámara salta con ella en vez de cruzar el mapa volando
            if (target != lastTarget || (tp - lastTp).sqrMagnitude > 25f * 25f) { snap = true; smoothY = tp.y; anchor = new Vector3(tp.x, smoothY, tp.z); }
            lastTarget = target; lastTp = tp;
            if (back) off = new Vector3(0, 2.7f, 4.6f + (turbo ? 1f : 0f));
            var want = anchor + trot * off; var lookAt = back ? anchor + trot * new Vector3(0, .6f, -14f) : anchor + Vector3.up * 1.2f;
            if (snap) { transform.position = want; transform.rotation = Quaternion.LookRotation(lookAt - want); }
            else
            {
                transform.position = Vector3.Lerp(transform.position, want, 1 - Mathf.Exp(-(back ? 12f : 6f) * Time.deltaTime));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt - transform.position), 1 - Mathf.Exp(-(back ? 14f : 8f) * Time.deltaTime));
            }
            // más velocidad = campo de visión más abierto; a toda velocidad la cámara vibra un poco y un aterrizaje fuerte la sacude (SkiFx.CamKick)
            float sp = ps != null ? Mathf.Clamp01(ps.SpeedKmh / 100f) : 0f;
            if (cam) { fov = Mathf.Lerp(fov, (turbo ? 72f : 62f) + Settings.FovOffset + (Settings.CamFx ? sp * 7f : 0f), 1f - Exp(4f)); cam.fieldOfView = fov; }
            float amp = Settings.CamFx ? Mathf.Max(SkiFx.CamKick, Mathf.Max(0f, sp - .7f) * .35f * (turbo ? 1.4f : 1f)) : 0f; SkiFx.CamKick = Mathf.MoveTowards(SkiFx.CamKick, 0f, Time.deltaTime * 2.6f);
            if (amp > .005f)
            {
                float t = Time.time * 38f; var jit = new Vector3(Mathf.PerlinNoise(t, 3.1f) - .5f, Mathf.PerlinNoise(7.7f, t) - .5f, 0f) * 2f;
                transform.rotation *= Quaternion.Euler(jit.y * amp * 1.6f, jit.x * amp * 1.6f, jit.x * amp * .6f);
            }
        }
    }
}
