"""Bake the project's photographic plumage atlas into the UV islands of the CC0 mesh."""
import io
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

root = Path(__file__).resolve().parent
glb = (root / "jako.glb").read_bytes()
length, = struct.unpack_from("<I", glb, 12)
doc = json.loads(glb[20:20+length])
binary = glb[28+length:]

def view(index):
    desc = doc["bufferViews"][index]
    offset = desc.get("byteOffset", 0)
    return binary[offset:offset+desc["byteLength"]]

def accessor(index):
    desc = doc["accessors"][index]
    dtype = {5123:"<u2", 5125:"<u4", 5126:"<f4"}[desc["componentType"]]
    return np.frombuffer(view(desc["bufferView"]), dtype).reshape(desc["count"], -1)

pos, normal, uv, faces = [accessor(i) for i in range(4)]
faces = faces.reshape(-1, 3)
source = Image.open(io.BytesIO(view(doc["images"][0]["bufferView"]))).convert("RGB")
base = np.asarray(source)
result = base.copy()
breast=np.asarray(Image.open(root / "gogus-ornek.png").convert("RGB"))
nape = np.asarray(Image.open(root / "ense-ornek.png").convert("RGB"))
portrait = np.asarray(Image.open(root.parent / "jako-pozlar.png").convert("RGBA"))
# Corresponding anatomical landmarks in model side elevation and the standing atlas image.
points = np.array([
    [342,42,386,26], [364,43,415,28], [388,53,446,42], [367,70,414,64],
    [399,75,461,72], [405,86,470,85], [418,102,482,103], [400,133,466,140],
    [378,125,437,119], [341,148,404,149], [309,120,363,111],
    [276,85,316,68], [250,116,291,122], [242,139,297,152],
    [190,164,217,180], [150,218,163,235], [103,278,115,325], [34,337,64,426],
    [82,333,104,391], [149,305,178,329], [225,252,282,260],
    [260,185,322,186], [268,214,318,225], [301,217,384,252],
    [284,254,369,304], [251,292,326,365], [224,306,255,402],
    [164,303,166,382], [101,349,112,418], [51,405,69,453],
    [70,402,90,452], [220,331,262,435], [275,336,380,442],
], dtype=float)

def radial(a,b):
    d2 = ((a[:,None,:]-b[None,:,:])**2).sum(axis=2)
    return d2 * np.log(np.maximum(d2, 1.e-14))

xy = points[:,:2] / 450
targets = points[:,2:]
p = np.column_stack((np.ones(len(xy)), xy))
system = np.block([[radial(xy,xy) + np.eye(len(xy))*0.00004, p], [p.T, np.zeros((3,3))]])
coeff = np.linalg.solve(system, np.vstack((targets,np.zeros((3,2)))))
yy, xx = np.mgrid[0:452,0:452]
q = np.column_stack((xx.ravel(), yy.ravel())) / 450
lookup = (np.column_stack((radial(q,xy), np.ones(len(q)), q)) @ coeff).reshape(452,452,2)
feather_mask = Image.fromarray(portrait[:,:,3]).filter(ImageFilter.MinFilter(13)).filter(ImageFilter.GaussianBlur(6))
coverage = np.asarray(feather_mask)
def smooth(a,b,x):
    t = np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)
def sample_rgb(image,x,y):
    x=np.clip(x,0,image.shape[1]-1.001)
    y=np.clip(y,0,image.shape[0]-1.001)
    i,j=x.astype(int),y.astype(int)
    u,v=(x-i)[:,None],(y-j)[:,None]
    return (1-v)*((1-u)*image[j,i]+u*image[j,i+1])+v*((1-u)*image[j+1,i]+u*image[j+1,i+1])
