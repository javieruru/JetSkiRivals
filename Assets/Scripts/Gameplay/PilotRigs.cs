using System.Collections.Generic;
using UnityEngine;
using JetSkiRivals.Meta;

namespace JetSkiRivals.Gameplay
{
    /// <summary>El piloto de la moto: un personaje de dibujos armado en el momento con formas suaves (esferas y tubos), sentado con las manos en el manillar y los pies en los apoyos.
    /// Cada «look» (género, complexión, altura, piel, peinado, barba, ropa, bermuda, gorra, lentes…) genera su propia malla, así que hay muchísimos personajes distintos sin descargar nada.
    /// Una sola malla con 7 materiales (piel, pelo, ropa de arriba, bermuda, gorra, detalles oscuros y claros); se inclina un poco al girar.</summary>
    public class PilotRigs : MonoBehaviour
    {
        public Transform seat, gripL, gripR, footL, footR;
        public Color vestColor = new Color(1f, .38f, .05f), hatColor = new Color(.07f, .60f, .66f);

        enum R { Skin, Hair, Top, Shorts, Hat, Dark, Light, Count }

        int look = -1, built = -1; Transform rootT, headT; MeshFilter mf; MeshRenderer mr; Mesh mesh; Material[] mats; bool matsDirty = true;
        float roll, lastYaw; static Texture2D printTex;

        public Renderer[] VestRenderers() => mr != null ? new Renderer[] { mr } : new Renderer[0];
        public void SetVest(Color c) { if (c == vestColor) return; vestColor = c; matsDirty = true; Refresh(); }
        public void SetHat(Color c) { if (c == hatColor) return; hatColor = c; matsDirty = true; Refresh(); }
        public void Apply(int l) { l = PilotLook.Sanitize(l); if (l == look) return; look = l; Refresh(); }

        void OnDestroy() { if (mesh) Destroy(mesh); if (mats != null) foreach (var m in mats) if (m) Destroy(m); }

        // ---------------------------------------------------------------- construcción
        void Refresh()
        {
            if (look < 0 || seat == null) return;
            if (rootT == null)
            {
                var go = new GameObject("PilotoDibujo"); rootT = go.transform; rootT.SetParent(transform, false); mf = go.AddComponent<MeshFilter>(); mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows = true;
                var hd = new GameObject("Head"); headT = hd.transform; headT.SetParent(rootT, false);
            }
            rootT.localPosition = seat.localPosition; rootT.localRotation = Quaternion.identity;
            if (built != look) { built = look; Rebuild(); matsDirty = true; }
            if (matsDirty) { Recolor(); matsDirty = false; }
        }

        void Recolor()
        {
            if (mats == null) MakeMats(); int sk = PilotLook.Get(look, PilotLook.F.Skin), hc = PilotLook.Get(look, PilotLook.F.HairCol), sh = PilotLook.Get(look, PilotLook.F.Shorts);
            mats[(int)R.Skin].SetColor("_BaseColor", PilotLook.SkinSwatch[sk]); mats[(int)R.Hair].SetColor("_BaseColor", PilotLook.HairSwatch[hc]); mats[(int)R.Top].SetColor("_BaseColor", vestColor);
            var sm = mats[(int)R.Shorts]; if (sh == 0) { sm.SetColor("_BaseColor", Color.white); sm.SetTexture("_BaseMap", PrintTex()); } else { sm.SetColor("_BaseColor", PilotLook.ShortsCol[sh]); sm.SetTexture("_BaseMap", null); }
            mats[(int)R.Hat].SetColor("_BaseColor", hatColor);
        }

        void MakeMats()
        {
            mats = new Material[(int)R.Count]; var sh = Shader.Find("Universal Render Pipeline/Lit"); float[] smooth = { .35f, .28f, .30f, .22f, .45f, .55f, .40f };
            for (int i = 0; i < mats.Length; i++) { var m = new Material(sh) { name = "Piloto_" + (R)i }; m.SetFloat("_Smoothness", smooth[i]); m.SetFloat("_Metallic", 0f); mats[i] = m; }
            mats[(int)R.Dark].SetColor("_BaseColor", new Color(.035f, .04f, .05f)); mats[(int)R.Light].SetColor("_BaseColor", new Color(.96f, .96f, .97f));
        }

