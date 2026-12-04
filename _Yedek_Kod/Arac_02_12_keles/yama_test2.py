# -*- coding: utf-8 -*-
# yama_test.py 2. tur: siyirma yeri ayni noktadan sokak boyunca 66-80 derece gelis acili cephe; kovan "yerde" asagi isinla; ses kaynagi sirasi; kovan malzemesi
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "yama_test.py")
s = io.open(p, encoding="utf-8").read()
def degis(a, b):
    global s
    assert s.count(a) == 1, a[:70]
    s = s.replace(a, b)
bas = s.index("    // aynı cepheye ~74 derece sıyırarak bakan yer")
son = s.index("    // her kare: tetik basılıysa")
s = s[:bas] + r"""    // aynı yerden sokak boyunca bakınca yan cepheye 66-80 derece sıyırarak gelen nokta (6-18 m)
    static bool SiyirmaYeri()
    {
        Vector3 goz = cam.transform.position;
        float enIyi = float.MaxValue; Vector3 nokta = Vector3.zero; float aci0 = 0f;
        for (int i = 0; i < 180; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 2f, 0f) * Quaternion.Euler(-4f, 0f, 0f) * Vector3.forward;
            if (!Physics.Raycast(goz, d, out RaycastHit h, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (h.distance < 6f || h.distance > 18f || Mathf.Abs(h.normal.y) > 0.25f) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            var y = h.collider.GetComponentInParent<YuzeySesi>();
            if (y != null && y.tur != YuzeySesi.Tur.Beton && y.tur != YuzeySesi.Tur.Metal) continue;
            float aci = Vector3.Angle(-d, h.normal);
            if (aci < 66f || aci > 80f) continue;
            float puan = Mathf.Abs(aci - 74f) + Mathf.Abs(h.distance - 10f) * 0.5f;
            if (puan < enIyi) { enIyi = puan; nokta = h.point; aci0 = aci; }
        }
        if (enIyi == float.MaxValue) return false;
        siyirmaNokta = nokta;
        BakNokta(() => siyirmaNokta);
        L($"siyirma noktasi {nokta}, gelis acisi {aci0:F0} derece, {Vector3.Distance(goz, nokta):F1} m");
        return true;
    }
    static Vector3 siyirmaNokta;

""" + s[son:]
degis("""                if (k.transform.position.y < yer + 0.25f && (rb == null || rb.velocity.magnitude < 0.6f)) kovanYerde++;""",
      """                if ((rb == null || rb.velocity.magnitude < 0.25f) && Physics.Raycast(k.transform.position + Vector3.up * 0.05f, Vector3.down, out RaycastHit zh, 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore)) kovanYerde++;""")
degis("""        L($"atis sesi: {""", """        foreach (var r in k0 != null ? k0.GetComponentsInChildren<Renderer>(true) : new Renderer[0]) L($"kovan malzeme: {string.Join(", ", r.sharedMaterials.Where(m => m != null).Select(m => m.name))}");
        L($"atis sesi: {""")
degis("""        Kosulla(0, () => !tetik, () => L($"dik bitti: sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")}"));""",
      """        Kosulla(0, () => !tetik, () =>
        {
            L($"dik bitti: sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")}");
            var ks = ak.GetComponentsInChildren<AudioSource>(true).Where(a => a.name.StartsWith("KelesAtis")).ToList();
            L($"atis kaynaklari: {ks.Count} (klip atanmis {ks.Count(a => a.clip != null)}), katman {ak.GetComponentsInChildren<AudioSource>(true).Count(a => a.name.StartsWith("KelesKatman"))}, yanki kaynagi {ak.GetComponentsInChildren<AudioSource>(true).Count(a => a.name == "KelesYanki")}");
        });
        Sonra(40, () => L($"dik + 1.3 sn: yerde kovan {olcum.Last().Split('\t')[11]}, aktif {olcum.Last().Split('\t')[10]}"));""")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("yama_test2 tamam")
