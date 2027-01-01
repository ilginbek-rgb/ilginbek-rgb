using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void GripContinuityChecks(){
            GripComparisonChecks();
            GripForecastChecks();
            var change=new RoomTravel.RailShiftReading{At=10.16,Sequence=1};
            int total=0;
            foreach(int side in new[]{0,1})foreach(int repeats in new[]{1,8})foreach(int hz in new[]{20,40,80}){
                var rig=new ClosingRig(side);rig.Edge(.10);var b=rig.State;
                b.Action=Act.Dinleniyor;rig.Read(1,1);
                var decision=b.Mind.Intention;var action=b.Action;var seed=b.Seed;var goal=b.Target;
                var pads=Enumerable.Repeat(1.0,24).ToArray();
                var changed=(double[])pads.Clone();
                for(int i=0;i<12;i++)changed[i+12*side]=3;
                var trace=new GripContinuity();
                Action<double,double[],bool> observe=(t,values,shift)=>{
                    for(int i=0;i<repeats;i++)trace.Observe(b,rig.Pose,values,t,
                        shift?(RoomTravel.RailShiftReading?)change:null);
                };
                observe(10,pads,false);observe(10.09,pads,false);
                observe(change.At,null,true);
                if(trace.Across(change).HasValue||trace.Error.HasValue)throw new Exception("Stale after-pressure");
                observe(10.26,changed,true);
                var pair=trace.Across(change);
                if(!pair.HasValue||!Near(pair.Value.Redistributed,.25)||!Near(pair.Value.Span,.17)||
                    trace.Error.HasValue)throw new Exception("Missing before/after comparison");
                for(int i=1;i<=hz/2+1;i++)observe(10.26+(double)i/hz,pads,true);
                if(!trace.Error.HasValue||!Near(trace.Error.Value,.25*Math.Exp(-2))||
                    !Near(trace.Across(change).Value.Redistributed,.25))throw new Exception("Frame-dependent adaptation");
                if(b.Seed!=seed||decision!=b.Mind.Intention||action!=b.Action||goal!=b.Target||
                    b.Mind.Travel.GripTiming!=null)throw new Exception("Feedback to action or landing");
                trace.Clear();
                if(trace.Error.HasValue||trace.Across(change).HasValue)throw new Exception("Stale grip");
                total++;
            }
            Check(total==12,"İki ayakta 24 basınç noktası · zaman ağırlıklı beklenti, önceki tutuş ve karar bağımsızlığı");
            for(int test=0;test<17;test++){
                var r=new ClosingRig(0);r.State.Action=Act.Dinleniyor;r.Edge(.10);r.Read(1,1);
                var t=new GripContinuity();
                var p=Enumerable.Repeat(1.0,24).ToArray();
                t.Observe(r.State,r.Pose,p,10,null);
                if(test!=0)t.Observe(r.State,r.Pose,p,10.09,null);
                t.Observe(r.State,r.Pose,null,change.At,change);
                var next=change;
                if(test>=1&&test<=4)Array.Clear(p,(test-1)*6,6);
                if(test==5)p[8]=double.NaN;
                if(test==6)r.Pose.Feet[0].Lift=.1;
                if(test==7)r.State.Room.Abroad=false;
                if(test==8)r.State.Paused=true;
                if(test==9)r.State.Room.Travelling=true;
                if(test==10)r.State.Room.Blocked=true;
                if(test==11){next.Sequence++;next.At+=.015;t.Observe(r.State,r.Pose,null,next.At,next);}
                if(test==12)t.Observe(r.State,r.Pose,null,10.17,change);
                t.Observe(r.State,r.Pose,p,test==13?10.3:test==14?10.03:test==15?10.14:10.20,next);
                if(test==16){p[1]=.2;t.Observe(r.State,r.Pose,p,10.20,next);}
                if(t.Across(next).HasValue||t.Error.HasValue)throw new Exception("Invalid grip pair "+test);
            }
            Check(true,"Eksik yük, zaman boşluğu, ikinci kayma ve destek değişimi basınç karşılaştırması üretemiyor");
            var normal=new ClosingRig(1);normal.State.Action=Act.Dinleniyor;normal.Edge(.12);
            for(int i=0;i<8;i++)normal.Read(1,1);
            var s=normal.State.Attention.Soles.Continuity;
            Check(s.Error.HasValue&&Near(s.Error.Value,0),"Gerçek taban örnekleri sabitken basınç beklentisi değişmiyor");
            normal.Read(1,0);
            Check(!s.Error.HasValue,"Tek ayakta önceki çift ayak beklentisi taşınmıyor");
        }
    }
}
