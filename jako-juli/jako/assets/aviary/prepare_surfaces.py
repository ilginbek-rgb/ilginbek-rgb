"""Rebuild the small application textures from the project atlas and a Poly Haven HDRI.

Usage: python prepare_surfaces.py path/to/studio_small_03_1k.hdr
Authoring dependencies: numpy, Pillow. The application uses the baked outputs.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

root = Path(__file__).resolve().parent
atlas = Image.open(root.parent / "jako-pozlar.png").convert("RGBA")
wing = atlas.crop((22, 498, 280, 872))
mask = Image.new("L", wing.size, 0)
# Isolate the near wing at the shoulder. The original alpha defines the feather tips.
outline = [(12, 0), (200, 0), (244, 145), (248, 224), (249, 253),
           (259, 282), (278, 311), (251, 335), (199, 351),
           (166, 380), (30, 341), (7, 237)]
ImageDraw.Draw(mask).polygon([(x-22, y-8) for x,y in outline], fill=255)
alpha = np.minimum(np.asarray(wing.getchannel("A")), np.asarray(mask.filter(ImageFilter.GaussianBlur(.7))))
wing.putalpha(Image.fromarray(alpha))
wing.save(root / "kanat.png", optimize=True)

def read_rgbe(path):
    with open(path, "rb") as f:
        while f.readline().strip():
            pass
        _, h, _, w = f.readline().split()
        h, w = int(h), int(w)
        out = np.empty((h,w,4), dtype=np.uint8)
        for y in range(h):
            assert f.read(4) == bytes([2,2,w>>8,w&255])
            for c in range(4):
                x = 0
                while x < w:
                    n = f.read(1)[0]
                    if n > 128:
                        n -= 128
                        out[y,x:x+n,c] = f.read(1)[0]
                    else:
                        out[y,x:x+n,c] = np.frombuffer(f.read(n), dtype=np.uint8)
                    x += n
    linear = out[:,:,:3] * np.exp2(out[:,:,3:4].astype(float)-136)
    return np.power(linear/(.28+linear),1/2.2)

env = read_rgbe(sys.argv[1])
# A turned steel surface reflects the studio with a different elevation at each ring.
v,u = np.mgrid[0:256,0:1024]
phi = u * 2*np.pi/1024
slope = -.28 + .49*(v/255)
normal = np.stack((np.cos(phi),slope,np.sin(phi)),axis=-1)
normal /= np.linalg.norm(normal,axis=-1,keepdims=True)
eye = np.array([0,.17,.985])
reflect = 2*np.sum(normal*eye,axis=-1)[:,:,None]*normal-eye
lon = np.arctan2(reflect[:,:,2],reflect[:,:,0])/(2*np.pi)+.5
lat = np.arccos(np.clip(reflect[:,:,1],-1,1))/np.pi
rgb = env[(lat*(env.shape[0]-1)).astype(int),((lon%1)*(env.shape[1]-1)).astype(int)]
steel = Image.fromarray(np.uint8(255*np.clip(.10+.88*rgb,0,1))).filter(ImageFilter.GaussianBlur(2.6))
grain = np.random.default_rng(38).normal(0,1.8,(256,1,1))
Image.fromarray(np.uint8(np.clip(np.asarray(steel)+grain,0,255))).save(root/"celik.jpg",quality=94)

# A rolled drinking cup has inward, outward and upward facing sections. Reflect the
# studio in the measured wall normal at each ring instead of treating it as one cylinder.
profile=np.array([[.003,.002],[.139,.002],[.172,.012],[.193,.047],[.221,.133],[.245,.194],[.258,.201],
    [.263,.209],[.260,.217],[.252,.221],[.245,.218],[.237,.209],[.228,.187],[.210,.131],[.184,.061],[.157,.034],[.124,.027],[.001,.027]])
profile*=np.array([1.16,.80])
tangent=np.gradient(profile,axis=0);theta=np.unwrap(np.arctan2(-tangent[:,0],tangent[:,1]))
vv,uu=np.mgrid[0:512,0:1024];aa=2*np.pi*uu/1024;theta=np.interp(vv/511*(len(profile)-1),np.arange(len(profile)),theta)
n=np.stack([np.cos(theta)*np.cos(aa),np.sin(theta),np.cos(theta)*np.sin(aa)],axis=-1)
eye=np.array([0,np.sin(np.deg2rad(22)),np.cos(np.deg2rad(22))]);ref=2*np.sum(n*eye,axis=-1)[:,:,None]*n-eye
lon=np.arctan2(ref[:,:,2],ref[:,:,0])/(2*np.pi)+.5;lat=np.arccos(np.clip(ref[:,:,1],-1,1))/np.pi
tone=env[(lat*(env.shape[0]-1)).astype(int),((lon%1)*(env.shape[1]-1)).astype(int)]
tone=np.asarray(Image.fromarray(np.uint8(255*np.clip(tone,0,1))).filter(ImageFilter.GaussianBlur(3.2))).astype(float)
brushing=np.random.default_rng(42).normal(0,1.1,(512,1,1))
Image.fromarray(np.uint8(np.clip(53+tone*.71+brushing,0,255))).save(root/"kap-celik.jpg",quality=95)
