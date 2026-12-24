# Dibujos de Raul hechos a mano por codigo: el estampado de la sudadera y la tela del panuelo. python dibujos_raul.py
import os,numpy as np; from PIL import Image,ImageDraw,ImageFont,ImageFilter
AQ=os.path.dirname(os.path.abspath(__file__))+"/o/"; F="C:/Windows/Fonts/arialbd.ttf"
def curva_cerrada(P,n=14):
    P=np.array(P,float); m=len(P); R=[]
    for i in range(m):
        a,b,c,d=P[i-1],P[i],P[(i+1)%m],P[(i+2)%m]
        for t in np.linspace(0,1,n,endpoint=False): R.append(tuple(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3)))
    return R
def estampa():
    """el monstruo de un solo ojo en la optica: cartel de letras, medico de bata blanca y ojo naranja"""
    W,H=1420,1020; E=2; I=Image.new("RGBA",(W*E,H*E),(0,0,0,0)); d=ImageDraw.Draw(I); k=lambda L: [(x*E,y*E) for x,y in L]; tela=(38,39,41,255); gris=(98,100,104,255); medio=(74,76,80,255)
    cx,cy,rx,ry=860,500,500,480; d.ellipse([(cx-rx)*E,(cy-ry)*E,(cx+rx)*E,(cy+ry)*E],fill=gris)
    rng=np.random.default_rng(4)                                      # pelambrera: franjas en zigzag del color de la tela
    for x0,x1,w0,w1,col in((560,520,54,96,tela),(1120,1190,60,90,tela),(820,800,24,60,medio),(980,1010,26,64,medio)):
        ys=np.linspace(-10,1030,23); iz=[];de=[]
        for i,y in enumerate(ys): t=i/(len(ys)-1); c=x0+(x1-x0)*t; w=w0+(w1-w0)*t; z=(26 if i%2 else -26)*(1+.5*rng.uniform(-1,1)); iz.append((c-w/2+z,y)); de.append((c+w/2+z*.8+rng.uniform(-6,6),y+rng.uniform(-8,8)))
        L=Image.new("L",I.size,0); ImageDraw.Draw(L).polygon(k(iz+de[::-1]),fill=255); L=Image.composite(L,Image.new("L",I.size,0),I.getchannel("A").point(lambda v:255 if v>128 else 0)); I.paste(col,(0,0),L); d=ImageDraw.Draw(I)
    # cuerpo oscuro del bicho en el centro, con el ojo naranja
    b=curva_cerrada([(700,1000),(690,760),(730,520),(760,330),(850,190),(960,170),(1060,230),(1105,390),(1110,600),(1140,800),(1150,1000)]); L=Image.new("L",I.size,0); ImageDraw.Draw(L).polygon(k(b),fill=255); ref=Image.new("L",I.size,0); ImageDraw.Draw(ref).ellipse([(cx-rx)*E,(cy-ry)*E,(cx+rx)*E,(cy+ry)*E],fill=255); I.paste((30,31,33,255),(0,0),Image.composite(L,Image.new("L",I.size,0),ref)); d=ImageDraw.Draw(I)
    o=lambda x,y,a,b_,c: d.ellipse([(x-a)*E,(y-b_)*E,(x+a)*E,(y+b_)*E],fill=c)
    o(935,335,112,108,(214,104,20,255)); o(935,335,98,94,(246,146,38,255)); o(925,345,60,60,(250,176,74,255)); o(905,352,34,36,(28,22,20,255)); o(894,338,11,12,(255,250,240,255))
    d.polygon(k([(860,520),(1000,505),(985,545),(960,526),(940,556),(915,532),(893,560),(875,535)]),fill=(244,242,236,255))
    # cartel de letras
    c=Image.new("RGBA",(420*E,640*E),(244,242,236,255)); q=ImageDraw.Draw(c); q.rectangle([7*E,7*E,413*E,633*E],outline=(60,60,62,255),width=5*E)
    for t,y,al in(("KEEP CALM",34,58),("AND CALL",116,72),("IT",206,360),("EXT. 404",512,58)):
        f=ImageFont.truetype(F,al*E); x0,y0,x1,y1=q.textbbox((0,0),t,font=f); s=min(1,352*E/(x1-x0)); f=ImageFont.truetype(F,int(al*E*s)); x0,y0,x1,y1=q.textbbox((0,0),t,font=f); q.text(((420*E-(x1-x0))/2-x0,y*E-y0),t,font=f,fill=(24,24,26,255))
    c=c.rotate(5,expand=True,resample=Image.BICUBIC); I.alpha_composite(c,(18*E,330*E)); d=ImageDraw.Draw(I)
    # medico: bata blanca, cabeza color melocoton y brazo que senala el cartel
    bl=(240,239,235,255); li=(150,150,152,255); d.line(k([(640,790),(560,740),(498,742)]),fill=bl,width=34*E,joint="curve"); o(498,742,19,19,(238,186,150,255)); d.polygon(k(curva_cerrada([(600,985),(588,860),(612,770),(665,742),(722,770),(748,860),(742,985)])),fill=bl); d.line(k([(722,800),(790,850),(748,900)]),fill=bl,width=30*E,joint="curve"); d.line(k([(668,790),(668,980)]),fill=li,width=6*E); d.line(k([(640,752),(668,800),(698,752)]),fill=li,width=7*E,joint="curve")
    for y in(850,905): o(686,y,8,8,li)
    o(668,672,82,86,(240,190,154,255)); d.arc([(620)*E,(622)*E,(716)*E,(716)*E],200,40,fill=(206,146,110,255),width=9*E); d.arc([(640)*E,(648)*E,(700)*E,(706)*E],20,240,fill=(206,146,110,255),width=8*E); o(642,694,8,9,(40,30,28,255)); o(690,694,8,9,(40,30,28,255)); d.arc([648*E,700*E,688*E,732*E],20,160,fill=(130,70,56,255),width=6*E)
    P=I.convert("RGBa").resize((W//2,H//2),Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.25)).convert("RGBA"); P.save(AQ+"estampa_Raul.png")
def panuelo():
    """bandana naranja con cachemira amarilla (2000x1000 px = 40x20 cm, se repite en espejo)"""
    W,H=2000,1000; I=Image.new("RGB",(W,H),(228,84,28)); d=ImageDraw.Draw(I); am=(250,182,72); os_=(196,58,18); rng=np.random.default_rng(8); hechos=[]
    def lagrima(c,L,an,esc):
        t=np.linspace(0,2*np.pi,60); x=np.sin(t)*np.sin(t/2)**1.6*.42*esc*L; y=(-np.cos(t)*.5)*esc*L; x=x+.16*L*esc*(y/(L*esc)+.5)**2*(1); a=np.radians(an); return [(c[0]+u*np.cos(a)-v*np.sin(a),c[1]+u*np.sin(a)+v*np.cos(a)) for u,v in zip(x,y)]
    for _ in range(900):
        c=rng.uniform((0,0),(W,H)); L=rng.uniform(250,360)
        if any(np.hypot(c[0]-h[0],c[1]-h[1])<(L+h[2])*.42 for h in hechos): continue
        hechos.append((c[0],c[1],L)); an=rng.uniform(0,360); d.line(lagrima(c,L,an,1.),fill=am,width=17,joint="curve"); d.line(lagrima(c,L,an,.66),fill=am,width=13,joint="curve"); e=lagrima(c,L,an,.34); d.polygon(e,fill=am)
        for q in lagrima(c,L,an,1.26)[4:-4:5]: d.ellipse([q[0]-9,q[1]-9,q[0]+9,q[1]+9],fill=am)
    for _ in range(1500):
        c=rng.uniform((0,0),(W,H)); 
        if all(np.hypot(c[0]-h[0],c[1]-h[1])>h[2]*.70 for h in hechos):
            hechos.append((c[0],c[1],70)); r=rng.uniform(20,30); d.ellipse([c[0]-r,c[1]-r,c[0]+r,c[1]+r],outline=am,width=11); d.ellipse([c[0]-6,c[1]-6,c[0]+6,c[1]+6],fill=am)
    I.filter(ImageFilter.GaussianBlur(3)).resize((800,400),Image.LANCZOS).save(AQ+"panuelo_Raul.png")
if __name__=="__main__": estampa(); panuelo(); print("DIBUJOS")