        static Texture2D PrintTex()
        {
            if (printTex != null) return printTex; const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "EstampadoTropical" }; var px = new Color[N * N]; var rnd = new System.Random(7);
            Color bg = new Color(.03f, .42f, .52f); for (int i = 0; i < px.Length; i++) px[i] = bg;
            void Blob(float cx, float cy, float r, Color c) { for (int y = (int)(cy - r) - 1; y <= (int)(cy + r) + 1; y++) for (int x = (int)(cx - r) - 1; x <= (int)(cx + r) + 1; x++) { float dx = x - cx, dy = y - cy; if (dx * dx + dy * dy <= r * r) px[((y % N + N) % N) * N + ((x % N + N) % N)] = c; } }
            for (int i = 0; i < 9; i++) { float cx = rnd.Next(N), cy = rnd.Next(N); Blob(cx, cy, 6.5f, new Color(.95f, .32f, .50f)); for (int k = 0; k < 5; k++) { float a = k * 1.2566f; Blob(cx + Mathf.Cos(a) * 6f, cy + Mathf.Sin(a) * 6f, 3.4f, new Color(1f, .62f, .72f)); } Blob(cx, cy, 2.6f, new Color(1f, .86f, .25f)); }
            for (int i = 0; i < 8; i++) Blob(rnd.Next(N), rnd.Next(N), 4.2f, new Color(.12f, .62f, .30f));
            t.SetPixels(px); t.Apply(); return printTex = t;
        }

        // ---------------------------------------------------------------- malla
        sealed class MB
        {
            public readonly List<Vector3>[] v = new List<Vector3>[(int)R.Count]; public readonly List<Vector3>[] n = new List<Vector3>[(int)R.Count]; public readonly List<int>[] t = new List<int>[(int)R.Count];
            static Vector3[] su, sn; static int[] st; const int LA = 8, LO = 14;
            public MB() { for (int i = 0; i < v.Length; i++) { v[i] = new List<Vector3>(); n[i] = new List<Vector3>(); t[i] = new List<int>(); } if (su == null) Template(); }

            static void Template()
            {
                var vs = new List<Vector3>(); for (int i = 0; i <= LA; i++) { float ph = Mathf.PI * i / LA - Mathf.PI / 2f; for (int j = 0; j <= LO; j++) { float th = 2f * Mathf.PI * j / LO; vs.Add(new Vector3(Mathf.Cos(ph) * Mathf.Cos(th), Mathf.Sin(ph), Mathf.Cos(ph) * Mathf.Sin(th))); } }
                su = vs.ToArray(); sn = vs.ToArray(); var ts = new List<int>();
                for (int i = 0; i < LA; i++) for (int j = 0; j < LO; j++) { int a = i * (LO + 1) + j, b = a + LO + 1; ts.Add(a); ts.Add(b); ts.Add(a + 1); ts.Add(a + 1); ts.Add(b); ts.Add(b + 1); }
                st = ts.ToArray();
            }

            void Tri(int role, int i0, int i1, int i2)
            {
                var vv = v[role]; var nn = n[role]; var cr = Vector3.Cross(vv[i1] - vv[i0], vv[i2] - vv[i0]);
                if (Vector3.Dot(cr, nn[i0] + nn[i1] + nn[i2]) < 0) { int tmp = i1; i1 = i2; i2 = tmp; }
                t[role].Add(i0); t[role].Add(i1); t[role].Add(i2);
            }

            public void Ellipsoid(R role, Vector3 c, Vector3 radii, Quaternion rot)
            {
                int r = (int)role, b0 = v[r].Count; var inv = new Vector3(1f / Mathf.Max(radii.x, 1e-4f), 1f / Mathf.Max(radii.y, 1e-4f), 1f / Mathf.Max(radii.z, 1e-4f));
                for (int i = 0; i < su.Length; i++) { v[r].Add(c + rot * Vector3.Scale(su[i], radii)); n[r].Add((rot * Vector3.Scale(sn[i], inv)).normalized); }
                for (int i = 0; i < st.Length; i += 3) Tri(r, b0 + st[i], b0 + st[i + 1], b0 + st[i + 2]);
            }
            public void Ball(R role, Vector3 c, float rad) { Ellipsoid(role, c, Vector3.one * rad, Quaternion.identity); }

