using System;
using System.Collections.Generic;

namespace Tunek
{
    // Bits identify co-onsets, never a sequence or a particular individual.
    public sealed class JointPath
    {
        public int Mask,Trials;
        public TimingLink Timing;
        public double Evidence,WeightSquares,Advantage,Second;
        public double MeanPulsePower=1;
        // Only a fully observed interval contributes quiet mass. The
        // missing part of an old or immature forecast remains unknown.
        [System.ComponentModel.DefaultValue(0.0)]
        public double ObservedQuiet;
        [System.ComponentModel.DefaultValue(0.0)]
        public double HistoryLoss;
        public double[] Weights=new double[JointSensation.Width];

        // Collapse the two latency bands for each destination. A pulse split
        // evenly between them is still one observation of that destination.
        // The unassigned mass still represents a completed quiet interval.
        internal double DestinationDispersion(){
            return SensoryPath.DestinationDispersion(Weights);
        }
        double Agreement(double variation){
            // Disagreement about which event occurred must not disappear
            // at the crossover. Retain uncertainty about timing as well.
            return Life.Unit(1-2*Math.Max(DestinationDispersion(),variation));
        }
        // A familiar outcome can be shared by all groups. Its reliability
        // does not require beating the pooled predictor. Evidence starts
        // with the first outcome predicted by an already known group.
        internal double Reliability {
            get{
                // A balanced binary outcome has dispersion .5 and expected
                // half-squared loss .25. Use the stronger uncertainty once.
                double variation=SensoryPath.Dispersion(Weights,MeanPulsePower);
                return Evidence*Agreement(Math.Max(variation,2*HistoryLoss));
            }
        }
        internal double Influence {
            get {
                double gain=OutcomeCalibration.PairedAdvantage(Evidence,WeightSquares,Advantage,Second);
                if(gain<=0)return 0;
                double variation=Math.Max(0,SensoryPath.Dispersion(Weights,MeanPulsePower));
                double agreement=Agreement(variation);
                // Positive paired support requires more than two effective
                // comparisons. Allow for noise in the estimated group mean
                // in the same half-squared-loss units as the paired errors.
                double effective=Evidence*Evidence/WeightSquares;
                double excess=Math.Max(0,gain-.5*variation/(effective-1));
                // Equal splits halve squared losses. Scale the historical
                // advantage by past pulse power, never by the next outcome.
                return agreement*Life.Unit(SensoryPath.AdvantageScale*excess/MeanPulsePower);
            }
        }
        internal void Compare(double gap,double rate,double loss){
            HistoryLoss+=.25*rate*(loss-HistoryLoss);
            Evidence+=rate*(1-Evidence);
            WeightSquares=(1-rate)*(1-rate)*WeightSquares+rate*rate;
            Advantage+=rate*(gap-Advantage);
            Second+=rate*(gap*gap-Second);
        }
    }

    public sealed class JointSensation
    {
        const int Count=SensoryCircuit.Channels;
        internal const int Width=2*Count;
        // The comparison learns from exactly the same completed opportunities.
        // Each channel pools its outcomes across all combinations containing it.
        public double[] Marginal=new double[Count*Width];
        public List<JointPath> Paths=new List<JointPath>();

