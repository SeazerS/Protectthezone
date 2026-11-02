using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// LOD için mesh sadeleştirme: kenar çökertme + hata kuadriği (yarım kenar: köşe komşusunun üstüne çöker, yeni köşe üretmez)
// dikiş / sert kenar (bölünmüş köşe), açık kenar ve manifold olmayan kenar köşeleri kilitli: doku ve siluet bozulmasın
public static class MeshSadelestir
{
    struct Aday { public double maliyet; public int kaynak, hedef, surumK, surumH; }

    // son çalışmanın sayaçları (teşhis için)
    public static string SonRapor = "";

    // oran: hedef üçgen oranı (0.45 = %45). hataOrani: köşe, modelin köşegeninin bu oranından fazla kaymasın (şekil bozulmasın);
    // sınıra gelince hedefe ulaşmadan durur. Anlamlı küçülme yoksa yine de sonucu döndürür, karar çağırana kalır.
    public static Mesh Sadelestir(Mesh m, float oran, float hataOrani = 0.005f)
    {
        for (int s = 0; s < m.subMeshCount; s++) if (m.GetTopology(s) != MeshTopology.Triangles) return null;
        Vector3[] v = m.vertices;
        int vn = v.Length;

        // üçgenler + alt mesh
        var ucgenler = new List<int>();
        var altMesh = new List<int>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            int[] t = m.GetTriangles(s);
            ucgenler.AddRange(t);
            for (int i = 0; i < t.Length / 3; i++) altMesh.Add(s);
        }
        int tn = altMesh.Count;
        if (tn < 50) return null;

        // FBX'te aynı köşe her üçgen için ayrı yazılmış olabilir: konum + normal + uv + tanjant yönü aynıysa tek köşe
        Vector3[] kn = m.normals; Vector2[] kuv = m.uv; Vector4[] ktan = m.tangents;
        bool nVar = kn != null && kn.Length == vn, uvVar = kuv != null && kuv.Length == vn, tVar = ktan != null && ktan.Length == vn;
        var temsil = new int[vn];
        var esle = new Dictionary<(Vector3, int, int, int, int, int, int), int>();
        for (int i = 0; i < vn; i++)
        {
            var anahtar = (v[i],
                nVar ? Mathf.RoundToInt(kn[i].x * 1000f) : 0, nVar ? Mathf.RoundToInt(kn[i].y * 1000f) : 0, nVar ? Mathf.RoundToInt(kn[i].z * 1000f) : 0,
                uvVar ? Mathf.RoundToInt(kuv[i].x * 8192f) : 0, uvVar ? Mathf.RoundToInt(kuv[i].y * 8192f) : 0,
                tVar ? (ktan[i].w < 0f ? -1 : 1) : 0);
            if (!esle.TryGetValue(anahtar, out int ilk)) { ilk = i; esle[anahtar] = i; }
            temsil[i] = ilk;
        }
        for (int i = 0; i < ucgenler.Count; i++) ucgenler[i] = temsil[ucgenler[i]];

        // aynı konumdaki köşeler tek düğüm; düğümde birden çok farklı köşe (dikiş / sert kenar) varsa kilitli
        var dugumu = new int[vn];
        var konum = new List<Vector3>();
        var harita = new Dictionary<Vector3, int>();
        var kanat = new List<int>();
        for (int i = 0; i < vn; i++)
        {
            if (!harita.TryGetValue(v[i], out int d)) { d = konum.Count; harita[v[i]] = d; konum.Add(v[i]); kanat.Add(0); }
            dugumu[i] = d;
            if (temsil[i] == i) kanat[d]++;
        }
        int dn = konum.Count;
        var kilitli = new bool[dn];
        for (int d = 0; d < dn; d++) kilitli[d] = kanat[d] > 1;

        var tk = new int[tn * 3];   // üçgen köşesi (mesh köşesi)
        var td = new int[tn * 3];   // üçgen düğümü
        var canli = new bool[tn];
        for (int i = 0; i < tn * 3; i++) { tk[i] = ucgenler[i]; td[i] = dugumu[ucgenler[i]]; }
        for (int t = 0; t < tn; t++) canli[t] = td[t * 3] != td[t * 3 + 1] && td[t * 3 + 1] != td[t * 3 + 2] && td[t * 3] != td[t * 3 + 2];

