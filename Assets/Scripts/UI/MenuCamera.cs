using UnityEngine;
using JetSkiRivals.Gameplay;

namespace JetSkiRivals.UI
{
    /// <summary>Cámara del menú: orbita la moto de vitrina (con el mar y el cielo de la hora elegida detrás). Cede el control a FollowCamera en cuanto hay una moto que seguir.</summary>
    public class MenuCamera : MonoBehaviour
    {
        public static int Mode;            // 0 principal · 1 tienda (más cerca) · 2 tienda, vista trasera (turbo) · 3 piloto (primer plano)
        public Transform focus; FollowCamera fc; Camera cam; float t, yaw = 30f, dist = 8f, height = 2f, shift = 2f, fov = 38f, lift = .35f;
        void Awake() { fc = GetComponent<FollowCamera>(); cam = GetComponent<Camera>(); }
        void LateUpdate()
        {
            if (fc != null && fc.target != null) return;
            if (focus == null) { if (SkiVitrina.Instance == null) return; focus = SkiVitrina.Instance.transform; }
            if (!focus.gameObject.activeInHierarchy) return;
            t += Time.unscaledDeltaTime; float k = 1f - Mathf.Exp(-2.5f * Time.unscaledDeltaTime);
            float wantYaw = Mode == 3 ? 12f + Mathf.Sin(t * .32f) * 38f : Mode == 2 ? 168f + Mathf.Sin(t * .5f) * 14f : (Mode == 1 ? 38f : 28f) + Mathf.Sin(t * .16f) * (Mode == 1 ? 40f : 52f);
            float wantDist = Mode == 0 ? 8.2f : Mode == 3 ? 4.1f : 7.6f, wantH = Mode == 0 ? 1.9f : Mode == 3 ? .5f : 1.7f, wantShift = Mode == 0 ? 2.5f : Mode == 3 ? .72f : 2.3f, wantLift = Mode == 3 ? .62f : .35f;
            yaw = Mathf.LerpAngle(yaw, wantYaw, k); dist = Mathf.Lerp(dist, wantDist, k); height = Mathf.Lerp(height, wantH, k); shift = Mathf.Lerp(shift, wantShift, k); lift = Mathf.Lerp(lift, wantLift, k);
            var c = focus.position + Vector3.up * lift; var pos = c + Quaternion.Euler(0, yaw, 0) * Vector3.forward * dist + Vector3.up * height;
            var rot = Quaternion.LookRotation(c - pos); var look = c - rot * Vector3.right * shift;   // desplaza el encuadre: la moto queda a la derecha del menú
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos)); if (cam) { fov = Mathf.Lerp(fov, Mode == 3 ? 30f : 36f, k); cam.fieldOfView = fov; }
        }
    }
}
