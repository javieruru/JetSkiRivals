namespace JetSkiRivals.Net
{
    /// <summary>Constantes compartidas por Windows y Android. Cambiar Version bloquea clientes viejos.</summary>
    public static class NetProtocol
    {
        public const string GameId = "JETSKIRIVALS";
        public const int Version = 8;
        public const ushort DefaultGamePort = 7777;
        public const ushort DefaultDiscoveryPort = 47777;
        public const int MaxSlots = 4;
        public const int MaxBots = 3;
        public const float RoomExpirySeconds = 4f;
        public const float DiscoveryIntervalSeconds = 1.5f;
    }
}