        // kenar sayımı: açık / manifold olmayan kenar köşeleri kilitli
        var kenar = new Dictionary<long, int>();
        for (int t = 0; t < tn; t++)
        {
            if (!canli[t]) continue;
            for (int k = 0; k < 3; k++)
            {
                long a = td[t * 3 + k], b = td[t * 3 + (k + 1) % 3];
                long anahtar = a < b ? a * dn + b : b * dn + a;
                kenar[anahtar] = kenar.TryGetValue(anahtar, out int c) ? c + 1 : 1;
            }
        }
        foreach (var kv in kenar)
            if (kv.Value != 2) { kilitli[(int)(kv.Key / dn)] = true; kilitli[(int)(kv.Key % dn)] = true; }

        // düğüm -> üçgenler, kuadrikler
        var komsuUcgen = new List<int>[dn];
        for (int d = 0; d < dn; d++) komsuUcgen[d] = new List<int>(8);
        var q = new double[dn * 10];
        for (int t = 0; t < tn; t++)
        {
            if (!canli[t]) continue;
            for (int k = 0; k < 3; k++) komsuUcgen[td[t * 3 + k]].Add(t);
            Vector3 p0 = konum[td[t * 3]], p1 = konum[td[t * 3 + 1]], p2 = konum[td[t * 3 + 2]];
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            double alan = System.Math.Sqrt((double)n.x * n.x + (double)n.y * n.y + (double)n.z * n.z);
            if (alan < 1e-30) continue;
            double nx = n.x / alan, ny = n.y / alan, nz = n.z / alan, dd = -(nx * p0.x + ny * p0.y + nz * p0.z);
            // ağırlıksız: maliyet = düzlemlere uzaklık karesi toplamı, hata sınırı mesafe olarak okunabilsin
            double w = 1.0;
            for (int k = 0; k < 3; k++) KuadrikEkle(q, td[t * 3 + k], nx, ny, nz, dd, w);
        }

        var surum = new int[dn];
        var yasiyor = new bool[dn];
        for (int d = 0; d < dn; d++) yasiyor[d] = true;
        var yigin = new List<Aday>(tn * 3);

        void AdayEkle(int a, int b)
        {
            if (kilitli[a] || !yasiyor[a] || !yasiyor[b]) return;
            Vector3 p = konum[b];
            double c = Maliyet(q, a, b, p);
            YiginEkle(yigin, new Aday { maliyet = c, kaynak = a, hedef = b, surumK = surum[a], surumH = surum[b] });
        }

        for (int t = 0; t < tn; t++)
        {
            if (!canli[t]) continue;
            for (int k = 0; k < 3; k++)
            {
                int a = td[t * 3 + k], b = td[t * 3 + (k + 1) % 3];
                AdayEkle(a, b);
                AdayEkle(b, a);
            }
        }

        int canliSayi = 0;
        for (int t = 0; t < tn; t++) if (canli[t]) canliSayi++;
        int hedefSayi = Mathf.Max(4, Mathf.RoundToInt(tn * oran));
        var komsuA = new HashSet<int>();
        var gorulen = new HashSet<int>();
        var ortak = new List<int>();

