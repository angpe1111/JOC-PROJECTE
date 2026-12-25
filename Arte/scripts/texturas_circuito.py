import numpy as np
from PIL import Image
import sys
r=np.random.default_rng(3); out=sys.argv[1]
def guarda(a,n): Image.fromarray(np.clip(a,0,255).astype('uint8')).save(f'{out}/{n}.png')
def ruido(h,w):
    n=np.zeros((h,w))
    for s,k in((8,6),(16,4),(64,3)):
        b=r.normal(size=(max(1,h//(max(h,w)//s) or 1),s)); n+=k*np.array(Image.fromarray(b.astype('float32')).resize((w,h),Image.BICUBIC))
    return n[...,None]
h,w=64,256; a=np.zeros((h,w,3)); a[:,:128]=(200,38,30); a[:,128:]=(236,234,226); guarda(a+ruido(h,w),'T_Piano')
n=256; y,x=np.mgrid[:n,:n]; c=((x//64+y//64)%2)[...,None]; guarda(np.where(c,np.array([[[238,237,230]]]),np.array([[[24,25,28]]]))+ruido(n,n),'T_Meta')
