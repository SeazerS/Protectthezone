using UnityEngine;
using UnityEngine.Audio;

// efekt seslerinin hepsi tek listede (Resources)
[CreateAssetMenu(fileName = "SesKutuphanesi", menuName = "Oyun/Ses Kutuphanesi")]
public class SesKutuphanesi : ScriptableObject
{
    [Header("Mixer (Ayarlar menusundeki ses kaydiricilari)")]
    public AudioMixerGroup efektGrubu;
    public AudioMixerGroup muzikGrubu;

    [Header("Silah isabeti")]
    public AudioClip[] isabetBeton;
    public AudioClip[] isabetMetal;
    public AudioClip[] isabetAhsap;
    public AudioClip[] isabetEt;
    [Tooltip("Sert yuzeyde ara sira calan sekme vizlamasi.")]
    public AudioClip[] sekme;

    [Header("Bomba")]
    public AudioClip[] bombaPatlamasi;
    [Tooltip("Pim cekilirken (oyuncunun kendi eli, 2B).")]
    public AudioClip bombaPim;
    [Tooltip("Kol savrulup bomba elden cikarken (2B).")]
    public AudioClip bombaFirlatma;
    [Tooltip("Atilan bomba yere / duvara carpip sekerken (3B).")]
    public AudioClip[] bombaSekme;

    [Header("Savunma noktasi")]
    public AudioClip[] jeneratorVurus;
    public AudioClip[] elektrikCarpmasi;
    [Tooltip("Savunma cubugu kritik seviyedeyken donguyle calan uyari.")]
    public AudioClip savunmaAlarmi;

    [Header("Dalga")]
    public AudioClip dalgaSireni;
    public AudioClip bossGeliyor;
    public AudioClip dalgaTemizlendi;

    [Header("Devrilen esyalar (CarpismaSesi)")]
    public AudioClip[] carpmaMetal;
    public AudioClip[] carpmaPlastik;
    public AudioClip[] carpmaAhsap;
    public AudioClip[] carpmaKarton;

    [Header("Vurus geri bildirimi (2B)")]
    public AudioClip vurusTik;
    public AudioClip vurusKafa;
    public AudioClip vurusOldurme;
    [Tooltip("Seri yeni basamaga cikinca (CIFTE, KATLIAM...) calan vurgu.")]
    public AudioClip seriBasamak;
    [Tooltip("Bomba yokken T'ye basinca: bos kese tokadi.")]
    public AudioClip bombaYok;
    [Tooltip("Pompali atisinin altina eklenen gumleme (2B).")]
    public AudioClip pompaliGumleme;

    [Header("Yanki protokolu (2B)")]
    [Tooltip("Yanki dalga basinda sahaya cikarken.")]
    public AudioClip yankiDogus;
    [Tooltip("Oyuncu yankinin dibine gelip rezonansa girince.")]
    public AudioClip yankiRezonans;
    [Tooltip("Kayit bitip yanki dagilirken (3B).")]
    public AudioClip yankiSonme;
    [Tooltip("Yanki bir zombiyi indirince (kisik blip).")]
    public AudioClip yankiOldurme;

    [Header("Arayuz (oyun sahnelerinde: bitis karti dugmeleri)")]
    public AudioClip uiUzerine;
    public AudioClip uiOnay;

    [Header("Parcalanma (3B)")]
    [Tooltip("Kol / bacak kopunca: islak yirtilma + kemik citirtisi.")]
    public AudioClip[] uzuvKopma;
    [Tooltip("Kafa patlayinca.")]
    public AudioClip kafaPatlama;
    [Tooltip("Kopan parca yere dusunce.")]
    public AudioClip[] etDusme;

    [Tooltip("Magnum atisinin altina eklenen gumleme (2B).")]
    public AudioClip magnumGumleme;

    [Header("Silah mekanigi (2B)")]
    public AudioClip magnumHoroz;
    public AudioClip surguAc;
    public AudioClip surguKapa;

    [Header("Balta (2B, ete isabet 3B de)")]
    public AudioClip[] baltaSavur;
    public AudioClip baltaAgirSavur;
    public AudioClip[] baltaEt;
    [Tooltip("Agir darbede ve kafaya isabette ete ek kemik citirtisi.")]
    public AudioClip baltaKemik;
    [Tooltip("Duvara / sert yuzeye carpinca.")]
    public AudioClip[] baltaDuvar;
    [Tooltip("Balta ele alinirken.")]
    public AudioClip baltaCek;

    [Header("Kutu alma (2B, oncelikli kanal)")]
    [Tooltip("Mermi kutusu alininca: metal kapak + yukselen cin.")]
    public AudioClip kutuMermiAl;
    [Tooltip("Onarim kiti alininca: fermuar + iki nota.")]
    public AudioClip kutuKitAl;
    [Tooltip("Bomba kutusu alininca: agir kapak + pes cin.")]
    public AudioClip kutuBombaAl;
    [Tooltip("Kutu alinamadi (dolu): tok cift vurus + inen ton.")]
    public AudioClip kutuDolu;
    [Tooltip("Jeneratorun yanina gelince destek acilirken: elektrik dolumu.")]
    public AudioClip jeneratorDestek;

    [Header("Oyuncu")]
    public AudioClip[] adimlar;
    public AudioClip inis;
    public AudioClip fenerAc;
    public AudioClip fenerKapa;

    static SesKutuphanesi ornek;

    public static SesKutuphanesi Al()
    {
        if (ornek == null) ornek = Resources.Load<SesKutuphanesi>("SesKutuphanesi");
        return ornek;
    }

    public static AudioClip Rastgele(AudioClip[] klipler)
    {
        if (klipler == null || klipler.Length == 0) return null;
        return klipler[Random.Range(0, klipler.Length)];
    }
}
