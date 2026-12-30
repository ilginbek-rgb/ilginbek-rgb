using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PlantarAfferentChecks(){
            ReleaseChecks();
            var rows=PlantarSweep();
            Check(rows.Length==112&&rows.GroupBy(x=>x[2]).All(g=>g.Count()==16&&
                g.All(r=>r[8]==0&&Enumerable.Range(4,8).All(k=>Math.Abs(g.First()[k]-r[k])<1e-8))),
                "112 ayak penceresinde aynı yük eğrisi yedi sabit ve bir düzensiz hızda aynı sinyali veriyor");
            Check(rows.Where(r=>r[2]==2).All(r=>r[6]>0&&r[7]==0)&&
                rows.Where(r=>r[2]==4).All(r=>r[5]>0&&r[6]==0&&r[7]==0)&&
                rows.Where(r=>r[2]==5).All(r=>r[6]==0&&r[7]>0)&&
                rows.Where(r=>r[2]==7).All(r=>r[5]+r[6]+r[7]==0),
                "Artan, sabit ve azalan bası ayrılıyor, ölçülen boşlukta iletim sönüyor");
            var cell=new PlantarAfferents.Cell();
            for(int i=0;i<5;i++)if(cell.StepCurrent(1.25))throw new Exception("Premature pulse");
            Check(Math.Abs(cell.Voltage-1.25*(1-Math.Exp(-.5)))<1e-13&&cell.StepCurrent(20)&&cell.Voltage==0,
                "Hücre eşik altındaki analitik gerilimi izliyor ve atımda sıfırlanıyor");
            for(int i=0;i<PlantarAfferents.DeadMs;i++)
                if(cell.StepCurrent(20))throw new Exception("Short refractory period");
            Check(cell.StepCurrent(20),"Uyarı sürse de direnç döneminde ikinci atım yok");
            var synapse=new PlantarAfferents.Synapse();
            synapse.Advance(true);
            for(int i=1;i<PlantarAfferents.DelayMs;i++)synapse.Advance(false);
            bool arrivedEarly=synapse.Conductance!=0;
            synapse.Advance(false);
            double delivered=synapse.Conductance;
            for(int i=0;i<12;i++)synapse.Advance(false);
            Check(!arrivedEarly&&delivered==1&&Math.Abs(synapse.Conductance-Math.Exp(-1))<1e-13,
                "Bir atım üç milisaniye sonra ulaşıyor ve sinaptik iletkenlik üstel sönüyor");

            var trace=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            for(int i=0;i<load.Length;i++){
                trace.Clear();load[i]=.8;
                trace.Observe(0,load);trace.Observe(.125,load);trace.Observe(.25,load);
                for(int j=0;j<load.Length;j++){
                    if((trace.Transmission(j,0)>0)!=(j==i)||trace.Transmission(j,1)!=0||
                        trace.Transmission(j,2)!=0)throw new Exception("False input or crosstalk");
                }
                if(trace.Pulses(i/12,0)==0||trace.Pulses(1-i/12,0)>0)throw new Exception("Wrong foot");
                for(int channel=0;channel<PlantarAfferents.Channels;channel++){
                    var local=trace.ReleaseAt(.25,i/12,channel).Value;
                    var remote=trace.ReleaseAt(.25,1-i/12,channel).Value;
                    bool on=channel!=1&&channel!=2;
                    if(remote.Arrivals!=0||remote.RelayPulses!=0||remote.Mean.HasValue||
                        on!=(local.Arrivals>0)||on!=local.Mean.HasValue||
                        (on&&!(local.Mean>0&&local.Mean<1)))throw new Exception("Release channel crossover");
                }
                load[i]=0;
            }
            Check(trace.Ready(.375)&&!trace.Ready(.37501),
                "24 ayrı yastıkta ilk değer sahte yük artışı üretmiyor ve eski ölçüm gösterilmiyor");
            trace.Clear();
            trace.Observe(1,load);trace.Observe(1.1,load);
            load[0]=1;
            for(int i=0;i<64;i++)trace.Observe(1.1,load);
            bool unchanged=trace.ElapsedMs==100&&trace.Strain(0)==0&&trace.Transmission(0,0)==0;
            trace.Observe(1.1004,load);trace.Observe(1.1008,load);trace.Observe(1.101,load);
            Check(unchanged&&trace.ElapsedMs==101&&Math.Abs(trace.Strain(0)-(1-Math.Exp(-1.0/12)))<1e-13,
                "Aynı andaki düzeltme yeniden sayılmıyor, bir milisaniyeden kısa aralıklar korunuyor");
            trace.Observe(1.2,load);trace.Observe(1.3,load);trace.Observe(1.426,load);
            bool gap=trace.ElapsedMs==0&&trace.Pulses(0,0)==0&&trace.Transmission(0,0)==0&&!trace.Ready(1.426);
            trace.Observe(1.5,load);trace.Observe(1.4,load);
            Check(gap&&trace.ElapsedMs==0&&trace.Transmission(0,0)==0,
                "Kesinti ve geriye giden saat bekleyen darbeleri ve eski bası izini bırakıyor");
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-.1,1.1}){
                load[0]=.8;trace.Observe(2,load);trace.Observe(2.1,load);
                load[0]=bad;trace.Observe(2.2,load);
                if(trace.ElapsedMs!=0||trace.Strain(0)!=0)throw new Exception("Bad pressure");
            }
            load[0]=.7;trace.Observe(3,load);trace.Observe(3.1,load);trace.Observe(double.NaN,load);
            Check(trace.ElapsedMs==0&&trace.Strain(0)==0,"Geçersiz bası veya saat duyusal akışı kesiyor");

            var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;
            b.Room.Abroad=true;
            foreach(var f in m.Feet){
                f.X=f.RemoteX=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteRadius=.085;
                f.RemoteLeft=-.5;f.RemoteRight=.5;f.Load=.5;f.Grip=1;
            }
            var seed=b.Seed;var intention=b.Mind.Intention;var action=b.Action;var target=b.Target;
            var utc=DateTime.UtcNow;var inputs=new CareSignals();
            Func<bool,string> read=fresh=>CareReading.Read(b,utc,inputs,fresh,false,utc,0,false,false,utc,0).FootDetail;
            for(int i=0;i<=10;i++){At(b,4+i/20.0);soles.Observe(b,m,utc);}
            var units=soles.Afferents;int spikes=units.Pulses(0,0);
            var paired=units.ReleaseAt(4.5,0,0).Value;
            bool visible=read(true).Contains("Kısa süreli sinaps")&&!read(false).Contains("Kısa süreli sinaps")&&
                read(true).Contains("Sürekli bası")&&read(true).Contains("Düşük eşik")&&
                read(true).Contains("İki ayakta ara nöronlar")&&!read(false).Contains("İki ayakta ara nöronlar")&&
                read(true).Contains("Parmak 1–4")&&read(true).Contains("İlk artış atımı")&&
                !read(false).Contains("Parmak 1–4")&&!read(false).Contains("İlk artış atımı")&&
                read(true).Contains("Yüksek eşik")&&!read(false).Contains("Sürekli bası")&&!read(false).Contains("Yüksek eşik")&&
                read(true).Contains("En yoğun 1 ms")&&!read(false).Contains("En yoğun 1 ms")&&
                read(true).Contains("Göreli enerji modeli")&&!read(false).Contains("Göreli enerji modeli")&&
                read(true).Contains("İletimdeki atım")&&!read(false).Contains("Bekleyen toplam maliyet")&&
                read(true).Contains("Enerji yenileme varsayımı 1,5 birim/ms")&&!read(false).Contains("Enerji yenileme varsayımı");
            for(int i=0;i<32;i++){soles.Observe(b,m,utc);read(true);}
            Check(visible&&spikes>0&&spikes==units.Pulses(0,0)&&units.ElapsedMs==500&&
                paired.Arrivals>0&&units.ReleaseAt(4.5,0,0).Value.Sum==paired.Sum&&
                b.Seed==seed&&b.Mind.Intention==intention&&b.Action==action&&b.Target==target,
                "Gerçek modelde bası duyusu salt okunuyor, panelin yenilenmesi atım, karar veya hedef üretmiyor");
            bool blank=!read(true).Contains("Ortalama tahmin hatası")&&!read(true).Contains("İlk artışın zamanlaması");
            ToeEvent(units.Sequence(0),3,4,50);
            ToeEvent(units.Sequence(0),3,4,50);
            string shown=read(true);
            Check(blank&&shown.Contains("İlk artışın zamanlaması")&&!read(false).Contains("İlk artışın zamanlaması")&&
                shown.Contains("Ortalama tahmin hatası")&&shown.Contains("1 olay")&&shown==read(true)&&
                !read(false).Contains("Ortalama tahmin hatası")&&units.Sequence(0).Scored==1&&
                b.Seed==seed&&b.Mind.Intention==intention&&b.Action==action&&b.Target==target,
                "Sıra tahmini yalnızca puanlanan olaydan sonra görünüyor ve yeniden okumak kanıt eklemiyor");
            b.Room.Blocked=true;At(b,4.55);soles.Observe(b,m,utc);
            bool lost=!units.Ready(4.55)&&units.ElapsedMs==0&&units.Pulses(0,0)==0;
            foreach(var f in m.Feet)f.Load=0;
            for(int i=0;i<=6;i++){At(b,4.55+i/20.0);soles.Observe(b,m,utc);}
            bool zero=units.Ready(b.ObservationTime)&&units.Pulses(0,0)==0;
            b.Paused=true;soles.Observe(b,m,utc);
            Check(lost&&zero&&units.ElapsedMs==0&&!units.Ready(b.ObservationTime),
                "Eksik destek, havada ölçülen sıfır ve duraklatılmış oturum birbirine karışmıyor");
        }
    }
}
