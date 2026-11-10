# Turkce metin -> espeak-ng (tr) IPA fonemleri; Piper tr_TR-dfki modeli espeak ciktisiyla egitildigi icin
# espeak-ng dictsource/tr_rules, tr_list ve phsource/ph_turkish kurallari elle aktarildi:
#  harf kurallari (c/ç/g/ğ/l/r/çift unsuz), ek kurallari (vurgusuz ekler %), unlu alofonlari (i->ɪ, e->ɛ/æ, o->ɔ, u->ʊ, ü->ø),
#  vurgu: kelimenin son unlusu; vurgusuz (%) ekin onundeki unluye kayar; islev kelimeleri vurgusuz. IPA: ipa1 tablosu.
import re

UNLU = set("aeıioöuüâîôû")
ARKA = set("ıaou")                    # L02
ON = set("ieöüîâôû")                  # L03
OTUMSUZ = set("çfhkpqsşt")            # L01

# vurgusuz islev kelimeleri (tr_list $u)
VURGUSUZ = {"ve", "yoksa", "veya", "ki", "mı", "mi", "mu", "mü", "bu", "şu", "ben", "sen", "o", "siz", "biz",
            "bir", "da", "de", "ta", "te", "ile"}

# ek kurallari: (ek, fonemler, on kosul) ; on kosul '@' = ekin onunde unlu olmali, 'L01' = onunde otumsuz unsuz
# fonem dizisinde '%' sonraki unluyu vurgusuz yapar
EKLER = [
    ("acakmış", "adZakm%@S", "@"), ("ecekmiş", "edZekm%iS", "@"), ("yacakmış", "jadZakm%@S", ""), ("yecekmiş", "jedZekm%iS", ""),
    ("acak", "adZak", "@"), ("ecek", "edZek", "@"), ("ayım", "aj@m", "@"), ("alım", "aL@m", "@"), ("asın", "as@n", "@"),
    ("eyim", "ejim", "@"), ("elim", "elim", "@"), ("esin", "esin", "@"),
    ("ınız", "%@n@z", "@"), ("iniz", "%iniz", "@"), ("unuz", "%unuz", "@"), ("ünüz", "%ynyz", "@"),
    ("ıyor", "@j%oR", "@"), ("iyor", "ij%oR", "@"), ("uyor", "uj%oR", "@"), ("üyor", "yj%oR", "@"),
    ("ım", "%@m", "@"), ("im", "%im", "@"), ("um", "%um", "@"), ("üm", "%ym", "@"),
    ("ız", "%@z", "@"), ("iz", "%iz", "@"), ("uz", "%uz", "@"), ("üz", "%yz", "@"),
    ("ın", "@n", "@"), ("in", "in", "@"), ("un", "un", "@"), ("ün", "yn", "@"),
    ("ce", "dZ%E", ""), ("çe", "tS%E", ""), ("ken", "%cen", ""), ("yken", "jc%en", ""),
    ("da", "da", ""), ("de", "de", ""), ("dan", "dan", ""), ("den", "den", ""),
    ("dim", "dim", ""), ("dik", "dik", ""), ("din", "din", ""), ("diniz", "diniz", ""), ("di", "di", ""), ("diler", "dileR", ""),
    ("dım", "d@m", ""), ("dık", "d@k", ""), ("dın", "d@n", ""), ("dınız", "d@n@z", ""), ("dı", "d@", ""), ("dılar", "d@LaR", ""),
    ("dum", "dum", ""), ("duk", "duk", ""), ("dun", "dun", ""), ("dunuz", "dunuz", ""), ("du", "du", ""), ("dular", "duLaR", ""),
    ("düm", "dym", ""), ("dük", "dyk", ""), ("dün", "dyn", ""), ("dünüz", "dynyz", ""), ("dü", "dy", ""), ("düler", "dyleR", ""),
    ("dir", "%diR", ""), ("dır", "%d@R", ""), ("dur", "%duR", ""), ("dür", "%dyR", ""),
    ("la", "%La", ""), ("le", "%le", ""), ("lar", "LaR", ""), ("ler", "leR", ""),
    ("li", "li", ""), ("lı", "L@", ""), ("lu", "Lu", ""), ("lü", "ly", ""),
    ("lik", "lik", ""), ("lık", "L@k", ""), ("luk", "Luk", ""), ("lük", "lyk", ""),
    # -ma/-me olumsuzluk eki cikarildi: isimlerde (savunma, deneme) vurguyu bozuyordu; metinlerde olumsuz fiil yok
    ("nin", "nin", ""), ("nın", "n@n", ""), ("nun", "nun", ""), ("nün", "nyn", ""),
    ("ra", "%Ra", ""), ("re", "%Re", ""),
    ("sınız", "%s@n@z", ""), ("siniz", "%siniz", ""), ("sunuz", "%sunuz", ""), ("sünüz", "%synyz", ""),
    ("sam", "%sam", ""), ("sak", "%sak", ""), ("san", "%san", ""), ("sanız", "%san@z", ""), ("sa", "%sa", ""),
    ("sem", "%sem", ""), ("sek", "%sek", ""), ("sen", "%sen", ""), ("seniz", "%seniz", ""), ("se", "%se", ""),
    ("ta", "ta", ""), ("te", "te", ""), ("tan", "tan", ""), ("ten", "ten", ""),
    ("tir", "%tiR", "L01"), ("tır", "%t@R", "L01"), ("tur", "%tuR", "L01"), ("tür", "%tyR", "L01"),
    ("ya", "ja", ""), ("ye", "je", ""), ("yi", "ji", ""), ("yı", "j@", ""), ("yu", "ju", ""), ("yü", "jy", ""),
    ("yim", "%jim", ""), ("yım", "%j@m", ""), ("yum", "%jum", ""), ("yüm", "%jym", ""),
    ("yiz", "%jiz", ""), ("yız", "%j@z", ""), ("yuz", "%juz", ""), ("yüz", "%jyz", ""),
    ("yiniz", "%jiniz", ""), ("yınız", "%j@n@z", ""), ("yunuz", "%junuz", ""), ("yünüz", "%jynyz", ""),
    ("yla", "%jLa", ""), ("yle", "%jle", ""),
    ("yacak", "jadZak", ""), ("yecek", "jedZek", ""),
    ("yayım", "jaj@m", ""), ("yalım", "jaL@m", ""), ("yasın", "jas@n", ""), ("yeyim", "jejim", ""), ("yelim", "jelim", ""), ("yesin", "jesin", ""),
    ("a", "a", "@"), ("e", "e", "@"), ("ı", "@", "@"), ("i", "i", "@"), ("u", "u", "@"), ("ü", "y", "@"),
]
EKLER.sort(key=lambda e: -len(e[0]))

