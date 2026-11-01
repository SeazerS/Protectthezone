using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): her cesedin zemine ne kadar battigini olcer (her kose icin "Yol" zeminine
// asagi isin) ve yakin plan goruntu alir.
public static class KarantinaCesetTest
{
    public static void Run()
    {
        string cikti = KarantinaKurulum.Arg("-kcOut") ?? "CesetTest";
        Directory.CreateDirectory(cikti);
        EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var kam = new GameObject("CesetKamera").AddComponent<Camera>();
        kam.enabled = false; kam.fieldOfView = 40f; kam.nearClipPlane = 0.05f;
        var isik = new GameObject("Isik").AddComponent<Light>();
        isik.type = LightType.Directional; isik.intensity = 1.2f; isik.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
        RenderSettings.fog = false;

        var cesetler = Object.FindObjectsOfType<Transform>().Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^Ceset_\d+$")).OrderBy(t => t.name).ToList();
        sb.AppendLine("ceset sayisi: " + cesetler.Count + (cesetler.Count > 0 ? " (ebeveyn: " + (cesetler[0].parent != null ? cesetler[0].parent.name : "-") + ")" : ""));
        bool oturt = KarantinaKurulum.Arg("-kcOturt") != null;
        foreach (var c in cesetler)
        {
            if (oturt) sb.AppendLine("   oturtma: " + KarantinaSahne.CesetiZemineOturt(c.gameObject));
            Physics.SyncTransforms();
            int alt = 0, toplam = 0;
            float enDerin = 0f, enYuksek = 0f;
            Bounds b = new Bounds(c.position, Vector3.zero);
            var parcaDerin = new StringBuilder();
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                var v = mf.sharedMesh.vertices;
                float pDerin = 0f; int pAlt = 0;
                for (int i = 0; i < v.Length; i += 3)
                {
                    Vector3 w = mf.transform.TransformPoint(v[i]);
                    b.Encapsulate(w);
                    float zemin = Zemin(w);
                    float d = zemin - w.y;            // + = zeminin altinda
                    toplam++;
                    if (d > 0.01f)
                    {
                        alt++; pAlt++;
                        string ad = SonZemin != null ? SonZemin.name + "@" + SonZemin.bounds.max.y.ToString("F2") : "-";
                        batilan[ad] = batilan.TryGetValue(ad, out var say) ? say + 1 : 1;
                    }
                    enDerin = Mathf.Max(enDerin, d); pDerin = Mathf.Max(pDerin, d);
                    enYuksek = Mathf.Max(enYuksek, -d);
                }
                parcaDerin.Append($" {mf.name}:{pDerin * 100f:F0}cm/{pAlt}");
            }
            sb.AppendLine($"{c.name} konum {c.position:F2} yaw {c.eulerAngles.y:F0}: zemin alti {alt}/{toplam} nokta (%{100f * alt / Mathf.Max(1, toplam):F0}), en derin {enDerin * 100f:F1} cm, en yuksek nokta {enYuksek * 100f:F0} cm |{parcaDerin}");
            if (batilan.Count > 0) sb.AppendLine("   batilan zemin: " + string.Join(", ", batilan.Select(kv => kv.Key + " x" + kv.Value)));
            batilan.Clear();
            // govde noktasi hangi nesnenin (renderer siniri, govde disi; zemin, yama, bitki haric) icine giriyor
            var cakisan = new System.Collections.Generic.Dictionary<string, int>();
            var digerleri = Object.FindObjectsOfType<MeshRenderer>().Where(r => !r.transform.IsChildOf(c) && r.bounds.size.y > 0.3f
                && (r.bounds.center - c.position).magnitude < 6f && !Yolda(r.transform, "Zemin") && !Yolda(r.transform, "Yamalar") && !Yolda(r.transform, "Bitkiler")).ToList();
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                var v = mf.sharedMesh.vertices;
                for (int i = 0; i < v.Length; i += 3)
                {
                    Vector3 w = mf.transform.TransformPoint(v[i]);
                    foreach (var dr in digerleri)
                    {
                        var db = dr.bounds;
                        string anahtar = dr.name + "@" + db.center.ToString("F1");
                        if (db.size.x < 1.6f && db.size.z < 1.6f && db.Contains(w))
                            cakisan[anahtar] = cakisan.TryGetValue(anahtar, out var s) ? s + 1 : 1;
                    }
                }
            }
            sb.AppendLine("   ince cisimle cakisma: " + (cakisan.Count == 0 ? "yok" : string.Join(", ", cakisan.Select(kv => kv.Key + " x" + kv.Value))));
            // iki aci: yandan zemin hizasindan ve capraz ustten
            Vector3 m = b.center;
            float r = Mathf.Max(b.extents.x, b.extents.z) + 0.6f;
            foreach (var (ad, yon, yuk) in new[] { ("yan", new Vector3(1f, 0f, 0.3f), 0.18f), ("ust", new Vector3(-0.6f, 0f, -1f), 1.4f) })
            {
                Vector3 p = m + yon.normalized * r * 1.9f;
                p.y = Zemin(p) + yuk;
                kam.transform.position = p;
                kam.transform.rotation = Quaternion.LookRotation(m + Vector3.down * 0.15f - p);
                KarantinaOnizleme.Cek(kam, 960, 540, Path.Combine(cikti, c.name + "_" + ad + ".png"));
            }
            // tam tepeden: govdenin icinden gecen direk / esya var mi
            kam.transform.position = m + Vector3.up * (r * 2.6f + 1f);
            kam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            KarantinaOnizleme.Cek(kam, 960, 540, Path.Combine(cikti, c.name + "_tepe.png"));
        }
        File.WriteAllText(Path.Combine(cikti, "ceset_olcum.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    // Bos sahnede: yeni CesetYap (kok hareketiyle oynatma) + zemine oturtma; her cesedin yandan goruntusu ve en yuksek noktasi.
    // Uretilen mesh'ler sahnedeki gercek adlarla yazilir (Ceset_1..7); sahne bastan kurulunca ayni adlarla yeniden uretilir.
    public static void PozTest()
    {
        string cikti = KarantinaKurulum.Arg("-kcOut") ?? "CesetPoz";
        Directory.CreateDirectory(cikti);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane);
        zemin.transform.localScale = new Vector3(4f, 1f, 4f);
        zemin.tag = "Yol";
        var isik = new GameObject("Isik").AddComponent<Light>();
        isik.type = LightType.Directional; isik.intensity = 1.2f; isik.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
        var kam = new GameObject("Kamera").AddComponent<Camera>();
        kam.enabled = false; kam.fieldOfView = 40f; kam.nearClipPlane = 0.05f; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
        var grp = new GameObject("Cesetler").transform;
        var sb = new StringBuilder();
        string[] pf = { "Warzombie F Pedroso", "copzombie_l_actisdato", "Zombiegirl W Kurniawan", "Girlscout T Masuyama", "Parasite L Starkie", "Pumpkinhulk L Shaw" };
        for (int i = 0; i < pf.Length; i++)
        {
            var c = KarantinaSahne.CesetYap(pf[i], "Ceset_" + (i + 1), grp);
            if (c == null) { sb.AppendLine(pf[i] + ": yok"); continue; }
            c.transform.SetPositionAndRotation(new Vector3(-3f + (i % 3) * 3f, 0f, (i / 3) * 4f), Quaternion.identity);
            string o = KarantinaSahne.CesetiZemineOturt(c);
            Physics.SyncTransforms();
            Bounds b = new Bounds(c.transform.position, Vector3.zero);
            int alt = 0, top = 0;
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    b.Encapsulate(w); top++;
                    if (w.y < -0.01f) alt++;
                }
            sb.AppendLine($"{pf[i]}: {o}; boyut {b.size:F2}, en yuksek {b.max.y * 100f:F0} cm, zemin alti {alt}/{top}");
            foreach (var (ad, yon) in new[] { ("yan", Vector3.right), ("on", Vector3.forward), ("ust", new Vector3(0.5f, 1.4f, -1f)) })
            {
                Vector3 p = b.center + yon.normalized * (Mathf.Max(b.size.x, b.size.z) + 1.2f) * 1.6f;
                if (ad != "ust") p.y = 0.12f;
                kam.transform.position = p;
                kam.transform.rotation = Quaternion.LookRotation(new Vector3(b.center.x, ad == "ust" ? 0f : 0.15f, b.center.z) - p);
                KarantinaOnizleme.Cek(kam, 800, 450, Path.Combine(cikti, (i + 1) + "_" + pf[i].Split(' ')[0] + "_" + ad + ".png"));
            }
        }
        File.WriteAllText(Path.Combine(cikti, "poz.txt"), sb.ToString() + "\n" + string.Join("\n", KarantinaSahne.SonLog()), Encoding.UTF8);
        EditorApplication.Exit(0);
    }

    static bool Yolda(Transform t, string ad)
    {
        for (var a = t; a != null; a = a.parent) if (a.name == ad) return true;
        return false;
    }

    static readonly System.Collections.Generic.Dictionary<string, int> batilan = new System.Collections.Generic.Dictionary<string, int>();
    static Collider SonZemin;

    // "Yol" etiketli zemin carpistiricisina yukaridan isin (yoksa 0)
    public static float Zemin(Vector3 p)
    {
        var vuruslar = Physics.RaycastAll(new Vector3(p.x, p.y + 3f, p.z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
        float y = float.NegativeInfinity;
        SonZemin = null;
        foreach (var h in vuruslar) if (h.collider.CompareTag("Yol") && h.point.y > y) { y = h.point.y; SonZemin = h.collider; }
        return float.IsNegativeInfinity(y) ? 0f : y;
    }
}
