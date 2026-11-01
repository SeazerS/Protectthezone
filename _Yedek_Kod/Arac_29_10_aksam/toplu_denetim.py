# Verilen klasorlerdeki tum .prefab/.unity/.asset/.controller/.mat dosyalarinda cozulemeyen guid ve kayip script ozeti.
# Kullanim: python -I toplu_denetim.py <kok> klasor1 [klasor2 ...]
import sys, os, re, collections

kok = sys.argv[1]
klasorler = sys.argv[2:]
guid_yol = {}
for ana in ('Assets', os.path.join('Library', 'PackageCache'), 'Packages'):
    for r, _, ds in os.walk(os.path.join(kok, ana)):
        for d in ds:
            if d.endswith('.meta'):
                try:
                    g = re.search(r'guid: (\w+)', open(os.path.join(r, d), encoding='utf-8', errors='replace').read(600))
                except OSError:
                    continue
                if g:
                    guid_yol[g.group(1)] = os.path.relpath(os.path.join(r, d), kok)[:-5].replace('\\', '/')

UZ = ('.prefab', '.unity', '.asset', '.controller', '.mat', '.overrideController', '.mixer')
for kl in klasorler:
    for r, _, ds in os.walk(os.path.join(kok, kl)):
        for d in ds:
            if not d.endswith(UZ):
                continue
            p = os.path.join(r, d)
            try:
                t = open(p, encoding='utf-8', errors='replace').read()
            except OSError:
                continue
            if not t.startswith('%YAML'):
                continue
            eksik = collections.Counter()
            for m in re.finditer(r'\{fileID: (-?\d+), guid: (\w{32}), type: (\d)\}', t):
                gu = m.group(2)
                if gu.startswith('0000000000000000') or gu in guid_yol:
                    continue
                eksik[gu] += 1
            bos_script = len(re.findall(r'm_Script: \{fileID: 0\}', t))
            if eksik or bos_script:
                print(os.path.relpath(p, kok), '| bos script:', bos_script, '| kayip guid:', dict(eksik))
