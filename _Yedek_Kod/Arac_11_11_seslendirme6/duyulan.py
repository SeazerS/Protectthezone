import json, sys, os
sys.stdout.reconfigure(encoding="utf-8")
for ad in sys.argv[2:]:
    o = json.load(open(os.path.join(sys.argv[1], ad, "olcum.json"), encoding="utf-8"))
    print(ad, ":", " | ".join(f"#{n}:{r['yazi']}" for n, r in sorted(o.items(), key=lambda q: int(q[0]))))
