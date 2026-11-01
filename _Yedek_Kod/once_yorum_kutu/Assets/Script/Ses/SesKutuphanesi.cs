using UnityEngine;
using UnityEngine.Audio;

// Oyun genelindeki efekt seslerinin tek listesi (Assets/Resources/SesKutuphanesi.asset). Kodla calan sesler
// (bomba, isabet, jenerator, siren...) klipleri buradan alir - degistirmek icin asset'i Inspector'da ac.
// Bir alan bos birakilirsa o ses sessizce atlanir.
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
