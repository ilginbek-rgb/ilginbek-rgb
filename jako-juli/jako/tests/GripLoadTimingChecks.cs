using System;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        // Isolated pressure replay. Hold flexion, early timing and total
        // foot loads fixed. Attenuate only the trailing pad readings.
        sealed class LoadReplay
        {
            readonly ClosingRig rig;
            readonly int copies;
            readonly double[] pads=new double[24];
            readonly GripIntervalTrace trace=new GripIntervalTrace();
            readonly TravelLearning memory=new TravelLearning();
            internal GripInterval Map {get{return memory.GripTiming;} set{memory.GripTiming=value;}}
            internal bool UsedPressure {get{return trace.LastUsedPressure;}}
            internal bool UsedBoth {get{return trace.LastUsedBoth;}}
            double now=100;
            internal LoadReplay(int foot,int repeats){
                rig=new ClosingRig(foot);rig.Edge(.10);copies=repeats;
            }
            void Read(double first,double other,double amplitude,double step){
                rig.Read(first,other);
                for(int i=0;i<24;i++)pads[i]=rig.State.Attention.Soles.Signal(i/12,i/3%4,i%3)*
                    (i/12==rig.First?1:amplitude);
                now+=step;
                for(int i=0;i<copies;i++)trace.Observe(memory,rig.Pose,pads,now);
            }
            internal double? Start(double amplitude,bool missing=false,double closing=.04){
                Read(0,0,1,.04);
                Read(.25,0,1,.02);
                Read(.45,missing?0:.10,amplitude,closing/2);
                Read(missing?.70:.65,.25,amplitude,closing/2);
                return trace.Remaining(now);
            }
            internal void End(double seconds){
                Read(.86,.5,1,seconds/2);
                Read(1,.90,1,seconds/2);
                Read(1,1,1,.03);
                Read(1,1,1,.03);
                if(!trace.LastDelay.HasValue||!Map.Valid())throw new Exception("Lost pressure interval");
            }
            internal void Contradict(){
                for(int i=0;i<pads.Length;i++)pads[i]*=.9;
                trace.Observe(memory,rig.Pose,pads,now);
                Read(1,1,1,.08);Read(1,1,1,.08);
            }
        }
        static void GripLoadTimingChecks(){
            GripCoordinationChecks();
            string reference=null;
            foreach(int foot in new[]{0,1})foreach(int repeats in new[]{1,8}){
                var test=new LoadReplay(foot,repeats);
                for(int n=0;n<48;n++){
                    bool low=n%2==0;
                    test.Start(low?.25:.95);
                    test.End(low?.12:.06);
                    if(n<8&&test.UsedPressure)throw new Exception("Unvalidated cue selected");
                }
                var pressure=test.Map.Pressure;
                if(pressure==null||pressure.Pairs!=48||!pressure.Gain.Useful)
                    throw new Exception("No usable pressure evidence");
                string xml=GripIntervalXml(test.Map);
                if(reference!=null&&xml!=reference)throw new Exception("Duplicate or mirrored training");
                reference=xml;
                var serializer=new XmlSerializer(typeof(GripInterval));
                using(var input=new StringReader(xml))test.Map=(GripInterval)serializer.Deserialize(input);
                if(!test.Map.Valid())throw new Exception("Invalid restored model");
                double loss=0,baseLoss=0;
                foreach(double gain in new[]{.38,.82}){
                    // Both new amplitudes start from exactly the same memory.
                    using(var input=new StringReader(xml))test.Map=(GripInterval)serializer.Deserialize(input);
                    double target=.12-(gain-.25)*.06/.70;
                    double baseline=test.Map.Predict(.04).Expected;
                    string before=GripIntervalXml(test.Map);
                    var estimate=test.Start(gain);
                    if(!estimate.HasValue||before!=GripIntervalXml(test.Map))throw new Exception("Early update");
                    test.End(target);
                    if(!test.UsedPressure)throw new Exception("Pressure ignored");
                    loss+=Math.Abs(estimate.Value-target);
                    baseLoss+=Math.Abs(baseline-target);
                }
                if(!(loss<.2*baseLoss&&baseLoss>.02))throw new Exception("No retained advantage");
                if(foot==0&&repeats==1)Console.WriteLine("    Held-out sensor MAE {0:F3} vs {1:F3} ms",500*loss,500*baseLoss);
                long total=test.Map.Landings,priorPairs=test.Map.Pressure.Pairs;
                double confidence=test.Map.Pressure.Gain.Checks;
                test.Start(.38);test.Contradict();
                if(test.UsedPressure||test.Map.Pressure.Pairs!=priorPairs||test.Map.Pressure.Gain.Checks!=confidence||
                    test.Map.Landings!=total+1)throw new Exception("Conflicting pressure corrupted independent timing");
                long pairs=test.Map.Pressure.Pairs;
                test.Start(.38,true);test.End(.10);
                if(test.UsedPressure||test.Map.Pressure.Pairs!=pairs)throw new Exception("Estimated across missing contact");
                // Invert the association. Evidence for the old relation
                // cannot validate a new slope in the opposite direction.
                for(int n=0;n<12;n++){
                    bool low=n%2==0;
                    test.Start(low?.25:.95);test.End(low?.06:.12);
                }
                if(test.Map.Pressure.Gain.Useful)throw new Exception("Outdated pressure signal");
                test.Map.Pressure.Covariance=double.PositiveInfinity;
                if(test.Map.Valid())throw new Exception("Bad pressure record");
            }
            Check(true,"Aynı erken hızda farklı basınçlar iki yeni örneği ayırıyor, ters ilişki önceki güveni azaltıyor");
            Check(true,"Sekiz tekrar aynı kaydı veriyor, basıdaki çelişki ek kanıt üretmiyor ve süre ölçümü korunuyor");
            var control=new LoadReplay(0,1);
            for(int i=0;i<64;i++){
                control.Start(i%2==0?.25:.95);control.End(i%4<2?.06:.12);
                if(control.UsedPressure)throw new Exception("Uninformative cue used");
            }
            Check(true,"Aynı basıncı izleyen hızlı ve yavaş kapanışlar dengeliyken ek tahmin kullanılmıyor");
        }
    }
}
