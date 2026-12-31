using System;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static double JointDelay(double time,double amplitude){
            return .09+1.4*(time-.05)-.065*(amplitude-.60);
        }
        static void GripCoordinationChecks(){
            var serializer=new XmlSerializer(typeof(GripInterval));
            Func<string,GripInterval> read=xml=>{
                using(var input=new StringReader(xml))return (GripInterval)serializer.Deserialize(input);
            };
            string frozen=null;
            foreach(int foot in new[]{0,1})foreach(int repeats in new[]{1,8}){
                var test=new LoadReplay(foot,repeats);
                for(int n=0;n<64;n++){
                    double time=n%2==0?.035:.065,amplitude=n%4<2?.25:.95;
                    test.Start(amplitude,false,time);
                    test.End(JointDelay(time,amplitude));
                    if(n<10&&test.UsedBoth)throw new Exception("Confidence before paired evidence");
                }
                string xml=GripIntervalXml(test.Map);
                if(frozen!=null&&xml!=frozen)throw new Exception("Joint trace changed on mirror or repeat");
                frozen=xml;
                if(!test.Map.Coordination.Gain.Useful)throw new Exception("No combined forecast");
                double loss=0,single=0;
                foreach(double t in new[]{.041,.057})foreach(double amp in new[]{.38,.82}){
                    test.Map=read(frozen);
                    double actual=JointDelay(t,amp);
                    var estimate=test.Start(amp,false,t);
                    if(!estimate.HasValue||GripIntervalXml(test.Map)!=frozen)throw new Exception("Early score");
                    test.End(actual);
                    if(!test.UsedBoth)throw new Exception("Missing joint prediction");
                    // Recover the measured share of this new example only for
                    // reporting the frozen one-channel comparator afterwards.
                    var before=read(frozen);
                    double x=before.Pressure.Share+24*(test.Map.Pressure.Share-before.Pressure.Share);
                    single+=Math.Abs(before.Predict(t,x).Single-actual);
                    loss+=Math.Abs(estimate.Value-actual);
                }
                if(foot==0&&repeats==1)Console.WriteLine("    Four new pairs {0:F3} vs {1:F3} ms MAE",250*loss,250*single);
                if(!(loss<.2*single&&single>.02))throw new Exception("No advantage on new pairs");
                test.Map=read(frozen);
                test.Start(.38,false,.041);test.Contradict();
                if(test.UsedPressure||test.UsedBoth||test.Map.Pressure.Pairs!=64||test.Map.Landings!=65)
                    throw new Exception("Revised pressure was trusted");
                test.Map=read(frozen);
                test.Start(.38,true,.041);test.End(.09);
                if(test.UsedBoth||test.Map.Pressure.Pairs!=64)throw new Exception("Absent pressure was inferred");
                // Independent examples with the reverse relationship should
                // displace the previously useful prediction.
                for(int i=0;i<16;i++){
                    double t=i%2==0?.035:.065,amp=i%4<2?.25:.95;
                    test.Start(amp,false,t);test.End(.18-JointDelay(t,amp));
                }
                if(test.Map.Coordination.Gain.Useful)throw new Exception("Obsolete joint gain");
                test.Map=read(frozen);test.Map.Coordination.Moments.Between=1;
                if(test.Map.Valid())throw new Exception("Impossible joint covariance");
                test.Map=read(frozen);test.Map.Coordination=null;
                test.Map=read(GripIntervalXml(test.Map));
                if(!test.Map.Valid()||test.Map.Coordination!=null)throw new Exception("Migrated invented evidence");
                test.Start(.38,false,.041);test.End(.09);
                if(test.Map.Coordination.Moments.Mass!=1||test.UsedBoth)throw new Exception("Borrowed prior confidence");
            }
            Check(true,"Dört yeni hız ve basınç çiftinde tahmin ayrı ayrı sınanıyor, aynalama ve tekrar belleği değiştirmiyor");
            Check(true,"Çelişkili basınç ve eksik temas ek kanıt olmuyor, ters ilişki önceki güveni azaltıyor");
            Check(true,"Eski kayıttan ortak kanıt türetilmiyor, olanaksız kovaryans reddediliyor");
            foreach(bool coupled in new[]{true,false}){
                var test=new LoadReplay(0,1);
                for(int i=0;i<64;i++){
                    double t=i%2==0?.035:.065,amp=(coupled?i%2==0:i%4<2)?.25:.95;
                    test.Start(amp,false,t);test.End(2*t);
                    if(test.UsedBoth)throw new Exception("Redundant cue selected");
                }
                if(coupled&&test.Map.Coordination.Gain.Checks!=0)throw new Exception("Collinear inputs separated");
            }
            Check(true,"Birlikte değişen iki sinyal ayrı bilgi sayılmıyor, yalnız hız yeterliyse basınç eklenmiyor");
            GripIndependenceChecks();
        }
        static void GripIndependenceChecks(){
            var random=new Random(731);
            int candidates=0;
            for(int run=0;run<32;run++){
                var g=new GripInterval();
                for(int i=0;i<384;i++){
                    double time=.02+.065*random.NextDouble();
                    double pressure=.015+.22*random.NextDouble();
                    double delay=.045+.104*random.NextDouble();
                    double? seen=i%7==0?(double?)null:pressure;
                    var trial=g.Predict(time,seen);
                    if(trial.Pair.Joint>0)candidates++;
                    if(trial.Pair.Trusted||(!seen.HasValue&&trial.Pair.Joint>0))
                        throw new Exception("Trust in unrelated or missing pressure");
                    g.Complete(trial,time,delay);
                    if(!g.Valid())throw new Exception("Invalid independent trace");
                    if(i>=32&&i%23==0&&g.Predict(time,.91).Pair.Joint>0)
                        throw new Exception("Outside joint experience");
                }
            }
            if(candidates<8000)throw new Exception("Inactive joint estimator");
            Check(true,"12.288 bağımsız örnekte iki ilgisiz sinyale güven oluşmuyor, uzak ve eksik basınç aktarılmıyor");
        }
    }
}