            /// <summary>Tubo cónico entre a y b; con «capA/capB» termina en media esfera (cápsula).</summary>
            public void Tube(R role, Vector3 a, Vector3 b, float ra, float rb, bool capA, bool capB, int sides = 10)
            {
                var ax = b - a; float len = ax.magnitude; if (len < 1e-5f) return; ax /= len; var e1 = Vector3.Cross(ax, Mathf.Abs(ax.y) < .9f ? Vector3.up : Vector3.right).normalized; var e2 = Vector3.Cross(ax, e1);
                int r = (int)role, b0 = v[r].Count; float slope = (ra - rb) / len;
                for (int k = 0; k < 2; k++) for (int j = 0; j <= sides; j++)
                {
                    float th = 2f * Mathf.PI * j / sides; var d = e1 * Mathf.Cos(th) + e2 * Mathf.Sin(th); v[r].Add((k == 0 ? a : b) + d * (k == 0 ? ra : rb)); n[r].Add((d + ax * slope).normalized);
                }
                for (int j = 0; j < sides; j++) { int i0 = b0 + j, i1 = b0 + j + 1, i2 = b0 + sides + 1 + j, i3 = i2 + 1; Tri(r, i0, i2, i1); Tri(r, i1, i2, i3); }
                if (capA) Ball(role, a, ra); if (capB) Ball(role, b, rb);
            }

            public void Torus(R role, Vector3 c, Quaternion rot, float big, float small, int segs = 16, int sides = 6)
            {
                int r = (int)role, b0 = v[r].Count;
                for (int i = 0; i <= segs; i++) { float a = 2f * Mathf.PI * i / segs; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int j = 0; j <= sides; j++) { float bt = 2f * Mathf.PI * j / sides; var nrm = dir * Mathf.Cos(bt) + Vector3.up * Mathf.Sin(bt); v[r].Add(c + rot * (dir * big + nrm * small)); n[r].Add(rot * nrm); } }
                for (int i = 0; i < segs; i++) for (int j = 0; j < sides; j++) { int a0 = b0 + i * (sides + 1) + j, a1 = a0 + sides + 1; Tri(r, a0, a1, a0 + 1); Tri(r, a0 + 1, a1, a1 + 1); }
            }

