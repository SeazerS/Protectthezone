# kaybedilen dalgada ne bitiyor: cubuk mu, mermi mi, boss ne kadar canla, kac zombi kaldi. python teshis8.py <paket> <beceri> <dalga 1-6> [n]
import sys, random
import sim8 as S
import adaylar8 as A

paket, beceri, wi = sys.argv[1], float(sys.argv[2]), int(sys.argv[3]) - 1
n = int(sys.argv[4]) if len(sys.argv) > 4 else 100
ad = next(a for a in A.PAKETLER if a.split()[0] == paket)
t = A.uygula(A.PAKETLER[ad])
rnd = random.Random(11)
kayip = []; gecen = []
orig = S.Oyun.dalga
for i in range(n):
    o = S.Oyun("sehir", t, "ORTA", beceri, rnd)
    o.kutular = None
    ok, sure = o.dalga(wi, mola=True)
    (gecen if ok else kayip).append((sure, o.bar, dict(o.mermi), o.bomba, o.kit))
print(f"{ad} beceri {beceri} dalga {wi+1}: gecme %{len(gecen)*100/n:.0f}")
if kayip:
    import statistics as st
    print("  kayip: ort sure %.0f sn, keles %.0f, pompali %.0f, magnum %.0f, sniper %.0f, bomba %.1f, kit %.1f" % (
        st.mean(k[0] for k in kayip), st.mean(k[2]['ak'] for k in kayip), st.mean(k[2]['pompali'] for k in kayip), st.mean(k[2]['magnum'] for k in kayip),
        st.mean(k[2]['sniper'] for k in kayip), st.mean(k[3] for k in kayip), st.mean(k[4] for k in kayip)))
    print("  mermisi bitmis kayip: %d / %d" % (sum(1 for k in kayip if k[2]['ak'] < 5 and k[2]['magnum'] < 3 and k[2]['sniper'] < 2), len(kayip)))
if gecen:
    print("  gecen: ort sure %.0f sn, kalan cubuk %.2f" % (sum(g[0] for g in gecen) / len(gecen), sum(g[1] for g in gecen) / len(gecen)))
# tek iz
o = S.Oyun("sehir", t, "ORTA", beceri, random.Random(5), kayit=True); o.kutular = None
print(o.dalga(wi))
