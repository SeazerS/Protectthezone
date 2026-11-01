"""Yorumsuz dosyalara kisa notlari ekler. Kullanim: python notlar.py <Assets_klasoru>"""
import os, sys

A = sys.argv[1]

N = [
    # ---------------- Script
    ("Script/AnaMenu.cs", "public class AnaMenu", "ana menü: oyna -> harita seç -> yükleme ekranı"),
    ("Script/AnaMenu.cs", "public void HaritaSec(", "haritaya girerken oturumu sıfırla, 1. dalgadan başlasın"),
    ("Script/BombaAtici.cs", "public class BombaAtici", "T ile bomba: basılı tutunca nişan çizgisi çıkıyor, bırakınca atıyor"),
    ("Script/BombaAtici.cs", "void YorungeCiz()", "bombanın gideceği yol, fizikteki hesapla aynı; ilk çarptığı yerde duruyor"),
    ("Script/BombaAtici.cs", "public void PatlamaSarsintisi(", "yakındaki patlamada kamera sarsılsın"),
    ("Script/BossZombi.cs", "public class BossZombi", "boss: can barı, giriş animasyonu, duyurular"),
    ("Script/BossZombi.cs", "IEnumerator Giris()", "giriş animasyonu bitene kadar yerinde bekliyor"),
    ("Script/BossZombi.cs", "void Sars(float azamiGuc", "oyuncu ne kadar yakınsa o kadar sarsılır"),
    ("Script/CiglikliKosucu.cs", "public class CiglikliKosucu", "canı düşünce çığlık atıp koşmaya başlayan zombi"),
    ("Script/CiglikliKosucu.cs", "public void CiglikBitti()", "çığlık animasyonunun sonundaki event"),
    ("Script/DogmaNoktasi.cs", "public class DogmaNoktasi", "büyük zombi alçak kapıdan çıkmasın diye boy sınırı"),
    ("Script/Dusman.cs", "public class Dusman", "zombi: hedefe yürü, varınca savunmaya vur"),
    ("Script/Dusman.cs", "if (dusman.speed < 0.1f)", "bazen hız 0'a düşüp zombi olduğu yerde kalıyordu"),
    ("Script/Dusman.cs", "Vector3 VarisNoktasi()", "hedefi tetikleyici kutunun içine kırp, yoksa önünde takılıp kalıyor"),
    ("Script/Dusman.cs", "public void ZorlukAyarla(", "dalganın can / hız / hasar çarpanları"),
    ("Script/Dusman.cs", "IEnumerator Hedefte()", "savunmaya varınca vurmaya başla"),
    ("Script/Dusman.cs", "public void SaldiriVurusu()", "vuruş animasyonundaki event"),
    ("Script/DusmanYuzeyi.cs", "public class DusmanYuzeyi", "mermi zombinin kapsülüne değil görünen gövdesine gelsin diye"),
    ("Script/DusmanYuzeyi.cs", "static void Guncelle(Parca p)", "karede bir kez hesapla, pompalıda 6 kere yapmasın"),
    ("Script/DusmeKorumasi.cs", "public class DusmeKorumasi", "haritadan düşen oyuncuyu son sağlam yere geri koy"),
    ("Script/EfektHavuzu.cs", "public static class EfektHavuzu", "kan ve iz efektleri havuzdan, sürekli Instantiate/Destroy olmasın"),
    ("Script/ElFeneri.cs", "public class ElFeneri", "F ile el feneri"),
    ("Script/GameManager.cs", "public static GameManager Instance", "her yerden kolay ulaşmak için"),
    ("Script/GameManager.cs", "void WeaponsChanged(int num)", "silahlar kapatılmıyor sadece gizleniyor, reload yarıda kalmasın"),
    ("Script/GameManager.cs", "public void MermiKutusuIcerigi(", "mermisi azalan silahın kutusu daha sık çıksın"),
    ("Script/GameManager.cs", "public bool SaglikKitiKullan()", "Y: can kiti"),
    ("Script/GameManager.cs", "void LoadStage(int index", "dalga yükleme; dalga geçişinde can tam dolmuyor"),
    ("Script/GameManager.cs", "if (dalgaGecisi)", "can %50'nin altındaysa +%20, değilse +%10"),
    ("Script/GameManager.cs", "void DogumSirasiniKur(", "zombileri karıştır, güçlüler dalganın başında gelmesin"),
    ("Script/GameManager.cs", "IEnumerator EnemySpawnTime()", "zombi doğurma döngüsü, boss en sonda geliyor"),
    ("Script/GameManager.cs", "int UygunDogmaNoktasi(", "dev zombi alçak kapılardan çıkmasın"),
    ("Script/GameManager.cs", "void DusmanOlustur(", "gece doğan zombi biraz daha güçlü, bossa uygulanmıyor"),
    ("Script/GameManager.cs", "void BitisIstatistiginiYaz(", "oyun sonu panelinde gerçek öldürme sayısı ve süre"),
    ("Script/GameManager.cs", "void ResetPlayerResources()", "başlangıç mermi / kit / bomba"),
    ("Script/GameManager.cs", "UnityEditor.EditorApplication.isPlaying = false;", "editörde Quit çalışmıyor, play'den çık"),
    ("Script/GameManager.cs", "public static void YeniOyunHazirla()", "menüden yeni oyun: 1. dalgadan başla"),
    ("Script/GameManager.cs", "void PauseGame()", "durdurunca sesler de dursun"),
    ("Script/GeceGunduzSistemi.cs", "public class GeceGunduzSistemi", "gece-gündüz: tek ışık hem güneş hem ay, her şey güneşin yüksekliğinden"),
    ("Script/GeceGunduzSistemi.cs", "public float GeceAgirligi", "0 gündüz, 1 gece"),
    ("Script/GeriBildirimHUD.cs", "public class GeriBildirimHUD", "hitmarker, hasar flaşı, ortadaki duyuru yazısı; sahnede elle kurmaya gerek yok"),
    ("Script/GeriBildirimHUD.cs", "void BossBariKur(", "boss can barı en üstte"),
    ("Script/Granate.cs", "public class Granate", "atılan bomba"),
    ("Script/Granate.cs", "public void Firlat(", "BombaAtici elden bırakırken çağırıyor"),
    ("Script/Granate.cs", "if (enemy.bombaHasari > 0f)", "boss ve dev tek bombada ölmüyor, hasar alıyor"),
    ("Script/GranatePoint.cs", "IEnumerator SpawnAfterDelay()", "yeni bomba kutusu diğer kutulardan ve oyuncudan uzak bir yere"),
    ("Script/Health.cs", "IEnumerator SpawnAfterDelay()", "yeni kit kutusu diğer kutulardan ve oyuncudan uzak bir yere"),
    ("Script/HavuzluEfekt.cs", "public class HavuzluEfekt", "süresi dolunca havuza geri dön"),
    ("Script/Kaynaklar.cs", "public static class Kaynaklar", "mermi / kit / bomba kayıt anahtarları tek yerde"),
    ("Script/KutuNoktaSecici.cs", "public class KutuNoktaSecici", "kutunun çıkacağı nokta: diğer kutulardan uzak, oyuncudan en az 8 m, uzun süredir boş olan"),
    ("Script/KutuNoktaSecici.cs", "float puan =", "uzaklık + bekleme süresi + biraz rastgelelik"),
    ("Script/KutuNoktaSecici.cs", "float simdi, Vector3? oyuncu", "test için zaman ve oyuncu dışarıdan verilebiliyor"),
    ("Script/MenuDugmeSesi.cs", "public class MenuDugmeSesi", "menü düğmesi sesi, üzerine gelince parlıyor"),
    ("Script/MermiPoint.cs", "void SpawnOneBox()", "boş noktalardan en uygununu seç"),
    ("Script/PickupYonlendirici.cs", "public class PickupYonlendirici", "hızlı koşunca kutuyu kaçırıyordu, gövdeyi tarayarak alıyoruz"),
    ("Script/SarkacKemikler.cs", "public class SarkacKemikler", "zincir, peştamal gibi sallanan parçalar"),
    ("Script/SavunmaBariRenk.cs", "public class SavunmaBariRenk", "savunma çubuğunun rengi ve yüzde yazısı"),
    ("Script/SavunmaGorselleri.cs", "public class SavunmaGorselleri", "savunma işaretlerinin görselleri (Resources)"),
    ("Script/SavunmaIsaretleri.cs", "public class SavunmaIsaretleri", "savunma noktalarının ekran işaretleri, ekran dışındaysa kenarda ok"),
    ("Script/SavunmaNoktasi.cs", "public class SavunmaNoktasi", "zombilerin vurduğu jeneratör / elektrik kutusu"),
    ("Script/SavunmaNoktasi.cs", "bool arizali = ", "can azalınca arıza: kıvılcım ve motor teklemesi"),
    ("Script/SettingsManager.cs", "void ApplyMaster(", "sürüklerken hemen uygula, Kaydet'e basınca kalıcı olsun"),
    ("Script/SettingsManager.cs", "public void RevertToSaved()", "Kapat'a basınca kaydedilmemiş ayarları geri al"),
    ("Script/StageData.cs", "public class StageData", "bir dalganın ayarları, DengeKurulum'dan yazılıyor"),
    ("Script/ZeminOturtma.cs", "public class ZeminOturtma", "zombilerin ayakları yere gömülüyordu, iskeleti zemine oturtuyor"),
    # Script/Harita
    ("Script/Harita/AtesIsigi.cs", "public class AtesIsigi", "varil ateşinin titreyen ışığı"),
    ("Script/Harita/GeceAtmosferi.cs", "public class GeceAtmosferi", "gece efektleri, gece ağırlığına göre"),
    ("Script/Harita/GokyuzuGunesi.cs", "public class GokyuzuGunesi", "gökteki güneş diski ışığın yönünü takip etsin"),
    ("Script/Harita/OrtamIsigiUyumu.cs", "public class OrtamIsigiUyumu", "ortam ışığını gök / zemin geçişine çeviriyor"),
    ("Script/Harita/OrtamSesleri.cs", "public class OrtamSesleri", "rüzgar, böcek ve uzaktan gelen rastgele sesler"),
    ("Script/Harita/SokakLambasi.cs", "public class SokakLambasi", "gece yanan lambalar"),
    # Script/Ses
    ("Script/Ses/OyuncuAdimSesi.cs", "public class OyuncuAdimSesi", "ayak sesleri, koşunca aralık değişiyor"),
    ("Script/Ses/SesCalar.cs", "public static class SesCalar", "kısa sesler için AudioSource havuzu"),
    ("Script/Ses/SesKutuphanesi.cs", "public class SesKutuphanesi", "efekt seslerinin hepsi tek listede (Resources)"),
    ("Script/Ses/YuzeySesi.cs", "public class YuzeySesi", "yüzeye göre isabet ve çarpma sesi"),
    # Script/Silahlar
    ("Script/Silahlar/Ak47.cs", "public class Ak47", "keleşe özel: seri atış deseni, sekme, kovanlar"),
    ("Script/Silahlar/Ak47.cs", "protected override Vector2 TepmeYonu(", "uzun seride namlu bir yöne kaçıyor"),
    ("Script/Silahlar/BombaKollari.cs", "public class BombaKollari", "bomba atarken görünen kollar, animator yok, IK ile"),
    ("Script/Silahlar/BombaKollari.cs", "void KolCoz(Kol k", "iki kemikli IK: omuz sabit, el hedefe"),
    ("Script/Silahlar/GeriTepme.cs", "public class GeriTepme", "her silahın tepme ayarları"),
    ("Script/Silahlar/KameraTepmesi.cs", "public class KameraTepmesi", "atışta kamera kalkışı ve sarsma"),
    ("Script/Silahlar/KursunIzi.cs", "public static class KursunIzi", "duvarda kalan kurşun izleri"),
    ("Script/Silahlar/Magnum.cs", "public class Magnum", "magnuma özel kısımlar"),
    ("Script/Silahlar/NamluEfekti.cs", "public class NamluEfekti", "namlu alevi + ışık"),
    ("Script/Silahlar/Pompalı.cs", "public class Pompalı", "pompalıya özel: saçmalar ve ekran sarsıntısı"),
    ("Script/Silahlar/SilahEfektleri.cs", "public static class SilahEfektleri", "iz mermisi ve isabet efektleri"),
    ("Script/Silahlar/SilahTemel.cs", "public abstract class SilahTemel", "dört silahın ortak kodu"),
    ("Script/Silahlar/SilahTemel.cs", "void SilahColliderleriniKapat()", "silah collider'ları oyuncuyu itiyordu"),
    ("Script/Silahlar/SilahTemel.cs", "public void KutuTemasi(", "kutu alma, PickupYonlendirici buraya yönlendiriyor"),
    ("Script/Silahlar/SilahTemel.cs", "protected bool SarjorDegisiyor", "magnumda sonsuz şarjör hatası vardı, animasyon bitmeden tekrar başlatma"),
    ("Script/Silahlar/SilahTemel.cs", "void SarjorDoldur()", "şarjördeki eksiği yedekten tamamla"),
    ("Script/Silahlar/Sniper.cs", "public class Sniper", "sniper: dürbün ve sapma"),
    # ---------------- Editor
    ("Editor/BombaKurulum.cs", "public static class BombaKurulum", "bomba atma kollarının prefabını üretiyor (Oyun > Bomba > Kollari kur)"),
    ("Editor/DengeKurulum.cs", "public static class DengeKurulum", "oyun dengesi tek yerden: burayı değiştir, Oyun > Denge > Uygula"),
    ("Editor/DengeKurulum.cs", "static readonly Asama[] Asamalar", "dalgalar: adı, zombi sayıları, kit oranı, kutu aralıkları"),
    ("Editor/DengeKurulum.cs", "const float AsamaIyilesmeNormal", "dalga geçişinde can artışı"),
    ("Editor/EnesBabaKurulum.cs", "public static class EnesBabaKurulum", "boss'u (Cellat) sıfırdan kuruyor: model, malzeme, animator, prefab"),
    ("Editor/KaydiriciOnarim.cs", "public static class KaydiriciOnarim", "ayar slider'ları tıklanmıyordu, raycast ayarlarını düzeltiyor"),
    ("Editor/OklusyonYenile.cs", "public static class OklusyonYenile", "Şehir'in occlusion verisini yeniden hesapla, sahne değişince eskiyor"),
    ("Editor/OyunBakimKurulumu.cs", "public static class OyunBakimKurulumu", "zombi vuruş animasyonu, ses kütüphanesi, kıvılcım efekti kurulumu"),
    ("Editor/OyunMenuKurulumu.cs", "public static class OyunMenuKurulumu", "ana menü sahnesi ve savunma işaretleri kurulumu"),
    ("Editor/SilahEfektKurulum.cs", "public static class SilahEfektKurulum", "silah efektlerini Particle Pack'ten üretiyor"),
    ("Editor/UiSurumGecisi.cs", "public static class UiSurumGecisi", "eski ve yeni UI arasında geçiş"),
    # Editor/Harita
    ("Editor/Harita/KarantinaAtmosfer.cs", "public static partial class KarantinaSahne", "Karantina atmosferi: kum torbaları, cesetler, tabelalar, grafitiler"),
    ("Editor/Harita/KarantinaAtmosfer.cs", "public static GameObject CesetYap(", "zombi prefabını ölüm pozunda statik meshe çeviriyor"),
    ("Editor/Harita/KarantinaCephe.cs", "public static partial class KarantinaSahne", "zemin ve bina cepheleri (Poly Haven kitleri)"),
    ("Editor/Harita/KarantinaEsya.cs", "public static partial class KarantinaSahne", "kontrol noktası, eşyalar, bitkiler, ışıklar"),
    ("Editor/Harita/KarantinaIceAktarma.cs", "class KarantinaIceAktarma", "Karantina doku / model import ayarları, sadece ilk importta"),
    ("Editor/Harita/KarantinaKurulum.cs", "public static class KarantinaKurulum", "Poly Haven dokularından malzeme yapıp FBX'lere bağlıyor"),
    ("Editor/Harita/KarantinaKurulum.cs", "public const string KurulumJson", "klasör düzeninden sonraki yollar"),
    ("Editor/Harita/KarantinaSahne.cs", "public static partial class KarantinaSahne", "Karantina Sokağı sahnesini kuruyor (SampleScene kopyasından)"),
    ("Editor/Harita/KarantinaSahne.cs", "static void OyuncuAyarlari()", "gerçek ölçekli cadde: eski 20 / 50 hız burada çok fazlaydı"),
    ("Editor/Harita/KarantinaSes.cs", "public static partial class KarantinaSahne", "Karantina sesleri"),
    ("Editor/Harita/KutuNoktalari.cs", "public static class KutuNoktalari", "mermi / kit / bomba noktalarını haritaya eşit dağıt (Oyun > Harita > Kutu noktalarini dagit)"),
    ("Editor/Harita/KutuNoktalari.cs", "static List<Vector3> AdaylariUret(", "yürünebilir yerlerden aday: duvar dibi, eşya içi, zombi kapısı yakını olmasın"),
    ("Editor/Harita/KutuNoktalari.cs", "static List<int>[] Sec(", "her yeni nokta diğerlerinden en uzak yere, sonra birkaç tur düzelt"),
    ("Editor/Harita/SehirSahne.cs", "public static partial class KarantinaSahne", "Şehir haritasını düzenliyor (Oyun > Sehir Haritasi > Duzenle)"),
    ("Editor/Harita/SehirSahne.cs", "static void SehirBosZemin()", "beyaz kalan zemini beton yap"),
    ("Editor/Harita/SehirSahne.cs", "static void SehirKoseDolgusu()", "kuzeybatı köşede boşluk vardı, oyuncu düşüyordu"),
    ("Editor/Harita/SehirSahne.cs", "public static int CepheYuzeyKolaylariEkle(", "kurşun izi duvarın içinde kalmasın diye ince çarpıştırıcı"),
    ("Editor/Harita/SehirSahne.cs", "KutuNoktalari.SahneyiDagit(sahne);", "NavMesh değişti, kutu noktalarını yeniden dağıt"),
    ("Editor/Harita/SehirSahne.cs", "OklusyonYenile.Yenile(sahne);", "occlusion verisi eskimesin"),
    # shader
    ("Material/Shader/GokyuzuGunduz.shader", "Shader \"", "gündüz gökyüzü: güneş diski + bulut aydınlatması"),
]

