using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void EdgeVelocityChecks(){
            var rows=EdgeVelocitySweep();
            Check(rows.Length==108&&rows.All(r=>r[6]<1e-6&&r[9]<1e-12&&r[10]==0&&r[11]==1),
                "108 uçuş eğrisinde komşu aralıkların hızları birleşiyor, uçlar ve ölçüm noktaları korunuyor");
            Check(rows.All(r=>r[8]<.00001),
                "221.292 konum örneğinde engel hesabı ve ileri izdüşüm aynı yol noktasına dönüyor");
            Check(rows.Where(r=>r[0]<2).All(r=>r[6]<1e-7)&&
                rows.GroupBy(r=>new{Shape=r[0],Height=r[3]}).All(g=>g.Count()==6&&
                    g.Max(r=>r[5])-g.Min(r=>r[5])<1e-8*g.First()[5]),
                "Düz ve eğimli geçişte ek hız sıçraması yok, yön ve ekran ölçeği toplamı değiştirmiyor");

            int cases=0;
            foreach(var p in PacePolylines()){
                var distance=KnotLengths(p);
                var rates=new double[p.Length];
                foreach(double height in new[]{.55,1,1.9}){
                    var clock=FlightPace.Integrate(p,distance,height,rates);
                    if(!clock.SequenceEqual(FlightPace.Measure(p,distance,height))||rates.Any(v=>!(v>0)))
                        throw new Exception("Different interval times");
                    int end=clock.Length-1;
                    if(rates[0]!=distance[1]/clock[1]||rates[end]!=(distance[end]-distance[end-1])/(clock[end]-clock[end-1]))
                        throw new Exception("Release or arrival rate changed");
                    for(int i=1;i<=end;i++){
                        double previous=-1;
                        for(int j=0;j<=32;j++){
                            double q=j/32.0;
                            double f=FlightPace.Within(q,i,distance,clock,rates,false);
                            double t=FlightPace.Within(f,i,distance,clock,rates,true);
                            if(!(f>previous&&f>=0&&f<=1&&Math.Abs(t-q)<1e-12))
                                throw new Exception("Ambiguous interval");
                            previous=f;
                        }
                    }
                    cases++;
                }
            }
            Check(cases==18,"18 yol ve boy eşleşmesinde süreler birebir aynı, ilk itiş ve son yaklaşma hızı korunuyor");
            double[] ends={0,1};
            int combinations=0;
            foreach(double first in new[]{.01,.5,1,2,12})
            foreach(double last in new[]{.01,.5,1,2,12}){
                double[] rates={first,last},opposite={last,first};
                double previous=-1;
                for(int i=0;i<=1024;i++){
                    double q=i/1024.0;
                    double f=FlightPace.Within(q,1,ends,ends,rates,false);
                    double back=FlightPace.Within(f,1,ends,ends,rates,true);
                    double other=FlightPace.Within(1-q,1,ends,ends,opposite,false);
                    if(!(f>previous&&Math.Abs(f+other-1)<1e-12&&Math.Abs(back-q)<1e-11))
                        throw new Exception("Lost direction or distance");
                    previous=f;
                }
                combinations++;
            }
            Check(combinations==25,"25 uç hız çiftinde ileri ve geri hesap tek değerli, aralık dışına taşma yok");
        }
    }
}
