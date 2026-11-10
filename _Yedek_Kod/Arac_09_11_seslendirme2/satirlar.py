# seslendirme satirlari: ad, karakter, metin (alt yazi da bu), hiz (length_scale: kucuk = hizli), cumle arasi sessizlik (sn)
# komuta: telsizdeki komutan (Piper dfki, derin erkek sesi). spiker: seri sunucusu (MMS, daha hareketli erkek sesi).
# yazim: kisa cumleler, tek kelime yok (baglamsiz tek kelimeyi iki model de bozuyor: olculdu).
SATIRLAR = [
    # ad                  karakter   metin                                                                               hiz   ara
    ("baslangic",        "komuta", "Komuta konuşuyor. Sürü yaklaşıyor. Jeneratörler düşerse, bölge düşer. Hattı tut, asker.", 1.00, 0.38),
    ("dalga_1",          "komuta", "Birinci dalga. İlk temas. Savunma hattını tut.",                                    0.97, 0.32),
    ("dalga_2",          "komuta", "İkinci dalga. Karantina ihlali. Daha kalabalıklar, daha hızlılar.",                0.95, 0.30),
    ("dalga_3",          "komuta", "Üçüncü dalga. Parazit salgını. Koşucular geliyor, önce onları indir.",             0.94, 0.30),
    ("dalga_4",          "komuta", "Dördüncü dalga. Kızıl alarm. Dev zombi geliyor, bombanı hazırla.",                 0.94, 0.30),   # "balkabağı" 4/4 bozuk tanindi
    ("dalga_5",          "komuta", "Son dalga. Cellat sahada. Her şeyini ver, asker.",                                 1.04, 0.45),
    ("temiz_1",          "komuta", "Dalga temizlendi. Nefes al, kutuları topla.",                                      0.98, 0.30),
    ("temiz_2",          "komuta", "Bölge temiz. İyi iş. Hazırlan, sıradaki geliyor.",                                 0.98, 0.28),
    ("temiz_3",          "komuta", "Ortalık sakin. Mermini say, savunmayı onar.",                                      1.00, 0.30),
    ("savunma_kritik",   "komuta", "Savunma kritik! Jeneratörü onar, hemen!",                                          0.88, 0.18),
    ("savunma_onarildi", "komuta", "Savunma onarıldı. Devam et.",                                                      0.97, 0.25),
    ("boss_ofke",        "komuta", "Dikkat! Cellat öfkelendi. Daha sert vuruyor.",                                     0.90, 0.22),
    ("boss_songuc",      "komuta", "Cellat çıldırdı! Son gücünü topluyor. Durdur onu!",                                0.88, 0.20),
    ("boss_suru",        "komuta", "Sürü çağırdı. Arkanı kolla!",                                                      0.90, 0.20),
    ("boss_yenildi",     "komuta", "Cellat yere düştü. Başardın, asker.",                                              1.00, 0.40),
    ("yanki_dogus",      "komuta", "Yankı protokolü devrede. Önceki halin sahada, yanında savaşıyor.",                 0.97, 0.30),
    ("yanki_kayip",      "komuta", "Kayıp yankı geri döndü. Kaybettiğin deneme seninle. Bu sefer daha iyisini kaydet.", 0.97, 0.30),   # "sahada" 4/4 "sağda" duyuldu
    ("yanki_rezonans",   "komuta", "Rezonans kuruldu. Yankın güçlendi.",                                               0.97, 0.25),
    ("kaybettin",        "komuta", "Savunma düştü. Bölge kaybedildi.",                                                 1.06, 0.50),
    ("kazandin",         "komuta", "Bölge temizlendi. Harika iş, asker. Komuta çıkıyor.",                              1.00, 0.38),
    ("seri_cifte",       "spiker", "Çifte darbe!",                                                                     1.00, 0.0),   # "vuruş"un son ş'si dusuyordu (0/4)
    ("seri_uclu",        "spiker", "Üçlü seri!",                                                                       1.00, 0.0),
    ("seri_katliam",     "spiker", "Bu bir katliam!",                                                                  1.00, 0.0),
    ("seri_durdurulamaz","spiker", "Artık durdurulamaz!",                                                              1.00, 0.0),
    ("seri_ordu",        "spiker", "Tek kişilik ordu!",                                                                1.00, 0.0),
    ("kafadan",          "spiker", "Tam kafadan!",                                                                     1.00, 0.0),
    ("uzak_atis",        "spiker", "Uzak atış!",                                                                       1.00, 0.0),
]
