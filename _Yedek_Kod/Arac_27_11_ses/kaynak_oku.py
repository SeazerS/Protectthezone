# -*- coding: utf-8 -*-
# her bicimdeki klibi 44.1 kHz mono float'a cevirir (ffmpeg; mp3 / float wav / 24 bit hepsi)
import subprocess, numpy as np
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
SR = 44100


def oku(yol, kanal=1):
    r = subprocess.run([FF, "-v", "error", "-i", yol, "-ac", str(kanal), "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    x = np.frombuffer(r.stdout, "<f4").astype(np.float64)
    return x.reshape(-1, kanal) if kanal > 1 else x
