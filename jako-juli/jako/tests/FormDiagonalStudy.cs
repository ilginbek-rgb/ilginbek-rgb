using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static EyeEvidence.Sample AxisOnly(EyeEvidence.Sample sample){
            var plain=WithoutOutline(sample);
            plain.Outline=sample.Outline;plain.CrossBands=sample.CrossBands;plain.Detail=sample.Detail;plain.Axis=sample.Axis;
            plain.AcrossGap=sample.AcrossGap;
            return plain;
        }

        sealed class DiagonalTrials {
            internal int Total,Direct,Axial,Extra,Offered,WrongView,Missing;
            internal int PriorDirect,PriorTotal,Lost,Gained;
            internal int Interpolated,OfferedFlank,BeforeAxis,BeforeAxisTotal;
            internal void Note(ColourTrials trials,EyeEvidence.Sample known,EyeEvidence.Sample query,bool distinct){
                Total++;
                if(query==null){Missing++;return;}
                // The old ten-channel record competes against the same
                // new evidence. No missing contrasts are reconstructed.
                var earlier=AxisOnly(query);earlier.ExtendedGap=query.ExtendedGap;
                int old=trials.Test(WithoutDetail(known),earlier,true);
                int prior=old+trials.PossibleBehind;
                PriorDirect+=old;PriorTotal+=prior;
                int before=trials.Test(known,AxisOnly(query),true);
                int axis=trials.PossibleBehind,shift=trials.Tentative;
                int direct=trials.Test(known,earlier,true);
                int extra=trials.PossibleBehind-axis;
                if(direct!=before||shift!=trials.Tentative||extra<0||
                    direct+shift+axis+extra>1)throw new Exception("Unmatched single-prototype comparison");
                Direct+=direct;Axial+=axis;Extra+=extra;
                if(query.AcrossRows.HasValue||query.AcrossColumns.HasValue)OfferedFlank++;
                int previous=trials.Test(OlderAxis(known),query,true);
                BeforeAxis+=previous;BeforeAxisTotal+=previous+trials.PossibleBehind;
                int result=trials.Test(known,query,true);
                int added=trials.PossibleBehind-axis-extra;
                if(result!=direct||added<0||trials.Tentative!=shift)
                    throw new Exception("Single-prototype flank conflict");
                Interpolated+=added;
                if(direct>old)throw new Exception("Stricter distance added a direct match");
                if(direct+axis+extra<prior)Lost++;
                if(direct+axis+extra>prior)Gained++;
                if(query.ExtendedGap.HasValue)Offered++;
                if(distinct)WrongView+=extra;
            }
            internal void Report(string label){
                Console.WriteLine("    Axis {0} direct={1}/{2} with hypotheses={3}/{4}",label,
                    BeforeAxis,Direct,BeforeAxisTotal,Direct+Axial+Extra+Interpolated);
                Console.WriteLine("    Span {0} offered={1} added={2}",label,OfferedFlank,Interpolated);
                Console.WriteLine("    Diagonal {0} n={1} extended={2} direct={3} axial={4} extra={5} distinct-extra={6} missing={7}",
                    label,Total,Offered,Direct,Axial,Extra,WrongView,Missing);
                Console.WriteLine("    Fine {0} direct={1}/{2} incl-gap={3}/{4} lost={5} gained={6}",
                    label,PriorDirect,Direct,PriorTotal,Direct+Axial+Extra,Lost,Gained);
            }
        }

        // Test a shape family and occluder slopes outside the original
        // eight by eight catalogue. The visible box can now shrink.
        static void DiagonalStudy(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            var original=new DiagonalTrials();var reflected=new DiagonalTrials();
            var unrelated=new DiagonalTrials();var changed=new DiagonalTrials();
            var rng=new Random(591203);
            const int runs=1024,side=32;
            for(int run=0;run<runs;run++){
                // A wavy band with varying width. The midline crosses
                // the image, and its visible ends remain in the box.
                double slope=(run%2==0?1:-1)*(.35+.55*rng.NextDouble());
                double phase=rng.NextDouble()*Math.PI*2;
                double radius=3+6*rng.NextDouble(),bend=1+3*rng.NextDouble();
                int cover=6+rng.Next(7);
                double skew=(rng.Next(7)-3)/5.0;
                Func<int,bool,EyeEvidence.Sample> render=(type,strip)=>{
                    Array.Clear(f.Source,0,f.Source.Length);
                    for(int j=0;j<side;j++)for(int i=0;i<side;i++){
                        double x=i+.5-side*.5,y=j+.5-side*.5;
                        int k=(8+j)*SpatialFrame.W+28+i;
                        if(strip&&Math.Abs(x-skew*y)<cover*.5){
                            f.Source[k]=1;f.Distance[k]=.4f;continue;
                        }
                        double u=type==1?-x:x;
                        double angle=phase+u*Math.PI/16;
                        double middle=slope*u+bend*Math.Sin(angle);
                        if(type==2)middle=6*Math.Cos(angle);
                        if(type==3)middle=slope*u-bend*Math.Sin(angle);
                        if(Math.Abs(y-middle)>radius+1.5*Math.Sin(2*angle))continue;
                        f.Source[k]=3;f.Distance[k]=.6f;
                        f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
                    }
                    var forms=EyeEvidence.Read(f).Forms;
                    return strip?forms.SingleOrDefault():forms.Single();
                };
                var a=render(0,false);
                original.Note(trials,a,render(0,true),false);
                foreach(int type in new[]{1,2,3}){
                    var other=render(type,false);
                    bool distinct=trials.Test(a,other,true)==0;
                    (type==1?reflected:type==2?unrelated:changed).Note(trials,a,render(type,true),distinct);
                }
            }
            original.Report("wave");reflected.Report("reflection");unrelated.Report("other");changed.Report("bend");
            Check(changed.Direct<changed.PriorDirect&&unrelated.Direct<unrelated.PriorDirect&&
                original.Direct==original.PriorDirect&&original.Lost<original.Total*.02,
                "İnce ayrıntılar farklı kıvrımları daha sık ayırıyor. Aynı bantta kaybedilen olasılıklar ayrıca sayılıyor");
            Check(original.Total==runs&&original.Extra>0&&original.Extra>reflected.Extra+unrelated.Extra,
                "Eğik örtüde çapraz kanıtın ek katkısı, yansıma ve farklı şekil kontrolleriyle ayrı ölçülüyor");
        }
    }
}