        internal JointPath Find(int mask){return Paths.Find(p=>p.Mask==mask);}
        internal void Pool(int mask,double[] output){
            Array.Clear(output,0,Width);
            int n=0;
            for(int i=0;i<Count;i++)if((mask&(1<<i))!=0){
                n++;
                for(int j=0;j<Width;j++)output[j]+=Marginal[i*Width+j];
            }
            for(int j=0;j<Width;j++)output[j]/=n;
        }
        static void Update(double[] weights,int offset,SensoryPulse observed,double rate){
            for(int j=0;j<Width;j++)
                weights[offset+j]+=rate*(observed.Activity(j)-weights[offset+j]);
        }
        internal void Learn(int mask,SensoryPulse target,double rate,double? improvement,double loss){
            var p=Find(mask);
            if(p==null){p=new JointPath{Mask=mask};Paths.Add(p);}
            if(improvement.HasValue)p.Compare(improvement.Value,rate,loss);
            p.ObservedQuiet+=rate*((target.Channel<0?1:0)-p.ObservedQuiet);
            p.Trials=Math.Min(1000000,p.Trials+1);
            p.MeanPulsePower+=rate*(target.Power-p.MeanPulsePower);
            Update(p.Weights,0,target,rate);
            for(int i=0;i<Count;i++)if((mask&(1<<i))!=0)Update(Marginal,i*Width,target,rate);
        }
        static bool Distribution(double[] weights,int offset,double quiet=0){
            double sum=quiet;
            for(int j=0;j<Width;j++){
                double w=weights[offset+j];
                if(!(w>=0&&w<=1))return false;
                sum+=w;
            }
            return sum<=1.00000001;
        }
        internal bool Valid(){
            if(Paths==null||Paths.Count==0||Paths.Count>(1<<Count)-1-Count||
                Marginal==null||Marginal.Length!=Count*Width)return false;
            var keys=new HashSet<int>();
            int union=0;
            foreach(var p in Paths){
                if(p==null||p.Mask<=0||p.Mask>=(1<<Count)||(p.Mask&(p.Mask-1))==0||!keys.Add(p.Mask)||
                    p.Trials<1||p.Trials>1000000||p.Weights==null||p.Weights.Length!=Width||
                    !Distribution(p.Weights,0,p.ObservedQuiet)||!(p.MeanPulsePower>=.5&&p.MeanPulsePower<=1&&
                    p.ObservedQuiet>=0&&p.ObservedQuiet<=Math.Min(1,.35*p.Trials)+1e-10&&
                    p.HistoryLoss>=0&&p.HistoryLoss<=p.Evidence&&
                    p.HistoryLoss<=.25*.35*Math.Max(0,p.Trials-2)+1e-10&&
                    SensoryPath.Dispersion(p.Weights,p.MeanPulsePower)>=-1e-10&&p.Evidence>=0&&p.Evidence<=1&&
                    p.WeightSquares>=0&&p.WeightSquares<=p.Evidence*p.Evidence+1e-10&&
                    p.Second>=0&&p.Second<=p.Evidence+1e-10&&
                    p.Advantage*p.Advantage<=p.Second*p.Evidence+1e-10)||
                    (p.Trials==1&&(p.Evidence!=0||p.WeightSquares!=0||p.Second!=0||p.Advantage!=0)))return false;
                int rest=p.Mask&(p.Mask-1);
                if(p.Timing!=null&&((rest&(rest-1))!=0||!p.Timing.Valid(p.Trials)))return false;
                union|=p.Mask;
            }
            for(int i=0;i<Count;i++){
                if(!Distribution(Marginal,i*Width))return false;
                if((union&(1<<i))==0)for(int j=0;j<Width;j++)if(Marginal[i*Width+j]!=0)return false;
            }
            return true;
        }
    }

    // A group followed by another group is a single transition between
    // unordered masks. Expanding it into bit pairs invents other combinations.
    // Allocate only observed combinations, including in the saved state.
    public sealed class GroupTransition
    {
        public struct Outcome
        {
            public int Mask;
            public double Early,Late;
        }
        const int Limit=(1<<SensoryCircuit.Channels)-1-SensoryCircuit.Channels;
        public int Source,Trials;
        public double Evidence,MeanPulsePower=1;
        // A missing history in an earlier save leaves its support unchanged.
        [System.ComponentModel.DefaultValue(0.0)]
        public double ForecastLoss;
        public List<Outcome> Outcomes=new List<Outcome>();

