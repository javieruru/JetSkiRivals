using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.Bots;

namespace JetSkiRivals.Net
{
    public enum BotMode { Sin, Manual, Completar }

    /// <summary>Solo anfitrión. Crea/quita bots como objetos de red a su cargo. Nunca expulsa a una persona para meter un bot.</summary>
    public class BotManager : MonoBehaviour
    {
        public BotMode Mode = BotMode.Sin;
        public int Limit = NetProtocol.MaxSlots;
        public BotDifficulty DefaultDifficulty = BotDifficulty.Normal;
        static readonly string[] Names = { "Rayo", "Coral", "Tiburón" };
        NetworkManager NM => NetworkManager.Singleton;

        public int HumanCount => PlayerSki.Registry.Humans();
        public int BotCount => PlayerSki.Registry.Bots();

        public List<PlayerSki> Bots() { var l = new List<PlayerSki>(); foreach (var p in PlayerSki.Registry.All) if (p != null && p.IsBot) l.Add(p); l.Sort((a, b) => a.Slot.Value.CompareTo(b.Slot.Value)); return l; }

        public bool AddBot(BotDifficulty d, bool instant = false)
        {
            if (!NM.IsServer || HumanCount + BotCount >= Limit || BotCount >= NetProtocol.MaxBots) return false;
            var used = new HashSet<string>(); var colors = new HashSet<int>();
            foreach (var p in PlayerSki.Registry.All) { used.Add(p.Alias.Value.ToString()); colors.Add(p.ColorIndex.Value); }
            string name = null; foreach (var n in Names) if (!used.Contains(n + " · BOT")) { name = n + " · BOT"; break; }
            if (name == null) return false;
            int col = 0; while (colors.Contains(col) && col < 3) col++;
            var go = Instantiate(NM.NetworkConfig.PlayerPrefab); var ps = go.GetComponent<PlayerSki>(); ps.skipArrival = instant;
            ps.Alias.Value = name; ps.Platform.Value = PlayerSki.PlatformBot; ps.ColorIndex.Value = col; ps.Difficulty.Value = (int)d; ps.Upg.Value = BotUpg(d, col); ps.Look.Value = Meta.PilotLook.Presets[(col * 3 + 2) % Meta.PilotLook.Presets.Length].look;   // antes de Spawn
            go.GetComponent<NetworkObject>().Spawn(true);                     // sin dueño humano: no hay cliente simulado
            return true;
        }

        /// <summary>Los rivales también tienen la moto mejorada según su dificultad (0, 1, 3 y 5 niveles) y llevan cosméticos variados.</summary>
        static int BotUpg(BotDifficulty d, int col) { int lv = d == BotDifficulty.Facil ? 0 : d == BotDifficulty.Normal ? 1 : d == BotDifficulty.Dificil ? 3 : 5; var l = new int[Meta.Profile.NUpg]; for (int i = 0; i < l.Length; i++) l[i] = lv; return Meta.Profile.Pack(l, (col + 1) % 5, (col + 2) % 5); }

        public bool RemoveBot()
        {
            var bs = Bots(); if (bs.Count == 0) return false;
            var last = bs[bs.Count - 1]; last.GetComponent<NetworkObject>().Despawn(true); return true;
        }

        public void SetDifficulty(PlayerSki bot, BotDifficulty d)
        {
            bot.Difficulty.Value = (int)d; bot.Upg.Value = BotUpg(d, bot.ColorIndex.Value); var br = bot.GetComponent<BotBrain>(); if (br) br.profile = BotProfile.For(d);
        }

        /// <summary>Llamar tras conectar/desconectar o cambiar modo. Completar llena hasta el límite; siempre se recorta si hay exceso.</summary>
        public void Rebalance(bool instant = false)
        {
            if (!NM.IsServer) return;
            while (HumanCount + BotCount > Limit && BotCount > 0) RemoveBot();
            if (Mode == BotMode.Completar) while (HumanCount + BotCount < Limit && AddBot(DefaultDifficulty, instant)) { }
            if (Mode == BotMode.Sin) while (BotCount > 0) RemoveBot();
        }
    }
}
