using System;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static string GripIntervalXml(GripInterval value){
            var serializer=new XmlSerializer(typeof(GripInterval));
            using(var output=new StringWriter()){
                serializer.Serialize(output,value);
                return output.ToString();
            }
        }
        static void IntervalRead(ClosingRig r,double a,double b,int hz,int repeats){
            r.Read(a,b,hz);
            for(int i=1;i<repeats;i++)r.State.Attention.Soles.Observe(r.State,r.Pose);
        }
        static double? FirstInterval(ClosingRig r,int hz,int repeats){
            IntervalRead(r,0,0,hz,repeats);
            IntervalRead(r,.25,0,hz,repeats);
            IntervalRead(r,.42,.08,hz,repeats);
            IntervalRead(r,.65,.25,hz,repeats);
            return r.State.Attention.Soles.ClosureTiming.Remaining(r.Now);
        }
        static void LastInterval(ClosingRig r,int hz,int repeats){
            IntervalRead(r,.84,.42,hz,repeats);
            IntervalRead(r,.98,.69,hz,repeats);
            IntervalRead(r,1,.90,hz,repeats);
            for(int i=0;i<4;i++)IntervalRead(r,1,1,hz,repeats);
        }
        static void GripIntervalChecks(){
            GripContinuityChecks();
            GripLoadTimingChecks();
            string reference=null;
            foreach(int side in new[]{0,1})foreach(int repeats in new[]{1,8}){
                var r=new ClosingRig(side);r.Edge(.1);
                var b=r.State;var t=b.Mind.Travel;var trace=b.Attention.Soles.ClosureTiming;
                var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                for(int i=0;i<48;i++){
                    int hz=i%2==0?25:40;
                    double? forecast=FirstInterval(r,hz,repeats);
                    if(forecast.HasValue!=(i>=4)||trace.LastDelay.HasValue)throw new Exception("Premature closure");
                    LastInterval(r,hz,repeats);
                    if(t.GripTiming==null||t.GripTiming.Landings!=i+1||!t.GripTiming.Valid()||
                        trace.LastEstimate!=forecast||!trace.LastDelay.HasValue||
                        Math.Abs(trace.LastDelay.Value-3.0/hz)>1e-8)throw new Exception("Incorrect or repeated interval "+i);
                }
                if(!t.GripTiming.Tempo.Useful)throw new Exception("No learned tempo");
                string xml=GripIntervalXml(t.GripTiming);
                if(reference!=null&&reference!=xml)throw new Exception("Side or frame count changed the memory");
                reference=xml;
                using(var input=new StringReader(xml))t.GripTiming=(GripInterval)new XmlSerializer(typeof(GripInterval)).Deserialize(input);
                foreach(int hz in new[]{28,36}){
                    var estimate=FirstInterval(r,hz,repeats);
                    double mean=t.GripTiming.Delay;
                    if(!estimate.HasValue||Math.Abs(estimate.Value-3.0/hz)>1e-8||
                        Math.Abs(mean-3.0/hz)<.004)throw new Exception("Held-out tempo failed");
                    LastInterval(r,hz,repeats);
                }
                var utc=DateTime.UtcNow;
                Func<bool,string> read=fresh=>CareReading.Read(b,utc,new CareSignals(),fresh,false,utc,0,false,false,utc,0).FootDetail;
                if(!read(true).Contains("Önceden tahmin edilen süre")||read(false).Contains("Önceden tahmin edilen süre"))
                    throw new Exception("Stale or missing panel estimate");
                for(int i=0;i<64;i++){
                    FirstInterval(r,i%2==0?25:40,repeats);
                    LastInterval(r,i%2==0?40:25,repeats);
                }
                if(t.GripTiming.Tempo.Useful||b.Seed!=seed||decision!=b.Mind.Intention||action!=b.Action||goal!=b.Target)
                    throw new Exception("Persistent cue or changed choice");
                t.GripTiming.Delay=double.NaN;
                if(t.Valid())throw new Exception("Invalid grip timing accepted");
            }
            Check(true,"İlk ayağın kapanma hızı iki yeni tempoda sınanıyor, ilişki tersine dönünce ağırlık kaybediyor");
            Check(true,"İki yönde her kareyi sekiz kez okumak aynı belleği oluşturuyor, seçim ve rastgelelik durumu korunuyor");
            foreach(string kind in new[]{"short","slip","open","gap","pause","duplicate","missing","invalid","late","ambiguous"}){
                var r=new ClosingRig(0);r.Edge(.1);
                var b=r.State;
                if(kind=="late"||kind=="ambiguous"){
                    r.Read(0,0);r.Read(kind=="late"?.75:.35,kind=="late"?0:.32);
                }else FirstInterval(r,40,1);
                if(kind=="short"){
                    r.Read(1,1);r.Read(1,1);r.Read(1,1);r.Read(1,.7);
                }
                if(kind=="slip")r.Pose.Feet[0].X+=.06;
                if(kind=="open")r.Read(.2,.25);
                if(kind=="gap")r.Read(.73,.38,5);
                if(kind=="pause"){b.Paused=true;r.Read(.73,.38);b.Paused=false;}
                if(kind=="duplicate"){r.Pose.Feet[0].Grip=.72;b.Attention.Soles.Observe(b,r.Pose);}
                if(kind=="missing")r.Edge(-.2);
                if(kind=="invalid")r.Read(double.NaN,.3);
                LastInterval(r,40,8);
                if(b.Mind.Travel.GripTiming!=null||b.Attention.Soles.ClosureTiming.LastDelay.HasValue)
                    throw new Exception("Invalid landing learned: "+kind);
            }
            Check(true,"Kısa bası, kayan ayak, eşzamanlı çelişki ve kesintiler kalıcı iniş örneği oluşturmuyor");
            // Withhold just one set of opposing digits. The other three
            // groups cannot stand in for it, even at full flexion.
            foreach(int absent in new[]{-1,0,1,2,3}){
                var r=new ClosingRig(0);r.Edge(.1);
                var trace=new GripIntervalTrace();var memory=new TravelLearning();
                Action<double,double> read=(a,z)=>{
                    r.Read(a,z);
                    var pads=new double[24];
                    for(int i=0;i<24;i++)if(i/6!=absent)pads[i]=r.State.Attention.Soles.Signal(i/12,i/3%4,i%3);
                    trace.Observe(memory,r.Pose,pads,r.Now);
                };
                read(0,0);read(.25,0);read(.44,.12);read(.65,.25);read(.85,.64);
                for(int i=0;i<5;i++)read(1,1);
                if((memory.GripTiming!=null)!=(absent<0))throw new Exception("Missing opposed group "+absent);
            }
            Check(true,"Dört parmak grubundan biri bile basınç iletmezse çift ayak tutuş süresi öğrenilmiyor");
        }
    }
}
