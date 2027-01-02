using System;
using System.IO;
using System.Drawing;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void GradedWeights(){
            // Independently enumerate the distance to each of the ten
            // channel centres, including the wrap from magenta to red.
            var rng=new Random(122917);double worst=0;
            for(int i=0;i<8192;i++){
                var c=Color.FromArgb(rng.Next(256),rng.Next(256),rng.Next(256));
                var w=new double[FormSignal.Width];FormSignal.AddColour(c,w,0,0);
                var rgb=new[]{(int)c.R,c.G,c.B};
                int span=rgb.Max()-rgb.Min();
                double u=Math.Max(0,Math.Min(1,(2*span-33)/48.0));
                double grey=rgb.Average()/64;
                double hue=span==0?0:rgb.Max()==c.R?(double)(c.G-c.B)/span:
                    rgb.Max()==c.G?2+(double)(c.B-c.R)/span:4+(double)(c.R-c.G)/span;
                if(hue<0)hue+=6;
                for(int k=0;k<10;k++){
                    double distance=k<4?Math.Abs(Math.Max(.5,Math.Min(3.5,grey))-(k+.5)):
                        Math.Abs(hue-(k-3.5));
                    double weight=(k<4?1-u:u)*Math.Max(0,1-Math.Min(distance,6-distance));
                    worst=Math.Max(worst,Math.Abs(w[k]-weight));
                }
                if(w.Any(x=>x<0||x>1)||Math.Abs(w.Sum()-1)>1e-14)
                    throw new Exception("Colour mass changed");
            }
            Console.WriteLine("    Colour weights samples 8192 max {0:E5}",worst);
            Check(worst<1e-6,"Gri ve dairesel renk kanallarının toplam ağırlığı bir kalıyor");
        }
        // Rebuild every spatial coefficient from the visible subset by
        // centring coordinates first. Missing pixels carry no colour.
        static void GradedMoments(DateTime at){
            var rng=new Random(428391);
            var f=new SpatialFrame(EyeSample(0),at);
            double worst=0;
            for(int run=0;run<256;run++){
                double[,] rows=new double[120,15];
                int n=0;
                for(int y=0;y<10;y++)for(int x=0;x<12;x++){
                    int k=SpatialFrame.W*(y+16)+x+32;
                    f.Source[k]=0;
                    if(x>0&&x<11&&y>0&&y<9&&rng.NextDouble()<.55)continue;
                    f.Source[k]=3;
                    var c=Color.FromArgb(rng.Next(256),rng.Next(256),rng.Next(256));
                    f.Bgr[4*k]=c.B;f.Bgr[4*k+1]=c.G;f.Bgr[4*k+2]=c.R;
                    double[] bins=new double[FormSignal.Width];
                    FormSignal.AddColour(c,bins,0,0);
                    for(int i=0;i<10;i++)rows[n,i]=bins[i];
                    rows[n,10]=c.R/255.0;rows[n,11]=c.G/255.0;rows[n,12]=c.B/255.0;
                    rows[n,13]=(x+.5)/12;rows[n,14]=(y+.5)/10;
                    n++;
                }
                var sample=EyeEvidence.Read(f).Forms.Single();
                for(int axis=0;axis<2;axis++){
                    double mean=0;
                    for(int i=0;i<n;i++)mean+=rows[i,13+axis]/n;
                    for(int ch=0;ch<13;ch++){
                        double moment=0;
                        for(int i=0;i<n;i++)moment+=(rows[i,13+axis]-mean)*rows[i,ch]/n;
                        double reported=sample.Graded[10+13*axis+ch];
                        worst=Math.Max(worst,Math.Abs(moment-.5*(reported-.5)));
                    }
                }
                // Centre the colour response instead of the position.
                // This also checks the normalisation on asymmetric masks.
                if(!FormSpread.Valid(sample.Spread))throw new Exception("Invalid spread");
                for(int ch=0;ch<13;ch++){
                    double mean=0;
                    for(int i=0;i<n;i++)mean+=rows[i,ch]/n;
                    for(int j=0;j<3;j++){
                        double cov=0;
                        for(int i=0;i<n;i++){
                            double x=2*rows[i,13]-1,y=2*rows[i,14]-1;
                            cov+=(rows[i,ch]-mean)*(j==0?x*x:j==1?y*y:x*y)/n;
                        }
                        worst=Math.Max(worst,Math.Abs(cov-(sample.Spread[13*j+ch]-.5)));
                    }
                }
            }
            Console.WriteLine("    Colour moments 6656 linear and 9984 quadratic max {0:E5}",worst);
            Check(worst<1e-12,"Örtülen pikseller yön bilgisine katılmıyor. Renklerin konumu yalnız görünen alanın merkezine göre ölçülüyor");
        }
        // Select adjacent RGB values on opposite sides of each legacy
        // threshold. The two endpoints differ by one level per changed
        // component. Complementary directions cross the chroma threshold.
        static int ColourBorder(int boundary,bool upper){
            int d=upper?1:0;
            if(boundary<3)return (64*(boundary+1)-1+d)*0x10101;
            int k=(boundary-3)%6;
            int[] a={64,64,64};
            if(boundary<9){
                a[k/2]=220;
                if(k%2==0)a[(k/2+2)%3]=65-d;
                else a[(k/2+1)%3]=219+d;
            }else{
                a[k/2]=128+28+d;
                if(k%2==1)a[(k/2+1)%3]=128+28+d;
                a[(k/2+2)%3]=128;
                if(k%2==0)a[(k/2+1)%3]=128;
            }
            return a[0]*65536+a[1]*256+a[2];
        }
        static EyeEvidence.Sample ColourSurface(DateTime t,bool peer,int rgb,double lid){
            var eye=EyeSample(0,0,lid);var block=EyeBlock(t,.08,3);
            for(int i=0;i<4;i++)block.Parts[0].Colours[i]=rgb;
            string session=new string('b',32);
            var mesh=peer?SceneWire.Decode(SceneWire.Encode(block,eye,session),session,t):null;
            var frame=new SpatialRetina(eye,t).Observe(new RetinalField(144,80,RetinalAim.Centre,t),
                peer?null:block,mesh,null);
            var sample=EyeEvidence.Read(frame).Forms.Single();
            if(sample.External!=peer||sample.Graded.Length!=FormSignal.Width||Math.Abs(sample.Graded.Take(10).Sum()-1)>1e-10)
                throw new Exception("Missing colour evidence");
            return sample;
        }
        static void ShowColour(FormMemory memory,DateTime start,double ms,double capture,
            bool graded,params EyeEvidence.Sample[] samples){
            var time=start.AddMilliseconds(capture);
            var f=new SpatialFrame(EyeSample(0),start.AddMilliseconds(ms)){
                MeshSession="one",CameraAt=time,MeshAt=time,Evidence=new EyeEvidence()};
            foreach(var sample in samples)f.Evidence.Forms.Add(graded?sample:
                new EyeEvidence.Sample{Values=sample.Values,External=sample.External});
            memory.Observe(f,100+.001*ms);
        }
        static void GradedCrossings(DateTime at){
            int n=0,original=0,updated=0,mixed=0,changed=0;
            double far=0;
            foreach(bool peer in new[]{false,true})for(int i=0;i<15;i++){
                var a=ColourSurface(at,peer,ColourBorder(i,false),.15);
                var b=ColourSurface(at,peer,ColourBorder(i,true),.5);
                var other=ColourSurface(at,!peer,ColourBorder(i,true),0);
                if(VisualUnit.Distance(a.Values,b.Values)<1||VisualUnit.Distance(other.Graded,b.Graded)>1e-9)
                    throw new Exception("Expected distinct bins "+i);
                far=Math.Max(far,new FormSignal(a.Values,a.Graded).Distance(new FormSignal(b.Values,b.Graded)));
                foreach(bool swap in new[]{false,true})foreach(bool cross in new[]{false,true}){
                    var first=swap?b:a;
                    var next=cross?ColourSurface(at,!peer,ColourBorder(i,!swap),.25):swap?a:b;
                    foreach(bool graded in new[]{false,true}){
                        var m=new FormMemory();
                        ShowColour(m,at,0,0,graded,first);
                        ShowColour(m,at,600,600,graded,first);
                        if(m.Patterns.Count!=1||m.Familiar!=0)throw new Exception("One visit counted as two");
                        ShowColour(m,at,26000,26000,graded,next);
                        ShowColour(m,at,26600,26600,graded,next);
                        if(m.Familiar!=0)throw new Exception("Recognition read its own outcome");
                        ShowColour(m,at,27200,27200,graded,next);
                        if(!m.Valid(128))throw new Exception("Invalid learned form");
                        if(graded){
                            updated+=m.Familiar;
                            if(m.Patterns.Count!=1||m.Patterns[0].Pattern.Visits!=2||
                                m.Patterns[0].GradedPigment.Visits!=2)throw new Exception("Split form "+i);
                        }else original+=m.Familiar;
                    }
                    n++;
                }
                var history=new FormMemory();
                ShowColour(history,at,0,0,true,a);
                ShowColour(history,at,600,0,true,b);
                if(history.Patterns.Count!=0)throw new Exception("Redraw taught an appearance");
                ShowColour(history,at,1200,1200,true,b);
                mixed+=history.Patterns.Count;
                var separate=ColourSurface(at,peer,i<3?0xff0000:0x101010,0);
                ShowColour(history,at,26000,26000,true,separate);
                ShowColour(history,at,26600,26600,true,separate);
                ShowColour(history,at,27200,27200,true,separate);
                if(history.Patterns.Count==2&&history.Familiar==0)changed++;
            }
            Console.WriteLine("    Colour edges n {0} old {1} graded {2} straddling {3} separated {4} max {5:F7}",
                n,original,updated,mixed,changed,far);
            Check(n==120&&original==0&&updated==120&&changed==30&&mixed==30,
                "Sınırın iki yanındaki tek basamaklık renk farkı görünümü bölmüyor. Yeni görüntü yine iki ayrı çekim bekliyor");
        }
        static void GradedStorage(DateTime at,string dir){
            var a=ColourSurface(at,true,0x7f7f7f,0);var b=ColourSurface(at,true,0x808080,.4);
            var bird=Fresh();bird.Time=200;
            var m=bird.Mind.Vision.Forms;
            ShowColour(m,at,0,0,false,a);ShowColour(m,at,600,600,false,a);
            var file=new Store(dir);file.Save(bird);
            if(File.ReadAllText(file.FileName).Contains("GradedPigment"))
                throw new Exception("Invented profile in old memory");
            var loaded=Store.Read(file.FileName);
            m=loaded.Mind.Vision.Forms;
            ShowColour(m,at,26000,26000,true,a);ShowColour(m,at,26600,26600,true,a);
            var old=m.Patterns.Single();
            if(old.Pattern.Visits!=2||old.GradedPigment.Visits!=1||
                old.Pattern.Centre==a.Values||old.GradedPigment.Centre==a.Graded)
                throw new Exception("Missing or aliased measurement");
            file.Save(loaded);
            var restored=Store.Read(file.FileName).Mind.Vision.Forms;
            ShowColour(restored,at,28000,28000,true,b);
            var form=restored.Patterns.Single();
            if(restored.Familiar!=1||form.GradedPigment.Visits!=1||!restored.Valid(200)||
                !form.GradedPigment.Centre.SequenceEqual(old.GradedPigment.Centre))
                throw new Exception("Lost graded appearance");
            var units=form.GradedPigment;int bad=0;
            units.Visits=3;if(!restored.Valid(200))bad++;
            units.Visits=0;if(!restored.Valid(200))bad++;
            units.Visits=1;
            foreach(var p in new[]{new double[10],new double[FormSignal.Width],null,Enumerable.Repeat(double.NaN,FormSignal.Width).ToArray()}){
                units.Centre=p;if(!restored.Valid(200))bad++;
            }
            units.Centre=(double[])old.GradedPigment.Centre.Clone();
            units.Centre[12]+=.1;
            if(!restored.Valid(200))bad++;
            Check(bad==7,"Eski biçim belleği yeni renk dağılımını ancak doğrulanmış karşılaşmada ediniyor ve yeniden açınca koruyor");
        }
        static void GradedFormChecks(DateTime at,string dir){
            GradedWeights();GradedMoments(at);GradedCrossings(at);GradedStorage(at,Path.Combine(dir,"renk"));
        }
    }
}
