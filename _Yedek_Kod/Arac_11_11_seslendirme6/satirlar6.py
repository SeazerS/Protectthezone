# seslendirme 6. tur satirlari (11.11): Wolfteam / Son Silah 2 USLUBU (kisa, bagiran, emir kipi, telsiz aciliyeti) - onlarin sesi / kaydi kullanilmaz.
# spiker = seri / oldurme sunucusu: kelimeler ekrandaki seri yazisiyla AYNI (GeriBildirimHUD.SeriAdlari, KAFADAN, UZAK ATIS).
# komuta = Merkez'deki komutan, telsizden: yeni metinler (alt yazilar Seslendirme.Altyazilar'a ayni metinle yazilir).
# referans: GERCEK insan kaydi (FLEURS tr, CC BY 4.0), modelin kendi ciktisi DEGIL (5. turda sentetik stil referansi robotlugu katliyordu).
import os

REFERANS = {"komuta": None, "spiker": None}   # uret6 --ref ile verilir (ref_sec6 secer)

_TABLO = [
    ("baslangic",        "komuta", "Merkez konuşuyor! Sürü sınırı geçti! Jeneratörler düşerse hepimiz ölürüz. Hattı tut, asker!"),
    ("dalga_1",          "komuta", "Birinci dalga geliyor! Silahlar hazır, ateş serbest!"),
    ("dalga_2",          "komuta", "İkinci dalga! Daha kalabalıklar, daha hızlılar. Mevzini bırakma!"),
    ("dalga_3",          "komuta", "Üçüncü dalga! Parazitler geliyor! Önce koşucuları indir!"),
    ("dalga_4",          "komuta", "Dördüncü dalga! Kızıl alarm! Dev geliyor, bombanı hazırla!"),
    ("dalga_5",          "komuta", "Son dalga! Cellat sahada! Geri adım yok, asker!"),
    ("temiz_1",          "komuta", "Dalga temizlendi! Mühimmat topla, hızlı ol!"),
    ("temiz_2",          "komuta", "Bölge temiz. İyi iş! Nefes al, sıradaki geliyor."),
    ("temiz_3",          "komuta", "Temiz! Şarjörünü doldur, savunmayı onar!"),
    ("savunma_kritik",   "komuta", "Savunma çöküyor! Jeneratörü onar, hemen!"),
    ("savunma_onarildi", "komuta", "Savunma onarıldı! Devam, asker!"),
    ("boss_ofke",        "komuta", "Dikkat! Cellat öfkelendi! Daha sert vuruyor!"),
    ("boss_songuc",      "komuta", "Cellat çıldırdı! Bitir onu, şimdi!"),
    ("boss_suru",        "komuta", "Sürü geliyor! Arkanı kolla!"),
    ("boss_yenildi",     "komuta", "Cellat düştü! Başardın, asker!"),
    ("yanki_dogus",      "komuta", "Yankı protokolü devrede! Önceki halin yanında savaşıyor!"),
    ("yanki_kayip",      "komuta", "Kayıp yankı geri döndü. Bu sefer daha iyisini kaydet!"),
    ("yanki_rezonans",   "komuta", "Rezonans kuruldu! Yankın güçlendi!"),
    ("kaybettin",        "komuta", "Savunma düştü... Bölge kaybedildi."),
    ("kazandin",         "komuta", "Bölge bizim! Harika iş, asker! Merkez çıkıyor."),
    # spiker: ekrandaki yaziyla ayni kelimeler; iki-uc kelime, tek soluk, bagirarak
    ("seri_cifte",       "spiker", "Çifte öldürme!"),
    ("seri_uclu",        "spiker", "Üçlü öldürme!"),
    ("seri_katliam",     "spiker", "Bu bir katliam!"),
    ("seri_durdurulamaz","spiker", "Artık durdurulamaz!"),
    ("seri_ordu",        "spiker", "Tek kişilik ordu!"),
    ("kafadan",          "spiker", "Tam kafadan!"),
    ("uzak_atis",        "spiker", "Uzak atış!"),
    # "tam kafadan" modelde zor (28 adayda 2 dogru): ayni anlam, ekrandaki KAFADAN ile uyumlu ikinci secenek
    ("kafadan_b",        "spiker", "Kafadan vuruş!"),
]

# aday ayarlari: bagiran / vurgulu okuma icin yuksek duygu; cfg dusuk = serbest tonlama, sicaklik 0.8-0.9
_EX = {"spiker": (1.2, 1.5, 1.8, 1.35, 1.65, 1.0), "komuta": (0.85, 1.05, 1.25, 0.95, 1.15)}
_N = {"spiker": 14, "komuta": 9}


def _ayarlar(karakter, n=None, tohum0=0):
    n = n or _N[karakter]
    out = []
    ex = _EX[karakter]
    for k in range(n):
        out.append(dict(tohum=tohum0 + k, ex=ex[k % len(ex)], cfg=(0.3, 0.2, 0.4)[k % 3], sicaklik=(0.85, 0.8, 0.9)[(k // len(ex)) % 3]))
    return out


SATIRLAR = [dict(ad=a, karakter=k, metin=m, ayarlar=_ayarlar(k)) for a, k, m in _TABLO]
