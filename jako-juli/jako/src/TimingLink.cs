using System;

namespace Tunek
{
    // Statistics local to one existing path near the coincidence boundary.
    // Distant sequences and exact co-onsets do not enter this comparison.
    public sealed class TimingLink
    {
        public double[] Destination=new double[SensoryCircuit.Channels];
        public double Mass,Evidence,Squares,Advantage,Second,Cost;
        public TimingRevision Revision;

        internal double Influence {
            get {
                if(Cost<=0)return 0;
                double gain=OutcomeCalibration.PairedAdvantage(Evidence,Squares,Advantage,Second);
                return Evidence*Life.Unit(gain/Cost);
            }
        }

        internal void Observe(int target,double rate,double comparison,double gap,double cost){
            // Only confirmed onsets can compare conditional destinations.
            // A fully observed quiet interval still reduces their support.
            if(comparison*comparison>0&&target>=0){
                Evidence+=comparison*(1-Evidence);
                Squares=(1-comparison)*(1-comparison)*Squares+comparison*comparison;
                Advantage+=comparison*(gap-Advantage);
                Second+=comparison*(gap*gap-Second);
                Cost+=comparison*(cost-Cost);
            }
            Mass+=rate*(1-Mass);
            for(int i=0;i<Destination.Length;i++)
                Destination[i]+=rate*((i==target?1:0)-Destination[i]);
        }

        internal bool Valid(int trials){
            if(Destination==null||Destination.Length!=SensoryCircuit.Channels||
                !(Mass>0&&Mass<=1&&Mass<=.35*trials+1e-10&&
                Evidence>=0&&Evidence<=Mass+1e-10&&Squares>=0&&Squares<=Evidence*Evidence+1e-10&&
                Second>=0&&Second<=Evidence+1e-10&&Advantage*Advantage<=Evidence*Second+1e-10&&
                Cost>=Math.Abs(Advantage)-1e-10&&Cost>=0&&Cost<=2*Evidence+1e-10&&Second<=Cost+1e-10))return false;
            if(Evidence==0&&(Squares!=0||Advantage!=0||Second!=0||Cost!=0))return false;
            if(Evidence>0&&(trials<2||Evidence>.35*(trials-1)+1e-10||
                Squares<=0||Squares*(trials-1)+1e-10<Evidence*Evidence))return false;
            double sum=0;
            foreach(double x in Destination){
                if(!(x>=0&&x<=1))return false;
                sum+=x;
            }
            return sum<=Mass+1e-10&&(Revision==null||Revision.Valid(trials,Mass));
        }
    }

    // One comparison in flight. All alternatives are frozen before the
    // next onset. Only the path actually observed receives an update.
    internal sealed class TimingTrial
    {
        const int Count=SensoryCircuit.Channels;
        readonly double[] candidate=new double[2*Count],original=new double[2*Count],other=new double[Count];
        readonly double[] band=new double[2];
        readonly double[] prior=new double[Count];
        double proximity,reliability,support;
        internal bool Active {get{return proximity>0;}}
        internal void Clear(){proximity=reliability=support=0;}

        bool Open(double interval){
            Clear();
            const double width=SensoryTrace.IntegrationWindow;
            if(!(interval>SensoryTrace.TimeTolerance&&interval<2*width-SensoryTrace.TimeTolerance))return false;
            double overlap=1-Math.Abs(interval-width)/width;
            proximity=overlap*overlap*(3-2*overlap);
            return true;
        }
        internal void Ordered(SensoryCircuit circuit,int first,int last,double interval,double[] forecast){
            if(first<0||first==last){Clear();return;}
            if(!Open(interval))return;
            var group=circuit.Joint==null?null:circuit.Joint.Find((1<<first)|(1<<last));
            var pair=circuit.Find(first,last);
            if(pair!=null)Compare(pair.Timing,group==null?null:group.Timing,null,forecast);
        }
        internal void Group(SensoryCircuit circuit,int mask,double interval,JointPath path,double[] forecast){
            if(!Open(interval))return;
            int a=-1,b=-1;
            for(int i=0;i<Count;i++)if((mask&(1<<i))!=0){
                if(a<0)a=i;
                else if(b<0)b=i;
                else {Clear();return;}
            }
            if(b<0){Clear();return;}
            if(path==null||path.Timing==null)return;
            // No order may be inferred from a group. If both directions
            // have been observed, only their common support can contribute.
            var forward=circuit.Find(a,b);
            var backward=circuit.Find(b,a);
            Compare(path.Timing,forward==null?null:forward.Timing,backward==null?null:backward.Timing,forecast);
        }

