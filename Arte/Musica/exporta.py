# exporta.py destino [clips...]: WAV de salida/ -> OGG en Resources/Bailes, con su ficha de Unity
import os,sys,glob,uuid,subprocess
aqui=os.path.dirname(os.path.abspath(__file__)); dest=sys.argv[1]; quiere=sys.argv[2:]; os.makedirs(dest,exist_ok=True)
FICHA="""fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 1
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.7
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 1
  loadInBackground: 1
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
CARPETA="""fileFormatVersion: 2
guid: %s
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
m=dest.rstrip("/\\")+".meta"
if not os.path.exists(m): open(m,"w",newline="\n").write(CARPETA%uuid.uuid4().hex)
ps=[]
for w in sorted(glob.glob(os.path.join(aqui,"salida","*.wav"))):
    c=os.path.splitext(os.path.basename(w))[0]
    if quiere and c not in quiere: continue
    o=os.path.join(dest,c+".ogg"); ps.append((c,o,subprocess.Popen(["ffmpeg","-v","error","-y","-i",w,"-c:a","libvorbis","-q:a","8","-map_metadata","-1",o])))
    if len(ps)%3==0: ps[-3][2].wait()
    if not os.path.exists(o+".meta"): open(o+".meta","w",newline="\n").write(FICHA%uuid.uuid4().hex)
for c,o,p in ps: p.wait(); print("%-18s %5.0f KB"%(c,os.path.getsize(o)/1024) if p.returncode==0 else c+" FALLA")
