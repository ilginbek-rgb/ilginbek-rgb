using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent batch calculation. Project the entire vector of
        // earlier contrasts or clip fractions off a weighted orthonormal
        // basis for the preceding predictors. The final row is the query, with no training weight.
        static double[] LengthReplay(List<SpacingExample> past,List<double> lengths,SpacingExample query,
            double d,double[] baseline,bool magnitude=false,List<double> fractions=null,double f=0){
            var forecast=baseline.ToArray();
            int n=past.Count;
            int width=fractions!=null?5:magnitude?4:3;
            if(n<=width)return forecast;
            for(int p=0;p<36;p+=12){
                for(int i=0;i<12;i++)for(int j=0;j<12;j++){
                    double pair=query.First[p+i]*query.Middle[p+j];
                    if(pair==0)continue;
                    var w=new double[n];
                    var rows=new double[n,12];
                    for(int t=0;t<n;t++){
                        var h=past[t];
                        for(int m=0;m<12;m++){
                            int source=m-j+i;
                            if(source<0||source>=12)continue;
                            double vote=h.First[p+source]*h.Middle[p+m]*Math.Pow(.95,n-1-t);
                            if(vote==0)continue;
                            w[t]+=vote;
                            for(int k=0;k<12;k++){
                                int dest=k+j-m;
                                double amount=h.End[p+k]*vote;
                                if(dest>=0&&dest<12)rows[t,dest]+=amount;
                                else for(int l=0;l<12;l++)rows[t,l]+=amount*baseline[p+l];
                            }
                        }
                    }
                    var signed=lengths.Concat(new[]{d}).ToArray();
                    var residual=fractions==null?signed.Select(y=>magnitude?Math.Abs(y):y).ToArray():
                        fractions.Concat(new[]{f}).ToArray();
                    var basis=new List<double[]>();
                    for(int degree=0;degree<width;degree++){
                        var b=degree==4?signed.Select(Math.Abs).ToArray():degree==3?signed.ToArray():
                            past.Concat(new[]{query}).Select(r=>Math.Pow(r.Contrast,degree)).ToArray();
                        foreach(var column in basis){
                            double dot=0;
                            for(int t=0;t<n;t++)dot+=w[t]*b[t]*column[t];
                            for(int t=0;t<=n;t++)b[t]-=dot*column[t];
                        }
                        double norm=0,load=0;
                        for(int t=0;t<n;t++){norm+=w[t]*b[t]*b[t];load+=w[t]*b[t]*residual[t];}
                        for(int t=0;t<=n;t++){residual[t]-=load*b[t]/norm;b[t]/=Math.Sqrt(norm);}
                        basis.Add(b);
                    }
                    double prediction=(fractions!=null?f:magnitude?Math.Abs(d):d)-residual[n];
                    if(Math.Abs(prediction)>1+1e-9||(magnitude||fractions!=null)&&prediction< -1e-9)continue;
                    double denom=.1;
                    for(int t=0;t<n;t++)denom+=w[t]*residual[t]*residual[t];
                    for(int k=0;k<12;k++)for(int t=0;t<n;t++)
                        forecast[p+k]+=pair*residual[n]*residual[t]*rows[t,k]/denom;
                }
                double total=0;
                for(int k=p;k<p+12;k++)total+=forecast[k]=Math.Max(0,forecast[k]);
                for(int k=p;k<p+12;k++)forecast[k]/=total;
            }
            return forecast;
        }

        static void LengthArithmetic(){
            var reader=new CallShift.SpacingMemory();
            var timing=new List<double[]>();var corrected=new List<double[]>();var sizes=new List<double[]>();
            var past=new List<SpacingExample>();var lengths=new List<double>();
            var rng=new Random(13617);var times=new Random(7721);
            var fractions=new List<double>();var occupied=new List<double[]>();
            double discrepancy=0;int accepted=0,positive=0;
            Func<double[]> shape=()=>{
                var code=new byte[36];
                // Every active offset is represented from the first row.
                for(int i=0;i<36;i++)if(i%12==0||i%12==11||i%12==4)code[i]=(byte)rng.Next(1,256);
                return SequenceVector(code,false);
            };
            double worst=0,deviation=0;int tested=0,active=0,extra=0,weighted=0;
            for(int n=0;n<48;n++){
                double x=(n%5-2)*.25,d=rng.NextDouble()-.5;
                var h=new SpacingExample{First=shape(),Middle=shape(),End=shape(),Contrast=x};
                var baseline=shape();
                double f=.2+.6*times.NextDouble();
                reader.Issue(h.First,h.Middle,baseline,1-x,1+x,d,f);
                if(reader.Fill.HasValue)throw new Exception("Stale fraction estimate");
                if(reader.Duration.HasValue||reader.Magnitude.HasValue)throw new Exception("Stale duration estimate");
                var onset=reader.Complete(h.First,h.Middle,h.End);
                if(n>0){
                    var timed=ShiftMix(timing,baseline,SpacingReplay(past,h,baseline),h.End);
                    var candidate=LengthReplay(past,lengths,h,d,timed);
                    double share=ShiftShare(corrected);
                    var learned=ShiftMix(corrected,timed,candidate,h.End);
                    Func<double[],double> loss=v=>v.Zip(h.End,(a,b)=>Math.Abs(a-b)).Sum()/6;
                    var bySize=LengthReplay(past,lengths,h,d,learned,true);
                    double blend=ShiftShare(sizes);
                    var final=ShiftMix(sizes,learned,bySize,h.End);
                    var withFill=LengthReplay(past,lengths,h,d,final,false,fractions,f);
                    double fractionShare=ShiftShare(occupied);
                    var combined=ShiftMix(occupied,final,withFill,h.End);
                    if(reader.Fill.HasValue){
                        var t=reader.Fill.Value;
                        if(n<=5||t.Prior!=n||t.Contrast!=f)throw new Exception("Premature fraction evidence");
                        accepted++;if(t.Share>0)positive++;
                        discrepancy=new[]{discrepancy,Math.Abs(fractionShare-t.Share),Math.Abs(loss(combined)-t.Error),
                            Math.Abs(loss(withFill)-t.CandidateError)}.Max();
                    }else if(Math.Abs(loss(withFill)-loss(final))>1e-10)throw new Exception("Missing fraction evidence");
                    if(reader.Magnitude.HasValue){
                        var t=reader.Magnitude.Value;
                        if(n<=4||t.Prior!=n||t.Contrast!=Math.Abs(d))throw new Exception("Premature magnitude evidence");
                        extra++;if(t.Share>0)weighted++;
                        deviation=new[]{deviation,Math.Abs(blend-t.Share),Math.Abs(loss(final)-t.Error),
                            Math.Abs(loss(bySize)-t.CandidateError)}.Max();
                    }else if(Math.Abs(loss(bySize)-loss(learned))>1e-10)throw new Exception("Missing size evidence");
                    if(n<=3){
                        if(reader.Duration.HasValue)throw new Exception("Length confounded with onset spacing");
                    }else{
                        var v=reader.Duration.Value;
                        if(v.Prior!=n||v.Contrast!=d)throw new Exception("Wrong duration or credit");
                        tested++;if(v.Share>0)active++;
                        worst=new[]{worst,Math.Abs(v.Share-share),Math.Abs(v.Error-loss(learned)),
                            Math.Abs(v.CandidateError-loss(candidate)),Math.Abs(onset.Value.Error-loss(timed))}.Max();
                    }
                }
                past.Add(h);lengths.Add(d);fractions.Add(f);
            }
            reader.Interrupt();
            Console.WriteLine("    FILL batch n={0} active={1} error={2:E6}",accepted,positive,discrepancy);
            Check(accepted>=36&&positive>0&&discrepancy<1e-10&&!reader.Fill.HasValue,
                "Kesit payı · çok bantlı tahmin ve ağırlık tam geçmişten bağımsız hesapla eşleşiyor");
            Console.WriteLine("    MAGNITUDE batch n={0} active={1} error={2:E6}",extra,weighted,deviation);
            Check(extra>=40&&weighted>0&&deviation<1e-10&&!reader.Magnitude.HasValue,
                "Süre değişiminin büyüklüğü için yön ve aralıklar ayrılınca bağımsız hesap ağırlık ve hatayla uyuşuyor");
            Console.WriteLine("    DURATION batch n={0} active={1} error={2:E6}",tested,active,worst);
            Check(tested==44&&active>0&&worst<1e-10&&!reader.Duration.HasValue,
                "Süre düzeltmesi tam geçmişten dikleştirme ile hesaplanan 44 çok bantlı tahminle eşleşiyor");
        }

        // Completion of the next clip may reveal its duration, never
        // supply a predictor for its own spectrum. Simulated clip lengths
        // deliberately disagree with the device lengths in this fixture.
        static CallShift.TimingTrial LengthClock(double finalStart,double finalLength,int copies){
            var m=new CallTransition();var rng=new Random(315);
            for(int n=0;n<100;n++){
                double onset=n==99?finalStart:4200000+n;
                double length=n==99?finalLength:n%3==0?.125:n%3==1?.5:.25;
                var exposure=SequenceClip(10+n*copies);
                exposure.DeviceTime=new WordClock(onset+length,0,0,length);
                var shape=SequenceShape(rng.Next(2,7),4,4);
                for(int k=0;k<copies;k++)m.Observe(exposure,shape,exposure.At+.1,()=>onset+length+.1);
            }
            var value=m.Latest.Value.Shift.Value.Duration.Value;
            if(value.Prior!=96||m.Timed!=97||!NearToe(value.Contrast,-1.0/3))throw new Exception("Wrong capture lengths");
            m.Interrupt();
            var tone=SequenceShape(2,4,4);
            for(int n=1;n<=3;n++)m.Observe(SequenceClip(n),tone,n+.1);
            if(m.Timed!=97||m.Latest.Value.Shift.Value.Duration.HasValue)throw new Exception("Duration crossed interruption");
            m.Clear();
            for(int n=1;n<=6;n++)m.Observe(SequenceClip(n),tone,n+.1);
            if(m.Timed!=3||m.Latest.Value.Shift.Value.Duration.HasValue)throw new Exception("Duration survived clear");
            return value;
        }

        static void CallLengthChecks(){
            LengthArithmetic();
            var a=LengthClock(4200099,.125,1);var b=LengthClock(4200102,.625,4);
            Check(a.Equals(b),"Tahmin edilen sesin başlangıcı ve süresi, teslim saati ve yinelenen bildirimler tahmini değiştirmiyor");
            CallLengthStudy();
            ClipWaveCheck();
            CallMagnitudeChecks();
            CallFillChecks();
        }
    }
}
