using System;
using System.Collections.Generic;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        // Solve the ridge problem from a fresh list of weighted design
        // rows by Givens rotations, without the model's normal equations.
        static void MomentRow(double x,double m,double y,ref double a,ref double b,
            ref double c,ref double d,ref double e){
            double norm=Math.Sqrt(a*a+x*x),p=a/norm,q=x/norm;
            double v=p*m-q*b,w=p*y-q*d;
            a=norm;b=p*b+q*m;d=p*d+q*y;
            norm=Math.Sqrt(c*c+v*v);
            e=(c*e+v*w)/norm;c=norm;
        }
        static void MomentRegressionChecks(){
            var fit=new GripRelay.Fit();var log=new List<double[][]>();
            var rng=new Random(390520);
            for(int t=0;t<100;t++){
                var trial=fit.Issue();
                double a=1,b=0,c=1,d=0,e=0;
                for(int j=0;j<log.Count;j++){
                    double weight=Math.Pow(.95,(log.Count-1-j)*.5);
                    foreach(var row in log[j])
                        MomentRow(weight*row[0],weight*row[1],weight*row[2],ref a,ref b,ref c,ref d,ref e);
                }
                if(trial.MomentPrior!=log.Count||!NearToe(trial.MomentGain,e/c)||
                    !NearToe(trial.LevelGain,(d-b*e/c)/a))throw new Exception("Independent grip regression");
                var block=new double[8][];var observed=new GripRelay.Fit();
                for(int i=0;i<8;i++){
                    double x=t%5==0?0:rng.Next(-12,13);
                    double m=t%7==0?x:rng.Next(-105,106)/10.0;
                    double y=rng.NextDouble()-.5;
                    observed.Add(x,0,m,y);block[i]=new[]{x,m,y};
                }
                fit.Learn(observed);
                if(t%35!=0)log.Add(block);
            }
            Check(fit.Examples==80&&fit.Issue().MomentPrior==97,
                "Sayı ve yarım pencere farkı sıfırken de zaman bilgisi öğrenilebiliyor. 100 çözüm bağımsız QR hesabıyla uyuşuyor");
        }

        // Pulse trains from the normal plantar circuit. This particular
        // pressure step yields four impulses on one signed channel per toe.
        static void MomentClockChecks(){
            var g=new ForecastGrip();
            int tested=0,crossed=0,lastMoment=0,lastPhase=0;
            for(int start=1;start<=205;start++){
                g.Units.Clear();
                for(int t=0;t<=250;t++)g.Read(400*start+t,.5+(t>start&&t<=start+30 ? .3 : 0));
                var x=g.Memory.Input;
                if(x.Tick!=250)throw new Exception("Missing full window");
                for(int i=0;i<8;i++){
                    int sign=i<4?1:-1;
                    int sum=0,squared=0;
                    foreach(int lag in new[]{20,27,36,45}){
                        int k=2*(start+lag)-251;
                        sum+=sign*k;squared+=sign*(3*k*k-62499);
                    }
                    if(x.Balance[i]!=4*sign||x.Moment[i]!=sum||x.Quadratic[i]!=squared)
                        throw new Exception("Signed pulse moments");
                }
                if(start>1){
                    if(x.Moment[0]-lastMoment!=8)throw new Exception("Discontinuous clock");
                    if(lastPhase!=x.Phase[0])crossed++;
                }
                tested++;
                lastMoment=x.Moment[0];lastPhase=x.Phase[0];
            }
            Check(tested==205&&crossed==4,
                "Dört atım birlikte 1 ms kaydığında orta sınırdaki dört geçişte de zaman ağırlığı aynı miktarda değişiyor");
        }

        struct MomentOutcome {
            internal GripRelay.Trial Score;
            internal double Energy,Heat,Water,Shift,Prediction;
            internal int Moment,Phase;
        }
        // The first 32 grasps train on a difference between the two
        // feet. The next one changes only the split WITHIN each foot.
        // On this last grip the moving section starts from rest after
        // issue, enters contact at 450 ms and is still moving at 500 ms.
        static MomentOutcome MomentTransfer(int pattern,bool later,bool slow,bool reverse){
            var g=new ForecastGrip();var b=g.Rig.State;
            int seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            var traffic=new[]{new Window[500],new Window[500]};
            var result=new MomentOutcome();
            for(int n=0;n<=32;n++){
                bool novel=n==32;
                bool late=novel?later:n%4==0||n%4==3;
                int start=late?75:15;
                if(pattern==1)start+=late?60:0;
                if(pattern==2)start=novel?(late?106:105):late?190:15;
                int sign=(late?1:-1)*(novel&&reverse?-1:1);
                int offset=n*650;
                g.Units.Clear();
                for(int t=0;t<=500;t++){
                    double change=t>start&&t<=start+30 ? .3 : 0;
                    if(t>250){
                        double depth=novel?BranchDepth(Life.Unit((t-350)/200.0),1,slow):Life.Unit((t-250)/50.0);
                        change=sign*(novel ? .1 : .08)*depth;
                    }
                    g.Read(offset+t,.5+change,1,novel);
                    if(!novel||t==0)continue;
                    for(int foot=0;foot<2;foot++)for(int channel=0;channel<3;channel++)
                        traffic[foot][t-1].Include(g.Units.RawFoot(t,foot,channel));
                    if(t==250){
                        var x=g.Memory.Input;
                        result.Moment=x.Moment[0];result.Phase=x.Phase[0];
                        if(x.Tick!=250||x.Balance[0]!=4||x.Balance[2]!=-4||g.Memory.Latest.HasValue)
                            throw new Exception("Wrong input to new grip");
                    }
                    if(t==500)result.Shift=change;
                }
                if(g.Memory.Latest.HasValue)throw new Exception("Unconfirmed timing learned");
                g.Read(offset+501,.5+sign*(novel ? .1*BranchDepth(.755,1,slow) : .08),1,novel);
                var score=g.Memory.Latest.Value.Relays.Value;
                if(score.MomentPrior!=n||score.Prior!=n)throw new Exception("Timing clock changed");
                if(novel){
                    result.Score=score;
                    double sd=Math.Sqrt((250*250-1)/12.0);
                    result.Prediction=4*(4*score.LevelGain+result.Moment*score.MomentGain/(2*sd));
                    if(!NearToe(score.MomentError,Math.Abs(result.Shift-result.Prediction))||
                       !NearToe(score.HoldError,Math.Abs(result.Shift)))
                        throw new Exception("Outcome influenced the forecast");
                }
                g.Trace.Observe(b,g.Rig.Pose,null,10+(offset+550)*.001,null);
            }
            if(seed!=b.Seed||action!=b.Action||goal!=b.Target||intent!=b.Mind.Intention)
                throw new Exception("Grip observer changed a decision");
            // Charge the three raw channels once, irrespective of how
            // many alternative forecasts read the same impulse train.
            var bill=HeatWaterBalance.TransitBill(traffic[0],SensoryFlux(),traffic[1],8,0);
            result.Energy=SkinClosure(bill,8,0);
            result.Heat=bill.Body.StoredJ.Value;
            result.Water=bill.Body.WaterChangeMg.Value;
            return result;
        }
        static void MomentBranchChecks(){
            foreach(int pattern in new[]{0,1,2})foreach(bool reverse in new[]{false,true}){
                double[] coarse=new double[2],fine=new double[2],hold=new double[2];
                double[] energy=new double[2],heat=new double[2],water=new double[2];
                double[] predictions=new double[2],halves=new double[2];
                for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                    var r=MomentTransfer(pattern,i==1,j==0,reverse);var s=r.Score;
                    double half=4*(4*s.JointGain+r.Phase*s.TimingGain);
                    if(j==0){predictions[i]=r.Prediction;halves[i]=half;}
                    if(!NearToe(predictions[i],r.Prediction)||!NearToe(halves[i],half)||
                       !NearToe(s.TimedError,Math.Abs(half-r.Shift)))
                        throw new Exception("Forecast changed after branch entry");
                    hold[j]+=.5*s.HoldError;coarse[j]+=.5*s.TimedError;fine[j]+=.5*s.MomentError;
                    energy[j]+=.5*r.Energy;heat[j]+=.5*r.Heat;water[j]+=.5*r.Water;
                }
                Console.WriteLine("    Toe moment {0} reversed {1} · held {2:F8}/{3:F8} halves {4:F8}/{5:F8} linear {6:F8}/{7:F8} shift {8:F8}/{9:F8}",
                    pattern,reverse,hold[0],hold[1],coarse[0],coarse[1],fine[0],fine[1],halves[1]-halves[0],predictions[1]-predictions[0]);
                Console.WriteLine("    Toe balance · demand {0:F8}/{1:F8} heat {2:F8}/{3:F8} water {4:F8}/{5:F8}",
                    energy[0],energy[1],heat[0],heat[1],water[0],water[1]);
                if(!NearToe(hold[0],.04765625)||!NearToe(hold[1],.079296875))
                    throw new Exception("Branch speed control");
                if(pattern==0){
                    if(halves[0]!=halves[1]||!NearToe(coarse[0],hold[0])||!NearToe(coarse[1],hold[1])||
                        !NearToe(energy[0],6)||!NearToe(energy[1],6)||!NearToe(heat[0],heat[1])||
                        !NearToe(water[0],water[1]))throw new Exception("Unmatched timing or energy");
                    for(int j=0;j<2;j++)if(reverse?fine[j]<=hold[j]:fine[j]>=hold[j])
                        throw new Exception("Missing transfer or reversal cost");
                }
                if(pattern==1&&!reverse&&(coarse[1]>.001||fine[1]>.001))
                    throw new Exception("Two-phase control");
                if(pattern==2&&!(halves[1]-halves[0]>.039&&predictions[1]-predictions[0]>0&&
                    predictions[1]-predictions[0]<.001))
                    throw new Exception("Midpoint sensitivity");
            }
            Check(true,"24 ayrı tutuşta iki giriş hızı aynı tahminle karşılaşıyor. İlişki tersine dönünce zaman bilgisinin maliyeti görülüyor");
        }
        static void GripMomentChecks(){
            MomentRegressionChecks();MomentClockChecks();MomentBranchChecks();
        }
    }
}
