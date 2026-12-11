# -*- coding: utf-8 -*-
# 05.12: elle yazilan ceviri tablolari (sahne yazilari, veri dosyalari, ayar paneli) -> Assets/Resources/Dil/en_*.txt
# satir bicimi: turkce<TAB>ingilizce; \n alt satir. python tablo_yaz.py
import os
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Dil")

SAHNE = [
    # ayar paneli (3 sahne)
    ("AYARLAR", "SETTINGS"), ("Dürbün Hassasiyeti", "Scope Sensitivity"), ("Efekt Sesi", "Effects Volume"),
    ("Fare Hassasiyeti", "Mouse Sensitivity"), ("Genel Ses", "Master Volume"), ("Grafik Kalitesi", "Graphics Quality"),
    ("KAPAT", "CLOSE"), ("KAYDET", "SAVE"), ("Müzik", "Music"), ("Tam Ekran", "Fullscreen"), ("VARSAYILANA DÖN", "RESET TO DEFAULT"),
    ("ÇIKIŞ", "QUIT"),
    # duraklatma / oyun sonu (oyun sahneleri)
    ("<color=#8E9BA9>SÜRE</color><pos=330><color=#EAF0F5><b>00:00</b></color>", "<color=#8E9BA9>TIME</color><pos=330><color=#EAF0F5><b>00:00</b></color>"),
    ("<color=#8E9BA9>ÖLDÜRÜLEN DÜŞMAN</color><pos=330><color=#EAF0F5><b>0</b></color>", "<color=#8E9BA9>KILLS</color><pos=330><color=#EAF0F5><b>0</b></color>"),
    ("ANA MENÜ", "MAIN MENU"), ("DALGA", "WAVE"), ("DEVAM ET", "RESUME"), ("DURAKLATILDI", "PAUSED"), ("KALAN DÜŞMAN", "ENEMIES LEFT"),
    ("KAYBETTİN", "YOU LOST"), ("KAZANDIN", "YOU WIN"), ("SAVUNMA NOKTASI", "DEFENSE POINT"), ("TEKRAR OYNA", "PLAY AGAIN"),
    # ana menu: nasil oynanir, harita sec, yukleme
    ("5 dalgayı temizle. Son dalgada boss gelir. Dalga aralarında mola var (ENTER ile atlanır).",
     "Clear 5 waves. The boss arrives in the final wave. There is a break between waves (skip with ENTER)."),
    ("Ateş et / balta: savur", "Fire / axe: swing"), ("Bomba (basılı tut: nişan)", "Grenade (hold: aim)"),
    ("Dalga arası molayı atla", "Skip the break between waves"), ("Duraklat", "Pause"), ("E (basılı)", "E (hold)"),
    ("El feneri", "Flashlight"), ("GERİ", "BACK"), ("GÖREV", "MISSION"), ("HARİTA SEÇ", "SELECT MAP"), ("Hareket", "Move"),
    ("Jeneratörün yanında: onar (1 kit)", "Near a generator: repair (1 kit)"),
    ("KARANTİNA BÖLGESİNİ SAVUN", "DEFEND THE QUARANTINE ZONE"), ("KARANTİNA SOKAĞI", "QUARANTINE STREET"),
    ("Koş (dürbünde: nefes tut)", "Sprint (scoped: hold breath)"), ("Kutu al (ya da üstüne yürü)", "Pick up crate (or walk over it)"),
    ("Molada mermi, onarım kiti ve bomba kutularını topla.", "During breaks, collect ammo, repair kit and grenade crates."),
    ("NASIL OYNANIR", "HOW TO PLAY"), ("Nişan al / ağır balta", "Aim / heavy axe"), ("OYNA", "PLAY"),
    ("SAĞ TIK", "RIGHT CLICK"), ("SOL TIK", "LEFT CLICK"),
    ("Sürü kuzeyden barikata dayandı.\nKontrol noktasındaki iki jeneratörü koru.",
     "The horde has reached the northern barricade.\nProtect the two generators at the checkpoint."),
    ("Savunma sıfırlanırsa kaybedersin. Hasarlı jeneratörde E basılı tut: 1 kit harcar, az az onarır.",
     "If the defense drops to zero, you lose. Hold E at a damaged generator: uses 1 kit, repairs bit by bit."),
    ("Silah seç (5: balta)", "Select weapon (5: axe)"), ("YÜKLENİYOR", "LOADING"),
    ("Yağmur hiç dinmedi, ışıklar birer birer sönüyor.\nİki trafoyu koru.",
     "The rain never stopped; the lights are going out one by one.\nProtect the two transformers."),
    ("Zombiler jeneratörlere saldırır; hasar alan jeneratörün lambaları söner.",
     "Zombies attack the generators; a damaged generator's lights go out."),
    ("Zıpla", "Jump"),
    ("İpucu: Hasarlı jeneratörde E'ye basılı tut; her onarım bir kit harcar, kitleri kritik anlara sakla.",
     "Tip: Hold E at a damaged generator; each repair uses one kit, so save kits for critical moments."),
    ("ŞEHİR MERKEZİ", "DOWNTOWN"), ("Şarjör değiştir", "Reload"),
]

