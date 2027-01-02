using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class SpacingExample {
            internal double Contrast;
            internal double[] First,Middle,End;
        }

        // Fit each destination independently from old examples. For a
        // given old middle band map every destination into the query
        // range. Distribute missing mass before fitting and use QR on
        // the centred design rather than accumulated normal equations.
        static double[] SpacingReplay(List<SpacingExample> past,SpacingExample query,double[] baseline){
            var result=baseline.ToArray();
            for(int p=0;p<36;p+=12){
                for(int i=0;i<12;i++)for(int j=0;j<12;j++){
                    double pair=query.First[p+i]*query.Middle[p+j];
                    if(pair==0)continue;
                    var rows=new List<double[]>();
                    for(int n=0;n<past.Count;n++){
                        var h=past[n];
                        for(int m=0;m<12;m++){
                            int source=m-j+i;
                            if(source<0||source>=12)continue;
                            double w=h.First[p+source]*h.Middle[p+m]*Math.Pow(.95,past.Count-1-n);
                            if(w==0)continue;
                            var row=new double[15];
                            row[0]=w;row[1]=h.Contrast;row[2]=h.Contrast*h.Contrast;
                            for(int k=0;k<12;k++){
                                int dest=k-m+j;
                                if(dest>=0&&dest<12)row[3+dest]+=h.End[p+k];
                                else for(int v=0;v<12;v++)row[3+v]+=h.End[p+k]*baseline[p+v];
                            }
                            rows.Add(row);
                        }
                    }
                    if(rows.Count==0)continue;
                    double amount=rows.Sum(r=>r[0]);
                    double u=rows.Sum(r=>r[0]*r[1])/amount,vv=rows.Sum(r=>r[0]*r[2])/amount;
                    for(int k=0;k<12;k++){
                        double a=Math.Sqrt(.1),b=0,c=Math.Sqrt(.4/15),d=0,e=0;
                        foreach(var row in rows){
                            double w=Math.Sqrt(row[0]);
                            MomentRow(w*(row[1]-u),w*(row[2]-vv),w*row[k+3],ref a,ref b,ref c,ref d,ref e);
                        }
                        double x=query.Contrast;
                        result[p+k]+=pair*((x-u)*(d-b*e/c)/a+(x*x-vv)*e/c);
                    }
                }
                double total=0;
                for(int k=p;k<p+12;k++)total+=result[k]=Math.Max(0,result[k]);
                for(int k=p;k<p+12;k++)result[k]/=total;
            }
            return result;
        }

        static void SpacingArithmetic(){
            var reader=new CallShift.SpacingMemory();
            var history=new List<SpacingExample>();var losses=new List<double[]>();
            var rng=new Random(87311);
            Func<double[]> code=()=>{
                var v=new byte[36];
                for(int p=0;p<36;p+=12)for(int j=0;j<3;j++)v[p+rng.Next(12)]=(byte)rng.Next(1,256);
                return SequenceVector(v,false);
            };
            double worst=0;
            for(int n=0;n<40;n++){
                double a=.25+2*rng.NextDouble(),b=.25+2*rng.NextDouble();
                var sample=new SpacingExample{First=code(),Middle=code(),End=code(),Contrast=(b-a)/(a+b)};
                var baseline=code();var supplied=baseline.ToArray();
                reader.Issue(sample.First,sample.Middle,supplied,a,b);
                Array.Clear(supplied,0,36);
                var scored=reader.Complete(sample.First,sample.Middle,sample.End);
                if(scored.HasValue!=(n>0)||reader.Complete(sample.First,sample.Middle,sample.End).HasValue||
                    reader.Observations!=n+1)throw new Exception("Repeated or premature interval score");
                if(n>0){
                    var t=scored.Value;
                    double share=ShiftShare(losses);
                    var candidate=SpacingReplay(history,sample,baseline);
                    var mixed=ShiftMix(losses,baseline,candidate,sample.End);
                    Func<double[],double> loss=v=>v.Zip(sample.End,(x,y)=>Math.Abs(x-y)).Sum()/6;
                    worst=new[]{worst,Math.Abs(share-t.Share),Math.Abs(t.Contrast-sample.Contrast),
                        Math.Abs(t.CandidateError-loss(candidate)),Math.Abs(t.Error-loss(mixed))}.Max();
                }
                history.Add(sample);
            }
            Check(worst<1e-10,"Çok bantlı 39 zaman tahmininde tam geçmiş ve bağımsız QR hesabı · en büyük fark "+worst);
        }

        // Capture spacing varies while simulated delivery stays regular.
        // Moving the final onset alone must leave its prediction unchanged.
        static CallShift.TimingTrial SpacingDevice(double finalInterval,double delivery,int copies){
            var m=new CallTransition();double end=3000000.25;
            for(int n=0;n<63;n++){
                double dt=n==62?finalInterval:n%3==0?1.5:.75;
                end+=dt;
                int band=3+n%3;
                var shape=SequenceShape(band,band,band);
                double now=10+n*delivery;
                double duration=copies==1?.25:n%2==0?.125:.375;
                double stamp=end-.25+duration;
                var clip=SequenceClip(now);
                clip.DeviceTime=new WordClock(stamp,0,0,duration);
                for(int i=0;i<copies;i++)m.Observe(clip,shape,now+.1,()=>stamp+.1);
            }
            var t=m.Latest.Value.Shift.Value.Timing.Value;
            if(m.Timed!=60||t.Prior!=59||!NearToe(t.Contrast,-1.0/3))throw new Exception("Wrong device interval");
            return t;
        }

        static void SpacingClock(){
            var a=SpacingDevice(.6,1,1);var b=SpacingDevice(4,2,3);
            Check(a.Equals(b),"Sonraki sesin başlangıcı, ses süresi, teslim hızı ve tekrarlanan okumalar önceki iki aygıt aralığıyla yapılan tahmini değiştirmiyor");
            var tone=SequenceShape(2,3,4);
            var m=new CallTransition();
            for(int link=0;link<3;link++)foreach(double delay in new[]{-SampleTime,0,SampleTime}){
                m.Clear();
                for(int n=0;n<4;n++){
                    double end=100+n*.75;int reads=0;
                    m.Observe(SequenceClip(n+1,end),tone,n+1.1,()=>n==link&&++reads==2?end+.5+delay:end+.1);
                }
                if(m.Timed!=(delay<=0?1:0))throw new Exception("Forecast available too late");
            }
            m.Clear();
            for(int n=1;n<=6;n++)m.Observe(SequenceClip(n),tone,n+.1);
            if(m.Timed!=3)throw new Exception("Missing observations");
            m.Interrupt();
            for(int n=7;n<=9;n++)m.Observe(SequenceClip(n),tone,n+.1);
            if(m.Timed!=3||m.Latest.Value.Shift.Value.Timing.HasValue)throw new Exception("Interrupted context leaked");
            m.Observe(SequenceClip(17.25+SampleTime),tone,17.4);
            m.Observe(SequenceClip(18),tone,18.1);
            m.Observe(SequenceClip(19),tone,19.1);
            if(m.Timed!=3||m.Latest.Value.Shift.Value.Timing.HasValue)throw new Exception("Time gap crossed");
            m.Clear();
            Check(m.Timed==0&&!m.Latest.HasValue,"Üç geçişin her birinde geç kalan tahmin, görünüm kopması ve uzun ara zaman bağlamını kesiyor");
        }

        static void CallSpacingChecks(){
            SpacingArithmetic();
            SpacingClock();
            CallSpacingStudy();
        }
    }
}
