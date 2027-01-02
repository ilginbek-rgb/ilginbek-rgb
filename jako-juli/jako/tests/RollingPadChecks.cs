using System;
using System.Windows;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Bands=Tunek.HeatWaterBalance.ShearTrace.Bands;

namespace Tunek
{
    public static partial class Checks
    {
        static void PadRollingLimits(){
            var q=new Vector();var x=new Vector(1,0);
            var point=Round.First(.014,.015*x,-.2*x,q,q,0,.01,0);
            var pad=Round.First(.014,.0175*x,-.2*x,q,q,0,.01,
                new Round.RimMotion(.04,0,0,0),q,0,0,.0025);
            var edge=pad.Impact(1,.5,.01,.4,.25,2,2,1,16).At(0);
            if(!NearToe(edge.PadMps,-.04)||!NearToe(edge.RelativeMps,-.08))
                throw new Exception("Sign of facing edge");
            int invalid=0;
            try{point.Impact(1,.5,.01,.4,.25,2,0,1);}catch(ArgumentException){invalid++;}
            try{pad.Impact(1,.5,.01,.4,.25,2,2,0,12);}catch(ArgumentOutOfRangeException){invalid++;}
            try{pad.Impact(1,.5,.01,.4,.25,2,2,-1);}catch(ArgumentOutOfRangeException){invalid++;}
            try{pad.Impact(1,.5,.01,.4,.25,2,2,1,double.NaN);}catch(ArgumentOutOfRangeException){invalid++;}
            var rolling=new Impact(.25,0,1,.5,.01,.125,0,.4,.25,2,0,0,1,-.125);
            var fixedPatch=new Impact(.25,0,1,.5,.01,0,0,.4,.25,2);
            try{new Bands(rolling,40,.002,0,.25,.6,driven:new Impact.DrivenSlip(rolling,2));}
            catch(NotSupportedException){invalid++;}
            var a=new Bands(rolling,40,.002,0,.25,.6);
            var b=new Bands(fixedPatch,40,.002,0,.25,.6);
            double p,n,end=a.Drive(0,.006,true,out p,out n);
            double still=b.Drive(0,.006,true,out p,out n);
            var last=rolling.At(1);
            // After four milliseconds the rolling footprint has crossed
            // the first band edge with no sliding or frictional work.
            Check(invalid==5&&rolling.Stop==0&&last.SlipM==0&&last.Loss.EnergyJ==0&&
                last.ImpulsePerKg==0&&NearToe(rolling.FootprintAt(1),.001875)&&
                end<0&&NearToe(end,-still),"Kayma ve sürtünme kaybı sıfırken dönen parmak yeni kabuk dokusuna ulaşabiliyor");

            // A matched pair with known pressure reversal. For v=.125
            // and limiting speed reduction .2, the first pulse gives
            // v(t) = -.075 + .2*cos(pi*t/.02) until the surfaces stick.
            var wood=new Impact(.25,0,1,.5,.01,.125,0,.4,.25,2,2);
            var pair=new Impact(.25,0,1,.5,.01,.125,0,.4,.25,2,1,0,1);
            double stop=.02/Math.PI*Math.Acos(.375);
            double slide=-.075*stop+.004/Math.PI*Math.Sin(stop*Math.PI/.02);
            double crossed=(.00075-.75*slide)/.03125;
            var oldBand=new Bands(wood,40,.003,0,.25,.6);
            var newBand=new Bands(pair,40,.003,0,.25,.6);
            double oldDrive=oldBand.Drive(0,.01,true,out p,out n);
            double newDrive=newBand.Drive(0,.01,true,out p,out n);
            Check(NearToe(pair.Stop.Value,stop)&&NearToe(pair.SlipAt(1),slide)&&
                NearToe(wood.FootprintAt(1),slide)&&NearToe(pair.FootprintAt(crossed),.00075)&&
                NearToe(pair.FootprintAt(1),.75*slide+.03125*.015)&&
                oldDrive>0&&NearToe(oldDrive,-newDrive)&&wood.At(1).Loss.EnergyJ==pair.At(1).Loss.EnergyJ,
                "Kayma ve kayıp değişmezken temas izi dönen parmakta 9,267 ms sonra doku sınırını geçiyor");

            // The moving centre can retrace a band while sliding in
            // just one direction. Check both crossings and the excursion
            // bound even if the net travel is small.
            var back=new Impact(.26,0,1,.5,.01,.1,0,.4,.25,2,2,0,1,.12);
            double turn=back.FootprintTurn().Value;
            double top=back.FootprintAt(turn),finish=back.FootprintAt(1);
            var reversed=new Bands(back,40,top*3,0,.25,.6);
            double first=reversed.Drive(0,0,true,out p,out n);
            double middle=reversed.Drive(0,turn-.0005,true,out p,out n);
            double final=reversed.Drive(0,.013,true,out p,out n);
            bool guarded=false;
            try{new Bands(back,40,(2*top-finish)/4097,0,.25,.6);}
            catch(ArgumentOutOfRangeException){guarded=true;}
            Check(guarded&&top>Math.Abs(finish)&&first>0&&middle<0&&final>0&&
                back.At(turn-.0001).RelativeMps>0&&back.At(turn+.0001).RelativeMps>0,
                "İz geri dönerken aynı sınır iki kez geçiliyor ve toplam yol çözünürlük sınırına giriyor");
        }

