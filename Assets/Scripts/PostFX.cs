using UnityEngine;

namespace GeceVolt
{
    /// Bloom, tone mapping, grading and hit vignette.
    [RequireComponent(typeof(Camera))]
    public class PostFX : MonoBehaviour
    {
        Material m; Biome look;
        public float hit;               // red flash 0..1
        public Color hitColor = new Color(1f, 0.05f, 0.15f);
        public float aberration;        // decays by itself
        public float fade; public Color fadeColor = Color.black;
        public float satMul = 1f, expoMul = 1f;
        readonly RenderTexture[] rt = new RenderTexture[6];

        public void SetLook(Biome b) { look = b; }

        void Awake() { m = new Material(Shader.Find("Hidden/GV/Post")); }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (look == null) { Graphics.Blit(src, dst); return; }
            m.SetVector("_P", new Vector4(1.0f, 0.45f, 0.82f, look.bloom * 0.42f));
            int w = src.width / 2, h = src.height / 2, n = 0;
            var fmt = RenderTextureFormat.DefaultHDR;
            rt[0] = RenderTexture.GetTemporary(w, h, 0, fmt); rt[0].filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, rt[0], m, 0);
            for (n = 1; n < rt.Length; n++)
            {
                w = Mathf.Max(2, w / 2); h = Mathf.Max(2, h / 2);
                rt[n] = RenderTexture.GetTemporary(w, h, 0, fmt); rt[n].filterMode = FilterMode.Bilinear;
                Graphics.Blit(rt[n - 1], rt[n], m, 1);
            }
            for (int i = rt.Length - 2; i >= 0; i--) Graphics.Blit(rt[i + 1], rt[i], m, 2);
            m.SetTexture("_BloomTex", rt[0]);
            m.SetColor("_TintLo", look.tintLo.linear); m.SetColor("_TintHi", look.tintHi.linear);
            m.SetFloat("_Sat", look.sat * satMul); m.SetFloat("_Expo", look.expo * expoMul); m.SetFloat("_Vig", look.vig);
            Color hc = hitColor.linear; hc.a = Mathf.Clamp01(hit);
            m.SetVector("_Hit", hc); m.SetFloat("_Radial", aberration * 0.10f);
            m.SetVector("_FadeCol", fadeColor.linear); m.SetFloat("_FadeAmt", fade);
            Graphics.Blit(src, dst, m, 3);
            for (int i = 0; i < rt.Length; i++) { RenderTexture.ReleaseTemporary(rt[i]); rt[i] = null; }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hit = Mathf.MoveTowards(hit, 0, dt * 1.6f);
            aberration = Mathf.MoveTowards(aberration, 0, dt * 2.2f);
        }
    }
}