# fonem anlami (espeak ipa1 + ph_turkish ipa)
IPA = {"a": "a", "e": "e", "E": "ɛ", "&": "æ", "i": "i", "I": "ɪ", "y": "y", "Y": "ø", "u": "u", "U": "ʊ", "o": "o", "O": "ɔ",
       "W": "œ", "@": "ɯ", ":": "ː", "b": "b", "c": "c", "d": "d", "f": "f", "g": "ɡ", "J": "ɟ", "h": "h", "j": "j",
       "k": "k", "l": "l", "L": "ɫ", "m": "m", "n": "n", "p": "p", "R": "r", "*": "ɾ", "s": "s", "S": "ʃ", "t": "t",
       "v": "v", "z": "z", "Z": "ʒ", "Q": "ɣ", "dZ": "dʒ", "tS": "tʃ", "w": "w", "x": "x", "N": "ŋ"}
UNLU_F = set("aeE&iIyYuUoOW@")
NAZAL = {"m", "n", "N"}
RHOTIK = {"R", "*", "r"}


def kucuk(s):
    return s.replace("İ", "i").replace("I", "ı").lower()


def harfler(kelime, bas, son):
    """kelime[bas:son] harflerini varsayilan kurallarla fonemlere cevirir (komsuluk icin tum kelime gorulur)."""
    f = []
    i = bas
    w = kelime
    n = len(w)
    while i < son:
        h = w[i]
        onceki = w[i - 1] if i > 0 else ""
        sonraki = w[i + 1] if i + 1 < n else ""
        if h in "bcçdgkpt" and sonraki == h and i + 1 < son:
            f += [{"c": "dZ", "ç": "tS"}.get(h, h), ":"]; i += 2; continue
        if h in "aâ": f.append("a")
        elif h == "b": f.append("b")
        elif h == "c": f.append("dZ")
        elif h == "ç": f.append("tS")
        elif h == "d": f.append("d")
        elif h == "e": f.append("e")
        elif h == "f": f.append("f")
        elif h == "g":
            f.append("J" if (sonraki in ON) or (onceki in ON and sonraki and sonraki not in UNLU) else "g")
        elif h == "ğ":
            if onceki in ("i", "e"): f.append("j")
            elif onceki in UNLU:
                f.append(":")
                if sonraki == onceki and onceki in "aouöü" and i + 1 < son: i += 1   # ağa -> a:
            else: f.append("Q")
        elif h == "h": f.append("h")
        elif h == "ı": f.append("@")
        elif h in "iî": f.append("i")
        elif h == "j": f.append("Z")
        elif h == "k": f.append("k")
        elif h == "l":
            f.append("L" if (sonraki in ARKA) or (onceki in ARKA and sonraki and sonraki not in UNLU) else "l")
        elif h == "m": f.append("m")
        elif h == "n": f.append("n")
        elif h in "oô": f.append("o")
        elif h == "ö": f.append("W")
        elif h == "p": f.append("p")
        elif h == "q": f.append("k")
        elif h == "r":
            f.append("*" if ((onceki in UNLU or onceki == "ğ") and sonraki in UNLU) else "R")
        elif h == "s": f.append("s")
        elif h == "ş": f.append("S")
        elif h == "t": f.append("t")
        elif h in "uû": f.append("u")
        elif h == "ü": f.append("y")
        elif h == "v": f.append("v")
        elif h == "w": f.append("w")
        elif h == "x": f += ["k", "s"]
        elif h == "y": f.append("j")
        elif h == "z": f.append("z")
        i += 1
    return f


