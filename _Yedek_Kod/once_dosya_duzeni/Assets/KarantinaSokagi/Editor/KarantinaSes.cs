using System.Linq;
using UnityEditor;
using UnityEngine;

// Karantina Sokagi ses kurulumu: ortam yataklari ve uzak olaylar (OrtamSesleri), varil atesleri, lamba vizirtilari,
// karanlik odalarin ici, kontrol noktasi telsizi. Klipler Assets/KarantinaSokagi/Ses (Python ile uretildi, OKU.txt).
public static partial class KarantinaSahne
{
    static void SesleriKur()
    {
        var kok = new GameObject("KarantinaSokagi_Sesler");
        var ortam = kok.AddComponent<OrtamSesleri>();
        ortam.gunduzRuzgar = YatakSesi(kok, "Ruzgar_Gunduz", SahneSesi("ruzgar_gunduz"));
        ortam.geceRuzgar = YatakSesi(kok, "Ruzgar_Gece", SahneSesi("ruzgar_gece"));
        ortam.geceBocekleri = YatakSesi(kok, "Gece_Bocekleri", SahneSesi("gece_bocekleri"));

        // kontrol noktasindaki telsiz: askeri sandigin ustu
        var telsiz = new GameObject("Telsiz_Hoparlor").transform;
        telsiz.SetParent(kok.transform, false);
        telsiz.position = new Vector3(-1.3f, 1.05f, -52.6f);

        ortam.olaylar = new[]
        {
            Olay("Gok gurultusu", SahneSesleri("uzak_gok_gurultusu_"), 45f, 110f, 0.8f, 0.3f, 70f, 130f),
            Olay("Uzak siren", SahneSesleri("uzak_siren_"), 50f, 130f, 0.5f, 0.6f, 70f, 140f),
            Olay("Zombi inlemesi", SahneSesleri("uzak_inleme_"), 12f, 32f, 0.6f, 0.65f, 45f, 90f, kuzeyden: true),
            Olay("Metal gicirtisi", SahneSesleri("metal_gicirti_"), 25f, 70f, 0.45f, 0.5f, 15f, 35f),
            Olay("Uzak silah", SahneSesleri("uzak_silah_"), 60f, 150f, 0.5f, 0.55f, 100f, 200f),
            Olay("Helikopter", SahneSesleri("uzak_helikopter"), 140f, 260f, 0.6f, 0.4f, 90f, 160f),
            Olay("Telsiz", SahneSesleri("telsiz_"), 16f, 40f, 0.55f, 0.5f, 0f, 0f, sabit: new[] { telsiz }),
        };
        foreach (var o in ortam.olaylar)
            if (o.klipler.Length == 0) L("UYARI: ses olayi '" + o.ad + "' icin klip yok");

        // varil atesleri: citirti
        int ates = 0;
        foreach (var ai in Object.FindObjectsOfType<AtesIsigi>())
        {
            DonguSesi(ai.gameObject, SahneSesi("ates_citirti"), 0.7f, 1.2f, 16f, R(0.92f, 1.08f));
            ates++;
        }
        // lambalar: vizilti (yanikken), titreklerde cizirti. Projektorler biraz daha kalin ugulder.
        int lamba = 0;
        var cizirtilar = SahneSesleri("lamba_cizirti_");
        foreach (var sl in Object.FindObjectsOfType<SokakLambasi>())
        {
            if (sl.isiklar == null || sl.isiklar.Length == 0 || sl.isiklar[0] == null) continue;
            bool projektor = sl.isiklar[0].type == LightType.Spot;
            var k = DonguSesi(sl.isiklar[0].gameObject, SahneSesi("lamba_vizilti"), projektor ? 0.35f : 0.25f, 0.8f, projektor ? 12f : 7f, projektor ? 0.8f : 1f);
            if (k != null)
            {
                k.playOnAwake = false;   // SokakLambasi yanikken calar
                sl.vizilti = k;
            }
            if (sl.titrek) sl.cizirtilar = cizirtilar;
            EditorUtility.SetDirty(sl);
            lamba++;
        }
        // karanlik odalar: damla + yanki (garajlar daha belirgin)
        foreach (var o in acikOdalar)
        {
            var g = new GameObject("OdaSesi_" + o.bina.Split('_')[0]);
            g.transform.SetParent(kok.transform, false);
            g.transform.position = o.dogma + Vector3.up * 1.2f;
            bool garaj = o.bina.StartsWith("B22") || o.bina.StartsWith("B24");
            DonguSesi(g, SahneSesi("garaj_ortam"), garaj ? 0.75f : 0.45f, 1.5f, garaj ? 18f : 12f, R(0.9f, 1.1f));
        }
        L($"Ses: 3 ortam yatagi, {ortam.olaylar.Length} uzak olay turu, {ates} ates, {lamba} lamba, {acikOdalar.Count} oda");
    }

    static AudioSource YatakSesi(GameObject kok, string ad, AudioClip klip)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(kok.transform, false);
        var k = g.AddComponent<AudioSource>();
        k.clip = klip;
        k.loop = true;
        k.playOnAwake = true;
        k.volume = 0f;          // OrtamSesleri gece/gunduze gore acar
        k.spatialBlend = 0f;
        k.outputAudioMixerGroup = OyunBakimKurulumu.MixerGrubu("SFX");
        if (klip == null) L("UYARI: ortam yatagi klibi yok: " + ad);
        return k;
    }

    static OrtamSesleri.UzakOlay Olay(string ad, AudioClip[] klipler, float min, float max, float ses, float gece, float uzMin, float uzMax,
                                      bool kuzeyden = false, Transform[] sabit = null)
    {
        return new OrtamSesleri.UzakOlay
        {
            ad = ad, klipler = klipler, minAralik = min, maxAralik = max, ses = ses, geceTercihi = gece,
            minMesafe = uzMin, maxMesafe = uzMax, kuzeyden = kuzeyden, sabitNoktalar = sabit ?? new Transform[0],
        };
    }
}
