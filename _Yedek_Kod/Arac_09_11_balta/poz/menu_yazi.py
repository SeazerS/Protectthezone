# AnaMenu.unity: nasil oynanir tus satirlarina balta (sadece bu dort m_text satiri degisir)
import sys
yol = sys.argv[1]
degis = {
    '  m_text: "Ate\\u015F et"\n': '  m_text: "Ate\\u015F et / balta: savur"\n',
    '  m_text: "Ni\\u015Fan al (Sniper)"\n': '  m_text: "Ni\\u015Fan al / a\\u011F\\u0131r balta"\n',
    '  m_text: 1 - 4\n': '  m_text: 1 - 5\n',
    '  m_text: "Silah se\\xE7 (fare tekerle\\u011Fi de)"\n': '  m_text: "Silah se\\xE7 (5: balta)"\n',
}
with open(yol, "r", encoding="utf-8", newline="") as f:
    satirlar = f.readlines()
say = {k: 0 for k in degis}
for i, s in enumerate(satirlar):
    anahtar = s.replace("\r\n", "\n")
    if anahtar in degis:
        son = "\r\n" if s.endswith("\r\n") else "\n"
        satirlar[i] = degis[anahtar].rstrip("\n") + son
        say[anahtar] += 1
print({k.strip(): v for k, v in say.items()})
if all(v == 1 for v in say.values()):
    with open(yol, "w", encoding="utf-8", newline="") as f:
        f.writelines(satirlar)
    print("yazildi")
else:
    print("DEGISMEDI: her satir tam bir kez bulunmali")
    sys.exit(1)