        static bool Group(int bits){
            return bits>0&&bits<(1<<SensoryCircuit.Channels)&&(bits&(bits-1))!=0;
        }
        internal static GroupTransition Find(SensoryCircuit circuit,int source){
            foreach(var row in circuit.Groups)if(row.Source==source)return row;
            return null;
        }
        // Zero means a single onset or a fully observed quiet interval.
        // Neither creates a row. Both compete with existing group forecasts.
        internal static void Record(SensoryCircuit circuit,int source,int target,double lag,double rate,double? loss){
            var row=Find(circuit,source);
            if(row==null){
                if(target==0)return;
                row=new GroupTransition{Source=source};circuit.Groups.Add(row);
            }
            if(loss.HasValue){
                // Same slower time scale as SensoryPath.Retain, applied once
                // per completed opportunity, never per frame or per member.
                row.ForecastLoss+=.25*rate*(loss.Value-row.ForecastLoss);
                row.Evidence+=rate*(1-row.Evidence);
            }
            row.Trials=Math.Min(1000000,row.Trials+1);
            double late=target==0?0:SensoryPulse.LateShare(lag);
            row.MeanPulsePower+=rate*(1-2*late*(1-late)-row.MeanPulsePower);
            bool found=false;
            for(int i=0;i<row.Outcomes.Count;i++){
                var item=row.Outcomes[i];
                bool hit=item.Mask==target;
                found|=hit;
                item.Early+=rate*((hit?1-late:0)-item.Early);
                item.Late+=rate*((hit?late:0)-item.Late);
                row.Outcomes[i]=item;
            }
            if(!found&&target!=0)row.Outcomes.Add(new Outcome{Mask=target,Early=rate*(1-late),Late=rate*late});
        }
        internal static bool Valid(List<GroupTransition> groups){
            if(groups==null||groups.Count>Limit)return false;
            if(groups.Count==0)return true;
            var sources=new HashSet<int>();var targets=new HashSet<int>();
            foreach(var row in groups){
                if(row==null||!Group(row.Source)||!sources.Add(row.Source)||row.Trials<1||row.Trials>1000000||
                    row.Outcomes==null||row.Outcomes.Count==0||row.Outcomes.Count>Math.Min(Limit,row.Trials)||
                    !(row.MeanPulsePower>=.5&&row.MeanPulsePower<=1&&row.Evidence>=0&&row.Evidence<=1&&
                    row.Evidence<=.35*(row.Trials-1)+1e-10&&
                    row.ForecastLoss>=0&&row.ForecastLoss<=row.Evidence&&
                    row.ForecastLoss<=.25*.35*Math.Max(0,row.Trials-2)+1e-10))return false;
                targets.Clear();
                double mass=0,overlap=0;
                foreach(var item in row.Outcomes){
                    if(!Group(item.Mask)||!targets.Add(item.Mask)||!(item.Early>=0&&item.Late>=0))return false;
                    double w=item.Early+item.Late;
                    mass+=w;
                    // The mean of squared band activities cannot be less
                    // than the squared mean within each observed outcome.
                    if(w>0)overlap+=2*item.Early*item.Late/w;
                }
                if(mass>Math.Min(1,.35*row.Trials)+1e-10||1-row.MeanPulsePower>overlap+1e-10||
                    row.Trials==1&&(mass==0||row.Evidence!=0||Math.Abs(1-row.MeanPulsePower-overlap)>1e-10))return false;
            }
            return true;
        }
    }

    // Lives only in the current uninterrupted sensory stream. A second
    // group can resolve the whole mask but never singles out a member.
    internal sealed class JointTrial
    {
        int mask;
        double at;
        bool known;
        double reliability,groupSupport,groupPeak,groupEvidence,localEvidence,observedMass;
        readonly List<GroupTransition.Outcome> groups=new List<GroupTransition.Outcome>();
        readonly TimingTrial timing=new TimingTrial();
        readonly double[] forecast=new double[JointSensation.Width];
        readonly double[] pooled=new double[JointSensation.Width],specific=new double[JointSensation.Width];

