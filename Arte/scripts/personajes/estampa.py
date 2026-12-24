# Dibuja el estampado de la camiseta de Joan Ramon: calle de Tokio en blanco y negro (dibujo propio)
from PIL import Image,ImageDraw,ImageFont,ImageFilter; import numpy as np, os
AQ=os.path.dirname(os.path.abspath(__file__))+"/o/"; S=2; W,H=640*S,420*S; rng=np.random.default_rng(11); im=Image.new("L",(W,H),255); d=ImageDraw.Draw(im); fx,fy=int(.50*W),int(.70*H)        # punto de fuga
P=lambda x,y,t:(x+(fx-x)*t,y+(fy-y)*t)
# torre al fondo
tx=int(.505*W); d.polygon([(tx-9*S,fy),(tx-3*S,int(.30*H)),(tx+3*S,int(.30*H)),(tx+9*S,fy)],fill=60); d.line([(tx,int(.30*H)),(tx,int(.13*H))],fill=40,width=2*S)
for y,w in((.36,7),(.42,6)): d.rectangle([tx-w*S,int(y*H),tx+w*S,int((y+.022)*H)],fill=20)
for i in range(9): y=int((.45+.028*i)*H); d.line([(tx-(3+i*.7)*S,y),(tx+(3+i*.7)*S,y+6*S)],fill=255,width=S)
# edificios a los dos lados, en fuga hacia el centro
def lado(x0,s,cortes,altos):
    for k in range(len(cortes)-1):
        a,b=cortes[k],cortes[k+1]; y=altos[k]*H; q=[P(x0,y,a),P(x0,y,b),P(x0,H,b),P(x0,H,a)]; t=[0,28,14][k%3]; d.polygon(q,fill=t)
        n=max(3,int(13*(1-a))); m=max(2,int(7*(b-a)*3))
        for i in range(n):
            for j in range(m):
                if rng.random()<.30: continue
                u0,u1=a+(b-a)*(j+.18)/m,a+(b-a)*(j+.82)/m; v0,v1=y+(H*.86-y)*(i+.22)/n,y+(H*.86-y)*(i+.70)/n; d.polygon([P(x0,v0,u0),P(x0,v0,u1),P(x0,v1,u1),P(x0,v1,u0)],fill=int(rng.choice([255,235,200])))
        for v in(.0,.33,.66): d.line([P(x0,y+(H-y)*v,a),P(x0,y+(H-y)*v,b)],fill=255,width=2*S)
        # carteles que salen de la fachada
        for j in range(2):
            u=a+(b-a)*(.25+.5*j); xa,ya=P(x0,y+(H-y)*(.25+.25*rng.random()),u); e=(1-u); w,h=(26+22*rng.random())*S*e,(60+60*rng.random())*S*e; X=[xa,xa+s*w]; d.rectangle([min(X),ya,max(X),ya+h],fill=255 if rng.random()<.6 else 0,outline=0 if j else 255,width=2*S)
            for i in range(4): yy=ya+h*(.12+.22*i); d.rectangle([min(X)+w*.25,yy,max(X)-w*.25,yy+h*.12],fill=0)
lado(0,1,[0,.22,.42,.60,.74,.85],[-.10,.02,.16,.30,.42]); lado(W,-1,[0,.20,.40,.58,.73,.85],[-.05,.08,.12,.33,.44])
# suelo y gente
d.polygon([(0,H),(W,H),P(W,H,.86),P(0,H,.86)],fill=0)
d.polygon([(int(.17*W),H),(int(.80*W),H),P(W*.80,H,.93),P(W*.17,H,.93)],fill=255)
for i in range(6): t=.10+.055*i; y=H+(fy-H)*t; d.polygon([P(W*.17,H,t),P(W*.80,H,t),P(W*.80,H,t+.028),P(W*.17,H,t+.028)],fill=90)
for i in range(26):
    t=.35+.5*rng.random(); x=fx+(rng.random()-.5)*W*.75*(1-t); y=H*.98+(fy-H*.98)*t; h=95*S*(1-t); d.ellipse([x-h*.09,y-h,x+h*.09,y-h*.82],fill=0); d.rounded_rectangle([x-h*.15,y-h*.82,x+h*.15,y],h*.08,fill=0)
# postes y cables
for x,s in((.30,1),(.72,-1)):
    X=int(x*W); d.rectangle([X-3*S,int(.06*H),X+3*S,int(.92*H)],fill=0)
    for y in(.10,.155,.21): d.rectangle([X-22*S,int(y*H),X+22*S,int(y*H)+3*S],fill=0)
    d.rectangle([X-13*S,int(.24*H),X+13*S,int(.33*H)],fill=0)
t=np.linspace(0,1,30)
for a,b,c in(((0,.06),(.30,.10),.05),((.30,.10),(.72,.10),.10),((.30,.155),(.72,.155),.12),((.30,.21),(.72,.21),.10),((.72,.10),(1,.03),.05),((.72,.155),(1,.12),.05),((.30,.21),(.0,.28),.05)): d.line([((a[0]+(b[0]-a[0])*u)*W,(a[1]+(b[1]-a[1])*u+c*4*u*(1-u))*H) for u in t],fill=0,width=int(1.6*S))
# desgaste de serigrafia y borde comido
A=np.asarray(im).astype(float); r=np.asarray(Image.fromarray((rng.random((H//6,W//6))*255).astype(np.uint8)).resize((W,H),Image.BICUBIC)).astype(float)
A=np.where(A>128,255,np.where(A>45,120,0)); A=np.where((A<10)&(r>246),255,A)
al=np.where(A>200,1.,np.where(A>60,.62,.93)); col=np.where(A>200,240,np.where(A>60,120,20)).astype(float)
m=Image.new("L",(W,H),0); ImageDraw.Draw(m).rectangle([0,0,W-1,H-1],fill=255)
LW,LH=W+60*S,H+50*S; R=np.zeros((LH,LW)); T=np.zeros((LH,LW)); ox,oy=26*S,14*S; R[oy:oy+H,ox:ox+W]=col; T[oy:oy+H,ox:ox+W]=al; G=Image.fromarray(R.astype(np.uint8)); Z=Image.fromarray((T*255).astype(np.uint8))
def rotulo(caja,texto,fuente,tam,vert=False):
    for I,f,b in((G,14,236),(Z,250,250)): q=ImageDraw.Draw(I); q.rectangle(caja,fill=f,outline=b,width=4*S)
    F=ImageFont.truetype(fuente,tam*S,index=0); x0,y0,x1,y1=caja; q=ImageDraw.Draw(G); z=ImageDraw.Draw(Z)
    if vert:
        h=(y1-y0)/len(texto)
        for i,c in enumerate(texto): p=((x0+x1)/2,y0+h*(i+.5)); q.text(p,c,font=F,fill=245,anchor="mm",stroke_width=S,stroke_fill=245)
    else: q.text(((x0+x1)/2,(y0+y1)/2),texto,font=F,fill=245,anchor="mm")
rotulo([0,0,74*S,196*S],"東京市","C:/Windows/Fonts/YuGothB.ttc",56,True); rotulo([LW-196*S,LH-84*S,LW-6*S,LH-1],"TOKYO","C:/Windows/Fonts/impact.ttf",58)
O=Image.merge("RGBA",(G,G,G,Z)).resize((LW//S,LH//S),Image.LANCZOS); O.save(AQ+"estampa_JoanRamon.png"); f=Image.new("RGBA",O.size,(74,79,84,255)); f.alpha_composite(O); f.convert("RGB").save(AQ+"e4.png"); print(O.size)
