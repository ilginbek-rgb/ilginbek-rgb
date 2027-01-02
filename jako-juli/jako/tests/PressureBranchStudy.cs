using System;
using System.Globalization;
using Ramp=Tunek.PlantarAfferents.PressureFall;
using Report=Tunek.HeatWaterBalance.QuietTransmission;
using Series=Tunek.HeatWaterBalance.FootSeries;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class BranchTail {
            internal readonly ForecastGrip Grip=new ForecastGrip();
            internal readonly Series Account;
            internal readonly HeatWaterBalance.FootBalance Cut;
            internal readonly double Input;
            internal readonly bool Reverse;
            const double Now=13.25;
            readonly bool uneven;
            readonly double finalShare;
            void Observe(int t,double share,int copies){
                if(!uneven){Grip.Read(t,share,copies);return;}
                for(int digit=0;digit<8;digit++){
                    double a=.05*(1+digit%4),load=digit<4?share:1-share;
                    Grip.Pads[3*digit]=load*(1-a);
                    Grip.Pads[3*digit+1]=load*(1+.25*a);
                    Grip.Pads[3*digit+2]=load*(1+.75*a);
                    if(!NearToe(Grip.Pads[3*digit]+Grip.Pads[3*digit+1]+Grip.Pads[3*digit+2],3*load))
                        throw new Exception("Pressure changed at toe");
                }
                double at=10+t/1000.0;
                for(int i=0;i<copies;i++){
                    Grip.Units.Observe(at,Grip.Pads,Grip.Memory.Input);
                    Grip.Trace.Observe(Grip.Rig.State,Grip.Rig.Pose,Grip.Pads,at,null,Grip.Units);
                }
            }
            internal BranchTail(bool slow,bool reverse,int copies,bool uneven=false){
                this.uneven=uneven;
                finalShare=.5+BranchShift(3250,slow,reverse);
                Reverse=reverse;
                Account=FallSeries(Grip.Units,FootTransmission.ActivityRecovery,false);
                for(int t=0;t<=3250;t++){
                    Observe(t,.5+BranchShift(t,slow,reverse),copies);
                    if(t>0&&t%250==0)Account.Read(10+t*.001);
                }
                Cut=Account.Read(Now);
                Input=SkinClosure(Cut,96,.001);
                if(Grip.Memory.Latest.Value.Tick!=3000)throw new Exception("Premature confirmation");
            }
            internal Report Read(int fall,int lag,bool matched=false){
                if(fall==0)return Account.IfEmissionsStop(Now,2).Value;
                // Positive lag means the foot with greater final
                // pressure keeps its load longer. Swap for the mirror.
                int shorten=matched?2*Math.Abs(lag):0;
                var high=new Ramp(Math.Max(0,lag),lag>0?fall-shorten:fall);
                var low=new Ramp(Math.Max(0,-lag),lag<0?fall-shorten:fall);
                return Account.IfPressureFalls(Now,2,Reverse?low:high,Reverse?high:low).Value;
            }
            internal double Closed(Report r){
                var b=Cut.Body;
                double total=b.MetabolicJ.Value-2*b.Seconds+r.Remaining.InputJ;
                if(!NearToe(total,Input+r.DrawJ/.75)||
                    !NearToe(b.StoredJ.Value-.75*b.Seconds+r.Remaining.HeatJ,.625*total)||
                    !NearToe(b.WaterChangeMg.Value+r.Remaining.WaterMg,-.0625*total)||
                    Cut.Signals.Emissions+r.Additional.Emissions!=Cut.Signals.Arrivals+r.Additional.Arrivals)
                    throw new Exception("Signal or exchange imbalance");
                return total;
            }
            internal GripHistory.Trial Confirm(){
                if(Cut!=Account.Read(Now)||Grip.Memory.Latest.Value.Tick!=3000||Grip.Units.ElapsedMs!=3250)
                    throw new Exception("Pressure scenarios changed history");
                Observe(3251,finalShare,1);
                return Grip.Memory.Latest.Value.History.Value;
            }
        }

        static double BranchDifference(BranchTail slow,BranchTail fast,int fall,int lag,bool show){
            var s=slow.Read(fall,lag);var f=fast.Read(fall,lag);
            double diff=(fast.Closed(f)-slow.Closed(s))*1000;
            if(show)Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "    Branch tail reverse={0} fall={1} lag={2} delta={3:F6} heat={4:F6} water={5:F6} "+
                "emitted={6}/{7} after={8}/{9} relays={10}/{11} last={12}/{13} extra={14:F6}/{15:F6}",
                slow.Reverse,fall,lag,diff,.625*diff,-.0625*diff,s.Additional.Emissions,f.Additional.Emissions,
                s.AfterBoth.Emissions,f.AfterBoth.Emissions,s.Additional.Relays,f.Additional.Relays,
                s.LastEmissionMs,f.LastEmissionMs,1000*s.DrawJ/.75,1000*f.DrawJ/.75));
            return diff;
        }

        // Recreate one comparison without projecting a tail. For the
        // illustrative 16 ms interval, feed all 24 pressures through
        // the normal receiver and independently close the two accounts.
        static double RecordedBranch(bool slow,bool reverse,bool uneven,bool holdHigh){
            var original=new BranchTail(slow,reverse,1,uneven);
            var input=new double[24];
            var p=original.Grip.Units;
            var sums=new double[24];
            HeatWaterBalance.FootBalance read=null;
            for(int t=1;t<=416;t++){
                for(int pad=0;pad<24;pad++){
                    bool high=(pad<12)^reverse;
                    double part=high==holdHigh?Math.Max(0,Math.Min(1,(12-t)/8.0)):Math.Max(0,1-t/16.0);
                    input[pad]=part*original.Grip.Pads[pad];
                    sums[pad]+=input[pad];
                }
                double time=13.25+t*.001;
                p.Observe(time,input);
                if(t%104==0)read=original.Account.Read(time);
            }
            for(int i=0;i<24;i++)if(!NearToe(sums[i],7.5*original.Grip.Pads[i]))
                throw new Exception("Different pad pressure integral");
            return SkinClosure(read,96,.001);
        }

        // An h-tick hold followed by a (d-2h)-tick decline gives
        // h+(d-2h-1)/2=(d-1)/2 samples at full-load equivalent.
        // Match this sum at every pad within each entry path.
        static void EqualPressure(bool reverse,bool uneven){
            var slow=new BranchTail(true,reverse,1,uneven);var fast=new BranchTail(false,reverse,1,uneven);
            int pairs=0,opposite=0,large=0;
            foreach(int d in new[]{4,16,32,64}){
                int changed=0;
                for(int h=1;h*2<d;h++){
                    var a=new Ramp(h,d-2*h);var b=new Ramp(0,d);double sum=0;
                    for(int t=1;t<=d;t++)sum+=a.Fraction(t)-b.Fraction(t);
                    if(Math.Abs(sum)>1e-12||a.EndMs!=d-h)throw new Exception("Unmatched input sum");
                    var sf=slow.Read(d,-h,true);var ff=fast.Read(d,-h,true);
                    var ss=slow.Read(d,h,true);var fs=fast.Read(d,h,true);
                    double first=1000*(fast.Closed(ff)-slow.Closed(sf));
                    double second=1000*(fast.Closed(fs)-slow.Closed(ss));
                    pairs++;
                    if(d==16&&h==4){
                        foreach(bool holdHigh in new[]{false,true}){
                            double x=RecordedBranch(true,reverse,uneven,holdHigh);
                            double y=RecordedBranch(false,reverse,uneven,holdHigh);
                            if(!NearToe(y-x,(holdHigh?second:first)*.001))
                                throw new Exception("Example disagrees with continuous recording");
                        }
                    }
                    if(first*second<0&&Math.Min(Math.Abs(first),Math.Abs(second))>1e-8){
                        changed++;opposite++;
                        if(Math.Min(Math.Abs(first),Math.Abs(second))>=1)large++;
                    }
                    if(d==16||d==32&&h==8)Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "    Matched rev={0} uneven={1} d={2} h={3} highNow={4:F6} highLater={5:F6} after={6}/{7}/{8}/{9}",
                        reverse,uneven,d,h,first,second,sf.AfterBoth.Emissions,ff.AfterBoth.Emissions,
                        ss.AfterBoth.Emissions,fs.AfterBoth.Emissions));
                }
                Console.WriteLine("    Equal span rev={0} uneven={1} d={2} changes={3}",reverse,uneven,d,changed);
            }
            var p=slow.Confirm();var q=fast.Confirm();
            Console.WriteLine("    Equal total rev={0} uneven={1} pairs={2} opposite={3} large={4}",
                reverse,uneven,pairs,opposite,large);
            int flips=reverse?(uneven?2:22):(uneven?7:10);
            int substantial=reverse?(uneven?0:17):7;
            Check(pairs==54&&opposite==flips&&large==substantial&&NearToe(p.FirstFoot,q.FirstFoot)&&p.Weights.Equals(q.Weights),
                "Her temas noktasında basınç toplamı eşit 54 çift · yön "+reverse+" · eşit olmayan dağılım "+uneven);
        }

        static void PressureBranchStudy(){
            foreach(bool reverse in new[]{false,true}){
                EqualPressure(reverse,false);EqualPressure(reverse,true);
                var slow=new BranchTail(true,reverse,1);var fast=new BranchTail(false,reverse,3);
                var control=new BranchTail(false,reverse,1);
                double start=1000*(fast.Input-slow.Input);
                Console.WriteLine("    Cut delta {0:R} queued {1}/{2}",start,
                    slow.Cut.Signals.Emissions-slow.Cut.Signals.Arrivals,fast.Cut.Signals.Emissions-fast.Cut.Signals.Arrivals);
                BranchDifference(slow,fast,0,0,true);
                BranchDifference(slow,fast,1,0,true);
                foreach(int fall in new[]{4,16,32,64}){
                    int lower=0,higher=0,opposite=0;
                    var previous=new double[33];
                    double min=double.PositiveInfinity,max=double.NegativeInfinity;
                    for(int lag=-32;lag<=32;lag++){
                        bool show=lag==0||fall==16&&lag%8==0;
                        double diff=BranchDifference(slow,fast,fall,lag,show);
                        if(diff < -1e-8)lower++;
                        if(diff > 1e-8)higher++;
                        if(lag<0)previous[-lag]=diff;
                        if(lag>0&&diff*previous[lag]<-1e-12)opposite++;
                        min=Math.Min(min,diff);max=Math.Max(max,diff);
                        if(show&&!fast.Read(fall,lag).Equals(control.Read(fall,lag)))
                            throw new Exception("Duplicate pressure samples changed tail");
                    }
                    Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "    Branch span {0} fall={1} low={2} high={3} opposite={4} min={5:F6} max={6:F6}",
                        reverse,fall,lower,higher,opposite,min,max));
                }
                var a=slow.Confirm();var b=fast.Confirm();var c=control.Confirm();
                Check(NearToe(a.FirstFoot,b.FirstFoot)&&b.Equals(c)&&a.Weights.Equals(b.Weights)&&
                    fast.Input==control.Input,"İki ayaktaki 260 basınç olasılığı gerçek bir ölçüm yerine geçmiyor · "+reverse);
            }
        }
    }
}
