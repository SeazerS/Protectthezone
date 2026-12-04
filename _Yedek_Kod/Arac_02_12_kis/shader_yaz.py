# -*- coding: utf-8 -*-
# URP 14 Lit.shader'dan "Karantina/Karli Lit": ayni gecisler, yalniz ileri gecisin parcasi KarliIleri.hlsl'deki KarliPassFragment.
# python shader_yaz.py <proje kok>
import io, os, sys
kok = sys.argv[1]
kaynak = os.path.join(kok, "Library", "PackageCache", "com.unity.render-pipelines.universal@14.0.12", "Shaders", "Lit.shader")
s = io.open(kaynak, "r", encoding="utf-8").read()
s = s.replace('Shader "Universal Render Pipeline/Lit"', 'Shader "Karantina/Karli Lit"', 1)
eski = '            #pragma fragment LitPassFragment\n'
assert s.count(eski) == 1
s = s.replace(eski, '            #pragma fragment KarliPassFragment\n', 1)
eski = '            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"\n'
assert s.count(eski) == 1
s = s.replace(eski, eski + '            #include "Assets/Material/Shader/KarliIleri.hlsl"\n', 1)
bas = ("// 02.12 kis: URP 14.0.12 Lit.shader'in kopyasi (_Yedek_Kod\\Arac_02_12_kis\\shader_yaz.py uretti); tek fark ileri geciste\n"
       "// kar ortusu (KarliIleri.hlsl). Sehir kis modunda (YagmurluHava.kis) ortam malzemelerinin karli kopyalari bunu kullanir.\n")
s = bas + s.replace("\r\n", "\n")
hedef = os.path.join(kok, "Assets", "Material", "Shader", "KarliLit.shader")
io.open(hedef, "w", encoding="utf-8", newline="\n").write(s)
print("yazildi", hedef, len(s))
