import os

k = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"

oku_ek = """44) once_04_11_zorluk\\   (oyun zorlastirildi + KOLAY / ORTA / ZOR + oldurme yazisi butun silahlarda + seri + boss) - 04.11.2026
   Klasorde ONCEKI hali: Script\\GameManager.cs, StageData.cs, BossZombi.cs, GeriBildirimHUD.cs, Silahlar\\SilahTemel.cs, Granate.cs,
      Etkilesim\\PatlayanVaril.cs, Yanki\\YankiProtokolu.cs, Yanki.cs, YankiMenuSayfasi.cs, YankiAnlatimi.cs, Rekorlar.cs, AnaMenu.cs,
      MenuDugmeSesi.cs, Editor\\DengeKurulum.cs, OyunMenuKurulumu.cs, Data\\Stage_1..5.asset, Denge_Tablosu.txt, Scenes\\SampleScene /
      KarantinaSokagi / AnaMenu.unity, Prefab\\Zombies\\*.prefab (+ ilgisiz kalan Dusman.cs, CiglikliKosucu.cs, Sniper.cs, silah prefablari).
      Yeni dosya: Script\\Zorluk.cs (+ .meta) -> yeni_eklenen_dosyalar.txt. Geri almak: hepsini yerine koy, Zorluk.cs'i sil.
   ISTEK: "Karantina'yi cok kolay kazandim; zombi sayisi, mermi / kit / bomba, zombi canlari, dogum suresi zorlassin; yanki protokolu cok
      kolaylastiriyor, ona gore ayarla; kolay / orta / zor secenegi; sniperdaki '33 m kafadan' yazisi butun silahlarda + gerekirse seri;
      boss cok kolay oluyor, canini arttir, seviyeye gore ayarla".
   OLCUM: kullanicinin kaydi (eski denge): Karantina 9:22, hic kaybetmeden, ~4 sizinti. Simulasyonda bu oyuncu ("usta") eski dengede
      oyunu ilk denemede %100 bitiriyor -> gercekten kolaydi. Yanki eskiden kayittaki her atisi otomatik nisanla vuruyordu (iskalar dahil)
      ve rezonansla oyuncunun onceki dalgadaki etkili hasarinin ~%100'u kadardi.
   1) ORTA (yeni temel, DengeKurulum tablosu): dalgalar 12/18/22/28/28 -> 15/21/24/30/28 zombi, dogum araligi 5.0..4.2 -> 4.4..4.0 sn
      (3. dalga 6.0 -> 5.4), can x1.00..1.30 -> x1.04..1.32, hiz / hasar biraz yukarida, mermi kutusu daha seyrek ve az (ilk dalgalarda),
      kit araligi 22..14 -> 24..17 sn, kit onarimi %15-20 -> %15-19, bomba kutusu 24..12 -> 27..15 sn, baslangic bombasi 3 -> 2.
      BOSS (CELLAT) can 3000 -> 4200, bombanin bossa hasari 1000 -> 600 (eskiden 3 bombayla oluyordu); yarisinda (zaten kukreyip kosuyordu)
      ve ceyreginde suru cagiriyor (ORTA 2 + 3 zombi, sayac artar, "CELLAT OFKELENDI" duyurusu), can cubugunda iki centik. Dev bomba 800 -> 750.
   2) YANKI: kayittaki atis isabet ettiyse o hasarin payini vurur, iskaladiysa o da iskalar (YankiProtokolu.Atis.verilen). Pay zorluga gore
      KOLAY %45 / ORTA %35 / ZOR %29. Menu ve oyun ici anlatim metinleri guncellendi.
   3) ZORLUK (Script\\Zorluk.cs, PlayerPrefs "Zorluk", varsayilan ORTA): Harita Sec ekraninda kartlarin altinda KOLAY / ORTA / ZOR + aciklama
      (panel calisma aninda 100 px uzuyor, sahne degismedi). Carpanlar ORTA'ya gore: zombi sayisi, guclu tur sayisi, dogum araligi, ayni anda
      en fazla, can, hiz, savunmaya hasar, mermi kutusu miktar / aralik, kit aralik / onarim, bomba kutusu, baslangic mermi / bomba, boss cani,
      bombanin boss / deve hasari, boss cagrisi, yanki gucu, dalga gecisi onarimi (tablo: Data\\Denge_Tablosu.txt sonu). Ilk duyuru
      "GOREV · ORTA". Rekorlar zorluga gore ayri ("Rekor_<harita>_<ne>_<Kolay|Orta|Zor>"); eski rekorlar bir kez KOLAY'a tasinir (eski denge
      yeni KOLAY'dan biraz zor) -> kullanicinin Karantina zaferi (9:22) KOLAY kartinda; ORTA / ZOR'da rekor yok.
   4) OLDURME YAZISI (GeriBildirimHUD): butun silahlarda zombinin sag ustunde "33 m  KAFADAN" (kafa amber, govde beyaz; ayni mermiyle iki:
      CIFTE / UCLU; 60 m+: UZAK ATIS); bomba ve varil patlamada tek yazi "BOMBA ×3". Eski sniper yazisi (nisangah alti) kalkti.
      SERI: 3.5 sn icinde bir sonraki oldurme seriyi surdurur; nisangahin sag altinda CIFTE / UCLU / KATLIAM (5) / DURDURULAMAZ (8) /
      TEK KISILIK ORDU (12) + xN + akan sure cizgisi, basamakta tiz cin. Odul yok (denge bozulmasin); oyun sonu panelinde "EN UZUN SERI".
      Yanki oldurmeleri seriye sayilmaz. Oyun saatiyle olculur (duraklatmada durur).
   5) Sehir karti / nasil oynanir: "elektrik kutusu" -> "trafo" (AnaMenu.unity iki satir, OyunMenuKurulumu ayni).
   SIMULASYON (Arac_04_11_zorluk\\sim, Karantina, 400 oyun, dalga basina en fazla 3 deneme; "ilk" = hic kaybetmeden):
      usta:  ESKI %100 ilk %100 | KOLAY %100 / %100 | ORTA %100 / %54 | ZOR %64 / %3
      iyi:   ESKI %100 / %82    | KOLAY %100 / %98  | ORTA %81 / %4   | ZOR %14
      orta:  ESKI %98 / %26     | KOLAY %100 / %81  | ORTA %26        | ZOR %1;   zayif: ESKI %46, KOLAY %82
      Zorluk en cok 4-5. dalgada (devler + boss) hissediliyor; simulasyon kaba, kararlar oyuncu profiline gore.
   DOGRULAMA (kopyada, ses kapali; ZorlukTest): uc zorlukta baslangic kaynagi, dalga sayilari, dogum araligi, kutu sureleri / icerigi, dogan
      asker / dev / boss can ve bomba degerleri beklenenle ayni; oldurme yazisi ve seri (sniper, magnum, bomba x3 -> seri 7, sure dolunca
      EN UZUN SERI 7); yanki kaydi isabet 160 / iska 0, oynatmada iska 0 hasar, isabet 52.5 (100 x %35 x rezonans 1.5); boss %48'de +2,
      %20'de +3 zombi; panellerde 4. satir; menu 4 ekran oraninda cakisma 0. Gercek projede derleme 0 hata. ELLE OYNANMADI.
   DIKKAT: DengeKurulum'daki sabit "Zorluk" adi "ZorlukSabiti" oldu (Zorluk sinifiyla karismasin).
"""

