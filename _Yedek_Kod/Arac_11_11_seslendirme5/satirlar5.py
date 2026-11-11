# seslendirme 5. tur satirlari: ayni komuta metinleri (alt yazi ayni), spiker satirlari KISA ve keskin (kombo takilmasin).
# spiker = seri / oldurme sunucusu (derin, kalin, bagirir gibi). komuta = telsizdeki komutan (gergin, alcak, sert).
import os

REF_KLASOR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "referans")
REFERANS = {"komuta": os.path.join(REF_KLASOR, "stil5_komuta.wav"), "spiker": os.path.join(REF_KLASOR, "stil5_spiker.wav")}

# ad, karakter, metin, vurgulu metin (ayni kelimeler, noktalama farkli; None = ayni)
_TABLO = [
    ("baslangic",        "komuta", "Komuta konuşuyor. Sürü yaklaşıyor. Jeneratörler düşerse, bölge düşer. Hattı tut, asker.", "Komuta konuşuyor! Sürü yaklaşıyor! Jeneratörler düşerse, bölge düşer. Hattı tut, asker!"),
    ("dalga_1",          "komuta", "Birinci dalga. İlk temas. Savunma hattını tut.", "Birinci dalga! İlk temas! Savunma hattını tut!"),
    ("dalga_2",          "komuta", "İkinci dalga. Karantina ihlali. Daha kalabalıklar, daha hızlılar.", "İkinci dalga! Karantina ihlali! Daha kalabalıklar, daha hızlılar!"),
    ("dalga_3",          "komuta", "Üçüncü dalga. Parazit salgını. Koşucular geliyor, önce onları indir.", "Üçüncü dalga! Parazit salgını! Koşucular geliyor, önce onları indir!"),
    ("dalga_4",          "komuta", "Dördüncü dalga. Kızıl alarm. Dev zombi geliyor, bombanı hazırla.", "Dördüncü dalga! Kızıl alarm! Dev zombi geliyor, bombanı hazırla!"),
    ("dalga_5",          "komuta", "Son dalga. Cellat sahada. Her şeyini ver, asker.", "Son dalga! Cellat sahada! Her şeyini ver, asker!"),
    ("temiz_1",          "komuta", "Dalga temizlendi. Nefes al, kutuları topla.", None),
    ("temiz_2",          "komuta", "Bölge temiz. İyi iş. Hazırlan, sıradaki geliyor.", "Bölge temiz. İyi iş! Hazırlan, sıradaki geliyor!"),
    ("temiz_3",          "komuta", "Ortalık sakin. Mermini say, savunmayı onar.", None),
    ("savunma_kritik",   "komuta", "Savunma kritik! Jeneratörü onar, hemen!", "Savunma kritik! Jeneratörü onar! Hemen!"),
    ("savunma_onarildi", "komuta", "Savunma onarıldı. Devam et.", "Savunma onarıldı! Devam et!"),
    ("boss_ofke",        "komuta", "Dikkat! Cellat öfkelendi. Daha sert vuruyor.", "Dikkat! Cellat öfkelendi! Daha sert vuruyor!"),
    ("boss_songuc",      "komuta", "Cellat çıldırdı! Son gücünü topluyor. Durdur onu!", "Cellat çıldırdı! Son gücünü topluyor! Durdur onu!"),
    ("boss_suru",        "komuta", "Sürü çağırdı. Arkanı kolla!", "Sürü çağırdı! Arkanı kolla!"),
    ("boss_yenildi",     "komuta", "Cellat yere düştü. Başardın, asker.", "Cellat yere düştü! Başardın, asker!"),
    ("yanki_dogus",      "komuta", "Yankı protokolü devrede. Önceki halin sahada, yanında savaşıyor.", None),
    ("yanki_kayip",      "komuta", "Kayıp yankı geri döndü. Kaybettiğin deneme seninle. Bu sefer daha iyisini kaydet.", None),
    ("yanki_rezonans",   "komuta", "Rezonans kuruldu. Yankın güçlendi.", "Rezonans kuruldu! Yankın güçlendi!"),
    ("kaybettin",        "komuta", "Savunma düştü. Bölge kaybedildi.", "Savunma düştü! Bölge kaybedildi!"),
    ("kazandin",         "komuta", "Bölge temizlendi. Harika iş, asker. Komuta çıkıyor.", "Bölge temizlendi! Harika iş, asker! Komuta çıkıyor."),
    # seri duyurucusu: iki-uc kelime, tek soluk; klip 1.4 sn'yi gecmesin (kuyruk / kesme icin)
    ("seri_cifte",       "spiker", "Çifte öldürme!", None),
    ("seri_uclu",        "spiker", "Üçlü öldürme!", None),
    ("seri_katliam",     "spiker", "Bu bir katliam!", None),
    ("seri_durdurulamaz","spiker", "Artık durdurulamaz!", None),
    ("seri_ordu",        "spiker", "Tek kişilik ordu!", None),
    ("kafadan",          "spiker", "Tam kafadan!", None),
    ("uzak_atis",        "spiker", "Uzak atış!", None),
]

# aday ayarlari: spiker 20 aday (ex 0.9-1.5), komuta 12 (ex 0.7-1.3); cfg kucuk = daha serbest tonlama
_EX = {"spiker": (0.9, 1.1, 1.3, 1.0, 1.5), "komuta": (0.7, 0.85, 1.0, 1.15, 1.3)}
_N = {"spiker": 20, "komuta": 12}


def _ayarlar(karakter, vurgulu, n=None, tohum0=0):
    n = n or _N[karakter]
    out = []
    for k in range(n):
        ex = _EX[karakter][k % 5]
        cfg = (0.3, 0.2, 0.4)[k % 3]
        out.append(dict(tohum=tohum0 + k, ex=ex, cfg=cfg, sicaklik=(0.8, 0.7, 0.9)[(k // 5) % 3], vurgulu=bool(vurgulu) and k % 2 == 1))
    return out


SATIRLAR = [dict(ad=a, karakter=k, metin=m, vurgulu=v, ayarlar=_ayarlar(k, v)) for a, k, m, v in _TABLO]
