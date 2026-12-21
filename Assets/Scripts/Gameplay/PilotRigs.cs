using UnityEngine;
using JetSkiRivals.Meta;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Los dos pilotos de la moto (hombre y mujer) con todo su vestuario ya armado en el prefab; aplica un «look» activando y tiñendo las piezas.</summary>
    public class PilotRigs : MonoBehaviour
    {
        [System.Serializable]
        public class Rig
        {
            public GameObject root; public SkinnedMeshRenderer body, brows, vest, shorts, beard; public SkinnedMeshRenderer[] hair = new SkinnedMeshRenderer[5];
            public GameObject[] hats = new GameObject[4]; public GameObject[] glasses = new GameObject[3];
            public Material skinLight, skinDark, shortsPrint, shortsSolid; public float baseScale = .93f, skinGain = 1f;
        }
        public Rig[] rigs = new Rig[2];
        public Color vestColor = new Color(1f, .38f, .05f), hatColor = new Color(.07f, .60f, .66f);
        int look = -1, shown = -1; static MaterialPropertyBlock mpb;

        public Renderer[] VestRenderers() { var l = new System.Collections.Generic.List<Renderer>(); foreach (var r in rigs) if (r != null && r.vest) l.Add(r.vest); return l.ToArray(); }

        static void Tint(Renderer r, Color c) { if (r == null) return; if (mpb == null) mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb); }
        static void Show(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }

        public void SetVest(Color c) { vestColor = c; Refresh(); }
        public void SetHat(Color c) { hatColor = c; Refresh(); }
        public void Apply(int l) { look = PilotLook.Sanitize(l); Refresh(); }

        public void Refresh()
        {
            if (look < 0 || rigs == null) return;
            int g = PilotLook.Get(look, PilotLook.F.Gender); if (rigs[g] == null || rigs[g].root == null) g = 0;
            for (int i = 0; i < rigs.Length; i++) if (rigs[i] != null) Show(rigs[i].root, i == g); shown = g; var r = rigs[g]; if (r == null) return;
            int sk = PilotLook.Get(look, PilotLook.F.Skin), hs = PilotLook.Get(look, PilotLook.F.Hair), hc = PilotLook.Get(look, PilotLook.F.HairCol), hat = PilotLook.Get(look, PilotLook.F.Hat), gl = PilotLook.Get(look, PilotLook.F.Glass), sh = PilotLook.Get(look, PilotLook.F.Shorts);
            if (r.body) { r.body.sharedMaterial = PilotLook.SkinDark[sk] ? r.skinDark : r.skinLight; Tint(r.body, PilotLook.SkinTint[sk] * r.skinGain); }
            Color hair = PilotLook.HairCol[hc]; if (r.brows) Tint(r.brows, hair * .8f);
            bool helmet = hat == 1 || hat == 2;   // con gorra o casco no se ven los peinados con volumen
            for (int i = 1; i < r.hair.Length; i++) { bool on = i == hs && !(helmet && (i == 2 || i == 4)); if (r.hair[i]) { Show(r.hair[i].gameObject, on); if (on) Tint(r.hair[i], hair); } }
            if (r.beard) { bool on = PilotLook.Get(look, PilotLook.F.Beard) == 1 && g == 0; Show(r.beard.gameObject, on); if (on) Tint(r.beard, hair); }
            for (int i = 1; i < r.hats.Length; i++) { Show(r.hats[i], i == hat); if (i == hat && r.hats[i]) foreach (var rr in r.hats[i].GetComponentsInChildren<Renderer>()) Tint(rr, hatColor); }
            for (int i = 1; i < r.glasses.Length; i++) Show(r.glasses[i], i == gl);
            if (r.shorts) { r.shorts.sharedMaterial = sh == 0 ? r.shortsPrint : r.shortsSolid; Tint(r.shorts, sh == 0 ? Color.white : PilotLook.ShortsCol[sh]); }
            if (r.vest) Tint(r.vest, vestColor);
            if (r.root) r.root.transform.localScale = Vector3.one * r.baseScale * PilotLook.HeightMul[PilotLook.Get(look, PilotLook.F.Height)];
        }
    }
}
