using UnityEngine;

namespace GeceVolt
{
    /// The live 3D scenes behind the menus: a flight over a river, and the hangar turntable.
    public class Backdrop : MonoBehaviour
    {
        public enum Mode { None, Flight, Hangar }
        public static Backdrop I; public Mode mode; Scenery sc; River river; Biome b; float z, t; Transform plane, floor; Transform[] jets; int planeIx = -1; float spin = 200, spinV, pop; MeshRenderer planeR; Color jetC;

        public static void Create() { I = new GameObject("backdrop").AddComponent<Backdrop>(); }

        public void Off() { mode = Mode.None; if (sc != null) { sc.Dispose(); sc = null; } if (plane) Destroy(plane.gameObject); if (floor) Destroy(floor.gameObject); planeIx = -1; Fx.I.Clear(); }

        public void Flight(int biome, int planeIndex)
        {
            if (mode == Mode.Flight && b != null && b.index == biome && planeIx == planeIndex) return;
            Off(); mode = Mode.Flight; b = Biome.Get(biome); river = new River(b, biome * 10 + 4); sc = new Scenery(b, river, biome * 10 + 4, transform); z = 40; t = 0;
            Mats.Apply(b, CamRig.I.Sun, CamRig.I.Post); CamRig.I.Free = true; CamRig.I.Unbind(); SetPlane(planeIndex); Update();
        }

        public void Hangar(int planeIndex)
        {
            if (mode != Mode.Hangar)
            {
                Off(); mode = Mode.Hangar; b = Biome.Get(4); t = 0; Mats.Apply(b, CamRig.I.Sun, CamRig.I.Post); CamRig.I.Free = true; CamRig.I.Unbind();
                CamRig.I.Sun.intensity = 0.85f; CamRig.I.Sun.color = new Color(0.85f, 0.9f, 1f); CamRig.I.Sun.transform.rotation = Quaternion.Euler(52, -38, 0);
                Shader.SetGlobalVector("_GVFogRange", new Vector4(400, 500, 0, 0));
                floor = Player.Mk("floor", MeshCache.Get("hangar", HangarMesh), Mats.Lit, transform);
            }
            SetPlane(planeIndex); Update();
        }

        static Mesh HangarMesh()
        {
            var k = new MeshKit(); Color dk = MeshKit.Hex("141A33"), md = MeshKit.Hex("222B52"), cy = MeshKit.Hex("3DE6FF"), pk = MeshKit.Hex("FF4B8C");
            k.Col(dk, 0, 0.7f); k.Box(new Vector3(0, -2.0f, 4), new Vector3(44, 0.4f, 44)); k.Col(MeshKit.Hex("1B2242"), 0, 0.8f); for (int i = -5; i <= 5; i++) for (int j = -3; j <= 5; j++) if (((i + j) & 1) == 0) k.Box(new Vector3(i * 3.2f, -1.79f, j * 3.2f), new Vector3(3.1f, 0.03f, 3.1f));
            k.Col(md, 0, 0.7f); k.Cyl(new Vector3(0, -1.8f, 0), new Vector3(0, -1.35f, 0), 3.6f, 3.3f, 40); k.Col(cy, 2.4f); k.Ring(new Vector3(0, -1.42f, 0), 3.42f, 0.06f, 48, 5); k.Col(cy, 1.2f); k.Ring(new Vector3(0, -1.33f, 0), 2.4f, 0.03f, 40, 4); k.Ring(new Vector3(0, -1.33f, 0), 1.2f, 0.02f, 30, 4);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) { float zz = -2 + i * 4.2f; k.Col(md, 0, 0.4f); k.Taper(new Vector3(s * 8.4f, 1.5f, zz), new Vector3(1.1f, 7, 1.1f), 0.8f, 0.8f); k.Col(i % 2 == 0 ? cy : pk, 2.3f); k.Box(new Vector3(s * 7.82f, 1.4f, zz), new Vector3(0.07f, 5.4f, 0.16f)); k.Col(MeshKit.Hex("0F142B"), 0, 0.3f); k.Box(new Vector3(s * 9.6f, 1.5f, zz + 2.1f), new Vector3(0.6f, 7, 3.4f)); }
            k.Col(MeshKit.Hex("0F142B"), 0, 0.4f); k.Box(new Vector3(0, 2, 17), new Vector3(22, 9, 0.6f)); for (int i = 0; i < 9; i++) { k.Col(i % 3 == 1 ? pk : cy, 0.9f); k.Box(new Vector3(-8 + i * 2, 1.6f + (i % 2) * 0.5f, 16.65f), new Vector3(0.12f, 4.6f, 0.05f)); }
            for (int i = 0; i < 6; i++) { k.Col(MeshKit.Hex("2B3566"), 0, 0.4f); float a = i * 1.1f; k.Box(new Vector3((i % 2 == 0 ? -1 : 1) * (6.0f + (i % 3) * 0.5f), -1.2f + (i / 4) * 0.0f, 3 + i * 1.9f), Vector3.one * (0.9f + (i % 3) * 0.25f)); }
            return k.Build("hangar");
        }

