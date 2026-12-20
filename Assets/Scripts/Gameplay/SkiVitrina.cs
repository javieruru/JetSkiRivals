using UnityEngine;
using JetSkiRivals.Meta;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Moto de exhibición del menú (sin red): flota sobre las olas, toma los colores y la llama que tengas equipados y puede «probar el turbo».</summary>
    public class SkiVitrina : MonoBehaviour
    {
        public static SkiVitrina Instance; public bool turboPreview; public int colorIndex;
        SkiVisual vis; SkiFx fx; SkiAudio au; float yaw0, nextApply;
        void Awake() { Instance = this; vis = GetComponentInChildren<SkiVisual>(); fx = GetComponent<SkiFx>(); if (fx) fx.preview = true; au = GetComponent<SkiAudio>(); if (au) au.preview = true; yaw0 = transform.eulerAngles.y; }
        void Update()
        {
            var p = transform.position; p.y = WaveField.Height(p.x, p.z) + .4f; transform.position = p;
            transform.rotation = Quaternion.Euler(0, yaw0 + Mathf.Sin(Time.time * .35f) * 14f, 0);
            if (fx) { fx.previewTurbo = turboPreview; fx.previewKmh = turboPreview ? 95f : 6f; } if (au) { au.previewTurbo = turboPreview; au.previewKmh = turboPreview ? 95f : 6f; }
            if (Time.unscaledTime >= nextApply) { nextApply = Time.unscaledTime + .3f; Refresh(); }
        }
        public void Refresh()
        {
            if (vis == null) return; vis.Apply(colorIndex); vis.ApplyVest(Profile.VestCol[Profile.Vest]); vis.ApplyLook(Profile.Look); if (fx) fx.SetFlameColor(Profile.FlameCol[Profile.Flame]);
        }
    }
}
