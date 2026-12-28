using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly double[] MissingDriveSamples={Double.NaN,Double.PositiveInfinity,Double.NegativeInfinity};

        static DriveCircuit DriveGapSeries(int source,int step,int effect,int at,double bad){
            var c=new DriveCircuit();int dest=(source+1)%8,other=(source+3)%8;
            for(int t=0;t<=20;t++){
                if(t%4!=0&&t!=at)continue;
                var needs=Enumerable.Repeat(.4,8).ToArray();
                if(t>=4)needs[source]+=.18*step;
                if(t>=8)needs[dest]+=.18*effect;
                if(t==at)needs[other]=bad;
                c.Observe(needs,t,1);
                var projection=c.Anticipate(needs);
                if(!c.Valid()||projection.Any(x=>!SensoryTrace.Finite(x))||
                    Enumerable.Range(0,8).Any(i=>!SensoryTrace.Finite(c.ExpectedChange(i))))
                    throw new Exception("Bozuk ölçüm diğer sinyallere yayıldı");
            }
            return c;
        }

        static void DriveGapChecks(){
            int count=0;
            foreach(int at in new[]{0,4,8,12,3,5,7,9})
            for(int src=0;src<8;src++)foreach(int sign in new[]{-1,1})foreach(int effect in new[]{-1,1}){
                var normal=DriveGapSeries(src,sign,effect,at,.4);
                var expected=LearnedState(normal);
                if((sign>0?normal:normal.Falling).Synapses[8*((src+1)%8)+src]*effect<=0)
                    throw new Exception("Sağlam karşılaştırma bağlantı kurmadı");
                foreach(double bad in MissingDriveSamples){
                    var test=DriveGapSeries(src,sign,effect,at,bad);
                    if(!expected.SequenceEqual(LearnedState(test)))
                        throw new Exception("İlgisiz eksik ölçüm sinaps değiştirdi "+at+" / "+src);
                    count++;
                }
            }
            Check(count==768,"768 tek kanal kesintisinde iki sağlam duyumun öğrenmesi ve 768 bağlantı değeri değişmiyor");
            MissingDriveOutcomeChecks();
            InterruptedDriveSourceChecks();
            DriveClockFaultChecks();
        }

        static void MissingDriveOutcomeChecks(){
            int count=0;
            foreach(double fault in MissingDriveSamples)foreach(int src in Enumerable.Range(0,8))
            foreach(int sign in new[]{-1,1})foreach(bool late in new[]{false,true}){
                int dest=(src+1)%8,link=8*dest+src,end=late?36:8;
                var miss=new DriveCircuit();var still=new DriveCircuit();
                for(int t=0;t<end;t+=4){
                    var input=Enumerable.Repeat(.4,8).ToArray();
                    if(t>=4)input[src]+=.18*sign;
                    miss.Observe(input,t,1);still.Observe(input,t,1);
                }
                // Seed only the pathway under test after the common history.
                // A genuinely unchanged target must still weaken that link.
                foreach(var c in new[]{miss,still}){
                    var branch=sign>0?c:c.Falling;
                    (late?branch.DelayedSynapses:branch.Synapses)[link]=.62;
                    (late?branch.DelayedSupport:branch.Support)[link]=.51;
                }
                var prior=LearnedState(miss);
                var needs=Enumerable.Repeat(.4,8).ToArray();needs[src]+=.18*sign;
                still.Observe(needs,end,1);
                needs[dest]=fault;miss.Observe(needs,end,1);
                needs[dest]=.73;miss.Observe(needs,end+4,1);
                var measured=sign>0?still:still.Falling;
                if(!LearnedState(miss).SequenceEqual(prior)||(late?measured.DelayedSynapses:measured.Synapses)[link]>=.62||
                    (late?measured.DelayedSupport:measured.Support)[link]>=.51)
                    throw new Exception("Eksik sonuç ile gözlenmiş sıfır karıştı "+end);
                count++;
            }
            Check(count==96,"96 erken ve gecikmiş sonuçta eksik hedef ve ilk dönüş korunuyor, gözlenen sıfır beklentiyi zayıflatıyor");
        }

        static void InterruptedDriveSourceChecks(){
            int count=0;
            foreach(double fault in MissingDriveSamples)foreach(int at in new[]{5,7,8,33,35,36})
            foreach(int sign in new[]{-1,1})foreach(int effect in new[]{-1,1})for(int src=0;src<8;src++){
                int dest=(src+1)%8,link=8*dest+src;
                var gapped=new DriveCircuit();var clean=new DriveCircuit();
                int offset=at>8?28:0;
                var needs=Enumerable.Repeat(.4,8).ToArray();gapped.Observe(needs,0,1);
                needs[src]+=.18*sign;
                for(int t=4;t<=4+offset;t+=4)gapped.Observe(needs,t,1);
                foreach(var c in new[]{gapped,clean}){
                    var branch=sign>0?c:c.Falling;
                    branch.Synapses[link]=.43;branch.DelayedSynapses[link]=.31;
                }
                gapped.Observe(needs,4.1+offset,1);
                if(gapped.ExpectedChange(dest)<(offset==0?.4:.2))throw new Exception("Kesinti öncesi kaynak yok");
                needs[src]=fault;gapped.Observe(needs,at,1);
                needs[src]=.5;gapped.Observe(needs,10+offset,1);
                if(gapped.ExpectedChange(dest)!=0)throw new Exception("Eksik kanal ön okumada etkin kaldı");
                // A new baseline, then a real pair one and two windows later.
                for(int t=12;t<=20;t+=4){
                    if(t==16)needs[src]+=.18*sign;
                    if(t==20)needs[dest]+=.18*effect;
                    gapped.Observe(needs,t+offset,1);clean.Observe(needs,t+offset,1);
                    if(!LearnedState(gapped).SequenceEqual(LearnedState(clean))||
                        !Near(gapped.ExpectedChange(dest),clean.ExpectedChange(dest)))
                        throw new Exception("Kesinti eski kaynağın yaşını yeni ölçüme geçirdi");
                }
                if(((sign>0?gapped:gapped.Falling).Synapses[link]-.43)*effect<=0)
                    throw new Exception("Kesintiden sonra yeni öğrenme başlamadı");
                count++;
            }
            Check(count==576,"576 erken ve geç kaynak kesintisinde eski etkinlik ayrılıyor, yeni eşleşme iki yönde tekrar öğreniliyor");
        }

        static void DriveClockFaultChecks(){
            int count=0;
            foreach(double bad in MissingDriveSamples){
                var c=new DriveCircuit();c.Synapses[8]=.61;
                var needs=Enumerable.Repeat(.4,8).ToArray();c.Observe(needs,0,1);
                needs[0]+=.18;c.Observe(needs,4,1);
                var prior=LearnedState(c);
                double valid=c.ExpectedChange(1);
                c.SensoryInput(0,.06);c.SensoryInput(0,bad);
                c.Observe(needs,bad,1);c.Observe(needs,Double.MaxValue,1);
                if(!Near(c.ExpectedChange(1),valid)||valid<.6)throw new Exception("Bozuk saat veya dış girdi tahmini değiştirdi");
                c.Observe(needs,8,bad);
                if(!prior.SequenceEqual(LearnedState(c)))throw new Exception("Geçersiz öğrenme katsayısı belleğe yazıldı");
                // A fault reported at 13 may not erase the valid omission
                // at 12. The prior reading is the one available at 12.
                needs[0]=bad;c.Observe(needs,13,1);
                if(c.Synapses[8]>=.61||c.ExpectedChange(1)!=0||!c.Valid())
                    throw new Exception("Sonraki kesinti önceki tam aralığı yok etti");
                count++;
            }
            Check(count==3,"Bozuk saat, katsayı ve harici sinyal kalıcı iz bırakmıyor, sonraki kesinti önceki gözlemi silmiyor");
        }
    }
}
