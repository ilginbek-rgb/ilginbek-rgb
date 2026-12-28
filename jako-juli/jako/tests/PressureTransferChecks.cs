using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ContactEstimate(ClosingRig r,double width,double edge,double start,double later,int reads){
            foreach(var f in r.Pose.Feet){
                f.RemoteLeft=-.105-edge;f.RemoteRight=.105+edge;
            }
            return CloseFirst(r,start,later,width,reads)??
                Enumerable.Range(0,12).Select(p=>r.Trace.Expected(12*r.First+p)??0).ToArray();
        }

        static void GripContextChecks(){
            // Same local pressure, two distributions on the rest of the foot.
            // Only the first pad follows the association in these memories.
            var bank=new LandingPressure();var trial=new DigitTrial();
            var neutral=Enumerable.Repeat(.5,GripMemory.Pads).ToArray();
            foreach(double level in new[]{.25,.75}){
                var p=new LandingPressure.Pattern{Samples=8,FirstGrip=neutral.ToArray()};
                p.Cue[0]=.33;p.Cue[1]=p.Cue[2]=p.Cue[3]=level;
                p.FirstGrip[0]=p.FirstGrip[1]=level;
                bank.Patterns.Add(p);
            }
            bool cold=true,learned=true;
            for(int n=0;n<116;n++){
                var p=bank.Patterns[n%2];
                var cue=p.Cue.ToArray();cue[2]+=.001;
                var estimate=neutral.ToArray();
                trial.Begin(bank,cue,estimate);
                if(n<5)cold&=estimate.SequenceEqual(neutral);
                if(n==34||n==35)learned&=Math.Abs(estimate[0]-p.FirstGrip[0])<.025&&estimate[1]==.5;
                var result=neutral.ToArray();
                result[0]=n<36?p.FirstGrip[0]:.5;
                trial.Finish(bank,neutral,result);
            }
            Check(cold&&learned,"Diğer parmakların basıncı yalnız önceki kavramalarda daha iyi öngörü sağladığı bölgede etkili oluyor");
            Check(bank.Transfer.Pads[0].Context.Weight()==0&&bank.Transfer.Valid(132),
                "Bağlantı artık yükü öngöremediğinde çevre parmakların katkısı sönüyor");

            var uniform=new LandingPressure();
            foreach(double level in new[]{.33,.34}){
                var p=new LandingPressure.Pattern{Samples=8,FirstGrip=neutral.ToArray()};
                for(int d=0;d<4;d++)p.Cue[d]=level;
                p.FirstGrip[0]=level;uniform.Patterns.Add(p);
            }
            trial.Begin(uniform,uniform.Patterns[0].Cue,neutral.ToArray());
            trial.Finish(uniform,neutral,neutral);
            Check(uniform.Transfer.Pads.All(p=>p!=null&&p.Context==null),
                "Bütün parmaklarda eşit basınç değişimi ikinci bir ipucu sayılmıyor");
        }

        static void RelativePressureAtEdge(int side){
            var r=new ClosingRig(side);var prior=new ClosingRig(side);
            var rng=new Random(40219+side);double updated=0,local=0;
            const int train=180;
            for(int n=0;n<train+160;n++){
                // Both banks retain the learned whole-foot and local comparisons.
                // Remove only the relative pressure evidence from the control.
                if(n==train)foreach(var score in prior.Map.Pressure.Transfer.Pads)score.Context=null;
                double edge=.011+.084*(n<train?rng.Next(5)/4.0:rng.NextDouble());
                double radius=rng.Next(2)==0?.069:.113;
                double start=.22+.20*rng.NextDouble(),later=.6+.28*rng.NextDouble();
                var estimate=ContactEstimate(r,radius,edge,start,later,1);
                var other=ContactEstimate(prior,radius,edge,start,later,1);
                if(n<train){r.Read(1,1);prior.Read(1,1);continue;}
                foreach(var rig in new[]{r,prior}){
                    var travel=rig.State.Mind.Travel;var maps=travel.Touchdowns;
                    travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    rig.Read(1,1);travel.Touchdowns=maps;
                }
                var actual=ReadSole(r);
                if(!actual.SequenceEqual(ReadSole(prior)))throw new Exception("Parmak basıncı değişti");
                updated+=PressureTrial.Error(estimate,actual);local+=PressureTrial.Error(other,actual);
            }
            Check(updated<local&&r.Map.Pressure.Closures==train&&prior.Map.Pressure.Closures==train,
                "Sabit bellekte parmaklar arası basınç farkları yeni dal uçlarında kavrama hatasını azaltıyor · "+side);
            NearbyGripChecks(r);
        }

        static void NearbyGripChecks(ClosingRig r){
            // Preserve a fixed history. Each partial closure reads a prediction
            // and is discarded before either sole supplies a settled outcome.
            long count=r.Map.Pressure.Closures;
            double largest=0;int samples=0;
            foreach(bool varyEdge in new[]{true,false}){
                double[] previous=null;
                for(int n=0;n<=2000;n++){
                    double radius=varyEdge?.069:.102+n*.000016;
                    double edge=varyEdge?.036+n*.000016:.036;
                    var estimate=ContactEstimate(r,radius,edge,.35,.72,1);
                    if(!r.Trace.Expected(12*r.First).HasValue){previous=null;continue;}
                    if(previous!=null){
                        for(int i=0;i<estimate.Length;i++)
                            largest=Math.Max(largest,Math.Abs(estimate[i]-previous[i]));
                        samples++;
                    }
                    previous=estimate;
                }
            }
            Console.WriteLine("    Yakın basınç · {0} · {1} çift · en büyük fark {2:F8}",r.First,samples,largest);
            Check(samples>=3900&&largest>0&&largest<.003&&r.Map.Pressure.Closures==count,
                "Dal ucu veya kalınlığı az değiştiğinde ilk kavrayış beklentisi kesintisiz kalıyor · "+r.First);
        }

        static bool SamePressureScore(PressureTransfer.PadComparison a,PressureTransfer.PadComparison b){
            return a==null?b==null:b!=null&&a.Checks==b.Checks&&a.WeightSquares==b.WeightSquares&&
                a.Advantage==b.Advantage&&a.GapSecond==b.GapSecond&&a.Loss==b.Loss&&a.Weight()==b.Weight();
        }

        static void MarginalFootprints(){
            var map=new LandingTouch{Contacts=2};
            foreach(double x in new[]{.4750001,.5249999}){
                map.Fields.Add(new LandingTouch.LandingField{Samples=1,Flexion=.35,
                    Initial=Enumerable.Repeat(x,4).ToArray(),Settled=Enumerable.Repeat(x<.5?.2:.8,24).ToArray()});
            }
            var output=new double[24];
            Func<double,double> predict=x=>{
                LandingTouch.LandingField familiar;
                if(!map.Forecast(Enumerable.Repeat(x,4).ToArray(),.35,output,out familiar)||familiar!=null||
                    output.Any(y=>y<.2||y>.8))throw new Exception("Sınırdaki ilk basınç tanıdık sayıldı");
                return output[0];
            };
            double a=predict(.5-5e-8),b=predict(.5+5e-8);
            map.Fields.Reverse();
            Check(a<.5&&b>.5&&b-a<.0001&&Near(predict(.5-5e-8),a)&&Near(predict(.5+5e-8),b),
                "İki zayıf temas izi arasında çok küçük bir fark beklenen yükün tamamını değiştirmiyor");
            LandingTouch.LandingField found;
            Check(map.Forecast(map.Fields[0].Initial,.35,output,out found)&&found==map.Fields[0]&&output.All(x=>Near(x,.8))&&
                !map.Forecast(Enumerable.Repeat(.56,4).ToArray(),.35,output,out found)&&found==null&&
                output.All(x=>x==0)&&map.Valid()&&map.Contacts==2,
                "Tanıdık temasın kendi tahmini ve yabancı temasta tahmin yapılmaması korunuyor");
        }

        static void DigitBoundaryChecks(){
            MarginalFootprints();
            var bank=new LandingPressure();var trial=new DigitTrial();
            var neutral=Enumerable.Repeat(.5,GripMemory.Pads).ToArray();
            foreach(double level in new[]{.4,.6}){
                var p=new LandingPressure.Pattern{Samples=8,FirstGrip=neutral.ToArray()};
                p.Cue[0]=.33;p.Cue[1]=p.Cue[2]=p.Cue[3]=level;
                p.FirstGrip[0]=level==.4?.4:.8;p.FirstGrip[1]=.7;
                bank.Patterns.Add(p);
            }
            Func<double,double,double[]> estimate=(local,context)=>{
                var cue=new double[8];cue[0]=local;cue[1]=cue[2]=cue[3]=context;
                var result=neutral.ToArray();trial.Begin(bank,cue,result);return result;
            };
            for(int n=0;n<40;n++){
                var p=bank.Patterns[n%2];
                estimate(.33,p.Cue[1]);trial.Finish(bank,neutral,p.FirstGrip);
            }
            var pad=bank.Transfer.Pads[0];var fixedPad=bank.Transfer.Pads[1];
            const double epsilon=1e-8;
            Check(estimate(.33,.4)[0]<.41&&estimate(.33,.6)[0]>.79&&pad.Context.Weight()>.9&&
                Near(estimate(.33,.5-epsilon)[0],.5)&&Near(estimate(.33,.5+epsilon)[0],.5)&&
                fixedPad.Weight()>.9&&Near(fixedPad.Context.Advantage,0),
                "Aynı parmağın tek bölgesindeki fark diğer bölgeye ek başarı kazandırmıyor, eşitlikte tahmin sıçramıyor");

            // One digit has zero cue variance. Three regularized standard
            // deviations end comparison, four end prediction altogether.
            double prior=pad.Checks,contextPrior=pad.Context.Checks;
            double near=estimate(.3345-epsilon,.4)[1],far=estimate(.3345+epsilon,.4)[1];
            double outside=estimate(.336+epsilon,.4)[1],between=estimate(.33525,.4)[1];
            trial.Finish(bank,neutral,bank.Patterns[0].FirstGrip);
            Check(Near(near,far)&&near>between&&between>outside&&outside==.5&&
                pad.Checks==prior&&pad.Context.Checks==contextPrior,
                "Seyrek desteğin etkisi kademeli çekiliyor, karşılaştırma aralığı dışında güven güncellenmiyor");

            // Solve for the mass boundary of the two context kernels.
            double lo=.2,hi=.4;
            for(int n=0;n<50;n++){
                double x=.5*(lo+hi);
                double mass=bank.Patterns.Sum(p=>8/(1+3*(p.Cue[1]-x)*(p.Cue[1]-x)/.0001));
                if(mass>.02)hi=x;else lo=x;
            }
            double inside=estimate(.33,hi+epsilon)[0],weak=estimate(.33,lo-epsilon)[0];
            trial.Finish(bank,neutral,bank.Patterns[0].FirstGrip);
            Check(inside<.49&&Near(weak,inside)&&pad.Context.Checks==contextPrior&&pad.Checks>prior&&bank.Transfer.Valid(60),
                "Komşu basıncı zayıflarken yalnız yeterli kanıtı olan yerel karşılaştırma puanlanıyor");

            // A third sample entering the kernel has negligible weight.
            // Its extreme pressure must not move the clipping bound.
            int index=0;
            bank=new LandingPressure();
            foreach(double level in new[]{.402,.406,.424}){
                var p=new LandingPressure.Pattern{Samples=8,FirstGrip=neutral.ToArray()};
                p.Cue[0]=level;p.Cue[1]=.3+.1*index;p.FirstGrip[1]=new[]{.5,.2,.9}[index++];
                bank.Patterns.Add(p);
            }
            var baseline=Enumerable.Repeat(.1,GripMemory.Pads).ToArray();
            Func<double,double> probe=x=>{
                var result=baseline.ToArray();var cue=bank.Patterns[0].Cue.ToArray();cue[0]=x;
                trial.Begin(bank,cue,result);return result[1];
            };
            for(int i=0;i<30;i++){
                probe(.402);trial.Finish(bank,baseline,bank.Patterns[0].FirstGrip);
            }
            double left=probe(.4-epsilon),right=probe(.4+epsilon);
            Check(left>.4&&left<=.5&&Near(left,right)&&bank.Transfer.Valid(50),
                "Uzak bir basınç örneğinin hesap aralığına girmesi yakın parmak tahminini birden genişletmiyor");
        }

        static void PressureTransferChecks(string dir){
            DigitBoundaryChecks();
            GripContextChecks();
            for(int side=0;side<2;side++){
                RelativePressureAtEdge(side);
                var r=new ClosingRig(side);var twin=new ClosingRig(side);
                var rng=new Random(81593+side);
                var b=r.State;var t=r.Trace;var seed=b.Seed;var decision=b.Mind.Intention;
                var action=b.Action;var target=b.Target;var pending=b.Mind.Travel.Motor.Pending;
                double mixed=0,whole=0;
                const int train=180;
                for(int n=0;n<train+80;n++){
                    int a=rng.Next(5),j=2*rng.Next(2)+(a+(n<train?0:1))%2;
                    double width=.071+.012*a,edge=.014+.023*j;
                    double first=.24+.19*rng.NextDouble(),later=.61+.27*rng.NextDouble();
                    var estimate=ContactEstimate(r,width,edge,first,later,1);
                    var other=ContactEstimate(twin,width,edge,first,later,9);
                    if(n<train){
                        if(!estimate.SequenceEqual(other))throw new Exception("Yinelenen kare tahmini değiştirdi");
                        r.Read(1,1);ReadClosure(twin,1,1,9);
                        if(n==train-1){
                            var pads=r.Map.Pressure.Transfer.Pads;var repeated=twin.Map.Pressure.Transfer.Pads;
                            Check(pads.Zip(repeated,(x,y)=>SamePressureScore(x,y)&&
                                SamePressureScore(x.Context,y.Context)).All(ok=>ok)&&
                                pads.Any(p=>p.Weight()>0)&&r.Map.Valid()&&twin.Map.Valid(),
                                "Bir kareyi dokuz kez okumak parmakların ayrı ayrı öğrendiği güveni değiştirmiyor · "+side);
                            twin.Map.Pressure.Transfer=null;
                        }
                        continue;
                    }
                    // Opposite parity gives combinations never seen during learning.
                    // Send the final read to disposable maps to keep both histories fixed.
                    var original=b.Mind.Travel.Touchdowns;var control=twin.State.Mind.Travel.Touchdowns;
                    b.Mind.Travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    twin.State.Mind.Travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    r.Read(1,1);twin.Read(1,1);
                    b.Mind.Travel.Touchdowns=original;twin.State.Mind.Travel.Touchdowns=control;
                    var actual=ReadSole(r);
                    mixed+=PressureTrial.Error(estimate,actual);whole+=PressureTrial.Error(other,actual);
                }
                Check(mixed<.65*whole&&whole>.3&&r.Map.Pressure.Closures==train&&twin.Map.Pressure.Closures==train&&
                    b.Mind.Intention==decision&&b.Seed==seed&&b.Action==action&&b.Target==target&&
                    b.Mind.Travel.Motor.Pending==pending,
                    "Yeni kalınlık ve uç mesafesi birleşimleri parmak duyusuyla daha iyi kestiriliyor · "+side);
                var scores=r.Map.Pressure.Transfer.Pads;
                var losses=scores.Select(p=>p.Loss).ToArray();
                var contextLosses=scores.Select(p=>p.Context==null?-1:p.Context.Loss).ToArray();
                ContactEstimate(r,.071,.037,.31,.73,1);r.Read(1,.7);
                b.Room.Blocked=true;r.Read(1,.92);b.Room.Blocked=false;r.Read(1,1);
                Check(!t.ClosureError(r.Now).HasValue&&r.Map.Pressure.Closures==train&&
                    losses.SequenceEqual(scores.Select(p=>p.Loss))&&contextLosses.SequenceEqual(scores.Select(p=>p.Context==null?-1:p.Context.Loss)),
                    "Yerleşme kesilirse ilk ayağın parmaklarına başarı ya da hata yazılmıyor · "+side);
                if(side==0)CheckTransferRecord(dir,r.Map);
            }
        }

        static void CheckTransferRecord(string dir,LandingTouch map){
            var sample=Fresh();var store=new Store(dir);
            var original=map.Pressure.Transfer.Pads;
            for(int i=3;i<6;i++)original[i]=null;
            sample.Mind.Travel.Touchdowns[0]=map;
            store.Save(sample);var read=Store.Read(store.FileName).Mind.Travel.Touchdowns[0];
            var pads=read.Pressure.Transfer.Pads;
            Check(read.Valid()&&pads.Zip(original,(p,q)=>p==null?q==null:q!=null&&
                SamePressureScore(p,q)&&SamePressureScore(p.Context,q.Context)).All(ok=>ok),
                "Kanıtı olmayan parmak kayıttan dönerken diğer parmakların sırasını bozmuyor");
            var pad=pads.First(p=>p!=null&&p.Context!=null);
            var context=pad.Context;pad.Context=null;
            bool incomplete=!read.Valid();pad.Context=context;
            double saved=context.Loss;context.Loss=double.NaN;
            Check(incomplete&&!read.Valid(),"Eksik veya sayısal olarak bozuk çevre basıncı karşılaştırması reddediliyor");
            context.Loss=saved;
            double loss=pads[0].Loss;pads[0].Loss=double.NaN;bool bad=!read.Valid();pads[0].Loss=loss;
            var full=pads[1];pads[1]=null;bad&=!read.Valid();pads[1]=full;
            pads[1].WeightSquares*=.5;
            Check(bad&&!read.Valid(),"Eksik basınç üçlüsü, sayısal bozulma ve tutarsız deneyim ağırlığı reddediliyor");
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("LandingTouch").Elements("Pressure").Elements("Transfer").Descendants("Context").Remove();
            doc.Save(store.FileName);
            var previous=Store.Read(store.FileName).Mind.Travel.Touchdowns[0];
            Check(previous.Valid()&&previous.Pressure.Transfer.Pads.Zip(original,(p,q)=>
                SamePressureScore(p,q)&&(p==null||p.Context==null)).All(ok=>ok),
                "Önceki parmak güveni korunuyor ve çevreden gelmeyen deneyim eklenmiyor");
            doc.Descendants("LandingTouch").Elements("Pressure").Elements("Transfer").Remove();doc.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Touchdowns[0];
            Check(legacy.Valid()&&legacy.Pressure.Transfer==null&&legacy.Pressure.Closures==map.Pressure.Closures&&
                legacy.Pressure.Mean.SequenceEqual(map.Pressure.Mean),
                "Önceki kapanma kaydından parmaklara özgü güven türetilmiyor");
        }
    }
}
