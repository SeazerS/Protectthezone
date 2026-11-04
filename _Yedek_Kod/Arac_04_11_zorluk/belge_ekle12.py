import os

k = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"

oku_ek = """45) (yedek klasoru YOK: madde 44'un klasoru her iki turu geri alir) - 04.11.2026 aksam: ZOR cok rahat gecildi -> hepsi sertlesti,
    zombi savunmada OLMUYOR, serit dagilimi, pompali boyut / his, oldurme yazisi gosterisli, bomba yok sesi, boss evreleri, oyun sonu paneli
   Geri almak: madde 44 klasorundeki dosyalari yerine koy (sabahki zorluk turunu da geri alir) ve su yeni dosyalari .meta'lariyla sil:
      Script\\Zorluk.cs, Script\\HarfSlam.cs, Script\\BitisPaneli.cs, Script\\ZombiYolu.cs, Audio\\Uretilen\\bomba_yok.wav, seri_basamak.wav,
      pompali_gumleme.wav. Bu turda degisen: GameManager, Dusman, BossZombi, GeriBildirimHUD, Silahlar\\Pompalı.cs, BombaAtici,
      Ses\\SesKutuphanesi.cs, Editor\\DengeKurulum.cs, Resources\\SesKutuphanesi.asset, Prefab\\Weapons\\Pompalı.prefab (tepme blogu),
      Prefab\\Zombies\\enes_baba.prefab (can 6000, bomba 450), Pumpkinhulk (bomba 700), Data\\Stage_1..5 + Denge_Tablosu.txt.
   ISTEK: "en zor seviyede cok rahat yendim, zorlugu arttir; bossun belli yerden sonra zombi cagirmasi ve cellatin hircinlasmasi; kazanma /
      kaybetme paneli cirkin; combo yazilari daha ihtisamli; bomba yokken cikan ses; pompali boyutu + hissi; zombiler ayni yolu kullanmasin,
      zeki olsunlar; savunmaya gelince vurup olmesinler, olene kadar vursunlar".
   1) ZOMBI SAVUNMADA KALIYOR (Dusman.Hedefte): varinca olmuyor; Saldiri / Saldiri2 durumunu dogrudan (CrossFade) tekrar tekrar oynatip her
      seferinde vuruyor (hizli vurus 1.15 sn, pence 2.45 sn + 0.25 sn ara; her turda rastgele), oldurulene kadar. Sayac ancak olunce duser.
      HASAR ARTIK VURUS BASINA: dalga hasar carpanlari 1.04-1.32 -> 0.47-0.60 (asker 5. dalgada her vurusta %6). Boss zaten boyleydi.
   2) SERIT (ZombiYolu.cs): en kisa yol 12 m'de bir yola dik kaydirilip (zombi basina rastgele +-3.5 m, bestebiri duz, dev +-1.2) yurunebilir
      yere cekiliyor; dolambacli nokta elenir; son 12 m'de birlesirler; 1.5 sn takilan sonraki noktaya atlar. Kacinma onceligi rastgele
      (dev yol vermez). Savunma noktasi secimi: az zombi yonelmis ve oyuncudan uzak nokta daha cekici (GameManager.SavunmaNoktasiSec).
      Olcum (Karantina, 12 zombi, yolun %20-80'i): yana sapma std 0.75 m -> 2.29 m, ortadan 1.5 m+ uzakta %5 -> %44.
   3) ZORLUK yeniden (Zorluk.cs + DengeKurulum ORTA): eski ZOR ~ yeni KOLAY-ORTA arasi. ORTA dalgalar 15/21/24/30/28 -> 18/26/29/35/34,
      dogum 4.4..4.0 -> 3.8..3.4 sn, ayni anda 11..18 -> 13..22, can x1.10..1.42, kutular daha seyrek / az. ZOR: sayi x1.25 (guclu x1.35),
      dogum x0.8, sinir x1.3, can x1.15, hiz x1.08, hasar x1.25, mermi x0.8, baslangic mermi x0.8, boss x1.35, yanki %25, onarim x0.6.
      Simulasyon (sim5: duvar dongusu + boss evreleri; "elit" profili = ZOR'u rahat gecen kullanici tahmini) mutlak degerde guvenilmez
      (kullanici simin "elit"ini bile asiyor); siralama dogru: KOLAY < ORTA < ZOR, ZOR 3-4. dalgada duvar.
   4) BOSS (BossZombi): can 6000 (ZOR 8100), bomba 450; %50 OFKE: yumruk animasyonu x1.25 hizli, hasar x1.3, suru (ORTA 3); %25 SON GUC:
      x1.5 / x1.6, Darbe animasyonu, suru (ORTA 4, biri parazit olabilir); ZOR'da son evrede 15 sn'de bir 2 zombi daha. Duyurular.
   5) POMPALI: kok 1.12 kat (kabza merkezi etrafinda; Pompalı.boyut, Start'ta), tepme blogu sertlesti (dikey 3.6 -> 4.6, fov 2.4 -> 3.6,
      sarsinti 0.12 -> 0.22, aci 8.5 -> 11, alev 1.45 -> 1.8), vurus hissi (savrulma 20 -> 26, itme 0.4 -> 0.6, olum itmesi 0.9 -> 1.25),
      her atista 2B gumleme (pompali_gumleme.wav). Sayilar prefabda: Arac_04_11_zorluk\\pompali_yaz.py.
   6) OLDURME YAZISI: zombinin sag ustune 2.3 kattan carparak iner, beyaz parlayip rengine doner, altindan cizgi uzar, yukselip soner;
      kafadan: vurus yerinde acilan halka. Seri yeni basamaga cikinca ortada (nisangahin altinda) buyuk vurgu: harfler sirayla carparak
      iner (HarfSlam), iki yandan serit kayar, altinda xN, vurgu sesi (seri_basamak.wav, basamakla tizlesir).
   7) BOMBA YOK: eski "hata" bipi yerine bos bez keseye iki tokat + inen iki kisik nota (bomba_yok.wav, SesKutuphanesi.bombaYok).
   8) OYUN SONU PANELI (BitisPaneli.cs, calisma aninda; sahnedeki eski panel kapali kalir, kurulamazsa yedek): tam ekran karartma + vinyet,
      egik bant, "KAYBETTIN / SAVUNMA DUSTU" ya da "KAZANDIN / BOLGE TEMIZLENDI" (harfler carparak iner), harita · zorluk · dalga, dort kutu
      (oldurulen, sure, en uzun seri, rekor; sayilar sayarak dolar, yeni rekorda amber rozet), TEKRAR OYNA (dolu) / ANA MENU / CIKIS, sag
      ustte AYARLAR. Hepsi unscaledTime ile (oyun durmusken).
   DOGRULAMA (kopyada, ses kapali; Arac_04_11_zorluk\\ZorlukTest2.cs): pompali olcek / konum, gumleme kaynagi; iki zombi 16 sn'de 11 vurus,
      sag, sayac sabit, oldurulunce duser; serit dagilimi; oldurme yazisi + seri vurgusu; boss ZOR evreleri (+5, +6, 15 sn sonra +2 parazitli);
      paneller (4 dugme, AYARLAR acar). Gercek projede derleme 0 hata. ELLE OYNANMADI.
   TUZAK: batch'te unscaledTime yavas akar -> panel / yazi hareketleri testte gercek zamanla beklenerek cekildi. Kopyada ses kapali oldugundan
      AudioSource.isPlaying hep false (klip atanmis mi bakildi). Testte dogrudan Instantiate edilen zombiye dalga carpani uygulanmazsa prefab
      tabani (eski tek vurus degeri) her vurusta iner, cubuk 16 sn'de biter -> GameOver, timeScale 0, test donar.
"""