            public Mesh Build()
            {
                var m = new Mesh { name = "PilotoDibujo" }; var av = new List<Vector3>(); var an = new List<Vector3>(); var au = new List<Vector2>(); var offs = new int[(int)R.Count];
                for (int r = 0; r < v.Length; r++) { offs[r] = av.Count; av.AddRange(v[r]); an.AddRange(n[r]); foreach (var p in v[r]) au.Add(new Vector2((p.x + p.z * .6f) * 5f, (p.y + p.z * .3f) * 5f)); }
                m.SetVertices(av); m.SetNormals(an); m.SetUVs(0, au); m.subMeshCount = v.Length;
                for (int r = 0; r < v.Length; r++) { var tt = new List<int>(t[r].Count); foreach (int i in t[r]) tt.Add(i + offs[r]); m.SetTriangles(tt, r); }
                m.RecalculateBounds(); return m;
            }
        }

        static Vector3 Joint(Vector3 A, Vector3 T, float l1, float l2, Vector3 pole, out Vector3 end)
        {
            var to = T - A; float d = Mathf.Clamp(to.magnitude, .01f, l1 + l2 - .002f); var dir = to.normalized; var perp = Vector3.ProjectOnPlane(pole, dir); if (perp.sqrMagnitude < 1e-6f) perp = Vector3.up; perp.Normalize();
            float x = (d * d + l1 * l1 - l2 * l2) / (2f * d), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); end = A + dir * d; return A + dir * x + perp * h;
        }

        void Rebuild()
        {
            int g = PilotLook.Get(look, PilotLook.F.Gender), hs = PilotLook.Get(look, PilotLook.F.Hair), hat = PilotLook.Get(look, PilotLook.F.Hat), gl = PilotLook.Get(look, PilotLook.F.Glass);
            int ht = PilotLook.Get(look, PilotLook.F.Height), bld = PilotLook.Get(look, PilotLook.F.Build), top = PilotLook.Get(look, PilotLook.F.Top), beard = PilotLook.Get(look, PilotLook.F.Beard);
            bool fem = g == 1; float s = PilotLook.HeightMul[ht] * (fem ? .96f : 1f); float bw = bld == 1 ? .86f : bld == 2 ? 1.2f : 1f, lm = bld == 1 ? .88f : bld == 2 ? 1.16f : 1f;
            var mb = new MB(); var seatP = seat.localPosition; Vector3 Rel(Transform t) => t.localPosition - seatP; Vector3 gL = Rel(gripL), gR = Rel(gripR), fL = Rel(footL), fR = Rel(footR);

            // ---- esqueleto (en el espacio de la cadera) ----
            float lean = Mathf.Lerp(46f, 34f, Mathf.InverseLerp(.9f, 1.06f, s)) * Mathf.Deg2Rad; var td = new Vector3(0, Mathf.Cos(lean), Mathf.Sin(lean)); var fn = new Vector3(0, -Mathf.Sin(lean), Mathf.Cos(lean));
            float tl = (fem ? .47f : .50f) * s; Vector3 shC = td * tl; float shw = (fem ? .165f : .19f) * s * (bld == 2 ? 1.12f : bld == 1 ? .92f : 1f);
            Vector3 shL = shC + new Vector3(-shw, -.01f * s, 0), shR = shC + new Vector3(shw, -.01f * s, 0);
            float hl = lean * .35f; var hd = new Vector3(0, Mathf.Cos(hl), Mathf.Sin(hl)); var hf = new Vector3(0, -Mathf.Sin(hl), Mathf.Cos(hl)); var neck = shC + td * .035f * s; var headC = neck + hd * .155f * s; var hrot = Quaternion.LookRotation(hf, hd);
            Vector3 H(float x, float y, float z) => headC + hrot * (new Vector3(x, y, z) * s);
            Vector3 HS(float x, float y, float z) => new Vector3(x, y, z);

            // ---- tronco ----
            var trot = Quaternion.FromToRotation(Vector3.up, td); float cw = (fem ? .88f : 1f) * bw;
            mb.Ellipsoid(R.Shorts, new Vector3(0, -.01f * s, -.015f * s), new Vector3(.185f * (fem ? 1.07f : 1f) * bw, .125f, .15f) * s, Quaternion.identity);
            bool vest = top == 0; float tr = vest ? .0f : .008f;
            mb.Ellipsoid(R.Top, td * .17f * s, new Vector3(.158f * cw + tr, .175f, .132f + tr) * s, trot);
            mb.Ellipsoid(R.Top, td * .36f * s, new Vector3((vest ? .178f : .205f) * cw + tr, .185f, .148f + tr) * s, trot);
            mb.Tube(R.Skin, shC + td * .005f * s, headC - hd * .08f * s, .046f * s * lm, .042f * s * lm, false, false);
            mb.Ball(R.Skin, shL, .06f * s * lm); mb.Ball(R.Skin, shR, .06f * s * lm);
            if (vest)
            {   // chaleco salvavidas: tiras en los hombros, franja reflectante y hebillas
                foreach (int sd in new[] { -1, 1 }) mb.Tube(R.Top, shC + new Vector3(sd * .06f * s * bw, .05f * s, -.02f * s), shC + new Vector3(sd * (shw * .9f), -.02f * s, .0f), .045f * s, .05f * s, true, true);
                mb.Ellipsoid(R.Light, td * .36f * s + fn * .142f * s * bw, new Vector3(.03f, .13f, .012f) * s, trot); mb.Ellipsoid(R.Light, td * .36f * s - fn * .146f * s * bw, new Vector3(.12f, .035f, .012f) * s, trot);
                mb.Ellipsoid(R.Dark, td * .24f * s + fn * .135f * s * bw, new Vector3(.05f, .02f, .014f) * s, trot); mb.Ellipsoid(R.Dark, td * .36f * s - fn * .15f * s * bw, new Vector3(.125f, .014f, .008f) * s, trot);
            }
            else
            {   // remera o manga larga: cuello redondo
                mb.Torus(R.Top, neck + td * -.012f * s, Quaternion.FromToRotation(Vector3.up, hd), .05f * s, .012f * s);
                mb.Ball(R.Top, shL, .066f * s * lm); mb.Ball(R.Top, shR, .066f * s * lm);
            }

            // ---- brazos ----
            float ua = .285f * s, la = .27f * s; float ru = .05f * s * lm, rl = .042f * s * lm;
            foreach (int sd in new[] { -1, 1 })
            {
                Vector3 sh = sd < 0 ? shL : shR, grip = sd < 0 ? gL : gR; Vector3 hand; Vector3 el = Joint(sh, grip, ua, la, new Vector3(sd * .55f, -.9f, -.35f), out hand);
                mb.Tube(R.Skin, sh, el, ru, rl * 1.05f, false, true); mb.Tube(R.Skin, el, hand, rl * 1.05f, rl * .85f, false, false); mb.Ball(R.Skin, hand, .043f * s);
                if (top == 1) mb.Tube(R.Top, sh, Vector3.Lerp(sh, el, .62f), ru + .014f * s, ru + .012f * s, false, false);
                if (top == 2) { mb.Tube(R.Top, sh, el, ru + .010f * s, rl * 1.05f + .010f * s, false, true); mb.Tube(R.Top, el, Vector3.Lerp(el, hand, .86f), rl * 1.05f + .010f * s, rl * .85f + .008f * s, false, false); }
            }

            // ---- piernas ----
            float th = .43f * s, sk = .42f * s; float rt = .076f * s * lm * (fem ? .94f : 1f), rc = .052f * s * lm;
            foreach (int sd in new[] { -1, 1 })
            {
                Vector3 hip = new Vector3(sd * .10f * s * bw, -.02f * s, 0), foot = (sd < 0 ? fL : fR) + new Vector3(0, .075f, .04f); Vector3 ankle; Vector3 kn = Joint(hip, foot, th, sk, new Vector3(sd * .3f, .45f, 1f), out ankle);
                mb.Tube(R.Skin, hip, kn, rt, rt * .78f, false, true); mb.Tube(R.Skin, kn, ankle, rc * 1.1f, rc * .72f, false, false);
                mb.Tube(R.Shorts, hip, Vector3.Lerp(hip, kn, .66f), rt + .014f * s, rt * .85f + .014f * s, true, false);
                mb.Ellipsoid(R.Light, ankle + new Vector3(0, -.035f * s, .06f * s), new Vector3(.056f, .048f, .125f) * s, Quaternion.identity); mb.Ellipsoid(R.Dark, ankle + new Vector3(0, -.075f * s, .06f * s), new Vector3(.058f, .016f, .13f) * s, Quaternion.identity);
            }

            // ---- cabeza y cara ----
            float hk = fem ? .97f : 1f;
            mb.Ellipsoid(R.Skin, headC, new Vector3(.103f * hk, .118f, .108f * hk) * s * 1.06f, hrot);
            foreach (int sd in new[] { -1, 1 })
            {
                mb.Ellipsoid(R.Light, H(sd * .04f, .012f, .092f), new Vector3(.021f, .026f, .012f) * s, hrot); mb.Ellipsoid(R.Dark, H(sd * .04f, .012f, .1f), new Vector3(.011f, .015f, .008f) * s, hrot);
                mb.Tube(R.Dark, H(sd * .066f, .056f - (fem ? .004f : 0f), .088f), H(sd * .022f, .064f, .097f), .0055f * s, .0055f * s, true, true, 6);
                mb.Ellipsoid(R.Skin, H(sd * .106f, -.006f, -.004f), new Vector3(.014f, .028f, .019f) * s, hrot);
            }
            mb.Ellipsoid(R.Skin, H(0, -.012f, .108f), new Vector3(.016f, .02f, .02f) * s, hrot); mb.Ellipsoid(R.Dark, H(0, -.048f, .098f), new Vector3(.025f, .0055f, .008f) * s, hrot);
            if (beard == 1 && !fem) { mb.Ellipsoid(R.Hair, H(0, -.088f, .03f), new Vector3(.09f, .056f, .078f) * s, hrot); mb.Ellipsoid(R.Hair, H(0, -.03f, .1f), new Vector3(.03f, .008f, .01f) * s, hrot); }

            // peinados (con gorra o casco no se ven los de volumen)
            bool helmet = hat == 1 || hat == 2;
            if (hs >= 1) mb.Ellipsoid(R.Hair, H(0, .034f, -.026f), new Vector3(.112f * hk, .104f, .114f * hk) * s * 1.07f, hrot);
            if (hs == 2 && !helmet) { mb.Ellipsoid(R.Hair, H(.012f, .1f, .03f), new Vector3(.1f, .05f, .085f) * s, hrot * Quaternion.Euler(-10, 0, -8)); mb.Ellipsoid(R.Hair, H(-.07f, .06f, .0f), new Vector3(.04f, .06f, .09f) * s, hrot); }
            if (hs == 3) { mb.Tube(R.Hair, H(0, .0f, -.085f), H(0, -.2f, -.1f), .097f * s, .07f * s, true, true, 10); mb.Tube(R.Hair, H(-.085f, .0f, -.03f), H(-.1f, -.16f, -.07f), .03f * s, .03f * s, true, true, 6); mb.Tube(R.Hair, H(.085f, .0f, -.03f), H(.1f, -.16f, -.07f), .03f * s, .03f * s, true, true, 6); }
            if (hs == 4 && !helmet) { foreach (int sd in new[] { -1, 1 }) mb.Ball(R.Hair, H(sd * .07f, .135f, -.03f), .052f * s); mb.Ellipsoid(R.Hair, H(0, .075f, -.03f), new Vector3(.113f, .07f, .112f) * s, hrot); }

            // gorra / casco / vincha
            if (hat == 1) { mb.Ellipsoid(R.Hat, H(0, .04f, -.01f), new Vector3(.118f, .1f, .12f) * s * 1.08f, hrot); mb.Ellipsoid(R.Hat, H(0, .03f, .112f), new Vector3(.098f, .012f, .078f) * s, hrot * Quaternion.Euler(14, 0, 0)); mb.Ball(R.Light, H(0, .146f, -.01f), .012f * s); }
            else if (hat == 2) { mb.Ellipsoid(R.Hat, H(0, .018f, -.02f), new Vector3(.127f, .12f, .13f) * s * 1.06f, hrot); mb.Ellipsoid(R.Dark, H(0, .03f, .108f), new Vector3(.11f, .028f, .03f) * s, hrot); foreach (int sd in new[] { -1, 1 }) mb.Ellipsoid(R.Hat, H(sd * .115f, -.03f, -.01f), new Vector3(.03f, .05f, .06f) * s, hrot); }
            else if (hat == 3) mb.Torus(R.Hat, H(0, .052f, -.004f), hrot, .108f * s, .014f * s);

            // lentes
            if (gl == 1) { mb.Ellipsoid(R.Dark, H(0, .02f, .1f), new Vector3(.098f, .024f, .02f) * s, hrot); foreach (int sd in new[] { -1, 1 }) mb.Tube(R.Dark, H(sd * .096f, .02f, .092f), H(sd * .106f, .016f, .0f), .0045f * s, .0045f * s, true, true, 6); }
            else if (gl == 2) { foreach (int sd in new[] { -1, 1 }) { mb.Torus(R.Dark, H(sd * .042f, .018f, .106f), hrot * Quaternion.Euler(90, 0, 0), .03f * s, .0042f * s); mb.Tube(R.Dark, H(sd * .071f, .02f, .1f), H(sd * .105f, .016f, .0f), .0042f * s, .0042f * s, true, true, 6); } mb.Tube(R.Dark, H(-.013f, .02f, .108f), H(.013f, .02f, .108f), .0042f * s, .0042f * s, true, true, 6); }

            // ---- manos agarradas al manillar ya incluidas; se arma la malla ----
            if (mesh) Destroy(mesh); mesh = mb.Build(); mf.sharedMesh = mesh; headT.localPosition = headC; headT.localRotation = hrot;
            if (mats == null) MakeMats(); mr.sharedMaterials = mats;
        }

        // ---------------------------------------------------------------- inclinación al girar
        void LateUpdate()
        {
            if (rootT == null) return; float dt = Time.deltaTime; if (dt <= 0f) return;
            float yaw = transform.eulerAngles.y; float rate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 1e-4f); lastYaw = yaw; if (dt > .1f) return;
            roll = Mathf.Lerp(roll, Mathf.Clamp(rate / 60f, -1f, 1f), 1f - Mathf.Exp(-8f * dt));
            rootT.localRotation = Quaternion.AngleAxis(-roll * 8f, Vector3.forward);
        }
    }
}
