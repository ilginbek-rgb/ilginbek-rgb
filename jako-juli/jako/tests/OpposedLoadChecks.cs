using System;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        // Exhaust every assignment of six squared loads to falling and
        // rising groups. This reference neither sorts nor uses a cutoff.
        static double OpposedMaximum(double[] x){
            double best=0;
            for(int mask=0;mask<64;mask++){
                double down=0,up=0;
                for(int i=0;i<6;i++)if((mask&(1<<i))!=0)down+=x[i]*x[i];else up+=1-x[i]*x[i];
                best=Math.Max(best,Math.Min(up,down));
            }
            return best;
        }

        static void OpposedBounds(){
            var x=new double[8];var y=new double[8];
            x[6]=double.NaN;y[7]=double.NaN;
            for(int n=0;n<729;n++){
                int k=n;
                for(int i=0;i<6;i++){x[i]=Math.Sqrt((k%3)*.5);y[i]=1-x[i];k/=3;}
                double top=OpposedMaximum(x);
                var s=OpposedLoad.Measure(x,y).Value;var reverse=OpposedLoad.Measure(y,x).Value;
                if(!NearToe(top,OpposedLoad.Capacity(x))||s.Offset>top+1e-10||
                   !NearToe(s.Down,reverse.Up)||!NearToe(s.Up,reverse.Down))
                    throw new Exception("Opposing change outside feasible range");
            }
            var tied=OpposedLoad.Measure(new[]{.5,.50001,0,0,0,0},new[]{0.0,0,.7,.2,0,0}).Value;
            if(tied.Falling.HasValue||tied.Rising!=2)throw new Exception("Invented leading drive");
            y[2]=double.NaN;
            Check(!OpposedLoad.Measure(x,y).HasValue&&!OpposedLoad.Measure(x,null).HasValue&&
                !OpposedLoad.Measure(x,new double[5]).HasValue,
                "729 başlangıçta altı gereksinimin 64 yön ayrımı üst sınırı doğruluyor. Keşif ve alıştırma süreleri hesaba katılmıyor");
        }

        // Full-history recalculation of both blends, with different
        // credit and delays between occurrences of a cue.
        static void OpposedBatch(){
            const int count=320;
            var random=new Random(61772);var h=new ReliefHistory();
            var cap=new double[count];var amount=new double[count];var weight=new double[count];
            var cue=new int[count];var past=new OpposedLoad.Prediction?[count];
            int tested=0;
            for(int n=0;n<count;n++){
                cue[n]=random.Next(3);weight[n]=.05+.95*random.NextDouble();
                var x=new double[6];var y=new double[6];
                for(int k=0;k<6;k++){x[k]=random.NextDouble();y[k]=random.NextDouble();}
                cap[n]=OpposedMaximum(x);
                var change=OpposedLoad.Measure(x,y).Value;
                amount[n]=change.Offset;
                h.Open(cue[n],3*n,3*n+1,x);
                var frozen=h.Balance.Pending;past[n]=frozen;
                if(frozen.HasValue&&frozen.Value.Comparable){
                    double total=0,sum=0,xx=0,xy=0,local=0,own=0,lxx=0,lxy=0;
                    double a=0,b=0,c=0,d=0,body=0,adaptive=0,scored=0;
                    double age=0,fastBody=0,fastSpecific=0;
                    for(int i=n-1;i>=0;i--){
                        double w=(Math.Pow(.97,age)-Math.Pow(.97,age+weight[i]))/.03;
                        double recent=(Math.Pow(.85,age)-Math.Pow(.85,age+weight[i]))/.15;
                        age+=weight[i];
                        total+=w;sum+=w*amount[i];xx+=w*cap[i]*cap[i];xy+=w*cap[i]*amount[i];
                        if(cue[n]==cue[i]){
                            local+=w;own+=w*amount[i];lxx+=w*cap[i]*cap[i];lxy+=w*cap[i]*amount[i];
                        }
                        if(!past[i].HasValue)continue;
                        var p=past[i].Value;
                        double z=p.Body-p.Mean;
                        a+=w*z*(amount[i]-p.Mean);b+=w*(z*z+.0001);
                        if(cue[n]!=cue[i])continue;
                        fastBody+=recent*Math.Pow(amount[i]-p.Baseline,2);
                        fastSpecific+=recent*Math.Pow(amount[i]-p.Specific,2);
                        double v=p.Specific-p.Baseline;
                        c+=w*v*(amount[i]-p.Baseline);d+=w*(v*v+.0001);
                        body+=w*Math.Pow(amount[i]-p.Baseline,2);
                        adaptive+=w*Math.Pow(amount[i]-p.Adaptive,2);
                        scored+=w;
                    }
                    double scale=Life.Unit(a/b),share=Life.Unit(c/d);
                    if(fastSpecific>fastBody)share*=fastBody/fastSpecific;
                    double baseLine=(1-scale)*Math.Min(sum/total,cap[n])+scale*cap[n]*xy/xx;
                    double specific=(1-scale)*Math.Min(own/local,cap[n])+scale*cap[n]*lxy/lxx;
                    var f=frozen.Value;
                    if(!NearToe(f.Scale,scale)||!NearToe(f.Share,share)||!NearToe(f.Specific,specific)||
                        !NearToe(f.Baseline,baseLine)||!NearToe(f.Adaptive,(1-share)*baseLine+share*specific)||
                        !NearToe(f.BodyError,Math.Sqrt(body/scored))||!NearToe(f.AdaptiveError,Math.Sqrt(adaptive/scored))||
                        f.Adaptive<0||f.Adaptive>cap[n]+1e-10)throw new Exception("Opposing history mismatch");
                    tested++;
                }
                h.Observe(3*n+2,change.Down-change.Up,weight[n],change);
                var latest=h.Balance.Latest.Value;
                if(!NearToe(latest.Limit,cap[n])||!latest.Before.Equals(frozen)||h.Balance.Pending.HasValue)
                    throw new Exception("Opposing forecast changed at settlement");
            }
            Check(tested>110,"İki zaman ölçeğindeki ağırlıklar ve duyuma özgü hatalar, 320 sonucun ayrı hesaplanan geçmişiyle uyuşuyor");
        }

        enum OpposedMode { Capacity,Constant,Cue,Independent,Reversal,Swap }
        static void OpposedSeries(OpposedMode mode){
            double[] sums=new double[8];int wins=0,tests=0;
            double early=0,late=0;
            for(int run=0;run<32;run++){
                var h=new ReliefHistory();var rng=new Random(35702+run*101);
                double extra=0;
                for(int n=0;n<256;n++){
                    bool first=rng.Next(2)==0;
                    double u=rng.NextDouble(),v=rng.NextDouble();
                    bool confound=mode==OpposedMode.Capacity||mode==OpposedMode.Constant||mode==OpposedMode.Swap;
                    bool low=first^(mode==OpposedMode.Swap&&n>=128);
                    double high=confound?(low ? .5:.85)+.1*u:.5+.45*u;
                    double ratio=confound ? .35:mode==OpposedMode.Independent ? .15+.4*v:
                        (first^(mode==OpposedMode.Reversal&&n>=128)) ? .15:.55;
                    double offset=mode==OpposedMode.Constant ? .6:3*high*ratio;
                    // Every observation has total squared load three
                    // before and after. Rotate which drives fall at 129.
                    var x=new double[6];var y=new double[6];
                    for(int i=0;i<6;i++){
                        bool fall=(i<3)==(n<128);
                        x[i]=Math.Sqrt(fall?high:1-high);
                        y[i]=Math.Sqrt(fall?high-offset/3:1-high+offset/3);
                    }
                    h.Open(first?SoundCue:FaceCue,3*n,3*n+1,x);
                    if(n>=128){
                        var t=h.Balance.Pending.Value;
                        double[] estimates={t.Mean,t.CueMean,t.Body,t.Cue,t.Baseline,t.Adaptive};
                        for(int i=0;i<6;i++)sums[i]+=Math.Pow(estimates[i]-offset,2);
                        sums[6]+=t.Scale;sums[7]+=t.Share;tests++;
                        double gap=Math.Pow(t.Adaptive-offset,2)-Math.Pow(t.Baseline-offset,2);
                        extra+=gap;
                        if(n<136)early+=gap/256;
                        if(n>=192)late+=gap/2048;
                    }
                    var diff=OpposedLoad.Measure(x,y).Value;
                    if(!NearToe(diff.Down,diff.Up)||!NearToe(diff.Offset,offset))
                        throw new Exception("Net load changed");
                    h.Observe(3*n+2,0,1,diff);
                }
                if(extra< -1e-10)wins++;
            }
            Console.Write("    Opposed {0} lower {1}",mode,wins);
            for(int i=0;i<8;i++){sums[i]/=tests;Console.Write(" {0:F8}",sums[i]);}
            Console.WriteLine(" first8 {0:F8} last64 {1:F8}",early,late);
            bool ok=mode==OpposedMode.Capacity?sums[1]<sums[0]&&sums[2]<1e-12&&sums[5]<1e-6:
                mode==OpposedMode.Constant?sums[2]>.01&&sums[5]<1e-12:
                mode==OpposedMode.Cue?wins==32&&sums[5]<.02*sums[4]:
                mode==OpposedMode.Independent?sums[5]>sums[4]:
                mode==OpposedMode.Reversal?early>0&&late<0:
                sums[2]<1e-12&&sums[5]<1e-5;
            Check(tests==4096&&ok,"Karşıt değişimler · "+mode+" · net yükü aynı kalan 4.096 yeni sonuçta ilk tahmin puanlandı");
        }

        static void OpposedBreaks(){
            var h=new ReliefHistory();var b=h.Balance;
            var x=new[]{.5,.75,.3,.2,.1,.4};var y=(double[])x.Clone();
            y[0]=x[1];y[1]=x[0];
            var shift=OpposedLoad.Measure(x,y);
            for(int i=0;i<32;i++){
                h.Open(SoundCue,3*i,3*i+1,x);
                h.Observe(3*i+2,0,1,shift);
            }
            if(!b.Latest.Value.Before.Value.Comparable||!NearToe(b.Latest.Value.Change.Offset,.3125))
                throw new Exception("Missing opposed measurement");
            h.Open(SoundCue,94.9,95.3,x);
            if(b.Pending.HasValue)throw new Exception("Overlap");
            h.Observe(96,0,1,shift);
            if(b.Latest.HasValue)throw new Exception("Scored overlapping cue");
            for(int i=0;i<6;i++){
                double at=97+i*4;
                h.Open(SoundCue,at,at+1,x);
                if(!b.Pending.HasValue)throw new Exception("Lost supported cue");
                switch(i){
                    case 0:h.Observe(at+2,0,1);break;
                    case 1:h.Observe(at+2,.2,1,shift);break;
                    case 2:h.Observe(at+2,0,1,new OpposedLoad.Shift{Up=4,Down=4});break;
                    case 3:h.Observe(at+2,0,0,shift);break;
                    case 4:h.Observe(at+1,0,1,shift);break;
                    default:h.Interrupt();break;
                }
                if(b.Latest.HasValue||b.Pending.HasValue)throw new Exception("Stale opposed reading");
            }
            h.Open(SoundCue,121,122,new double[6]);
            h.Observe(123,0,1,new OpposedLoad.Shift());
            if(b.Latest.Value.Before.HasValue||b.Latest.Value.Limit!=0)throw new Exception("Zero capacity");
            h.Clear();h.Open(SoundCue,124,125,x);
            Check(!b.Pending.HasValue&&!b.Latest.HasValue,"Eksik, tutarsız veya çakışan ölçüm karşıt değişim öğretmiyor. Oturum izi temizleniyor");
        }

        static string OpposedReplay(int hz,int copies,bool enabled,out double sum,bool reverse=false){
            var b=Fresh();var c=new SensoryCircuit();var trace=new SensoryTrace();
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            sum=0;
            int episodes=reverse?144:64;
            for(int n=0;n<episodes;n++){
                double at=3*n;int cue=n%2==0?SoundCue:FaceCue;
                b.Fatigue=.8;b.Stress=.2;
                var start=new[]{b.Hunger,b.Thirst,b.Fatigue,b.SleepNeed,b.Social,b.Stress};
                for(int i=0;i<=3*hz;i++){
                    double now=at+i/(double)hz;
                    for(int j=0;j<copies;j++)trace.Sample(c,now,i==hz?1<<cue:0,1);
                    if(i==2*hz){trace.Prepare(now,.7);trace.Selected(2,now,b,start);}
                }
                bool swap=(cue==SoundCue)^(reverse&&n>=64);
                if(swap){b.Fatigue=.2;b.Stress=.8;}
                var end=new[]{b.Hunger,b.Thirst,b.Fatigue,b.SleepNeed,b.Social,b.Stress};
                var shift=enabled?OpposedLoad.Measure(start,end):null;
                var frozen=trace.Relief.Balance.Pending;
                for(int j=0;j<copies;j++)trace.Outcome(c,2,at+3,.03,1,0,b,shift);
                var latest=trace.Relief.Balance.Latest;
                if(latest.HasValue!=enabled)throw new Exception("Missing balance channel");
                if(!enabled)continue;
                var r=latest.Value;
                if(!r.Before.Equals(frozen)||!NearToe(r.Change.Offset,swap ? .6:0))
                    throw new Exception("Duplicate credit or lost cancellation");
                if(n<48)continue;
                string line=CareReading.OpposedLine(latest,at+3);
                if(swap?(!line.Contains("en çok yorgunluk")||!line.Contains("en çok stres ve tüy duyusu")):
                    line.Contains("en çok"))throw new Exception("Wrong drive description");
                if(!r.Before.Value.Comparable||!line.Contains("Dengelenen kısım")||
                    CareReading.OpposedLine(latest,at+3)!=line||CareReading.OpposedLine(latest,at+2)!=""||
                    CareReading.OpposedLine(latest,at+9)!="")throw new Exception("Opposed panel clock");
                if(!line.Contains("kısa geçmişin ağırlığı"))throw new Exception("Missing history weight");
                var p=r.Before.Value;
                sum+=reverse?Math.Abs(p.Revised-p.Adaptive):p.Revised;
            }
            if(!c.Valid()||c.Affect.Episodes!=episodes||b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=action||
                b.Target!=goal||c.Affect.Tone!=0||c.Affect.Activation!=0)
                throw new Exception("Opposed observer changed state");
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(SensoryCircuit)).Serialize(output,c);
                return output.ToString();
            }
        }

        static void OpposedLoadChecks(){
            OpposedBounds();OpposedBatch();OpposedBreaks();
            OpposedReadiness();OpposedPartition();OpposedCreditStudy();
            OffsetSwitchChecks();
            OffsetOrderChecks();
            foreach(OpposedMode mode in Enum.GetValues(typeof(OpposedMode)))OpposedSeries(mode);
            double off,a,b;
            var baseline=OpposedReplay(4,1,false,out off);
            var slow=OpposedReplay(4,1,true,out a);var repeated=OpposedReplay(40,4,true,out b);
            Check(a>0&&NearToe(a,b)&&baseline==slow&&slow==repeated,
                "4 ve 40 Hz ile yinelenen bildirimlerde karşıt değişim beklentisi aynı. Kayıtlı devre ve kararlar değişmedi");
            baseline=OpposedReplay(4,1,false,out off,true);
            slow=OpposedReplay(4,1,true,out a,true);repeated=OpposedReplay(40,4,true,out b,true);
            Check(a>.1&&NearToe(a,b)&&baseline==slow&&slow==repeated,
                "İlişki tersine dönünce kısa geçmiş tahmini değiştiriyor. Fazladan kare veya sonuç bildirimi etkiyi büyütmüyor");
        }
    }
}