w, h = source.size
painted=np.zeros((h,w),bool)
for tri in faces:
    t = uv[tri] * np.array([w,h]) - .5
    x0,y0 = np.maximum(0,np.floor(t.min(axis=0)).astype(int))
    x1,y1 = np.minimum([w-1,h-1],np.ceil(t.max(axis=0)).astype(int))
    if x0>x1 or y0>y1:
        continue
    a,b,c = t
    det = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    if abs(det)<.01:
        continue
    y,x = np.mgrid[y0:y1+1,x0:x1+1]
    u=((x-a[0])*(c[1]-a[1])-(y-a[1])*(c[0]-a[0]))/det
    v=((b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]))/det
    inside=(u>=-.012)&(v>=-.012)&(u+v<=1.012)
    x,y,u,v = x[inside],y[inside],u[inside],v[inside]
    if not len(x):
        continue
    bary = np.column_stack((1-u-v,u,v))
    xyz = bary@pos[tri]
    normals = bary@normal[tri]
    gx=np.clip(225+205*xyz[:,2],0,450)
    gy=np.clip(226-205*xyz[:,1],0,450)
    i,j = gx.astype(int),gy.astype(int)
    fx,fy=(gx-i)[:,None],(gy-j)[:,None]
    sx,sy=((1-fy)*((1-fx)*lookup[j,i]+fx*lookup[j,i+1])+fy*((1-fx)*lookup[j+1,i]+fx*lookup[j+1,i+1])).T
    # Toward the midline, front feathers continue around the cylindrical throat.
    # Fade into the native beak and crown material to preserve their true orientation.
    i,j=np.clip(sx,0,510).astype(int),np.clip(sy,0,480).astype(int)
    photo=sample_rgb(portrait,sx.clip(0,510),sy.clip(0,480))
    old=base[y,x].astype(float)
    redness=(old[:,0]-old[:,1])>35
    is_beak=(gy<141)&(gx>370)&(old.max(axis=1)<85)
    side=np.clip((np.abs(xyz[:,0])-.042)/.13,0,1)
    alpha=(coverage[j,i]/255)*(.44+.53*side)
    # Keep red tail feathers from transferring to grey back or folded flight feathers.
    spill=(photo[:,0]>photo[:,1]*1.18+10)&~redness
    photo[spill,:3]=np.repeat(photo[spill,:3].mean(axis=1)[:,None],3,axis=1)
    alpha[spill]*=.18
    tail_color=redness & (xyz[:,1]<-.23) & (xyz[:,2]<-.17)
    alpha[tail_color]*=.28
    alpha[is_beak]*=.34
    alpha*=1-.68*(1-smooth(72,101,gy))*(1-smooth(.2,.82,side))
    alpha*=1-.90*smooth(295,322,gy)*smooth(162,192,gx)
    # Wrap the throat and breast around the front instead of projecting a silhouette down the sternum.
    front=(1-smooth(.11,.29,np.abs(xyz[:,0])))*smooth(.12,.49,normals[:,2])
    front*=smooth(115,155,gy)*(1-smooth(286,316,gy))
    fy=np.clip(161+(gy-140)*.98,137,313).astype(int)
    fx=np.clip(369-(fy-165)*.25-64*np.abs(xyz[:,0]),304,379).astype(int)
    photo[:,:3]+=front[:,None]*(portrait[fy,fx,:3]-photo[:,:3])
    alpha+=front*(.83-alpha)
    back=(1-smooth(-.03,.30,xyz[:,2]))*(1-smooth(.25,.55,xyz[:,1]))
    back*=smooth(-.53,-.30,xyz[:,1])*smooth(.08,.70,normals[:,1]-normals[:,2]*.75)
    bx=np.clip(225+np.abs(xyz[:,0])*99+xyz[:,2]*40,161,274).astype(int)
    by=np.clip(210+(0.27-xyz[:,2])*91,175,290).astype(int)
    photo[:,:3]+=back[:,None]*(portrait[by,bx,:3]-photo[:,:3])
    alpha+=back*(.98-alpha)
    # Wrap the feather tracts round the breastbone; frontal plumage must not be a stretched side view.
    bx3,by3,bz3=xyz.T
    angle=np.arctan2(bx3,bz3-(.035+.59*by3))
    tract=(1-smooth(.88,1.49,abs(angle)))*smooth(-.39,-.15,by3)*(1-smooth(.48,.73,by3+.26*(bz3-.40)))
    tract*=1-smooth(.48,.69,bz3-.22*by3)
    v=np.clip((.69-by3-.13*(bz3-.21))*.95+.045*np.sin(2.4*angle),.008,.985)
    u=(.51+.65*angle+.055*np.sin(v*3.4))%1
    rgb=sample_rgb(breast,u*(breast.shape[1]-1),v*(breast.shape[0]-1))
    photo[:,:3]+=tract[:,None]*(rgb-photo[:,:3])
    alpha+=tract*(.97-alpha)
    # Cylindrical grain flows down the nape, wrapping continuously across its rear centreline.
    # Work in the original mesh coordinates (the runtime rig adds a translation).
    neck_axis=.35+.52*(by3-.37)
    angle=np.arctan2(bx3,neck_axis-bz3)
    rear=(1-smooth(.97,1.77,np.abs(angle)))*smooth(.18,.39,by3)*(1-smooth(.84,.99,by3))
    rear*=1-smooth(.20,.64,normals[:,2])
    arc=angle*(.40-.075*smooth(.4,.8,by3))
    nu=(.52+arc*3.22+.042*np.sin(by3*7))%1
    nv=(.11+(.92-by3)*3.05+.054*angle**2+.009*np.sin(angle*5.2))%1
    def patch(x,y):
        return sample_rgb(nape,x*(nape.shape[1]-1),y*(nape.shape[0]-1))
    # Crossfade the photograph's border instead of repeating a sharp seam at the mid-neck.
    u0=.16+.84*nu;v0=.16+.84*nv
    wx=smooth(.82,1.,nu)[:,None];wy=smooth(.82,1.,nv)[:,None]
    u1=np.maximum(0,u0-.84);v1=np.maximum(0,v0-.84)
    feather=(1-wy)*((1-wx)*patch(u0,v0)+wx*patch(u1,v0))+wy*((1-wx)*patch(u0,v1)+wx*patch(u1,v1))
    # Preserve the broad tonal transition into the existing grey crown and mantle.
    feather=feather*.93+np.clip((photo[:,:3].mean(axis=1)-106)*.15,-7,11)[:,None]
    photo[:,:3]+=rear[:,None]*(feather-photo[:,:3])
    alpha+=rear*(.98-alpha)
    painted[y,x]=True
    result[y,x]=np.clip(old*(1-alpha[:,None]) + photo[:,:3]*alpha[:,None],0,255)
