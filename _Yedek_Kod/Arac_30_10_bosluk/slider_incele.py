# Sahnedeki Slider bilesenlerini ve hiyerarsilerini inceler. Kullanim: slider_incele.py <sahne.unity>
import re, sys
metin = open(sys.argv[1], encoding='utf-8', errors='replace').read()
blok = {}
for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=^--- !u!|\Z)', metin, re.S | re.M):
    blok[m.group(2)] = (int(m.group(1)), m.group(4))
go = {k: (re.search(r'm_Name: (.*)', g).group(1).strip() if re.search(r'm_Name: (.*)', g) else '?') for k, (t, g) in blok.items() if t == 1}
trans = {}      # go id -> transform id
tinfo = {}
for k, (t, g) in blok.items():
    if t in (4, 224):
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', g)
        if m:
            trans[m.group(1)] = k
            tinfo[k] = dict(go=m.group(1), father=re.search(r'm_Father: \{fileID: (-?\d+)\}', g).group(1), children=re.findall(r'- \{fileID: (-?\d+)\}', (re.search(r'm_Children:(.*?)\n  m_Father', g, re.S) or re.search('()', '')).group(1)))
comps = {}      # go id -> list of (tur, script guid, blok)
for k, (t, g) in blok.items():
    if t == 114:
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', g)
        s = re.search(r'm_Script: \{fileID: \d+, guid: (\w+)', g)
        if m: comps.setdefault(m.group(1), []).append((s.group(1) if s else '?', g))
    elif t in (222, 225):
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', g)
        if m: comps.setdefault(m.group(1), []).append(('tip%d' % t, g))

SLIDER = '67db9e8f0e2ae9c40bc1e2b64352a6b4'
IMAGE = 'fe87c0e1cc204ed48ad3b37840f39efc'
CANVASGROUP_T = 225


def yol(gid):
    t = trans.get(gid)
    p = []
    while t:
        info = tinfo[t]
        p.append(go.get(info['go'], '?'))
        t = info['father'] if info['father'] != '0' else None
    return '/'.join(reversed(p))


for gid, liste in comps.items():
    for guid, g in liste:
        if guid != SLIDER:
            continue
        def alan(a):
            m = re.search(r'  ' + a + r': (.*)', g)
            return m.group(1).strip() if m else None
        def ref(a):
            m = re.search(r'  ' + a + r': \{fileID: (-?\d+)\}', g)
            if not m or m.group(1) == '0': return None
            tid = m.group(1)
            return go.get(tinfo[tid]['go'], tid) if tid in tinfo else ('graphic:' + tid)
        print('SLIDER', yol(gid))
        print('   interactable', alan('m_Interactable'), 'min', alan('m_MinValue'), 'max', alan('m_MaxValue'), 'deger', alan('m_Value'), 'tam', alan('m_WholeNumbers'), 'yon', alan('m_Direction'))
        print('   handleRect ->', ref('m_HandleRect'), ' fillRect ->', ref('m_FillRect'), ' targetGraphic', alan('m_TargetGraphic'))
        # cocuklar: raycast hedefi
        def gez(tid, d):
            info = tinfo[tid]
            ad = go.get(info['go'], '?')
            rc = []
            for guid2, g2 in comps.get(info['go'], []):
                if guid2 == IMAGE or guid2.startswith('tip'):
                    m = re.search(r'm_RaycastTarget: (\d)', g2)
                    rc.append(f"{'Image' if guid2 == IMAGE else guid2} raycast={m.group(1) if m else '?'}")
                else:
                    pass
            print('   ' * (d + 1) + f"- {ad} aktif={'?'} {', '.join(rc)}")
            for c in info['children']:
                if c in tinfo: gez(c, d + 1)
        gez(trans[gid], 0)
        # atalarda CanvasGroup
        t = trans[gid]; atalar = []
        while t:
            info = tinfo[t]
            for guid2, g2 in comps.get(info['go'], []):
                if g2.startswith('CanvasGroup') or 'm_BlocksRaycasts' in g2:
                    atalar.append((go.get(info['go']), re.search(r'm_Interactable: (\d)', g2).group(1) if re.search(r'm_Interactable: (\d)', g2) else '?', re.search(r'm_BlocksRaycasts: (\d)', g2).group(1) if re.search(r'm_BlocksRaycasts: (\d)', g2) else '?'))
            t = info['father'] if info['father'] != '0' else None
        print('   atalarda CanvasGroup:', atalar)
