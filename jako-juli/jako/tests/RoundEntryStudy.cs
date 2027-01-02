using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        static bool RoundDifference(RecontactReading a,RecontactReading b){
            for(int t=1;t<=250;t++)
                if(!a.SameArrival(b,t,true)||!a.SameArrival(b,t,false))return true;
            return false;
        }
        // Compare the cost of the same contact with only the initial
        // material coordinate changed. Mechanical losses are separate.
        sealed class PhaseComparison {
            internal int Total,Arrivals,Orders,Flips,Stock,Input,Later;
            internal double Peak,Heat,Water,Paid;
            internal void Add(RecontactReading a,RecontactReading b,HeatWaterBalance.RefillPower law){
                Add(a,b,PowerAccount(a.Low,a.High,law),PowerAccount(b.Low,b.High,law));
            }
            internal double Add(RecontactReading a,RecontactReading b,Balance x,Balance y){
                if(x.Signals.Emissions!=x.Signals.Arrivals||y.Signals.Emissions!=y.Signals.Arrivals)
                    throw new Exception("Unobserved arrival");
                Total++;
                if(RoundDifference(a,b))Arrivals++;
                if(a.Sign!=b.Sign)Orders++;
                if(a.Sign*b.Sign<0)Flips++;
                double reserve=Math.Abs(y.LeftMinimumJ-x.LeftMinimumJ);
                if(reserve>=.0001)Stock++;
                if(x.QuietRefillMs!=y.QuietRefillMs)Later++;
                Peak+=reserve;
                // Settle the extra respiration and any remaining debt
                // without adding new impulses or a second loading event.
                double[] first=Cost(x),second=Cost(y);
                double extra=second[0]-first[0],stored=second[1]-first[1],change=second[2]-first[2];
                if(Math.Abs(extra)>1e-10)Input++;
                if(!NearToe(stored,.625*extra)||!NearToe(change,-.0625*extra))
                    throw new Exception("Unbalanced cost of signalling");
                Heat+=Math.Abs(stored);Water+=Math.Abs(change);Paid+=Math.Abs(extra);
                return extra;
            }
            internal static double[] Cost(Balance x){
                var due=HeatWaterBalance.OutstandingCost.From(x.LeftDebtJ,x.PendingBreathMg,
                    shearSupply,shearLag,4,.5,2).Value;
                return new[]{x.Body.MetabolicJ.Value+due.InputJ,x.Body.StoredJ.Value+due.HeatJ,
                    x.Body.WaterChangeMg.Value+due.WaterMg};
            }
        }

        struct RoundPair {
            internal bool Arrivals;
            internal int Prior,Fixed,Actual;
        }
        static RoundPair[] RoundStudy(double acceleration,int samples,RoundPair[] prior){
            var results=new RoundPair[512];
            int both=0,matched=0,persist=0,lost=0,added=0,stableFlip=0;
            // The same 64 band periods wrap the circumference an integer number
            // of times. A shift by a full turn cannot change the pressure.
            const double pitch=.00135,radius=64*pitch/(2*Math.PI);
            var law=new HeatWaterBalance.RefillPower(.25,32,FootTickJ);
            var phaseOnly=new PhaseComparison();
            int[] changed=new int[8],order=new int[8];
            int actual=0,hidden=0,created=0,replaced=0,sameDir=0,slipReversed=0;
            double clock=0,normal=0,along=0,arc=0;
            for(int run=0;run<8;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);
                var rng=new Random(73122+run);
                for(int i=0;i<64;i++){
                    double speed=.17+.16*rng.NextDouble();
                    double gap=speed*(.004+.003*rng.NextDouble());
                    var offset=new Vector(radius+gap,0);
                    var centre=new Vector(.15,-.05);
                    var toe=centre+new Vector(-speed,.06+.12*rng.NextDouble());
                    double angle=2*Math.PI*rng.NextDouble();
                    var a=acceleration*new Vector(Math.Cos(angle),Math.Sin(angle));
                    double rim=i%2==0?-.06:.06;
                    var forecast=Round.First(radius,offset,toe,centre,new Vector(),.003,.010,rim);
                    var hit=Round.First(radius,offset,toe,centre,a,.003,.010,rim);
                    if(hit==null||forecast==null||hit.Time<=.003)throw new Exception("Unmatched entry");
                    clock+=Math.Abs(hit.Time-forecast.Time);
                    normal+=Math.Abs(hit.Closing-forecast.Closing);
                    along+=Math.Abs(hit.Tangent-forecast.Tangent);
                    arc+=Math.Abs(hit.MaterialM-forecast.MaterialM);
                    if((forecast.Tangent-rim)*(hit.Tangent-rim)<0)slipReversed++;
                    double bounce=.25+.75*rng.NextDouble(),mu=.2+.4*rng.NextDouble(),phase=rng.NextDouble();
                    var predicted=forecast.Impact(1,bounce,.01025,mu,.25,2,2);
                    var observed=hit.Impact(1,bounce,.01025,mu,.25,2,2);
                    // Compute all substitutions at the middle resolution.
                    // Only 0 and 7 are whole trajectories. The other
                    // six controls exchange one or two entry quantities.
                    var trial=new RecontactReading[8];
                    for(int mode=0;mode<8;mode++){
                        if(samples!=64&&mode!=0&&mode!=3&&mode!=7)continue;
                        var m=(mode&1)!=0?observed:predicted;
                        double time=1000*((mode&2)!=0?hit.Time:forecast.Time);
                        double start=phase+((mode&4)!=0?hit.MaterialM:forecast.MaterialM)/pitch;
                        var load=new RecontactLoad(m,time,start,samples:samples);
                        trial[mode]=RecontactRecord(null,load,128,time,history.Value,true);
                        if(mode==0)continue;
                        if(RoundDifference(trial[0],trial[mode]))changed[mode]++;
                        if(trial[0].Sign!=trial[mode].Sign)order[mode]++;
                    }
                    var p=trial[0];var fixedPhase=trial[3];var full=trial[7];
                    int at=run*64+i;
                    var record=new RoundPair{Prior=p.Sign,Fixed=fixedPhase.Sign,Actual=full.Sign,
                        Arrivals=RoundDifference(fixedPhase,full)};
                    results[at]=record;
                    if(prior!=null){
                        var old=prior[at];
                        if(record.Arrivals&&old.Arrivals)both++;
                        if(old.Prior==record.Prior&&old.Fixed==record.Fixed&&old.Actual==record.Actual)matched++;
                        if(old.Fixed==record.Fixed&&old.Actual==record.Actual&&record.Fixed*record.Actual<0)stableFlip++;
                        if(old.Fixed!=old.Actual){
                            if(record.Fixed!=record.Actual)persist++;else lost++;
                        }else if(record.Fixed!=record.Actual)added++;
                    }
                    phaseOnly.Add(fixedPhase,full,law);
                    if(p.Sign!=full.Sign)actual++;
                    if(fixedPhase.Sign!=full.Sign){
                        if(p.Sign==fixedPhase.Sign)hidden++;
                        else if(p.Sign==full.Sign)created++;
                        else replaced++;
                    }
                    if(fixedPhase.Sign*full.Sign<0&&observed.SlipAt(.03)!=0)sameDir++;
                }
            }
            var b=phaseOnly;
            Console.WriteLine("    Round samples {0} arrivals both {1} three signs agree {2} persist/lost/added {3}/{4}/{5} stable flips {6}",
                samples,both,matched,persist,lost,added,stableFlip);
            Console.WriteLine("    Round entry {0} n {1} mean |dt| us {2:F5} |dv| mm/s {3:F6}/{4:F6} |arc| um {5:F5} slip reversals {6}",
                acceleration,b.Total,1e6*clock/b.Total,1000*normal/b.Total,1000*along/b.Total,1e6*arc/b.Total,slipReversed);
            Console.WriteLine("    Round comparisons {0} arrivals {1} signs {2} hidden/created/other {3}/{4}/{5} reversed {6}",
                acceleration,string.Join(",",changed),string.Join(",",order),hidden,created,replaced,sameDir);
            Console.WriteLine("    Round phase {0} arrivals {1} changes {2} flips {3} stock {4} cost {5} later {6} mean absolute mJ/kg reserve {7:F6} demand {8:F6} heat {9:F6} ng/kg water {10:F6}",
                acceleration,b.Arrivals,b.Orders,b.Flips,b.Stock,b.Input,b.Later,1000*b.Peak/b.Total,1000*b.Paid/b.Total,
                1000*b.Heat/b.Total,1e6*b.Water/b.Total);
            if(b.Total!=512||b.Orders!=hidden+created+replaced||order[7]!=actual||b.Flips!=sameDir)
                throw new Exception("Inconsistent phase comparison");
            if(samples==64)Check(order[1]>0&&order[2]>0&&order[4]>0&&
                order[7]<order[1]+order[2]+order[4]&&slipReversed==0,
                acceleration+" · Zaman, hız ve yüzey konumunun etkileri basitçe toplanamıyor");
            if(samples==256)Check(matched>480&&stableFlip>0&&persist+added==b.Orders&&
                b.Arrivals>=both&&b.Stock>0&&b.Input>0&&b.Later>0&&b.Heat>0&&b.Water>0,
                acceleration+" · Kayma aynı kalırken yerel basınç sinyalinin sırası değişebiliyor. Bazı ters dönüşler daha sık örneklemede de korunuyor");
            return results;
        }
        static void RoundEntryChecks(){
            RoundGeometry();
            foreach(double acceleration in new[]{.4,4}){
                var coarse=RoundStudy(acceleration,8,null);
                var middle=RoundStudy(acceleration,64,coarse);
                RoundStudy(acceleration,256,middle);
            }
        }
    }
}
