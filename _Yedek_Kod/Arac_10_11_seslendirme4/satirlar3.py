# seslendirme 3. tur satirlari: alt yazi metni (Seslendirme.cs ile ayni), karakter, duygu (ex) / cfg ve aday ayarlari.
# komuta: telsizdeki komutan. spiker: seri sunucusu. ex buyudukce daha duygulu / hizli, cfg kuculdukce daha serbest.
import os

REF_KLASOR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "referans")
REFERANS = {"komuta": os.path.join(REF_KLASOR, "komuta.wav"), "spiker": os.path.join(REF_KLASOR, "spiker.wav")}

# ad, karakter, metin, temel ex, temel cfg
_TABLO = [
    ("baslangic",        "komuta", "Komuta konuşuyor. Sürü yaklaşıyor. Jeneratörler düşerse, bölge düşer. Hattı tut, asker.", 0.65, 0.45),
    ("dalga_1",          "komuta", "Birinci dalga. İlk temas. Savunma hattını tut.",                                    0.65, 0.45),
    ("dalga_2",          "komuta", "İkinci dalga. Karantina ihlali. Daha kalabalıklar, daha hızlılar.",                0.70, 0.45),
    ("dalga_3",          "komuta", "Üçüncü dalga. Parazit salgını. Koşucular geliyor, önce onları indir.",             0.75, 0.40),
    ("dalga_4",          "komuta", "Dördüncü dalga. Kızıl alarm. Dev zombi geliyor, bombanı hazırla.",                 0.80, 0.40),
    ("dalga_5",          "komuta", "Son dalga. Cellat sahada. Her şeyini ver, asker.",                                 0.85, 0.35),
    ("temiz_1",          "komuta", "Dalga temizlendi. Nefes al, kutuları topla.",                                      0.55, 0.50),
    ("temiz_2",          "komuta", "Bölge temiz. İyi iş. Hazırlan, sıradaki geliyor.",                                 0.60, 0.50),
    ("temiz_3",          "komuta", "Ortalık sakin. Mermini say, savunmayı onar.",                                      0.55, 0.50),
    ("savunma_kritik",   "komuta", "Savunma kritik! Jeneratörü onar, hemen!",                                          0.90, 0.35),
    ("savunma_onarildi", "komuta", "Savunma onarıldı. Devam et.",                                                      0.55, 0.50),
    ("boss_ofke",        "komuta", "Dikkat! Cellat öfkelendi. Daha sert vuruyor.",                                     0.85, 0.35),
    ("boss_songuc",      "komuta", "Cellat çıldırdı! Son gücünü topluyor. Durdur onu!",                                0.95, 0.30),
    ("boss_suru",        "komuta", "Sürü çağırdı. Arkanı kolla!",                                                      0.85, 0.35),
    ("boss_yenildi",     "komuta", "Cellat yere düştü. Başardın, asker.",                                              0.65, 0.45),
    ("yanki_dogus",      "komuta", "Yankı protokolü devrede. Önceki halin sahada, yanında savaşıyor.",                 0.60, 0.50),
    ("yanki_kayip",      "komuta", "Kayıp yankı geri döndü. Kaybettiğin deneme seninle. Bu sefer daha iyisini kaydet.", 0.60, 0.50),
    ("yanki_rezonans",   "komuta", "Rezonans kuruldu. Yankın güçlendi.",                                               0.65, 0.45),
    ("kaybettin",        "komuta", "Savunma düştü. Bölge kaybedildi.",                                                 0.70, 0.45),
    ("kazandin",         "komuta", "Bölge temizlendi. Harika iş, asker. Komuta çıkıyor.",                              0.70, 0.45),
    ("seri_cifte",       "spiker", "Çifte darbe!",                                                                     1.00, 0.30),
    ("seri_uclu",        "spiker", "Üçlü seri!",                                                                       1.00, 0.30),
    ("seri_katliam",     "spiker", "Bu bir katliam!",                                                                  1.05, 0.30),
    ("seri_durdurulamaz","spiker", "Artık durdurulamaz!",                                                              1.05, 0.30),
    ("seri_ordu",        "spiker", "Tek kişilik ordu!",                                                                1.10, 0.30),
    ("kafadan",          "spiker", "Tam kafadan!",                                                                     1.00, 0.30),
    ("uzak_atis",        "spiker", "Uzak atış!",                                                                       1.00, 0.30),
]


def _ayarlar(ex, cfg, n=8, tohum0=0):
    # yarisi temel ayarda, yarisi biraz daha coskulu; sicaklik 0.8 / 0.7 (dusuk = daha az hata)
    out = []
    for k in range(n):
        coskulu = k % 2 == 1
        out.append(dict(tohum=tohum0 + k, ex=round(ex + (0.15 if coskulu else 0.0), 2), cfg=round(max(0.2, cfg - (0.1 if coskulu else 0.0)), 2),
                        sicaklik=0.8 if k < n // 2 else 0.7))
    return out


SATIRLAR = [dict(ad=a, karakter=k, metin=m, soylenen=m, ayarlar=_ayarlar(ex, cfg)) for a, k, m, ex, cfg in _TABLO]

# az hatasiz aday cikan satirlara ek aday: acil tonda "jeneratörü" y / g ile cikiyordu -> yarisi daha sakin, metne daha bagli
EK = {"savunma_kritik": (0.75, 0.45, 12), "savunma_onarildi": (0.6, 0.5, 8)}
for s in SATIRLAR:
    if s["ad"] in EK:
        ex, cfg, n = EK[s["ad"]]
        s["ayarlar"] = s["ayarlar"] + _ayarlar(ex, cfg, n=n, tohum0=100)
