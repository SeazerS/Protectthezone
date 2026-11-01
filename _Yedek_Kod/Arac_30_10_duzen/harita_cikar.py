"""Her dosya icin: eski dosyanin baslik yorumu (ilk 160 karakter) + yorumsuz dosyadaki tur / metot bildirimleri ve
eski dosyada o bildirimin hemen ustundeki yorumun ilk satiri. Kullanim: python harita_cikar.py <eski_kok> <yeni_kok> <cikti>"""
import os, re, sys

eski_kok, yeni_kok, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
TEST = {"BoslukTarama", "DusmeTest", "KaydiriciTest", "OklusyonBake", "OklusyonDene", "OklusyonTest", "PlaneGorunur", "ZombiTest",
        "KutuDokum", "ProjeDenetim", "PerfOlcum", "YeniOzellikTest", "DuyuruGorsel", "DengeTest", "DenetimBuild", "IsaretTest", "OtoTest"}
bildirim = re.compile(r"^\s*(public |private |protected |internal |static |override |virtual |abstract |readonly |partial |sealed )*"
                      r"(class|struct|enum|void|bool|int|float|string|IEnumerator|[A-Z][\w<>\[\],]*)\s+\w+\s*(\(|$|:|\{|<)")
satirlar = []
for alt in ("Script", "Editor"):
    for d, _, fs in os.walk(os.path.join(yeni_kok, alt)):
        for f in sorted(fs):
            if not f.endswith(".cs") or f[:-3] in TEST:
                continue
            yeni = os.path.join(d, f)
            rel = os.path.relpath(yeni, yeni_kok)
            eski = os.path.join(eski_kok, rel)
            el = open(eski, encoding="utf-8-sig").read().split("\n") if os.path.exists(eski) else []
            yl = open(yeni, encoding="utf-8-sig").read().split("\n")
            satirlar.append("##### " + rel.replace("\\", "/") + "  (%d satir)" % len(yl))
            bas = []
            for l in el:
                s = l.strip()
                if s.startswith("//"):
                    bas.append(s.lstrip("/ ").strip())
                elif s.startswith("using") or not s:
                    if bas and not s:
                        pass
                    continue
                else:
                    break
            if bas:
                satirlar.append("  BASLIK: " + " ".join(bas)[:220])
            # eski dosyada bildirim satiri -> ustundeki yorum
            ust = {}
            for k, l in enumerate(el):
                if bildirim.match(l) and "=" not in l.split("(")[0]:
                    j = k - 1
                    yorum = []
                    while j >= 0 and el[j].strip().startswith(("//", "[")):
                        if el[j].strip().startswith("//"):
                            yorum.insert(0, el[j].strip().lstrip("/ ").strip())
                        j -= 1
                    if yorum:
                        ust[l.strip()] = " ".join(yorum)[:150]
            for k, l in enumerate(yl):
                if bildirim.match(l) and "=" not in l.split("(")[0] and not l.strip().startswith(("return", "new ", "else")):
                    y = ust.get(l.strip(), "")
                    satirlar.append("  %4d %s%s" % (k + 1, l.strip()[:95], ("   <<" + y) if y else ""))
open(cikti, "w", encoding="utf-8").write("\n".join(satirlar))
print("yazildi", len(satirlar))