        void Compare(TimingLink local,TimingLink a,TimingLink b,double[] forecast){
            if(local==null)return;
            // Freeze the local forecast before any outcome is known. The
            // transfer comparison keeps its own unmodified alternatives.
            for(int i=0;i<Count;i++)support+=local.Destination[i];
            if(support<=0)return;
            for(int i=0;i<Count;i++)prior[i]=local.Destination[i]/support;
            support=Life.Unit(support);
            if(a!=null||b!=null)Transfer(local,a,b,forecast);
            if(local.Revision!=null)local.Revision.Adjust(forecast,proximity*support);
        }

        void Transfer(TimingLink local,TimingLink a,TimingLink b,double[] forecast){
            double concentration=0,agreement=0,total=0;
            for(int i=0;i<Count;i++){
                double shared=a==null?b.Destination[i]:b==null?a.Destination[i]:
                    Math.Min(a.Destination[i],b.Destination[i]);
                other[i]=shared;
                concentration+=shared*shared;
                agreement+=shared*local.Destination[i];
                total+=forecast[i]+forecast[i+Count];
            }
            // With two equally likely destinations, or sparse observations,
            // there is no reliable preference to test across the boundary.
            if(concentration<=.5||agreement<=0||total<=0)return;
            reliability=Life.Unit(2*concentration-1);
            double amount=proximity*reliability*Life.Unit(agreement)*local.Influence;
            for(int k=0;k<band.Length;k++){
                band[k]=0;
                int offset=k*Count;
                double mass=0,common=0;
                for(int i=0;i<Count;i++){
                    double p=forecast[i+offset];
                    mass+=p;
                    common+=p*other[i];
                }
                // A pooled identity can have almost no support at this
                // latency. If disagreement dominates, bound the shift by
                // the ratio of matching to competing mass in this band.
                // The expanded mixture never divides by vanishing support.
                if(mass<=0)continue;
                double match=Life.Unit(common/mass);
                double scale=Math.Max(match,1-match);
                double distance=0;
                for(int i=0;i<Count;i++){
                    int j=i+offset;
                    original[j]=forecast[j]/mass;
                    candidate[j]=original[j]*((scale-match+other[i])/scale);
                    distance+=Math.Abs(original[j]-candidate[j]);
                }
                if(distance<=1e-12)continue;
                band[k]=mass/total;
                for(int j=offset;j<offset+Count;j++)
                    forecast[j]+=amount*(mass*candidate[j]-forecast[j]);
            }
        }

        internal void Complete(ref TimingLink link,SensoryPulse observed,double rate){
            int target=observed.Channel;
            double weight=rate*proximity;
            if(weight>0){
                // Only a band that predicted an alternative AND participated
                // in the actual onset can evaluate the transfer. A pulse
                // straddling both bands still supplies at most one comparison.
                double first=0,second=0,matched=0;
                if(reliability>0&&target>=0)for(int k=0;k<band.Length;k++){
                    int offset=k*Count;
                    double overlap=Math.Min(band[k],observed.Activity(offset+target));
                    if(overlap<=0)continue;
                    matched+=overlap;
                    for(int i=0;i<Count;i++){
                        double y=i==target?1:0;
                        double x=original[offset+i]-y,z=candidate[offset+i]-y;
                        first+=.5*overlap*x*x;second+=.5*overlap*z*z;
                    }
                }
                if(matched>0){first/=matched;second/=matched;}
                if(link==null)link=new TimingLink();
                if(target<0){
                    if(link.Revision!=null)link.Revision.Quiet(weight);
                }else if(weight*support>0){
                    if(link.Revision==null)link.Revision=new TimingRevision();
                    link.Revision.Observe(prior,target,weight*support);
                }
                link.Observe(target,weight,weight*reliability*Life.Unit(matched),first-second,first+second);
            }
            Clear();
        }
    }
}
