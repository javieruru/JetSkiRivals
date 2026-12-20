using UnityEngine;
using JetSkiRivals.Net;
namespace JetSkiRivals.Gameplay
{
    public class FollowCamera : MonoBehaviour
    {
        public Transform target; public Vector3 offset = new Vector3(0, 2.2f, -6f);
        float smoothY, heldYaw; bool init; float fov = 60f; PlayerSki ps; Camera cam;
        void Awake() { cam = GetComponent<Camera>(); if (cam) fov = cam.fieldOfView; }
        void LateUpdate()
        {
            if (!target) { init = false; return; }
            if (ps == null || ps.transform != target) ps = target.GetComponent<PlayerSki>();
            // la cámara sigue la altura de la ola suavizada: así no «salta» con cada oleaje
            var tp = target.position; if (!init) { smoothY = tp.y; init = true; }
            smoothY = Mathf.Lerp(smoothY, tp.y, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            bool turbo = ps != null && ps.TurboOn.Value; var off = offset + (turbo ? new Vector3(0, .15f, -1.0f) : Vector3.zero);
            // golpeada y girando: la cámara mantiene el rumbo de antes del golpe (si no, la pantalla entera da vueltas)
            bool stun = ps != null && ps.Stunned.Value; if (!stun) heldYaw = target.eulerAngles.y; var trot = stun ? Quaternion.Euler(0, heldYaw, 0) : target.rotation;
            var anchor = new Vector3(tp.x, smoothY, tp.z); var want = anchor + trot * off;
            transform.position = Vector3.Lerp(transform.position, want, 1 - Mathf.Exp(-6f * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(anchor + Vector3.up * 1.2f - transform.position), 1 - Mathf.Exp(-8f * Time.deltaTime));
            if (cam) { fov = Mathf.Lerp(fov, turbo ? 74f : 62f, 1f - Mathf.Exp(-4f * Time.deltaTime)); cam.fieldOfView = fov; }
        }
    }
}
