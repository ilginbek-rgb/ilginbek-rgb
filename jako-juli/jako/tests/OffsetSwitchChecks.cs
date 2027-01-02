using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        struct OffsetEpisode {
            internal int Cue;
            internal double Weight,Cap,Actual;
            internal OpposedLoad.Prediction? Prediction;
        }
        // Direct integration over the original evidence intervals.
        // Keep the entire sequence here only, including episodes where
        // an estimate was still unavailable. No online fit calls.
        static void OffsetSwitchHistory(){
            var history=new List<OffsetEpisode>();
            var model=new OpposedLoad();
            var rng=new Random(94831);
            double worst=0;
            int checkedPairs=0,active=0,silent=0;
            for(int n=0;n<640;n++){
                int cue=rng.Next(3);
                var x=new double[6];var y=new double[6];
                for(int i=0;i<6;i++){x[i]=rng.NextDouble();y[i]=rng.NextDouble();}
                var shift=OpposedLoad.Measure(x,y).Value;
                var row=new OffsetEpisode{Cue=cue,Weight=n%11==0?1e-8:.1+.9*rng.NextDouble(),
                    Cap=OpposedMaximum(x),Actual=shift.Offset};
                model.Open(cue,x);
                if(n%31==0){model.Interrupt();continue;}
                if(n%23==0){model.Observe(cue,n+1,0,row.Weight,null);continue;}
                row.Prediction=model.Pending;
                if(row.Prediction.HasValue){
                    var p=row.Prediction.Value;
                    double age=0,sum=p.Adaptive,mass=1,square=row.Cap*row.Cap,product=row.Cap*p.Adaptive;
                    double previous=0,recent=0,second=0,count=0,loss=0,weight=0;
                    for(int i=history.Count-1;i>=0;i--){
                        var item=history[i];
                        double f=(Math.Pow(.85,age)-Math.Pow(.85,age+item.Weight))/.15;
                        double g=(Math.Pow(.97,age)-Math.Pow(.97,age+item.Weight))/.03;
                        age+=item.Weight;
                        if(item.Cue!=cue)continue;
                        mass+=f;sum+=f*item.Actual;
                        square+=f*item.Cap*item.Cap;product+=f*item.Cap*item.Actual;
                        if(!item.Prediction.HasValue)continue;
                        var old=item.Prediction.Value;
                        double a=Math.Pow(old.Adaptive-item.Actual,2);
                        double b=Math.Pow(old.Recent-item.Actual,2);
                        previous+=f*a;recent+=f*b;
                        second+=f*Math.Pow(a-b,2);count+=f;
                        loss+=g*Math.Pow(old.Revised-item.Actual,2);weight+=g;
                    }
                    double fast=(1-p.Scale)*Math.Min(sum/mass,row.Cap)+p.Scale*row.Cap*product/square;
                    double share=p.Comparable&&previous>recent&&second>0?
                        (1-recent/previous)*(previous-recent)/count/Math.Sqrt(second/count):0;
                    double revised=share*fast+(1-share)*p.Adaptive;
                    double error=p.Comparable?Math.Sqrt(loss/weight):0;
                    foreach(double d in new[]{p.Recent-fast,p.RecentWeight-share,p.Revised-revised,p.RevisedError-error})
                        worst=Math.Max(worst,Math.Abs(d));
                    if(!(p.RecentWeight>=0&&p.RecentWeight<=1&&p.Revised>=0&&p.Revised<=row.Cap+1e-12))
                        throw new Exception("Invalid short-history contribution");
                    if(!p.Comparable&&p.RecentWeight!=0)throw new Exception("Premature history mix");
                    if(p.RecentWeight>0)active++;else silent++;
                    checkedPairs++;
                }
                model.Observe(cue,n+1,shift.Down-shift.Up,row.Weight,shift);
                if(!model.Latest.Value.Before.Equals(row.Prediction))throw new Exception("Revised after the outcome");
                history.Add(row);
            }
            Console.WriteLine("    Switch reference {0} active {1} silent {2} worst {3:E5}",checkedPairs,active,silent,worst);
            Check(checkedPairs>450&&active>0&&silent>0&&worst<1e-10,
                "Kesilen sonuçlar dışarıda. Kısa geçmiş, düzeltme ağırlığı ve önceki hatalar tüm diziden hesapla aynı");
        }

        static void OffsetSwitchReset(){
            var model=new OpposedLoad();var other=new OpposedLoad();
            var x=new[]{.5,.75,.3,.2,.1,.4};
            for(int n=0;n<200;n++){
                if(n==100)model.Clear();
                double amount=.1+.35*((n/9)%2);
                var shift=new OpposedLoad.Shift{Down=amount,Up=amount};
                model.Open(0,x);
                if(n>=100){
                    other.Open(0,x);
                    if(!model.Pending.Equals(other.Pending))throw new Exception("Short history survived a reset");
                    other.Observe(0,n+1,0,.8,shift);
                }
                model.Observe(0,n+1,0,.8,shift);
            }
            Check(model.Latest.Value.Before.Value.Comparable,"Oturum temizlenince iki geçmiş de yeni bir devreyle aynı noktadan başlıyor");
        }
        static void OffsetSwitchChecks(){
            OffsetSwitchHistory();
            OffsetSwitchReset();
            OffsetSwitchStudy();
        }
    }
}
