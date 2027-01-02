using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent of the bone orientation. Infer the included angle
        // from the distance between the ends of two equal links.
        static double HockSpanAngle(Model3DGroup rig,int side){
            var leg=(Model3DGroup)rig.Children[side+1];
            var hip=leg.Children[0].Transform.Transform(new Point3D());
            var palm=leg.Children[1].Transform.Transform(new Point3D(0,1,0));
            return 2*Math.Asin(Math.Min(1,(palm-hip).Length/(2*FootPose.LegLink)));
        }
        static HockAfferents HockTrial(int offset,int delay,params double[] cadence){
            var joint=new HockAfferents();
            int n=0;double stamp=0;
            double change=.25+.001*delay;
            joint.Observe(0,Math.PI*.5);
            foreach(double end in new[]{.25,change,.5}){
                while(stamp<end){
                    stamp=Math.Min(end,stamp+cadence[n++%cadence.Length]);
                    // Same-time revisions must not inject a flexion pulse.
                    joint.Observe(stamp,.01);
                    joint.Observe(stamp,Math.PI*(stamp<change?90:90+offset)/180);
                }
            }
            return joint;
        }
        static HeatWaterBalance JointBudget(HockAfferents a,HockAfferents b,double now){
            return HeatWaterBalance.HockWindow(a,b,now,SensoryFlux(),0,4,.5,.001,.002,.0005);
        }
        static void HockAfferentChecks(){
            var upper=Matrix3D.Identity;
            upper.M22=FootPose.LegLink;
            var lower=upper;lower.OffsetY=FootPose.LegLink;
            if(HockAfferents.Angle(upper,lower)!=Math.PI)throw new Exception("Straight leg");
            lower.M22=-lower.M22;
            if(HockAfferents.Angle(upper,lower)!=0)throw new Exception("Folded leg");
            lower.M22=0;lower.M23=FootPose.LegLink;
            if(HockAfferents.Angle(upper,lower)!=Math.PI/2)throw new Exception("Right angle");
            lower.M23+=.001;
            if(HockAfferents.Angle(upper,lower).HasValue)throw new Exception("Stretched leg");
            lower.M23=FootPose.LegLink;lower.OffsetX=.001;
            if(HockAfferents.Angle(upper,lower).HasValue)throw new Exception("Detached joint");
            lower.OffsetX=double.NaN;
            if(HockAfferents.Angle(upper,lower).HasValue)throw new Exception("Unknown joint");

            var left=HockTrial(20,0,.001);var w=left.Recent(.5).Value;
            if(w.Emitted!=63||w.Arrived!=65||w.CarriedIn!=2||w.InTransit!=0||w.Relayed!=6||
                left.Opening.Relayed!=6||left.Closing.Relayed!=0||
                !CareReading.HockLine(left,.5,0).Contains("110,0°"))throw new Exception("Step response");
            foreach(var cadence in new[]{new[]{.001},new[]{.025},new[]{.125},new[]{.0047,.023,.0326,.0715}}){
                var reverse=HockTrial(-20,0,cadence);var repeat=HockTrial(20,0,cadence);
                if(!w.Equals(reverse.Recent(.5).Value)||!w.Equals(repeat.Recent(.5).Value)||
                    reverse.ElapsedMs!=500||reverse.Opening.Relayed!=0||reverse.Closing.Relayed!=6)
                    throw new Exception("Joint direction or clock");
                for(int i=0;i<250;i++){
                    var tick=left.Tick(i);
                    if(!tick.Equals(reverse.Tick(i))||!tick.Equals(repeat.Tick(i))||
                        tick.CarriedIn!=tick.Arrived||tick.InTransit!=tick.Emitted||
                        i>=3&&tick.Arrived!=left.Tick(i-3).Emitted)
                        throw new Exception("Terminal timing");
                }
            }
            var right=HockTrial(-20,0,.1);
            if(JointBudget(left,left,.5)!=null||JointBudget(left,right,.5002)!=null)
                throw new Exception("Duplicate or stale angle");
            right.Observe(.5004,1);left.Observe(.5004,1);
            if(JointBudget(left,right,.5004)!=null)throw new Exception("Fractional tick");
            right.Observe(.72,.2);
            if(right.ElapsedMs!=0||right.Recent(.72).HasValue||right.Opening.Sent!=0||right.Closing.Received!=0)
                throw new Exception("Observation gap");
            right.Observe(.74,.2);right.Observe(.7,1);
            if(right.ElapsedMs!=0)throw new Exception("Reversed clock");
            foreach(double? invalid in new double?[]{null,double.NaN,-.01,Math.PI+.01}){
                right.Observe(.7,1);right.Observe(.71,invalid);
                if(right.Current(.71)||CareReading.HockLine(right,.71,1)!="")throw new Exception("Invalid angle");
            }
            right.Observe(1e7,Math.PI/2);right.Observe(1e7+.125,Math.PI/2);right.Observe(1e7+.25,Math.PI/2);
            if(!right.CompleteAt(1e7+.25)||right.Recent(1e7+.25).Value.Emitted!=46||
                right.Recent(1e7+.25).Value.Arrived!=44||right.Recent(1e7+.25).Value.InTransit!=2)
                throw new Exception("Restart or long clock");
            Check(true,"Bacak eklemlerinde açılma ve kapanma iki ayrı yönde kodlanıyor. Dört örnekleme düzeninde atım zamanları aynı");
            HockBalanceChecks();
            AngularChecks();
            HockIntegralChecks();
            HockFlightChecks();
        }
        static void HockFlightChecks(){
            foreach(bool forward in new[]{true,false}){
                var scene=new AviaryScene();var rig=StandingRig(scene);var b=Fresh();
                b.Station=forward?Place.Yemlik:Place.Suluk;b.Target=forward?Place.Suluk:Place.Yemlik;
                b.Duration=2;b.Action=Act.Ucuyor;b.Mind.Travel.Motor.Launch(b);
                var seed=b.Seed;var decision=b.Mind.Intention;var target=b.Target;
                var joints=b.Attention.Hocks;var soles=b.Attention.Soles;
                var control=new[]{new HockAfferents(),new HockAfferents()};
                int clear=0,bearing=0,run=0,windows=0,relayed=0,oldRelayed=0;
                for(int i=0;i<=80;i++){
                    PoseAt(b,i/80.0);scene.Pose(b);scene.SenseFeathers(b);
                    double now=b.ObservationTime;
                    if(!soles.Current(now)||!joints.All(j=>j.Current(now)&&j.ElapsedMs==25*i))
                        throw new Exception("Missing pose");
                    for(int k=0;k<2;k++)
                        if(!(Math.Abs(joints[k].Radians-HockSpanAngle(rig,k))<1e-8))
                            throw new Exception("Wrong angle in flight");
                    for(int k=0;k<2;k++)control[k].Observe(now,joints[k].Radians);
                    if(soles.BearingDigits(0)+soles.BearingDigits(1)>0){bearing++;run=0;continue;}
                    clear++;
                    // Eleven consecutive unloaded readings span ten intervals.
                    if(++run<11)continue;
                    windows++;
                    if(!joints.All(j=>j.Recent(now).Value.Arrived>0))throw new Exception("No joint signal");
                    if(joints.All(j=>j.Recent(now).Value.Relayed>0))relayed++;
                    if(control.All(j=>j.Recent(now).Value.Relayed>0))oldRelayed++;
                }
                if(clear!=62||bearing!=19||windows!=52||oldRelayed!=38||relayed!=(forward?38:39)||b.Seed!=seed||
                    b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||b.Target!=target)throw new Exception("Flight trace");
                var end=b.ObservationTime;var original=joints[0].Recent(end).Value;
                for(int i=0;i<20;i++){scene.SenseFeathers(b);CareReading.HockLine(joints[0],end,0);}
                if(!original.Equals(joints[0].Recent(end).Value))throw new Exception("Repeated signal");
                At(b,end+.025);scene.SenseFeathers(b);
                if(joints.Any(j=>j.Current(b.ObservationTime)))throw new Exception("Stale pose");
                scene.Pose(b);scene.SenseFeathers(b);
                if(!joints.All(j=>j.Current(b.ObservationTime)&&j.ElapsedMs==0))throw new Exception("Restart");
                b.Paused=true;scene.SenseFeathers(b);
                if(joints.Any(j=>j.Current(b.ObservationTime)))throw new Exception("Paused pose");
            }
            Check(true,"İki uçuşta yük taşıyan parmak görülmeyen 104 zaman aralığında iki bacağın eklem sinyali ayrı ayrı izleniyor");
        }
        static void HockBalanceChecks(){
            var left=HockTrial(20,0,.025);
            var rows=Enumerable.Range(0,250).Select(delay=>{
                var right=HockTrial(20,delay,.025);
                var body=JointBudget(left,right,.5);
                double cost=0,peak=0,low=0;
                for(int i=0;i<250;i++){
                    var a=left.Tick(i);var b=right.Tick(i);
                    cost+=(a.Emitted+b.Emitted)+2*(a.Arrived+b.Arrived)+.5*(a.Relayed+b.Relayed);
                    peak=Math.Max(peak,.001*cost-.00125*(i+1));
                    low=Math.Min(low,.000125*cost-.00025*(i+1));
                }
                var bill=right.Recent(.5).Value;
                if(!(cost==left.Recent(.5).Value.Cost(1,2,.5)+bill.Cost(1,2,.5)&&
                    Math.Abs(body.MetabolicJ.Value-.001*cost)<1e-10&&
                    Math.Abs(body.PeakStoredJ.Value-peak)<1e-10&&Math.Abs(body.LowWaterMg.Value-low)<1e-10&&
                    Math.Abs(body.StoredJ.Value-(.001*cost-.3125))<1e-10&&
                    Math.Abs(body.WaterChangeMg.Value-(.000125*cost-.0625))<1e-10))
                    throw new Exception("Bilateral balance or double charge");
                return new {delay,bill,body};
            }).ToArray();
            var matched=rows.GroupBy(x=>x.bill).Where(g=>g.Count()>1).ToArray();
            int peaks=matched.Count(g=>g.Max(x=>x.body.PeakStoredJ)-g.Min(x=>x.body.PeakStoredJ)>1e-10);
            var early=rows[95];var late=rows[170];
            if(!early.bill.Equals(late.bill)||Math.Abs(early.body.PeakStoredJ.Value-.06975)>1e-10||
                Math.Abs(late.body.PeakStoredJ.Value-.0645)>1e-10)throw new Exception("Within-window timing");
            Check(matched.Length==39&&peaks==33,
                "İki eklemde aynı sayıda atımın ve aynı son enerji, ısı ve su dengesinin görüldüğü 39 grubun 33’ünde tepe ısısı değişti");
        }
    }
}
