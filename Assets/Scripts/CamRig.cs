using UnityEngine;

namespace GeceVolt
{
    public class CamRig : MonoBehaviour
    {
        public static CamRig I;
        public Camera Cam; public PostFX Post; public Light Sun;
        LevelRun run;
        const float PITCH = 66f, FOV = 34f, H = 45f;
        float back, camX, trauma; Vector3 kick;
        public float CamZ { get { return transform.position.z; } }
        public bool Free;     // menu scenes drive the camera themselves

        public static CamRig Create()
        {
            var g = new GameObject("camera"); I = g.AddComponent<CamRig>();
            I.Cam = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); g.tag = "MainCamera";
            I.Cam.allowHDR = true; I.Cam.allowMSAA = true; I.Cam.fieldOfView = FOV; I.Cam.nearClipPlane = 1f; I.Cam.farClipPlane = 140f;
            I.Cam.clearFlags = CameraClearFlags.SolidColor; I.Cam.backgroundColor = new Color(0.02f, 0.02f, 0.06f); I.Cam.renderingPath = RenderingPath.Forward;
            I.Post = g.AddComponent<PostFX>();
            var s = new GameObject("sun"); I.Sun = s.AddComponent<Light>(); I.Sun.type = LightType.Directional; I.Sun.shadows = LightShadows.Soft; I.Sun.shadowStrength = 0.72f; I.Sun.shadowBias = 0.06f; I.Sun.shadowNormalBias = 0.25f;
            return I;
        }

        public void Bind(LevelRun r)
        {
            run = r; Free = false; Cam.fieldOfView = FOV; camX = 0; trauma = 0;
            // tall phones see more river, squat windows see less: keep the width constant
            float aspect = Mathf.Clamp(Cam.aspect, 0.42f, 0.75f);
            float h = H * Mathf.Lerp(1.12f, 1f, Mathf.InverseLerp(0.45f, 0.5625f, aspect));
            height = h;
            back = h / Mathf.Tan(PITCH * Mathf.Deg2Rad) - 0.5f;
            Place(0);
            Vector3 a = Ground(new Vector2(0.5f, 0)), b = Ground(new Vector2(0.5f, 1)), c = Ground(new Vector2(0, 0)), d = Ground(new Vector2(0, 1));
            r.ZLo = a.z - r.Scroll; r.ZHi = b.z - r.Scroll; r.WLo = Mathf.Abs(c.x - a.x); r.WHi = Mathf.Abs(d.x - b.x);
        }
        float height;

        public Vector3 Ground(Vector2 vp)
        {
            Ray q = Cam.ViewportPointToRay(vp); float t = -q.origin.y / q.direction.y; return q.origin + q.direction * t;
        }
        public Vector3 GroundPx(Vector2 px) { Ray q = Cam.ScreenPointToRay(px); float t = -q.origin.y / q.direction.y; return q.origin + q.direction * t; }

        public void Shake(float a) { if (Save.D.shake) trauma = Mathf.Min(1f, trauma + a); }
        public void Kick(Vector3 v) { if (Save.D.shake) kick += v; }

        void Place(float dt)
        {
            float want = run.P == null ? 0 : Mathf.Clamp(run.River.Center(run.Scroll + 4) * 0.45f + run.P.Pos.x * 0.18f, -4f, 4f);
            camX = dt <= 0 ? want : Mathf.Lerp(camX, want, Ease.K(2.6f, dt));
            transform.position = new Vector3(camX, height, run.Scroll - back);
            transform.rotation = Quaternion.Euler(PITCH, 0, 0);
        }

        void LateUpdate()
        {
            if (run == null || Free) return;
            float dt = Time.deltaTime; Place(dt);
            trauma = Mathf.MoveTowards(trauma, 0, Time.unscaledDeltaTime * 1.5f); kick = Vector3.Lerp(kick, Vector3.zero, Ease.K(9, Time.unscaledDeltaTime));
            float s = trauma * trauma, t = Time.unscaledTime * 24f;
            Vector3 o = new Vector3(Mathf.PerlinNoise(t, 1) - 0.5f, 0, Mathf.PerlinNoise(1, t) - 0.5f) * 2.4f * s;
            float zoom = run.BrakeAmt * -1.2f + (run.P != null && run.P.HasEngine ? 0.4f : 0);
            transform.position += o + kick + transform.forward * -zoom;
            transform.rotation = Quaternion.Euler(PITCH, 0, (Mathf.PerlinNoise(t, 7) - 0.5f) * 5f * s - (run.P != null ? run.P.Vel.x * 0.03f : 0));
        }
        public void Unbind() { run = null; }
    }
}
