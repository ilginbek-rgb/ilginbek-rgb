using System;
using System.Collections.Generic;

namespace Tunek
{
    // Alternative response to a moving endpoint, for comparison only.
    // Flat 800 px revised leg with two seconds left. The flight engine
    // remains the reference. This calculation never selects a grip.
    public static partial class Checks
    {
        static double EndCorrection(double u){
            return u*u*u*(10+u*(6*u-15));
        }
        static double QuadraticFloor(double a,double b,double c,double from,double until){
            double x=Math.Min(a+from*(b+c*from),a+until*(b+c*until));
            if(c<=0)return x;
            double vertex=-.5*b/c;
            return vertex>from&&vertex<until?Math.Min(x,a+vertex*(b+c*vertex)):x;
        }
        // On the braking half, for seconds d remaining, speed is d²
        // times a quadratic. After each shift h at R seconds remaining
        // add 30 h / R³ (1 - d/R)². Check the whole interval including
        // d=0 where a negative coefficient implies a late reversal.
        static double BrakeFloor(double rate,double[] seconds,double[] shift){
            double a=300*(16-5*rate),b=-2400*(3-rate),c=1000*(3-rate);
            double min=double.PositiveInfinity;
            for(int i=0;i<seconds.Length;i++){
                double r=seconds[i],delta=30*shift[i]/(r*r*r);
                a+=delta;b-=2*delta/r;c+=delta/(r*r);
                double next=i+1<seconds.Length?seconds[i+1]:0;
                if(next<1)min=Math.Min(min,QuadraticFloor(a,b,c,next,Math.Min(1,r)));
            }
            return min;
        }
        static double[][] GripResponseRows(){
            var rows=new List<double[]>();
            var seconds=new[]{1.75,1.50,1.25,1,.75,.50,.25};
            var shift=new[]{1.0,-1,1,-1,1,-1,1};
            foreach(int side in new[]{1,-1})
            foreach(double speed in new[]{250.0,400,475}){
                var b=Fresh();var control=b.Room.ReturnedRail(b,side,speed,0,0,false);
                var c=Fresh();var moving=c.Room.ReturnedRail(c,side,speed,2,0,false);
                double oldPeak=0,newPeak=0,mid=0,last=0;
                double rate=speed/400;
                // The first half has a quadratic velocity profile, with
                // minimum at an endpoint for these three entry rates.
                double early=400*Math.Min(rate,1.5-.25*rate);
                for(int i=0;i<seconds.Length;i++)
                    if(seconds[i]>1&&shift[i]<0)early+=1.875*shift[i]/seconds[i];
                for(int j=1;j<=175;j++){
                    int p=13+3*(j-1);
                    double d=(175-j)*.01,delta=0;
                    for(int i=0;i<seconds.Length;i++)if(seconds[i]>=d)
                        delta+=shift[i]*EndCorrection(1-d/seconds[i]);
                    oldPeak=Math.Max(oldPeak,Math.Abs(moving[p]-control[p]));
                    newPeak=Math.Max(newPeak,Math.Abs(delta));
                    if(j==125)mid=control[p]+delta;
                    double pos=control[p]+delta;
                    if(pos<=last||Math.Abs(delta)>1+1e-10)throw new Exception("Unstable correction");
                    last=pos;
                }
                rows.Add(new[]{(double)side,speed,control[7],moving[7],mid,oldPeak,newPeak,
                    early,BrakeFloor(rate,seconds,shift),last,control[6],moving[6],
                    control[6]+EndCorrection(.010/1.75)});
            }
            return rows.ToArray();
        }
        static void GripResponseChecks(){
            var rows=GripResponseRows();
            foreach(var r in rows)if(!(r[5]>r[6]&&Near(r[6],1)&&r[7]>0&&r[8]>0&&Near(r[9],801)))
                throw new Exception("Braking envelope");
            var example=rows[1];
            Check(rows.Length==6&&Near(example[2],725)&&Near(example[3],713.331286316879)&&
                Near(example[4],725.457611473996)&&Near(example[8],500.654888714653),
                "Altı düz yaklaşmada kalan zaman üzerinden hesaplanan düzeltme tek piksel içinde kalıyor");
            double safe=BrakeFloor(1,new[]{.25},new[]{-1.0});
            double unsafeEnd=BrakeFloor(1,new[]{.20},new[]{-1.0});
            double d=.01,baseGap=d*d*d*(1100-1200*d+400*d*d);
            double overshoot=1-baseGap-EndCorrection(1-d/.20);
            Check(safe>0&&Near(unsafeEnd,-450)&&Near(overshoot,.000070085)&&
                Near(QuadraticFloor(.24,-1,1,0,1),-.01),
                "Son 200 ms içinde küçük bir geri kayma hedefi aşabiliyor, yalnızca son konuma bakmak yetmiyor");
        }
    }
}
