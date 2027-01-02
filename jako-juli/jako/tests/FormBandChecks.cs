using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static EyeEvidence.Sample WithoutCross(EyeEvidence.Sample sample){
            var previous=WithoutOutline(sample);previous.Outline=sample.Outline;
            if(sample.AcrossGap.HasValue){
                var g=sample.AcrossGap.Value;
                previous.AcrossGap=new FormSignal(g.Raw,g.Graded,g.Spread,g.Contrast,g.Outline);
            }
            if(sample.ExtendedGap.HasValue){
                var g=sample.ExtendedGap.Value;
                previous.ExtendedGap=new FormSignal(g.Raw,g.Graded,g.Spread,g.Contrast,g.Outline);
            }
            return previous;
        }

        static void CrossBandStorage(DateTime at,string dir){
            var f=new SpatialFrame(EyeSample(0),at);
            // Pair C in the original silhouette comparison.
            var a=Stencil(f,0x47e2);var b=Stencil(f,0x2e74);
            var prior=WithoutCross(a);
            var old=GapView(prior);var left=GapView(a);var right=GapView(b);
            if(old.Distance(right)>1e-12||Math.Abs(left.Distance(right)-Math.Sqrt(.5))>1e-12||
                left.Same(right)||FormSignal.Average(new[]{left,old}).CrossBands!=null||
                a.Offsets.Distance(right,left)<.7)
                throw new Exception("Cross-band separation or legacy comparison");
            int conflicts=0;
            foreach(bool reversed in new[]{true,false}){
                var bird=Fresh();bird.Time=300;
                var m=bird.Mind.Vision.Forms;
                foreach(int ms in new[]{0,600})ShowColour(m,at,ms,ms,true,prior);
                var store=new Store(Path.Combine(dir,"cross-"+reversed));store.Save(bird);
                if(File.ReadAllText(store.FileName).Contains("CrossBands"))throw new Exception("Invented old bands");
                bird=Store.Read(store.FileName);m=bird.Mind.Vision.Forms;
                foreach(int ms in new[]{26000,26600})ShowColour(m,at,ms,ms,true,reversed?b:a,reversed?a:b);
                var learned=m.Patterns.Single();
                if(learned.CrossBands!=null||learned.VisibleShape.Visits!=2)
                    throw new Exception("Updated incompatible details");
                ShowColour(m,at,53000,53000,true,a);ShowColour(m,at,53600,53000,true,a);
                if(learned.CrossBands!=null)throw new Exception("Learned a redraw");
                ShowColour(m,at,54200,54200,true,a);
                if(learned.CrossBands.Visits!=1||learned.VisibleShape.Visits!=3||
                    !learned.CrossBands.Centre.SequenceEqual(a.CrossBands))throw new Exception("Lost new channels");
                foreach(int ms in new[]{80000,80600,106000,106600})ShowColour(m,at,ms,ms,true,b);
                store.Save(bird);
                var read=Store.Read(store.FileName).Mind.Vision.Forms;
                if(!read.Valid(300)||read.Patterns.Count!=2||read.Patterns[0].CrossBands.Visits!=1||
                    !read.Patterns[1].CrossBands.Centre.SequenceEqual(b.CrossBands)||
                    read.Patterns[1].CrossBands.Visits!=2)throw new Exception("Lost band history");
                var record=read.Patterns[0];var unit=record.CrossBands;
                var saved=unit.Centre;
                foreach(var bad in new[]{null,new double[1],new double[3],new[]{.5,double.NaN},
                    new[]{.0,.0},new[]{.8,.8},new[]{.1,.2},new[]{.4,double.PositiveInfinity}}){
                    unit.Centre=bad;
                    if(read.Valid(300))throw new Exception("Invalid band values");
                }
                unit.Centre=saved;
                foreach(int bad in new[]{0,4}){
                    unit.Visits=bad;
                    if(read.Valid(300))throw new Exception("Invalid band count");
                }
                unit.Visits=1;record.VisibleShape=null;
                if(read.Valid(300))throw new Exception("Bands without outline");
                conflicts++;
            }
            Check(conflicts==2,"Aynı eski siluete uyan iki ayrı görünüm yeni yönleri karıştırmıyor. Tekrar çizim ve eski ziyaretler yeni kanıt sayılmıyor");
        }

        // Grow a connected patch by extending its frontier until it
        // spans the box. No central spine or contiguous-row assumption.
        static void CrossBandTransfer(DateTime at){
            var rng=new Random(138712);
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            const int n=8,runs=1024;
            var diagonal=new DiagonalTrials();var foil=new DiagonalTrials();
            int[] old=new int[6],current=new int[6],lost=new int[6],gained=new int[6];
            for(int run=0;run<runs;run++){
                var mask=new bool[n*n];mask[3*n+3]=true;
                int edges=0;
                while(edges!=15){
                    int k=rng.Next(mask.Length),x=k%n,y=k/n;
                    if(mask[k]||!(x>0&&mask[k-1]||x+1<n&&mask[k+1]||y>0&&mask[k-n]||y+1<n&&mask[k+n]))continue;
                    mask[k]=true;
                    edges|=(x==0?1:0)|(x==n-1?2:0)|(y==0?4:0)|(y==n-1?8:0);
                }
                if(Enumerable.Range(0,n*n).All(k=>mask[k]==mask[k/n*n+(n-1-k%n)])){run--;continue;}
                Func<int,bool,bool,EyeEvidence.Sample> render=(side,mirror,strip)=>{
                    Array.Clear(f.Source,0,f.Source.Length);
                    for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                        int j=n*(2*y+1)/(2*side),i=n*(2*x+1)/(2*side);
                        int k=(8+y)*SpatialFrame.W+28+x;
                        if(strip&&(i==3||i==4)){f.Source[k]=1;f.Distance[k]=.4f;continue;}
                        if(!mask[j*n+(mirror?n-1-i:i)])continue;
                        f.Source[k]=3;f.Distance[k]=.6f;
                        f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
                    }
                    return EyeEvidence.Read(f).Forms.Single();
                };
                var a=render(32,false,false);var previous=WithoutCross(a);
                var views=new[]{render(23,false,false),render(32,true,false),render(32,false,true),render(32,true,true)};
                diagonal.Note(trials,a,views[2],false);
                foil.Note(trials,a,views[3],trials.Test(a,views[1],true)==0);
                Action<int,int,int> note=(i,p,q)=>{
                    old[i]+=p;current[i]+=q;
                    if(q<p)lost[i]++;if(q>p)gained[i]++;
                };
                for(int i=0;i<views.Length;i++){
                    int p=trials.Test(previous,WithoutCross(views[i]),true);int possible=trials.PossibleBehind;
                    int q=trials.Test(a,views[i],true);
                    note(i,p,q);
                    if(i>=2)note(i+2,p+possible,q+trials.PossibleBehind);
                }
            }
            Console.WriteLine("    Cross transfer n {0} resize mirror cover mirror-cover cover+possible mirror-cover+possible old {1} now {2} lost {3} gain {4}",
                runs,string.Join(" ",old),string.Join(" ",current),string.Join(" ",lost),string.Join(" ",gained));
            diagonal.Report("patch");foil.Report("mirror-patch");
            Check(diagonal.Extra>0&&foil.WrongView==0&&current[0]>runs*.95&&lost[1]>0&&current[2]>0&&current[4]>=current[2]&&
                gained.Take(4).All(x=>x==0),"Yeni 8 × 8 şekillerde yansımalar daha iyi ayrılıyor. Örtü ve boyut değişimi ayrıca ölçülüyor");
        }
    }
}
