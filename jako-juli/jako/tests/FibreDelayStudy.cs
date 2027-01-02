using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Delays=Tunek.HeatWaterBalance.ShearTrace.FibreDelays;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        struct FibreReading {
            internal HeatWaterBalance.SignalTotals Totals;
            internal double Input,Emitted,Arrived,Release,Relay,Peak;
            internal int Early,Sign;
        }
        // A fresh pair at each contact. Only the detached geometry
        // supplies a direction against which to check the neural order.
        static FibreReading FibreRecord(Impact contact,double start,double centre,Delays delays,
            double gain,HeatWaterBalance.FootBalance quiet=null){
            const double pitch=.00135,d=.000125/pitch;
            var a=SiteRecord(contact,start,centre-d,pitch,null,.5,gain,delays);
            var b=SiteRecord(contact,start,centre+d,pitch,null,.5,gain,delays);
            var order=new Shear.RelayOrder(a,b,.003);
            var r=new FibreReading();
            order.Advance((int)Math.Ceiling(start+1000*contact.Normal.Duration)-1);
            r.Early=OrderSign(order.Contrast);
            order.Advance(250);
            r.Emitted=order.Emitted;r.Arrived=order.Arrived;r.Release=order.Released;
            r.Relay=order.Contrast;r.Sign=OrderSign(r.Relay);
            if(quiet==null)return r;
            // Independent peak reserve from all draw intervals. Only
            // ticks strictly between the two endpoints can pay for an
            // earlier draw before the last one. The other foot is idle.
            var costs=new double[250];var times=new int[250];int n=0;
            const double refill=1.125*ReserveUnit;
            double peak=0;
            for(int t=1;t<=250;t++){
                var tick=a.Read(t,true);tick.Include(a.Read(t,false));
                tick.Include(b.Read(t,true));tick.Include(b.Read(t,false));
                r.Totals.Add(tick);
                double draw=(tick.Emitted+tick.Arrivals+tick.Sum+.5*tick.RelayPulses)*ReserveUnit;
                if(draw==0)continue;
                times[n]=t;costs[n++]=draw;
                double sum=0;
                for(int i=n-1;i>=0;i--){
                    sum+=costs[i];
                    peak=Math.Max(peak,sum-Math.Max(0,t-times[i]-1)*refill);
                }
            }
            if(r.Totals.Arrivals!=r.Totals.Emissions)throw new Exception("Unfinished conduction window");
            HeatWaterBalance.FootBalance bill;
            r.Input=PairCost(a,b,quiet,out bill);
            r.Peak=bill.LeftMinimumJ;
            if(!NearToe(peak,r.Peak))throw new Exception("Peak inventory disagrees with interval calculation");
            return r;
        }

        sealed class FibreCounts {
            internal int Total,Positive,Negative,Before,BeforeOpposite,Axon,Release,Relay,Flipped,CostChanged;
            internal int SameCostFlip;
            internal double Input,Peak;
            internal int More,Less,SameCost;
            internal void Score(FibreReading sample,FibreReading reference,bool shifted){
                var x=sample.Totals;var y=reference.Totals;
                if(sample.Emitted!=reference.Emitted||x.Emissions!=y.Emissions||
                    x.Arrivals!=y.Arrivals||!NearToe(x.ReleaseWeight,y.ReleaseWeight))
                    throw new Exception("Conduction altered the input or total release");
                // In a complete window with identical release intervals,
                // only the number of relay pulses can change total cost.
                double extra=(x.Relays-y.Relays)*.5*ReserveUnit/.75;
                if(!NearToe(sample.Input-reference.Input,extra))throw new Exception("Unbalanced delay cost");
                if(shifted&&(!NearToe(sample.Arrived,reference.Arrived)||
                    !NearToe(sample.Release,reference.Release)||!NearToe(sample.Relay,reference.Relay)||extra!=0))
                    throw new Exception("Common time shift changed the completed signal");
                Total++;Input+=sample.Input;Peak+=sample.Peak;
                if(!NearToe(sample.Peak,reference.Peak)){
                    if(sample.Peak>reference.Peak)More++;else Less++;
                    if(extra==0)SameCost++;
                }
                if(sample.Early>0)Before++;if(sample.Early<0)BeforeOpposite++;
                if(sample.Sign>0)Positive++;if(sample.Sign<0)Negative++;
                if(OrderSign(sample.Arrived)!=OrderSign(reference.Arrived))Axon++;
                if(OrderSign(sample.Release)!=OrderSign(reference.Release))Release++;
                if(sample.Sign!=reference.Sign)Relay++;
                if(sample.Sign*reference.Sign<0){
                    Flipped++;
                    if(extra==0)SameCostFlip++;
                }
                if(extra!=0)CostChanged++;
            }
            internal void Show(Delays layout,bool roll){
                Console.WriteLine("    Fibre {0}{1}{2} roll {3} N {4} early {5}/{6} final {7}/{8} changes {9}/{10}/{11} flip {12} cost {13} mJ {14:F8} peak {15:F8} up {16} down {17} same {18} equal-cost flips {19}",
                    layout.Low,layout.Middle,layout.High,roll,Total,Before,BeforeOpposite,Positive,Negative,
                    Axon,Release,Relay,Flipped,CostChanged,1000*Input/Total,1000*Peak/Total,More,Less,SameCost,SameCostFlip);
            }
        }

        sealed class FibreApproach {
            internal int Total,Speed,Clock,Either,Joint,Hidden;
            internal void Compare(int expected,int actual,int speed,int clock){
                Total++;
                if(actual==expected){
                    if(speed!=expected||clock!=expected)Hidden++;
                }else if(speed!=expected&&clock!=expected)Either++;
                else if(speed!=expected)Speed++;
                else if(clock!=expected)Clock++;
                else Joint++;
            }
            internal void Show(Delays d){
                Console.WriteLine("    Fibre entry {0}{1}{2} N {3} speed {4} clock {5} either {6} joint {7} hidden {8}",
                    d.Low,d.Middle,d.High,Total,Speed,Clock,Either,Joint,Hidden);
            }
        }

        static void FibreTransfer(){
            var cases=new[]{new Delays(3,3,3),new Delays(4,4,4),new Delays(2,3,4),new Delays(4,3,2),
                new Delays(2,4,3),new Delays(3,2,4),new Delays(3,4,2),new Delays(4,2,3)};
            var slide=new FibreCounts[cases.Length];var roll=new FibreCounts[cases.Length];
            var approach=new FibreApproach[cases.Length];
            for(int j=0;j<cases.Length;j++){
                slide[j]=new FibreCounts();roll[j]=new FibreCounts();approach[j]=new FibreApproach();
            }
            var idle=new Shear(true,24);
            for(int t=0;t<250;t++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            for(int run=0;run<16;run++){
                // Retain the earlier gain and geometry. No retraining
                // after changing the axons, no information about slip.
                var history=new Shear.RelayGain();
                GainHistory(8264+run,history,true);
                double g=history.Value;
                var rng=new Random(1952+run);
                for(int i=0;i<64;i++){
                    double speed=170+160*rng.NextDouble(),gap=speed*(.004+.003*rng.NextDouble());
                    var first=SwitchedEntry(gap,speed,0,0,.003);
                    var last=SwitchedEntry(gap,speed,0,i%2==0?-400:400,.003);
                    double t0=32+first[0],t1=32+last[0],phase=rng.NextDouble();
                    double bounce=.25+.75*rng.NextDouble(),friction=.2+.4*rng.NextDouble();
                    var forecast=new Impact(first[1]*.001,-.15,1,bounce,.01025,.13,-.05,friction,.25,2);
                    var contact=new Impact(last[1]*.001,-.15,1,bounce,.01025,.13,-.05,friction,.25,2);
                    var still=new Impact(last[1]*.001,-.15,1,bounce,.01025,.13,-.05,friction,.25,2,2,.13);
                    if(contact.SlipAt(.03)<=0||still.SlipAt(.03)!=0)throw new Exception("Invalid motion reference");
                    FibreReading reference=new FibreReading(),control=new FibreReading();
                    for(int j=0;j<cases.Length;j++){
                        var d=cases[j];
                        var a=FibreRecord(contact,t1,phase,d,g,quiet);
                        var b=FibreRecord(still,t1,phase,d,g,quiet);
                        if(j==0){reference=a;control=b;}
                        slide[j].Score(a,reference,j==1);roll[j].Score(b,control,j==1);
                        if(j==0||j==2||j==3)
                            approach[j].Compare(FibreRecord(forecast,t0,phase,d,g).Sign,a.Sign,
                                FibreRecord(contact,t0,phase,d,g).Sign,FibreRecord(forecast,t1,phase,d,g).Sign);
                    }
                }
            }
            for(int j=0;j<cases.Length;j++){
                slide[j].Show(cases[j],false);roll[j].Show(cases[j],true);
                if(approach[j].Total>0)approach[j].Show(cases[j]);
                if(slide[j].Total!=1024||roll[j].Total!=1024)throw new Exception("Missing contacts");
            }
            Check(slide[0].Positive==476&&slide[0].Negative==231&&slide[1].Relay==0&&roll[1].Relay==0&&
                slide[0].Before==249&&slide[1].Before==184&&slide[1].CostChanged==0&&
                slide[1].Less==888&&slide[1].More==35&&slide[1].SameCost==923,
                "Ortak bir milisaniye gecikme son sırayı ve toplam gideri korurken ayrılma öncesi sinyali ve gerekli rezervi değiştiriyor");
            Check(slide[2].Axon==0&&slide[2].Release==1&&slide[2].Relay==178&&slide[2].Flipped==47&&
                slide[3].Relay==126&&slide[3].Flipped==62&&slide[7].Flipped==71&&
                slide[2].SameCostFlip>0&&slide[3].SameCostFlip>0,
                "Ortalama iletim süresi aynı kalsa bile sinir uçları arasındaki gecikme farkı aktarım sırasını tersine çevirebiliyor");
            Check(roll[0].Positive+roll[0].Negative==249&&roll[5].Positive+roll[5].Negative==277&&
                roll[6].Positive+roll[6].Negative==193&&roll[2].Flipped==24,
                "Kaymasız yuvarlanmada farklı gecikme dağılımları her iki yönde de yanıltıcı sinyal üretiyor");
            var p=approach[0];var q=approach[2];var r=approach[3];
            Check(p.Total==1024&&q.Total==1024&&r.Total==1024&&p.Speed==7&&p.Clock==8&&
                q.Speed==4&&q.Clock==11&&q.Either==5&&q.Joint==2&&q.Hidden==3&&
                r.Speed==5&&r.Clock==7&&r.Either==3&&r.Joint==2&&r.Hidden==4,
                "Hareketli dalda tahmin sonrası hız ve temas saatinin ayrı etkileri aynı yüklerde iletim dağılımına bağlı");
        }

        static void FibreDelayChecks(){
            FibreQueues();FibreReference();FibreReserve();FibreTransfer();
        }
    }
}
