using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;

namespace Tunek
{
    public static partial class Checks
    {
        static void RoundResolution(){
            // No sliding. Exact area under the footprint crossing the
            // middle edge of a band. The force waveform is common.
            var rolling=new HeatWaterBalance.ObliqueContact(.25,0,1,.5,.01,.13,0,.4,.25,2,2,.13);
            var whole=new HeatWaterBalance.ShearTrace.Bands(rolling,40,.001,0,.25,.6);
            double a,b,baseValue=whole.Drive(0,.005,true,out a,out b);
            int bad=0;
            foreach(int n in new[]{0,513})
                try{new HeatWaterBalance.ShearTrace.Bands(rolling,40,.001,.00025,.5,.6,n);}
                catch(ArgumentOutOfRangeException){bad++;}
            if(baseValue<=0)throw new Exception("No pressure");
            foreach(int n in new[]{8,64,256,512})for(int i=0;i<111;i++){
                double fraction=i/110.0;
                var band=new HeatWaterBalance.ShearTrace.Bands(rolling,40,.001,.00025,
                    .5+(.5-fraction)*.25,.6,n);
                double observed=band.Drive(0,.005,true,out a,out b)/baseValue;
                if(Math.Abs(observed-(2*fraction-1))>1.0/n+1e-12)
                    throw new Exception("Area error larger than a single sample");
            }
            Check(bad==2,"Kayma yokken basınç farkı yüzeydeki gerçek örtüşme payına bir örnek aralığı içinde uyuyor");
        }

