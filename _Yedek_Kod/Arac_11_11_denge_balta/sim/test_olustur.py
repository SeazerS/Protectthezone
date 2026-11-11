"""kopyadaki BaltaTest.cs'ten BaltaDengeTest.cs uretir: her zorlukta sıradan zombiye ve iri hedefe (dev) balta hasari olcer."""
import io, re

KOPYA = r"C:\Users\saban\AppData\Local\Temp\claude\c--Users-saban-Yen-Oyun-Protectthezone-Protectthezone\d92e48d1-b128-4332-9bc4-4b87a31b1eea\scratchpad\proje_kopya\Assets\Editor"
t = io.open(KOPYA + r"\BaltaTest.cs", encoding='utf-8-sig').read()


def degistir(eski, yeni):
    global t
    assert t.count(eski) == 1, (eski[:70], t.count(eski))
    t = t.replace(eski, yeni)


degistir("public static class BaltaTest", "public static class BaltaDengeTest")
degistir("""        Sonra(5, () => Darbe(false, "sagdan", sonrakiniIste: true));
        Sonra(0, () => Darbe(false, "soldan", baslat: false));
        Sonra(10, () => Darbe(true, "ustten"));
        if (sadeceGoruntu) return;
        Sonra(20, IsabetTesti);""", """        Sonra(5, DengeTesti);""")
degistir("SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) => { vurulduSayisi++;",
         "SilahTemel.Vuruldu += (s, d, kafa, oldu, bag, mes, has) => { sonHasar = has; sonKafa = kafa; vurulduSayisi++;")
degistir("    static bool sadeceGoruntu;", "    static bool sadeceGoruntu;\n    static float sonHasar; static bool sonKafa;")

yeni = r'''
    // ---------------- denge ----------------
    // kolay / orta / zor: hafif savurus govdeye (pay 1.0) -> hasar = 34 x zorluk carpani; iri hedefte (dev) x0.6
    static GameObject IriKalip() => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
        .First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null && p.GetComponent<Dusman>().bombaHasari > 0f);

    static void DengeTesti()
    {
        var seviyeler = new[] { (Zorluk.Seviye.Kolay, 1.25f), (Zorluk.Seviye.Orta, 1.0f), (Zorluk.Seviye.Zor, 0.85f) };
        foreach (var (sv, beklenen) in seviyeler)
        {
            var s = sv; var b = beklenen;
            // siradan zombi: govde
            Sonra(10, () =>
            {
                Zorluk.Secili = s;
                Kontrol(Mathf.Approximately(Zorluk.Simdiki.balta, b), $"{s}: Zorluk.balta {Zorluk.Simdiki.balta} (beklenen {b})");
                Temizle(); AcikYoneDon();
                z1 = ZombiKoy("Zombie", 1.6f, 0f);
            });
            Sonra(8, () =>
            {
                Durdur(z1); can1 = z1.heal; BasaBak(z1, 1.0f);
                sonHasar = -1f; sonKafa = false; vurulduSayisi = 0;
                Darbe(false, "sagdan");
            });
            Sonra(3, () =>
            {
                float tam = 34f * b;
                Kontrol(vurulduSayisi >= 1 && !sonKafa, $"{s}: hafif savurus govdeye isabet (kafa={sonKafa}, {vurulduSayisi} isabet)");
                Kontrol(Mathf.Abs(sonHasar - tam) < 0.6f, $"{s}: hafif govde hasari {sonHasar:F1} (beklenen {tam:F1}); can {can1:F0} -> {z1.heal:F0}");
            });
            // iri hedef: dev
            Sonra(15, () =>
            {
                Temizle(); AcikYoneDon();
                Vector3 nokta = cam.transform.position + Ileri() * 1.9f; nokta.y = fpc.transform.position.y;
                if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 2f, NavMesh.AllAreas)) nokta = h.position;
                Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
                var dev = Object.Instantiate(IriKalip(), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
                dev.DusmanBelirtec(gm.EnemyAttackPoint[0]);
                z2 = dev;
            });
            Sonra(8, () =>
            {
                Durdur(z2); can1 = z2.heal; BasaBak(z2, 1.0f);
                sonHasar = -1f; sonKafa = false; vurulduSayisi = 0;
                L($"{s}: iri hedef {z2.name} can {can1:F0} bombaHasari {z2.bombaHasari}");
                Darbe(false, "sagdan");
            });
            Sonra(3, () =>
            {
                float tam = 34f * b * 0.6f;
                Kontrol(vurulduSayisi >= 1, $"{s}: dev'e isabet ({vurulduSayisi}) kafa={sonKafa}");
                float beklenenSon = sonKafa ? tam * 1.6f : tam;
                Kontrol(Mathf.Abs(sonHasar - beklenenSon) < 0.6f, $"{s}: dev'e hafif hasar {sonHasar:F1} (beklenen {beklenenSon:F1}); can {can1:F0} -> {z2.heal:F0}");
            });
        }
        // agir darbe: orta, siradan zombi govde 110
        Sonra(10, () =>
        {
            Zorluk.Secili = Zorluk.Seviye.Orta;
            Temizle(); AcikYoneDon();
            z1 = ZombiKoy("Zombie", 1.6f, 0f);
        });
        Sonra(8, () =>
        {
            Durdur(z1); can1 = z1.heal; BasaBak(z1, 1.0f);
            sonHasar = -1f; sonKafa = false; vurulduSayisi = 0;
            Darbe(true, "ustten");
        });
        Sonra(3, () =>
        {
            float beklenenA = sonKafa ? 220f : 110f;
            Kontrol(vurulduSayisi >= 1 && Mathf.Abs(sonHasar - beklenenA) < 0.6f, $"ORTA: agir darbe hasari {sonHasar:F1} (beklenen {beklenenA:F1}, kafa={sonKafa}); can {can1:F0} -> {z1.heal:F0}");
        });
    }
}
'''
# son kapanis suslu parantezi sil, yeni blogu ekle
son = t.rstrip()
assert son.endswith("}")
t = son[:-1].rstrip() + "\n" + yeni
io.open(KOPYA + r"\BaltaDengeTest.cs", 'w', encoding='utf-8').write(t)
print("yazildi", len(t))
