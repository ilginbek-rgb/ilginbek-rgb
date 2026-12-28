"""Correct the folded scan into a flight torso while retaining the red rectrices."""
import io,json,struct
from pathlib import Path
import numpy as np
from PIL import Image

root=Path(__file__).resolve().parent
raw=(root/"jako.glb").read_bytes()
length,=struct.unpack_from("<I",raw,12)
doc=json.loads(raw[20:20+length]); data=raw[28+length:]
def view(i):
    v=doc["bufferViews"][i]; pos=v.get("byteOffset",0)
    return data[pos:pos+v["byteLength"]]
def read(i):
    a=doc["accessors"][i]
    return np.frombuffer(view(a["bufferView"]),{5126:"<f4",5125:"<u4",5123:"<u2"}[a["componentType"]]).reshape(a["count"],-1)
def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)
def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1.e-10)
p0=read(0)+[0,.415,-.07]; n0=read(1); uv=read(2); faces=read(3).reshape(-1,3)
p,idx=np.unique(np.round(p0,6),axis=0,return_inverse=True)
tri=idx[faces]
edges=np.unique(np.sort(np.concatenate((tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]])),axis=1),axis=0)
a,b=np.concatenate((edges,edges[:,::-1])).T
count=np.maximum(1,np.bincount(a,minlength=len(p)))
def neighbors(v):
    out=np.zeros_like(v)
    np.add.at(out,a,v[b])
    return out/(count if v.ndim==1 else count[:,None])
def normals(coords):
    ns=np.zeros_like(coords)
    cross=np.cross(coords[tri[:,1]]-coords[tri[:,0]],coords[tri[:,2]]-coords[tri[:,0]])
    for i in range(3):np.add.at(ns,tri[:,i],cross)
    return unit(ns)
x,y,z=p.T
front=(1-smooth(.09,.32,abs(x)))*smooth(-.06,.26,z)*smooth(.12,.32,y)*(1-smooth(.96,1.08,y))
rest=p.copy()
for _ in range(4):rest+=.47*front[:,None]*(neighbors(rest)-rest)
texture=np.asarray(Image.open(io.BytesIO(view(doc["images"][0]["bufferView"]))).convert("RGB")).astype(float)
rgb=texture[(uv[:,1]*(texture.shape[0]-1)).astype(int),(uv[:,0]*(texture.shape[1]-1)).astype(int)]
redness=np.zeros(len(p))
np.maximum.at(redness,idx,smooth(18,73,rgb[:,0]-rgb[:,1]))
# The red tail exits below the folded primaries; reflected red light above the rump is not tail.
tail=redness*(1-smooth(-.04,.09,y-(z+.67)*.68))*(1-smooth(-.28,-.12,z))
tail=np.maximum(tail,(1-smooth(-.24,-.14,y))*(1-smooth(-.54,-.27,z)))
for _ in range(4):tail=.52*tail+.48*neighbors(tail)
collapse=smooth(.14,.66,-z)*(1-tail)
flight=rest.copy()
flight[:,2]+=np.maximum(0,-.16-z)*.85*collapse
flight[:,1]+=np.maximum(0,.27-y)*.77*collapse
flank=smooth(.13,.30,abs(x))*(1-smooth(.66,.87,y))*(1-smooth(.09,.39,z))
flight[:,0]*=1-.23*np.maximum(flank,collapse)
n=normals(rest); nf=normals(flight)
if np.median((n[idx]*n0).sum(axis=1))<0:n=-n;nf=-nf
for _ in range(2):
    n=unit(n+.58*front[:,None]*(neighbors(n)-n))
    nf=unit(nf+.47*(neighbors(nf)-nf))
# Preserve fine original normals around the eyes, feet and bill.
normal=unit(n0+front[idx,None]*(n[idx]-n0))
delta=flight-rest
change=smooth(0,.038,np.linalg.norm(delta,axis=1))
flight_normal=unit(normal+change[idx,None]*(nf[idx]-normal))
packed=np.column_stack((rest[idx],normal,delta[idx],flight_normal,tail[idx])).astype("<f4")
with open(root/"ucus-govdesi.bin","wb") as f:
    f.write(struct.pack("<I",len(packed)));f.write(packed.tobytes())
