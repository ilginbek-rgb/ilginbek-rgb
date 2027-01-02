using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent reference. Visit every quarter-pixel square and
        // pull its colour from the translated footprint, including holes.
        static void ContrastProjection(DateTime at){
            var rng=new Random(471024);
            int first=10*SpatialFrame.W+25;
            int[] steps={0,-1,1,-SpatialFrame.W,SpatialFrame.W};
            int measured=0,skipped=0;double worst=0;
            var frame=new SpatialFrame(EyeSample(0),at);
            for(int run=0;run<128;run++){
                Array.Clear(frame.Source,0,frame.Source.Length);
                int w=rng.Next(12,24),h=rng.Next(12,24);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int k=first+y*SpatialFrame.W+x;
                    bool seen=x==0||x==w-1||y==0||y==h-1||rng.NextDouble()<(run%2==0?.88:.45);
                    frame.Source[k]=seen?(byte)(15+rng.Next(2)):(byte)1;
                    for(int i=0;i<3;i++)frame.Bgr[4*k+i]=(byte)rng.Next(256);
                }
                var sample=EyeEvidence.Read(frame).Forms.Single();
                for(int move=0;move<5;move++){
                    var n=new int[16];var sum=new int[16,3];
                    for(int y=0;y<h*4;y++)for(int x=0;x<w*4;x++){
                        int k=first+y/4*SpatialFrame.W+x/4;
                        if(frame.Source[k]<15)continue;
                        int src=k-steps[move];
                        if(frame.Source[src]<15)src=k;
                        int slot=4*(y/h)+x/w;n[slot]++;
                        for(int i=0;i<3;i++)sum[slot,i]+=frame.Bgr[4*src+2-i];
                    }
                    if(n.Min()*2<w*h){
                        if(sample.Contrast!=null)throw new Exception("Incomplete coverage");
                        skipped++;break;
                    }
                    for(int q=0;q<4;q++)for(int i=0;i<3;i++){
                        int slot=8*(q/2)+2*(q%2),j=3*q+i;
                        double c=0;
                        for(int s=0;s<4;s++){
                            int k=slot+s%2+4*(s/2);
                            c+=(s==0||s==3?1:-1)*sum[k,i]/(double)n[k];
                        }
                        double reference=.5+c/(510+Math.Abs(c));
                        double actual=sample.Contrast[j]+(move==0?0:sample.Offsets.ContrastChange(move-1,j));
                        worst=Math.Max(worst,Math.Abs(reference-actual));measured++;
                    }
                }
            }
            Console.WriteLine("    Contrast reference {0} worst {1:E5} skipped {2}",measured,worst,skipped);
            Check(measured>0&&skipped>0&&measured+skipped*60==128*60&&worst<1e-12,
                "Farklı boyutlar ve delikli yüzeylerde yerel karşıtlık ile dört kayma bağımsız alan hesabıyla uyuşuyor");
            Array.Clear(frame.Source,0,frame.Source.Length);
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)frame.Source[first+y*SpatialFrame.W+x]=3;
            int cell=first+2*SpatialFrame.W+2;
            frame.Source[cell]=frame.Source[cell+1]=1;
            var half=EyeEvidence.Read(frame).Forms.Single();
            frame.Source[cell+SpatialFrame.W]=1;
            var partial=EyeEvidence.Read(frame).Forms.Single();
            Check(half.Contrast!=null&&partial.Contrast==null&&partial.Spread!=null,
                "Bir bölmenin yarısından azı göründüğünde yerel karşıtlık yok sayılıyor");
        }

        static void ContrastStorage(ColourTrials trials,DateTime at,string dir){
            var sample=trials.ReadPixels(BalancedTiles(new[]{255,0,0,0,0,255},3,false));
            var previous=WithoutContrast(sample);
            if(FormSignal.Average(new[]{new FormSignal(sample.Values,sample.Graded,sample.Spread,sample.Contrast),
                new FormSignal(previous.Values,previous.Graded,previous.Spread)}).Contrast!=null)
                throw new Exception("Mixed observations invented contrast");
            var bird=Fresh();bird.Time=200;
            var m=bird.Mind.Vision.Forms;
            ShowColour(m,at,0,0,true,previous);ShowColour(m,at,600,600,true,previous);
            var file=new Store(Path.Combine(dir,"karsit"));file.Save(bird);
            if(File.ReadAllText(file.FileName).Contains("LocalContrast"))throw new Exception("Backfilled contrast");
            var loaded=Store.Read(file.FileName);
            m=loaded.Mind.Vision.Forms;
            ShowColour(m,at,26000,26000,true,sample);
            ShowColour(m,at,26100,26000,true,sample);
            if(m.Patterns.Single().LocalContrast!=null)throw new Exception("Redraw learned contrast");
            ShowColour(m,at,26600,26600,true,sample);
            var first=m.Patterns.Single();
            if(first.LocalContrast.Centre==sample.Contrast||first.LocalContrast.Visits!=1||
                first.PigmentSpread.Visits!=2)throw new Exception("Aliased or inherited contrast");
            file.Save(loaded);
            var restored=Store.Read(file.FileName).Mind.Vision.Forms;
            var form=restored.Patterns.Single();
            var unit=form.LocalContrast;
            if(!restored.Valid(200)||unit.Visits!=1||!unit.Centre.SequenceEqual(sample.Contrast))
                throw new Exception("Lost contrast");
            int bad=0;
            unit.Visits=3;if(!restored.Valid(200))bad++;
            unit.Visits=0;if(!restored.Valid(200))bad++;
            unit.Visits=1;
            foreach(var p in new[]{new double[11],new double[13],null,Enumerable.Repeat(double.NaN,12).ToArray(),
                Enumerable.Repeat(1.01,12).ToArray(),Enumerable.Repeat(-.01,12).ToArray()}){
                unit.Centre=p;if(!restored.Valid(200))bad++;
            }
            unit.Centre=(double[])sample.Contrast.Clone();
            form.PigmentSpread=null;if(!restored.Valid(200))bad++;
            Check(bad==9,"Eski belleğe karşıtlık ancak yeni ve doğrulanmış karşılaşmayla ekleniyor. Bozuk kayıtlar reddediliyor");
        }
        static void ContrastLimit(ColourTrials trials){
            var pixels=new int[192];
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)
                pixels[3*(8*y+x)+(((x+1)%4<2)==((y+1)%4<2)?0:2)]=255;
            var a=trials.ReadPixels(pixels);
            for(int i=0;i<192;i+=3){pixels[i]=255-pixels[i];pixels[i+2]=255-pixels[i+2];}
            var b=trials.ReadPixels(pixels);
            Check(a.Contrast.All(v=>v==.5)&&b.Contrast.All(v=>v==.5)&&trials.Test(a,b,true)==1,
                "Her küçük bölmede eşit kalan iki ince desen hâlâ karışıyor");
        }
        static void FormContrastChecks(DateTime at,string dir){
            var trials=new ColourTrials(at);
            ContrastProjection(at);ContrastStorage(trials,at,dir);ContrastLimit(trials);
            ContrastCatalogue(trials);ContrastPalettes(trials);ContrastMonochrome(trials);
        }
    }
}