# Pad UV islands so mip filtering does not pull the old tint back into a feather edge.
for _ in range(3):
    previous=painted.copy()
    for axis,step in [(0,1),(0,-1),(1,1),(1,-1)]:
        shifted=np.roll(previous,step,axis=axis)
        if axis==0: shifted[0 if step==1 else -1,:]=False
        else: shifted[:,0 if step==1 else -1]=False
        fill=shifted & ~painted
        result[fill]=np.roll(result,step,axis=axis)[fill]
        painted[fill]=True
# Toe scales use an actual dorsal toe detail from the same material reference.
skin = Image.fromarray(portrait[430:437,253:275,:3]).resize((128,48), Image.Resampling.BICUBIC)
Image.fromarray(np.uint8(np.asarray(skin)*.79)).save(root / "ayak.jpg", quality=96)
Image.fromarray(result).save(root / "tuy.jpg", quality=96, subsampling=0)

# Unwrap two eyes in side elevation. The rig samples this continuous patch as the iris moves.
N=256
eyes=np.zeros((N*2,N*2,3),np.uint8)
for col,side in enumerate((-1,1)):
    depth=np.zeros((N,N)); tile=np.zeros((N,N,3),np.uint8)
    for tri in faces:
        points3=pos[tri]+[0,.415,-.07]
        xp=(.5+(points3[:,2]-.6232)/.134)*(N-1)
        yp=(.5-(points3[:,1]-1.1727)/.148)*(N-1)
        if min(xp)>N-1 or max(xp)<0 or min(yp)>N-1 or max(yp)<0: continue
        yy,xx=np.mgrid[max(0,int(min(yp))):min(N,int(max(yp))+2),max(0,int(min(xp))):min(N,int(max(xp))+2)]
        det=(xp[1]-xp[0])*(yp[2]-yp[0])-(xp[2]-xp[0])*(yp[1]-yp[0])
        if abs(det)<.01:continue
        u=((xx-xp[0])*(yp[2]-yp[0])-(yy-yp[0])*(xp[2]-xp[0]))/det
        v=((yy-yp[0])*(xp[1]-xp[0])-(xx-xp[0])*(yp[1]-yp[0]))/det
        bary=np.stack((1-u-v,u,v),axis=-1);d=bary@points3[:,0]*side
        keep=(bary.min(axis=-1)>=0)&(d>depth[yy,xx])
        uv_coord=bary[keep]@uv[tri]*[w,h]-.5
        tile[yy[keep],xx[keep]]=sample_rgb(result,uv_coord[:,0],uv_coord[:,1])
        depth[yy[keep],xx[keep]]=d[keep]
    eyes[:N,col*N:(col+1)*N]=tile
    yy,xx=np.mgrid[:N,:N]
    # Sample actual periocular skin outside the eye for the two mobile lids.
    skin_y=np.where(yy<N*.43, N*.15+yy*.075,N*.82+(yy-N*.43)*.10)
    closed=tile[skin_y.astype(int),xx].astype(float)
    eyes[N:,col*N:(col+1)*N]=np.uint8((closed*[.962,.935,.939]).clip(0,255))
Image.fromarray(eyes).save(root / "gozler.png")
