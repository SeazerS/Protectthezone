# ozet tablosu: tur2 / tur3 / tur4 drama ortalamalari + tur4 satir tablosu (rapor.json + drama json'lari). ses calmaz.
# kullanim: python ozet4.py <drama_tur2.json> <drama_tur3.json> <drama_tur4.json> <son/rapor.json> <sentez_tur2> <sentez_tur3> <sentez_tur4>
import json, sys
import numpy as np

sys.stdout.reconfigure(encoding="utf-8")
D = [json.load(open(p, encoding="utf-8")) for p in sys.argv[1:4]]
R = json.load(open(sys.argv[4], encoding="utf-8"))
sentez = sys.argv[5:8]
print("| tur | n | f0 std (yt) | f0 aralık p90-p10 (yt) | yön değişimi / sn | |Δf0| yt/sn | enerji aralığı (dB) | hız (harf/sn) | AST sentezleyici |")
print("|---|---|---|---|---|---|---|---|---|")
for ad, d, sz in zip(("tur2 Piper/MMS", "tur3 Chatterbox düz", "tur4 dramatik"), D, sentez):
    a = lambda k: np.mean([v[k] for v in d.values() if v.get(k) is not None])
    print(f"| {ad} | {len(d)} | {a('f0_std_st'):.2f} | {a('f0_aralik_st'):.2f} | {a('yon_degisim_sn'):.2f} | {a('degisim_st_sn'):.1f} | {a('enerji_aralik_db'):.1f} | {a('hiz'):.1f} | {sz} |")
print()
print("| satır | karakter | aday | ex / cfg | süre (sn) | f0 aralık (yt) | yön/sn | sentez | HF Whisper | ONNX Whisper |")
print("|---|---|---|---|---|---|---|---|---|---|")
for ad, r in R.items():
    d = r["ham"]["drama"]
    print(f"| {ad} | {r['karakter']} | #{r['secilen']} | {r['ayar']['ex']} / {r['ayar']['cfg']} | {r['sure']:.1f} | {d['f0_aralik_st']:.1f} | {d['yon_degisim_sn']:.2f} | {r['ham'].get('sentez', 0):.3f} | {'0 hata' if r['islenmis']['hata'] == 0 else 'HATA'} | {('0 hata' if r['onnx']['hata'] == 0 else 'HATA') if 'onnx' in r else '-'} |")
