using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.UI;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    /// <summary>Pedidos de unión: cuando alguien toca ENTRAR / UNIRME, al anfitrión le sale una ventana con el nombre de esa persona y elige ACEPTAR o RECHAZAR.
    /// La conexión queda «pendiente» (ConnectionApprovalResponse.Pending) hasta que el anfitrión decide. Quien pide ve «esperando que el anfitrión te acepte».</summary>
    public partial class LanLobby
    {
        const float JoinAskSeconds = 30f;      // tiempo que tiene el anfitrión para contestar
        const int JoinNgoSeconds = 40;         // tope de NGO para una conexión sin aprobar (mayor que lo anterior)
        const float JoinWaitClient = 45f;      // el que pide espera como mucho esto una vez conectado al anfitrión

        sealed class JoinReq { public ulong id; public string alias; public int platform; public NetworkManager.ConnectionApprovalResponse res; public float t0, until; }
        readonly List<JoinReq> joinReqs = new List<JoinReq>();
        bool transportUp;                       // cliente: ya se conectó con el anfitrión y espera que lo acepte
        static bool AutoAccept, AutoReject; static float autoDecideDelay = 1.5f;   // solo pruebas: -autoaccept | -autoreject | -decidedelay <s>

        static string CleanName(string s) { if (string.IsNullOrWhiteSpace(s)) return "Jugador"; s = s.Replace("<", "").Replace(">", "").Trim(); return s.Length > 20 ? s.Substring(0, 20) : s; }

        /// <summary>Servidor: deja el pedido pendiente y lo muestra en la pantalla del anfitrión.</summary>
        void AskHost(ulong id, string alias, int platform, NetworkManager.ConnectionApprovalResponse res)
        {
            joinReqs.RemoveAll(r => r.id == id);
            res.Approved = false; res.Pending = true;
            joinReqs.Add(new JoinReq { id = id, alias = CleanName(alias), platform = platform, res = res, t0 = Time.realtimeSinceStartup, until = Time.realtimeSinceStartup + JoinAskSeconds });
            World.GameAudio.PlayPop(); Log($"PEDIDO de unión: {CleanName(alias)} (id {id}, {(platform == 1 ? "celular" : "PC")})");
        }

        void DecideJoin(JoinReq r, bool accept, string reason = null)
        {
            joinReqs.Remove(r);
            if (accept)
            {
                if (RoomState.Instance && RoomState.Instance.Phase.Value != 0) reason = "La partida ya empezó.";
                else if (PlayerSki.Registry.Humans() >= NetProtocol.MaxSlots) reason = "Sala llena.";
            }
            else if (reason == null) reason = "El anfitrión rechazó tu pedido.";
            if (accept && reason == null) { r.res.Approved = true; Log("ACEPTADO: " + r.alias); }
            else { r.res.Approved = false; r.res.Reason = reason ?? ""; pending.Remove(r.id); Log("RECHAZADO: " + r.alias + " (" + reason + ")"); }
            r.res.Pending = false;   // siempre al final: NGO lee el resto de los campos recién ahora
        }

        void UpdateJoinRequests()
        {
            if (joinReqs.Count == 0) return;
            if (NM == null || !NM.IsServer || !NM.IsListening) { joinReqs.Clear(); return; }
            float now = Time.realtimeSinceStartup;
            for (int i = joinReqs.Count - 1; i >= 0; i--)
            {
                var r = joinReqs[i]; if (i >= joinReqs.Count) continue;
                if (!NM.PendingClients.ContainsKey(r.id) && !NM.ConnectedClients.ContainsKey(r.id)) { DecideJoin(r, false, ""); Log("PEDIDO cancelado por " + r.alias); continue; }   // el que pedía se fue
                if (RoomState.Instance && RoomState.Instance.Phase.Value != 0) { DecideJoin(r, false, "La partida ya empezó."); continue; }
                if (AutoAccept && now - r.t0 >= autoDecideDelay) { DecideJoin(r, true); continue; }
                if (AutoReject && now - r.t0 >= autoDecideDelay) { DecideJoin(r, false); continue; }
                if (now > r.until) DecideJoin(r, false, "El anfitrión no respondió a tiempo.");
            }
        }

        /// <summary>Cliente: el transporte ya conectó con el anfitrión; ahora falta que lo acepte.</summary>
        void OnTransportEv(NetworkEvent ev, ulong id, ArraySegment<byte> payload, float t)
        {
            if (ev != NetworkEvent.Connect || !connecting || NM == null || NM.IsServer) return;
            transportUp = true; connectDeadline = Time.realtimeSinceStartup + JoinWaitClient;
            message = "Pedido enviado: esperando que el anfitrión te acepte…"; Log("CLIENTE: conectado al anfitrión, esperando que lo acepte");
        }

        /// <summary>Ventana en el centro de la pantalla del anfitrión.</summary>
        void DrawJoinRequests(float W, float H)
        {
            if (joinReqs.Count == 0) return;
            var q = joinReqs[0]; float left = Mathf.Max(0f, q.until - Time.realtimeSinceStartup);
            if (Event.current.type == EventType.Repaint) { var old = GUI.color; GUI.color = new Color(0, 0, 0, .62f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = old; }
            float pw = Mathf.Min(W - 40, 640), ph = 330; var r = new Rect((W - pw) / 2, (H - ph) / 2, pw, ph); UiKit.Panel(r); UiKit.Panel(r);
            float ix = r.x + 32, iw = r.width - 64, cy = r.y + 22;
            UiKit.Label(new Rect(ix, cy, iw, 40), "QUIERE UNIRSE A TU SALA", 32, UiKit.Orange, TextAnchor.MiddleCenter, true, true); cy += 50;
            UiKit.Label(new Rect(ix, cy, iw, 62), q.alias, 54, UiKit.White, TextAnchor.MiddleCenter, true, false); cy += 66;
            UiKit.Label(new Rect(ix, cy, iw, 26), (q.platform == 1 ? "Entra desde un celular Android" : "Entra desde una PC con Windows") + (joinReqs.Count > 1 ? $"   ·   +{joinReqs.Count - 1} más esperando" : ""), 17, UiKit.Mute, TextAnchor.MiddleCenter, false); cy += 28;
            UiKit.Label(new Rect(ix, cy, iw, 24), $"Contestá en {Mathf.CeilToInt(left)} s (si no, se rechaza solo)", 15, UiKit.Mute, TextAnchor.MiddleCenter, false); cy += 36;
            float bw = (iw - 16) / 2;
            if (UiKit.Button(new Rect(ix, cy, bw, 68), "ACEPTAR", K.Orange, true, 30)) DecideJoin(q, true);
            if (UiKit.Button(new Rect(ix + bw + 16, cy, bw, 68), "RECHAZAR", K.Dark, true, 30)) DecideJoin(q, false);
        }
    }
}
