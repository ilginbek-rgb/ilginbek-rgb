using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] LearnedState(DriveCircuit circuit){
            return new DriveConnections[]{circuit,circuit.Falling}
                .SelectMany(p=>new[]{p.Synapses,p.DelayedSynapses,p.RecentUpdates,p.DelayedUpdates,p.Support,p.DelayedSupport})
                .SelectMany(a=>a).ToArray();
        }

        static void ReadTimingTrial(DriveCircuit circuit,double now,double age,int sign,bool ramp){
            double hunger=.44-.21*(ramp?Life.Unit(age/12):age>=4?1:0);
            double thirst=.33+sign*.18*(age>=36?1:0);
            circuit.Observe(new[]{hunger,thirst,.1,.1,.1,.1,.1,0},now,1);
        }

        static DriveCircuit SampledHistory(int spacing,int repeats,int sign=1,bool ramp=false,bool extra=false){
            var circuit=new DriveCircuit();
            for(int trial=0;trial<repeats;trial++){
                double start=140+180*trial;
                ReadTimingTrial(circuit,start,0,sign,ramp);
                for(int age=spacing;age<=40;age+=spacing){
                    if(extra)ReadTimingTrial(circuit,start+age-.25,age-.25,sign,ramp);
                    ReadTimingTrial(circuit,start+age,age,sign,ramp);
                    if(extra)ReadTimingTrial(circuit,start+age,age,sign,ramp);
                }
            }
            return circuit;
        }

        // All subjects receive the same probe before the target changes.
        static double[] TimingCurve(DriveCircuit circuit){
            double start=20000;
            ReadTimingTrial(circuit,start,0,0,false);
            var curve=new double[8];
            for(int i=0;i<curve.Length;i++){
                int age=4*(i+1);
                ReadTimingTrial(circuit,start+age,age,0,false);
                curve[i]=circuit.ExpectedChange(1);
            }
            return curve;
        }

        static void SamplingChecks(){
            var standard=SampledHistory(4,64);
            var weights=LearnedState(standard);
            var curve=TimingCurve(standard);
            foreach(bool ramp in new[]{false,true}){
                var reference=SampledHistory(4,64,1,ramp);
                var learned=LearnedState(reference);var expected=TimingCurve(reference);
                var birds=new[]{SampledHistory(1,64,1,ramp),SampledHistory(2,64,1,ramp),SampledHistory(4,64,1,ramp,true)};
                Check(birds.All(b=>LearnedState(b).SequenceEqual(learned)&&TimingCurve(b).SequenceEqual(expected)),
                    "1, 2, 4 saniye ve ara/çift okumalar aynı 768 sinaps değerini ve zaman eğrisini veriyor, kademeli değişim="+ramp);
            }
            var single=TimingCurve(SampledHistory(4,1));
            var negative=TimingCurve(SampledHistory(2,64,-1));
            Console.WriteLine("    Sinyal saati: 64 deneyimde ilk / 28. saniye {0:F4} / {1:F4}; tek deneyim {2:F4}; azalan sonuç {3:F4}",
                curve[0],curve[7],single[7],negative[7]);
            Check(weights.Any(w=>Math.Abs(w)>.01)&&curve.All(x=>x>=0)&&negative.All(x=>x<=0)
                &&curve[7]>.1&&curve[7]>single[7]+.08&&negative[7]<-.1,
                "Tek kanıt ile tekrarlanan deneyim ayrışıyor ve yalnız artış veya azalış görüldüğünde ters işaret uydurulmuyor");

            var peek=new DriveCircuit();peek.Synapses[1*8]=.7;
            peek.Observe(new double[8],0,1);
            var needs=new double[8];needs[0]=.18;
            var before=LearnedState(peek);peek.Observe(needs,1,1);
            needs[1]=.18;peek.Observe(needs,2,1);
            Check(peek.ExpectedChange(1)>.65&&LearnedState(peek).SequenceEqual(before),
                "Ara okumada güncel ihtiyaç beklentiye hemen ulaşır, öğrenme saatinden önce ağırlık ve destek değişmez");
            peek.Observe(needs,90,1);
            Check(peek.ExpectedChange(1)==0&&before.SequenceEqual(LearnedState(peek)),
                "Gözlemsiz aralıkta birikmiş öğrenme adımları sonradan üretilmiyor");

            // Both schedules see the two real changes at exactly 3 and 7 s.
            // The sparse one crosses the 4 and 8 s boundaries between reads.
            var sparse=new DriveCircuit();var dense=new DriveCircuit();
            for(int trial=0;trial<24;trial++){
                int start=160*trial;
                for(int age=0;age<=9;age++){
                    var reading=new double[8];reading[0]=age>=3?.2:0;reading[1]=age>=7?.2:0;
                    dense.Observe(reading,start+age,1);
                    if(age==0||age==3||age==7||age==9)sparse.Observe(reading,start+age,1);
                }
            }
            Check(dense.Synapses[8]>.5&&LearnedState(dense).SequenceEqual(LearnedState(sparse)),
                "Saat sınırını aşan düzensiz okuma, aynı anda görülen iki gerçek olayı geriye taşımıyor");

            var boundaryOnly=new DriveCircuit();var waking=new DriveCircuit();
            for(int trial=0;trial<24;trial++){
                int start=160*trial;
                boundaryOnly.Rest();waking.Rest();
                waking.Observe(new double[8],start+1,1);
                for(int age=4;age<=16;age+=4){
                    var reading=new double[8];reading[6]=age>=8?.4:.2;reading[1]=age>=12?.18:0;
                    boundaryOnly.Observe(reading,start+age,1);waking.Observe(reading,start+age,1);
                }
            }
            Check(waking.Synapses[14]>.5&&LearnedState(waking).SequenceEqual(LearnedState(boundaryOnly)),
                "Uyanınca ilk tam pencereden önceki kısmi okuma yeni öğrenme adımı eklemiyor");

            var omitted=SampledHistory(4,64);
            for(int trial=0;trial<64;trial++)
                for(int age=0;age<=40;age+=4)ReadTimingTrial(omitted,140+180*(64+trial)+age,age,0,false);
            double afterOmissions=TimingCurve(omitted)[7];
            Check(afterOmissions>=0&&afterOmissions<curve[7]*.5,
                "Beklenen sonuç tekrar tekrar çıkmadığında bağlantı ters yönde bir beklenti kurmadan sönüyor");

            var relearn=SampledHistory(4,64);
            double trained=relearn.Falling.DelayedSynapses[8];
            var control=SampledHistory(4,64);
            for(int trial=64;trial<192;trial++){
                for(int age=0;age<=40;age+=4){
                    double time=140+180*trial+age;
                    ReadTimingTrial(control,time,age,0,false);
                    if(trial<128)ReadTimingTrial(relearn,time,age,0,false);
                }
            }
            double weakened=relearn.Falling.DelayedSynapses[8];
            for(int trial=128;trial<192;trial++)for(int age=0;age<=40;age+=4)
                ReadTimingTrial(relearn,140+180*trial+age,age,1,false);
            double regained=relearn.Falling.DelayedSynapses[8],unpaired=control.Falling.DelayedSynapses[8];
            Console.WriteLine("    Yeniden öğrenme ağırlığı: ilk {0:F5}, sonuç atlanınca {1:F5}, eşleşme dönünce {2:F5}, eşleşmesiz kontrol {3:F5}",trained,weakened,regained,unpaired);
            Check(trained>weakened+.01&&regained>weakened+.01&&regained>unpaired+.01,
                "Aynı zayıflamış bağlantı yalnız sonuçlar tekrar eşleştiğinde geri güçleniyor");

            var usual=Fresh();var frequent=Fresh();
            usual.Mind.SampleBody(usual);frequent.Mind.SampleBody(frequent);
            for(int second=0;second<600;second++){
                Life.Advance(usual,1);Life.Advance(frequent,1);frequent.Mind.SampleBody(frequent);
            }
            Check(LearnedState(usual.Mind.Signals).SequenceEqual(LearnedState(frequent.Mind.Signals))
                &&usual.Mind.Experience.SequenceEqual(frequent.Mind.Experience)&&usual.Seed==frequent.Seed
                &&usual.Action==frequent.Action&&usual.Eaten==frequent.Eaten&&usual.Drunk==frequent.Drunk,
                "On dakikalık olağan yaşamda ek beden okumaları seçilen davranışları veya bağlantıları değiştirmiyor");
        }
    }
}
