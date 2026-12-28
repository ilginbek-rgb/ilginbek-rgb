using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly int[] ReleaseRates={5,10,20,25,40,60,80,120};

        static bool ReturnLearned(SensoryCircuit net,int ch){
            var row=net.Find(-1,ch);
            if(row==null)return false;
            if(row.Trials!=1||row.Weights[ch]+row.Weights[ch+SensoryCircuit.Channels]<.01)
                throw new Exception("Süren duyum fazladan ya da yanlış bağ üretti");
            return true;
        }
        static bool ReturnAtOffset(int ch,int hz,double start,double offset,bool held,int mode){
            var c=new SensoryCircuit();var s=new SensoryTrace();int bit=1<<ch;
            for(int i=0;i<=hz;i++){
                double t=i/(double)hz,now=start+t;
                bool on=held?t>=.4&&i<hz:i==hz;
                if(mode==1)s.Sample(c,now,0,1);
                s.Sample(c,now,on?bit:0,1);
                if(mode==2)s.Sample(c,now,on?bit:0,1);
            }
            double gap=(ch==FaceCue?1.5:.65)+offset;
            for(int i=1;i/(double)hz<gap-1e-9;i++)s.Sample(c,start+1+i/(double)hz,0,1);
            double second=start+1+gap;
            s.Sample(c,second,bit,1);s.Sample(c,second+.14,0,1);
            return ReturnLearned(c,ch);
        }
        static void HeldReleaseChecks(){
            foreach(bool held in new[]{false,true}){
                int n=0;
                foreach(double start in new[]{0.0,500.25,86400.07,2209032000.0})
                for(int ch=0;ch<SensoryCircuit.Channels;ch++)
                foreach(double offset in new[]{-.21,-.15,-.09,-.05,-.02,-.01,-.000001,0,.000001,.01,.1,.2})
                foreach(int hz in ReleaseRates){
                    for(int mode=0;mode<3;mode++)
                        if(ReturnAtOffset(ch,hz,start,offset,held,mode)!=(offset>0))
                            throw new Exception("Duyunun dönüş zamanı değişti "+ch+" / "+hz+" / "+offset+" / "+mode);
                    n++;
                }
                Check(n==3840,held?
                    "Süren duyumda ilk sessiz kareden sonraki aynı ara 5–120 Hz aralığında aynı kanıtı bırakıyor":
                    "Tek atımın dönüşü ayrı bir sessiz kare beklemiyor, parçalı ve yinelenen iletim ölçümü bozmuyor");
            }
            MixedReleaseChecks();
            InterruptedReleaseChecks();
            UncertainReleaseChecks();
            IrregularReleaseChecks();
        }
        static void InterruptedReleaseChecks(){
            int n=0;
            for(int ch=0;ch<SensoryCircuit.Channels;ch++)
            foreach(string kind in new[]{"clear","own","nan","gap","reverse"}){
                var c=new SensoryCircuit();var s=new SensoryTrace();int bit=1<<ch;
                s.Sample(c,0,0,1);s.Sample(c,.1,bit,1);s.Sample(c,.2,bit,1);
                s.Sample(c,.3,0,1);s.Sample(c,.4,0,1);
                if(kind=="clear")s.Clear();
                if(kind=="own")s.OwnVoice(.44);
                if(kind=="nan")s.Sample(c,double.NaN,0,1);
                double start=kind=="reverse"?.15:kind=="gap"?1:.45;
                s.Sample(c,start,0,1);s.Sample(c,start+.05,bit,1);
                double next=start+.05+(ch==FaceCue?1.5:.65)+.000001;
                for(double t=start+.1;t<next-.20;t+=.05)s.Sample(c,t,0,1);
                s.Sample(c,next,bit,1);s.Sample(c,next+.15,0,1);
                if(c.Paths.Count!=1||!ReturnLearned(c,ch))
                    throw new Exception("Eski kesilme zamanı yeni atımı bastırdı "+kind);
                n++;
            }
            Check(n==50,"Kesinti, kendi sesi ve saatin geri gitmesi önceki duyumun bitiş bilgisini temizliyor");
        }
        static void MixedReleaseChecks(){
            int n=0;
            for(int ch=0;ch<SensoryCircuit.Channels;ch++)
            for(int other=0;other<SensoryCircuit.Channels;other++){
                if(ch==other)continue;
                foreach(bool heldFirst in new[]{false,true}){
                    var c=new SensoryCircuit();var s=new SensoryTrace();
                    int a=1<<ch,b=1<<other;
                    s.Sample(c,0,0,1);
                    s.Sample(c,.1,a,1);s.Sample(c,.2,0,1);s.Sample(c,.2,a,1);
                    double at=.3+(ch==FaceCue?1.5:.65)-.01;
                    for(int i=3;i*.1<at;i++)s.Sample(c,i*.1,0,1);
                    s.Sample(c,at,heldFirst?a:b,1);s.Sample(c,at,heldFirst?b:a,1);
                    s.Sample(c,at+.15,0,1);
                    var row=c.Find(-1,ch);
                    if(c.Paths.Count!=1||row==null||row.Trials!=1||
                        row.Weights[other]+row.Weights[other+SensoryCircuit.Channels]<.01)
                        throw new Exception("Süren duyum başka kanalı örttü "+ch+" / "+other);
                    n++;
                }
            }
            Check(n==180,"Dönüşü henüz ayrı sayılmayan sinyal yanında farklı duyum her iki iletim sırasında da öğreniliyor");
        }

        // The generator knows the true edge times. The receiver sees only
        // the bracketing samples. No hidden time is passed to the trace.
        static bool ObservedReturn(int ch,double before,double down,double prior,double up,double step){
            var net=new SensoryCircuit();var s=new SensoryTrace();int bit=1<<ch;
            s.Sample(net,before-2*step,0,1);
            s.Sample(net,before-step,bit,1);s.Sample(net,before,bit,1);
            s.Sample(net,down,0,1);
            for(double t=down+.25;t<prior-step-1e-8;t+=.25)s.Sample(net,t,0,1);
            if(prior-step>down+1e-8)s.Sample(net,prior-step,0,1);
            if(prior>down+1e-8)s.Sample(net,prior,0,1);
            s.Sample(net,up,bit,1);s.Sample(net,up+.14,0,1);
            return ReturnLearned(net,ch);
        }
        static void UncertainReleaseChecks(){
            foreach(int late in new[]{0,1,2}){
                int n=0;int[] early=new int[4],lost=new int[4];
                foreach(int ch in new[]{SoundCue,FaceCue})
                foreach(int hz in ReleaseRates)
                for(int phase=0;phase<100;phase++)
                for(int k=-24;k<=24;k++){
                    double step=1.0/hz,gate=ch==FaceCue?1.5:.65;
                    double off=1+phase*step/100,on=off+gate+k*.01;
                    double width=late==1?.31:step,back=late==2?.31:step;
                    double down=late==1?off+width*(phase+.5)/100:Math.Ceiling(off*hz-1e-8)*step;
                    double up=late==2?on+back*((phase*37)%100+.5)/100:Math.Ceiling(on*hz-1e-8)*step;
                    double before=down-width,prior=up-back;
                    if(prior<down-1e-8||late!=0&&prior-step<down-1e-8)continue;
                    bool learned=ObservedReturn(ch,before,down,prior,up,step);
                    for(int i=0;i<4;i++){
                        double anchor=i==0?before:i==1?(before+down)*.5:down;
                        bool detected=i==3?learned:up-anchor>gate+SensoryTrace.TimeTolerance;
                        if(detected&&k<=0)early[i]++;
                        if(!detected&&k>0)lost[i]++;
                    }
                    n++;
                }
                Console.WriteLine("    Dönüş · gecikme {0}, dizi {1}, erken {2}, kaçan {3}",
                    late,n,string.Join("/",early),string.Join("/",lost));
                Check(n>70000&&early[3]+lost[3]<early[0]+lost[0]&&early[3]+lost[3]<=early[2]+lost[2]&&
                    (late!=0||early[3]==early[2]&&lost[3]==lost[2])&&
                    (late!=1||lost[3]<lost[2])&&(late!=2||early[3]<early[2]),
                    new[]{"Örnekler arasındaki bitişlerde yanlış ve kaçırılan dönüşler birlikte azalıyor",
                        "İlk sessiz kare gecikince gerçek dönüş kaybı azalıyor",
                        "İlk geri dönüş karesi gecikince erken pekişme azalıyor"}[late]);
            }
        }

        // Use different rates from the exact-boundary tests. Missing frames
        // are independent of the latent start and end of the stimulus.
        static void IrregularReleaseChecks(){
            var random=new Random(92771);
            int[] rates={7,13,23,37,59,113};
            int single=0,extra=0,missed=0,priorErrors=0,uncorrected=0;
            for(int run=0;run<12000;run++){
                var c=new SensoryCircuit();var s=new SensoryTrace();
                int ch=run%SensoryCircuit.Channels,hz=rates[random.Next(rates.Length)];
                double gate=ch==FaceCue?1.5:.65;
                double off=1.2+random.NextDouble()*.2,on=off+gate+(random.NextDouble()-.5)*.54;
                double t=0,before=0,down=0;int held=0;
                s.Sample(c,0,0,1);
                while(t<on){
                    double dt=(.4+1.2*random.NextDouble())/hz;
                    if(random.Next(9)==0)dt+=random.NextDouble()*.19;
                    t+=Math.Min(.39,dt);
                    bool present=t>=off-.6&&t<off;
                    if(present){before=t;held++;}
                    if(t>=off&&down==0)down=t;
                    s.Sample(c,t,present||t>=on?1<<ch:0,1);
                }
                s.Sample(c,t+.15,0,1);
                bool actual=ReturnLearned(c,ch),expected=on-off>gate;
                bool old=t-before>gate+SensoryTrace.TimeTolerance;
                if(held==0||down==t)throw new Exception("Bitiş ölçümü yok");
                if(held==1){
                    if(actual!=old)throw new Exception("Tek kare gecikmeden etkilendi");
                    single++;
                }
                if(actual&&!expected)extra++;
                if(!actual&&expected)missed++;
                if(old!=expected)priorErrors++;
                if((t-down>gate+SensoryTrace.TimeTolerance)!=expected)uncorrected++;
            }
            Console.WriteLine("    Değişken saat · tek kare {0}, önce {1}, ilk sessiz {2}, erken {3}, kaçan {4}",
                single,priorErrors,uncorrected,extra,missed);
            Check(single>0&&extra+missed<priorErrors&&extra+missed<uncorrected,
                "Bağımsız kare kayıplarında erken ve kaçırılan dönüşlerin toplamı iki karşılaştırmadan da düşük");
        }
    }
}
