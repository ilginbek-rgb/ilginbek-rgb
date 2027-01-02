using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Select connected shapes spanning their 4 by 4 box. The grouping
        // key uses only cell counts and the three original shape moments.
        static bool SpansBox(int bits){
            return (bits&15)!=0&&(bits&0xf000)!=0&&(bits&0x1111)!=0&&(bits&0x8888)!=0;
        }
        static int OutlineGroup(int bits){
            if(!SpansBox(bits))return -1;
            int visited=bits&-bits;
            for(int j=0;j<16&&visited!=bits;j++)
                visited=bits&(visited|(visited<<4)|(visited>>4)|((visited&0x7777)<<1)|((visited&0xeeee)>>1));
            if(visited!=bits)return -1;
            int n=0,x=0,y=0,v=0;
            for(int k=0;k<16;k++)if((bits&(1<<k))!=0){
                n++;x+=Math.Abs(2*(k%4)-3);y+=Math.Abs(2*(k/4)-3);v+=k/4;
            }
            return n+32*(x+64*(y+64*v));
        }

        // New asymmetric silhouettes on a different grid. A spine and
        // contiguous row segments guarantee connectivity. Leave the top
        // and bottom occupied, including when a vertical strip disappears.
        static void OutlineTransfer(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            var rng=new Random(788145);
            foreach(int n in new[]{5,7,9}){
                const int runs=1024;
                int mirrors=0,scaled=0,oldCover=0,cover=0,oldWide=0,wide=0;
                int suggested=0,weak=0,recovered=0,reflected=0,mirrorNew=0,distinct=0;
                for(int run=0;run<runs;run++){
                    int spine=rng.Next(1,n-1);
                    var left=new int[n];var right=new int[n];
                    for(int i=0;i<n;i++){
                        left[i]=rng.Next(0,spine+1);right[i]=rng.Next(spine,n);
                    }
                    left[rng.Next(n)]=0;right[rng.Next(n)]=n-1;
                    bool symmetric=true;
                    for(int i=0;i<n;i++)if(left[i]+right[i]!=n-1)symmetric=false;
                    if(symmetric){run--;continue;}
                    // Hide up to two columns but keep the box
                    // fixed. Never hide the central spine or a boundary.
                    bool low=spine>=n/2,foreground=false;
                    Func<int,bool,int,EyeEvidence.Sample> render=(side,mirror,hidden)=>{
                        Array.Clear(f.Source,0,f.Source.Length);
                        for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                            int j=n*(2*y+1)/(2*side),i=n*(2*x+1)/(2*side);
                            int k=(8+y)*SpatialFrame.W+28+x;
                            if(i>0&&i<n-1&&(low?i<spine&&spine-i<=hidden:i>spine&&i-spine<=hidden)){
                                if(foreground){f.Source[k]=1;f.Distance[k]=.4f;}
                                continue;
                            }
                            if(mirror)i=n-1-i;
                            if(i<left[j]||i>right[j])continue;
                            f.Source[k]=3;f.Distance[k]=.6f;
                            f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
                        }
                        return EyeEvidence.Read(f).Forms.Single();
                    };
                    var a=render(n*4,false,0);var previous=WithoutOutline(a);
                    var other=render(n*4,true,0);
                    if(trials.Test(previous,WithoutOutline(other),true)!=1)
                        throw new Exception("Reflection changed earlier evidence");
                    int directMirror=trials.Test(a,other,true);mirrors+=directMirror;
                    scaled+=trials.Test(a,render(n*3+1,false,0),true);
                    var thin=render(n*4,false,1);var thick=render(n*4,false,2);
                    oldCover+=trials.Test(previous,WithoutOutline(thin),true);
                    cover+=trials.Test(a,thin,true);
                    int prior=trials.Test(previous,WithoutOutline(thick),true);oldWide+=prior;
                    int direct=trials.Test(a,thick,true);wide+=direct;
                    if(trials.PossibleBehind!=0)throw new Exception("Unmeasured foreground");
                    // The same missing strips now have a measurable surface
                    // in front. Keep the strip fixed when reflecting the shape.
                    foreground=true;
                    var front=render(n*4,false,2);
                    if(!GapView(front).Same(GapView(thick))||trials.Test(a,front,true)!=direct)
                        throw new Exception("Cover altered direct evidence");
                    suggested+=trials.PossibleBehind;
                    if(prior>direct){weak++;recovered+=trials.PossibleBehind;}
                    reflected+=trials.Test(a,render(n*4,true,2),true);
                    mirrorNew+=trials.PossibleBehind;
                    if(directMirror==0)distinct+=trials.PossibleBehind;
                }
                Console.WriteLine("    Outline transfer {0} n {1} mirror {2} scale {3} narrow {4}/{5} wide {6}/{7}",
                    n,runs,mirrors,scaled,oldCover,cover,oldWide,wide);
                Console.WriteLine("    Gap transfer {0} direct {1} possible {2} lost {3} flagged {4} reflected {5} possible {6} distinct {7}",
                    n,wide,suggested,weak,recovered,reflected,mirrorNew,distinct);
                Check(suggested>0&&wide+suggested<=runs&&reflected+mirrorNew<=runs&&
                    distinct==0&&(weak==0||recovered>0),
                    n+" · Öndeki engel doğrudan tanımayı değiştirmiyor, olası eşleşmeler ayrı sayılıyor");
                Check(mirrors<runs&&scaled>runs*.95&&cover<=oldCover&&wide<=oldWide,
                    n+" · Yeni ölçekte aynı şekil ve aynadaki şekil farklı eşleşme oranları veriyor");
            }
        }

        static void OutlineCatalogue(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            var groups=new Dictionary<int,List<EyeEvidence.Sample>>();
            int total=0,pairs=0,ties=0,before=0,after=0,maybe=0,baseMatches=0;
            int scale=0,oldOdd=0,odd=0,cover=0,oldKept=0,kept=0;
            for(int bits=0;bits<65536;bits++){
                int key=OutlineGroup(bits);
                if(key<0)continue;
                var a=Stencil(f,bits);var previous=WithoutOutline(a);
                List<EyeEvidence.Sample> group;
                if(!groups.TryGetValue(key,out group))groups[key]=group=new List<EyeEvidence.Sample>();
                foreach(var b in group){
                    pairs++;
                    before+=trials.Test(previous,WithoutOutline(b),true);
                    baseMatches+=trials.Test(WithoutCross(a),WithoutCross(b),true);
                    after+=trials.Test(a,b,true);maybe+=trials.Tentative;
                    if(FormOutline.Squared(a.Outline,b.Outline)==0)ties++;
                }
                group.Add(a);total++;
                // New origin and tag, with and without exact tiling.
                scale+=trials.Test(a,Stencil(f,bits,20,true),true);
                var resized=Stencil(f,bits,13,true);
                oldOdd+=trials.Test(previous,WithoutOutline(resized),true);
                odd+=trials.Test(a,resized,true);
                // One tile hidden, with the original box still visible.
                // The observer receives no hint about what disappeared.
                for(int k=0;k<16;k++){
                    int mask=bits&~(1<<k);
                    if(mask==bits||!SpansBox(mask))continue;
                    var partial=Stencil(f,mask);
                    oldKept+=trials.Test(previous,WithoutOutline(partial),true);
                    kept+=trials.Test(a,partial,true);
                    cover++;
                }
            }
            Console.WriteLine("    Outline catalogue {0} groups {1} pairs {2} direct {3}/{4} tentative {5} equal {6}",
                total,groups.Count,pairs,before,after,maybe,ties);
            Console.WriteLine("    Outline scale {0} odd {1}/{2} single cover {3} retained {4}/{5}",
                scale,oldOdd,odd,cover,oldKept,kept);
            Check(total==7943&&groups.Count==891&&pairs==64771&&before==pairs&&baseMatches==11873&&
                ties==59&&after==0&&maybe==0,"Sekiz ölçümle eşleşen 11.873 çiftin tamamı bu 4 × 4 katalogda ayrılıyor");
            Check(scale==total&&oldOdd==total&&odd==total&&kept==oldKept&&kept==cover&&cover==76304,
                "Farklı yerde ve ölçekte aynı şekil yeniden tanınıyor. Tek bölme örtülünce eski eşleşmeler korunuyor");
        }
    }
}