duzen_ek = """SAVUNMADA SUREKLI VURUS / SERIT / BOSS EVRELERI / OYUN SONU PANELI (04.11 aksam, geri alma: _Yedek_Kod\\OKU.txt madde 45):
   Script\\Dusman.cs: Hedefte dongusu (olmez, CrossFade ile Saldiri / Saldiri2), serit (ZombiYolu.cs), saldiriHizi (boss ofkesi).
   Script\\BossZombi.cs: %50 / %25 evreleri, periyodik cagri; GameManager.SuruCagir(adet, parazitOlur), SavunmaNoktasiSec.
   Script\\BitisPaneli.cs: oyun sonu karti (GameManager.GameOver / WinGame). Script\\HarfSlam.cs: harf harf carpma (vurgu + panel basligi).
   Script\\Silahlar\\Pompalı.cs: boyut (Start), gumleme; tepme sayilari prefabda. Zorluk.cs / DengeKurulum.cs: yeni sayilar.

"""

BOM = bytes([0xEF, 0xBB, 0xBF]); YS = chr(10)

def ekle(dosya, ek, anahtar, once=None):
    raw = open(dosya, "rb").read()
    bom = raw.startswith(BOM)
    t = raw.decode("utf-8-sig")
    crlf = (chr(13) + YS) in t
    t = t.replace(chr(13) + YS, YS)
    if anahtar in t:
        print("zaten var:", dosya); return
    if once and once in t:
        i = t.index(once); t = t[:i] + ek + t[i:]
    else:
        if not t.endswith(YS): t += YS
        t += ek
    if crlf: t = t.replace(YS, chr(13) + YS)
    with open(dosya, "wb") as f:
        f.write((BOM if bom else b"") + t.encode("utf-8"))
    print("eklendi:", dosya)

ekle(os.path.join(k, "_Yedek_Kod", "OKU.txt"), oku_ek, "45) (yedek klasoru YOK")
ekle(os.path.join(k, "PROJE_DUZENI.txt"), duzen_ek, "SAVUNMADA SUREKLI VURUS", once="PERFORMANS NOTLARI")
