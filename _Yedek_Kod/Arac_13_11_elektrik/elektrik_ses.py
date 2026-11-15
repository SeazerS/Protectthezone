# sebeke / onarim sesleri (sentez): Resources/Elektrik/*.wav
import numpy as np, wave, os, sys
SR = 44100
out = sys.argv[1]
os.makedirs(out, exist_ok=True)
rng = np.random.default_rng(7)

def t(n): return np.arange(n) / SR
def env_exp(n, tau): return np.exp(-t(n) / tau)
def noise(n): return rng.standard_normal(n)
def lowpass(x, fc):
    # tek kutuplu
    a = np.exp(-2 * np.pi * fc / SR)
    y = np.zeros_like(x); z = 0.0
    for i in range(len(x)):
        z = a * z + (1 - a) * x[i]; y[i] = z
    return y
def highpass(x, fc): return x - lowpass(x, fc)
def bandpass(x, lo, hi): return highpass(lowpass(x, hi), lo)
def sine(n, f, ph=0.0): return np.sin(2 * np.pi * f * t(n) + ph)
def sweep(n, f0, f1, curve=1.0):
    u = (t(n) / (n / SR)) ** curve
    f = f0 + (f1 - f0) * u
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph)
def fade(x, ms_in=2, ms_out=20):
    n = len(x); a = int(SR * ms_in / 1000); b = int(SR * ms_out / 1000)
    x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b); return x
def save(name, x, peak=0.7):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    print(name, f'{len(x)/SR:.2f} sn')

def click(n, tau=0.004, fc=6000):
    return lowpass(noise(n), fc) * env_exp(n, tau)

# 1) ampul patlamasi: kisa cat + cam tinlamasi + cizirti kuyrugu
n = int(SR * 0.55)
pop = highpass(noise(n), 900) * env_exp(n, 0.012) * 1.6
tink = sum(sine(n, f, rng.uniform(0, 6)) * env_exp(n, tau) * a for f, tau, a in [(2370, 0.09, 0.5), (3140, 0.06, 0.35), (4420, 0.04, 0.25), (5890, 0.03, 0.15)])
tink = np.concatenate([np.zeros(int(SR * 0.012)), tink])[:n]
ciz = bandpass(noise(n), 1800, 6000) * env_exp(n, 0.16) * (0.5 + 0.5 * (rng.random(n) > 0.86)) * 0.35
ciz = np.concatenate([np.zeros(int(SR * 0.03)), ciz])[:n]
thump = sine(n, 140) * env_exp(n, 0.03) * 0.6
save('sebeke_pop', fade(pop + tink + ciz + thump), 0.75)

# 2) hat kesintisi: role tiki + kisa cizirti + ugultunun sonmesi
n = int(SR * 0.5)
rele = click(n, 0.006, 4000) * 1.2 + sine(n, 210) * env_exp(n, 0.02) * 0.5
hum = (sine(n, 100) + 0.4 * sine(n, 200) + 0.2 * sine(n, 300)) * np.exp(-t(n) / 0.18) * 0.35
hum *= np.concatenate([np.ones(int(SR * 0.06)), np.linspace(1, 0, n - int(SR * 0.06))])
ciz = bandpass(noise(n), 2500, 7000) * env_exp(n, 0.05) * 0.3
ciz = np.concatenate([np.zeros(int(SR * 0.02)), ciz])[:n]
save('sebeke_kesinti', fade(rele + hum + ciz), 0.6)

# 3) hat geri geldi: role klik + yukselen ugultu + ampulun isinma titremesi + kucuk ping
n = int(SR * 0.9)
rele = click(n, 0.005, 4500) * 1.1
hum = (sweep(n, 70, 100, 0.6) + 0.35 * sweep(n, 140, 200, 0.6)) * np.minimum(1, t(n) / 0.25) * np.exp(-np.maximum(0, t(n) - 0.45) / 0.25) * 0.4
flk = bandpass(noise(n), 1500, 5000) * 0.25 * (rng.random(n) > 0.75) * np.exp(-t(n) / 0.3)
flk = np.concatenate([np.zeros(int(SR * 0.05)), flk])[:n]
ping = sine(n, 1760) * env_exp(n, 0.12) * 0.25
ping = np.concatenate([np.zeros(int(SR * 0.3)), ping])[:n]
save('sebeke_donus', fade(rele + hum + flk + ping), 0.6)

# 4) anahtar: cirçir disleri (7-10 klik) + sonunda somun sikma tok'u, uc cesit
for k in range(3):
    n = int(SR * 0.42)
    x = np.zeros(n)
    adet = 7 + k
    for i in range(adet):
        p = int(SR * (0.02 + i * 0.026 * (1 + 0.05 * k)))
        c = click(int(SR * 0.03), 0.0025, 5000 + 600 * k) * (0.7 + 0.3 * rng.random())
        x[p:p + len(c)] += c[:max(0, min(len(c), n - p))]
    p = int(SR * (0.02 + adet * 0.026 * (1 + 0.05 * k)) + SR * 0.02)
    m = int(SR * 0.2)
    tok = (sine(m, 480 + 60 * k) * env_exp(m, 0.03) + 0.6 * sine(m, 1230 + 90 * k) * env_exp(m, 0.02) + lowpass(noise(m), 3000) * env_exp(m, 0.012) * 1.5) * 0.9
    x[p:p + m] += tok[:max(0, min(m, n - p))]
    save(f'onarim_anahtar_{k + 1}', fade(x), 0.7)

# 5) onarim tamam: kapak kapanir (tok), role, motor devir alir (55->82 Hz, geri 60), kisa parlak cinlama
n = int(SR * 1.6)
kapak = (lowpass(noise(n), 1200) * env_exp(n, 0.02) * 1.5 + sine(n, 95) * env_exp(n, 0.05) * 0.8)
rele = np.concatenate([np.zeros(int(SR * 0.18)), click(n, 0.006, 4000) * 1.0])[:n]
dev = np.concatenate([np.zeros(int(SR * 0.22)), (sweep(n, 55, 82, 0.5) + 0.5 * sweep(n, 110, 164, 0.5) + 0.25 * sweep(n, 220, 328, 0.5))])[:n]
zarf = np.minimum(1, np.maximum(0, (t(n) - 0.22) / 0.3)) * np.exp(-np.maximum(0, t(n) - 0.9) / 0.35)
dev = dev * zarf * 0.45
cin = np.concatenate([np.zeros(int(SR * 0.5)), (sine(n, 1318) * env_exp(n, 0.22) + 0.5 * sine(n, 1975) * env_exp(n, 0.15)) * 0.22])[:n]
save('onarim_tamam', fade(kapak + rele + dev + cin, 2, 60), 0.72)
