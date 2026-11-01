# C# dosyasinda yorum/metin disinda ASCII olmayan karakter (yanlislikla Kiril harf vb.) var mi.
import re, sys

for yol in sys.argv[1:]:
    for i, l in enumerate(open(yol, encoding='utf-8').read().splitlines(), 1):
        kod = l.split('//')[0]
        kod = re.sub(r'"(?:[^"\\]|\\.)*"', '""', kod)
        for m in re.finditer(r'[^\x00-\x7f]', kod):
            print(f'{yol}:{i}: {m.group()!r} U+{ord(m.group()):04X}  {l.strip()[:90]}')
print('kontrol bitti')
