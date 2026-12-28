using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static bool SameGripSequences(GripMemory a,GripMemory b){
            return a.Sequences.Count==b.Sequences.Count&&a.Sequences.Zip(b.Sequences,(x,y)=>
                x.Compared==y.Compared&&x.Samples==y.Samples&&Near(x.ReferenceLoss,y.ReferenceLoss)&&
                Near(x.SequenceLoss,y.SequenceLoss)&&x.Previous.Concat(x.Support).Concat(x.Result)
                    .Zip(y.Previous.Concat(y.Support).Concat(y.Result),(p,q)=>Near(p,q)).All(v=>v)).All(v=>v);
        }

        // Two overlapping sensory fields see the same standing foot.
        // Only the farther field has earned trust on earlier steps.
        static double SequenceCreditSample(int side,double firstOutcome,bool exchange,out double ownLoss){
            var b=Fresh();var pose=new BirdMotion();var step=new GripTransfer();
            var map=b.Mind.Travel.Grips[side];
            var moving=pose.Feet[side];var support=pose.Feet[1-side];
            var intent=b.Mind.Intention;var action=b.Action;int seed=b.Seed;
            Func<double,double[]> pads=x=>Enumerable.Repeat(x,GripMemory.Pads).ToArray();
            map.Transfers=9;map.CueMean=pads(.4);map.TouchMean=pads(.5);
            map.Fields.Add(new GripMemory.Field{Samples=9,Centre=pads(.4),Result=pads(.5)});
            var known=new GripSequence{Previous=pads(.315),Support=pads(.4),Result=pads(.8),
                Samples=8,Compared=6,ReferenceLoss=.09,SequenceLoss=.0009};
            var local=new GripSequence{Previous=pads(.305),Support=pads(.4),Result=pads(firstOutcome),Samples=1};
            map.Sequences.Add(known);map.Sequences.Add(local);
            if(!map.Valid())throw new Exception("Geçersiz basınç geçmişi");
            var signals=new double[GripMemory.Pads*2];
            Func<int,double,double?> read=(tick,value)=>{
                for(int k=0;k<GripMemory.Pads;k++){
                    signals[side*GripMemory.Pads+k]=moving.Load*value;
                    signals[(1-side)*GripMemory.Pads+k]=support.Load*.4;
                }
                return step.Observe(b,side,pose,signals,.04*tick,CameraEpoch.AddMilliseconds(40*tick));
            };
            moving.Grip=support.Grip=1;moving.Load=support.Load=.5;read(0,.309);
            moving.Lift=.09;moving.Load=moving.Grip=0;support.Load=1;read(1,0);
            double result=step.Expected(0).Value;
            if(exchange){
                // Even an identical replacement cannot inherit a pending score.
                local=new GripSequence{Previous=pads(.305),Support=pads(.4),Result=pads(firstOutcome),Samples=1};
                map.Sequences[1]=local;
            }else local.Result=pads(.6);
            moving.Lift=0;moving.Grip=1;moving.Load=support.Load=.5;
            var error=read(2,.82);
            if(!error.HasValue||!Near(error.Value,Math.Abs(result-.82))||known.Compared!=6||known.Samples!=8||
               local.Samples!=2||map.Transfers!=10||!map.Valid()||b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=action)
                throw new Exception("Basınç tahmini veya adım kaydı değişti");
            if(local.Compared!=(exchange?0:1)||!Near(local.ReferenceLoss,exchange?0:.32*.32))
                throw new Exception("İlk beklenti yanlış basınç çiftine yazıldı");
            ownLoss=local.SequenceLoss;
            return result;
        }

        static void IndependentSequenceCredit(){
            int measured=0;
            foreach(int side in new[]{0,1}){
                double miss,hit,other;
                double low=SequenceCreditSample(side,.02,false,out miss);
                double high=SequenceCreditSample(side,.92,false,out hit);
                double swap=SequenceCreditSample(side,.02,true,out other);
                if(Near(low,high)&&Near(swap,low)&&low>.5&&low<.8&&
                   Near(miss,.8*.8)&&Near(hit,.1*.1)&&other==0)measured++;
            }
            Check(measured==2,"İki ayakta da her basınç çifti yalnız ayak kalkarken yaptığı tahminle puanlanıyor");

            Func<double,double[]> pads=x=>Enumerable.Repeat(x,GripMemory.Pads).ToArray();
            var map=new GripMemory();
            var reliable=new GripSequence{Previous=pads(.315),Support=pads(.4),Result=pads(.5),
                Samples=8,Compared=6,ReferenceLoss=.1};
            var weak=new GripSequence{Previous=pads(.305),Support=pads(.4),Result=pads(1),
                Samples=8,Compared=6,ReferenceLoss=.1,SequenceLoss=.075};
            map.Sequences.Add(reliable);map.Sequences.Add(weak);
            Func<double> forecast=()=>{
                double influence;var estimate=pads(0);
                GripSequence.Predict(map.Sequences,pads(.31),pads(.4),estimate,out influence);
                return .5+influence*(estimate[0]-.5);
            };
            double mixed=forecast();
            map.Sequences.Reverse();
            double reverse=forecast();
            map.Sequences.Remove(reliable);
            double alone=forecast();
            Check(mixed>.5&&mixed<=alone&&alone<=.625&&Near(reverse,mixed),
                "Güvenilir komşu kendi düzeltmesi yokken zayıf basınç tahmininin etkisini büyütmüyor");
        }

        static void GripSequenceChecks(){
            IndependentSequenceCredit();
            GripAmbiguityChecks();
            var b=Fresh();var soles=b.Attention.Soles;var pose=new BirdMotion();
            var a=pose.Feet[0];var z=pose.Feet[1];var map=b.Mind.Travel.Grips[1];
            a.X=-.105;z.X=.105;a.Grip=z.Grip=1;a.Load=z.Load=.5;
            Action sample=()=>{b.Fraction+=.05;soles.Observe(b,pose);};
            sample();a.Load=1;z.Grip=z.Load=0;
            for(int i=0;i<5;i++)sample();
            z.Lift=.09;sample();
            z.Lift=0;z.Grip=1;a.Load=z.Load=.5;sample();
            Check(map.Transfers==1&&map.Sequences.Count==0,
                "Önceki tam kavrama eskidiyse yalnız güncel destek basıncı öğreniliyor");
            z.Lift=.09;z.Grip=z.Load=0;a.Load=1;sample();
            z.Lift=0;z.Grip=1;a.Load=z.Load=.5;sample();
            var group=map.Sequences.Single();
            Check(group.Samples==1&&group.Compared==0&&map.Valid(),
                "İlk gerçek basınç çiftine geriye dönük tahmin başarısı yazılmıyor");
            group.Compared=1;bool invalid=!map.Valid();
            group.Compared=0;group.Samples=map.Transfers+1;invalid&=!map.Valid();
            group.Samples=1;group.ReferenceLoss=.02;invalid&=!map.Valid();
            group.ReferenceLoss=0;group.Previous[0]=double.NaN;
            Check(invalid&&!map.Valid(),"Eksik veya henüz yaşanmamış sıralı temas kanıtı reddediliyor");
            ChangedGripRelation();
            RenderedGripPairs();
        }

        // The support is constant. Vary only the pressure just before release
        // and whether that pattern is informative about the next contact.
        static void ChangedGripRelation(){
            var random=new Random(59721);
            var relations=new Func<int,bool,bool>[]{
                (n,far)=>far,(n,far)=>!far,(n,far)=>random.Next(2)==0,
                (n,far)=>n<64?far:!far,(n,far)=>n<64?far:random.Next(2)==0
            };
            double[] relative=new double[relations.Length];
            for(int mode=0;mode<relations.Length;mode++){
                double total=0,reference=0,early=0,earlyReference=0;
                for(int trial=0;trial<20;trial++){
                    var b=Fresh();var control=Fresh();var pose=new BirdMotion();
                    var a=pose.Feet[0];var z=pose.Feet[1];int tick=0;
                    Action read=()=>{
                        tick++;control.Time=b.Time=100+tick/25;control.Fraction=b.Fraction=.04*(tick%25);
                        b.Attention.Soles.Observe(b,pose);control.Attention.Soles.Observe(control,pose);
                        control.Mind.Travel.Grips[1].Sequences.Clear();
                    };
                    for(int n=0;n<128;n++){
                        bool far=random.Next(2)==0,previous=relations[mode](n,far);
                        a.X=-.105;z.X=previous?.38:.105;a.Load=z.Load=.5;a.Grip=z.Grip=1;z.Lift=0;read();
                        a.Load=1;z.Load=z.Grip=0;z.Lift=.09;read();
                        z.X=far?.38:.105;z.Lift=0;a.Load=z.Load=.5;z.Grip=1;read();
                        if(n<64||n>=72&&n<96)continue;
                        double error=b.Attention.Soles.RecentError(b.ObservationTime).Value;
                        double single=control.Attention.Soles.RecentError(control.ObservationTime).Value;
                        if(n>=96){total+=error;reference+=single;}
                        else{early+=error;earlyReference+=single;}
                    }
                }
                relative[mode]=total/reference;
                Console.WriteLine("    Dizi {0} · 65–72. temaslar {1:F6} / {2:F6}, son 32 temas {3:F6} / {4:F6}",
                    mode+1,earlyReference/160,early/160,reference/640,total/640);
            }
            Check(relative[0]<.15&&relative[1]<.15&&relative[3]<.3,
                "Aynı destekten sonra iki farklı ilişki öğreniliyor, sonradan tersine dönen ilişki güncelleniyor");
            Check(Math.Abs(relative[2]-1)<.02&&Math.Abs(relative[4]-1)<.02,
                "İlgisizleşen veya baştan ilişkisiz bir önceki basınç sürekli belirleyici olmuyor");
        }

        // Feed identical geometry and the same delayed visual sample to both
        // pressure maps. Discard only the control's additional paired fields.
        static void RenderedGripPairs(){
            var b=Fresh();var baseline=Fresh();var motion=new BirdMotion();
            var scene=new AviaryScene();var reader=new SurfaceReader();
            var soles=b.Attention.Soles;var control=baseline.Attention.Soles;
            int scored=0;double paired=0,single=0;
            var now=CameraEpoch;SpatialFrame previous=null;
            for(int cycle=0;cycle<6;cycle++)foreach(bool reverse in new[]{false,true}){
                b.Action=Act.Yuruyor;b.Station=reverse?Place.Suluk:Place.Yemlik;
                b.Target=reverse?Place.Yemlik:Place.Suluk;
                b.Duration=TravelLearning.Duration(b.Action,Math.Abs(Life.X(b.Target)-Life.X(b.Station)));
                for(int n=0;n<=25*b.Duration;n++){
                    PoseAt(b,n/(25.0*b.Duration));motion.Sample(b,b.ObservationTime,reverse);
                    if(previous!=null){
                        b.Mind.Vision.Spatial.Receive(previous,now);
                        baseline.Mind.Vision.Spatial.Receive(previous,now);
                        previous=null;
                    }
                    if((n+cycle)%4==0){
                        scene.Pose(b);var eyes=scene.ReadEyes();eyes.PixelsPerUnit=96;
                        previous=new SpatialRetina(eyes,now).Observe(new RetinalField(32,18,RetinalAim.Centre,now),
                            scene.SampleSurfaces(reader,eyes,now),null,null);
                    }
                    baseline.Time=b.Time;baseline.Fraction=b.Fraction;
                    long before=b.Mind.Travel.Grips.Sum(g=>g.Transfers);
                    soles.Observe(b,motion,now);control.Observe(baseline,motion,now);
                    foreach(var map in baseline.Mind.Travel.Grips)map.Sequences.Clear();
                    if(cycle>=2&&before!=b.Mind.Travel.Grips.Sum(g=>g.Transfers)){
                        var current=soles.RecentError(b.ObservationTime);
                        var original=control.RecentError(baseline.ObservationTime);
                        if(current.HasValue!=original.HasValue)throw new Exception("Farklı adımlar puanlandı");
                        if(current.HasValue){scored++;paired+=current.Value;single+=original.Value;}
                    }
                    now=now.AddMilliseconds(40);
                }
            }
            var maps=b.Mind.Travel.Grips;long contacts=maps.Sum(m=>m.Transfers);
            Console.WriteLine("    Dal modelinde {0} tutuş · güncel {1:F6}, sıralı {2:F6}",scored,single/scored,paired/scored);
            Check(scored>100&&paired<.7*single&&maps.SelectMany(m=>m.Fields).Any(f=>f.Colour!=null)&&
                maps.Sum(g=>g.Sequences.Sum(y=>y.Samples))==contacts&&maps.Sum(g=>g.Sequences.Count)<contacts&&
                maps.Zip(baseline.Mind.Travel.Grips,(x,y)=>x.Transfers==y.Transfers&&x.Weights.SequenceEqual(y.Weights)).All(x=>x),
                "Aynı dal ve renk kanallarında önceki tam basınç, tek ayak öğrenmesini değiştirmeden hatayı azaltıyor");
        }
    }
}
