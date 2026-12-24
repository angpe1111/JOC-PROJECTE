# sonido de la intro, al compás de la música del menú (112 negras por minuto, en La)
import numpy as np, wave
sr=44100; NEG=60/112; V=.3; JUNTA,CARTA,CAE,SELLO,NOMBRE,STUDIO,LATE,SALE,ABRE,FIN=[V+k*NEG for k in(2.25,2.75,4,4.5,5,6.25,7,9,9.5,10)]; TOT=FIN+.25; N=int((TOT+.75)*sr)
rng=np.random.default_rng(9); mez=np.zeros((N,2)); eco=np.zeros((N,2)); PI=np.pi
def nota(n): return 440*2**((n-69)/12)
def pon(s,t0,vol,pan=0.,rev=.25):
    i=int(t0*sr); s=s[:max(0,N-i)]; a=(pan+1)*PI/4; z=np.stack([s*np.cos(a),s*np.sin(a)],1)*vol*1.414; mez[i:i+len(s)]+=z; eco[i:i+len(s)]+=z*rev
def tt(d): return np.arange(int(d*sr))/sr
def pulso(f,d,duty=.25,cae=9.,ata=.002,brillo=9000.):                     # onda cuadrada sin aliasing, suma de armónicos
    t=tt(d); f=np.broadcast_to(np.asarray(f,float),t.shape); ph=np.cumsum(f)/sr; s=np.zeros_like(t); n=1
    while n*f.min()<brillo and n<60: s+=np.where(n*f<brillo,1,0)*2/(n*PI)*np.sin(n*PI*duty)*np.cos(2*PI*n*ph)*np.exp(-n*f/brillo*1.2); n+=1
    return s*np.minimum(t/ata,1)*np.exp(-t*cae)*np.minimum((d-t)/.008,1)
def seno(f0,f1,d,cae,k=30.):
    t=tt(d); f=f1+(f0-f1)*np.exp(-t*k); return np.sin(2*PI*np.cumsum(f)/sr)*np.minimum(t/.0015,1)*np.exp(-t*cae)*np.minimum((d-t)/.01,1)
def banda(s,lo,hi):
    F=np.fft.rfft(s); f=np.fft.rfftfreq(len(s),1/sr); return np.fft.irfft(F/np.sqrt((1+(lo/np.maximum(f,1))**4)*(1+(f/hi)**4)),len(s))
def ruido(d,lo,hi,cae,ata=.001):
    t=tt(d); s=banda(rng.standard_normal(len(t)),lo,hi); return s/np.abs(s).max()*np.minimum(t/ata,1)*np.exp(-t*cae)*np.minimum((d-t)/.01,1)
def soplo(d,fc,amp,q=.9):                                                 # ruido por un filtro que se mueve
    n=int(d*sr); x=rng.standard_normal(n); fc=np.interp(np.arange(n)/n,*fc); g=2*np.sin(PI*np.minimum(fc,sr/7)/sr); y=np.zeros(n); lo=ba=0.
    for i in range(n): lo+=g[i]*ba; hi=x[i]-lo-q*ba; ba+=g[i]*hi; y[i]=ba
    return y/np.abs(y).max()*np.interp(np.arange(n)/n,*amp)
# --- nueve vidas, una a una ---
for i,n in enumerate((69,71,73,76,78,81,83,85,88)):
    p=-.55+1.1*i/8; t0=V+i*NEG/4; pon(pulso(nota(n),.30,.25,11),t0,.20+.008*i,p); pon(seno(nota(n)*2,nota(n)*2,.12,34),t0,.07,p)
for k in(0,1,2): pon(pulso(nota(45),.34,.5,8,brillo=1200),V+k*NEG,.20,0,.05)
# --- se juntan ---
for i,n in enumerate((88,85,81,76)): pon(pulso(nota(n),.16,.125,16),JUNTA+i*NEG/8,.15,(.5,-.4,.25,0)[i])
pon(soplo(.32,([0,1],[700,4200]),([0,.85,1],[0,1,0])),JUNTA-.04,.16)
# --- la carta gira y cae ---
pon(soplo(CAE-CARTA,([0,.25,.5,.8,1],[600,2600,1000,3000,900]),([0,.18,.42,.62,.9,1],[.1,.9,.35,1,.25,0])),CARTA,.24,-.1)
pon(ruido(.12,900,6500,52),CAE,.40,.05); pon(seno(170,72,.24,20),CAE,.60)
# --- el sello ---
pon(seno(150,41,.60,7.5,26),SELLO,.95,0,.12); pon(ruido(.30,60,1100,20),SELLO,.42); pon(ruido(.03,2500,9000,160),SELLO,.30)
for n,p in((45,0),(52,-.3),(57,.3),(61,.1)): pon(pulso(nota(n),.75,.5,5.2,brillo=2400),SELLO,.15,p)
pon(np.sin(2*PI*np.cumsum(np.linspace(900,1900,int(.09*sr)))/sr)*np.exp(-tt(.09)*18)[:int(.09*sr)],SELLO+NEG/8,.24,0,.5)
# --- 9 l i f e ---
for i,n in enumerate((81,76,78,81,85)):
    p=(-.45,-.22,0,.22,.45)[i]; t0=NOMBRE+i*NEG/4; pon(pulso(nota(n),.42,.25,7.5),t0,.24,p,.4); pon(pulso(nota(n-12),.30,.5,9,brillo=2500),t0,.13,p); pon(ruido(.05,300,2600,80),t0,.20,p); pon(seno(260,130,.10,34),t0,.30,p*.5)
