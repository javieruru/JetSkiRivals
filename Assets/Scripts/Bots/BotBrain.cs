using UnityEngine;
using JetSkiRivals.Gameplay;
using JetSkiRivals.Net;
using JetSkiRivals.Race;

namespace JetSkiRivals.Bots
{
    /// <summary>IA de bot de carrera (solo anfitrión). Sigue la línea del circuito con las MISMAS órdenes que una persona (acelerar, girar, turbo).
    /// La dificultad cambia aceleración máxima, error de rumbo, reacción, uso del turbo y cuánto frena en curva.</summary>
    [RequireComponent(typeof(JetSkiController))]
    public class BotBrain : MonoBehaviour
    {
        public BotProfile profile; public int seed;
        JetSkiController ctl; Rigidbody rb; PlayerSki ski;
        Vector3 waypoint; bool hasWp, idxInit; int idx;
        float nextThink, stuckT, reverseUntil, reverseSteer, turboUntil, turboCool, steerCmd, errBias, nextErr, lineOff, thr = 1, raceThr = 1; bool turboNow;
        float itemUseAt, lastSharp; int lastItem;

        void Awake() { ctl = GetComponent<JetSkiController>(); rb = GetComponent<Rigidbody>(); ski = GetComponent<PlayerSki>(); }
        void OnEnable() { Random.InitState(seed + (int)(Time.realtimeSinceStartup * 100)); lineOff = Random.Range(-5f, 5f); }

        /// <summary>Punto de la línea unos metros adelante, desplazado hacia un lado para no formar fila; frena según lo cerrada que sea la curva.</summary>
        bool RaceDrive()
        {
            var rm = RaceManager.Instance; var rs = RoomState.Instance; if (rm == null || rs == null || rs.Phase.Value != 2) return false;
            Vector3 pos = transform.position; float speed = Vector3.Dot(rb.linearVelocity, transform.forward);
            idx = idxInit ? TrackData.Nearest(pos, idx, 40) : TrackData.NearestGlobal(pos); idxInit = true;
            float look = Mathf.Clamp(Mathf.Max(0, speed) * .8f + 8f, 12f, 30f); int a = TrackData.Ahead(idx, look);
            float off = Mathf.Clamp(lineOff, -6f, 6f) * (1f - Mathf.Clamp01(TrackData.TurnAhead(idx, 30f) / 40f) * .7f);   // en curva cerrada se pega a la línea
            waypoint = TrackData.Pts[a] + TrackData.Right[a] * off; hasWp = true;
            float sharp = Mathf.Clamp01((TrackData.TurnAhead(idx, 45f) - 8f) / 50f); lastSharp = sharp;
            raceThr = ski.finishedServer ? .35f : Mathf.Lerp(1f, .62f, sharp * Mathf.Lerp(.7f, 1f, (float)profile.difficulty / 3f) * (profile.difficulty == BotDifficulty.Facil ? 1.3f : 1f));
            if (Time.time >= nextThink)   // el turbo se decide con la misma cadencia que la dirección
            {
                if (!ski.finishedServer && sharp < .12f && ctl.turboEnergy > .5f && Time.time > turboCool && Random.value < profile.turboUsage * .3f) { turboUntil = Time.time + Random.Range(1.2f, 2.4f); turboCool = turboUntil + Random.Range(2f, 4f); }
            }
            turboNow = Time.time < turboUntil && ctl.turboEnergy > .05f;
            return true;
        }

