import re, sys

path = sys.argv[1]
root_name = sys.argv[2]
txt = open(path, encoding='utf-8', errors='replace').read()
docs = re.split(r'\n--- !u!(\d+) &(-?\d+)[^\n]*\n', txt)
objs = {}
for i in range(1, len(docs) - 2, 3):
    cid, fid, body = docs[i], docs[i + 1], docs[i + 2]
    objs[fid] = (cid, body)

go_name, go_active, go_comps = {}, {}, {}
tr_parent, tr_go, go_tr, tr_children, tr_body = {}, {}, {}, {}, {}
for fid, (cid, body) in objs.items():
    if cid == '1':
        m = re.search(r'm_Name: (.*)', body)
        go_name[fid] = m.group(1).strip() if m else '?'
        a = re.search(r'm_IsActive: (\d)', body)
        go_active[fid] = a.group(1) if a else '?'
        go_comps[fid] = re.findall(r'component: \{fileID: (-?\d+)\}', body)
    elif cid in ('4', '224'):
        g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body)
        p = re.search(r'm_Father: \{fileID: (-?\d+)\}', body)
        ch = re.search(r'm_Children:\s*\n((?:\s*- \{fileID: -?\d+\}\n)*)', body)
        if g:
            tr_go[fid] = g.group(1)
            go_tr[g.group(1)] = fid
        if p:
            tr_parent[fid] = p.group(1)
        tr_children[fid] = re.findall(r'fileID: (-?\d+)', ch.group(1)) if ch else []
        tr_body[fid] = body

def rt_info(tr):
    b = tr_body.get(tr, '')
    def g(k):
        m = re.search(k + r': \{x: ([-\d.e]+), y: ([-\d.e]+)', b)
        return (m.group(1), m.group(2)) if m else None
    return 'amin=%s amax=%s pos=%s size=%s piv=%s' % (g('m_AnchorMin'), g('m_AnchorMax'), g('m_AnchoredPosition'), g('m_SizeDelta'), g('m_Pivot'))

def comp_types(gofid):
    out = []
    for c in go_comps.get(gofid, []):
        if c in objs:
            cid, body = objs[c]
            if cid == '114':
                s = re.search(r'm_Script: \{fileID: (-?\d+), guid: (\w+)', body)
                txt = re.search(r'm_text: (.*)', body)
                out.append('MB(%s)%s' % (s.group(2)[:8] if s else '?', (' text=' + txt.group(1)[:80]) if txt else ''))
            else:
                out.append('cid' + cid)
    return out

def dump(tr, depth, maxdepth):
    g = tr_go.get(tr)
    print('  ' * depth + '%s [active=%s] %s %s' % (go_name.get(g, '?'), go_active.get(g, '?'), rt_info(tr), comp_types(g)))
    if depth < maxdepth:
        for c in tr_children.get(tr, []):
            dump(c, depth + 1, maxdepth)

for gofid, n in go_name.items():
    if n == root_name:
        tr = go_tr.get(gofid)
        # path
        parts = []
        t = tr
        while t and t != '0':
            parts.append(go_name.get(tr_go.get(t), '?'))
            t = tr_parent.get(t)
        print('PATH:', '/'.join(reversed(parts)))
        dump(tr, 0, int(sys.argv[3]) if len(sys.argv) > 3 else 2)
