using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class OpposedRow {
            internal double Power,Cross,Slow,Recent,Product,SlowTarget,RecentTarget;
        }
        // Check the fitted weights independently. A convex quadratic
        // is minimal on this triangle exactly when no direction toward
        // any of its three vertices lowers the objective.
        static void CheckOpposedSlopes(List<OpposedRow> past,GripOpposition.Trial p){
            double s=p.SlowShare,f=p.RecentShare,ds=.0001*s,df=.0001*f;
            double a=1,b=1,num=0,quick=0;
            double weight=1,recent=1,errors=1;
            for(int i=past.Count-1;i>=0;i--){
                var r=past[i];
                a+=weight*r.Power;b+=recent*r.Power;
                num+=weight*r.Cross;quick+=recent*r.Cross;
                weight*=.95;recent*=.75;
                if(r.Slow+r.Recent<=1e-12)continue;
                ds+=errors*(s*r.Slow+f*r.Product-r.SlowTarget);
                df+=errors*(f*r.Recent+s*r.Product-r.RecentTarget);
                errors*=.95;
            }
            double min=Math.Min(0,Math.Min(ds,df))-s*ds-f*df;
            if(p.Prior!=past.Count||!NearToe(p.SlowGain,num/a)||!NearToe(p.RecentGain,quick/b)||
                !(s>=0&&f>=0&&s+f<=1+1e-12&&min>=-1e-10))throw new Exception("Invalid opposed fit");
        }

        static void OpposedPressureChecks(){
            var reader=new GripOpposition();var fit=new GripOpposition.Fit();
            var history=new List<OpposedRow>();var rng=new Random(51139);
            int clipped=0,skipped=0;
            for(int n=0;n<160;n++){
                var count=new int[8];var before=new double[8];var target=new double[8];
                double mean=0,start=0,end=0;
                for(int d=0;d<8;d++){
                    int k=n%8==0?0:n%8==1?4:rng.Next(6);
                    count[d]=k;mean+=k/8.0;
                    start+=before[d]=rng.NextDouble();
                    end+=target[d]=(n<70?k:5-k)+rng.NextDouble();
                }
                var pads=new double[24];
                double baseline=0;
                for(int d=0;d<8;d++){
                    before[d]/=start;target[d]/=end;pads[d*3+1]=target[d];
                    baseline+=.5*Math.Abs(target[d]-before[d]);
                }
                reader.Issue(count,before,fit);
                var p=reader.Score(pads,before,baseline,ref fit);
                CheckOpposedSlopes(history,p);
                if(!p.Distinct){
                    if(p.Error!=baseline||fit.Examples!=history.Count)throw new Exception("Shared activity");
                    skipped++;continue;
                }
                var a=new double[8];var b=new double[8];
                double left=0,right=0;
                for(int d=0;d<8;d++){
                    double x=count[d]-mean;
                    left+=a[d]=Math.Max(0,before[d]+p.SlowGain*x);
                    right+=b[d]=Math.Max(0,before[d]+p.RecentGain*x);
                }
                if(left>1.00001||right>1.00001)clipped++;
                var row=new OpposedRow();
                double loss=0;
                for(int d=0;d<8;d++){
                    double x=count[d]-mean,y=target[d]-before[d];
                    double s=a[d]/left-before[d],f=b[d]/right-before[d];
                    row.Power+=x*x;row.Cross+=x*y;
                    row.Slow+=s*s;row.Recent+=f*f;row.Product+=s*f;
                    row.SlowTarget+=s*y;row.RecentTarget+=f*y;
                    loss+=.5*Math.Abs(y-s*p.SlowShare-f*p.RecentShare);
                }
                if(!NearToe(loss,p.Error))throw new Exception("Unnormalized toe correction");
                history.Add(row);
            }
            Check(history.Count==120&&clipped>0&&skipped==40,
                "160 tahminde iki bellek, yük sınırları ve üç tahminin birleşimi tam geçmişle uyuşuyor. Ortak atımlar ek kanıt vermiyor");

            var g=new ForecastGrip();
            OpposingPads(g,0,false,false,2);
            for(int t=300;t<=500;t+=50)g.Read(t,.58);
            g.Read(500,.42);g.Read(501,.42);
            if(g.Memory.Latest.HasValue||g.Memory.OpposedExamples!=0)
                throw new Exception("A replacement confirmed a prediction");
            g.Units.Clear();OpposingPads(g,650,false,false,1);
            for(int t=950;t<=1150;t+=50)g.Read(t,.58);
            g.Read(1151,.58);
            if(g.Memory.OpposedExamples!=1)throw new Exception("Missing confirmed contact");
            g.Trace.Clear();
            Check(g.Memory.OpposedExamples==0&&!g.Memory.Latest.HasValue,
                "Aynı andaki yük düzeltmesi bekleyen örneği atıyor. Oturum silinince iki yönlü atım geçmişi kalmıyor");
        }

        // All signed inputs stay identical. Only in regime zero does
        // the size and direction of the pressure shift follow noise alone.
        static void OppositionNoise(){
            const int runs=48,train=48,tail=96;
            for(int regime=0;regime<3;regime++){
                double signed=0,slow=0,fast=0,adaptive=0;
                int better=0;
                for(int seed=0;seed<runs;seed++){
                    var rng=new Random(883216+seed*83);
                    var x=new GripForecast.Sample();var y=new GripForecast.Sample();
                    for(int i=0;i<24;i++)x.Pressure[i]=x.Fast[i]=x.Slow[i]=1.0/24;
                    var fit=new GripRelay.Fit();var reader=new GripRelay();
                    double saved=0;
                    for(int n=0;n<train+tail;n++){
                        int offset=rng.Next(8),count=rng.Next(1,4);
                        for(int i=0;i<8;i++)x.Opposed[i]=(i+offset)%8<4?count:0;
                        reader.Issue(x,new GripForecast.Mixture(0,0),fit);
                        double noise=.1*(rng.NextDouble()-.5);
                        double shift=noise+(regime==0?0:regime==2&&n>=train?-.03:.03)*count;
                        for(int i=0;i<24;i++)y.Pressure[i]=(.5+(x.Opposed[i/3]==0?-shift:shift))/12;
                        var r=reader.Score(y,ref fit);
                        if(n<train)continue;
                        signed+=r.QuadraticError;slow+=r.Opposition.SlowError;fast+=r.Opposition.RecentError;
                        adaptive+=r.Opposition.Error;saved+=r.QuadraticError-r.Opposition.Error;
                    }
                    if(saved>0)better++;
                }
                double total=runs*tail;
                Console.WriteLine("    Opposed noise mode {0} lower {1}/{2} signed {3:F8} slow {4:F8} recent {5:F8} learned {6:F8}",
                    regime,better,runs,signed/total,slow/total,fast/total,adaptive/total);
                Check(regime==0?Math.Abs(adaptive-signed)<.05*signed:better==runs&&adaptive<.6*signed,
                    "İki yönlü atımlar ve gürültü · "+regime+" · 48 dizide daha sonra gelen 4.608 tutuş ölçüldü");
            }
        }
    }
}
