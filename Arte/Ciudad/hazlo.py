# Atlas de la ciudad: iconos del juego (en el alfa) y carteles a color. Escribe el PNG y la tabla de huecos en C#
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import glob, os
R=r'C:/Users/angel/JUEGO/TallerInformatico/Assets/_Juego/Resources'; S=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
N=2048; im=Image.new('RGBA',(N,N),(255,255,255,0))
CREMA=(247,240,220); TINTA=(24,30,40); NAR=(242,122,38); ROJO=(206,52,44); VERDE=(38,132,104); AZUL=(36,92,146); AMAR=(250,196,48); CIELO=(120,186,214)
def F(t,p='bahnschrift.ttf',v='Bold Condensed'):
    f=ImageFont.truetype('C:/Windows/Fonts/'+p,t)
    if p.startswith('bahn'):
        try: f.set_variation_by_name(v)
        except Exception as e: print(e)
    return f
def cabe(d,s,ancho,alto,p='bahnschrift.ttf',v='Bold Condensed'):
    t=alto
    while t>8:
        f=F(t,p,v); b=d.textbbox((0,0),s,font=f)
        if b[2]-b[0]<=ancho and b[3]-b[1]<=alto: return f,b
        t-=2
    return f,b
def texto(d,r,s,c,p='bahnschrift.ttf',v='Bold Condensed',izq=False):
    x,y,w,h=r; f,b=cabe(d,s,w,h,p,v); tx=x if izq else x+(w-(b[2]-b[0]))/2; d.text((tx-b[0],y+(h-(b[3]-b[1]))/2-b[1]),s,font=f,fill=c); return b[2]-b[0]