        void FixedUpdate()
        {
            if (profile == null || ski == null) return;
            var room = RoomState.Instance;
            if (room == null || room.Phase.Value != 2 && !(room.Phase.Value == 1 && room.CanDrive)) { ctl.cmd = default; idxInit = false; stuckT = 0; return; }
            if (!room.CanDrive || room.Phase.Value == 3) { ctl.cmd = default; return; }
            Vector3 pos = transform.position; float speed = Vector3.Dot(rb.linearVelocity, transform.forward);
            if (ski.finishedServer) { ctl.cmd = new JetSkiController.Cmd { throttle = speed > 4f ? -.6f : 0f }; return; }   // ya llegó a la meta: frena y espera

            if (Time.time < reverseUntil) { ctl.cmd = new JetSkiController.Cmd { throttle = -1, steer = reverseSteer }; return; }
            bool directed = RaceDrive();
            if (!directed) { ctl.cmd = default; return; }
            BotItems();

            if (ctl.cmd.throttle > 0.2f && Mathf.Abs(speed) < 1.2f) stuckT += Time.fixedDeltaTime; else stuckT = Mathf.Max(0, stuckT - Time.fixedDeltaTime);
            if (stuckT > 1.2f) { stuckT = 0; reverseUntil = Time.time + 1.1f; reverseSteer = Random.value < .5f ? -1 : 1; return; }

            if (Time.time >= nextErr) { nextErr = Time.time + 1.5f; errBias = Random.Range(-1f, 1f) * profile.aimErrorDeg; }   // un error de rumbo por tramo, mayor en dificultades bajas
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + profile.reactionTime * .5f;
                Vector3 to = waypoint - pos; to.y = 0;
                float ang = Vector3.SignedAngle(transform.forward, to, Vector3.up) + errBias * .3f;
                float s = Mathf.Clamp(ang / 30f, -1, 1);
                float look = profile.avoidMargin + Mathf.Max(0, speed) * .6f; Vector3 o = pos + Vector3.up * .3f;
                bool f = Physics.SphereCast(o, .8f, transform.forward, out var hf, look, ~0, QueryTriggerInteraction.Ignore) && hf.rigidbody != rb && hf.collider.GetComponentInParent<PlayerSki>() == null && hf.collider.GetComponentInParent<RampSolid>() == null;   // los obstáculos se esquivan; las otras motos no
                if (f)
                {
                    bool l = Physics.Raycast(o, Quaternion.Euler(0, -35, 0) * transform.forward, look), r = Physics.Raycast(o, Quaternion.Euler(0, 35, 0) * transform.forward, look);
                    s = (!l && r) ? -1 : (!r && l) ? 1 : (hf.point.x > pos.x ? -1 : 1);
                }
                steerCmd = s; thr = profile.maxThrottle * raceThr * (Mathf.Abs(steerCmd) > .85f ? .8f : 1f);
            }
            ctl.cmd = new JetSkiController.Cmd { throttle = thr, steer = steerCmd, turbo = turboNow || (PlayerSki.AutoTurboHold && !ski.IsBot && Time.time % 16f < 12f) };   // -autoturboholdr: 12 s apretado, 4 s suelto
            if (PlayerSki.AutoPilot && !ski.IsBot && Time.time >= dbgT) { dbgT = Time.time + 1f; Debug.Log($"[JSR] PILOTO idx={idx} pos={pos:F1} vel={speed:F1} thr={thr:F2} steer={steerCmd:F2} stuck={stuckT:F2} wp={waypoint:F0} sharp={raceThr:F2}"); }
        }
        float dbgT;

        /// <summary>Modo power-ups: el bot usa su objeto un rato después de recibirlo, cuando tiene sentido (torpedo si hay alguien adelante, barril si lo siguen de cerca...).</summary>
        void BotItems()
        {
            var pm = PowerUpManager.Instance; if (pm == null || ski == null) return; int it = ski.Item.Value;
            if (it != lastItem) { lastItem = it; if (it != 0) itemUseAt = Time.time + PowerUps.RevealSecs + Random.Range(.6f, 3f); }
            if (it == 0 || Time.time < itemUseAt) return;
            bool use = false; int rank = ski.RaceRank.Value; PlayerSki ahead = null, behind = null;
            foreach (var o in PlayerSki.Registry.All) { if (o == null || o == ski || o.finishedServer) continue; if (o.RaceRank.Value == rank - 1) ahead = o; else if (o.RaceRank.Value == rank + 1) behind = o; }
            float dAhead = ahead != null ? (ahead.transform.position - transform.position).magnitude : 999f, dBehind = behind != null ? (behind.transform.position - transform.position).magnitude : 999f;
            switch (it)
            {
                case 1: use = lastSharp < .15f; break;                         // impulso: en recta
                case 2: use = ahead != null && dAhead < 85f; break;            // torpedo: si hay alguien delante
                case 3: use = behind != null && dBehind < 38f; break;          // barril: si lo siguen de cerca
                case 4: use = true; break;                                     // escudo
                case 5: use = rank > 1; break;                                 // oleada
                case 6: use = ctl.turboEnergy < .45f; break;                   // recarga: cuando ya gastó el turbo
                case 7: use = lastSharp < .15f; break;                         // turbo infinito: en recta
                case 8: case 9: case 13: case 14: use = ahead != null && dAhead < 120f; break;   // ceguera, sordera, ancla y mareo: si hay alguien adelante
                case 10: case 11: use = rank > 1; break;                       // básico y rayo: si no va primero
                case 12: use = true; break;                                    // monedas
                case 15: use = behind != null && dBehind < 45f; break;         // 3 barriles: si lo siguen
            }
            if (Time.time > itemUseAt + 7f) use = true;                       // no acumular objetos
            if (use) pm.ServerUse(ski);
        }
    }
}
