import csv, sys
from PIL import Image, ImageDraw
kaynak, cikti = sys.argv[1], sys.argv[2]
rows=[r for r in csv.DictReader(open(kaynak, encoding='utf-8-sig'), delimiter='\t')]
f=lambda v: float(v.replace(',','.'))
W,H=1600,600; img=Image.new('RGB',(W,H),(18,20,24)); d=ImageDraw.Draw(img)
k0=int(rows[0]['kare']); k1=int(rows[-1]['kare'])
def X(k): return int((k-k0)/(k1-k0)*(W-20))+10
def Y(v,lo,hi,top,h): return int(top+h-(v-lo)/(hi-lo)*h)
renk=[(255,175,31),(90,200,255),(140,255,140),(255,110,110)]
def n(v): v=f(v); return v-360 if v>180 else v
for i in range(1,len(rows)):
    a,b=rows[i-1],rows[i]; s=int(b['silah'])
    c=renk[s] if s>=0 else (120,120,120)
    xa,xb=X(int(a['kare'])),X(int(b['kare']))
    d.line([(xa,Y(-f(a['egim']),-13,1,10,260)),(xb,Y(-f(b['egim']),-13,1,10,260))],fill=c,width=2)
    d.line([(xa,Y(-n(a['silahDonusX']),-2,10,300,140)),(xb,Y(-n(b['silahDonusX']),-2,10,300,140))],fill=c,width=2)
    d.line([(xa,Y(-f(a['silahZ']),-0.4,-0.2,460,130)),(xb,Y(-f(b['silahZ']),-0.4,-0.2,460,130))],fill=c,width=2)
d.text((12,12),'nisan (yukari = kalkis), derece  turuncu AK, mavi pompali, yesil magnum, kirmizi sniper',fill=(220,220,220)); d.text((12,302),'silah namlu kalkisi (derece)',fill=(220,220,220)); d.text((12,462),'silah geri itme (z)',fill=(220,220,220))
img.save(cikti)
for s in range(4):
    e=[f(r['egim']) for r in rows if r['silah']==str(s)]
    if e: print('silah',s,'egim baslangic',e[0],'en yuksek nisan (min egim)',round(min(e),2),'son',round(e[-1],2))
