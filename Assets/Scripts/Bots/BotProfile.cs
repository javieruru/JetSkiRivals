using UnityEngine;

namespace JetSkiRivals.Bots
{
    public enum BotDifficulty { Facil, Normal, Dificil, Experto }

    /// <summary>Parámetros de IA por dificultad. Los valores por defecto están aquí; un asset BotProfile en Resources/BotProfiles/&lt;Dificultad&gt; los sobrescribe (perfiles editables).</summary>
    [CreateAssetMenu(menuName = "JetSkiRivals/Perfil de Bot")]
    public class BotProfile : ScriptableObject
    {
        public BotDifficulty difficulty = BotDifficulty.Normal;
        [Tooltip("Retardo de reacción (s)")] public float reactionTime = 0.4f;
        [Tooltip("Error de puntería/rumbo en grados")] public float aimErrorDeg = 8f;
        [Tooltip("Margen de esquive (m)")] public float avoidMargin = 6f;
        [Range(0, 1)] public float maxThrottle = 1f;
        [Range(0, 1)] public float turboUsage = 0.5f;

        public static readonly string[] Names = { "Rayo · BOT", "Coral · BOT", "Tiburón · BOT" };
        public static string Label(BotDifficulty d) => d switch { BotDifficulty.Facil => "Fácil", BotDifficulty.Normal => "Normal", BotDifficulty.Dificil => "Difícil", _ => "Experto" };

        public static BotProfile For(BotDifficulty d)
        {
            var asset = Resources.Load<BotProfile>("BotProfiles/" + d);
            if (asset != null) return asset;
            var p = CreateInstance<BotProfile>(); p.difficulty = d;
            switch (d)
            {
                case BotDifficulty.Facil: p.reactionTime = .8f; p.aimErrorDeg = 18f; p.avoidMargin = 10f; p.maxThrottle = .7f; p.turboUsage = .1f; break;
                case BotDifficulty.Normal: p.reactionTime = .4f; p.aimErrorDeg = 8f; p.avoidMargin = 7f; p.maxThrottle = .9f; p.turboUsage = .4f; break;
                case BotDifficulty.Dificil: p.reactionTime = .2f; p.aimErrorDeg = 3f; p.avoidMargin = 5f; p.maxThrottle = 1f; p.turboUsage = .7f; break;
                default: p.reactionTime = .1f; p.aimErrorDeg = 1f; p.avoidMargin = 4f; p.maxThrottle = 1f; p.turboUsage = .9f; break;
            }
            return p;
        }
    }
}
