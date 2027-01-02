using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class ProfileEvent {
            internal double[] Parts;
            internal double[] Residual;
            internal double Amplitude;
            internal double Previous,Measured,Weight,End;
            internal ReliefHistory.MixForecast? Frozen;
        }

        // Recreate the fit from individual synthetic rows. Orthogonalise
        // the design columns including a constant. Then solve the ridge
        // problem with sequential inverse updates on the raw components.
        static double ProfileCorrection(List<ProfileEvent> past,ProfileEvent current){
            int n=past.Count;
            var w=new double[n];var a=new double[n+1,13];
            for(int i=0;i<=n;i++){
                var row=i==n?current:past[i];
                double x=row.Parts.Sum(),z=row.Previous;
                a[i,0]=1;a[i,1]=x;a[i,2]=z;a[i,3]=x*x;a[i,4]=z*z;a[i,5]=x*z;
                for(int j=0;j<6;j++)a[i,6+j]=row.Parts[j];
                if(i==n)break;
                a[i,12]=row.Measured;
                w[i]=ReliefMass(.97,past[n-1].End,row.End,row.Weight);
            }
            double sum=w.Sum();
            for(int k=0;k<6;k++){
                double norm=0;
                for(int i=0;i<n;i++)norm+=w[i]*a[i,k]*a[i,k];
                if(norm<1e-14*sum)continue;
                for(int j=k+1;j<13;j++){
                    double product=0;
                    for(int i=0;i<n;i++)product+=w[i]*a[i,k]*a[i,j];
                    for(int i=0;i<=n;i++)a[i,j]-=a[i,k]*(product/norm);
                }
            }
            current.Residual=new double[6];
            for(int j=0;j<6;j++)current.Residual[j]=a[n,6+j];
            var p=new double[6,6];var coefficients=new double[6];var u=new double[6];
            for(int i=0;i<6;i++)p[i,i]=10000;
            for(int t=0;t<n;t++){
                double denominator=sum/w[t],error=a[t,12];
                for(int j=0;j<6;j++){
                    u[j]=0;
                    for(int k=0;k<6;k++)u[j]+=p[j,k]*a[t,k+6];
                    denominator+=u[j]*a[t,j+6];
                    error-=coefficients[j]*a[t,j+6];
                }
                for(int j=0;j<6;j++){
                    coefficients[j]+=u[j]*error/denominator;
                    for(int k=0;k<6;k++)p[j,k]-=u[j]*u[k]/denominator;
                }
            }
            double change=0;
            for(int i=0;i<6;i++)change+=coefficients[i]*a[n,6+i];
            return change;
        }

        // Rebuild every earlier error scale from the raw rows, then
        // accumulate the comparison in log odds. No fitted moments here.
        static double ProfileEvidence(List<ProfileEvent> past){
            double p=1.0/8;
            for(int i=0;i<past.Count;i++){
                var row=past[i];
                if(row.Frozen.HasValue){
                    double total=0,loss=0;
                    for(int j=0;j<i;j++){
                        var older=past[j];
                        if(!older.Frozen.HasValue)continue;
                        var m=older.Frozen.Value;
                        double smaller=Math.Min(Math.Abs(m.Baseline-older.Measured),
                            Math.Abs(m.Candidate-older.Measured));
                        double w=ReliefMass(.85,past[i-1].End,older.End,older.Weight);
                        total+=w;loss+=w*smaller*smaller;
                    }
                    var f=row.Frozen.Value;
                    double a=Math.Pow(row.Measured-f.Baseline,2),b=Math.Pow(row.Measured-f.Candidate,2);
                    double scale=total==0?Math.Max(a,b):loss/total;
                    double change=(a-b)/(2*scale+2e-16);
                    double logOdds=Math.Log(p/(1-p))+row.Weight*Math.Min(4,Math.Max(-4,change));
                    p=1/(1+Math.Exp(-logOdds));
                }
                p=.125+(p-.125)*Math.Pow(.98,row.Weight);
            }
            return Math.Max(0,(8*p-1)/7);
        }

        static double ProfileReference(List<ProfileEvent> past,ProfileEvent current,double adaptive){
            var forecast=current.Frozen.Value;
            double load=current.Parts.Sum(),low=Math.Tanh(load-6),high=Math.Tanh(load);
            double b=Math.Max(low,Math.Min(high,adaptive));
            double c=Math.Max(low,Math.Min(high,b+ProfileCorrection(past,current)));
            double worst=Math.Max(Math.Abs(forecast.Baseline-b),Math.Abs(forecast.Candidate-c));
            double mass=0,squares=0,baseLoss=0,mixedLoss=0,energy=0,gain=0;
            for(int i=0;i<past.Count;i++){
                var item=past[i];
                if(!item.Frozen.HasValue)continue;
                var f=item.Frozen.Value;
                double end=past[past.Count-1].End;
                double w=ReliefMass(.85,end,item.End,item.Weight);
                double a=f.Candidate-f.Baseline,y=item.Measured-f.Baseline;
                mass+=w;squares+=ReliefMass(.85*.85,end,item.End,item.Weight);
                baseLoss+=w*y*y;mixedLoss+=w*Math.Pow(item.Measured-f.Combined,2);
                energy+=w*a*a;gain+=w*a*y;
            }
            bool ready=mass>=1&&mass*mass>=6*squares;
            if(ready!=forecast.Comparable)throw new Exception("Mismatched paired history");
            double share=0;
            if(ready){
                worst=Math.Max(worst,Math.Abs(Math.Sqrt(baseLoss/mass)-forecast.BaseError));
                worst=Math.Max(worst,Math.Abs(Math.Sqrt(mixedLoss/mass)-forecast.CombinedError));
                if(energy>1e-16*mass){
                    double left=0,right=1;
                    for(int j=0;j<60;j++){
                        double mid=(left+right)*.5;
                        double derivative=2*(energy*mid-gain)+4*baseLoss/(mass*mass/squares);
                        if(derivative<0)left=mid;else right=mid;
                    }
                    share=left;
                }
            }
            worst=Math.Max(worst,Math.Abs(forecast.Regression-share));
            share=ready&&energy>1e-16*mass?ProfileEvidence(past)*(.5+share*.5):0;
            worst=Math.Max(worst,Math.Abs(forecast.Share-share));
            return Math.Max(worst,Math.Abs(forecast.Combined-(b+share*(c-b))));
        }

        static void ProfileBatch(){
            var history=new ReliefHistory();var mirror=new ReliefHistory();
            var log=new List<ProfileEvent>();var rng=new Random(462835);
            double previous=0,worst=0;int comparisons=0,scored=0;
            for(int i=0;i<480;i++){
                if(i==240){history.Clear();mirror.Clear();log.Clear();}
                double t=i*4;
                var drives=Enumerable.Range(0,6).Select(k=>.15+.7*rng.NextDouble()).ToArray();
                var parts=drives.Select(x=>x*x).ToArray();
                history.Open(FaceCue,t,t+1,drives);
                Array.Reverse(drives);mirror.Open(FaceCue,t,t+1,drives);
                Array.Clear(drives,0,6);
                double signal=.6*(parts[0]-parts[4]);
                int phase=i%240;
                double raw=(phase<80?signal:phase<128?0:-signal)+.15*(rng.NextDouble()-.5);
                var e=new ProfileEvent{Parts=parts,Measured=Math.Tanh(raw),Previous=previous,
                    Weight=.25+.75*rng.NextDouble(),Frozen=history.Pending.GetValueOrDefault().Mix};
                e.End=e.Weight+(log.Count==0?0:log[log.Count-1].End);
                var swapped=mirror.Pending.GetValueOrDefault().Mix;
                if(e.Frozen.HasValue!=swapped.HasValue)throw new Exception("Changed support under relabelling");
                if(e.Frozen.HasValue){
                    var m=e.Frozen.Value;
                    if(!(m.RecentShare>=0&&m.RecentShare<=1)||!m.Comparable&&m.RecentShare!=0||
                        !(m.Revised>=Math.Min(m.Combined,m.Recent)-1e-14&&
                          m.Revised<=Math.Max(m.Combined,m.Recent)+1e-14))
                        throw new Exception("Invalid weight for recent evidence");
                    worst=Math.Max(worst,ProfileReference(log,e,history.Pending.Value.Expected.Adaptive));
                    worst=Math.Max(worst,RecentReference(log,e));
                    worst=Math.Max(worst,Math.Abs(e.Frozen.Value.Revised-swapped.Value.Revised));
                    worst=Math.Max(worst,Math.Abs(e.Frozen.Value.Combined-swapped.Value.Combined));
                    comparisons++;
                    if(e.Frozen.Value.Comparable)scored++;
                }
                history.Observe(t+2,raw,e.Weight);mirror.Observe(t+2,raw,e.Weight);
                if(!Nullable.Equals(history.Latest.GetValueOrDefault().Before.Mix,e.Frozen))
                    throw new Exception("Updated a frozen comparison");
                var text=CareReading.ReliefLine(history.Latest,t+2);
                if(text.Contains("dağılımın ağırlığı")!=e.Frozen.GetValueOrDefault().Comparable||
                    text.Contains("Yakın deneyimlerle tahmin")!=e.Frozen.GetValueOrDefault().Comparable||
                    text!=CareReading.ReliefLine(history.Latest,t+2)||
                    CareReading.ReliefLine(history.Latest,t+8).Length!=0)
                    throw new Exception("Mix display not tied to a confirmed reading");
                if(i%240!=0)log.Add(e);
                previous=e.Measured;
            }
            Console.WriteLine("    Profile batch {0} scored {1} worst {2:E6}",comparisons,scored,worst);
            Check(comparisons>300&&scored>250&&worst<1e-8,
                "Yük bileşimi, tahmin ağırlığı ve önceki hatalar ayrı hesapla uyuşuyor. İhtiyaçların sıralaması sonucu değiştirmiyor");
        }

        // All three histories are identical until a single contrary
        // observation. Compare the next weights before another outcome.
        static double ProfileSurprise(double credit){
            var h=new ReliefHistory();var rng=new Random(54321);
            for(int i=0;i<130;i++){
                double x=.14*(2*rng.NextDouble()-1);
                if(i==128)x=.14;
                double[] drives={Math.Sqrt(.3+x),Math.Sqrt(.3-x),.5,.5,.5,.5};
                h.Open(FaceCue,3*i,3*i+1,drives);
                if(i==129)return h.Pending.Value.Mix.Value.Share;
                double raw=x;
                if(i==128){
                    var issued=h.Pending.Value.Mix.Value;
                    if(issued.Share<.85)throw new Exception("Missing original evidence");
                    raw=-x;
                    h.Observe(3*i+2,raw,credit);
                    if(!issued.Equals(h.Latest.Value.Before.Mix.Value))
                        throw new Exception("Evidence leaked into the past");
                }else h.Observe(3*i+2,raw,1);
            }
            throw new Exception("Missing next forecast");
        }

        static void ProfileBoundaries(){
            double slight=ProfileSurprise(.01),half=ProfileSurprise(.5),full=ProfileSurprise(1);
            Console.WriteLine("    Profile contrary credit {0:F5} {1:F5} {2:F5}",slight,half,full);
            Check(slight>half&&half>full&&full>=0&&slight<=1,
                "Aynı aykırı gözlemin ağırlığı arttıkça dağılıma verilen pay bir sonraki tahminde azalıyor");
            var h=new ReliefHistory();
            double[] d={.4,.4,.4,.4,.4,.4};
            for(int i=0;i<100;i++){
                double offset=(i%2==0?.04:-.04);
                d[0]=Math.Sqrt(.16+offset);d[1]=Math.Sqrt(.16-offset);
                h.Open(FaceCue,4*i,4*i+1,d);
                h.Observe(4*i+2,offset*(1+(i%7)*.15),1);
            }
            // Supply a new split in two drives that have never changed.
            if(!h.Latest.Value.Before.Mix.GetValueOrDefault().Comparable)
                throw new Exception("No supported comparison");
            d[2]=Math.Sqrt(.31);d[3]=Math.Sqrt(.01);
            h.Open(FaceCue,400,401,d);
            if(!h.Pending.HasValue||h.Pending.Value.Mix.HasValue)throw new Exception("Unseen direction");
            h.Interrupt();
            h.Open(FaceCue,404,405,d);
            if(h.Pending.HasValue)throw new Exception("Bridged interruption");
            h.Observe(406,.2,1);
            h.Open(FaceCue,405.9,407,d);
            if(h.Pending.HasValue)throw new Exception("Overlapping observation");
            h.Observe(408,.1,1);
            h.Open(SoundCue,410,411,d);
            if(h.Pending.HasValue)throw new Exception("Crossed cue boundary");
            h.Clear();
            Check(!h.Pending.HasValue&&!h.Latest.HasValue,
                "Yeni dağılıma uzak örnekler, örtüşen zamanlar ve ayrı duyumlar bir karşılaştırma oluşturmuyor");
        }
    }
}
