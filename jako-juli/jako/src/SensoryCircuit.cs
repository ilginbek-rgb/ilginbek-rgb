using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    // Overlapping latency tuning prevents a few milliseconds of acquisition
    // jitter from sending an otherwise identical event down the opposite path.
    internal struct SensoryPulse
    {
        internal readonly int Channel;
        readonly double late;
        internal SensoryPulse(int channel,double lag){
            Channel=channel;late=LateShare(lag);
        }
        internal static double LateShare(double lag){
            double u=Life.Unit((lag-.85)/.8);
            return u*u*(3-2*u);
        }
        internal double Activity(int index){
            if(Channel<0)return 0;
            return index==Channel?1-late:index==Channel+SensoryCircuit.Channels?late:0;
        }
        // Quiet has unit mass just like a single sharply timed onset.
        internal double Power {get{return Channel<0?1:1-2*late*(1-late);}}
        // Each destination has two latency bands. Their combined mass is
        // the most that observing this destination at any lag can explain.
        internal static double Peak(double[] prediction,double excluded=0,double earlyMass=0){
            const int count=SensoryCircuit.Channels;
            double total=1-excluded*earlyMass,peak=0;
            for(int i=0;i<count;i++)
                peak=Math.Max(peak,((1-excluded)*prediction[i]+prediction[i+count])/total);
            return peak;
        }
        internal double Match(double[] prediction){
            if(Channel<0)return 0;
            return Math.Min(1-late,prediction[Channel])+Math.Min(late,prediction[Channel+SensoryCircuit.Channels]);
        }
    }

    // A row connects an active input (or a pair of successive inputs) to
    // populations tuned to the identity and latency of the next onset.
    public sealed class SensoryPath
    {
        internal const double AdvantageScale=5;
        public int Earlier=-1,Source,Trials;
        public TimingLink Timing;
        public double Advantage,MeanSquare,SamplePower;
        // A missing second moment in an old record uses the conservative
        // upper bound. Do not infer a history of precise timings from a mean.
        [System.ComponentModel.DefaultValue(1.0)]
        public double MeanPulsePower=1;
        [System.ComponentModel.DefaultValue(0.0)]
        public double RetainedSupport;
        // Only successive pairs track persistent outcome disagreement.
        // A missing history must not discount an older record on load.
        [System.ComponentModel.DefaultValue(0.0)]
        public double PersistentUncertainty;
        public double[] Weights=new double[2*SensoryCircuit.Channels];
        internal double Dispersion(){
            return Dispersion(Weights,MeanPulsePower);
        }
        internal static double Dispersion(double[] weights,double meanPulsePower){
            double quiet=1,power=0;
            foreach(double w in weights){quiet-=w;power+=w*w;}
            return meanPulsePower-(power+quiet*quiet);
        }
        // A single destination can activate both latency bands. Pool them
        // before measuring disagreement about which destination occurred.
        // The unassigned mass is the completed quiet interval.
        internal static double DestinationDispersion(double[] weights){
            double quiet=1,squares=0;
            for(int i=0;i<SensoryCircuit.Channels;i++){
                double mass=weights[i]+weights[i+SensoryCircuit.Channels];
                quiet-=mass;squares+=mass*mass;
            }
            return Math.Max(0,1-squares-quiet*quiet);
        }
        internal double Uncertainty(){
            // Alternating early and late events at the same destination
            // remain uncertain, even when their pooled identity is certain.
            return Life.Unit(2*Math.Max(DestinationDispersion(Weights),Dispersion()));
        }
        internal void Retain(SensoryPulse observed,double rate,double loss){
            // Preserve a fraction of previously earned support while either
            // the history was consistent or the new observation fits it.
            // Both estimates precede learning. Neither can increase support.
            // Equal mixtures of two distinct outcomes have dispersion .5.
            double uncertainty=Uncertainty();
            RetainedSupport=Confidence(uncertainty)*Math.Max((1-rate)*(1-uncertainty),1-loss);
            // Integrate pre-outcome uncertainty more slowly than the weights.
            // The first observation cannot establish its own consistency.
            PersistentUncertainty+=.25*rate*(uncertainty-PersistentUncertainty);
            MeanPulsePower+=rate*(observed.Power-MeanPulsePower);
        }
        internal double Error(SensoryPulse observed){
            return OutcomeError(Weights,observed,1);
        }
        // A partial history can distinguish confirmed quiet from an
        // unobserved remainder. Compare both outcomes on its measured mass.
        internal static double OutcomeError(double[] weights,SensoryPulse observed,double mass){
            // Equal-sign residuals in both bands describe one missed event.
            // Opposing signs encode a timing error that pooling would erase.
            // Charge the larger loss once per destination, including quiet
            // only once in the final sum.
            const int count=SensoryCircuit.Channels;
            double quiet=mass,error=0;
            for(int i=0;i<count;i++){
                double early=weights[i],late=weights[i+count];
                quiet-=early+late;
                double x=early-mass*observed.Activity(i),y=late-mass*observed.Activity(i+count);
                error+=Math.Max(x*x+y*y,(x+y)*(x+y));
            }
            if(observed.Channel<0)quiet-=mass;
            return .5*(error+quiet*quiet);
        }
        internal static double Error(double[] weights,SensoryPulse observed){
            // Joint onsets compare the original band-wise losses and already
            // normalize their paired advantage by historical pulse power.
            double mass=0,error=0;
            for(int i=0;i<weights.Length;i++){
                double d=weights[i]-observed.Activity(i);
                mass+=weights[i];error+=d*d;
            }
            double quiet=1-mass-(observed.Channel<0?1:0);
            return .5*(error+quiet*quiet);
        }
        internal double Separation(SensoryPath other){
            // Total variation includes the quiet outcome. Similar forecasts
            // can have different errors just from different update rhythms.
            double absolute=0,mass=0;
            for(int i=0;i<Weights.Length;i++){
                double difference=Weights[i]-other.Weights[i];
                absolute+=Math.Abs(difference);mass+=difference;
            }
            return .5*(absolute+Math.Abs(mass));
        }
        double Confidence(double uncertainty){
            // A stable difference between two errors can still come from
            // unpredictable outcomes. Add a noise allowance in half-squared
            // loss units only while uncertainty persists on both time scales.
            double variance=Math.Max(0,MeanSquare-Advantage*Advantage);
            double noise=.5*PersistentUncertainty*uncertainty;
            double reliable=Advantage-Math.Sqrt((variance+noise*noise)*SamplePower);
            double current=Life.Unit(AdvantageScale*reliable)*Trials/(3.0+Trials);
            return Math.Max(current,RetainedSupport);
        }
        internal double Influence {
            get{return Confidence(PersistentUncertainty>0?Uncertainty():0);}
        }
        internal void Update(SensoryPulse observed,double rate){
            // A completed opportunity supplies one common error signal. Unused
            // destinations compete for the same bounded output mass.
            for(int j=0;j<Weights.Length;j++)
                Weights[j]+=rate*(observed.Activity(j)-Weights[j]);
            Trials=Math.Min(1000000,Trials+1);
        }
    }

    public sealed class SensoryCircuit
    {
        // The first seven afferents follow ContactSite.Body .. ContactSite.Feet.
        internal const int Approach=7,Face=8,Sound=9,Channels=10;
        internal const int Choices=10;
        internal const double Horizon=5;
        public List<SensoryPath> Paths=new List<SensoryPath>();
        public JointSensation Joint;
        [System.Xml.Serialization.XmlElement("GroupTransition")]
        public List<GroupTransition> Groups=new List<GroupTransition>();
        public AffectiveMemory Affect=new AffectiveMemory();
        public ContactLearning Contact=new ContactLearning();
        public double[] Consequences=new double[Channels*Choices];
        internal SensoryPath Find(int earlier,int source){
            return Paths.Find(p=>p.Earlier==earlier&&p.Source==source);
        }
        SensoryPath Connect(int earlier,int source){
            var row=Find(earlier,source);
            if(row==null){row=new SensoryPath{Earlier=earlier,Source=source};Paths.Add(row);}
            return row;
        }
        internal void Predict(int earlier,int source,double[] output){
            var direct=Find(-1,source);
            var pair=earlier<0?null:Find(earlier,source);
            // Extra context must first improve prediction on later encounters.
            double context=pair==null?0:pair.Influence;
            for(int i=0;i<output.Length;i++)
                output[i]=(direct==null?0:(1-context)*direct.Weights[i])+(pair==null?0:context*pair.Weights[i]);
        }
        internal void Update(int earlier,int source,SensoryPulse target,double plasticity){
            double rate=Math.Min(.35,.17*plasticity);
            var direct=Connect(-1,source);
            if(earlier>=0){
                var pair=Connect(earlier,source);
                double loss=pair.Error(target);
                pair.Retain(target,rate,loss);
                if(pair.Trials>=2){
                    // When the forecasts agree, this trial cannot tell which
                    // predictor is better. Weight the comparison, not its
                    // outcome. Both predictors still learn every observation.
                    // Squared separation is on the same scale as the squared
                    // prediction loss for two competing outcomes, including quiet.
                    double contrast=pair.Separation(direct);
                    double gain=rate*Life.Unit(SensoryPath.AdvantageScale*contrast*contrast);
                    double improvement=direct.Error(target)-loss;
                    pair.Advantage+=gain*(improvement-pair.Advantage);
                    pair.MeanSquare+=gain*(improvement*improvement-pair.MeanSquare);
                    pair.SamplePower=(1-gain)*(1-gain)*pair.SamplePower+gain*gain;
                }
                pair.Update(target,rate);
            }
            direct.Update(target,rate);
        }
        internal bool Valid(){
            if(!GroupTransition.Valid(Groups))return false;
            if((Joint!=null&&!Joint.Valid())||Affect==null||!Affect.Valid()||Contact==null||!Contact.Valid()||Paths==null||Paths.Count>Channels*(Channels+1)||Consequences==null||
                Consequences.Length!=Channels*Choices||!Consequences.All(x=>Math.Abs(x)<=.18))return false;
            var keys=new HashSet<int>();
            foreach(var path in Paths){
                if(path==null||path.Earlier< -1||path.Earlier>=Channels||path.Source<0||path.Source>=Channels||
                    path.Trials<1||path.Trials>1000000||!(Math.Abs(path.Advantage)<=1)||
                    !(path.MeanSquare>=0&&path.MeanSquare<=1&&path.MeanSquare+1e-10>=path.Advantage*path.Advantage)||
                    !(path.SamplePower>=0&&path.SamplePower<=1)||
                    !(path.MeanPulsePower>=.5&&path.MeanPulsePower<=1)||
                    !(path.PersistentUncertainty>=0&&path.PersistentUncertainty<=1&&
                        path.PersistentUncertainty<=.25*.35*(path.Trials-1)+1e-10)||
                    !(path.RetainedSupport>=0&&path.RetainedSupport<=path.Trials/(3.0+path.Trials))||
                    (path.Trials<4&&path.RetainedSupport!=0)||
                    (path.Timing!=null&&(path.Earlier<0||path.Earlier==path.Source||!path.Timing.Valid(path.Trials)))||
                    (path.Earlier<0&&(path.Advantage!=0||path.MeanSquare!=0||path.SamplePower!=0||
                        path.MeanPulsePower!=1||path.RetainedSupport!=0||path.PersistentUncertainty!=0))||
                    !keys.Add((path.Earlier+1)*Channels+path.Source)||
                    path.Weights==null||path.Weights.Length!=2*Channels||!path.Weights.All(w=>w>=0&&w<=1)||
                    path.Weights.Sum()>1.00000001||path.Dispersion() < -1e-10)return false;
            }
            return true;
        }
    }

    // Only live observation can complete an opportunity. The active context,
    // receptor history and prediction are never serialized or replayed offline.
    internal sealed class SensoryTrace
    {
        // At seventy years, two absolute times in seconds can differ by
        // nearly half a microsecond of rounding. Keep inclusive endpoints
        // consistent between acquisition, prediction and expiry.
        internal const double TimeTolerance=.0000005,MaxGap=.4+TimeTolerance;
        internal static bool Finite(double value){return !double.IsNaN(value)&&!double.IsInfinity(value);}
        internal const double IntegrationWindow=.10,Coincidence=IntegrationWindow-TimeTolerance;
        internal const double Expiry=SensoryCircuit.Horizon+TimeTolerance;
        readonly JointTrial joint=new JointTrial();
        readonly TimingTrial timing=new TimingTrial();
        double jointRate;
        // One pulse recovers from its own stamp. A sustained input recovers
        // from its observed release once the quiet frame is complete.
        readonly double[] recoveryFrom=new double[SensoryCircuit.Channels];
        int previousMask,frameMask,sustainedMask,releasedMask;
        double lastInterval,edgeDelay;
        readonly double[] forecast=new double[2*SensoryCircuit.Channels];
        double earlyMass,precision,pendingPlasticity,lastRate;
        double last=Double.NegativeInfinity,pendingAt,pendingEnd,sourceAt,changedAt,unexpected,expected;
        int pending,earlier=-1,source=-1;
        bool primed,baselineFrame;
        int eligible=-1,chosen=-1;
        OutcomeForecast onsetForecast,eligibleForecast;
        BodyPrediction onsetBody,eligibleBody;
        BodyOrder bodyOrder;
        internal readonly ReliefHistory Relief=new ReliefHistory();
        double[] beforeBody;
        double onsetExpectation;
        internal BodyPrediction BodyExpectation(double now){
            if(!primed||source<0||pending!=0||!Finite(now)||now<last||
                now-last>MaxGap||now-sourceAt>Expiry)return null;
            return onsetBody;
        }
        internal double ExpectedBodyChange(double now){
            if(!primed||source<0||pending!=0||!Finite(now)||now<last||
                now-last>MaxGap||now-sourceAt>Expiry)return 0;
            return onsetExpectation;
        }
        double gain,chosenAt,usedAt=Double.NegativeInfinity;
        void DropPrediction(){
            onsetBody=null;
            joint.Clear();timing.Clear();
            primed=false;pending=0;earlier=source=-1;unexpected=expected=pendingPlasticity=lastRate=0;
            previousMask=frameMask=sustainedMask=releasedMask=0;
            lastInterval=edgeDelay=0;
            Array.Clear(forecast,0,forecast.Length);
        }
        internal void Clear(){
            DropPrediction();last=Double.NegativeInfinity;
            bodyOrder=null;
            Relief.Clear();
            eligibleBody=null;beforeBody=null;
            eligible=chosen=-1;gain=0;usedAt=Double.NegativeInfinity;
        }
        internal void OwnVoice(double now){
            // While the speaker is active hearing is masked. The body is
            // still observable, so the selected action can still have an outcome.
            if(!Finite(now)){Clear();return;}
            if(now<last||now-last>MaxGap)Clear();
            else if(primed)DropPrediction();
            last=now;
        }
        // A cue may inform any available action. Its effect starts at zero.
        // Only the prediction residual of the actually selected action trains
        // that connection. A later cue cannot replace the one at choice time.
        internal void Prepare(double now,double salience){
            if(chosen>=0)Relief.Interrupt();
            if(chosen>=0&&bodyOrder!=null)bodyOrder.Interrupt();
            eligible=chosen=-1;gain=0;
            eligibleForecast=new OutcomeForecast();
            eligibleBody=null;beforeBody=null;
            if(source<0||pending!=0||!Finite(now)||!Finite(salience)||
                now<sourceAt||now-last>MaxGap||now-sourceAt>Expiry)return;
            eligible=source;
            eligibleForecast=onsetForecast;
            eligibleBody=onsetBody;
            gain=Math.Exp(-(now-sourceAt)/3)*(.35+.65*salience);
        }
        internal double Value(SensoryCircuit circuit,int choice){
            return eligible<0?0:gain*circuit.Consequences[eligible*SensoryCircuit.Choices+choice];
        }
        internal void Selected(int choice,double now,Bird bird=null,double[] drives=null){
            if(eligible<0||sourceAt<=usedAt||!Finite(now)||choice<0||choice>=SensoryCircuit.Choices){
                if(chosen<0)Relief.Interrupt();
                return;
            }
            usedAt=sourceAt;chosenAt=now;chosen=choice;
            beforeBody=BodyOutcomes.Read(bird);
            Relief.Open(eligible,usedAt,now,BodyOutcomes.Measured(beforeBody)?drives:null,Life.Unit(gain));
        }
        internal void Outcome(SensoryCircuit circuit,int choice,double now,double residual,double learningRate,
            double? relief=null,Bird bird=null,OpposedLoad.Shift? shift=null){
            int prior=chosen;chosen=-1;
            var initial=beforeBody;beforeBody=null;
            if(prior<0)return;
            if(eligible<0||choice!=prior||!Finite(now)||now<=chosenAt||now<last||now-last>MaxGap||
                !Finite(learningRate)||learningRate<=0){
                Relief.Interrupt();
                if(bodyOrder!=null)bodyOrder.Interrupt();
                return;
            }
            double credit=gain*Math.Exp(-(now-chosenAt)/30);
            if(!Finite(credit)||credit<=0){
                Relief.Interrupt();
                if(bodyOrder!=null)bodyOrder.Interrupt();
                return;
            }
            // Either measurement may be absent. A missing value must not
            // be clamped to an extreme or invalidate the other measurement.
            if(Finite(residual)){
                int link=eligible*SensoryCircuit.Choices+choice;
                double rate=Math.Min(1,.18*learningRate*credit);
                double observed=Math.Max(-.18,Math.Min(.18,residual));
                circuit.Consequences[link]+=rate*(observed-circuit.Consequences[link]);
            }
            if(relief.HasValue&&Finite(relief.Value)){
                var final=initial==null?null:BodyOutcomes.Read(bird);
                circuit.Affect.Observe(eligible,relief.Value,now,credit,learningRate,eligibleForecast,
                    eligibleBody,initial,final);
                if(circuit.Affect.Updated==now&&BodyOutcomes.Measured(final))
                    Relief.Observe(now,relief.Value,Life.Unit(credit),shift);
                else Relief.Interrupt();
                if(circuit.Affect.Updated==now&&initial!=null&&final!=null){
                    if(bodyOrder==null)bodyOrder=new BodyOrder();
                    bodyOrder.Observe(eligible,usedAt,now,eligibleBody==null?null:eligibleBody.Order,initial,final);
                }else if(bodyOrder!=null)bodyOrder.Interrupt();
                if(eligible==source&&sourceAt==usedAt){onsetExpectation=0;onsetBody=null;}
            }else{
                Relief.Interrupt();
                if(bodyOrder!=null)bodyOrder.Interrupt();
            }
        }
        internal double GroupPrediction(int mask,double now){
            if(source>=0||pending!=0||!primed||!Finite(now)||now<last||now-last>MaxGap)return 0;
            return joint.GroupPrediction(mask,now);
        }
        internal double Prediction(int channel,double now){
            // A read cannot fill in a missing frame or look back through a
            // more recent sample, for either a single or a combined onset.
            if(channel<0||channel>=SensoryCircuit.Channels||!primed||pending!=0||
                !Finite(now)||now<last||now-last>MaxGap)return 0;
            if(source<0)return joint.Prediction(channel,now);
            double lag=now-sourceAt;
            if(lag<Coincidence||lag>Expiry)return 0;
            return Match(new SensoryPulse(channel,lag),Excluded(last));
        }
        // The alternatives refer to the next onset only. Quiet after the early
        // time band is evidence against its members, never proof of a particular
        // late event. The unassigned probability of no event stays in the pool.
        double Excluded(double at){
            if(source<0)return 0;
            double x=Life.Unit((at-sourceAt-1.65)/.5);
            return precision*x*x*(3-2*x);
        }
        double Match(SensoryPulse target,double excluded){
            if(target.Channel<0)return 0;
            if(excluded==0)return target.Match(forecast);
            int i=target.Channel,j=i+SensoryCircuit.Channels;
            double total=1-excluded*earlyMass;
            return Math.Min(target.Activity(i),(1-excluded)*forecast[i]/total)+Math.Min(target.Activity(j),forecast[j]/total);
        }
        internal double Surprise(double now){
            if(now<changedAt||now-last>MaxGap)return 0;
            double through=Math.Min(now,pending==0?last:pendingAt);
            return Math.Max(unexpected*Math.Exp(-(now-changedAt)/5),earlyMass*Excluded(through));
        }
        internal double Salience(double sound,TouchSense touch,double now){
            double familiarity=now<changedAt||now-last>MaxGap?0:expected*Math.Exp(-(now-changedAt)/1.5);
            double pressure=touch.Salience(now,source,familiarity);
            if(source==SensoryCircuit.Sound)sound*=1-.55*familiarity;
            return Math.Max(Math.Max(sound,pressure),Surprise(now));
        }
        void Compare(double at,double peak,double match){
            expected=match;
            double mismatch=Math.Max(0,peak-match);
            unexpected=Math.Max(Surprise(at),mismatch);changedAt=at;
        }
        void Complete(SensoryCircuit circuit,int observed,double at,double plasticity){
            if(source<0)return;
            var target=new SensoryPulse(observed,at-sourceAt);
            // Read the prediction made BEFORE this event. An untrained or
            // diffuse prediction cannot produce a large mismatch.
            double excluded=Excluded(at);
            Compare(at,SensoryPulse.Peak(forecast,excluded,earlyMass),Match(target,excluded));
            circuit.Update(earlier,source,target,plasticity);
            if(timing.Active){
                var pair=circuit.Find(earlier,source);
                timing.Complete(ref pair.Timing,target,Math.Min(.35,.17*plasticity));
            }
            earlier=source;source=-1;
        }
        void Commit(SensoryCircuit circuit){
            int mask=pending;pending=0;
            if((mask&(mask-1))!=0){
                // Ordering within one integration interval is unknowable.
                timing.Clear();
                double peak,match;
                if(joint.NextGroup(circuit,mask,pendingAt,pendingEnd,jointRate,out peak,out match))
                    Compare(pendingAt,peak,match);
                joint.Begin(circuit,mask,pendingAt,pendingEnd-pendingAt);
                source=earlier=-1;expected=0;return;
            }
            int channel=0;while((mask>>channel)!=1)channel++;
            if(source<0){
                // Only a unique, confirmed onset can resolve a joint forecast.
                // Read it at acquisition time, before the outcome trains it.
                expected=0;
                double peak,match;
                if(jointRate>0&&joint.Feedback(channel,pendingAt,out peak,out match))
                    Compare(pendingAt,peak,match);
                joint.Complete(circuit,channel,pendingAt,jointRate);
            }else Complete(circuit,channel,pendingAt,pendingPlasticity);
            double interval=pendingAt-sourceAt;
            source=channel;sourceAt=pendingAt;
            onsetForecast=circuit.Affect.Forecast(source);
            onsetBody=circuit.Affect.Body==null?null:circuit.Affect.Body.Predict(source);
            if(onsetBody!=null&&bodyOrder!=null)onsetBody.Order=bodyOrder.Freeze(source,pendingAt);
            onsetExpectation=circuit.Affect.Calibration==null?0:circuit.Affect.Calibration.Expectation(onsetForecast);
            circuit.Predict(earlier,source,forecast);
            timing.Ordered(circuit,earlier,source,interval,forecast);
            var direct=circuit.Find(-1,source);
            var pair=earlier<0?null:circuit.Find(earlier,source);
            double trials=direct==null?0:direct.Trials;
            if(pair!=null)trials-=(trials-Math.Min(trials,pair.Trials))*pair.Influence;
            precision=Math.Min(.96,trials/(trials+3));
            earlyMass=0;
            for(int i=0;i<SensoryCircuit.Channels;i++)earlyMass+=forecast[i];
        }
        internal void Sample(SensoryCircuit circuit,double now,int active,double rate){
            if(!Finite(now)){Clear();return;}
            if(now==last){
                // Parts of one snapshot may arrive separately. A masked
                // frame stays masked, and the first stamp only sets a baseline.
                if(primed)MergeChannels(now,active);
                return;
            }
            if(!Finite(rate)||rate<0){Clear();return;}
            if(now<last||now-last>MaxGap)Clear();
            if(!primed){
                last=now;lastRate=rate;primed=baselineFrame=true;
                frameMask=active;
                for(int i=0;i<recoveryFrom.Length;i++)
                    recoveryFrom[i]=(active&(1<<i))==0?Double.NegativeInfinity:now;
                return;
            }
            CloseFrame(now);
            last=now;baselineFrame=false;
            if(pending!=0&&now-pendingAt>=Coincidence)Commit(circuit);
            if(pending==0)joint.Expire(circuit,now,lastRate);
            if(pending==0&&source>=0&&now-sourceAt>Expiry){
                double deadline=sourceAt+SensoryCircuit.Horizon;
                // The confirming frame establishes continuity. Its own rate
                // is too late to determine the strength of the omission.
                Complete(circuit,-1,deadline,lastRate*circuit.Affect.Gain(source,deadline));earlier=-1;
            }
            lastRate=rate;
            // Freeze gain before a later part of this stamp can be affected
            // by an intervening outcome. Never replace an open window's gain.
            if(pending==0){
                jointRate=rate;
                pendingPlasticity=source<0?0:rate*circuit.Affect.Gain(source,now);
            }
            MergeChannels(now,active);
        }
        void CloseFrame(double now){
            // Only a complete stamp establishes absence. Two different
            // consecutive stamps must have carried this channel before
            // its first quiet frame can date the end of a sustained input.
            int released=sustainedMask&~frameMask;
            if(released!=0){
                for(int i=0;i<recoveryFrom.Length;i++)
                    if((released&(1<<i))!=0)recoveryFrom[i]=last-edgeDelay;
                releasedMask|=released;
            }
            sustainedMask=previousMask&frameMask;
            previousMask=frameMask;frameMask=0;
            // A late sample widens the interval in which either edge may
            // have happened. Split only the excess delay, symmetrically at
            // release and return. Regular frames keep their original times.
            double dt=now-last;
            edgeDelay=lastInterval>0&&dt>lastInterval+2*TimeTolerance ? .5*(dt-lastInterval) : 0;
            lastInterval=dt;
        }
        void MergeChannels(double now,int active){
            for(int i=0;i<recoveryFrom.Length;i++){
                int bit=1<<i;if((active&bit)==0||(frameMask&bit)!=0)continue;
                // A held signal, camera flicker and adjacent audio buffers
                // cannot supply fresh trials at the graphics refresh rate.
                double quiet=now-recoveryFrom[i]-((releasedMask&bit)==0?0:edgeDelay);
                if(!baselineFrame&&quiet>(i==SensoryCircuit.Face?1.5:.65)+TimeTolerance){
                    if(pending==0)pendingAt=now;
                    pending|=bit;pendingEnd=now;
                }
                recoveryFrom[i]=now;
            }
            frameMask|=active;
            releasedMask&=~active;
        }
    }
}