eksik = 0
dosyalar = {}
for rel, capa, not_ in N:
    dosyalar.setdefault(rel, []).append((capa, not_))
toplam = 0
for rel, liste in dosyalar.items():
    yol = os.path.join(A, rel.replace("/", os.sep))
    if not os.path.exists(yol):
        print("DOSYA YOK:", rel); eksik += 1; continue
    ham = open(yol, "rb").read()
    bom = ham.startswith(b"\xef\xbb\xbf")
    metin = ham.decode("utf-8-sig")
    crlf = "\r\n" in metin
    sat = metin.replace("\r\n", "\n").split("\n")
    for capa, not_ in liste:
        k = next((i for i, l in enumerate(sat) if capa in l), -1)
        if k < 0:
            print("CAPA YOK:", rel, "|", capa); eksik += 1; continue
        while k > 0 and sat[k - 1].strip().startswith("["):
            k -= 1
        girinti = sat[k][:len(sat[k]) - len(sat[k].lstrip())]
        if sat[k - 1].strip() == "// " + not_:
            continue
        sat.insert(k, girinti + "// " + not_)
        toplam += 1
    yeni = "\n".join(sat)
    if crlf:
        yeni = yeni.replace("\n", "\r\n")
    open(yol, "wb").write((b"\xef\xbb\xbf" if bom else b"") + yeni.encode("utf-8"))
print("eklenen not:", toplam, " sorun:", eksik)
