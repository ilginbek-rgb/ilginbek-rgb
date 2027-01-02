using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void OffsetProjection(DateTime at){
            var rng=new Random(710893);
            var f=new SpatialFrame(EyeSample(0),at);
            int width=SpatialFrame.W;
            int[] steps={-1,1,-width,width};
            int n=0;double worst=0;
            // Directly move each visible sample in a synthetic footprint.
            // Alternate two tags of the same surface. Holes include pixels
            // belonging to another object with arbitrary colours.
            for(int run=0;run<128;run++){
                for(int y=0;y<12;y++)for(int x=0;x<16;x++){
                    int k=width*(y+10)+25+x;
                    bool visible=x==0||x==15||y==0||y==11||rng.NextDouble()<.55;
                    f.Source[k]=visible?(byte)(15+rng.Next(2)):(byte)4;
                    for(int i=0;i<3;i++)f.Bgr[4*k+i]=(byte)rng.Next(256);
                }
                var surface=EyeSurface.Split(f)[15];
                double[] original;FormOffsets offsets;
                var raw=surface.Features(f,out original,out offsets);
                var pixels=(byte[])f.Bgr.Clone();
                for(int direction=0;direction<4;direction++){
                    for(int y=0;y<12;y++)for(int x=0;x<16;x++){
                        int k=width*(y+10)+25+x,source=k-steps[direction];
                        if(f.Source[k]<15)continue;
                        if(f.Source[source]<15)source=k;
                        Array.Copy(pixels,4*source,f.Bgr,4*k,3);
                    }
                    double[] moved;FormOffsets ignored;
                    var r=surface.Features(f,out moved,out ignored);
                    for(int i=0;i<39;i++){
                        double change=i<36?moved[i]-original[i]:r[i-26]-raw[i-26];
                        worst=Math.Max(worst,Math.Abs(offsets.Change(direction,i)-change));
                        double spread=ignored.Spread[i]-offsets.Spread[i];
                        worst=Math.Max(worst,Math.Abs(offsets.SpreadChange(direction,i)-spread));
                        n++;
                    }
                    for(int i=13;i<18;i++)if(r[i]!=raw[i])throw new Exception("Changed outline");
                    Array.Copy(pixels,f.Bgr,pixels.Length);
                }
            }
            Console.WriteLine("    Offset coefficients {0} and {0} quadratic worst {1:E5}",n,worst);
            Check(n==19968&&worst<1e-12,
                "Dört yöndeki 39.936 değişim, örtü ve deliklerin kenarlarını aşmadan yeniden hesaplanan renk ve konum ölçüleriyle uyuşuyor");
        }

        static void OffsetEvidence(DateTime at){
            var trials=new ColourTrials(at);
            var palette=new[]{0,0,255,255,0,0,0,255,0,255,255,0};
            var train=trials.Read(palette);
            var test=trials.Read(palette,shifted:true);
            var known=new FormSignal(train.Values,train.Graded,train.Spread,train.Contrast);
            var novel=new FormSignal(test.Values,test.Graded,test.Spread,test.Contrast);
            if(known.Distance(novel)<=.255||test.Offsets.Distance(known,novel)>1e-7)
                throw new Exception("Expected a displaced pigment profile");
            var without=new EyeEvidence.Sample{Values=test.Values,Graded=test.Graded,Spread=test.Spread,Contrast=test.Contrast};
            int cases=0;
            foreach(bool duplicate in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(int reviews in new[]{1,2})foreach(bool old in new[]{false,true}){
                var memory=new FormMemory();
                ShowColour(memory,at,0,0,!old,train);ShowColour(memory,at,600,600,!old,train);
                if(reviews==2){
                    ShowColour(memory,at,26000,26000,true,train);
                    ShowColour(memory,at,26600,26600,true,train);
                }
                var source=memory.Patterns.Single();
                if(duplicate)memory.Patterns.Add(new LearnedForm{Pattern=source.Pattern,
                    GradedPigment=source.GradedPigment,PigmentSpread=source.PigmentSpread,LocalContrast=source.LocalContrast,
                    Last=source.Last});
                var first=reverse?without:test;var next=reverse?test:without;
                int expected=!duplicate&&!old&&reviews==2?1:0;
                for(int i=0;i<8;i++){
                    ShowColour(memory,at,30000+100*i,30000,true,first,next);
                    if(memory.Familiar!=0||memory.Observed!=2||memory.Shifted!=expected||
                        source.Pattern.Visits!=reviews||memory.Patterns.Count!=(duplicate?2:1))
                        throw new Exception("Shifted view gained votes or learned from a redraw");
                }
                memory.Break();
                if(memory.Shifted!=0)throw new Exception("Shift survived a break");
                cases++;
            }

            // Compare with a control that never saw the extra measurement.
            // The new view remains eligible for its own independent visits.
            var a=new FormMemory();var b=new FormMemory();
            foreach(int ms in new[]{0,600,26000,26600,52000,52600,53000,78000,78600,79200}){
                ShowColour(a,at,ms,ms,true,ms<52000?train:test);
                ShowColour(b,at,ms,ms,true,ms<52000?train:without);
                if(a.Patterns.Count!=b.Patterns.Count||a.Familiar!=b.Familiar||b.Shifted!=0)
                    throw new Exception("Tentative match altered subsequent learning");
                for(int i=0;i<a.Patterns.Count;i++){
                    var x=a.Patterns[i];var y=b.Patterns[i];
                    if(x.Last!=y.Last||x.Pattern.Visits!=y.Pattern.Visits||
                        x.GradedPigment.Visits!=y.GradedPigment.Visits||!x.Signal.Same(y.Signal))
                        throw new Exception("Predicted colours reached memory");
                }
            }
            Check(cases==16&&a.Patterns.Count==2&&a.Patterns.All(x=>x.Pattern.Visits==2)&&
                a.Familiar==1&&a.Shifted==0&&a.Valid(180),
                "Olası eşleşme kayıtlı biçimleri değiştirmiyor. İki görünüm kendi doğrulanmış karşılaşmalarıyla öğreniliyor");
        }
    }
}
