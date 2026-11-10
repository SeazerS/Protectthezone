using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada, edit modu): oyuncunun baslangic noktasindan CharacterController kurallariyla (adim yuksekligi,
// govde carpismasi) yuruyerek ulasilabilen her 0.5 m'lik hucreyi gezer; zemini olmayan / cok derinde olan komsu hucreleri
// "bosluk" (oyuncu boslugun icine yuruyup duser), 3 m'den derin ani cukurlari "dusme" olarak isaretler.
// -btOut <klasor> -btSahne <yol> [-btAdim 0.5]
public static class BoslukTarama
{
    const byte Yok = 0, Ulasilir = 1, Engel = 2, Bosluk = 3, Dusme = 4, Dik = 5;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-btOut");
        string sahne = Arg("-btSahne");
        float adim = float.Parse(Arg("-btAdim") ?? "0.5", System.Globalization.CultureInfo.InvariantCulture);
        float zipla = float.Parse(Arg("-btYuk") ?? "0", System.Globalization.CultureInfo.InvariantCulture);   // >0: bu yukseklige kadar zipla / cik
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            Physics.SyncTransforms();

            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            var cc = fpc.GetComponent<CharacterController>();
            float yaricap = cc.radius, boy = cc.height, adimYuk = Mathf.Max(cc.stepOffset, 0.3f), egim = cc.slopeLimit;
            sb.AppendLine($"Oyuncu {fpc.transform.position.ToString("F2")} CC yaricap {yaricap} boy {boy} stepOffset {cc.stepOffset} slopeLimit {egim}");
            foreach (var col in fpc.GetComponentsInChildren<Collider>()) col.enabled = false;   // kendi govdesi taramayi engellemesin
            Physics.SyncTransforms();

            float x0 = -100f, x1 = 140f, z0 = -125f, z1 = 120f;
            int nx = Mathf.CeilToInt((x1 - x0) / adim), nz = Mathf.CeilToInt((z1 - z0) / adim);
            var durum = new byte[nx, nz];
            var yuk = new float[nx, nz];
            Vector3 Mer(int i, int j) => new Vector3(x0 + (i + 0.5f) * adim, 0f, z0 + (j + 0.5f) * adim);

            bool ZeminBul(float x, float z, float ustY, out float y, out Vector3 n)
            {
                if (Physics.Raycast(new Vector3(x, ustY, z), Vector3.down, out var h, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                { y = h.point.y; n = h.normal; return true; }
                y = 0f; n = Vector3.up; return false;
            }

            // baslangic: oyuncunun ayaginin altindaki zemin
            Vector3 bas = fpc.transform.position;
            if (!ZeminBul(bas.x, bas.z, bas.y + 2f, out float by, out _)) { sb.AppendLine("BASLANGIC ZEMINI YOK"); File.WriteAllText(Path.Combine(cikti, "bosluk.txt"), sb.ToString()); EditorApplication.Exit(2); return; }
            int si = Mathf.FloorToInt((bas.x - x0) / adim), sj = Mathf.FloorToInt((bas.z - z0) / adim);
            durum[si, sj] = Ulasilir; yuk[si, sj] = by;
            var kuyruk = new Queue<Vector2Int>();
            kuyruk.Enqueue(new Vector2Int(si, sj));
            int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, dz = { 0, 0, 1, -1, 1, -1, 1, -1 };
            var bosluklar = new List<Vector3>();
            var dusmeler = new List<Vector3>();
            float derinSinir = -4f;

            while (kuyruk.Count > 0)
            {
                var c = kuyruk.Dequeue();
                float h = yuk[c.x, c.y];
                for (int k = 0; k < 8; k++)
                {
                    int ni = c.x + dx[k], nj = c.y + dz[k];
                    if (ni < 0 || nj < 0 || ni >= nx || nj >= nz || durum[ni, nj] != Yok) continue;
                    Vector3 m = Mer(ni, nj);
                    if (!ZeminBul(m.x, m.z, h + adimYuk + 0.3f, out float y, out Vector3 nrm) || y < derinSinir)
                    {
                        // zemin yok: ama hucre bir duvar / bina kutlesinin ICINDE olabilir (oyuncu giremez) -> bosluk degil, engel
                        Vector3 q1 = new Vector3(m.x, h + adimYuk + yaricap, m.z), q2 = new Vector3(m.x, h + boy - yaricap, m.z);
                        if (Physics.CheckCapsule(q1, q2, yaricap * 0.95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { durum[ni, nj] = Engel; continue; }
                        durum[ni, nj] = Bosluk;
                        bosluklar.Add(new Vector3(m.x, h, m.z));
                        continue;
                    }
                    if (h - y > 3f) { durum[ni, nj] = Dusme; dusmeler.Add(new Vector3(m.x, y, m.z)); continue; }
                    float cikis = zipla > 0f ? zipla : adimYuk + adim * Mathf.Tan(egim * Mathf.Deg2Rad);
                    if (y - h > cikis || (zipla <= 0f && nrm.y < Mathf.Cos(egim * Mathf.Deg2Rad) - 0.02f && y > h)) { durum[ni, nj] = Dik; continue; }
                    // govde carpismasi (ayak y'de, adim yuksekligi kadar yukari)
                    Vector3 p1 = new Vector3(m.x, y + adimYuk + yaricap, m.z), p2 = new Vector3(m.x, y + boy - yaricap, m.z);
                    if (Physics.CheckCapsule(p1, p2, yaricap * 0.95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { durum[ni, nj] = Engel; continue; }
                    durum[ni, nj] = Ulasilir; yuk[ni, nj] = y;
                    kuyruk.Enqueue(new Vector2Int(ni, nj));
                }
            }

            int ulasilir = 0, minI = nx, maxI = 0, minJ = nz, maxJ = 0;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                if (durum[i, j] == Ulasilir) { ulasilir++; minI = Mathf.Min(minI, i); maxI = Mathf.Max(maxI, i); minJ = Mathf.Min(minJ, j); maxJ = Mathf.Max(maxJ, j); }
            sb.AppendLine($"Ulasilir hucre {ulasilir} ({ulasilir * adim * adim:F0} m2); ulasilir alan x [{x0 + minI * adim:F1}, {x0 + (maxI + 1) * adim:F1}] z [{z0 + minJ * adim:F1}, {z0 + (maxJ + 1) * adim:F1}]");
            sb.AppendLine($"Bosluk komsu hucre {bosluklar.Count}, dusme (>3 m cukur) {dusmeler.Count}");
            string dokum = Arg("-btDump");
            if (dokum != null)
            {
                var dsb = new StringBuilder();
                int ad2 = Mathf.RoundToInt((Arg("-btDumpAdim") != null ? float.Parse(Arg("-btDumpAdim"), System.Globalization.CultureInfo.InvariantCulture) : 5f) / adim);
                for (int i = 0; i < nx; i += ad2) for (int j = 0; j < nz; j += ad2)
                    if (durum[i, j] == Ulasilir) dsb.AppendLine($"{Mer(i, j).x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)} {yuk[i, j].ToString("F2", System.Globalization.CultureInfo.InvariantCulture)} {Mer(i, j).z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}");
                File.WriteAllText(dokum, dsb.ToString());
            }

            // kumeler (8 komsu, 1.6 m icinde birlesir)
            void Kumele(List<Vector3> noktalar, string ad)
            {
                var kal = new List<Vector3>(noktalar);
                int no = 0;
                var rapor = new List<(int n, Vector3 mn, Vector3 mx, float y)>();
                while (kal.Count > 0)
                {
                    var grup = new List<Vector3> { kal[kal.Count - 1] }; kal.RemoveAt(kal.Count - 1);
                    for (int q = 0; q < grup.Count; q++)
                        for (int r = kal.Count - 1; r >= 0; r--)
                            if ((new Vector2(kal[r].x - grup[q].x, kal[r].z - grup[q].z)).sqrMagnitude <= 1.6f * 1.6f) { grup.Add(kal[r]); kal.RemoveAt(r); }
                    var mn = new Vector3(grup.Min(v => v.x), 0, grup.Min(v => v.z)); var mx = new Vector3(grup.Max(v => v.x), 0, grup.Max(v => v.z));
                    rapor.Add((grup.Count, mn, mx, grup.Average(v => v.y)));
                    no++;
                }
                sb.AppendLine($"-- {ad}: {no} kume");
                foreach (var r in rapor.OrderByDescending(r => r.n))
                    sb.AppendLine($"   {r.n,5} hucre  x [{r.mn.x:F1}, {r.mx.x:F1}]  z [{r.mn.z:F1}, {r.mx.z:F1}]  kenar zemin y~{r.y:F2}");
            }
            // zemin collider'lari: her ulasilir hucrenin altindaki collider + gorunur mu (Renderer var / acik)
            var zeminSayac = new Dictionary<string, (int n, bool gorunur, string malzeme)>();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                if (durum[i, j] != Ulasilir) continue;
                Vector3 m = Mer(i, j);
                if (!Physics.Raycast(new Vector3(m.x, yuk[i, j] + 0.3f, m.z), Vector3.down, out var h2, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var col = h2.collider;
                string ad = col.transform.parent != null && col.transform.parent.parent != null ? col.transform.parent.parent.name + "/" + col.transform.parent.name + "/" + col.name : col.transform.parent != null ? col.transform.parent.name + "/" + col.name : col.name;
                var rend = col.GetComponent<Renderer>() ?? col.GetComponentInParent<Renderer>();
                bool gorunur = rend != null && rend.enabled && rend.gameObject.activeInHierarchy;
                string mal = rend != null && rend.sharedMaterial != null ? rend.sharedMaterial.name : "-";
                zeminSayac.TryGetValue(ad, out var e);
                zeminSayac[ad] = (e.n + 1, gorunur, mal);
            }
            sb.AppendLine("-- ZEMIN collider'lari (ulasilir hucre sayisi, gorunur mu, malzeme):");
            foreach (var kv in zeminSayac.OrderByDescending(k => k.Value.n).Take(25))
                sb.AppendLine($"   {kv.Value.n,6} hucre  gorunur={kv.Value.gorunur,-5}  {kv.Value.malzeme,-28}  {kv.Key}");
            // beyaz Plane'in gorundugu yerler: ulasilir hucrelerden ust zemini "Yollar/Plane" olanlar
            {
                var planeHucre = new List<Vector3>();
                var pTex = new Texture2D(nx, nz, TextureFormat.RGB24, false);
                var pPx = new Color32[nx * nz];
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                {
                    Color32 c = new Color32(20, 20, 24, 255);
                    if (durum[i, j] == Ulasilir)
                    {
                        c = new Color32(70, 110, 70, 255);
                        Vector3 m = Mer(i, j);
                        if (Physics.Raycast(new Vector3(m.x, yuk[i, j] + 0.3f, m.z), Vector3.down, out var h3, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h3.collider.name == "Plane")
                        { c = new Color32(255, 255, 255, 255); planeHucre.Add(new Vector3(m.x, yuk[i, j], m.z)); }
                    }
                    pPx[j * nx + i] = c;
                }
                pTex.SetPixels32(pPx); pTex.Apply();
                File.WriteAllBytes(Path.Combine(cikti, "plane.png"), pTex.EncodeToPNG());
                Kumele(planeHucre, "BEYAZ PLANE gorunen yerler");
            }
            foreach (var kv in zeminSayac.Where(k => !k.Value.gorunur).OrderByDescending(k => k.Value.n))
                sb.AppendLine($"   GORUNMEZ ZEMIN: {kv.Value.n} hucre  {kv.Key}");
            sb.AppendLine($"   toplam {zeminSayac.Count} zemin collider'i");
            var yuksek = new List<Vector3>();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                if (durum[i, j] == Ulasilir && yuk[i, j] > 1.6f) yuksek.Add(new Vector3(Mer(i, j).x, yuk[i, j], Mer(i, j).z));
            Kumele(yuksek, "YUKSEK ZEMIN (y > 1.6, uzerine cikilmis)");
            Kumele(bosluklar, "BOSLUK (zemin yok / cok derin)");
            Kumele(dusmeler, "DUSME (3 m'den derin cukur)");

            // resim: yesil ulasilir, kirmizi bosluk, turuncu dusme, gri engel / dik
            int olcek = 3;
            var tex = new Texture2D(nx * olcek / 1, nz * olcek / 1, TextureFormat.RGB24, false);
            var px = new Color32[tex.width * tex.height];
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                Color32 col = durum[i, j] switch
                {
                    Ulasilir => new Color32(60, 160, 70, 255),
                    Bosluk => new Color32(255, 30, 30, 255),
                    Dusme => new Color32(255, 150, 20, 255),
                    Engel => new Color32(110, 110, 120, 255),
                    Dik => new Color32(70, 70, 150, 255),
                    _ => new Color32(20, 20, 24, 255)
                };
                for (int u = 0; u < olcek; u++) for (int v = 0; v < olcek; v++) px[(j * olcek + v) * tex.width + i * olcek + u] = col;
            }
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(Path.Combine(cikti, "bosluk.png"), tex.EncodeToPNG());
            sb.AppendLine($"Resim: x0 {x0} z0 {z0} hucre {adim} m, olcek {olcek} px (sol alt = x0,z0; yukari = +z)");
            File.WriteAllText(Path.Combine(cikti, "bosluk.txt"), sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            sb.AppendLine("HATA " + e);
            File.WriteAllText(Path.Combine(cikti, "bosluk.txt"), sb.ToString());
            EditorApplication.Exit(3);
        }
    }
}
