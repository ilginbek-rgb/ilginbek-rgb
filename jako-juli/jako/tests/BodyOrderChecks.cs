using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Compute the probability directly from the ordered list instead
        // of using the online recurrence. Include unchanged observations.
        static void CheckOrderRow(List<int> observed,BodyDirections.Distribution row){
            double same=.5,opposite=.5,total=1.5;
            for(int i=0;i<observed.Count;i++){
                double w=Math.Pow(.95,observed.Count-1-i);
                if(observed[i]>0)same+=w;
                if(observed[i]<0)opposite+=w;
                total+=w;
            }
            if(!NearToe(row.Same,same/total)||!NearToe(row.Opposite,opposite/total)||
                !NearToe(row.Still,(total-same-opposite)/total))throw new Exception("History weight");
        }

        static void OrderClockChecks(){
            var order=new BodyOrder();
            var a=new double[7];var b=new double[7];
            a[2]=a[5]=.5;b[2]=.25;
            var rows=Enumerable.Range(0,5).Select(i=>new List<int>()).ToArray();
            int last=0;
            var rng=new Random(94612);
            for(int t=0;t<200;t++){
                int next=rng.Next(3)-1,channel=rng.Next(2);
                b[5]=.5-.25*next;
                var f=order.Freeze(channel,2*t);
                if(t==0&&f!=null)throw new Exception("Invented predecessor");
                if(t>0){
                    CheckOrderRow(rows[channel],f.Cue[12]);
                    CheckOrderRow(rows[3+last],f.History[12]);
                }
                order.Observe(channel,2*t,2*t+1,f,a,b);
                if(t>0){
                    CheckOrderRow(rows[channel],f.Cue[12]);
                    CheckOrderRow(rows[3+last],f.History[12]);
                    rows[channel].Add(next);rows[3+last].Add(next);
                }
                if(order.Freeze(channel,2*t+.95)!=null||order.Freeze(channel,2*t+1)!=null)
                    throw new Exception("Outcome during confirmation leaked into forecast");
                last=next;
            }
            var old=order.Freeze(0,400);
            order.Observe(0,400,401,old,null,b);
            if(order.Freeze(0,402)!=null)throw new Exception("Missing state joined two episodes");
            order.Observe(0,402,403,null,a,b);
            CheckOrderRow(rows[0],order.Freeze(0,404).Cue[12]);
            order.Interrupt();
            Check(order.Freeze(0,405)==null,
                "Sıra belleği işaretleri ve değişmeyen ölçümleri ayrı sayıyor, eksik örneği ve geç doğrulamayı atlıyor");
        }

        sealed class OrderResult {
            internal int All,Old,OldHits,Shown,Hits,Early;
            internal double Cue,History;
        }

        // Training alternates perfectly. Test blocks use the same amounts
        // of each cue in a different order. Score before observing each body.
        static string OrderReplay(int layout,int seed,int hz,int copies,OrderResult result){
            var c=new SensoryCircuit();var trace=new SensoryTrace();var b=Fresh();
            int initial=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
            var rng=new Random(seed);
            var shuffled=Enumerable.Range(0,160).Select(i=>2*(i%2)-1).OrderBy(i=>rng.Next()).ToArray();
            var other=Enumerable.Range(0,160).Select(i=>2*(i%2)-1).OrderBy(i=>rng.Next()).ToArray();
            for(int n=0;n<320;n++){
                int alternating=2*(n%2)-1;
                int label=n<160||layout==0?alternating:shuffled[n-160];
                int sign=n<160||layout==0||layout==2?alternating:layout==1?label:layout==3?-label:other[n-160];
                int cue=label==1?SoundCue:FaceCue;
                b.Stress=b.Fatigue=Math.Sqrt(.5);
                double start=3*n;
                for(int i=0;i<=3*hz;i++){
                    double now=start+i/(double)hz;
                    for(int j=0;j<copies;j++)trace.Sample(c,now,i==hz?1<<cue:0,1);
                    if(i!=2*hz)continue;
                    var p=trace.BodyExpectation(now);
                    if(n>=160){
                        var pair=p.Coupling;var freq=pair.Frequency;var next=p.Order;
                        if(next==null||(next.Comparable&(1<<12))==0)throw new Exception("Missing transition");
                        result.Cue+=next.Cue[12].Loss(sign);result.History+=next.History[12].Loss(sign);
                        result.All++;
                        var guess=freq.Majority(12);
                        bool prior=pair.First==2&&pair.Second==5&&guess.HasValue&&freq.Initial!=null&&
                            (freq.BeyondStart&(1<<12))!=0;
                        if(prior){
                            result.Old++;if(guess.Value==sign)result.OldHits++;
                        }
                        var text=CareReading.BodyCouplingLine(p);
                        bool shown=text.Contains("Yakın geçmişte");
                        if(shown!=(prior&&next.Confirms(12,guess.Value)))throw new Exception("Panel mismatch");
                        if(shown){
                            result.Shown++;if(guess.Value==sign)result.Hits++;
                            if(n<180)result.Early++;
                        }
                    }
                    trace.Prepare(now,.7);trace.Selected(2,now,b);
                }
                int first=2*rng.Next(2)-1;
                b.Stress=Math.Sqrt(.5-.18*first);b.Fatigue=Math.Sqrt(.5-.18*first*sign);
                for(int j=0;j<copies;j++)trace.Outcome(c,2,start+3,0,1,0,b);
            }
            if(!c.Valid()||c.Affect.Episodes!=320||c.Affect.Tone!=0||c.Affect.Activation!=0||
                b.Seed!=initial||b.Mind.Intention!=decision||b.Action!=action||b.Target!=goal||c.Consequences.Any(x=>x!=0))
                throw new Exception("Order comparison changed existing state");
            string xml=BodyXml(c.Affect.Body);
            trace.Clear();
            trace.Sample(c,961,0,1);trace.Sample(c,961.2,1<<SoundCue,1);trace.Sample(c,961.4,0,1);
            if(trace.BodyExpectation(961.4).Order!=null||BodyXml(c.Affect.Body)!=xml)
                throw new Exception("Session history crossed a break");
            return xml;
        }

        static void BodyOrderChecks(){
            OrderClockChecks();
            var slow=new OrderResult();var fast=new OrderResult();
            if(OrderReplay(1,159146,4,1,slow)!=OrderReplay(1,159146,40,4,fast)||
                slow.Hits!=fast.Hits||slow.Shown!=fast.Shown||slow.Cue!=fast.Cue||slow.History!=fast.History)
                throw new Exception("Display rate or repeated sample changed the result");
            Check(true,"4 ve 40 Hz ölçümde ve dört tekrarda sıra karşılaştırması ve kayıtlı beden belleği aynı");
            for(int layout=0;layout<5;layout++){
                var r=new OrderResult();
                for(int run=0;run<16;run++)OrderReplay(layout,159500+run,4,1,r);
                Console.WriteLine("    Order {0} · n {1} cue {2:F7} previous {3:F7} before {4}/{5} after {6}/{7} first20 {8}",
                    layout,r.All,r.Cue/r.All,r.History/r.All,r.OldHits,r.Old,r.Hits,r.Shown,r.Early);
                if(r.All!=2560||r.Shown>r.Old)throw new Exception("Sample count");
                switch(layout){
                    case 0:
                        Check(NearToe(r.Cue,r.History)&&r.Old==r.All&&r.Shown==0,
                            "Kusursuz sırayla açıklanabilen değişim duyuma özgü sayılmıyor");
                        break;
                    case 1:
                        Check(r.Cue<r.History&&r.Shown>.9*r.All&&r.Hits==r.Shown&&r.Early<320,
                            "Duyumla bağ korunup sıra karışınca karşılaştırma zamanla ayrım yapıyor");
                        break;
                    case 2:
                        Check(r.Old>0&&r.History<r.Cue&&r.Shown==0,
                            "Duyumlar karışıp bedensel değişim sırayı izleyince sıklık iddiası geri çekiliyor");
                        break;
                    case 3:
                        Check(r.OldHits<r.Old&&r.Cue<r.History&&r.Early==0&&r.Shown>r.All/2&&r.Hits==r.Shown,
                            "Bağ tersine dönünce ilk 20 gözlemde ek sıklık iddiası yok, yeni yönde destek oluşabiliyor");
                        break;
                    default:
                        Check(r.Shown<r.Old/10&&r.Shown<r.All/100,
                            "İki bağımsız karıştırmada yanlış sıklık çıkarımları azalıyor");
                        break;
                }
            }
        }
    }
}