VERI = [
    # sahnedeki bilesen alanlari (SavunmaNoktasi ad / gorevMetni / savunmaEtiketi)
    ("JENERATÖR", "GENERATOR"), ("JENERATÖRLER", "GENERATORS"), ("JENERATÖRLERİ KORU", "PROTECT THE GENERATORS"),
    ("TRAFOLARI KORU", "PROTECT THE TRANSFORMERS"),
    # Data\Stage_* / Sehir_* asama adlari ve duyurular
    ("İLK TEMAS", "FIRST CONTACT"), ("KARANTİNA İHLALİ", "QUARANTINE BREACH"), ("PARAZİT SALGINI", "PARASITE OUTBREAK"),
    ("KIZIL ALARM", "RED ALERT"), ("SON SAVUNMA", "LAST STAND"),
    ("KARŞILAMA", "WELCOME PARTY"), ("ÇEVİK KUVVET", "RIOT SQUAD"), ("KAYIP DEVRİYE", "LOST PATROL"), ("KIZIL YAĞMUR", "CRIMSON RAIN"),
    ("SON DURAK", "LAST STOP"), ("KARARTMA", "BLACKOUT"),
    ("SON DALGA: CELLAT geliyor!", "FINAL WAVE: THE EXECUTIONER is coming!"),
    ("Sürü yaklaşıyor - savunma hattını tut", "The horde is approaching - hold the defense line"),
    ("Daha kalabalıklar ve daha hızlılar", "More of them, and faster"),
    ("Yeni tehdit: Parazitler - çok hızlı koşarlar", "New threat: Parasites - they run very fast"),
    ("Yeni tehdit: Balkabağı dev - el bombası kullan", "New threat: Pumpkin giant - use grenades"),
    ("Şehir sessiz değil - üç yönden geliyorlar", "The city isn't quiet - they're coming from three sides"),
    ("Zırhlı polisler: kafaya ya da kol / bacağa vur", "Armored cops: aim for the head or the limbs"),
    ("Şebeke çöktü - gölgeler karanlıkta, fenerle ara", "Grid down - shadows lurk in the dark, search with the flashlight"),
    ("Bombacı askerler: pimi çekeni uzaktan vur", "Bomber soldiers: shoot the ones pulling pins from afar"),
    ("Devler yağmurda geliyor - bombaları sakla", "Giants are coming in the rain - save your grenades"),
    ("SON DALGA: CELLAT şehre indi - sürüyle birlikte", "FINAL WAVE: THE EXECUTIONER has come to the city - with the horde"),
    # boss (enes_baba.prefab)
    ("CELLAT", "THE EXECUTIONER"), ("KARANTİNANIN İNFAZCISI", "ENFORCER OF THE QUARANTINE"), ("BÜYÜK TEHDİT", "MAJOR THREAT"),
    ("KARANTİNA BİTTİ... İNFAZ BAŞLIYOR.", "QUARANTINE IS OVER... THE EXECUTION BEGINS."),
    ("SON IŞIK DA SÖNECEK.", "THE LAST LIGHT WILL GO OUT TOO."),
    # silah adlari (SilahAdı buyuk harfle / SilahGorunenAdi)
    ("TARAMALI", "AK-47"), ("KELEŞ", "AK-47"), ("POMPALI", "SHOTGUN"), ("BALTA", "AXE"), ("MAGNUM", "MAGNUM"), ("SNIPER", "SNIPER"),
    ("Taramali", "AK-47"), ("Keles", "AK-47"), ("Pompali", "Shotgun"), ("Balta", "Axe"),
]

AYAR = [
    # SettingsManager: bolumler, dugmeler, kalite adlari, dil satiri
    ("SES", "AUDIO"), ("KONTROL", "CONTROLS"), ("TUŞLAR", "KEYS"), ("GÖRÜNTÜ", "DISPLAY"), ("DİL", "LANGUAGE"),
    ("SIFIRLA", "RESET"), ("Parlaklık", "Brightness"),
    ("ÇOK DÜŞÜK", "VERY LOW"), ("DÜŞÜK", "LOW"), ("ORTA", "MEDIUM"), ("YÜKSEK", "HIGH"), ("ÇOK YÜKSEK", "VERY HIGH"), ("ULTRA", "ULTRA"),
    ("%{0}", "{0}%"),
]


def kac(s):
    return s.replace("\\", "\\\\").replace("\t", "\\t").replace("\n", "\\n")


def yaz(ad, liste, baslik):
    os.makedirs(KOK, exist_ok=True)
    gor = {}
    for tr, en in liste:
        if tr in gor and gor[tr] != en:
            raise SystemExit("cakisma: %r" % tr)
        gor[tr] = en
    with open(os.path.join(KOK, ad), "w", encoding="utf-8", newline="\n") as f:
        f.write("# " + baslik + "\n")
        for tr, en in liste:
            f.write(kac(tr) + "\t" + kac(en) + "\n")
    print(ad, len(liste))


yaz("en_sahne.txt", SAHNE, "sahnelere kayitli yazilar (AnaMenu, KarantinaSokagi, SampleScene) - Arac_05_12_dil/tablo_yaz.py")
yaz("en_veri.txt", VERI, "veri alanlari (asama adi, duyuru, gorev, boss, silah adi) - Arac_05_12_dil/tablo_yaz.py")
yaz("en_ayar.txt", AYAR, "ayar paneli (SettingsManager) - Arac_05_12_dil/tablo_yaz.py")
