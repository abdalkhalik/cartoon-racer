"""Photo surfaces and sky for the real look, from Poly Haven (CC0). See docs/REAL.md.
usage: python surfaces.py <source folder> [get]     "get" downloads the 40 files (about 140 MB) into <source folder>/ph first"""
import cv2,numpy as np,json,os,sys
SRC=sys.argv[1]; O=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../Assets/Resources/CRReal/'); os.makedirs(O,exist_ok=True); os.makedirs(SRC+'/ph',exist_ok=True)
if 'get' in sys.argv[2:]:
    import subprocess,hashlib
    from concurrent.futures import ThreadPoolExecutor
    C='C:/Windows/System32/curl.exe'
    def api(i): return json.loads(subprocess.run([C,'-sS','-m','30','-A','asset-download',f'https://api.polyhaven.com/files/{i}'],capture_output=True,text=True).stdout)
    ids='yellow_brick white_sandstone_bricks_03 brown_brick_02 damaged_plaster painted_plaster_wall rock_tile_floor seaworn_sandstone_brick weathered_brown_planks sandy_gravel_02 palm_tree_bark rough_linen brown_leather rusty_metal_02'.split()
    jobs=[]
    for i in ids:
        d=api(i)
        for m,n in (('Diffuse','col'),('nor_gl','nor'),('arm','arm')):
            f=d[m]['2k']['jpg']; jobs.append((f['url'],f'{SRC}/ph/{i}_{n}.jpg',f['md5']))
    f=api('kloofendal_48d_partly_cloudy_puresky')['hdri']['4k']['hdr']; jobs.append((f['url'],SRC+'/ph/sky.hdr',f['md5']))
    def go(j):
        u,p,h=j; assert u.startswith('https://dl.polyhaven.org/'),u
        subprocess.run([C,'-sS','-m','170','-o',p,u]); ok=hashlib.md5(open(p,'rb').read()).hexdigest()==h
        return (p,os.path.getsize(p),ok)
    with ThreadPoolExecutor(6) as ex: r=list(ex.map(go,jobs))
    print(len(r),'files',round(sum(x[1] for x in r)/1e6),'MB; bad:',[x for x in r if not x[2]])
# Packs CC0 photo surfaces into two 4x4 sheets of 1024 px layers for the game's texture arrays.
# Colour sheet: photo colour divided by its own average (linear), so vertex colours can still tint it. Alpha = cavity/AO.
# Detail sheet: R,G = normal, B = smoothness, A = height-ish cavity copy.
L=['yellow_brick','white_sandstone_bricks_03','brown_brick_02','damaged_plaster','painted_plaster_wall','rock_tile_floor','seaworn_sandstone_brick','weathered_brown_planks','sandy_gravel_02','palm_tree_bark','rough_linen','brown_leather','rusty_metal_02']
N=1024
def lin(x): return np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4)
def srgb(x): return np.where(x<=.0031308,x*12.92,1.055*np.power(np.maximum(x,1e-9),1/2.4)-.055)
C=np.zeros((4*N,4*N,4),np.uint8); D=np.zeros((4*N,4*N,4),np.uint8); C[...]=(162,162,162,255); D[...]=(255,51,128,128)[0:4]
D[...,0]=51; D[...,1]=128; D[...,2]=128; D[...,3]=255   # BGRA: B=smooth .2, G=ny .5, R=nx .5
info=[]
for i,n in enumerate(L):
    col=cv2.resize(cv2.imread(f'{SRC}/ph/{n}_col.jpg'),(N,N),interpolation=cv2.INTER_AREA).astype(np.float32)[...,::-1]/255
    nor=cv2.resize(cv2.imread(f'{SRC}/ph/{n}_nor.jpg'),(N,N),interpolation=cv2.INTER_AREA).astype(np.float32)[...,::-1]/255
    arm=cv2.resize(cv2.imread(f'{SRC}/ph/{n}_arm.jpg'),(N,N),interpolation=cv2.INTER_AREA).astype(np.float32)[...,::-1]/255
    if n=='palm_tree_bark':
        f=lambda a:cv2.resize(np.hstack([a[:,N//2:],a[:,N//2:][:,::-1]]),(N,N),interpolation=cv2.INTER_AREA)
        nm=nor[:,N//2:][:,::-1].copy(); nm[...,0]=1-nm[...,0]; nor=np.hstack([nor[:,N//2:],nm]); col=f(col); arm=f(arm)
    l=lin(col)*(0.35+0.65*np.clip(arm[...,0:1],0,1)); mean=l.reshape(-1,3).mean(0)
    # remove very large blotches so the tile does not repeat visibly from a distance
    lum=l.mean(2); big=cv2.GaussianBlur(np.tile(lum,(3,3)),(0,0),N/7)[N:2*N,N:2*N]; flat=l*(lum.mean()/np.maximum(big,1e-4))[...,None]**0.65
    q=flat/flat.reshape(-1,3).mean(0)*0.36         # average maps to 0.36 linear; the shader divides by 0.36
    clip=(q>1).mean()
    x,y=(i%4)*N,(i//4)*N
    C[y:y+N,x:x+N,:3]=(np.clip(srgb(np.clip(q,0,1)),0,1)*255+.5).astype(np.uint8)[...,::-1]
    C[y:y+N,x:x+N,3]=(np.clip(arm[...,0],0,1)*255).astype(np.uint8)
    sm=1-arm[...,1]
    D[y:y+N,x:x+N,2]=(nor[...,0]*255).astype(np.uint8); D[y:y+N,x:x+N,1]=(nor[...,1]*255).astype(np.uint8); D[y:y+N,x:x+N,0]=(sm*255).astype(np.uint8); D[y:y+N,x:x+N,3]=C[y:y+N,x:x+N,3]
    m=srgb(mean); info.append((i+1,n,[round(float(v),3) for v in m],round(float(sm.mean()),2),round(float(clip),4),round(float(arm[...,0].mean()),2)))
J=[cv2.IMWRITE_JPEG_QUALITY,93,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]
cv2.imwrite(O+'RealSurfaces_Color.jpg',C[...,:3],J); cv2.imwrite(O+'RealSurfaces_Detail.jpg',D[...,:3],J)
for r in info: print(r)

# ---------- sky ----------
h=cv2.imread(f'{SRC}/ph/sky.hdr',cv2.IMREAD_UNCHANGED).astype(np.float32); H,W=h.shape[:2]; up=h[:H//2]
el=np.linspace(90,0,H//2)[:,None]                       # elevation per row
up=np.minimum(up,14)*1.75
lum=up.mean(2,keepdims=True); sat=1.12; up=np.maximum(lum+(up-lum)*sat,0)
up*=np.array([0.98,1.03,1.05],np.float32)               # BGR: a touch warmer
t=1-np.exp(-up*0.92)                                    # soft photographic shoulder
s=np.power(np.clip(t,0,1),1/2.2)
haze=np.array([0.80,0.885,0.93],np.float32); k=(np.clip((11-el)/11,0,1)**1.6*0.72)[...,None]; s=s*(1-k)+haze*k
o=cv2.resize((np.clip(s,0,1)*255).astype(np.uint8),(4096,1024),interpolation=cv2.INTER_AREA)
cv2.imwrite(O+'RealSky_Afternoon.jpg',o,[1,94])