        // Integrate ground-frame translation and angular momentum with
        // small impulses. Never consult the solver for its stop or turn.
        static void RollingPadMechanics(){
            PadRollingLimits();
            const int count=8192;
            const double c=.01,dt=c/count,v=.26;
            var rng=new Random(354019);
            int turns=0,cases=0;
            double errV=0,errE=0,errX=0;
            for(int k=0;k<512;k++){
                double mass=.25+3*rng.NextDouble(),rail=rng.NextDouble()-.5;
                double e=(k%5)*.25,mu=.7*rng.NextDouble();
                double wood=k%6==0?0:1+2*rng.NextDouble(),toe=.5+2*rng.NextDouble();
                double rim=wood==0?0:.3*(rng.NextDouble()-.5);
                double tip=.45*(rng.NextDouble()-.5),tangent=.43*(rng.NextDouble()-.5);
                var contact=new Impact(v,.1,mass,e,c,tangent,rail,mu,.25,2,wood,rim,toe,tip);
                double centre=rail+tangent,axle=rail,lower=tip,upper=rim;
                double slip=0,patch=0,arc=0,loss=0;
                for(int i=0;i<count*(1+e);i++){
                    double t=(i+.5)*dt,angle=Math.PI/(2*c);
                    double force=v*mass/(1+mass)*angle*(i<count?Math.Sin(t*angle):Math.Cos((t-c)*angle/e));
                    double motion=centre-axle-upper,before=motion+lower;
                    double j=Math.Sign(before)*Math.Min(Math.Abs(before)/(1+toe+(1+wood)/mass),mu*force*dt);
                    double old=lower;
                    centre-=j;axle+=j/mass;lower-=j*toe;upper+=j*wood/mass;
                    double change=centre-axle-upper,average=.5*(before+change+lower);
                    slip+=dt*average;patch+=.5*dt*(motion+change);arc+=.5*dt*(old+lower);
                    loss+=j*average;
                    if((i+1)%1024!=0)continue;
                    double at=(i+1)*dt;
                    var row=contact.At(at);
                    errV=Math.Max(errV,Math.Max(Math.Abs(row.PadMps-lower),Math.Abs(row.BodyMps-centre)));
                    errV=Math.Max(errV,Math.Max(Math.Abs(row.RimMps-upper),Math.Abs(row.SupportMps-axle)));
                    errX=Math.Max(errX,Math.Abs(contact.FootprintAt(at)-patch));
                    errX=Math.Max(errX,Math.Max(Math.Abs(row.PadTravelM-arc),Math.Abs(row.SlipM-slip)));
                    errE=Math.Max(errE,Math.Abs(row.Loss.EnergyJ-loss));
                    if(!NearToe(row.BodyMps+row.PadMps-row.SurfaceMps,row.RelativeMps)||
                        !NearToe(row.SlipM-row.PadTravelM,contact.FootprintAt(at))||
                        !NearToe(row.ImpulsePerKg,(tip-row.PadMps)/toe)||
                        !NearToe(row.PadSpinJ,.5*(row.PadMps*row.PadMps-tip*tip)/toe)||
                        !NearToe(row.BodyJ+row.PadSpinJ+row.SupportJ+row.SpinJ,-row.Loss.EnergyJ))
                        throw new Exception("Rolling balance");
                }
                var flip=contact.FootprintTurn();
                if(flip.HasValue!=((tangent-rim)*(centre-axle-upper)<0))throw new Exception("Turn differs");
                if(flip.HasValue){
                    var at=contact.At(flip.Value);
                    if(!NearToe(at.BodyMps,at.SurfaceMps))throw new Exception("Turn velocity");
                    turns++;
                }
                if(contact.FootprintAt(1)!=contact.FootprintAt(contact.Normal.Duration))
                    throw new Exception("Footprint after release");
                cases++;
            }
            Console.WriteLine("    Pad spin {0} turns {1} error m/s {2:E5} m {3:E5} J/kg {4:E5}",cases,turns,errV,errX,errE);
            Check(cases==512&&turns>0&&errV<1e-8&&errX<1e-10&&errE<1e-9,
                "Dönen iki yüzeyin hareketi, ısıya dönüşebilen kayıp ve iz yolu bağımsız darbe hesabıyla uyuşuyor");
            BandQuadrature(rollingPad:true);
        }
    }
}
