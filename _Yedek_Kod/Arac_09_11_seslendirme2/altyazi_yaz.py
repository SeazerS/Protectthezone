# Seslendirme.cs icindeki Altyazilar sozlugunu satirlar.py'den yeniden yazar (soylenen = yazilan). komuta satirlari.
# kullanim: python -I altyazi_yaz.py <Seslendirme.cs>
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import satirlar

yol = sys.argv[1]
t = open(yol, encoding="utf-8").read()
nl = "\r\n" if "\r\n" in t else "\n"
bas = t.index("    static readonly Dictionary<string, string> Altyazilar")
son = t.index("    };", bas) + len("    };")
govde = ["    static readonly Dictionary<string, string> Altyazilar = new Dictionary<string, string>", "    {"]
for ad, karakter, metin, hiz, ara in satirlar.SATIRLAR:
    if karakter != "komuta": continue
    govde.append('        { "%s", "%s" },' % (ad, metin.replace('"', '\\"')))
govde.append("    };")
t = t[:bas] + nl.join(govde) + t[son:]
open(yol, "w", encoding="utf-8", newline="").write(t)
print("yazildi", sum(1 for s in satirlar.SATIRLAR if s[1] == "komuta"), "alt yazi")