pon(pulso(nota(42),.50,.5,5,brillo=900),NOMBRE,.22,0,.05); pon(pulso(nota(50),.50,.5,5,brillo=900),NOMBRE+NEG,.20,0,.05)
# --- S T U D I O, tecleado ---
for i in range(6):
    t0=STUDIO+i*NEG/8; p=-.4+.16*i; pon(ruido(.022,2800,9500,190),t0,.26,p); pon(seno(420,240,.03,90),t0,.14,p); pon(pulso(nota((88,93)[i%2]),.09,.125,32),t0,.07,p)
# --- acorde final y latidos ---
for i,(n,v) in enumerate(((45,.24),(57,.12),(64,.12),(69,.12),(73,.12),(76,.12),(81,.10),(88,.12))):
    for c,p in((-3,-.6),(3,.6)): pon(pulso(nota(n)*2**(c/1200),1.75,.25 if n>60 else .5,1.9,.006,brillo=5200 if n>60 else 1300),LATE+i*.014,v*.62,p,.5)
for t0,v in((LATE,1.),(LATE+.19,.62),(LATE+NEG,.85),(LATE+NEG+.19,.5)): pon(seno(92,44,.26,15,40),t0,.80*v,0,.05); pon(ruido(.05,40,420,60),t0,.18*v)
# --- el corazón crece y se abre sobre el menú ---
d=ABRE-SALE+.03; t=tt(d); f=nota(57)*2**(2.2*(t/d)**1.4); pon(pulso(f,d,.25,0,.02)*(t/d)**1.2,SALE,.24,0,.5); pon(soplo(d,([0,1],[300,5200]),([0,.9,1],[.05,1,0])),SALE,.30)
pon(seno(60,150,.20,12,20),ABRE,.55); pon(soplo(TOT-ABRE+.15,([0,.25,1],[5200,2600,350]),([0,.08,.5,1],[.2,1,.4,0])),ABRE,.26)
for i,n in enumerate((81,85,88,93)): pon(pulso(nota(n),.35,.125,9),ABRE+i*NEG/8,.10,(-.5,.5,-.25,.25)[i],.7)
# --- un poco de sala y nivel ---
t=tt(.8); ir=rng.standard_normal((len(t),2))*np.exp(-t*8.5)[:,None]; ir=np.stack([banda(ir[:,k],350,6000) for k in(0,1)],1); ir/=np.sqrt((ir**2).sum(0)); M=N+len(t)
for k in(0,1): mez[:,k]+=.42*np.fft.irfft(np.fft.rfft(eco[:,k],M)*np.fft.rfft(ir[:,k],M),M)[:N]
mez=np.tanh(mez*1.05); mez*=.89/np.abs(mez).max(); mez[-int(.25*sr):]*=np.linspace(1,0,int(.25*sr))[:,None]
w=wave.open("Intro.wav","wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(sr); w.writeframes((mez*32767).astype("<i2").tobytes()); w.close()
r=lambda a,b: 20*np.log10(np.sqrt((mez[int(a*sr):int(b*sr)]**2).mean())+1e-9)
print("dura %.2f s · pico %.2f"%(N/sr,np.abs(mez).max())); [print("  %-10s %.2f-%.2f s  %.1f dB"%(n,a,b,r(a,b))) for n,a,b in(("vidas",V,JUNTA),("junta",JUNTA,CARTA),("vuelo",CARTA,CAE),("cae",CAE,SELLO),("sello",SELLO,NOMBRE),("9life",NOMBRE,STUDIO),("studio",STUDIO,LATE),("acorde",LATE,SALE),("sale",SALE,ABRE),("abre",ABRE,TOT),("cola",TOT,N/sr))]
