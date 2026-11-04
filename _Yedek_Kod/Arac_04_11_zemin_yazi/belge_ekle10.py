import os

k = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"

oku_ek = """43) once_04_11_zemin_yazi\\   (dev zombi havada + zemin oturtma + ayarlar yarida + giris yazilari) - 04.11.2026 gece
   Klasorde ONCEKI hali: Script\\ZeminOturtma.cs, Script\\SettingsManager.cs, Script\\Giris\\GirisArayuzu.cs, GirisSahnesi.cs,
      GirisPlani.cs, Animasyon\\Hulk\\Hulk.controller, Prefab\\Other\\AttackPoint.prefab, Scenes\\SampleScene.unity,
      Editor\\OyunMenuKurulumu.cs. Yeni dosya yok (geri almak icin bunlari yerine koymak yeter).
   ISTEK: "sample scene baslangic videosunda trafoya vuran hulk zombi havada duruyor, zemine gore ayarla; normal yurumesi de
      havada gozukmesin; varsayilan ayarlarin hepsini yariya cek, baslangic ayari da ayni olsun; videodaki yazilari guzellestir".
   1) DEV ZOMBI (Pumpkinhulk, olcek 1.9): olculdu (deri aginin en alt noktasi - zemin, kare kare). Yururken ayak tabani
      ortalama 14-20 cm, bazen 35-50 cm havadaydi: Mutant Walking klibi bu iskelete aktarilinca adimin bir kisminda IKI AYAK
      birden kalkiyor. Cozum: Hulk.controller Walk + Saldiri2 durumlarinda Foot IK (m_IKOnFeet 1). Saldiri (kodla uretilen
      Zombi_Vurus) KAPALI kaldi: orada IK ayaklari 15 cm gomuyordu. Vururken havada kalma: zemin oturtma 1.4 sn penceresi
      yurumeden kalan kaldirmayi tutuyordu -> animasyon durumu degisince pencere sifirlaniyor.
   2) ZEMIN OTURTMA (ZeminOturtma.cs, BUTUN zombiler): (a) ayak bir engelin (siper, trafo) carpistiricisina girince tepesi
      zemin sayilip zombi 1.5 sn 45-60 cm kaldiriliyordu -> ayagin gorunen tabanindan / ayaklarin ve kokun altindaki en alcak
      ust yuzeyden bir basamak (0.3 m) yuksek yuzey engel sayilir. (b) Sehir bati jenerator siperinin yaninda yurume agi
      (NavMesh) zeminden ~43 cm yuksek: kok yukseliyor, pencere eski degerleri tutuyordu -> pencere ayak basina KLIBIN koke
      gore ayak yuksekligini tutuyor, zemin her kare simdiki; azamiIndirme 0.3 -> 0.6. Olu govde mantigi degismedi.
   3) AYARLAR (SettingsManager.cs): varsayilanlar kaydiricilarin ORTASI: Genel / Muzik / Efekt sesi 0.5 (eskiden 1), fare
      hassasiyeti 1.0 (aralik 0.2-2.5 -> 0.2-1.8, orta = eski rahat deger), durbun 0.85 (aralik 0.3-1.7 -> 0.3-1.4).
      Bir kerelik gecis (PlayerPrefs AyarSurumu < 2): kayitli bu bes deger yeni varsayilana cekilir. Grafik kalitesi ve tam
      ekran DOKUNULMADI. Editordeki kayit gecisten once: sesler ve fare 1.0, durbun 0.85, kalite 5, tam ekran 1.
   4) GIRIS YAZILARI (GirisArayuzu.cs yeniden; GirisPlani.Yazi.aciklama; GirisSahnesi.ArayuzGuncelle):
      - gorev karti: amber cubuk buyur, etiket daktilo + cizgi / elmas, ad soldan harf harf kayar + isik gecer, aciklama satiri
        (Karantina JENERATORLER / KARANTINANIN SON ENERJISI; Sehir TRAFOLAR / SEHRIN SON ENERJI HATTI)
      - konum damgasi: yer adi imlecle harf harf, altinda cizgi, saat (amber) + ayrinti (KUZEY KONTROL NOKTASI / FIRTINA UYARISI)
      - vurgu: harfler kor renginden beyaza, aralik yavasca toplanir, sonda arizali lamba gibi tek tek soner; yeni son satirlar:
        Karantina "GERI CEKILMEK YOK." (16.2-19.0), Sehir "SEHRIN SON ISIGI." (15.8-18.3, trafo patlamadan hemen once)
      - atla ipucu: tus kapagi [BOSLUK] + ATLA. Sondaki PROTECT THE ZONE karti degismedi.
      TMP agi kendiliginden yeniden uretilirse (olcek / cozunurluk) harf hareketi OnPreRenderText ile tekrar uygulaniyor.
   5) Sehir savunma noktasi adi: AttackPoint.prefab ad "ELEKTRIK KUTUSU" -> "TRAFO", SampleScene gorev "TRAFOLARI KORU",
      etiket "TRAFOLAR" (OyunMenuKurulumu ayni adlari yazar).
   DOGRULAMA (kopyada, ses kapali; Arac_04_11_zemin_yazi): GirisZeminTest (deri agi tabani - zemin, her zombi, oyunda + iki
      giris), GirisYaziTest (yazilar kare kare, iki harita), AyarTest (kaydiricilar %50, VARSAYILAN). Gercek projede derleme
      0 hata. ELLE OYNANMADI.
   TUZAK: testte animator ayarini bellekte degistirmek (iKOnFeet) Unity cikarken DOSYAYA KAYDEDILDI (kopyanin tum
      kontrolculeri) -> kopyada gercekten geri alindi; boyle testlerde varligi dosyadan degistir.
"""

duzen_ek = """ZEMIN / GIRIS YAZILARI / AYARLAR (04.11 gece, geri alma: _Yedek_Kod\\OKU.txt madde 43):
   Script\\ZeminOturtma.cs: canlida ayak basina klip penceresi + simdiki zemin; engel tepesi (siper / trafo) zemin sayilmaz.
   Animasyon\\Hulk\\Hulk.controller: Walk + Saldiri2'de Foot IK (dev zombi yururken havada kaliyordu). Saldiri'da acma.
   Script\\Giris\\GirisArayuzu.cs: gorev karti / konum damgasi / vurgu / atla ipucu hareketleri; metinler GirisPlani.cs'te.
   Script\\SettingsManager.cs: varsayilanlar kaydiricilarin ortasi; AYAR_SURUMU artarsa kayitli degerler bir kez sifirlanir.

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

ekle(os.path.join(k, "_Yedek_Kod", "OKU.txt"), oku_ek, "43) once_04_11_zemin_yazi")
ekle(os.path.join(k, "PROJE_DUZENI.txt"), duzen_ek, "ZEMIN / GIRIS YAZILARI / AYARLAR (04.11", once="PERFORMANS NOTLARI")
