using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static int[] BalancedTiles(int[] colours,int axis,bool inverse){
            var pixels=new int[192];
            for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                bool a=x<2||x>=6,b=y<2||y>=6;
                bool first=axis==0?a:axis==1?b:axis==2?(x<4)==(y<4):a==b;
                Array.Copy(colours,first==inverse?3:0,pixels,3*(8*y+x),3);
            }
            return pixels;
        }
        static EyeEvidence.Sample WithoutSpread(EyeEvidence.Sample sample){
            return new EyeEvidence.Sample{Values=sample.Values,Graded=sample.Graded,Offsets=sample.Offsets};
        }
        static void SpreadPairs(DateTime at,ColourTrials trials){
            var colours=new[]{255,0,0,0,0,255};
            for(int axis=0;axis<4;axis++){
                var a=trials.ReadPixels(BalancedTiles(colours,axis,false));
                var b=trials.ReadPixels(BalancedTiles(colours,axis,true));
                if(VisualUnit.Distance(a.Graded,b.Graded)>1e-12||VisualUnit.Distance(a.Values,b.Values)>1e-12)
                    throw new Exception("Unequal centroids");
                // Verify the old ambiguity before adding local evidence.
                if(axis==3&&trials.Test(WithoutContrast(a),WithoutContrast(b),true)!=1)
                    throw new Exception("Unbalanced fourth pair");
                if(trials.Test(a,b,true)!=0||trials.Tentative!=0)
                    throw new Exception("Unexpected evidence for a balanced pair");
                var m=new FormMemory();
                foreach(int ms in new[]{0,600,26000,26600,52000,52600,78000,78600})
                    ShowColour(m,at,ms,ms,true,(ms/26000)%2==0?a:b);
                ShowColour(m,at,80000,80000,true,a,b);
                if(m.Patterns.Count!=2||m.Familiar!=2||!m.Valid(200)||
                    m.Patterns.Any(p=>p.PigmentSpread.Visits!=2||p.LocalContrast.Visits!=2||p.Pattern.Visits!=2))
                    throw new Exception("Merged centre and border or diagonal views");
            }
            Check(true,"Dört kırmızı ve mavi çiftin her iki görünümü de ayrı öğreniliyor. Son çift için yerel karşıtlık gerekiyor");
        }
        static EyeEvidence.Sample WithoutContrast(EyeEvidence.Sample sample){
            return new EyeEvidence.Sample{Values=sample.Values,Graded=sample.Graded,Spread=sample.Spread,
                Offsets=sample.Offsets};
        }
        static void SpreadStudy(ColourTrials trials){
            var rng=new Random(731019);
            const int count=2048;
            for(int axis=0;axis<3;axis++){
                int old=0,direct=0,tentative=0,cast=0,castOld=0;
                for(int i=0;i<count;i++){
                    var palette=SurfacePalette(rng);
                    var pixels=BalancedTiles(palette,axis,i%2==0);
                    var a=trials.ReadPixels(pixels);
                    var b=trials.ReadPixels(BalancedTiles(palette,axis,i%2!=0));
                    var same=trials.ReadPixels(pixels,i%4<2?4:-4);
                    var previous=WithoutSpread(a);
                    old+=trials.Test(previous,WithoutSpread(b),true);
                    direct+=trials.Test(a,b,true);
                    tentative+=trials.Tentative;
                    castOld+=trials.Test(previous,WithoutSpread(same),true);
                    cast+=trials.Test(a,same,true);
                }
                Console.WriteLine("    Spread axis {0} n {1} inverted {2} to {3} tentative {4} cast {5} to {6}",
                    axis,count,old,direct,tentative,castOld,cast);
                Check(old==count&&direct+tentative<count/2&&cast>count*.9&&cast<=castOld,
                    "Renk merkezleri aynı kalınca da yer değiştirme ile hafif renk kayması ayrılıyor · "+axis);
            }
        }
        static void SpreadStorage(ColourTrials trials,DateTime at,string dir){
            var sample=trials.ReadPixels(BalancedTiles(new[]{255,0,0,0,0,255},0,false));
            var previous=WithoutSpread(sample);
            if(FormSignal.Average(new[]{new FormSignal(sample.Values,sample.Graded,sample.Spread),
                new FormSignal(previous.Values,previous.Graded)}).Spread!=null)
                throw new Exception("Mixed observations invented spatial evidence");
            var bird=Fresh();bird.Time=200;
            var m=bird.Mind.Vision.Forms;
            ShowColour(m,at,0,0,true,previous);ShowColour(m,at,600,600,true,previous);
            var file=new Store(Path.Combine(dir,"yayilim"));file.Save(bird);
            if(File.ReadAllText(file.FileName).Contains("PigmentSpread"))
                throw new Exception("Backfilled old memory");
            var loaded=Store.Read(file.FileName);
            m=loaded.Mind.Vision.Forms;
            ShowColour(m,at,26000,26000,true,sample);
            if(m.Patterns.Single().PigmentSpread!=null)throw new Exception("Unconfirmed evidence");
            ShowColour(m,at,26600,26600,true,sample);
            var first=m.Patterns.Single();
            if(first.PigmentSpread.Centre==sample.Spread||first.PigmentSpread.Visits!=1||
                first.Pattern.Visits!=2||first.GradedPigment.Visits!=2)
                throw new Exception("Inherited encounter count or aliased measurement");
            file.Save(loaded);
            var restored=Store.Read(file.FileName).Mind.Vision.Forms;
            var form=restored.Patterns.Single();
            var unit=form.PigmentSpread;
            if(!restored.Valid(200)||unit.Visits!=1||!unit.Centre.SequenceEqual(sample.Spread))
                throw new Exception("Lost spread");
            int bad=0;
            unit.Visits=3;if(!restored.Valid(200))bad++;
            unit.Visits=0;if(!restored.Valid(200))bad++;
            unit.Visits=1;
            foreach(var p in new[]{new double[38],new double[39],null,Enumerable.Repeat(double.NaN,39).ToArray()}){
                unit.Centre=p;if(!restored.Valid(200))bad++;
            }
            unit.Centre=(double[])sample.Spread.Clone();
            unit.Centre[0]+=.01;if(!restored.Valid(200))bad++;
            unit.Centre=(double[])sample.Spread.Clone();
            form.GradedPigment=null;if(!restored.Valid(200))bad++;
            Check(bad==8,"Eski renk belleği dağılımı yalnız yeni karşılaşmadan öğreniyor. Geçersiz kayıtlar reddediliyor");
        }
        static void FormSpreadChecks(DateTime at,string dir){
            var trials=new ColourTrials(at);
            SpreadPairs(at,trials);SpreadStudy(trials);SpreadStorage(trials,at,dir);
        }
    }
}
