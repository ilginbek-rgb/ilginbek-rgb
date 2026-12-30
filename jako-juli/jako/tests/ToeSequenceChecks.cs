using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static void QuietTicks(ToeSequence memory,int ticks){
            for(int i=0;i<ticks;i++)memory.Tick(0);
        }
        static void ToeEvent(ToeSequence memory,int lead,int hits,int delay){
            QuietTicks(memory,250);
            memory.Tick(lead);
            for(int i=1;i<=125;i++)memory.Tick(i==delay?hits:0);
        }
        static double?[][] ToeSequenceRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<3;series++){
                var memory=new ToeSequence();
                for(int i=0;i<40;i++){
                    int lead=1<<(i%2);
                    bool flip=series==1?i>=20:series==2&&(i/2)%2==1;
                    int hits=((lead==1)^flip)?4:8;
                    ToeEvent(memory,lead,hits,100);
                    var score=memory.Last;
                    rows.Add(new double?[]{series,i+1,lead,hits,score.HasValue?score.Value.Pooled:(double?)null,
                        score.HasValue?score.Value.ByLead:(double?)null,score.HasValue?score.Value.Recent:(double?)null});
                }
                if(memory.Completed!=40||memory.Scored!=38)throw new Exception("Unexpected evidence count");
            }
            return rows.ToArray();
        }
        static bool NearToe(double actual,double expected){return Math.Abs(actual-expected)<1e-10;}
        // Test the whole chain from pressure ramps to relay cells and scores.
        static PlantarAfferents ToeRamps(int step,int repeat){
            var a=new PlantarAfferents();
            var loads=new double[PlantarAfferents.Pads];
            for(int ms=0;ms<=4000;ms+=step){
                int phase=ms%1000;
                SetDigitLoad(loads,0,0,.72*Math.Max(0,1-Math.Abs(phase-300)/50.0));
                SetDigitLoad(loads,0,2,.72*Math.Max(0,1-Math.Abs(phase-400)/50.0));
                for(int i=0;i<repeat;i++)a.Observe(ms/1000.0,loads);
            }
            return a;
        }
        // Same follower in every event. Only its first delay changes.
        static double?[][] ToeTimingRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<3;series++){
                var m=new ToeSequence();
                for(int i=0;i<40;i++){
                    int lead=1<<(i%2);
                    bool flip=series==1?i>=20:series==2&&(i/2)%2==1;
                    int delay=((lead==1)^flip)?25:100;
                    ToeEvent(m,lead,4,delay);
                    var a=m.Last;var b=m.LastTiming;
                    if(a.HasValue!=(i>=2)||b.HasValue!=a.HasValue||m.LastFollowers!=4)
                        throw new Exception("Timing sample differs from endpoint sample");
                    var r=new double?[]{series,i+1,lead,delay,null,null,null,null,null,null};
                    if(a.HasValue){
                        r[4]=a.Value.Pooled;r[5]=a.Value.ByLead;r[6]=a.Value.Recent;
                        r[7]=b.Value.Pooled;r[8]=b.Value.ByLead;r[9]=b.Value.Recent;
                    }
                    rows.Add(r);
                }
            }
            return rows.ToArray();
        }
        static void ToeTimingChecks(){
            var rows=ToeTimingRows();
            double[] local={.004039862363271,.100996559081776,.056352826229390};
            double[] recent={.016889280565607,.067555359742265,.070751033462912};
            for(int j=0;j<3;j++){
                double[] mean=new double[6];
                for(int i=20;i<40;i++)
                    for(int k=0;k<6;k++)mean[k]+=rows[40*j+i][4+k].Value/20;
                Check(NearToe(mean[0],.002093555100937)&&NearToe(mean[1],.004039862363271)&&
                    NearToe(mean[2],.016889280565607)&&NearToe(mean[3],.053512442067446)&&
                    NearToe(mean[4],local[j])&&NearToe(mean[5],recent[j]),
                    "Sonuç aynı kaldığında ilk atımın zamanı ayrıca öğreniliyor, dizi "+(j+1));
            }
            var m=new ToeSequence();
            ToeEvent(m,7,8,1);
            QuietTicks(m,250);m.Tick(7);QuietTicks(m,124);m.Tick(8);
            Check(m.Scored==1&&NearToe(m.Last.Value.ByLead,1.0/9)&&
                NearToe(m.LastTiming.Value.ByLead,(124*4+1)/(125.0*9)),
                "Birinci ve son milisaniyedeki iki atımın sonuçları aynı, zaman hataları farklı");
            QuietTicks(m,250);m.Tick(7);m.Tick(8);QuietTicks(m,123);m.Interrupt();
            Check(m.Completed==2&&!m.LastTiming.HasValue&&m.MeanTiming.HasValue,
                "Kesilen zaman tahmini öğrenilmiyor ve önceki ortalama korunuyor");
            ToeEvent(m,7,0,1);
            Check(NearToe(m.LastTiming.Value.ByLead,(124*.25+9.0/16)/125),
                "İlk atım yoksa bütün süre boyunca olumsuz sonuç kullanılıyor");
            var first=new ToeSequence();var repeat=new ToeSequence();
            for(int i=0;i<8;i++){
                QuietTicks(first,250);QuietTicks(repeat,250);
                first.Tick(7);repeat.Tick(7);
                int delay=i%3==0?0:10*i;
                for(int t=1;t<=125;t++){
                    first.Tick(t==delay?8:0);
                    repeat.Tick(delay>0&&t>=delay?15:7);
                }
            }
            Check(first.Scored==7&&first.Scored==repeat.Scored&&
                NearToe(first.MeanTiming.Value.Recent,repeat.MeanTiming.Value.Recent)&&
                NearToe(first.MeanTiming.Value.Pooled,repeat.MeanTiming.Value.Pooled),
                "Aynı parmağın sonraki atımları ilk atımın zamanını ve ağırlığını değiştirmiyor");
            var grouped=new ToeSequence();
            for(int i=0;i<2;i++){
                QuietTicks(grouped,250);grouped.Tick(1,false);grouped.Tick(2,false);grouped.Tick(4);
                grouped.Tick(8);QuietTicks(grouped,124);
            }
            Check(grouped.LastLead==7&&grouped.LastFollowers==8&&
                NearToe(grouped.MeanTiming.Value.ByLead,1.0/9),
                "Zaman ölçümü aynı basınç örneğindeki tüm öncülerden sonra başlıyor");
        }
        static double[][] DigitPairRows(){
            var rows=new List<double[]>();
            for(int i=0;i<3;i++)for(int j=i+1;j<4;j++){
                int x=1<<i,y=1<<j,lead=15-x-y;
                foreach(bool same in new[]{true,false})foreach(bool reverse in new[]{true,false})
                foreach(int probe in new[]{0,x,y,x|y})foreach(bool spaced in new[]{false,true}){
                    var m=new ToeSequence();
                    for(int t=0;t<4;t++){
                        bool phase=(t%2==0)^reverse;
                        ToeEvent(m,lead,same?(phase?x|y:0):(phase?x:y),50);
                    }
                    QuietTicks(m,250);m.Tick(lead);
                    for(int t=1;t<=125;t++){
                        int mask=spaced?((t==1?x:0)|(t==125?y:0)):(t==62?x|y:0);
                        m.Tick((probe&mask)|lead);
                    }
                    var loss=m.LastPair.Value;
                    if(loss.Pairs!=1||m.LastFollowers!=probe||m.PairScored!=4||!NearToe(m.Last.Value.ByLead,.25))
                        throw new Exception("Unmatched toes");
                    bool matches=same==(probe==0||probe==(x|y));
                    rows.Add(new[]{(double)lead,same?1:0,reverse?1:0,probe,spaced?1:0,
                        matches?1:0,loss.Independent,loss.Joint});
                }
            }
            return rows.ToArray();
        }
        static void DigitPairChecks(){
            var rows=DigitPairRows();
            int same=0;
            foreach(var r in rows){
                if(!NearToe(r[6],.75)||!NearToe(r[7],r[5]==1?19.0/36:43.0/36))
                    throw new Exception("Joint mask loss");
                if(r[5]==1)same++;
            }
            Check(rows.Length==192&&same==96,
                "192 dizide aynı tekil olasılıklar farklı ikili örüntüler taşıyor, tersine dönüşte ortak tahmin de yanılabiliyor");
            var all=new ToeSequence();
            for(int trial=0;trial<2;trial++)for(int lead=1;lead<15;lead++)
                ToeEvent(all,lead,trial==0?0:15,10);
            Check(all.Completed==28&&all.Scored==14&&all.PairScored==10&&all.MeanPair.Value.Pairs==18&&
                !all.LastPair.HasValue&&NearToe(all.MeanPair.Value.Joint,1.0),
                "İlk grupta üç parmak varsa ikili sonuç yok, üç çift görülen olay yine tek ağırlık taşıyor");
            var m=new ToeSequence();
            for(int i=0;i<4;i++)ToeEvent(m,3,i%2==0?0:12,60);
            QuietTicks(m,250);m.Tick(3);m.Tick(4);QuietTicks(m,123);m.Interrupt();
            bool gap=m.PairScored==3&&!m.LastPair.HasValue;
            QuietTicks(m,250);m.Tick(3);
            for(int i=1;i<=125;i++)m.Tick(4);
            m.Tick(8);
            Check(gap&&m.PairScored==4&&m.LastFollowers==4&&NearToe(m.LastPair.Value.Joint,43.0/36),
                "Kesilen çift öğrenilmiyor, 125 tekrar tek parmak ve 126. ms sonraki ölçüm olarak kalıyor");
            double? baseline=null;
            foreach(int step in new[]{1,10,25,50})foreach(int repeat in new[]{1,5}){
                var pads=ToeRamps(step,repeat);
                var stream=pads.Sequence(0);
                if(stream.PairScored!=3||stream.MeanPair.Value.Pairs!=9||pads.Sequence(1).MeanPair.HasValue||
                    baseline.HasValue&&!NearToe(baseline.Value,stream.MeanPair.Value.Joint))
                    throw new Exception("Pressure to pair");
                baseline=stream.MeanPair.Value.Joint;
            }
            Check(baseline.HasValue,"Basınçtan ikili ilişkiye dört örnek aralığında ve tekrarlanan karelerde aynı hata kalıyor");
        }
        static void ToeSequenceChecks(){
            DigitPairChecks();
            ToeTimingChecks();
            var a=new ToeSequence();
            QuietTicks(a,249);a.Tick(1);QuietTicks(a,125);
            Check(a.Completed==0&&!a.Mean.HasValue,"Yetersiz sessizlik ilk olayı ve ölçülmeyen puanı üretmiyor");
            a.Interrupt();QuietTicks(a,250);a.Tick(3);QuietTicks(a,124);
            bool before=a.Completed==0;
            a.Tick(4);
            Check(before&&a.Completed==1&&!a.Last.HasValue&&a.Scored==0,
                "İlk eşzamanlı parmak grubu 125 ms tamamlanmadan öğrenilmiyor ve kendini puanlamıyor");
            QuietTicks(a,250);a.Tick(3);
            for(int i=1;i<=125;i++)a.Tick(7);
            Check(a.Scored==1&&NearToe(a.Last.Value.ByLead,1.0/9)&&NearToe(a.Last.Value.Pooled,1.0/9),
                "İlk atımdan 125 ms sonraki sinyal geçerli, yinelemeler ve öncülerin tekrarları tek örneğe dönüşüyor");
            ToeEvent(a,15,0,50);
            Check(a.Completed==2&&a.Scored==1,"Dört parmak aynı anda başlayınca izlenecek başka parmak kalmıyor");
            ToeEvent(a,5,0,1);
            Check(a.Completed==3&&a.Scored==1&&!a.Last.HasValue,
                "Farklı öncü grubu önceki tek parmağın veya eşzamanlı grubun puanını devralmıyor");
            var b=new ToeSequence();
            ToeEvent(b,7,0,10);b.Tick(8);
            ToeEvent(b,7,8,1);
            Check(b.Scored==1&&NearToe(b.Last.Value.ByLead,4.0/9),
                "126. milisaniyedeki atım dışarıda kalıyor, ilk milisaniyedeki atım içeride");
            QuietTicks(b,250);b.Tick(7);b.Tick(8);QuietTicks(b,123);b.Interrupt();
            QuietTicks(b,250);b.Tick(7);QuietTicks(b,125);
            Check(b.Completed==3&&b.Scored==2&&NearToe(b.Last.Value.ByLead,.25),
                "Kesilen tahmin sayılmıyor, daha önce tamamlanan iki örneğin bilgisi kalıyor");
            var rows=ToeSequenceRows();
            var means=new double[3,3];
            bool complete=rows.Length==120;
            foreach(var r in rows){
                for(int k=0;k<3;k++){
                    complete&=r[4+k].HasValue==(r[1]>2);
                    if(r[4+k].HasValue)means[(int)r[0].Value,k]+=r[4+k].Value/38;
                }
            }
            Check(complete&&NearToe(means[0,0],.183534519461488)&&NearToe(means[0,1],.0183384640846931)&&
                NearToe(means[0,2],.0294553035270763),"Kararlı sırada öncüye göre tahminlerin hatası ayak ortalamasından düşük");
            Check(NearToe(means[1,0],means[0,0])&&NearToe(means[1,1],.188437932011895)&&
                NearToe(means[1,2],.118343161731741),"Sıra tersine döndüğünde yakın örnekler daha hızlı uyum sağlıyor");
            Check(NearToe(means[2,0],means[0,0])&&NearToe(means[2,1],.195347365575378)&&
                NearToe(means[2,2],.209833651757556),"Dengeli karşı örnekte ilk parmağa göre ayırmak hata payını artırabiliyor");
            bool ramps=true;double? priorTiming=null;
            foreach(int step in new[]{1,10,25,50})foreach(int repeat in new[]{1,5}){
                var pads=ToeRamps(step,repeat);
                var stream=pads.Sequence(0);
                var timing=stream.MeanTiming;
                ramps&=timing.HasValue&&!pads.Sequence(1).MeanTiming.HasValue&&
                    (!priorTiming.HasValue||repeat==1||NearToe(priorTiming.Value,timing.Value.ByLead));
                priorTiming=timing.Value.ByLead;
                ramps&=stream.Completed==4&&stream.Scored==3&&pads.Sequence(1).Completed==0&&
                    stream.Mean.HasValue&&NearToe(stream.Mean.Value.ByLead,(1.0/9+1.0/16+1.0/25)/3);
            }
            Check(ramps,"Basınçtan atıma dört örnekleme aralığı ve aynı kareyi beş kez okuma üç tahmini değiştirmiyor");
            var g=ToeRamps(50,1);
            var input=new double[PlantarAfferents.Pads];
            g.Observe(4.1,input);g.Observe(4.2,input);
            SetDigitLoad(input,0,0,.72);
            g.Observe(4.25,input);
            g.Observe(4.5,input);
            g.Observe(4.6,input);g.Observe(4.7,input);g.Observe(4.8,input);
            Check(g.Sequence(0).Completed==4&&g.Sequence(0).Scored==3&&!g.Sequence(0).Last.HasValue&&
                !g.Sequence(0).LastTiming.HasValue&&g.Sequence(0).MeanTiming.HasValue,
                "Gerçek aktarım dizisindeki ölçüm boşluğu yarım olayı ve anlık puanı temizliyor");
        }
    }
}