        void SetPlane(int i)
        {
            if (i == planeIx && plane) return; if (plane) Destroy(plane.gameObject); planeIx = i; var d = PlaneDef.All[i]; plane = Player.Mk("plane", MeshCache.Plane(i), Mats.Lit, transform); planeR = plane.GetComponent<MeshRenderer>(); jets = new Transform[d.jets.Length]; pop = 0; spinV = 620;
            for (int j = 0; j < jets.Length; j++) { jets[j] = Player.Mk("jet", Mats.Quad, Mats.Glow, plane); jets[j].localPosition = d.jets[j]; Mats.PB.Clear(); Mats.PB.SetColor("_Color", Color.Lerp(d.a, Color.white, 0.25f)); jets[j].GetComponent<MeshRenderer>().SetPropertyBlock(Mats.PB); }
        }

        public void Spin(float v) { spinV += v; }

        void Update()
        {
            if (mode == Mode.None) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); t += dt; pop = Mathf.Min(1, pop + dt * 2.4f); var cam = CamRig.I.Cam; var d = PlaneDef.All[planeIx];
            if (mode == Mode.Flight)
            {
                z += dt * 9; if (z > river.Len - 60) z = 40; float x = Mathf.Lerp(river.Center(z), river.Center(z + 7), 0.5f); sc.Tick(z - 10);
                float px = x + Mathf.Sin(t * 0.7f) * 1.4f; plane.position = new Vector3(px, 0.6f + Mathf.Sin(t * 1.3f) * 0.2f, z); plane.rotation = Quaternion.Euler(-4 + Mathf.Sin(t) * 3, Mathf.Cos(t * 0.7f) * 9, -Mathf.Cos(t * 0.7f) * 22); plane.localScale = Vector3.one * 1.25f;
                cam.fieldOfView = 46; cam.transform.position = new Vector3(x * 0.8f + Mathf.Sin(t * 0.23f) * 2.2f, 10.5f, z - 13.5f); cam.transform.rotation = Quaternion.LookRotation(new Vector3(x, -0.6f, z + 5.2f) - cam.transform.position) * Quaternion.Euler(0, 0, Mathf.Sin(t * 0.4f) * 2);
                Fx.I.scroll = 0; if (Random.value < dt * 30) Fx.I.Glow1(plane.TransformPoint(d.jets[Random.Range(0, d.jets.Length)]), new Vector3(0, 0, 1.5f), 0.7f * d.jet, 0.5f, new Color(d.a.r, d.a.g, d.a.b, 0.5f));
            }
            else
            {
                spinV = Mathf.Lerp(spinV, 26, Ease.K(3.2f, dt)); spin += spinV * dt; plane.position = new Vector3(0, 0.15f + Mathf.Sin(t * 1.6f) * 0.12f, 0); plane.rotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3, spin, Mathf.Sin(t * 0.8f) * 5); plane.localScale = Vector3.one * (1.5f * Ease.OutBack(pop));
                cam.fieldOfView = 40; cam.transform.position = new Vector3(0, 5.6f, -13.2f); cam.transform.LookAt(new Vector3(0, -1.75f, 0));
            }
            for (int j = 0; j < jets.Length; j++) { float f = Random.Range(0.85f, 1.15f) * (mode == Mode.Hangar ? 0.6f : 1); jets[j].localScale = new Vector3(0.55f * d.jet, 1, 1.9f * d.jet * f); jets[j].localPosition = d.jets[j] + new Vector3(0, 0, -0.55f * d.jet * f); }
        }
    }
}
