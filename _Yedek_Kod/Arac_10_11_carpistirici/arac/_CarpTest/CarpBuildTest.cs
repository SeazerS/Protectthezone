using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// GECICI (sadece kopyada): build'de okunamaz mesh'li MeshCollider'lar pisiyor mu - hedeflere dort yandan isin atar
public class CarpBuildTest : MonoBehaviour
{
    public Transform[] hedefler;

    void Start()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"editor={Application.isEditor} surum={Application.unityVersion}");
        foreach (var h in hedefler)
        {
            var cs = h.GetComponentsInChildren<Collider>();
            var rs = h.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            int isin = 0, isabet = 0;
            float toplam = 0f;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int i = 1; i <= 5; i++)
                {
                    Vector3 hedef = new Vector3(b.center.x, b.min.y + b.size.y * i / 6f, b.center.z);
                    var ray = new Ray(hedef + d * (b.extents.magnitude + 3f), -d);
                    isin++;
                    float en = float.PositiveInfinity;
                    foreach (var c in cs) if (c.Raycast(ray, out RaycastHit hit, 200f)) en = Mathf.Min(en, hit.distance);
                    if (!float.IsInfinity(en)) { isabet++; toplam += en; }
                }
            }
            var mcs = cs.OfType<MeshCollider>().ToList();
            sb.AppendLine($"{h.name}: carpistirici {cs.Length} (mesh {mcs.Count}, convex {mcs.Count(m => m.convex)}, mesh'i null {mcs.Count(m => m.sharedMesh == null)}, sinir hacmi sifir {cs.Count(c => c.bounds.size.sqrMagnitude < 1e-8f)}), isin {isin} isabet {isabet} ort mesafe {(isabet > 0 ? toplam / isabet : 0f):F3}");
        }
        string yol = null;
        var a2 = System.Environment.GetCommandLineArgs();
        int j = System.Array.IndexOf(a2, "-sonuc");
        yol = j >= 0 && j + 1 < a2.Length ? a2[j + 1] : Path.Combine(Application.persistentDataPath, "carp_sonuc.txt");
        File.WriteAllText(yol, sb.ToString());
        if (!Application.isEditor) Application.Quit();
    }
}
