using UnityEngine;

namespace JetSkiRivals.Meta
{
    /// <summary>El «look» de un piloto empaquetado en un entero (24 bits): se guarda en el perfil, viaja por la red y lo aplica PilotRigs.</summary>
    public static class PilotLook
    {
        public enum F { Gender, Skin, Hair, Beard, HairCol, Hat, Glass, Shorts, Height, Build, Top }
        const int Count = 11;
        static readonly int[] shift = { 0, 1, 4, 7, 8, 11, 13, 15, 18, 20, 22 }, bits = { 1, 3, 3, 1, 3, 2, 2, 3, 2, 2, 2 }, max = { 1, 6, 6, 1, 7, 3, 2, 7, 2, 2, 2 };

        public static readonly string[] GenderName = { "Hombre", "Mujer" };
        public static readonly string[] SkinName = { "Muy clara", "Clara", "Trigueña", "Bronceada", "Morena", "Oscura", "Muy oscura" };
        public static readonly Color[] SkinTint = { new Color(1.18f, 1.12f, 1.10f), new Color(1.04f, .93f, .86f), new Color(.92f, .76f, .60f), new Color(.80f, .60f, .42f), new Color(1.35f, 1.22f, 1.12f), new Color(1f, 1f, 1f), new Color(.66f, .60f, .60f) };
        public static readonly bool[] SkinDark = { false, false, false, false, true, true, true };
        public static readonly Color[] SkinSwatch = { new Color(.96f, .83f, .74f), new Color(.92f, .74f, .62f), new Color(.80f, .58f, .42f), new Color(.66f, .44f, .30f), new Color(.52f, .34f, .22f), new Color(.38f, .24f, .16f), new Color(.25f, .16f, .11f) };
        public static readonly Color[] HairSwatch = { new Color(.08f, .07f, .07f), new Color(.25f, .14f, .08f), new Color(.45f, .27f, .13f), new Color(.85f, .65f, .28f), new Color(.85f, .30f, .10f), new Color(.80f, .82f, .85f), new Color(.15f, .40f, .90f), new Color(.95f, .40f, .70f) };
        public static readonly string[] HairName = { "Pelado", "Corto", "Jopo", "Largo", "Rodetes", "Afro", "Mohicano" };
        public static readonly string[] HairColName = { "Negro", "Castaño oscuro", "Castaño", "Rubio", "Pelirrojo", "Plata", "Azul", "Rosa" };
        public static readonly Color[] HairCol = { new Color(.08f, .07f, .065f), new Color(.28f, .16f, .09f), new Color(.53f, .30f, .14f), new Color(1.2f, .86f, .36f), new Color(1f, .31f, .09f), new Color(1.08f, 1.04f, 1f), new Color(.17f, .47f, 1.15f), new Color(1.4f, .47f, .79f) };
        public static readonly string[] HatName = { "Nada", "Gorra", "Casco", "Vincha" };
        public static readonly string[] GlassName = { "Nada", "Deportivos", "Redondos" };
        public static readonly string[] ShortsName = { "Tropical", "Azul", "Negro", "Rojo", "Verde", "Blanco", "Caqui", "Rosa" };
        public static readonly Color[] ShortsCol = { Color.white, new Color(.08f, .25f, .70f), new Color(.05f, .05f, .07f), new Color(.80f, .10f, .12f), new Color(.10f, .60f, .30f), new Color(.90f, .92f, .95f), new Color(.65f, .55f, .35f), new Color(.95f, .35f, .60f) };
        public static readonly string[] HeightName = { "Bajo", "Medio", "Alto" };
        public static readonly float[] HeightMul = { .94f, 1f, 1.06f };
        public static readonly string[] BuildName = { "Normal", "Delgado", "Fuerte" };
        public static readonly string[] TopName = { "Chaleco", "Remera", "Manga larga" };

        public static int Get(int l, F f) => Mathf.Min(l >> shift[(int)f] & ((1 << bits[(int)f]) - 1), max[(int)f]);
        public static int With(int l, F f, int v) { int i = (int)f; v = Mathf.Clamp(v, 0, max[i]); int mask = ((1 << bits[i]) - 1) << shift[i]; return l & ~mask | v << shift[i]; }
        public static int Make(int g, int skin, int hair, int beard, int hairCol, int hat, int glass, int shorts, int height, int build = 0, int top = 0)
        {
            int l = 0; l = With(l, F.Gender, g); l = With(l, F.Skin, skin); l = With(l, F.Hair, hair); l = With(l, F.Beard, beard); l = With(l, F.HairCol, hairCol); l = With(l, F.Hat, hat); l = With(l, F.Glass, glass); l = With(l, F.Shorts, shorts); l = With(l, F.Height, height); l = With(l, F.Build, build); l = With(l, F.Top, top); return l;
        }
        public static int Sanitize(int l) { int o = 0; for (int i = 0; i < Count; i++) o = With(o, (F)i, Get(l, (F)i)); return o; }
        public static int Random(System.Random r) => Make(r.Next(2), r.Next(7), r.Next(7), r.Next(4) == 0 ? 1 : 0, r.Next(8), r.Next(4) == 0 ? 1 + r.Next(3) : 0, r.Next(3) == 0 ? 1 + r.Next(2) : 0, r.Next(8), r.Next(3), r.Next(3), r.Next(5) == 0 ? 1 + r.Next(2) : 0);

        public struct Preset { public string name; public int look; public Preset(string n, int l) { name = n; look = l; } }
        public static readonly Preset[] Presets =
        {
            new Preset("Kai",   Make(0, 2, 1, 0, 1, 1, 0, 0, 1, 0, 0)),   // gorra, chaleco, bermuda tropical
            new Preset("Luna",  Make(1, 1, 3, 0, 2, 0, 0, 1, 1, 1, 1)),   // pelo largo, remera, bermuda azul
            new Preset("Bruno", Make(0, 5, 0, 1, 0, 0, 1, 2, 2, 2, 0)),   // fuerte, barba, lentes deportivos
            new Preset("Sofi",  Make(1, 3, 4, 0, 4, 0, 2, 0, 0, 1, 0)),   // rodetes pelirrojos, lentes redondos
            new Preset("Tiago", Make(0, 0, 2, 0, 3, 0, 1, 3, 1, 0, 2)),   // jopo rubio, manga larga
            new Preset("Nia",   Make(1, 6, 5, 0, 0, 3, 0, 4, 1, 0, 1)),   // afro con vincha, remera
            new Preset("Diego", Make(0, 3, 6, 1, 1, 0, 0, 6, 2, 2, 1)),   // mohicano, barba, fuerte
            new Preset("Ava",   Make(1, 2, 2, 0, 5, 2, 1, 7, 0, 1, 0)),   // casco, lentes, bermuda rosa
        };
        public static int PresetIndex(int look) { for (int i = 0; i < Presets.Length; i++) if (Presets[i].look == look) return i; return -1; }
    }
}
