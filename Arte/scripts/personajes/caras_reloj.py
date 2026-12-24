# Posicion del reloj: cuanto sube desde la muneca y hacia donde mira la esfera
from cuerpos import *
def ejes():
    u=(W_-E_)*V(-1,1,1); u=u/norma(u); c0=W_*V(-1,1,1)-u*.040; o=V(-.93,-.12,-.35); o=o-u*(o@u); o=o/norma(o); return c0,u,o,np.cross(u,o)
