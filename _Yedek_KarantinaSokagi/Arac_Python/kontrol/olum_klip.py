# Zombi Animator'larindaki "Death" durumunun klibi ve FBX ice aktarma ayarlari (dongu, koke pisirme).
# Kullanim: olum_klip.py <proje_kok>
import sys, os, re

kok = sys.argv[1]
guid_yol = {}
for r, _, ds in os.walk(os.path.join(kok, 'Assets')):
    for d in ds:
        if d.endswith('.meta'):
            try:
                g = re.search(r'guid: (\w+)', open(os.path.join(r, d), encoding='utf-8', errors='replace').read(600))
            except OSError:
                continue
            if g:
                guid_yol[g.group(1)] = os.path.join(r, d)[:-5]

for ctrl in ['Cop/Cop', 'Soldier/Soldier', 'Woman/Woman', 'LilGirl/Girl', 'Ghost/Ghost', 'Hulk/Hulk']:
    yol = os.path.join(kok, 'Assets', 'Animasyon', *ctrl.split('/')) + '.controller'
    t = open(yol, encoding='utf-8').read()
    for m in re.finditer(r'--- !u!1102 &(-?\d+)\nAnimatorState:(.*?)(?=\n--- !u!|\Z)', t, re.S):
        g = m.group(2)
        ad = re.search(r'm_Name: (.*)', g).group(1).strip()
        if ad != 'Death':
            continue
        mot = re.search(r'm_Motion: \{fileID: (-?\d+), guid: (\w+)', g)
        hiz = re.search(r'm_Speed: (\S+)', g).group(1)
        cikis = len(re.findall(r'- \{fileID', re.search(r'm_Transitions:(.*?)\n  m_StateMachineBehaviours', g, re.S).group(1)))
        dosya = guid_yol.get(mot.group(2), '?') if mot else '?'
        print(f'{ctrl}: Death -> {os.path.relpath(dosya, kok) if dosya != "?" else "?"} (fileID {mot.group(1) if mot else "-"}), hiz {hiz}, cikis gecisi {cikis}')
        if dosya.lower().endswith('.fbx') and os.path.exists(dosya + '.meta'):
            mt = open(dosya + '.meta', encoding='utf-8', errors='replace').read()
            for c in re.finditer(r'- serializedVersion: \d+\n\s+name: (.*?)\n(.*?)(?=\n\s+- serializedVersion: \d+\n\s+name:|\n\s+isReadable|\Z)', mt, re.S):
                ayar = {k: re.search(k + r': (\S+)', c.group(2)).group(1) for k in
                        ('loopTime', 'lockRootRotation', 'lockRootHeightY', 'lockRootPositionXZ', 'keepOriginalOrientation', 'keepOriginalPositionY', 'heightFromFeet', 'firstFrame', 'lastFrame')
                        if re.search(k + r': (\S+)', c.group(2))}
                print(f'      klip "{c.group(1).strip()}": {ayar}')
        elif dosya.lower().endswith('.anim'):
            at = open(dosya, encoding='utf-8', errors='replace').read()
            ayar = {k: re.search(k + r': (\S+)', at).group(1) for k in ('m_LoopTime', 'm_LoopBlendOrientation', 'm_LoopBlendPositionY', 'm_KeepOriginalOrientation', 'm_KeepOriginalPositionY', 'm_HeightFromFeet', 'm_StopTime') if re.search(k + r': (\S+)', at)}
            print(f'      .anim: {ayar}')