        internal void Clear(){mask=0;known=false;reliability=0;timing.Clear();groups.Clear();}
        internal void Begin(SensoryCircuit circuit,int bits,double time,double interval){
            mask=bits;at=time;
            var p=circuit.Joint==null?null:circuit.Joint.Find(mask);
            known=p!=null;
            reliability=known?p.Reliability:0;
            if(known){
                circuit.Joint.Pool(mask,pooled);
                Array.Copy(p.Weights,specific,specific.Length);
                // The conditional single-onset history is local to this
                // combination. Freeze it before transfer or competition
                // from multi-onset outcomes changes the issued forecast.
                localEvidence=p.Evidence;
                observedMass=p.ObservedQuiet;
                foreach(double weight in specific)observedMass+=weight;
                double influence=p.Influence;
                for(int i=0;i<forecast.Length;i++)forecast[i]=pooled[i]+influence*(specific[i]-pooled[i]);
            }
            timing.Group(circuit,mask,interval,p,forecast);
            FreezeGroups(GroupTransition.Find(circuit,mask));
        }
        // Copy values before any observation enters this trial. Conditional
        // single-onset probabilities share the remaining mass with quiet.
        void FreezeGroups(GroupTransition row){
            groups.Clear();groupEvidence=groupPeak=groupSupport=0;
            if(row==null)return;
            groups.AddRange(row.Outcomes);
            double mass=0,identity=0,power=0;
            foreach(var item in groups){
                double w=item.Early+item.Late;
                mass+=w;identity+=w*w;power+=item.Early*item.Early+item.Late*item.Late;
                groupPeak=Math.Max(groupPeak,w);
            }
            double rest=1-Life.Unit(mass);
            double uncertainty=Math.Max(1-identity,row.MeanPulsePower-power)-rest*rest;
            groupEvidence=row.Evidence;
            // A balanced binary outcome has dispersion .5 and expected
            // half-squared loss .25. Do not penalize the same conflict twice.
            groupSupport=groupEvidence*Life.Unit(1-2*Math.Max(uncertainty,2*row.ForecastLoss));
            if(known)for(int i=0;i<forecast.Length;i++)forecast[i]*=rest;
        }
        // Score the frozen, unattenuated distribution. Using groupSupport
        // here would let low confidence hide errors and renew itself.
        double? GroupLoss(int target,double lag){
            if(groups.Count==0)return null;
            double late=target==0?0:SensoryPulse.LateShare(lag);
            double rest=target==0?0:1,error=0;
            bool found=target==0;
            foreach(var item in groups){
                bool hit=item.Mask==target;
                found|=hit;
                rest-=item.Early+item.Late;
                double x=item.Early-(hit?1-late:0),y=item.Late-(hit?late:0);
                // As in SensoryPath.Error, a timing shift and a missing
                // destination are distinct residuals of the same event.
                error+=Math.Max(x*x+y*y,(x+y)*(x+y));
            }
            if(!found)error+=1;
            return groupEvidence*Life.Unit(.5*(error+rest*rest));
        }
        internal double GroupPrediction(int bits,double now){
            double lag=now-at;
            if(mask==0||!(lag>=SensoryTrace.Coincidence&&lag<=SensoryTrace.Expiry))return 0;
            foreach(var item in groups)if(item.Mask==bits){
                double late=SensoryPulse.LateShare(lag);
                return Math.Min(item.Early,1-late)+Math.Min(item.Late,late);
            }
            return 0;
        }
        internal bool NextGroup(SensoryCircuit circuit,int bits,double first,double last,double plasticity,
            out double peak,out double match){
            peak=match=0;
            double lag=first-at,rate=Math.Min(.35,.17*plasticity);
            // Do not complete a partial mask across the observation deadline.
            if(mask==0||!(rate>0&&lag>=SensoryTrace.Coincidence&&last-at<=SensoryTrace.Expiry))return false;
            peak=groupSupport*groupPeak;
            match=groupSupport*GroupPrediction(bits,first);
            GroupTransition.Record(circuit,mask,bits,lag,rate,GroupLoss(bits,lag));
            return peak>0;
        }
        bool Covered(int channel,double now){
            double lag=now-at;
            return known&&channel>=0&&channel<SensoryCircuit.Channels&&
                lag>=SensoryTrace.Coincidence&&lag<=SensoryTrace.Expiry;
        }
        internal double Prediction(int channel,double now){
            return Covered(channel,now)?new SensoryPulse(channel,now-at).Match(forecast):0;
        }
        internal bool Feedback(int channel,double now,out double peak,out double match){
            peak=match=0;
            if(reliability<=0||!Covered(channel,now))return false;
            peak=reliability*SensoryPulse.Peak(forecast);
            match=reliability*new SensoryPulse(channel,now-at).Match(forecast);
            return peak>0;
        }
        internal void Expire(SensoryCircuit circuit,double now,double plasticity){
            if(mask!=0&&now-at>SensoryTrace.Expiry)Complete(circuit,-1,at+SensoryCircuit.Horizon,plasticity);
        }
        internal void Complete(SensoryCircuit circuit,int channel,double time,double plasticity){
            if(mask==0)return;
            double lag=time-at,rate=Math.Min(.35,.17*plasticity);
            if(lag>=SensoryTrace.Coincidence&&lag<=SensoryTrace.Expiry&&rate>0){
                GroupTransition.Record(circuit,mask,0,lag,rate,GroupLoss(0,lag));
                var target=new SensoryPulse(channel,lag);
                double? improvement=null;
                if(known)improvement=SensoryPath.Error(pooled,target)-SensoryPath.Error(specific,target);
                if(circuit.Joint==null)circuit.Joint=new JointSensation();
                // Do not discount the error by reliability. A history of
                // conflicts must not suppress the next conflict's evidence.
                double loss=known?localEvidence*Life.Unit(SensoryPath.OutcomeError(specific,target,observedMass)):0;
                circuit.Joint.Learn(mask,target,rate,improvement,loss);
                if(timing.Active){
                    var path=circuit.Joint.Find(mask);
                    timing.Complete(ref path.Timing,target,rate);
                }
            }
            Clear();
        }
    }
}
