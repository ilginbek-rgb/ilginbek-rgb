using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static double ProfileDot(double[] x,double[] y){
            double sum=0;
            for(int j=0;j<6;j++)sum+=x[j]*y[j];
            return sum;
        }

        // Recreate the projection as a sum of past signed updates.
        // Each update is parallel to an earlier residual. Fit its scalar
        // amplitude from the equilibrium along that direction, without
        // evolving a six-dimensional vector or reading the stored slopes.
        static double RecentReference(List<ProfileEvent> past,ProfileEvent current){
            var p=current.Frozen.Value;
            double end=past[past.Count-1].End;
            double projection=0,mass=0,squares=0,baseLoss=0,revisedLoss=0,gain=0,power=0;
            foreach(var e in past){
                if(!e.Frozen.HasValue)continue;
                projection+=e.Amplitude*Math.Pow(.995,end-e.End)*ProfileDot(e.Residual,current.Residual);
                double w=ReliefMass(.85,end,e.End,e.Weight);
                mass+=w;squares+=ReliefMass(.85*.85,end,e.End,e.Weight);
                var older=e.Frozen.Value;
                double change=older.Recent-older.Combined,residual=e.Measured-older.Combined;
                gain+=w*change*residual;power+=w*change*change;
                baseLoss+=w*residual*residual;
                revisedLoss+=w*Math.Pow(e.Measured-older.Revised,2);
            }
            double load=0;foreach(double part in current.Parts)load+=part;
            double recent=Math.Min(Math.Tanh(load),Math.Max(Math.Tanh(load-6),p.Baseline+projection));
            double expected=0,typical=0;
            if(mass>=1&&mass*mass>=6*squares){
                typical=Math.Sqrt(revisedLoss/mass);
                if(power>1e-16*mass){
                    // Locate the minimum of the penalised paired error.
                    double left=0,right=1;
                    for(int i=0;i<60;i++){
                        double mid=.5*(left+right);
                        double slope=2*(power*mid-gain)+6*baseLoss*squares/(mass*mass);
                        if(slope<0)left=mid;else right=mid;
                    }
                    expected=left;
                }
            }
            double norm=ProfileDot(current.Residual,current.Residual);
            if(norm>1e-18){
                double speed=Math.Log(2)*norm/(.01+norm),rate=speed-Math.Log(.995);
                double target=(current.Measured-p.Baseline)*speed/rate;
                double after=target+(projection-target)*Math.Exp(-rate*current.Weight);
                current.Amplitude=(after-projection*Math.Pow(.995,current.Weight))/norm;
            }
            double revised=p.Combined+expected*(recent-p.Combined);
            return Math.Max(Math.Max(Math.Abs(recent-p.Recent),Math.Abs(p.RecentShare-expected)),
                Math.Max(Math.Abs(revised-p.Revised),Math.Abs(typical-p.RevisedError)));
        }

        // Change which pair carries information, without reversing a
        // coefficient. The signal can also return after a brief absence.
        // The fit receives neither the change point nor the pair index.
        static void RecentSwitch(double credit,int span){
            const int runs=64,length=192;
            double old=0,revised=0,start=0,early=0,end=0,late=0;
            var bins=new double[12];
            int wins=0;
            for(int i=0;i<runs;i++){
                var h=new ReliefHistory();var rng=new Random(539705+i);
                int train=rng.Next(260,381);
                double gain=0;
                for(int j=0;j<train+length;j++){
                    int t=j-train;
                    double level=.28+.18*rng.NextDouble();
                    double x=.15*(2*rng.NextDouble()-1),z=.15*(2*rng.NextDouble()-1);
                    var drives=new[]{Math.Sqrt(level+x),Math.Sqrt(level-x),
                        Math.Sqrt(level+z),Math.Sqrt(level-z),.7,.5};
                    h.Open(SoundCue,3*j,3*j+1,drives);
                    var p=h.Pending;
                    double raw=.8*(level-.37)+(t>=0&&t<span?z:x)+.11*(2*rng.NextDouble()-1);
                    if(t>=0){
                        double y=Math.Tanh(raw);
                        var m=p.Value.Mix;
                        double a=m.HasValue?m.Value.Combined:p.Value.Expected.Adaptive;
                        double b=m.HasValue?m.Value.Revised:p.Value.Expected.Adaptive;
                        double first=(a-y)*(a-y),second=(b-y)*(b-y);
                        old+=first;revised+=second;gain+=first-second;
                        bins[2*(t/32)]+=first/(32*runs);
                        bins[2*(t/32)+1]+=second/(32*runs);
                        if(t<32){start+=first;early+=second;}
                        if(t>=length-32){end+=first;late+=second;}
                    }
                    h.Observe(3*j+2,raw,credit);
                }
                if(gain>1e-10)wins++;
            }
            Console.WriteLine("    Adaptive switch {0} span {1} {2:F8}/{3:F8} first {4:F8}/{5:F8} last {6:F8}/{7:F8} wins {8}",
                credit,span,old/(runs*length),revised/(runs*length),start/(runs*32),early/(runs*32),
                end/(runs*32),late/(runs*32),wins);
            if(span==192)Console.WriteLine("    Adaptive blocks {0} {1}",credit,string.Join(" ",bins));
            if(span==192||span>0&&credit==1)
                Check(revised<old&&wins>runs/2,"Rahatlamayı haber veren ihtiyaç çifti değiştiğinde yakın geçmiş, dizilerin çoğunda hatayı azaltıyor");
            else Check(revised<=old*1.02,"Sabit ilişkide veya kısa ve zayıf değişimde tahmin hatasındaki artış sınırlı kalıyor");
        }

        // Replay the same input with its credit divided into 37 parts.
        // An independent midpoint integration checks every slope, even
        // when there is no informative direction in the current example.
        static void RecentFitChecks(){
            var one=new ReliefHistory.RecentFit();var parts=new ReliefHistory.RecentFit();
            var rng=new Random(73388);
            var b=new double[6];var x=new double[6];var mid=new double[6];
            var unit=new double[6];
            double worst=0,separate=0;
            const int steps=2048;
            for(int i=0;i<128;i++){
                double scale=i%6==0?0:i%5==0?1e-8:.25;
                for(int j=0;j<6;j++)x[j]=scale*(2*rng.NextDouble()-1);
                double credit=i%9==0?1:rng.NextDouble(),target=rng.NextDouble()-.5;
                bool absent=i%13==0;
                if(absent)Array.Clear(x,0,x.Length);
                one.Update(absent?null:x,0,target,credit);
                for(int j=0;j<37;j++)parts.Update(absent?null:x,0,target,credit/37);
                double k=Math.Log(2)/(.01+ProfileDot(x,x)),leak=Math.Log(.995),dt=credit/steps;
                for(int t=0;t<steps;t++){
                    double a=k*(target-ProfileDot(x,b));
                    for(int j=0;j<6;j++)mid[j]=b[j]+.5*dt*(leak*b[j]+x[j]*a);
                    double c=k*(target-ProfileDot(x,mid));
                    for(int j=0;j<6;j++)b[j]+=dt*(leak*mid[j]+x[j]*c);
                }
                for(int j=0;j<6;j++){
                    unit[j]=1;
                    double observed=one.Read(unit,0);
                    separate=Math.Max(separate,Math.Abs(observed-parts.Read(unit,0)));
                    worst=Math.Max(worst,Math.Abs(observed-b[j]));
                    unit[j]=0;
                }
            }
            Console.WriteLine("    Adaptive integration {0} worst {1:E6} partition {2:E6}",128*6,worst,separate);
            Check(worst<1e-7&&separate<1e-11,
                "Sabit kanıtı 37 parçaya bölmek güncellemeyi büyütmüyor. Altı katsayı bağımsız zaman adımlarıyla uyuşuyor");
            foreach(double credit in new[]{.1,1.0})
                foreach(int span in new[]{0,48,192})RecentSwitch(credit,span);
        }
    }
}