ico={}
# --- iconos: 16 por fila, en el alfa
fs=sorted(glob.glob(R+'/UI/ico_*.png')); nombres=[os.path.basename(f)[4:-4] for f in fs]
def pon(i,masc):
    x,y=(i%16)*128,(i//16)*128; a=Image.new('L',(128,128),0); m=masc.resize((108,108),Image.LANCZOS); a.paste(m,(10,10)); c=Image.new('RGBA',(128,128),(255,255,255,0)); c.putalpha(a); im.paste(c,(x,y))
for i,f in enumerate(fs): pon(i,Image.open(f).convert('RGBA').split()[3]); ico[nombres[i]]=i
def letra(n,s):
    a=Image.new('L',(256,256),0); d=ImageDraw.Draw(a); texto(d,(6,30,244,196),s,255); pon(len(ico),a); ico[n]=len(ico)
def dib(n,f): a=Image.new('L',(256,256),0); f(ImageDraw.Draw(a)); pon(len(ico),a); ico[n]=len(ico)
letra('p','P'); letra('taxi','TAXI'); letra('bus','BUS'); letra('stop','STOP')
dib('farmacia',lambda d:(d.rectangle((92,16,164,240),fill=255),d.rectangle((16,92,240,164),fill=255)))
dib('helado',lambda d:(d.polygon([(70,130),(186,130),(128,250)],fill=255),d.ellipse((60,10,196,146),fill=255),d.line((66,128,190,128),fill=0,width=8)))
dib('pan',lambda d:([d.ellipse((10,70,246,190),fill=255)]+[d.line((70+k*44,84,50+k*44,150),fill=0,width=12) for k in range(4)]))
letra('uno','1'); letra('nueve','9')
assert len(ico)<=64,len(ico)
# --- carteles a color
hue={}
def hueco(n,x,y,w,h): hue[n]=(x,y,w,h); c=Image.new('RGBA',(w,h),(0,0,0,255)); return c,ImageDraw.Draw(c)
def mete(n,c): x,y,w,h=hue[n]; im.paste(c.convert('RGBA'),(x,y))
def icono(c,n,x,y,t,col):
    m=Image.open(R+'/UI/ico_%s.png'%n).convert('RGBA').split()[3].resize((t,t),Image.LANCZOS); c.paste(Image.new('RGBA',(t,t),col+(255,)),(x,y),m)
Y=512
c,d=hueco('taller',0,Y,1024,192); d.rectangle((0,0,1024,192),fill=TINTA); d.rectangle((0,168,1024,192),fill=NAR); icono(c,'llave',26,16,136,NAR); texto(d,(186,26,810,118),'TALLER INFORMÁTICO',CREMA); mete('taller',c)
c,d=hueco('centro',0,Y+192,1024,192); d.rectangle((0,0,1024,192),fill=(16,58,74)); d.rectangle((0,0,1024,14),fill=(74,200,190)); icono(c,'red',30,34,130,(120,226,214)); texto(d,(196,42,790,112),'CENTRO DE DATOS',CREMA); mete('centro',c)
c,d=hueco('reparto',0,Y+384,1024,192); d.rectangle((0,0,1024,192),fill=NAR)
for k in range(-2,20): d.polygon([(k*64,192),(k*64+32,192),(k*64+64,160),(k*64+32,160)],fill=TINTA); d.polygon([(k*64,0),(k*64+32,0),(k*64+0,32),(k*64-32,32)],fill=TINTA)
texto(d,(60,48,904,96),'REPARTO LOCO',CREMA); mete('reparto',c)
def tira(n,x,y,fondo,col,s,ic=None,obra=False):
    c,d=hueco(n,x,y,512,128); d.rectangle((0,0,512,128),fill=fondo)
    if obra:
        for k in range(-2,12): d.polygon([(k*56,128),(k*56+28,128),(k*56+52,104),(k*56+24,104)],fill=TINTA); d.polygon([(k*56+24,24),(k*56+52,24),(k*56+76,0),(k*56+48,0)],fill=TINTA)
    x0=24
    if ic: icono(c,ic,18,22,84,col); x0=116
    texto(d,(x0,30,488-x0,70),s,col); mete(n,c)
tira('mercado',0,Y+576,VERDE,CREMA,'MERCADO','tienda'); tira('parking',512,Y+576,AZUL,CREMA,'APARCAMIENTO'); tira('obras',0,Y+704,AMAR,TINTA,'OBRAS',None,True); tira('playa',512,Y+704,CIELO,TINTA,'PLAYA')
P={'raul':'Raul','albert':'Albert2','artem':'Lisboa','clemente':'Clement','joan':'JoanRamon'}
def valla(n,x,y,fondo,franja,quien,uno,dos,col=CREMA,col2=None,lado=1):
    c,d=hueco(n,x,y,512,256); d.rectangle((0,0,512,256),fill=fondo)
    if quien:
        cx=390 if lado>0 else 122; d.ellipse((cx-128,12,cx+128,268),fill=franja); r=Image.open(R+'/Retratos/%s.png'%P[quien]).convert('RGBA').resize((250,250),Image.LANCZOS); c.paste(r,(cx-125,8),r)
        w=270; x0=22 if lado>0 else 512-22-w; ps=uno.split('|'); h=150//len(ps)
        for i,s in enumerate(ps): texto(d,(x0,26+i*h,w,h-12),s,col,izq=True)
        d.rectangle((x0,184,x0+70,190),fill=franja); texto(d,(x0,200,w,30),dos,col2 or col,v='SemiBold Condensed',izq=True)
    else: texto(d,(24,40,464,110),uno,col); texto(d,(24,176,464,40),dos,col2 or col,v='SemiBold Condensed')
    mete(n,c)
valla('v_raul',0,Y+832,TINTA,VERDE,'raul','¿TE HAN|HACKEADO?','Raúl lo arregla sin moverse')
valla('v_albert',512,Y+832,ROJO,AMAR,'albert','SERVIDORES|DUROS','Los golpes van incluidos')
valla('v_artem',0,Y+1088,(20,84,110),CIELO,'artem','MANOS|RÁPIDAS','Tu rack, montado hoy')
valla('v_clemente',512,Y+1088,CREMA,VERDE,'clemente','MÍRALO|DOS VECES','Y toca solo una',TINTA,VERDE)
X=1024
valla('v_joan',X,Y,NAR,TINTA,'joan','EL RITMO|DEL RACK','Todo se hace al compás')
c,d=hueco('v_rumanos',X+512,Y,512,256); d.rectangle((0,0,512,256),fill=(226,222,210)); d.rectangle((0,0,512,64),fill=ROJO); texto(d,(20,12,472,40),'RECURSOS RUMANOS',CREMA); texto(d,(24,84,464,82),'SIEMPRE HAY OTRO',TINTA); texto(d,(24,180,464,44),'currículum encima de la mesa',ROJO,v='SemiBold Condensed'); mete('v_rumanos',c)
c,d=hueco('v_patata',X,Y+256,512,256); d.rectangle((0,0,512,256),fill=(86,126,60)); d.ellipse((300,40,500,220),fill=(196,152,92)); d.ellipse((330,70,352,90),fill=(150,108,58)); d.ellipse((430,150,456,172),fill=(150,108,58)); d.rounded_rectangle((345,96,455,164),8,fill=TINTA); d.rectangle((353,104,447,156),fill=(60,150,220)); texto(d,(362,112,76,36),':(',CREMA); texto(d,(24,34,262,130),'PATATA PC',CREMA); texto(d,(24,184,270,40),'Rinde lo que cuesta',AMAR,v='SemiBold Condensed',izq=True); mete('v_patata',c)
c,d=hueco('v_9life',X+512,Y+256,512,256); d.rectangle((0,0,512,256),fill=(244,236,214)); q=Image.open(R+'/Intro/Carta.png').convert('RGBA'); print('carta',q.size); q.thumbnail((230,230)); c.paste(q,(24,(256-q.height)//2),q); w0=24+q.width+22; texto(d,(w0,70,490-w0,76),'9LIFE',TINTA); texto(d,(w0,158,490-w0,36),'STUDIO',NAR); mete('v_9life',c)
c,d=hueco('v_wifi',X,Y+512,512,256); d.rectangle((0,0,512,256),fill=(24,104,128))
for k,rr in enumerate((40,84,128)): d.arc((398-rr,196-rr,398+rr,196+rr),225,315,fill=CREMA,width=20)
d.ellipse((382,176,414,208),fill=NAR); texto(d,(24,40,250,120),'¿SIN|WIFI?'.replace('|',' '),CREMA); texto(d,(24,182,260,40),'Prueba a reiniciar',AMAR,v='SemiBold Condensed',izq=True); mete('v_wifi',c)
c,d=hueco('v_cafe',X+512,Y+512,512,256); d.rectangle((0,0,512,256),fill=(92,52,34)); icono(c,'cafe',300,30,190,CREMA); texto(d,(24,44,260,100),'CAFÉ SOLO',CREMA); texto(d,(24,176,260,40),'Porque no hay equipo',AMAR,v='SemiBold Condensed',izq=True); mete('v_cafe',c)
# lateral de la furgoneta y matrículas
c,d=hueco('furgo',X,Y+768,512,256); d.rectangle((0,0,512,256),fill=CREMA); d.polygon([(0,206),(512,150),(512,190),(0,246)],fill=NAR); icono(c,'llave',22,26,120,NAR); texto(d,(156,30,330,64),'TALLER',TINTA); texto(d,(156,100,330,46),'INFORMÁTICO',TINTA); mete('furgo',c)
c,d=hueco('bsod',X+512,Y+768,512,256); d.rectangle((0,0,512,256),fill=(20,96,190)); texto(d,(36,22,110,92),':(',(255,255,255),izq=True)
for i,s in enumerate(('El centro de datos ha tenido un problema','y nadie sabe dónde está el botón.','Llamando al Taller Informático...  12 %')): texto(d,(36,134+i*34,440,24),s,(235,242,255),v='SemiBold Condensed',izq=True)
mete('bsod',c)
c,d=hueco('meta',X,Y+1024,512,128); d.rectangle((0,0,512,128),fill=CREMA)
for a in range(16):
    for b in range(4):
        if (a+b)%2: d.rectangle((a*32,b*32,a*32+31,b*32+31),fill=TINTA)
mete('meta',c)
c,d=hueco('matricula',X+512,Y+1024,256,64); d.rounded_rectangle((0,0,255,63),6,fill=(240,240,236)); d.rectangle((0,0,34,63),fill=AZUL); texto(d,(46,10,200,44),'404 NFD',TINTA); mete('matricula',c)
c,d=hueco('peligro',X+512,Y+1088,512,64); d.rectangle((0,0,512,64),fill=AMAR)
for k in range(-2,12): d.polygon([(k*64,64),(k*64+32,64),(k*64+96,0),(k*64+64,0)],fill=TINTA)
mete('peligro',c)
c,d=hueco('helados',X,Y+1152,512,128); d.rectangle((0,0,512,128),fill=(238,120,110)); texto(d,(24,28,464,72),'HELADOS',CREMA); mete('helados',c)
c,d=hueco('salida',X+512,Y+1152,512,128); d.rectangle((0,0,512,128),fill=VERDE); icono(c,'salir',24,20,88,CREMA); texto(d,(130,28,360,72),'SALIDA',CREMA); mete('salida',c)
im.save(S+'/nuevo/Shaders/CiudadLetras.png',optimize=True); print(os.path.getsize(S+'/nuevo/Shaders/CiudadLetras.png')//1024,'KB',len(ico),'iconos',len(hue),'carteles')
# tabla en C#
q='            '
s='// Hecho por Arte/Ciudad/hazlo.py: dónde está cada cosa en CiudadLetras.png\nusing System.Collections.Generic;\nusing UnityEngine;\n\nnamespace TallerInformatico\n{\n    /// <summary>Iconos y carteles de la ciudad: su trozo de la imagen (x, y, ancho y alto, de 0 a 1).</summary>\n    public static class CiudadLetras\n    {\n        static readonly string[] iconos = { '+', '.join('"%s"'%k for k in ico)+' };\n        static readonly Dictionary<string, Rect> huecos = new Dictionary<string, Rect>\n        {\n'
for n,(x,y,w,h) in hue.items(): s+=q+'["%s"] = new Rect(%sf, %sf, %sf, %sf),\n'%(n,(x+1)/N,1-(y+h-1)/N,(w-2)/N,(h-2)/N)
s+='''        };
        static CiudadLetras()
        {
            for (int i = 0; i < iconos.Length; i++) huecos["i_" + iconos[i]] = new Rect((i % 16 + 0.03f) / 16f, 1 - (i / 16 + 0.97f) / 16f, 0.94f / 16f, 0.94f / 16f);
        }
        public static Rect Icono(string n) => huecos.TryGetValue("i_" + n, out var r) ? r : huecos["i_aviso"];
        public static Rect Cartel(string n) => huecos.TryGetValue(n, out var r) ? r : huecos["taller"];
    }
}
'''
open(S+'/rev/_Juego/Scripts/Ambiente/CiudadLetras.cs','w',encoding='utf-8').write(s)
p=Image.new('RGB',(N,N),(40,60,80)); p.paste(im,(0,0),im); p.resize((1024,1024)).save(S+'/atlas/ver.jpg',quality=88)