def ek_fonem(dizi):
    """'adZakm%@S' -> ['a','dZ','a','k','m','%','@','S']"""
    f = []; i = 0
    while i < len(dizi):
        if dizi[i:i + 2] in ("dZ", "tS"): f.append(dizi[i:i + 2]); i += 2
        else: f.append(dizi[i]); i += 1
    return f


# vurgusu ilk hecede olan kelimeler (Turkcede zarflar / kalip sozler): vurgulanacak unlu sirasi
ILK_HECE = {"hemen": 0, "şimdi": 0, "belki": 0, "nerede": 0, "yarın": 0, "ancak": 0, "sonra": 0}


def kelime_fonem(w):
    """kelime -> fonem listesi ('%' isaretleri dahil)"""
    if w in VURGUSUZ:
        return ["%"] + harfler(w, 0, len(w)), True
    if w in ILK_HECE:
        f = harfler(w, 0, len(w))
        # ilk unluden sonraki unluyu vurgusuz isaretle -> vurgu ilk heceye
        unlu = [i for i, p in enumerate(f) if p in UNLU_F]
        if len(unlu) > 1: f.insert(unlu[1], "%")
        return f, False
    ekler = []
    govde = w
    while True:
        bulundu = False
        for ek, fon, kosul in EKLER:
            if len(govde) <= len(ek) or not govde.endswith(ek): continue
            on = govde[:-len(ek)]
            yor = ek.endswith("yor")
            # govde en az 3 harf (ihlali -> ihla -> ih gibi asiri soymayi onler); -iyor ailesi ve -ce kisa govdede de (geliyor, önce)
            en_az = 2 if (yor or ek in ("ce", "çe", "ken")) else 3
            if not any(c in UNLU for c in on) or len(on) < en_az: continue
            # kisilik ekleri (-im / -iz / -ınız) kisa govdede kelimenin kendisidir: temiz, deniz
            if kosul == "@" and fon.startswith("%") and len(on) < 4: continue
            # vurgusuz ek sadece en distaki ek olabilir (çıldır-dı'daki -dır ek degil; devre-de'deki -re ek degil)
            if fon.startswith("%") or "%" in fon:
                if ekler and not yor: continue
            if kosul == "@" and not any(c in UNLU for c in on): continue
            if kosul == "L01" and on[-1] not in OTUMSUZ: continue
            ekler.insert(0, (len(on), fon)); govde = on; bulundu = True
            break
        if not bulundu: break
    f = harfler(w, 0, len(govde))
    for bas, fon in ekler:
        f += ek_fonem(fon)
    # ekin ilk harfi govdeyle komsulukta degisebilir (r arada, l arka unlu): ek fonemleri harf kuralina gore duzelt
    return f, False


