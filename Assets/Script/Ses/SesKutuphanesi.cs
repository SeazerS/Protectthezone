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
    [Tooltip("Sert yuzeye siyirarak gelen mermi seker (aciya bagli, Sekme.cs). 02.12: sentez 'piuv' yerine kayittan tik + genis bant vizilti.")]
    public AudioClip[] sekme;

    [Header("Keles hissi (02.12)")]
    [Tooltip("Her atista surgu / kurma kolu metal cati (2B, atisin ~17 dB altinda).")]
    public AudioClip[] kelesMekanik;
    [Tooltip("Her atista atisin alt bandi: goguse tok vurus (2B).")]
    public AudioClip kelesGovde;
    [Tooltip("Seri bitince sokaktan donen yanki (2B, seri uzadikca yuksek).")]
    public AudioClip[] kelesKuyruk;
    [Tooltip("Bos kovan zemine dusup sekerken (3B).")]
    public AudioClip[] kovanDusme;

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
    [Tooltip("Inceleme (F): iki parmak agzin kenarinda, balta parmaklarin uzerinden cekilirken ince celik suzulmesi (24.11 aksam).")]
    public AudioClip baltaSuzme;
    [Tooltip("Inceleme (F): eldiven sap sargisinda kisa hisirti (kavrama / gevseme / acilma) (12.12).")]
    public AudioClip[] baltaEldiven;
    [Tooltip("Inceleme (F): havadaki balta avuca oturunca kisa tok vurus (12.12).")]
    public AudioClip[] baltaOturma;
    [Tooltip("Inceleme (F): magnum tetik korkulugu etrafinda 2 tur doner (iki hava savrulusu, sonda kabza avuca oturur) (26.11).")]
    public AudioClip magnumCevir;

    [Header("Kutu alma (2B, oncelikli kanal)")]
    // 23.11: melodili cinlar gitti (oyuna uymuyordu); gercek sarjor / kovan / surgu kayitlarindan elle tutulur sesler (Arac_23_11_efekt_ses)
    [Tooltip("Mermi kutusu alininca: sarjor klanki + kovan sikirtisi.")]
    public AudioClip kutuMermiAl;
    [Tooltip("Onarim kiti alininca: canta hisirtisi + alet takirtisi + toka.")]
    public AudioClip kutuKitAl;
    [Tooltip("Bomba kutusu alininca: agir metal govde + pim halkasi cingirtisi.")]
    public AudioClip kutuBombaAl;
    [Tooltip("Kutu alinamadi (dolu): tok cift vurus.")]
    public AudioClip kutuDolu;
    [Tooltip("Jeneratorun yanina gelince destek acilirken: kontaktor klanki + trafo ugultusu.")]
    public AudioClip jeneratorDestek;

    [Header("Silah degistirme + hata (2B)")]
    // 23.11 aksam: eski tek "klak" sentezi ve "error input" mp3'u oyuna uymuyordu; kayittan: inerken kayis / toka, kalkarken silaha ozgu kurma (Arac_23_11_ses2)
    [Tooltip("Silah inerken: kayis / kumas hisirtisi + toka.")]
    public AudioClip silahIndir;
    [Tooltip("Keles kalkarken: kurma kolu cekilir, birakilir.")]
    public AudioClip silahKaldirKeles;
    [Tooltip("Pompali kalkarken: pompa geri / ileri.")]
    public AudioClip silahKaldirPompali;
    [Tooltip("Magnum kalkarken: tambur kapanir + horoz.")]
    public AudioClip silahKaldirMagnum;
    [Tooltip("Sniper kalkarken: surgu kaldir + kilitle.")]
    public AudioClip silahKaldirSniper;
    [Tooltip("Olmaz / yapilamaz (kilitli kart, kit yok, kirik balta, bomba yok): bos tetik tiki.")]
    public AudioClip hataSesi;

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

    // 25.11: seslerin çoğunda "önceden yükle" kapalı: ilk atış / ilk patlama sesi çalarken açılıyor, o karede kısa takılma yapıyordu.
    // Oyun sahnesi açılınca (giriş sürerken) sahnenin bildiği kısa sesler karede dörder belleğe alınır (~20 MB). GameManager.Start başlatır
    public static System.Collections.IEnumerator Isit()
    {
        Al();
        int n = 0;
        foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>())
        {
            if (c == null || c.loadType == AudioClipLoadType.Streaming || c.loadState != AudioDataLoadState.Unloaded || c.length > 20f) continue;
            c.LoadAudioData();
            if (++n % 4 == 0) yield return null;
        }
    }

    public static AudioClip Rastgele(AudioClip[] klipler)
    {
        if (klipler == null || klipler.Length == 0) return null;
        return klipler[Random.Range(0, klipler.Length)];
    }
}
