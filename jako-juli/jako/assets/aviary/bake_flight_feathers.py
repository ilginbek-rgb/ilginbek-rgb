"""Unwrap the feather specimens into UV strips for individual articulated vanes."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter

root = Path(__file__).resolve().parent
src = np.array(Image.open(root / "tuy-ornekleri.png").convert("RGBA"))
bands = [(0,330,16,839),(349,744,86,814),(757,1182,300,795),(1183,1536,397,800)]
width,height=320,896
top=np.zeros((height,width*4,3),float)
under=top.copy()
for col,(left,right,tip,base) in enumerate(bands):
    for j in range(height):
        t=j/(height-1)
        y=int(round(base+(tip-base)*t))
        row=src[y,left:right]
        occupied=np.flatnonzero(row[:,3]>150)
        if not len(occupied):
            occupied=np.flatnonzero(row[:,3]>20)
        a,b=occupied[[0,-1]]
        # Keep a subpixel margin at the fully opaque contour. Meshes carry the silhouette.
        xs=left+np.linspace(a+.025*(b-a),b-.025*(b-a),width)
        ix=xs.astype(int)
        f=(xs-ix)[:,None]
        rgb=(1-f)*src[y,ix,:3]+f*src[y,np.minimum(ix+1,right-1),:3]
        # The bases sit under the following row. Distal vanes retain their fine shaft and barbs.
        # Diffuse downsampling preserves the shaft without aliasing barbules into sparkling pixels.
        rgb=rgb*(.82+.18*min(1,t*3))
        if col==2: rgb=91+.69*(rgb-94)
        rgb*=1-.09*np.square(np.linspace(-1,1,width))[:,None]
        top[j,col*width:(col+1)*width]=rgb
        gain=[.88,.89,.86,.89][col]
        under[j,col*width:(col+1)*width]=rgb*gain+[15,21,32,28][col]
for data,name in [(top,"telek-ust.jpg"),(under,"telek-alt.jpg")]:
    image=Image.fromarray(np.uint8(np.clip(data,0,255))).resize((768,512),Image.Resampling.LANCZOS)
    image.filter(ImageFilter.GaussianBlur(.55)).save(root/name,quality=94,subsampling=0)

# Pigment and shaft contrast follow the existing Congo-grey scarlet tail reference.
second=top[:,width:2*width].mean(axis=2)
v,u=np.mgrid[0:height,0:width]
red=np.stack((108+.75*second,8+.22*second,16+.22*second),axis=-1)
red*= (.79+.21*np.sin(np.pi*.50*v/(height-1)))[:,:,None]
red*= (1-.08*(2*u/(width-1)-1)**2)[:,:,None]
Image.fromarray(np.uint8(red.clip(0,255))).resize((192,512),Image.Resampling.LANCZOS).save(root/"kuyruk.jpg",quality=95)
