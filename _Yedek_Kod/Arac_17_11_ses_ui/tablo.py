import csv, os
s = list(csv.DictReader(open('ses_olcum.csv', encoding='utf-8')))
s.sort(key=lambda r: (os.path.dirname(r['dosya']), float(r['rms_dBFS'])))
son = None
for r in s:
    k = os.path.dirname(r['dosya'])
    if k != son:
        print('==', k); son = k
    print('  %-44s %5ss %sk tepe %6s rms %6s' % (os.path.basename(r['dosya'])[:44], r['sure_sn'], r['kanal'], r['tepe_dBFS'], r['rms_dBFS']))
