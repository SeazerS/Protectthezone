using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

// 17.12 kullanıcı: "parmakların görünümü yanlış, düzenini ve rotasyonunu düzgün ayarla". eski sol yumruk pompalı kavrayışından kopyalanıp
// küçük düzeltmelerle yamanmıştı; burada sol el kemiklerin dinlenme (bind) pozundan gerçek eklem açılarıyla sıfırdan kurulur
public static class SolElPozu
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    public static readonly string[] Zincirler = { "thumb", "index", "middle", "ring", "pinky" };

    public sealed class Poz
    {
        // parmaklar (işaret..serçe): MCP, PIP, DIP bükme (derece, + avuca); yan MCP'de bükmeden sonra (+ serçeye), burgu parmağın kendi ekseninde
        public Vector3[] bukme = new Vector3[4];
        public float[] yan = new float[4], burgu = new float[4];
        // baş parmak kökü (thumb_01, el uzayında): serçeye doğru, avuca doğru, burgu; menteşe yönü (0 avuca, 90 serçeye); 02 ve 03 bükme (derece)
        public Vector3 basKok;
        public float basYon, bas2, bas3;
    }

    public sealed class El
    {
        public Transform el;
        public Transform[][] z;                // [zincir][01, 02, 03, uç]; zincir 0 baş, 1 işaret, 2 orta, 3 yüzük, 4 serçe
        public Quaternion[][] bindYerel, bindEl; // bind: ebeveyne göre / el uzayında
        public Vector3[][] bindKonum;           // bind, el uzayında
        public Vector3 F, Lat, N;               // el uzayında: bilekten boğumlara, işaretten serçeye, avuç yönü
        public float[] yayilma = new float[4];  // bind'de parmağın avuç düzlemindeki açısı (+ serçeye)
        public float[][] r;                     // boğum yarıçapı (dünya, m)
        public float avucYuzey, sirtYuzey;      // avuç / el sırtı derisinin boğum hattından N yönünde yüksekliği (dünya, m)
        public string rapor = "";
    }

    static string F1(float v) => v.ToString("F1", IC);

    public static El Hazirla(SkinnedMeshRenderer smr, Transform el)
    {
        var e = new El { el = el };
        var sb = new StringBuilder();
        var bones = smr.bones; var bp = smr.sharedMesh.bindposes;
        Transform Bul(string ad) => el.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
        e.z = Zincirler.Select(a => new[] { Bul(a + "_01_l"), Bul(a + "_02_l"), Bul(a + "_03_l"), Bul(a + "_03_l_end") }).ToArray();
        if (e.z.Any(c => c.Any(t => t == null))) { e.rapor = "sol parmak kemigi eksik"; return null; }
        int Ix(Transform t) => Array.IndexOf(bones, t);
        if (Ix(el) < 0 || e.z.Any(c => c.Take(3).Any(t => Ix(t) < 0))) { e.rapor = "bind pozu eksik"; return null; }
        // bindpose: deri uzayından kemik uzayına; el uzayında kemik matrisi = bp[el] * bp[kemik]^-1
        Matrix4x4 HB(Transform t) => bp[Ix(el)] * bp[Ix(t)].inverse;
        Quaternion Don(Matrix4x4 m) => Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
        e.bindYerel = new Quaternion[5][]; e.bindEl = new Quaternion[5][]; e.bindKonum = new Vector3[5][];
        float sapma = 0f;
        for (int c = 0; c < 5; c++)
        {
            e.bindYerel[c] = new Quaternion[3]; e.bindEl[c] = new Quaternion[3]; e.bindKonum[c] = new Vector3[4];
            for (int j = 0; j < 3; j++)
            {
                var M = HB(e.z[c][j]);
                e.bindEl[c][j] = Don(M);
                e.bindKonum[c][j] = M.GetColumn(3);
                Transform par = e.z[c][j].parent;
                Matrix4x4 Mp = par == el ? Matrix4x4.identity : Ix(par) >= 0 ? HB(par) : Matrix4x4.identity;
                if (par != el && Ix(par) < 0) sb.AppendLine($"UYARI {e.z[c][j].name} ebeveyni {par.name} deride yok");
                e.bindYerel[c][j] = Quaternion.Inverse(Don(Mp)) * e.bindEl[c][j];
                Vector3 bl = Mp.inverse.MultiplyPoint3x4(e.bindKonum[c][j]);
                sapma = Mathf.Max(sapma, (bl - e.z[c][j].localPosition).magnitude / Mathf.Max(1e-6f, e.z[c][j].localPosition.magnitude));
            }
            e.bindKonum[c][3] = HB(e.z[c][2]).MultiplyPoint3x4(e.z[c][3].localPosition);
        }
        Vector3 K = (e.bindKonum[1][0] + e.bindKonum[4][0]) * 0.5f;
        e.F = K.normalized;
        Vector3 lat = e.bindKonum[4][0] - e.bindKonum[1][0];
        e.Lat = (lat - Vector3.Dot(lat, e.F) * e.F).normalized;
        e.N = Vector3.Cross(e.F, e.Lat).normalized;
        // avuç yönü: şimdiki yumrukta parmak uçlarının olduğu taraf
        float s = 0f;
        for (int c = 1; c < 5; c++) s += Vector3.Dot(el.InverseTransformPoint(e.z[c][3].position) - K, e.N);
        if (s < 0f) e.N = -e.N;
        sb.AppendLine($"bind: avuc boyu {F1(K.magnitude * 1000f)} (el birimi x1000), yerel konum sapmasi en cok %{F1(sapma * 100f)}, ebeveyn {string.Join(" ", e.z.Select(c => c[0].name + "<" + c[0].parent.name))}");
        for (int c = 0; c < 5; c++)
        {
            Vector3 d0 = (e.bindKonum[c][1] - e.bindKonum[c][0]).normalized, d1 = (e.bindKonum[c][2] - e.bindKonum[c][1]).normalized, d2 = (e.bindKonum[c][3] - e.bindKonum[c][2]).normalized;
            float yay = Mathf.Atan2(Vector3.Dot(d0, e.Lat), Vector3.Dot(d0, e.F)) * Mathf.Rad2Deg;
            if (c > 0) e.yayilma[c - 1] = yay;
            Vector3 kok = e.bindKonum[c][0];
            sb.AppendLine($"  bind {Zincirler[c]}: kok (F {F1(Vector3.Dot(kok, e.F) / K.magnitude * 100f)}% Lat {F1(Vector3.Dot(kok - K, e.Lat) / K.magnitude * 100f)}% N {F1(Vector3.Dot(kok - K, e.N) / K.magnitude * 100f)}%), " +
                $"yon F {Vector3.Dot(d0, e.F):F2} Lat {Vector3.Dot(d0, e.Lat):F2} N {Vector3.Dot(d0, e.N):F2}, yayilma {F1(yay)}, bind kivrim {F1(Vector3.Angle(d0, d1))}/{F1(Vector3.Angle(d1, d2))}, " +
                $"boy {string.Join("/", Enumerable.Range(0, 3).Select(j => F1((e.bindKonum[c][j + 1] - e.bindKonum[c][j]).magnitude / K.magnitude * 100f)))}%");
        }
        e.rapor = sb.ToString();
        return e;
    }

    // deriden boğum yarıçapları ve avuç yüzeyi (şimdiki pozda, dünya)
    public static void DeriOlc(El e, SkinnedMeshRenderer smr)
    {
        var bones = smr.bones; var bp = smr.sharedMesh.bindposes; var V = smr.sharedMesh.vertices; var BW = smr.sharedMesh.boneWeights;
        var km = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++) km[i] = bones[i] != null ? bones[i].localToWorldMatrix * bp[i] : Matrix4x4.identity;
        Vector3 Deri(int i)
        {
            var w = BW[i]; var v = V[i];
            Vector3 p = km[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0;
            if (w.weight1 > 0f) p += km[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1;
            if (w.weight2 > 0f) p += km[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2;
            if (w.weight3 > 0f) p += km[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
            return p;
        }
        float o = Olcek(e);
        e.r = new float[5][];
        for (int c = 0; c < 5; c++)
        {
            e.r[c] = new float[3];
            for (int j = 0; j < 3; j++)
            {
                int bi = Array.IndexOf(bones, e.z[c][j]);
                Vector3 a = e.z[c][j].position, b = e.z[c][j + 1].position;
                var dl = Enumerable.Range(0, V.Length).Where(i => BW[i].boneIndex0 == bi && BW[i].weight0 >= 0.5f).Select(i => Seg(Deri(i), a, b)).OrderBy(x => x).ToList();
                e.r[c][j] = Mathf.Clamp(dl.Count > 0 ? dl[(int)(dl.Count * 0.35f)] : 0.008f * o, 0.003f * o, 0.012f * o);
            }
        }
        int ei = Array.IndexOf(bones, e.el);
        Vector3 Kw = Kd(e), Nw = Yon(e, e.N);
        var h = Enumerable.Range(0, V.Length).Where(i => BW[i].boneIndex0 == ei && BW[i].weight0 >= 0.5f).Select(i => Vector3.Dot(Deri(i) - Kw, Nw)).OrderBy(x => x).ToList();
        e.avucYuzey = h.Count > 0 ? h[(int)(h.Count * 0.92f)] : 0.01f * o;
        e.sirtYuzey = h.Count > 0 ? h[(int)(h.Count * 0.08f)] : -0.01f * o;
    }

    public static Vector3 Kd(El e) => (e.z[1][0].position + e.z[4][0].position) * 0.5f;
    public static Vector3 Yon(El e, Vector3 v) => e.el.TransformDirection(v).normalized;
    // 8 cm'lik avuca göre ölçek (oyunda kollar ölçekli)
    public static float Olcek(El e) => (Kd(e) - e.el.position).magnitude / 0.08f;

    public static float Seg(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-12f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }
    public static float SegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        float best = float.MaxValue;
        for (int i = 0; i <= 8; i++)
        {
            best = Mathf.Min(best, Seg(Vector3.Lerp(p1, q1, i / 8f), p2, q2));
            best = Mathf.Min(best, Seg(Vector3.Lerp(p2, q2, i / 8f), p1, q1));
        }
        return best;
    }

    // dört parmak: bind dönüşü * bükme (bind'de parmağa ve avuç normaline dik eksen) * yan * burgu (ikisi de kemiğin kendi ekseninde)
    public static void Uygula(El e, Poz p)
    {
        for (int f = 0; f < 4; f++)
        {
            int c = f + 1;
            for (int j = 0; j < 3; j++)
            {
                Vector3 d = (e.bindKonum[c][j + 1] - e.bindKonum[c][j]).normalized;
                Quaternion Ri = Quaternion.Inverse(e.bindEl[c][j]);
                Vector3 kB = Vector3.Cross(d, e.N).normalized;
                float a = j == 0 ? p.bukme[f].x : j == 1 ? p.bukme[f].y : p.bukme[f].z;
                Quaternion q = e.bindYerel[c][j] * Quaternion.AngleAxis(a, Ri * kB);
                if (j == 0)
                {
                    Vector3 kY = Vector3.Cross(d, e.Lat).normalized;
                    q = q * Quaternion.AngleAxis(p.yan[f], Ri * kY) * Quaternion.AngleAxis(p.burgu[f], Ri * d);
                }
                e.z[c][j].localRotation = q;
            }
        }
        UygulaBas(e, p);
    }

    public static void UygulaBas(El e, Poz p)
    {
        Vector3 d0 = (e.bindKonum[0][1] - e.bindKonum[0][0]).normalized;
        Vector3 kA = Vector3.Cross(d0, e.Lat).normalized, kB = Vector3.Cross(d0, e.N).normalized;
        Quaternion D = Quaternion.AngleAxis(p.basKok.x, kA) * Quaternion.AngleAxis(p.basKok.y, kB) * Quaternion.AngleAxis(p.basKok.z, d0);
        Quaternion Rb = e.bindEl[0][0];
        e.z[0][0].localRotation = e.bindYerel[0][0] * Quaternion.Inverse(Rb) * D * Rb;
        for (int j = 1; j < 3; j++)
        {
            Vector3 d = (e.bindKonum[0][j + 1] - e.bindKonum[0][j]).normalized;
            Vector3 Np = (e.N - Vector3.Dot(e.N, d) * d).normalized;
            Vector3 Lp = e.Lat - Vector3.Dot(e.Lat, d) * d; Lp = (Lp - Vector3.Dot(Lp, Np) * Np).normalized;
            float fi = p.basYon * Mathf.Deg2Rad;
            Vector3 g = Mathf.Cos(fi) * Np + Mathf.Sin(fi) * Lp;
            Vector3 k = Vector3.Cross(d, g).normalized;
            e.z[0][j].localRotation = e.bindYerel[0][j] * Quaternion.AngleAxis(j == 1 ? p.bas2 : p.bas3, Quaternion.Inverse(e.bindEl[0][j]) * k);
        }
    }

    // gerçek yumrukta baş parmağın kök boğumu (MCP) en az bu kadar bükük, uç boğumu (IP) en çok bu kadar
    public static float BasMcpAlt = 15f, BasIpUst = 50f;

    // parmak ucunun avuç derisine uzaklığı (8 cm avuca göre mm; - avuca gömülü) ve elin sırtına payı (- sırttan dışarı çıkıyor)
    public static float UcAvuc(El e, int c) => (Vector3.Dot(e.z[c][3].position - Kd(e), Yon(e, e.N)) - e.avucYuzey - e.r[c][2]) / Olcek(e) * 1000f;
    public static float SirtPayi(El e, int c) => (Vector3.Dot(e.z[c][3].position - Kd(e), Yon(e, e.N)) - e.r[c][2] - e.sirtYuzey) / Olcek(e) * 1000f;

    // her parmakta orta ve uç boğum birlikte (oranı korunarak) ucu avuca "hedef" kadar yaklaştıracak kadar bükülür
    public static string ParmakOto(El e, Poz p, float hedef)
    {
        var s = new float[4];
        for (int f = 0; f < 4; f++)
        {
            Vector3 b0 = p.bukme[f];
            float lo = 0.2f, hi = 1.8f;
            for (int i = 0; i < 30; i++)
            {
                float m = (lo + hi) * 0.5f;
                p.bukme[f] = new Vector3(b0.x, b0.y * m, b0.z * m);
                Uygula(e, p);
                if (UcAvuc(e, f + 1) > hedef) lo = m; else hi = m;
            }
            s[f] = (lo + hi) * 0.5f;
            p.bukme[f] = new Vector3(b0.x, b0.y * s[f], b0.z * s[f]);
        }
        Uygula(e, p);
        return $"parmak oto (uc-avuc hedef {F1(hedef)} mm): carpan {string.Join("/", s.Select(x => x.ToString("F2", IC)))}, bukme {string.Join(" ", p.bukme.Select(b => $"{F1(b.x)}/{F1(b.y)}/{F1(b.z)}"))}";
    }

    // baş parmak hedefe: "on" yumruğun önünde işaret ve orta parmağın orta boğumları üstünde, "yan" işaretin baş parmak tarafında
    public static string OtoBas(El e, Poz p, string mod)
    {
        float o = Olcek(e);
        Vector3 P(int c, int j) => e.z[c][j].position;
        Vector3 Kw = Kd(e), Lw = Yon(e, e.Lat), Nw = Yon(e, e.N);
        Vector3 avuc = e.el.position + (Kw - e.el.position) * 0.5f;
        Vector3 Dis(Vector3 M, Vector3 a, Vector3 b) { Vector3 sd = (b - a).normalized, v = M - avuc; v -= Vector3.Dot(v, sd) * sd; return v.normalized; }
        float bos = 0.001f * o;
        Vector3 ucH, ipH;
        if (mod == "yan")
        {
            ucH = Vector3.Lerp(P(1, 0), P(1, 1), 0.95f) - Lw * (e.r[1][0] + e.r[0][2] + bos);
            ipH = Vector3.Lerp(P(1, 0), P(1, 1), 0.3f) - Lw * (e.r[1][0] + e.r[0][1] + bos) - Nw * 0.2f * e.r[1][0];
        }
        else
        {
            Vector3 Mi = Vector3.Lerp(P(1, 1), P(1, 2), 0.5f), Mm = Vector3.Lerp(P(2, 1), P(2, 2), 0.55f);
            ucH = Mm + Dis(Mm, P(2, 1), P(2, 2)) * (e.r[2][1] + e.r[0][2] + bos);
            ipH = Mi + Dis(Mi, P(1, 1), P(1, 2)) * (e.r[1][1] + e.r[0][1] + bos) - Lw * 0.5f * e.r[1][1];
        }
        float sg = 0.003f * o;
        float[] x = { p.basKok.x, p.basKok.y, p.basKok.z, p.basYon, p.bas2, p.bas3 };
        float enGir = 0f;
        float Maliyet(float[] q, bool olc = false)
        {
            p.basKok = new Vector3(q[0], q[1], q[2]); p.basYon = q[3]; p.bas2 = q[4]; p.bas3 = q[5];
            UygulaBas(e, p);
            float c = (P(0, 3) - ucH).sqrMagnitude / (sg * sg) + (P(0, 2) - ipH).sqrMagnitude / (sg * sg);
            float mn = 9f;
            for (int j = 0; j < 3; j++)
                for (int f = 1; f < 5; f++)
                    for (int k = 0; k < 3; k++)
                    {
                        float d = SegSeg(P(0, j), P(0, j + 1), P(f, k), P(f, k + 1)) - e.r[0][j] - e.r[f][k];
                        mn = Mathf.Min(mn, d);
                        if (d < bos) c += ((bos - d) / (0.001f * o)) * ((bos - d) / (0.001f * o));
                    }
            float Disari(float v, float a, float b) => v < a ? a - v : v > b ? v - b : 0f;
            c += Mathf.Pow(Disari(q[4], BasMcpAlt, 60f) / 3f, 2f) + Mathf.Pow(Disari(q[5], 0f, BasIpUst) / 3f, 2f);
            c += 0.0005f * q[2] * q[2] + 0.0002f * (q[0] * q[0] + q[1] * q[1]);
            if (olc) enGir = mn;
            return c;
        }
        float enM = Maliyet(x);
        foreach (float adim in new[] { 8f, 4f, 2f, 1f, 0.5f, 0.25f })
            for (int tur = 0; tur < 80; tur++)
            {
                bool iyi = false;
                for (int i = 0; i < x.Length; i++)
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var q = (float[])x.Clone(); q[i] += s * adim;
                        float m = Maliyet(q);
                        if (m < enM) { enM = m; x = q; iyi = true; }
                    }
                if (!iyi) break;
            }
        Maliyet(x, true);
        return $"bas oto {mod}: kok {F1(x[0])}/{F1(x[1])}/{F1(x[2])} yon {F1(x[3])} bukme {F1(x[4])}/{F1(x[5])}; uc hedefe {F1((P(0, 3) - ucH).magnitude / o * 1000f)} mm, IP hedefe {F1((P(0, 2) - ipH).magnitude / o * 1000f)} mm, parmaklara en yakin {F1(enGir / o * 1000f)} mm (8 cm avuca gore)";
    }

    // ölçüm: komşu parmak aralığı, baş parmak - parmaklar, uç - avuç (8 cm avuca göre mm), gerçek eklem açıları
    public static string Olc(El e)
    {
        float o = Olcek(e);
        Vector3 P(int c, int j) => e.z[c][j].position;
        Vector3 Kw = Kd(e), Fw = (Kw - e.el.position).normalized, Nw = Yon(e, e.N);
        var sb = new StringBuilder();
        var ar = new List<string>();
        for (int c = 1; c < 4; c++)
        {
            float mn = 9f;
            for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) mn = Mathf.Min(mn, SegSeg(P(c, a), P(c, a + 1), P(c + 1, b), P(c + 1, b + 1)) - e.r[c][a] - e.r[c + 1][b]);
            ar.Add(F1(mn / o * 1000f));
        }
        float bm = 9f; string bmAd = "-";
        for (int j = 0; j < 3; j++) for (int c = 1; c < 5; c++) for (int k = 0; k < 3; k++)
                {
                    float d = SegSeg(P(0, j), P(0, j + 1), P(c, k), P(c, k + 1)) - e.r[0][j] - e.r[c][k];
                    if (d < bm) { bm = d; bmAd = $"bas{j + 1}-{Zincirler[c]}{k + 1}"; }
                }
        var uc = Enumerable.Range(1, 4).Select(c => F1(UcAvuc(e, c)) + "(sirt " + F1(SirtPayi(e, c)) + ")");
        var aci = Enumerable.Range(1, 4).Select(c =>
        {
            Vector3 s0 = (P(c, 1) - P(c, 0)).normalized, s1 = (P(c, 2) - P(c, 1)).normalized, s2 = (P(c, 3) - P(c, 2)).normalized;
            return $"{Zincirler[c]} {F1(Vector3.Angle(Fw, s0))}/{F1(Vector3.Angle(s0, s1))}/{F1(Vector3.Angle(s1, s2))}";
        });
        Vector3 t0 = (P(0, 1) - P(0, 0)).normalized, t1 = (P(0, 2) - P(0, 1)).normalized, t2 = (P(0, 3) - P(0, 2)).normalized;
        sb.Append($"komsu aralik (isaret-orta, orta-yuzuk, yuzuk-serce) {string.Join(" / ", ar)} mm; bas-parmak en yakin {F1(bm / o * 1000f)} mm ({bmAd}); uc-avuc {string.Join(" / ", uc)} mm; ");
        sb.Append($"eklem acilari MCP/PIP/DIP {string.Join(", ", aci)}; bas kirilma {F1(Vector3.Angle(t0, t1))}/{F1(Vector3.Angle(t1, t2))}");
        return sb.ToString();
    }
}
