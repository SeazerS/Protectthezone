import io
yol = "sim9.py"
s = io.open(yol, encoding="utf-8").read()
eski_zor = '''"ZOR":   dict(adet=1.2, guclu=1.05, dogum=0.9, azami=1.05, can=1.06, hiz=1.03, hasar=1.05, kutuMermi=0.85, kutuAraligi=1.15, kitAraligi=1.2,
               bombaAraligi=1.2, basMermi=0.85, basBomba=0, bossCan=1.0, bossBomba=0.9, devBomba=1, cagri=[3,4,5,2], cagriAraligi=28, yanki=0.28,'''
yeni_zor = '''"ZOR":   dict(adet=1.2, guclu=1.05, dogum=0.9, azami=1.05, can=1.06, hiz=1.03, hasar=1.05, kutuMermi=0.95, kutuAraligi=1.1, kitAraligi=1.1,
               bombaAraligi=1.1, basMermi=0.95, basBomba=0, bossCan=1.0, bossBomba=0.9, devBomba=1, cagri=[3,4,5,2], cagriAraligi=26, yanki=0.28,'''
eski_kab = '''"KABUS": dict(adet=1.3, guclu=1.05, dogum=0.88, azami=1.05, can=1.08, hiz=1.05, hasar=1.05, kutuMermi=0.8, kutuAraligi=1.25, kitAraligi=1.3,
               bombaAraligi=1.3, basMermi=0.8, basBomba=-1, bossCan=1.0, bossBomba=0.8, devBomba=0.9, cagri=[3,5,6,2], cagriAraligi=26, yanki=0.2,'''
yeni_kab = '''"KABUS": dict(adet=1.3, guclu=1.05, dogum=0.88, azami=1.05, can=1.08, hiz=1.05, hasar=1.12, kutuMermi=0.85, kutuAraligi=1.2, kitAraligi=1.25,
               bombaAraligi=1.25, basMermi=0.85, basBomba=-1, bossCan=1.12, bossBomba=0.8, devBomba=0.9, cagri=[3,5,6,3], cagriAraligi=26, yanki=0.2,'''
assert eski_zor in s and eski_kab in s
s = s.replace(eski_zor, yeni_zor).replace(eski_kab, yeni_kab)
s = s.replace("# 24.11 sim9 = sim8", "# 24.11 aksam: Z sozlugu Zorluk.cs ile esit (ZOR kitlik hafif + cagri 26; KABUS hasar / boss 1.12, cagri 3)\n# 24.11 sim9 = sim8", 1)
io.open(yol, "w", encoding="utf-8").write(s)
print("ok")
