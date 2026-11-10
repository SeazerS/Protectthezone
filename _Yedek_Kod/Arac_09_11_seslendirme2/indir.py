# model dosyalarini indirir (veri; kod calistirmaz). kullanim: python -I indir.py <hedef_klasor>
import os, sys, urllib.request, time

HEDEF = sys.argv[1]
HF = "https://huggingface.co/"
LISTE = [
    ("piper", HF + "rhasspy/piper-voices/resolve/main/tr/tr_TR/dfki/medium/tr_TR-dfki-medium.onnx"),
    ("piper", HF + "rhasspy/piper-voices/resolve/main/tr/tr_TR/dfki/medium/tr_TR-dfki-medium.onnx.json"),
    ("piper", HF + "rhasspy/piper-voices/resolve/main/tr/tr_TR/dfki/medium/MODEL_CARD"),
    ("mms", HF + "rahman777/facebook-mms-tts-tur-onnx/resolve/main/mms-tts-tur-onnx/model.onnx"),
    ("mms", HF + "rahman777/facebook-mms-tts-tur-onnx/resolve/main/mms-tts-tur-onnx/config.json"),
    ("mms", HF + "rahman777/facebook-mms-tts-tur-onnx/resolve/main/mms-tts-tur-onnx/vocab.json"),
    ("mms", HF + "rahman777/facebook-mms-tts-tur-onnx/resolve/main/mms-tts-tur-onnx/tokenizer_config.json"),
    ("mms", HF + "rahman777/facebook-mms-tts-tur-onnx/resolve/main/mms-tts-tur-onnx/mms_tts_export.json"),
    ("whisper", HF + "onnx-community/whisper-large-v3-turbo/resolve/main/onnx/encoder_model_int8.onnx"),
    ("whisper", HF + "onnx-community/whisper-large-v3-turbo/resolve/main/onnx/decoder_model_int8.onnx"),
    ("whisper", HF + "onnx-community/whisper-large-v3-turbo/resolve/main/tokenizer.json"),
    ("whisper", HF + "onnx-community/whisper-large-v3-turbo/resolve/main/config.json"),
    ("whisper", HF + "onnx-community/whisper-large-v3-turbo/resolve/main/generation_config.json"),
    ("whisper", HF + "onnx-community/whisper-large-v3-turbo/resolve/main/preprocessor_config.json"),
]
secim = set(sys.argv[2:]) if len(sys.argv) > 2 else None
for klasor, url in LISTE:
    if secim and klasor not in secim:
        continue
    d = os.path.join(HEDEF, klasor); os.makedirs(d, exist_ok=True)
    yol = os.path.join(d, url.rsplit("/", 1)[1])
    if os.path.exists(yol) and os.path.getsize(yol) > 0:
        print("var", yol, os.path.getsize(yol)); continue
    t = time.time()
    istek = urllib.request.Request(url, headers={"User-Agent": "python-urllib"})
    with urllib.request.urlopen(istek, timeout=120) as r, open(yol + ".part", "wb") as f:
        while True:
            b = r.read(1 << 20)
            if not b: break
            f.write(b)
    os.replace(yol + ".part", yol)
    print("indi", yol, os.path.getsize(yol), "%.1f sn" % (time.time() - t), flush=True)