        static void RoundGeometry(){
            RoundResolution();
            RollingPadMechanics();
            ToeApproachGeometry();
            ToeApproachStudy(256,ToeApproachStudy(64,null));
            RimMotionChecks();
            var zero=new Vector();
            Func<Vector,Vector,Vector,double,Round> unit=(p,v,a,t)=>
                Round.First(1,p,v,zero,a,t,1,0);
            int rejected=0;
            try{unit(new Vector(.9,0),zero,zero,0);}catch(ArgumentException){rejected++;}
            try{unit(new Vector(2,0),zero,zero,1.1);}catch(ArgumentOutOfRangeException){rejected++;}
            try{unit(new Vector(2,0),zero,new Vector(double.NaN,0),0);}catch(ArgumentOutOfRangeException){rejected++;}
            try{Round.First(0,zero,zero,zero,zero,0,1,0);}catch(ArgumentOutOfRangeException){rejected++;}
            var edge=new Vector(1,0);var start=2*edge;
            try{unit(edge,zero,edge,1);}catch(InvalidOperationException){rejected++;}
            if(unit(start,-edge,zero,.3).Time!=1||unit(start,-2*edge,zero,.5).Time!=.5||
                unit(edge,-edge,zero,0).Time!=0||unit(edge,edge,zero,0)!=null||
                unit(start,zero,zero,.5)!=null||unit(start,-.999*edge,zero,0)!=null)
                throw new Exception("Invalid endpoint contact");
            var twice=unit(start,-24*edge,-48*edge,1);
            // The first piece grazes at t=.25. The second enters later.
            var touch=Round.First(1,1.0625*edge,-.5*edge,zero,-2*edge,.5,1.25,0);
            if(!NearToe(twice.Time,(1-Math.Sqrt(5.0/6))*.5)||
                !NearToe(touch.Time,.75+Math.Sqrt(.125)))
                throw new Exception("Wrong crossing on a returning path");
            foreach(double cut in new[]{0,.25,.5,.75,1}){
                if(unit(new Vector(-2,1),4*edge,zero,cut)!=null||
                    unit(new Vector(-2,1+1e-10),4*edge,zero,cut)!=null)
                    throw new Exception("Tangent gave an impact");
                double y=1-1e-10;
                var hit=unit(new Vector(-2,y),4*edge,zero,cut);
                if(hit==null||Math.Abs(hit.Time-(2-Math.Sqrt((1-y)*(1+y)))/4)>1e-11)
                    throw new Exception("Missed narrow traverse");
            }
            Check(rejected==5,"Yuvarlak dalda iki kare arasındaki iki geçişten ilki bulunuyor. Teğet geçiş darbe sayılmıyor");

            int count=0;double worst=0;
            for(int v=170;v<=330;v+=10)foreach(double ms in new[]{2.0,3.0,4.0,7.0})
            foreach(int change in new[]{-400,0,400}){
                double gap=.001*ms*v;
                var original=SwitchedEntry(gap,v,0,change,.003);
                var actual=Round.First(.014,(.014+.001*gap)*edge,(.15-v*.001)*edge,.15*edge,
                    change*.001*edge,.003,.010,0);
                worst=Math.Max(worst,Math.Abs(actual.Time*1000-original[0]));
                worst=Math.Max(worst,Math.Abs(actual.Closing*1000-original[1]));
                count++;
            }
            Check(count==204&&worst<1e-9,"Merkeze yönelen yaklaşmada önceki bir boyutlu giriş zamanı ve hızı korunuyor");

            // Work backwards from a prescribed first touch. Even the
            // maximum change in rail speed is less than the chosen
            // inward speed, so the earlier path stays outside its
            // supporting tangent. No root search in the reference.
            var rng=new Random(64177);
            double maxTime=0,maxSpeed=0,maxArc=0,maxEnergy=0,join=0;
            for(int i=0;i<4096;i++){
                double angle=2*Math.PI*rng.NextDouble();
                var n=new Vector(Math.Cos(angle),Math.Sin(angle));
                var j=new Vector(-n.Y,n.X);
                double t=.0002+.0098*rng.NextDouble(),radius=.009+.016*rng.NextDouble();
                double cut=i%4==0?t:i%4==1?0:i%4==2?.010:.010*rng.NextDouble();
                double speed=.13+.22*rng.NextDouble(),tangent=.6*rng.NextDouble()-.3;
                double rim=.25*rng.NextDouble()-.125;
                var axle=new Vector(.4*rng.NextDouble()-.2,.4*rng.NextDouble()-.2);
                var a=new Vector(12*rng.NextDouble()-6,12*rng.NextDouble()-6);
                double later=Math.Max(t-cut,0);
                var moving=axle+a*(t-2*later);
                var toe=moving-speed*n+tangent*j;
                var origin=radius*n-(toe-axle)*t+a*(.5*t*t-later*later);
                var hit=Round.First(radius,origin,toe,axle,a,cut,.010,rim);
                if(hit==null||Vector.Multiply(hit.Outward,n)<1-1e-12)
                    throw new Exception("Missing constructed entry");
                maxTime=Math.Max(maxTime,Math.Abs(hit.Time-t));
                double arc=radius*Math.Asin(-Vector.Multiply(origin,j)/origin.Length)-rim*t;
                maxArc=Math.Max(maxArc,Math.Abs(hit.MaterialM-arc));
                foreach(double d in new[]{hit.Closing-speed,hit.Tangent-tangent,
                    hit.NormalSupport+Vector.Multiply(moving,n),hit.TangentSupport-Vector.Multiply(moving,j)})
                    maxSpeed=Math.Max(maxSpeed,Math.Abs(d));
                var impulse=hit.Impact(1,.5,.01025,.4,.25,2,2);
                // The speed of the material coordinate immediately
                // before impact must equal the initial sliding speed.
                const double step=1e-7;
                Func<double,double> previous=dt=>{
                    double time=t-dt,after=Math.Max(time-cut,0);
                    var p=origin+(toe-axle)*time-a*(.5*time*time-after*after);
                    return -radius*Math.Asin(Vector.Multiply(p,j)/p.Length)-rim*dt;
                };
                double left=(4*previous(step)-previous(2*step))/(2*step);
                join=Math.Max(join,Math.Abs(left-impulse.SlipAt(step)/step));
                var normal=impulse.Normal.Impact;var shear=impulse.At(1);
                var exit=-normal.FinalMps*n+shear.BodyMps*j;
                var rail=-normal.SupportFinalMps*n+shear.SupportMps*j;
                double loss=.5*(toe.LengthSquared+moving.LengthSquared-exit.LengthSquared-rail.LengthSquared)+
                    .25*(rim*rim-shear.RimMps*shear.RimMps);
                maxEnergy=Math.Max(maxEnergy,Math.Abs(loss-normal.Dissipation.EnergyJ-shear.Loss.EnergyJ));
                if((exit+rail-toe-moving).Length>1e-11)throw new Exception("World momentum");
            }
            Console.WriteLine("    Round geometry time {0:E6} speed {1:E6} arc {2:E6} energy {3:E6} join {4:E6}",
                maxTime,maxSpeed,maxArc,maxEnergy,join);
            Check(maxTime<1e-12&&maxSpeed<1e-11&&maxArc<1e-12&&maxEnergy<1e-11&&join<1e-6,
                "4.096 farklı yaklaşmada temas noktası, iki hız bileşeni, yüzey konumu ve enerji bağımsız hesapla uyuşuyor");
        }
    }
}