def alofon(kelimeler):
    """ph_turkish unlu kurallari + R->* (kelimeler arasi). kelimeler: [[fonem...], ...] ('%' isaretli)"""
    sonuc = []
    for k in kelimeler:
        ff = [p for p in k if p != "%"]
        vurgusuz = set()
        j = 0
        for p in k:
            if p == "%": vurgusuz.add(j)
            else: j += 1
        # '%' bir sonraki unluyu isaretler
        isaret = set()
        for idx in sorted(vurgusuz):
            for t in range(idx, len(ff)):
                if ff[t] in UNLU_F: isaret.add(t); break
        unluler = [t for t, p in enumerate(ff) if p in UNLU_F]
        son_unlu = unluler[-1] if unluler else -1

        def sonraki(t, kac=1):
            # ':' uzatma sayilmaz
            s = t
            for _ in range(kac):
                s += 1
                while s < len(ff) and ff[s] == ":": s += 1
            return ff[s] if s < len(ff) else None   # None = kelime sonu (duraklama)

        def kelime_sonu_mu(t):
            s = t + 1
            while s < len(ff) and ff[s] == ":": s += 1
            return s == len(ff) - 1 and s < len(ff)

        yeni = ff[:]
        for t, p in enumerate(ff):
            n1, n2 = sonraki(t), sonraki(t, 2)
            unsuz1 = n1 is None or n1 not in UNLU_F
            unsuz2 = n2 is None or n2 not in UNLU_F
            if p in ("i", "y", "u", "o"):
                if t == son_unlu or (unsuz1 and unsuz2):
                    yeni[t] = {"i": "I", "y": "Y", "u": "U", "o": "O"}[p]
            elif p == "e":
                if (kelime_sonu_mu(t) or unsuz2) and n1 in (RHOTIK | NAZAL | {"l", "L"}):
                    yeni[t] = "&"
                elif t == son_unlu or (unsuz1 and unsuz2):
                    yeni[t] = "E"
        sonuc.append((yeni, isaret, k and k[0] == "%" and all(i in isaret for i in unluler)))
    return sonuc


def cumle_ipa(metin):
    """bir cumle (son noktalama dahil) -> piper fonem dizisi (espeak IPA)"""
    parcalar = re.findall(r"[A-Za-zÇĞİÖŞÜçğıöşüâîôûÂÎÔÛ']+|[.,!?;:]", metin)
    kelimeler, noktalama = [], []
    for p in parcalar:
        if p in ".,!?;:":
            if noktalama: noktalama[-1] += p
            continue
        w = kucuk(p).replace("'", "")
        f, vurgusuz_kelime = kelime_fonem(w)
        kelimeler.append(f); noktalama.append("")
    al = alofon(kelimeler)
    # R -> * : onceki ve sonraki fonem unlu (kelime sinirini da asar)
    duz = []
    for ki, (ff, isaret, vk) in enumerate(al):
        for t, p in enumerate(ff): duz.append([ki, t, p])
    for z in range(len(duz)):
        if duz[z][2] == "R":
            a = duz[z - 1][2] if z > 0 else None
            b = duz[z + 1][2] if z + 1 < len(duz) else None
            # noktalama varsa kelime arasi gecis yok
            if a in UNLU_F and b in UNLU_F and not (duz[z + 1][0] != duz[z][0] and noktalama[duz[z][0]]):
                duz[z][2] = "*"
    for ki, t, p in duz: al[ki][0][t] = p
    cikti = []
    for ki, (ff, isaret, vk) in enumerate(al):
        unluler = [t for t, p in enumerate(ff) if p in UNLU_F]
        vurgu = None
        if unluler and not vk:
            ilk_vurgusuz = min([t for t in isaret], default=None)
            adaylar = [t for t in unluler if ilk_vurgusuz is None or t < ilk_vurgusuz]
            vurgu = adaylar[-1] if adaylar else unluler[-1]
        s = ""
        for t, p in enumerate(ff):
            if t == vurgu: s += "ˈ"
            s += IPA[p]
        cikti.append(s + noktalama[ki])
    return " ".join(cikti)


if __name__ == "__main__":
    import sys
    sys.stdout.reconfigure(encoding="utf-8")
    for m in sys.argv[1:]:
        print(m, "->", cumle_ipa(m))
