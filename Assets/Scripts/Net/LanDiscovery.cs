using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace JetSkiRivals.Net
{
    [Serializable]
    public class RoomInfo
    {
        public string game, room, mode, map, state; public int proto, port, humans, bots, slots;
        // Rellenados localmente por el cliente:
        [NonSerialized] public string hostIp; [NonSerialized] public int pingMs = -1; [NonSerialized] public long lastSeenMs;
        public bool Joinable => state == "lobby" && humans + bots < slots || (state == "lobby" && bots > 0);
    }

    /// <summary>Módulo independiente: difusión UDP de consulta + respuesta directa. Sin Internet ni NetworkManager.</summary>
    public class LanDiscovery : IDisposable
    {
        const string Probe = "JSR_PROBE";
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly object gate = new object();
        readonly Dictionary<string, RoomInfo> rooms = new Dictionary<string, RoomInfo>();
        readonly Dictionary<int, long> probeSent = new Dictionary<int, long>();
        UdpClient udp; Thread rx; volatile bool run; int seq; Func<RoomInfo> hostProvider; int discPort;

        public bool Start(int discoveryPort, Func<RoomInfo> hostInfoProvider = null)
        {
            discPort = discoveryPort; hostProvider = hostInfoProvider;
            try
            {
                udp = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true };
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, hostInfoProvider != null ? discoveryPort : 0));
            }
            catch (Exception) { return false; } // puerto ocupado u otro fallo: queda IP manual
            run = true; rx = new Thread(Loop) { IsBackground = true }; rx.Start(); return true;
        }

        /// <summary>Envía una consulta (con id para emparejar RTT).</summary>
        public void Probe_()
        {
            if (udp == null) return;
            int id = Interlocked.Increment(ref seq);
            lock (gate) probeSent[id] = clock.ElapsedMilliseconds;
            var b = Encoding.UTF8.GetBytes($"{Probe}|{NetProtocol.GameId}|{NetProtocol.Version}|{id}");
            try { udp.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, discPort)); } catch (Exception) { }
        }

        void Loop()
        {
            while (run)
            {
                try
                {
                    var ep = new IPEndPoint(IPAddress.Any, 0);
                    var data = udp.Receive(ref ep); var s = Encoding.UTF8.GetString(data);
                    var p = s.Split('|');
                    if (p.Length >= 4 && p[0] == Probe && p[1] == NetProtocol.GameId && hostProvider != null)
                    {
                        var info = hostProvider(); if (info == null) continue;
                        var json = UnityEngine.JsonUtility.ToJson(info);
                        var r = Encoding.UTF8.GetBytes($"JSR_REPLY|{p[3]}|{json}");
                        udp.Send(r, r.Length, ep);
                    }
                    else if (p.Length >= 3 && p[0] == "JSR_REPLY")
                    {
                        var info = UnityEngine.JsonUtility.FromJson<RoomInfo>(s.Substring(p[0].Length + p[1].Length + 2));
                        if (info == null || info.game != NetProtocol.GameId) continue;
                        info.hostIp = ep.Address.ToString(); // IP de origen real de la respuesta
                        long now = clock.ElapsedMilliseconds; info.lastSeenMs = now;
                        lock (gate)
                        {
                            if (int.TryParse(p[1], out int id) && probeSent.TryGetValue(id, out long t)) info.pingMs = (int)(now - t);
                            rooms[info.hostIp + ":" + info.port] = info; // clave única: sin duplicados
                        }
                    }
                }
                catch (SocketException) { if (!run) break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception) { }
            }
        }

        public List<RoomInfo> GetRooms()
        {
            long now = clock.ElapsedMilliseconds; var list = new List<RoomInfo>();
            lock (gate)
            {
                var dead = new List<string>();
                foreach (var kv in rooms) { if (now - kv.Value.lastSeenMs > NetProtocol.RoomExpirySeconds * 1000) dead.Add(kv.Key); else list.Add(kv.Value); }
                foreach (var k in dead) rooms.Remove(k);
                if (probeSent.Count > 64) probeSent.Clear();
            }
            return list;
        }

        public void Dispose() { run = false; try { udp?.Close(); } catch { } udp = null; lock (gate) rooms.Clear(); }
    }
}
