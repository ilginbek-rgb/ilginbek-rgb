using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void RecontactLimits(){
            var fixedA=new Shear(true,24,true);var fixedB=new Shear(true,24,true);
            var activeA=new Shear(true,24,FootTransmission.ActivityRecovery);
            var activeB=new Shear(true,24,FootTransmission.ActivityRecovery);
            int refused=0;
            foreach(int x in new[]{-1,3,7})
                try{new Shear(true,24,(FootTransmission)x);}catch(ArgumentOutOfRangeException){refused++;}
            foreach(int x in new[]{-1,1,250})
                try{new Shear.RelayOrder(activeA,activeB,.003,x);}catch(ArgumentOutOfRangeException){refused++;}
            foreach(int x in new[]{0,1})
                try{activeA.ArrivalMask(x,true);}catch(ArgumentOutOfRangeException){refused++;}
            var gain=new Shear.RelayGain();
            for(int i=1;i<=250;i++){
                double x=Math.Sin(.2*i);
                activeA.Observe(x);activeB.Observe(-x);
                fixedA.Observe(x);fixedB.Observe(-x);
            }
            var empty=new Shear.RelayOrder(activeA,activeB,.003,250);
            empty.Advance(250);
            if(empty.Contrast!=0||empty.Through!=250||gain.Observe(1,activeA,fixedB)||
                !gain.Observe(1,activeA,activeB)||gain.Observe(2,fixedA,fixedB)||!gain.Observe(2,activeA,activeB))
                throw new Exception("Mixed recovery comparisons");
            // Emission at the first tick of the first window. Its arrival
            // belongs to the second readout, even with no later stimulus.
            var a=new Shear(true,24,FootTransmission.ActivityRecovery);
            var b=new Shear(true,24,FootTransmission.ActivityRecovery);
            a.Observe(.6);b.Observe(0);
            var order=new Shear.RelayOrder(a,b,.003,1);
            for(int i=2;i<=5;i++){a.Observe(0);b.Observe(i==2?.6:0);}
            order.Advance(5);
            Check(refused==8&&order.Emitted==0&&NearToe(order.Arrived,-9*Math.Exp(-1.0/3))&&
                NearToe(order.Arrived,order.Released),
                "İlk aralıktan yola çıkan sinyal ikinci aralıkta ulaşıyor. Ayrı toparlanma varsayımları aynı kazancı eğitmiyor");
        }

        // Two imposed pressure histories on a moving support. Align
        // material phases deliberately. No attempt to prescribe a
        // continuous flight between the two mechanical samples.
        sealed class RecontactLoad {
            readonly Shear.Bands a,b;
            internal readonly double Start,End;
            internal RecontactLoad(double speed,double start,double centre,double bounce,double friction,bool roll)
                :this(new Impact(speed*.001,-.15,1,bounce,.01025,.13,-.05,friction,.25,2,roll?2:0,roll?.13:0),
                    start,centre,roll){}
            internal RecontactLoad(Impact m,double start,double centre,bool? roll=null,
                int samples=Shear.Bands.DefaultSamples,Impact.DrivenSlip driven=null){
                const double pitch=.00135,offset=.000125/pitch;
                if(roll.HasValue&&roll.Value!=(m.SlipAt(.03)==0))throw new Exception("Wrong material motion");
                Start=start;End=start+m.Normal.Duration*1000;
                double x=centre-offset,y=centre+offset;
                a=new Shear.Bands(m,40,pitch,.00025,x-Math.Floor(x),.6,samples,driven);
                b=new Shear.Bands(m,40,pitch,.00025,y-Math.Floor(y),.6,samples,driven);
            }
            internal void Advance(Shear low,Shear high,double ms){
                low.ObserveBands(a,ms*.001);high.ObserveBands(b,ms*.001);
            }
        }

        struct RecontactReading {
            internal int Sign;
            internal Shear Low,High;
            internal HeatWaterBalance.SignalTotals Totals;
            internal double Input,Peak;
            internal bool SameArrival(RecontactReading other,int t,bool positive){
                return Low.ArrivalMask(t,positive)==other.Low.ArrivalMask(t,positive)&&
                    High.ArrivalMask(t,positive)==other.High.ArrivalMask(t,positive);
            }
        }
        static RecontactReading RecontactRecord(RecontactLoad first,RecontactLoad second,int pause,
            double secondAt,double gain,bool active,HeatWaterBalance.FootBalance quiet=null){
            var mode=active?FootTransmission.ActivityRecovery:FootTransmission.FixedRecovery;
            var delays=new Shear.FibreDelays(2,3,4);
            var a=new Shear(true,24,mode,.5,gain,delays);
            var b=new Shear(true,24,mode,.5,gain,delays);
            int cut=32+pause;
            if(first!=null&&32+first.End>cut||secondAt<0)throw new Exception("Overlapping samples");
            for(int t=0;t<250;t++){
                var load=t<cut?first:second;
                if(load==null){a.Observe(0);b.Observe(0);}
                else load.Advance(a,b,t<cut?t-32-first.Start:t-cut-secondAt);
            }
            // One common boundary, independent of actual entry time.
            // Carry tissue, voltage, refractory time, queues and reserves
            // through it. Only ordered pairs start at the boundary.
            var signal=new Shear.RelayOrder(a,b,.003,cut);
            signal.Advance(250);
            var r=new RecontactReading{Sign=OrderSign(signal.Contrast),Low=a,High=b};
            if(quiet==null)return r;
            HeatWaterBalance.FootBalance bill;
            r.Input=PairCost(a,b,quiet,out bill);
            r.Totals=bill.Signals;r.Peak=bill.LeftMinimumJ;
            if(r.Totals.Arrivals!=r.Totals.Emissions)throw new Exception("Delayed event outside account");
            return r;
        }

        // Reconstruct the relay independently. In the shortened replay
        // keep the release amounts from the continuous history, but omit
        // prior conductance, relay voltage and refractory time. This is
        // an accounting control and never another charge to the foot.
        static int[] ReleaseReplay(Shear site,int begin,double gain){
            var result=new int[250];
            for(int k=0;k<2;k++){
                var input=new double[250];
                for(int t=begin;t<250;t++){
                    double release=site.Read(t+1,k==0).Sum;
                    if(release==0)continue;
                    for(int i=t;i<250;i++)input[i]+=release*Math.Exp((t-i)/12.0);
                }
                var pulses=PopulationPulses(input,gain);
                for(int t=begin;t<250;t++){
                    if(begin==0&&pulses[t]!=(site.Read(t+1,k==0).RelayPulses>0))
                        throw new Exception("Relay reconstruction disagrees");
                    if(pulses[t])result[t]+=k==0?1:-1;
                }
            }
            return result;
        }
        static int ReplaySign(RecontactReading r,int begin,int cut,double gain){
            var a=ReleaseReplay(r.Low,begin,gain);var b=ReleaseReplay(r.High,begin,gain);
            double score=0;
            for(int t=cut;t<250;t++)if(a[t]!=0||b[t]!=0)
                for(int i=cut;i<t;i++)score+=(b[i]*a[t]-a[i]*b[t])*Math.Exp((i-t)/3.0);
            return OrderSign(score);
        }

        sealed class RecontactCounts {
            internal int N,FixedPlus,FixedMinus,Plus,Minus,Change,Flip,FirstOnly,Carried,Isolated;
            internal int More,Less,Same,CostDown,PeakUp,PeakDown;
            internal int Identical,Downstream,QuietChanges;
            internal int Lost,Gained,Reversed,ReleaseOnly,Masked;
            internal double Delta,Input,Released;
            internal void Add(RecontactReading a,RecontactReading b,int aloneA,RecontactReading aloneB,
                RecontactReading tail,int cut,double gain){
                bool same=true,quiet=true;
                for(int t=1;t<=250;t++)for(int k=0;k<2;k++){
                    bool positive=k==0;
                    if(!a.SameArrival(b,t,positive))throw new Exception("Recovery altered a terminal arrival");
                    if(t<=cut)continue;
                    if(!b.SameArrival(aloneB,t,positive))same=false;
                    if(tail.Low.Read(t,positive).RelayPulses+tail.High.Read(t,positive).RelayPulses>0)quiet=false;
                }
                var x=a.Totals;var y=b.Totals;
                if(x.Arrivals!=y.Arrivals||x.Emissions!=y.Emissions||x.ReleaseWeight-y.ReleaseWeight>1e-10)
                    throw new Exception("Changed input train or smaller release");
                double release=y.ReleaseWeight-x.ReleaseWeight;
                double diff=(release+.5*(y.Relays-x.Relays))*ReserveUnit/.75;
                if(!NearToe(b.Input-a.Input,diff))throw new Exception("Release and relay charges disagree");
                N++;Released+=release;Delta+=diff;Input+=b.Input;
                if(a.Sign>0)FixedPlus++;if(a.Sign<0)FixedMinus++;
                if(b.Sign>0)Plus++;if(b.Sign<0)Minus++;
                if(a.Sign!=b.Sign)Change++;
                if(a.Sign*b.Sign<0)Flip++;
                if(aloneA!=aloneB.Sign)Isolated++;
                if(same){
                    Identical++;
                    if(ReplaySign(b,0,cut,gain)!=b.Sign)throw new Exception("Wrong full history");
                    int replay=ReplaySign(b,cut,cut,gain);
                    if(b.Sign==aloneB.Sign&&b.Sign!=replay)Masked++;
                    if(b.Sign!=aloneB.Sign){
                        if(replay==b.Sign)ReleaseOnly++;
                        if(b.Sign==0)Lost++;else if(aloneB.Sign==0)Gained++;else Reversed++;
                    }
                }
                if(b.Sign!=aloneB.Sign){
                    Carried++;
                    if(same){Downstream++;if(quiet)QuietChanges++;}
                }
                if(tail.Sign!=0)FirstOnly++;
                if(y.Relays>x.Relays)More++;else if(y.Relays<x.Relays)Less++;else Same++;
                if(diff< -1e-10)CostDown++;
                if(b.Peak>a.Peak+1e-10)PeakUp++;
                if(b.Peak<a.Peak-1e-10)PeakDown++;
            }
            internal void Show(int pause,bool roll){
                Console.WriteLine("    Recontact {0} roll {1} n {2} fixed {3}/{4} active {5}/{6} change {7} flip {8} isolated {9} prior {10} tail {11} spikes {12}/{13}/{14} input {15:F8} extra {16:F8} less {17} peak {18}/{19} release {20:F8}",
                    pause,roll,N,FixedPlus,FixedMinus,Plus,Minus,Change,Flip,Isolated,Carried,FirstOnly,
                    More,Less,Same,Input*1000/N,Delta*1000/N,CostDown,PeakUp,PeakDown,Released/N);
                Console.WriteLine("    Matched {0} roll {1} arrivals {2} changes {3} quiet {4} lost {5} gained {6} reversed {7} release {8} masked {9}",
                    pause,roll,Identical,Downstream,QuietChanges,Lost,Gained,Reversed,ReleaseOnly,Masked);
            }
        }

        static void RecontactStudy(){
            var idle=new Shear(true,24);
            for(int i=0;i<250;i++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            var gains=new double[8];
            for(int run=0;run<gains.Length;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);
                gains[run]=history.Value;
            }
            foreach(int pause in new[]{32,64,128}){
                var slide=new RecontactCounts();var roll=new RecontactCounts();
                var approach=new FibreApproach();
                for(int run=0;run<gains.Length;run++){
                    var rng=new Random(1952+run);
                    double g=gains[run];
                    for(int i=0;i<64;i++){
                        double speed=170+160*rng.NextDouble(),gap=speed*(.004+.003*rng.NextDouble());
                        var first=SwitchedEntry(gap,speed,0,0,.003);
                        var last=SwitchedEntry(gap,speed,0,i%2==0?-400:400,.003);
                        double phase=rng.NextDouble(),bounce=.25+.75*rng.NextDouble(),mu=.2+.4*rng.NextDouble();
                        foreach(bool still in new[]{false,true}){
                            var u=new RecontactLoad(first[1],first[0],phase,bounce,mu,still);
                            var v=new RecontactLoad(last[1],last[0],phase,bounce,mu,still);
                            var a=RecontactRecord(u,v,pause,last[0],g,false,quiet);
                            var b=RecontactRecord(u,v,pause,last[0],g,true,quiet);
                            var aloneA=RecontactRecord(null,v,pause,last[0],g,false);
                            var aloneB=RecontactRecord(null,v,pause,last[0],g,true);
                            var tail=RecontactRecord(u,null,pause,0,g,true);
                            (still?roll:slide).Add(a,b,aloneA.Sign,aloneB,tail,32+pause,g);
                            if(!still)approach.Compare(RecontactRecord(u,u,pause,first[0],g,true).Sign,b.Sign,
                                RecontactRecord(u,v,pause,first[0],g,true).Sign,
                                RecontactRecord(u,u,pause,last[0],g,true).Sign);
                        }
                    }
                }
                slide.Show(pause,false);roll.Show(pause,true);
                Console.WriteLine("    Recontact entry {0} speed {1} clock {2} either {3} joint {4} hidden {5}",
                    pause,approach.Speed,approach.Clock,approach.Either,approach.Joint,approach.Hidden);
                Check(slide.N==512&&roll.N==512&&approach.Total==512&&slide.Released>0&&roll.Released>0&&
                    slide.Delta>0&&roll.Delta>0&&slide.PeakUp>0&&roll.PeakUp>0&&slide.Isolated==1,
                    pause+" ms · Aynı mekanik girdiden gelen sinyallerin toparlanması ile enerji, ısı ve su dengesi birlikte izleniyor");
                if(pause==32)
                    Check(slide.Identical==0&&slide.FirstOnly==60&&slide.Change==47&&slide.Flip==36&&
                        roll.Identical==0&&roll.FirstOnly==43&&roll.Change==22&&roll.Flip==9&&
                        approach.Speed==1&&approach.Clock==4&&approach.Either==1&&approach.Joint==1&&approach.Hidden==1,
                        "Kısa aralıkta ilk temas tek başına sıra sinyali bırakabiliyor. Hız ve zaman etkileri ayrı ölçülüyor");
                else if(pause==64)
                    Check(slide.Identical==143&&slide.QuietChanges==77&&slide.Downstream==77&&
                        slide.ReleaseOnly==75&&slide.Masked==3&&roll.Identical==177&&roll.Lost==20&&
                        roll.Downstream==20&&roll.ReleaseOnly==20,
                        "64 ms aralıkta önceki salım miktarlarının etkisi ile aktarım hücresinin geçmişi ayrılıyor");
                else
                    Check(slide.Identical==508&&slide.Downstream==222&&slide.QuietChanges==222&&
                        slide.Lost==150&&slide.Gained==30&&slide.Reversed==42&&slide.ReleaseOnly==222&&
                        roll.Identical==509&&roll.Lost==74&&roll.Downstream==74&&roll.ReleaseOnly==74&&
                        approach.Speed==3&&approach.Clock==1&&approach.Either==0&&approach.Joint==1,
                        "128 ms aralıkta ikinci varışlar birebir aynıyken bile uçların salım geçmişi sıra sinyalini değiştirebiliyor");
            }
        }
        static void RecontactChecks(){
            RecontactLimits();OrderReference(68);FibreReference(true);RecontactStudy();
        }
    }
}
