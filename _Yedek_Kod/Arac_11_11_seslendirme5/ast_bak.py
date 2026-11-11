# verilen wav'lar icin AudioSet (AST) "Speech synthesizer", nefes ve ilk 3 etiket (islemci). ses calmaz.
# kullanim: python -I ast_bak.py <wav ...>
import os, sys
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "balta_ses"))
import ses_sinifla

sys.stdout.reconfigure(encoding="utf-8")
sin = ses_sinifla.Siniflayici()
NEFES = ("Breathing", "Gasp", "Sigh", "Cough", "Pant", "Snort", "Sniff", "Throat clearing")
for y in sys.argv[1:]:
    x, sr, _ = ses_sinifla.wav_oku(y)
    p = sin.olasilik([ses_sinifla.ozellik(x, sr)])[0]
    sz = float(p[sin.etiket.index("Speech synthesizer")]); nf = max(float(p[sin.etiket.index(e)]) for e in NEFES)
    print(f"{os.path.basename(y):44s} sentez {sz:.3f} nefes {nf:.3f} | {sin.ilk(p, 3)}")