duzen_ek = """ZORLUK / OLDURME YAZISI / SERI / BOSS SURUSU (04.11, geri alma: _Yedek_Kod\\OKU.txt madde 44):
   Script\\Zorluk.cs: KOLAY / ORTA / ZOR tablosu (ORTA = Stage dosyalari, digerleri carpan); secim AnaMenu Harita Sec ekraninda.
   Editor\\DengeKurulum.cs: ORTA degerleri (Oyun > Denge > Uygula); tablonun sonunda zorluk karsilastirmasi.
   Script\\GeriBildirimHUD.cs: oldurme yazisi (EtiketGoster, PatlamaOldurmesi) ve seri (SeriArttir); GameManager.SeriBitti -> panel.
   Script\\BossZombi.cs: %50 / %25'te GameManager.SuruCagir. Script\\Yanki\\YankiProtokolu.cs: Atis.verilen (iska = 0).
   Script\\Rekorlar.cs: rekorlar zorluga gore; RekorSurumu 2 ile eski anahtarlar KOLAY'a tasindi.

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

ekle(os.path.join(k, "_Yedek_Kod", "OKU.txt"), oku_ek, "44) once_04_11_zorluk")
ekle(os.path.join(k, "PROJE_DUZENI.txt"), duzen_ek, "ZORLUK / OLDURME YAZISI", once="PERFORMANS NOTLARI")
