# AnaMenu.unity NASIL OYNANIR metinleri (YAML'daki kacisli haliyle, her biri tam 1 kez). Kullanim: menu_metin.py <sahne>
import sys

BS = chr(92)  # ters bolu - YAML "ğ" / "\xE7" kacislari


def yaml_metin(s):
    # Unity'nin cift tirnakli YAML yazimi: ASCII disi karakterler \xNN / \uNNNN
    out = []
    for ch in s:
        o = ord(ch)
        if o < 128:
            out.append(ch)
        elif o < 256:
            out.append(BS + 'x%02X' % o)
        else:
            out.append(BS + 'u%04X' % o)
    return '"' + ''.join(out) + '"'


p = sys.argv[1]
t = open(p, 'rb').read().decode('utf-8')
degisim = [
    ('m_text: ' + yaml_metin('El feneri (Karantina Sokağı)'), 'm_text: "El feneri"'),
    ('m_text: ' + yaml_metin('Silah seç'), 'm_text: ' + yaml_metin('Silah seç (fare tekerleği de)')),
    ("m_text: 'Kutu al: mermi, can kiti, bomba'", 'm_text: ' + yaml_metin('Kutu al (üstüne yürümek de olur)')),
]
for eski, yeni in degisim:
    n = t.count(eski)
    print(eski, '->', yeni, ':', n)
    assert n == 1, eski
    t = t.replace(eski, yeni)
open(p, 'wb').write(t.encode('utf-8'))
