using System;
using Collision=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void RollMechanics(){
            int cases=0,stopped=0,negative=0;
            double maxV=0,maxX=0,maxE=0;
            const double c=.01025,speed=.3125,rail=-.18;
            const int count=8192;
            foreach(double mass in new[]{.125,1.0,7.0})
            foreach(double e in new[]{0,.25,1.0})
            foreach(double mu in new[]{0,.2,.6})
            foreach(double factor in new[]{1.0,2.0,4.0})
            foreach(double tangent in new[]{-.23,0,.13})
            foreach(double rim in new[]{-.13,0,.13}){
                var m=new Collision(speed,-.15,mass,e,c,tangent,rail,mu,.25,2,factor,rim);
                var reverse=new Collision(speed,-.15,mass,e,c,-tangent,.41,mu,.25,2,factor,-rim);
                // Ground frame. Integrate translation and angular momentum
                // directly. Do not use the contact's stop time or shares.
                double foot=rail+tangent,axle=rail,edge=rim,slip=0,arc=0,loss=0;
                double dt=c/count,peak=speed*mass/(1+mass)*Math.PI/(2*c),rotMass=mass/factor;
                for(int i=0;i<count*(1+e);i++){
                    double t=(i+.5)*dt;
                    double f=peak*(i<count?Math.Sin(t*Math.PI/(2*c)):Math.Cos((t-c)*Math.PI/(2*c*e)));
                    double before=foot-axle-edge;
                    double j=Math.Sign(before)*Math.Min(Math.Abs(before)/(1+1/mass+1/rotMass),mu*f*dt);
                    double initial=edge;
                    foot-=j;axle+=j/mass;edge+=j/rotMass;
                    double average=.5*(before+foot-axle-edge);
                    slip+=average*dt;loss+=average*j;arc+=.5*(initial+edge)*dt;
                    if((i+1)%512!=0)continue;
                    double at=(i+1)*dt;
                    var a=m.At(at);var b=reverse.At(at);
                    maxV=Math.Max(maxV,Math.Max(Math.Abs(a.BodyMps-foot),Math.Abs(a.SupportMps-axle)));
                    maxV=Math.Max(maxV,Math.Abs(a.RimMps-edge));
                    maxX=Math.Max(maxX,Math.Max(Math.Abs(a.SlipM-slip),Math.Abs(a.RimTravelM-arc)));
                    maxE=Math.Max(maxE,Math.Abs(a.Loss.EnergyJ-loss));
                    if(!NearToe(a.RelativeMps,a.BodyMps-a.SurfaceMps)||
                        !NearToe(a.SurfaceMps,a.SupportMps+a.RimMps)||a.RelativeMps*(tangent-rim)<0||
                        !NearToe(a.ImpulsePerKg,rotMass*(a.RimMps-rim))||
                        !NearToe(a.ImpulsePerKg,mass*(a.SupportMps-rail))||
                        !NearToe(a.ImpulsePerKg,rail+tangent-a.BodyMps)||
                        !NearToe(a.SpinJ,.5*rotMass*(a.RimMps*a.RimMps-rim*rim))||
                        !NearToe(a.BodyJ+a.SupportJ+a.SpinJ,-a.Loss.EnergyJ)||
                        !NearToe(a.Loss.EnergyJ,a.Loss.HeatJ+a.Loss.OtherJ)||
                        !NearToe(a.Loss.HeatJ,2*a.Loss.CoolingEquivalentMg)||
                        !NearToe(a.SlipM,-b.SlipM)||!NearToe(a.RimTravelM,-b.RimTravelM)||
                        !NearToe(a.Loss.EnergyJ,b.Loss.EnergyJ)||!NearToe(a.ShearPerKg,-b.ShearPerKg))
                        throw new Exception("Rolling momentum, work or reflection");
                }
                var last=m.At(m.Normal.Duration);var coast=m.At(1);
                if(last.SlipM!=coast.SlipM||last.RimTravelM!=coast.RimTravelM||coast.ShearPerKg!=0||
                    !NearToe(m.SampleShear(-.001,.03)*.031,last.ImpulsePerKg))
                    throw new Exception("Travel after separation or shear bin");
                if(m.Stop.HasValue){
                    var point=m.At(m.Stop.Value);
                    if(point.RelativeMps!=0||point.BodyMps!=point.SurfaceMps||point.SlipM!=last.SlipM||
                        !NearToe(last.RimTravelM-point.RimTravelM,point.RimMps*(m.Normal.Duration-m.Stop.Value)))
                        throw new Exception("Rolling without sliding");
                    if(Math.Abs(point.RimMps)>1e-10&&m.Stop>0&&m.Stop<m.Normal.Duration)stopped++;
                }
                if(last.SpinJ<0)negative++;
                cases++;
            }
            Console.WriteLine("    Roll cases {0} end slip {1} gave energy {2} speed {3:E5} distance {4:E5} loss {5:E5}",
                cases,stopped,negative,maxV,maxX,maxE);
            Check(cases==729&&stopped>0&&negative>0&&maxV<1e-8&&maxX<2e-10&&maxE<1e-9,
                "729 temasta dönme, öteleme, kayma ve kayıp ayrı sayısal integralle uyuşuyor");

            var free=new Collision(0,0,1,.5,c,.13,0,.4,.25,2,2,-.13).At(.5);
            var tiny=new Collision(.25,0,1,.5,c,.13,0,.4,.25,2,2).At(1e-12);
            var same=new Collision(.25,0,1,.5,c,.13,0,.4,.25,2,2,.13);
            var common=same.At(.5);
            var drag=new Collision(.25,0,1,.5,c,0,0,.4,.25,2,2,.13).At(.001);
            int rejected=0;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1}){
                try{new Collision(.25,0,1,.5,c,.13,0,.4,.25,2,bad);}catch(ArgumentOutOfRangeException){rejected++;}
                try{new Collision(.25,0,1,.5,c,.13,0,.4,.25,2,0,bad);}catch(ArgumentOutOfRangeException){rejected++;}
            }
            Check(rejected==8&&free.RimTravelM==0&&free.SlipM==0&&free.RimMps==-.13&&tiny.RimTravelM>0&&
                same.Stop==0&&common.SlipM==0&&common.ImpulsePerKg==0&&common.Loss.EnergyJ==0&&
                NearToe(common.RimTravelM,.13*same.Normal.Duration)&&drag.SlipM<0&&drag.BodyMps>0,
                "Dönme kaymadan sürebiliyor. Merkeze göre sabit bir ayak da yüzeye göre kayabiliyor");
        }
    }
}