        int kilitSayi = 0; for (int d = 0; d < dn; d++) if (kilitli[d]) kilitSayi++;
        int ilkAday = yigin.Count, bayat = 0, rOrtak = 0, rBag = 0, rTers = 0, coken = 0;
        double azami = (double)hataOrani * m.bounds.size.magnitude;
        azami *= azami;
        bool sinir = false;
        while (canliSayi > hedefSayi && yigin.Count > 0)
        {
            // yığının en ucuzu sınırı geçtiyse geri kalan hepsi geçiyor
            if (yigin[0].maliyet > azami) { sinir = true; break; }
            Aday ad = YiginAl(yigin);
            int u = ad.kaynak, h = ad.hedef;
            if (!yasiyor[u] || !yasiyor[h] || ad.surumK != surum[u] || ad.surumH != surum[h]) { bayat++; continue; }

            // kenarı paylaşan üçgenler ve h'nin o üçgenlerdeki köşesi
            ortak.Clear();
            int hKose = -1;
            foreach (int t in komsuUcgen[u])
            {
                if (!canli[t]) continue;
                for (int k = 0; k < 3; k++) if (td[t * 3 + k] == h) { ortak.Add(t); hKose = tk[t * 3 + k]; }
            }
            if (ortak.Count != 2) { rOrtak++; continue; }

            // bağ koşulu: ortak komşu sayısı kenarı paylaşan üçgen sayısı kadar olmalı (yoksa katlanma / manifold bozulur)
            komsuA.Clear();
            foreach (int t in komsuUcgen[u]) if (canli[t]) for (int k = 0; k < 3; k++) komsuA.Add(td[t * 3 + k]);
            int ortakKomsu = 0;
            gorulen.Clear();
            foreach (int t in komsuUcgen[h])
                if (canli[t])
                    for (int k = 0; k < 3; k++)
                    {
                        int x = td[t * 3 + k];
                        if (x != u && x != h && komsuA.Contains(x) && gorulen.Add(x)) ortakKomsu++;
                    }
            if (ortakKomsu != 2) { rBag++; continue; }

            // ters dönme denetimi
            bool gecersiz = false;
            Vector3 yeni = konum[h];
            foreach (int t in komsuUcgen[u])
            {
                if (!canli[t] || ortak.Contains(t)) continue;
                Vector3 a0 = konum[td[t * 3]], a1 = konum[td[t * 3 + 1]], a2 = konum[td[t * 3 + 2]];
                Vector3 once = Vector3.Cross(a1 - a0, a2 - a0);
                Vector3 b0 = td[t * 3] == u ? yeni : a0, b1 = td[t * 3 + 1] == u ? yeni : a1, b2 = td[t * 3 + 2] == u ? yeni : a2;
                Vector3 sonra = Vector3.Cross(b1 - b0, b2 - b0);
                // ölçekten bağımsız (Vector3.normalized 1e-5'ten kısa vektörü sıfır yapıyor: milimetrik üçgenlerin hepsi reddediliyordu)
                double lo = System.Math.Sqrt((double)once.x * once.x + (double)once.y * once.y + (double)once.z * once.z);
                double ls = System.Math.Sqrt((double)sonra.x * sonra.x + (double)sonra.y * sonra.y + (double)sonra.z * sonra.z);
                if (lo < 1e-30) continue;
                double nokta = ((double)once.x * sonra.x + (double)once.y * sonra.y + (double)once.z * sonra.z) / (lo * ls + 1e-300);
                if (ls < lo * 1e-3 || nokta < 0.25) { gecersiz = true; break; }
            }
            if (gecersiz) { rTers++; continue; }
            coken++;

            // çökert: u -> h
            foreach (int t in ortak) { canli[t] = false; canliSayi--; }
            foreach (int t in komsuUcgen[u])
            {
                if (!canli[t]) continue;
                for (int k = 0; k < 3; k++)
                    if (td[t * 3 + k] == u) { td[t * 3 + k] = h; tk[t * 3 + k] = hKose; }
                komsuUcgen[h].Add(t);
            }
            komsuUcgen[u].Clear();
            yasiyor[u] = false;
            for (int i = 0; i < 10; i++) q[h * 10 + i] += q[u * 10 + i];
            surum[h]++;

            // sadece h'li kenarların maliyeti değişti (h'nin kuadriği büyüdü): onları yeniden ekle
            komsuA.Clear();
            foreach (int t in komsuUcgen[h]) if (canli[t]) for (int k = 0; k < 3; k++) { int x = td[t * 3 + k]; if (x != h) komsuA.Add(x); }
            foreach (int x in komsuA) { AdayEkle(h, x); AdayEkle(x, h); }
        }

        SonRapor = $"dugum {dn} kilitli {kilitSayi} ilk aday {ilkAday} bayat {bayat} ortak!=2 {rOrtak} bag {rBag} ters {rTers} coken {coken} kalan ucgen {canliSayi}/{tn}{(sinir ? " (hata sinirinda durdu)" : "")}";

        // kullanılan köşeleri topla
        var yeniIndeks = new Dictionary<int, int>();
        var kullanilan = new List<int>();
        var altListe = new List<int>[m.subMeshCount];
        for (int s = 0; s < m.subMeshCount; s++) altListe[s] = new List<int>();
        for (int t = 0; t < tn; t++)
        {
            if (!canli[t]) continue;
            for (int k = 0; k < 3; k++)
            {
                int o = tk[t * 3 + k];
                if (!yeniIndeks.TryGetValue(o, out int ni)) { ni = kullanilan.Count; yeniIndeks[o] = ni; kullanilan.Add(o); }
                altListe[altMesh[t]].Add(ni);
            }
        }

