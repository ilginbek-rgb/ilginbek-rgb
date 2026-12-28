using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace Tunek
{
    // Only a coarse visual difference map is carried to the next scan. A change proposes
    // a closer look; presence always requires bird evidence in pixels from the current frame.
    internal sealed class MotionAttention
    {
        const int Step=5;
        int width,height;
        byte[] previous;
        public List<Rectangle> Changed(Bitmap image){
            int w=Math.Max(1,image.Width/Step),h=Math.Max(1,image.Height/Step);
            var active=new bool[w*h];byte[] current;
            using(var small=new Bitmap(image,w,h)){
                var bits=small.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                int stride=bits.Stride;
                try{current=new byte[stride*h];Marshal.Copy(bits.Scan0,current,0,current.Length);}
                finally{small.UnlockBits(bits);}
                if(previous!=null&&w==width&&h==height){
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                        int p=y*stride+3*x;
                        active[y*w+x]=Math.Abs(previous[p]-current[p])+Math.Abs(previous[p+1]-current[p+1])+Math.Abs(previous[p+2]-current[p+2])>75;
                    }
                }
            }
            previous=current;width=w;height=h;
            var parts=new List<Tuple<double,Rectangle>>();
            var queue=new Queue<int>();
            for(int i=0;i<active.Length;i++)if(active[i]){
                int left=w,top=h,right=0,bottom=0,n=0;
                active[i]=false;queue.Enqueue(i);
                while(queue.Count>0){
                    int j=queue.Dequeue(),x=j%w,y=j/w;n++;
                    left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                    for(int yy=Math.Max(0,y-1);yy<=Math.Min(h-1,y+1);yy++)for(int xx=Math.Max(0,x-1);xx<=Math.Min(w-1,x+1);xx++){
                        int k=yy*w+xx;if(active[k]){active[k]=false;queue.Enqueue(k);}
                    }
                }
                int rw=(right-left+1)*Step,rh=(bottom-top+1)*Step;
                if(n<7||rh<18||rw<10||rh>260||rw>330||rw>rh*4)continue;
                int side=Math.Min(Math.Min(image.Width,image.Height),Math.Min(420,Math.Max(142,Math.Max(rw,rh)*2)));
                int tx=Math.Max(0,Math.Min(image.Width-side,(right+left)*Step/2-side/2));
                int ty=Math.Max(0,Math.Min(image.Height-side,(bottom+top)*Step/2-side/2));
                double density=n/(double)((right-left+1)*(bottom-top+1));
                parts.Add(Tuple.Create(Math.Min(1,density*2)*Math.Min(1,rh/75.0),new Rectangle(tx,ty,side,side)));
            }
            return parts.OrderByDescending(p=>p.Item1).Take(6).Select(p=>p.Item2).ToList();
        }
    }
}
