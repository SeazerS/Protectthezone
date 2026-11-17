# Denge_Tablosu.txt'nin ZORLUK blokuna KABUS sutunu + yeni satirlari ekler / gunceller (DengeKurulum.Uygula calistirilmadan, metin yamasi).
# Kullanim: python tablo_kabus.py <Assets/Data/Denge_Tablosu.txt>   (ikinci calistirmada eski KABUS sutununu yeniler)
import io, sys
yol = sys.argv[1]
t = io.open(yol, encoding="utf-8").read().split("\n")
kabus = {
    "siradan zombi sayisi": "x1.4", "parazit / dev sayisi": "x1.5", "dogum araligi": "x0.75", "ayni anda en fazla": "x1.4",
    "zombi cani / hizi": "x1.25/x1.12", "savunmaya hasar": "x1.4", "mermi kutusu miktar / aralik": "x0.75/x1.3",
    "onarim kiti araligi": "x1.4", "bomba kutusu araligi": "x1.4", "baslangic mermi / bomba": "x0.75/2", "boss cani": "16500",
    "bombanin bossa / deve hasari": "480/765", "boss cagrisi (%75 / %50 / %25)": "4 / 6 / 7", "boss duzenli cagri (adet / sn)": "3 / 18s",
    "yanki gucu": "%20", "balta hasar / kirilma carpani": "x0.8/x1.75", "polis yelegi (puan)": "100", "golge zombi en az gorunurluk": "0.05",
    "dalga arasi mola (sn)": "12", "onarim: +cubuk / sure / bekleme": "%18/4s/0s",
}
ek = [
    "  %-34s%12s%12s%12s%12s" % ("jenerator destegi / sure", "x1.2/6s", "x1.15/5s", "x1.1/4s", "x1.1/4s"),
    "  %-34s%12s%12s%12s%12s" % ("sebeke egrisi (lamba = guc^egri)", "1", "1", "1", "1.4"),
    "  %-34s%12s%12s%12s%12s" % ("kafa avi (kafadan olduren atis)", "-", "-", "-", "+3 mermi"),
    "  KABUS: ZOR herhangi bir haritada temizlenince acilir (16.11 gece); ikmal / can butcesi ZOR'un ~%83'u (butce_zorluk.py), KAFA AVI kafadan "
    "olduren atisa mermi iade eder (keles 3, digerleri 1). EK KURALLAR (menude, seviyenin ustune): YALNIZ = yanki protokolu kapali [nisan: YALNIZ KURT]; "
    "KITLIK = kutular x1.4 seyrek, x0.7 dolu, baslangic mermi x0.7, 1 bomba eksik [SON KURSUN]; CEVIK SURU = hiz x1.15, dogum x0.85, ayni anda x1.15 "
    "[KOSUCU AVCISI]; CAM JENERATOR = savunma hasari x1.5, onarim x0.7 [CAM USTASI]",
]
cikti, blok, yapildi, vardi = [], False, 0, False
for s in t:
    if s.startswith("ZORLUK (menude"):
        blok = True; cikti.append(s); continue
    if blok and s.strip().startswith("KOLAY") and "ZOR" in s:
        vardi = "KABUS" in s
        cikti.append((s[:-12] if vardi else s) + "%12s" % "KABUS"); yapildi += 1; continue
    if blok and (s.startswith("  jenerator destegi") or s.startswith("  sebeke egrisi") or s.startswith("  kafa avi") or s.startswith("  KABUS:")):
        continue   # eski ek satirlar: yeniden yazilir
    if blok and s.startswith("  onarim: +cubuk"):
        cikti.append((s[:-12] if vardi else s) + "%12s" % kabus["onarim: +cubuk / sure / bekleme"])
        cikti.extend(ek)
        yapildi += 1; blok = False; continue
    if blok:
        ad = s.strip()
        for k, v in kabus.items():
            if ad.startswith(k):
                s = (s[:-12] if vardi else s) + "%12s" % v; yapildi += 1; break
    cikti.append(s)
io.open(yol, "w", encoding="utf-8", newline="").write("\n".join(cikti))
print("yamalanan satir:", yapildi, "(eski sutun yenilendi)" if vardi else "(ilk kez)")