        var cikti = new Mesh();
        if (kullanilan.Count > 65535) cikti.indexFormat = IndexFormat.UInt32;
        cikti.SetVertices(Sec(v, kullanilan));
        var nrm = m.normals; if (nrm != null && nrm.Length == vn) cikti.SetNormals(Sec(nrm, kullanilan));
        var tan = m.tangents; if (tan != null && tan.Length == vn) cikti.SetTangents(Sec(tan, kullanilan));
        var renk = m.colors; if (renk != null && renk.Length == vn) cikti.SetColors(Sec(renk, kullanilan));
        for (int ch = 0; ch < 4; ch++)
        {
            var uv = new List<Vector4>();
            m.GetUVs(ch, uv);
            if (uv.Count == vn) cikti.SetUVs(ch, Sec(uv.ToArray(), kullanilan));
        }
        cikti.subMeshCount = m.subMeshCount;
        for (int s = 0; s < m.subMeshCount; s++) cikti.SetTriangles(altListe[s], s, false);
        cikti.RecalculateBounds();
        return cikti;
    }

    // güvenlik ağı: LOD'un sınır kutusu ne kadar küçüldü, üçgenlerin ne kadarı (alanca) köşe normallerine ters bakıyor
    public static void Denetle(Mesh kaynak, Mesh lod, out float kutuOrani, out float tersOrani)
    {
        Vector3 a = kaynak.bounds.size, b = lod.bounds.size;
        kutuOrani = Mathf.Min(a.x > 1e-6f ? b.x / a.x : 1f, Mathf.Min(a.y > 1e-6f ? b.y / a.y : 1f, a.z > 1e-6f ? b.z / a.z : 1f));
        tersOrani = TersAlan(lod) - TersAlan(kaynak);
    }

    static float TersAlan(Mesh m)
    {
        Vector3[] v = m.vertices, n = m.normals;
        if (n == null || n.Length != v.Length) return 0f;
        double ters = 0, toplam = 0;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            int[] t = m.GetTriangles(s);
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 fn = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                double alan = System.Math.Sqrt((double)fn.x * fn.x + (double)fn.y * fn.y + (double)fn.z * fn.z);
                Vector3 vn = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
                toplam += alan;
                if ((double)fn.x * vn.x + (double)fn.y * vn.y + (double)fn.z * vn.z < 0) ters += alan;
            }
        }
        return toplam > 0 ? (float)(ters / toplam) : 0f;
    }

    static List<T> Sec<T>(T[] kaynak, List<int> indeks)
    {
        var l = new List<T>(indeks.Count);
        foreach (int i in indeks) l.Add(kaynak[i]);
        return l;
    }

    static void KuadrikEkle(double[] q, int d, double a, double b, double c, double e, double w)
    {
        int o = d * 10;
        q[o] += w * a * a; q[o + 1] += w * a * b; q[o + 2] += w * a * c; q[o + 3] += w * a * e;
        q[o + 4] += w * b * b; q[o + 5] += w * b * c; q[o + 6] += w * b * e;
        q[o + 7] += w * c * c; q[o + 8] += w * c * e; q[o + 9] += w * e * e;
    }

    static double Maliyet(double[] q, int a, int b, Vector3 p)
    {
        int oa = a * 10, ob = b * 10;
        double x = p.x, y = p.y, z = p.z;
        double q0 = q[oa] + q[ob], q1 = q[oa + 1] + q[ob + 1], q2 = q[oa + 2] + q[ob + 2], q3 = q[oa + 3] + q[ob + 3];
        double q4 = q[oa + 4] + q[ob + 4], q5 = q[oa + 5] + q[ob + 5], q6 = q[oa + 6] + q[ob + 6];
        double q7 = q[oa + 7] + q[ob + 7], q8 = q[oa + 8] + q[ob + 8], q9 = q[oa + 9] + q[ob + 9];
        return q0 * x * x + 2 * q1 * x * y + 2 * q2 * x * z + 2 * q3 * x + q4 * y * y + 2 * q5 * y * z + 2 * q6 * y + q7 * z * z + 2 * q8 * z + q9;
    }

    // küçük ikili yığın (en düşük maliyet üstte)
    static void YiginEkle(List<Aday> y, Aday a)
    {
        y.Add(a);
        int i = y.Count - 1;
        while (i > 0)
        {
            int p = (i - 1) / 2;
            if (y[p].maliyet <= y[i].maliyet) break;
            (y[p], y[i]) = (y[i], y[p]);
            i = p;
        }
    }

    static Aday YiginAl(List<Aday> y)
    {
        Aday ust = y[0];
        int son = y.Count - 1;
        y[0] = y[son];
        y.RemoveAt(son);
        int i = 0;
        while (true)
        {
            int l = i * 2 + 1, r = l + 1, k = i;
            if (l < y.Count && y[l].maliyet < y[k].maliyet) k = l;
            if (r < y.Count && y[r].maliyet < y[k].maliyet) k = r;
            if (k == i) break;
            (y[k], y[i]) = (y[i], y[k]);
            i = k;
        }
        return ust;
    }
}
