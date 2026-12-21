using UnityEngine;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Sienta al piloto: cadera en el asiento, manos en el manillar, pies en los apoyos. Se inclina al girar. IK analítico de dos huesos.</summary>
    public class RiderIK : MonoBehaviour
    {
        public Transform visualRoot, seat, gripL, gripR, footL, footR;
        public float baseLean = 22f, rollMax = 12f;
        Transform pelvis, spine1, spine2, spine3, head, uaL, laL, hL, uaR, laR, hR, thL, caL, ftL, thR, caR, ftR;
        Transform[] all; Vector3[] restPos; Quaternion[] restRot; float roll; float lastYaw;

        Transform F(Transform root, string n) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        void Awake()
        {
            var r = transform;
            pelvis = F(r, "pelvis"); spine1 = F(r, "spine_01"); spine2 = F(r, "spine_02"); spine3 = F(r, "spine_03"); head = F(r, "Head");
            uaL = F(r, "upperarm_l"); laL = F(r, "lowerarm_l"); hL = F(r, "hand_l"); uaR = F(r, "upperarm_r"); laR = F(r, "lowerarm_r"); hR = F(r, "hand_r");
            thL = F(r, "thigh_l"); caL = F(r, "calf_l"); ftL = F(r, "foot_l"); thR = F(r, "thigh_r"); caR = F(r, "calf_r"); ftR = F(r, "foot_r");
            all = new[] { pelvis, spine1, spine2, spine3, head, uaL, laL, hL, uaR, laR, hR, thL, caL, ftL, thR, caR, ftR };
            restPos = new Vector3[all.Length]; restRot = new Quaternion[all.Length];
            for (int i = 0; i < all.Length; i++) if (all[i]) { restPos[i] = all[i].localPosition; restRot[i] = all[i].localRotation; }
            lastYaw = visualRoot ? visualRoot.eulerAngles.y : 0;
        }

        void LateUpdate()
        {
            if (pelvis == null || seat == null) return;
            for (int i = 0; i < all.Length; i++) if (all[i]) { all[i].localPosition = restPos[i]; all[i].localRotation = restRot[i]; }
            // inclinación en curva: velocidad de guiñada suavizada
            float yaw = visualRoot.eulerAngles.y; float rate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(Time.deltaTime, 1e-4f); lastYaw = yaw;
            roll = Mathf.Lerp(roll, Mathf.Clamp(rate / 60f, -1f, 1f), 1 - Mathf.Exp(-8f * Time.deltaTime));
            Vector3 right = visualRoot.right, fwd = visualRoot.forward, up = visualRoot.up;

            pelvis.position = seat.position;
            pelvis.rotation = Quaternion.AngleAxis(baseLean, right) * pelvis.rotation;
            spine2.rotation = Quaternion.AngleAxis(8f, right) * spine2.rotation;
            spine3.rotation = Quaternion.AngleAxis(8f, right) * spine3.rotation;
            spine1.rotation = Quaternion.AngleAxis(-roll * rollMax, fwd) * spine1.rotation;
            if (head) head.rotation = Quaternion.AngleAxis(-(baseLean + 16f) * 0.8f, right) * head.rotation;

            Solve(uaL, laL, hL, gripL, (-right * .6f - up * .8f - fwd * .3f));
            Solve(uaR, laR, hR, gripR, (right * .6f - up * .8f - fwd * .3f));
            Solve(thL, caL, ftL, footL, (fwd + -right * .35f + up * .2f));
            Solve(thR, caR, ftR, footR, (fwd + right * .35f + up * .2f));
        }

        static void Solve(Transform a, Transform b, Transform c, Transform target, Vector3 pole)
        {
            if (!a || !b || !c || !target) return;
            Vector3 A = a.position, B = b.position, C = c.position, T = target.position;
            float l1 = (B - A).magnitude, l2 = (C - B).magnitude, d = Mathf.Clamp((T - A).magnitude, 0.01f, l1 + l2 - 0.002f);
            Vector3 dir = (T - A).normalized; Vector3 perp = Vector3.ProjectOnPlane(pole, dir).normalized;
            float x = (d * d + l1 * l1 - l2 * l2) / (2f * d); float h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            Vector3 elbow = A + dir * x + perp * h;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - A) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, T - b.position) * b.rotation;
        }
    }
}
