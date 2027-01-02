using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent integration from pointwise normal forces. Split
        // at the physical boundaries so a force discontinuity at the
        // end of sliding contributes only on the loaded side.
        static ShearState WaveRungeKutta(Impact contact,double start,double initial,double mu,bool rate){
            var s=new ShearState{Skin=initial};
            double last=contact.Stop??contact.Normal.Duration;
            double left=start,end=start+.001;
            foreach(double boundary in new[]{0,Math.Min(contact.Normal.Compression,last),last,end}){
                double right=Math.Min(end,boundary);
                if(right<=left)continue;
                int steps=(int)Math.Ceiling(2048000*(right-left));
                double dt=(right-left)/steps;
                bool active=left>=0&&left<last;
                // Zero restitution ends compression at the force peak.
                // At the last RK stage take its limit from the left.
                bool abrupt=contact.Normal.Compression==contact.Normal.Duration;
                Func<double,double> force=t=>!active?0:mu*(abrupt&&t>=contact.Normal.Duration?
                    contact.Normal.Peak:contact.Normal.At(t).ForcePerKg)/40;
                for(int j=0;j<steps;j++){
                    double t=left+j*dt,middle=force(t+dt*.5);
                    double ms=1000*dt;
                    var a=s.Slope(force(t),rate);
                    var b=s.Add(a,.5*ms).Slope(middle,rate);
                    var c=s.Add(b,.5*ms).Slope(middle,rate);
                    var d=s.Add(c,ms).Slope(force(t+dt),rate);
                    s=s.Add(a,ms/6).Add(b,ms/3).Add(c,ms/3).Add(d,ms/6);
                }
                left=right;
            }
            return s;
        }

        static void WaveQuadrature(){
            int cases=0,mixed=0;double err=0,skin=0;
            var rng=new Random(95022);
            for(int i=0;i<640;i++){
                double e=new[]{0,.25,.5,1.0}[i%4];
                double mu=.15+.5*rng.NextDouble();
                double length=i%5==0?.00025:.004+.011*rng.NextDouble();
                double speed=length*(4+22*rng.NextDouble());
                int direction=i%7<3?-1:1;
                double tangent=direction*mu*speed*(.05+2.25*rng.NextDouble());
                var contact=new Impact(speed,-.08,1,e,length,tangent,0,mu,.25,2);
                var w=new Shear.Wave(contact,40);
                double last=contact.Stop??contact.Normal.Duration;
                double start=(i%3==0?0:i%3==1?last:length)-.001*rng.NextDouble();
                double x=(rng.NextDouble()-.5)*.24;
                foreach(bool rate in new[]{true,false}){
                    var numeric=WaveRungeKutta(contact,start,x,direction*mu,rate);
                    double a,b,s=w.Drive(x,start,rate,out a,out b);
                    double norm=1-Math.Exp(-.1);
                    err=Math.Max(err,Math.Max(Math.Abs(a-numeric.Plus/norm),Math.Abs(b-numeric.Minus/norm)));
                    skin=Math.Max(skin,Math.Abs(s-numeric.Skin));
                    if(a<0||b<0||!(a<=2&&b<=2&&s>=-1&&s<=1))throw new Exception("Current outside bounds");
                    if(a>1e-8&&b>1e-8)mixed++;
                    cases++;
                }
            }
            Console.WriteLine("    Wave RK n {0} mixed {1} strain {2:E8} drive {3:E8}",cases,mixed,skin,err);
            Check(cases==1280&&mixed>50&&err<1e-7&&skin<1e-10,
                "Kayma aniden bittiğinde ve dal geri sekerken iki yöndeki akımlar bağımsız sayısal hesapla uyuşuyor");
        }

        static void WaveBoundaries(){
            var m=new Impact(.012,0,1,1,.00025,.13,0,.6,.25,2);
            var w=new Shear.Wave(m,40);
            double a,b,c,d,p,n;
            double early=w.Drive(0,0,true,out a,out b),late=w.Drive(0,-.0005,true,out c,out d);
            double held=Shear.Integrate(0,m.SampleShear(0,.001)/40,true,out p,out n);
            Console.WriteLine("    Wave equal impulse early {0:F9} {1:F9} {2:F9} late {3:F9} {4:F9} {5:F9} mean {6:F9} {7:F9} {8:F9}",
                early,a,b,late,c,d,held,p,n);
            if(!NearToe(m.SampleShear(0,.001),m.SampleShear(-.0005,.0005))||
                !(early<held&&held<late&&a<c&&b>d&&d>0&&n==0))throw new Exception("Lost phase of a half-tick load");
            // Different future unloading and stop times. The initial
            // quarter wave has the same amplitude and duration.
            var x=new Impact(.2,0,1,0,.01,.095,0,.5,.25,2);
            var y=new Impact(.2,0,1,1,.01,.42,0,.5,.25,2);
            var first=new Shear.Wave(x,40);var second=new Shear.Wave(y,40);
            for(int t=-2;t<8;t++){
                double u=first.Drive(.04,t*.001,true,out a,out b);
                double v=second.Drive(.04,t*.001,true,out c,out d);
                if(!NearToe(u,v)||!NearToe(a,c)||!NearToe(b,d))throw new Exception("Future force used");
            }
            var trace=new Shear(true,24);
            int bad=0;
            foreach(double value in new[]{0,-1,.1,double.NaN,double.PositiveInfinity}){
                try{new Shear.Wave(m,value);}catch(ArgumentOutOfRangeException){bad++;}
            }
            try{trace.Observe(w,double.NaN);}catch(ArgumentOutOfRangeException){bad++;}
            try{trace.Observe(null,0);}catch(ArgumentNullException){bad++;}
            if(bad!=7||trace.Ticks!=0)throw new Exception("Invalid force advanced the clock");
            var reflected=new Shear.Wave(new Impact(.2,0,1,1,.01,-.42,0,.5,.25,2),40);
            var mirror=new Shear(true,24);
            for(int i=0;i<250;i++){
                double start=(i-2.53)*.001;
                trace.Observe(second,start);mirror.Observe(reflected,start);
                SameShear(trace.Read(i+1,true),mirror.Read(i+1,false));
                SameShear(trace.Read(i+1,false),mirror.Read(i+1,true));
            }
            try{trace.Observe(w,0);}catch(InvalidOperationException){bad++;}
            Check(bad==8&&trace.Ticks==250,
                "Aynı itkiyi yarım milisaniye kaydırmak doku akımını değiştiriyor. Gelecekteki kuvvet ve geçersiz ölçüm önceki adımı etkilemiyor");
        }
    }
}
