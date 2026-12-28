using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Error statistics for the twelve locations on one sole. All locations
    // share one count because a single landing supplies the whole pattern.
    public sealed class PadConfidence
    {
        [XmlAttribute] public long Count;
        [XmlAttribute] public double[] FirstLoss,UpdatedLoss,GainMoment;
        internal static PadConfidence Empty(){
            return new PadConfidence{
                FirstLoss=new double[LandingUpdate.Pads],UpdatedLoss=new double[LandingUpdate.Pads],
                GainMoment=new double[LandingUpdate.Pads]};
        }
        internal void Score(int i,double first,double candidate){
            double rate=1.0/(1+Math.Min(31,Count)),gain=first-candidate;
            FirstLoss[i]+=rate*(first-FirstLoss[i]);
            UpdatedLoss[i]+=rate*(candidate-UpdatedLoss[i]);
            GainMoment[i]+=rate*(gain*gain-GainMoment[i]);
        }
        internal double Weight(int i,double shared){
            double gain=FirstLoss[i]-UpdatedLoss[i];
            double margin=2*Math.Sqrt(Math.Max(0,GainMoment[i]-gain*gain)/Math.Min(32,Count));
            // The local reduction in error caps the shared weight. A second
            // estimate discounts uncertain gains from both the savings and
            // the reducible loss. It can support one reliable pad even when
            // the other eleven make the pooled estimate uninformative.
            const double floor=LandingUpdate.NoiseFloor;
            double upper=Life.Unit((gain-floor)/(FirstLoss[i]+floor));
            double lower=Life.Unit((gain-margin-floor)/(Math.Max(0,FirstLoss[i]-margin)+floor));
            double supported=Math.Max(lower,Math.Min(upper,shared));
            return shared+Life.Unit(Count/8.0)*(supported-shared);
        }
        // Use the conservative pad estimate before scoring the present
        // contact. Repeated savings reduce the step, while loss of that
        // advantage restores the original rate even in a very old map.
        internal double Step(int i){
            if(Count==0)return .3;
            double evidence=Weight(i,0);
            return .3/Math.Sqrt(1+Math.Min(31,Count)*evidence);
        }
        internal bool Valid(LandingUpdate whole){
            if(Count<1||Count>whole.Pairs||FirstLoss==null||UpdatedLoss==null||GainMoment==null||
                FirstLoss.Length!=LandingUpdate.Pads||UpdatedLoss.Length!=LandingUpdate.Pads||
                GainMoment.Length!=LandingUpdate.Pads)return false;
            double first=0,updated=0,second=0;
            for(int i=0;i<LandingUpdate.Pads;i++){
                double a=FirstLoss[i],b=UpdatedLoss[i],s=GainMoment[i];
                double squared=(a-b)*(a-b);
                if(!(a>=0&&a<=1&&b>=0&&b<=1&&s>=0&&s<=1&&s<=a+b+1e-10&&squared<=s+1e-10)||
                    Count==1&&s>squared+1e-10)return false;
                first+=a;updated+=b;second+=s;
            }
            // After upgrading an old record the two histories start at
            // different times. Never reconstruct pad errors from a mean.
            return Count<whole.Pairs||(Math.Abs(first/LandingUpdate.Pads-whole.FirstLoss)<1e-9&&
                Math.Abs(updated/LandingUpdate.Pads-whole.UpdatedLoss)<1e-9&&
                whole.GainMoment<=second/LandingUpdate.Pads+1e-10);
        }
    }

    // At the same initial pressure the trailing toes may have very different
    // amounts of flexion left. Fit each digit from its own completed grips.
    // All four regressions share the same flexion measurement and clock.
    public sealed class TrailingFlexion
    {
        [XmlAttribute] public long Count;
        [XmlAttribute] public double Grip,GripVariance;
        [XmlAttribute] public double[] Pressure=new double[4],Variance=new double[4],Coupling=new double[4];
        [XmlAttribute] public double[] Settled=new double[LandingUpdate.Pads],
            WithPressure=new double[LandingUpdate.Pads],WithGrip=new double[LandingUpdate.Pads];
        public PressureTransfer Scores;

        // Scratch space for a single contact. Only the running moments
        // and out-of-sample scores above are part of the saved map.
        internal sealed class Trial
        {
            internal readonly double[] Initial=new double[4],Previous=new double[LandingUpdate.Pads],
                Local=new double[LandingUpdate.Pads],Trust=new double[LandingUpdate.Pads],
                Average=new double[LandingUpdate.Pads],GripOnly=new double[LandingUpdate.Pads];
            internal int Measured;
            internal double Grip;
            internal double Estimate(int i){
                double prior=Previous[i];
                return (Measured&(1<<(i/3)))==0?prior:prior+Trust[i]*(Local[i]-prior);
            }
        }

        internal void Predict(Trial trial){
            const double ridge=LandingUpdate.NoiseFloor;
            trial.Measured=0;
            if(Count<4||GripVariance<=ridge)return;
            double y=trial.Grip-Grip;
            for(int d=0;d<4;d++){
                double c=Coupling[d];
                // A fixed angle, or pressure explained by angle alone,
                // cannot separate the effects of closure and support.
                double independent=Variance[d]*GripVariance-c*c;
                if(independent<=ridge*Math.Max(Variance[d],GripVariance))continue;
                double x=trial.Initial[d]-Pressure[d],a=Variance[d]+ridge,b=GripVariance+ridge;
                double det=a*b-c*c;
                double u=(b*x-c*y)/det,v=(a*y-c*x)/det;
                if(x*u+y*v>6.25)continue;
                trial.Measured|=1<<d;
                for(int i=3*d;i<3*d+3;i++){
                    trial.Local[i]=Life.Unit(Settled[i]+u*WithPressure[i]+v*WithGrip[i]);
                    trial.Average[i]=Settled[i];
                    trial.GripOnly[i]=Life.Unit(Settled[i]+y*WithGrip[i]/b);
                    var score=Scores==null?null:Scores.Pads[i];
                    trial.Trust[i]=score==null?0:score.Weight();
                }
            }
        }

        internal void Learn(Trial trial,double[] first,int offset,double[] settled){
            double rate=1.0/(1+Math.Min(31,Count)),keep=1-rate,y=trial.Grip-Grip;
            Grip+=rate*y;
            GripVariance=keep*(GripVariance+rate*y*y);
            for(int d=0;d<4;d++){
                double x=trial.Initial[d]-Pressure[d];
                Pressure[d]+=rate*x;
                Variance[d]=keep*(Variance[d]+rate*x*x);
                Coupling[d]=keep*(Coupling[d]+rate*x*y);
                for(int i=3*d;i<3*d+3;i++){
                    double actual=settled[offset+i],delta=actual-Settled[i];
                    if((trial.Measured&(1<<d))!=0){
                        // All predictions were frozen at second contact.
                        // The grip angle and the mean of this field alone
                        // must not account for the pressure-dependent gain.
                        double loss=Math.Min(Math.Abs(actual-first[offset+i]),Math.Abs(actual-trial.Previous[i]));
                        loss=Math.Min(loss,Math.Min(Math.Abs(actual-trial.Average[i]),Math.Abs(actual-trial.GripOnly[i])));
                        if(Scores==null)Scores=new PressureTransfer();
                        if(Scores.Pads[i]==null)Scores.Pads[i]=new PressureTransfer.Score();
                        Scores.Pads[i].Compare(loss,Math.Abs(actual-trial.Local[i]));
                    }
                    Settled[i]+=rate*delta;
                    WithPressure[i]=keep*(WithPressure[i]+rate*x*delta);
                    WithGrip[i]=keep*(WithGrip[i]+rate*y*delta);
                }
            }
            Count++;
        }

        internal bool Valid(long pairs){
            if(Count<1||Count>pairs||!(Grip>=.2&&Grip<=.95&&GripVariance>=0&&
                GripVariance<=(Grip-.2)*(.95-Grip)+1e-10)||Pressure==null||Variance==null||Coupling==null||
                Pressure.Length!=4||Variance.Length!=4||Coupling.Length!=4||
                Settled==null||WithPressure==null||WithGrip==null||Settled.Length!=LandingUpdate.Pads||
                WithPressure.Length!=LandingUpdate.Pads||WithGrip.Length!=LandingUpdate.Pads||
                // PressureTransfer reserves two unscored examples. Here
                // four completed grips precede the first score.
                Scores!=null&&!Scores.Valid(Count-2))return false;
            for(int d=0;d<4;d++){
                double p=Pressure[d],a=Variance[d],b=GripVariance,c=Coupling[d];
                if(!(p>=0&&p<=1&&a>=0&&a<=p*(1-p)+1e-10&&c*c<=a*b+1e-10)||
                    Count==1&&(a!=0||b!=0||c!=0))return false;
                for(int i=3*d;i<3*d+3;i++){
                    double z=Settled[i],limit=z*(1-z),u=WithPressure[i],v=WithGrip[i];
                    if(!(z>=0&&z<=1&&u*u<=a*limit+1e-10&&v*v<=b*limit+1e-10&&
                        b*u*u+a*v*v-2*c*u*v<=(a*b-c*c)*limit+1e-10)||
                        Count==1&&(u!=0||v!=0))return false;
                }
            }
            return Pressure.Sum()>0&&Settled.Sum()>0;
        }
    }

    // Local to one pattern on the leading sole. A later pressure difference
    // on the other foot can refine that foot's twelve expected loads.
    public sealed class LandingUpdate
    {
        internal const int Pads=GripMemory.Pads;
        internal const double NoiseFloor=.000025;
        public long Pairs;
        public double FirstLoss,UpdatedLoss,GainMoment;
        public double[] Links=new double[4*Pads];
        public PadConfidence Confidence;
        public TrailingFlexion Flexion;

        internal bool Predict(double[] cue,double[] first,int offset,double[] candidate,double[] weights){
            for(int i=0;i<Pads;i++){
                double estimate=first[offset+i];
                for(int d=0;d<4;d++)estimate+=Links[4*i+d]*cue[d];
                candidate[i]=Life.Unit(estimate);
            }
            // Only completed, earlier landings can lend this update weight.
            double gain=FirstLoss-UpdatedLoss;
            double variability=Math.Max(0,GainMoment-gain*gain);
            // Discount a noisy improvement. This is a conservative weight,
            // not a significance test on independent observations.
            double margin=2*Math.Sqrt(variability/Math.Max(1,Math.Min(32,Pairs)));
            double shared=Math.Min(1,Pairs/8.0)*Life.Unit((gain-margin-NoiseFloor)/(FirstLoss+NoiseFloor));
            bool active=false;
            for(int i=0;i<Pads;i++){
                weights[i]=Confidence==null?shared:Confidence.Weight(i,shared);
                if(weights[i]>0&&candidate[i]!=first[offset+i])active=true;
            }
            return active;
        }
        internal void Learn(double[] cue,double[] first,int offset,double[] candidate,double[] settled){
            if(Confidence==null)Confidence=PadConfidence.Empty();
            double power=.0025,original=0,updated=0;
            for(int d=0;d<4;d++)power+=cue[d]*cue[d];
            for(int i=0;i<Pads;i++){
                double a=settled[offset+i]-first[offset+i],b=settled[offset+i]-candidate[i];
                double step=Confidence.Step(i);
                Confidence.Score(i,a*a,b*b);
                original+=a*a;updated+=b*b;
                for(int d=0;d<4;d++){
                    int k=4*i+d;
                    Links[k]=Math.Max(-2,Math.Min(2,Links[k]+step*b*cue[d]/power));
                }
            }
            double rate=1.0/(1+Math.Min(31,Pairs));
            FirstLoss+=rate*(original/Pads-FirstLoss);
            UpdatedLoss+=rate*(updated/Pads-UpdatedLoss);
            double gain=(original-updated)/Pads;
            GainMoment+=rate*(gain*gain-GainMoment);
            Confidence.Count++;Pairs++;
        }
        internal bool Valid(long samples){
            double gain=FirstLoss-UpdatedLoss;
            return Pairs>0&&Pairs<samples&&FirstLoss>=0&&FirstLoss<=1&&UpdatedLoss>=0&&UpdatedLoss<=1&&
                (Pairs!=1||gain==0&&GainMoment==0)&&
                GainMoment>=0&&GainMoment<=1&&gain*gain<=GainMoment+1e-10&&
                GainMoment<=FirstLoss+UpdatedLoss+1e-10&&
                (Confidence==null||Confidence.Valid(this))&&
                (Flexion==null||Flexion.Valid(Pairs))&&
                Links!=null&&Links.Length==4*Pads&&Links.All(x=>Math.Abs(x)<=2);
        }
    }

    // Working memory only. Never change the forecast made at first touch.
    internal sealed class LandingRevision
    {
        readonly double[] cue=new double[4],candidate=new double[LandingUpdate.Pads];
        readonly double[] weights=new double[LandingUpdate.Pads];
        readonly TrailingFlexion.Trial trial=new TrailingFlexion.Trial();
        struct Vote {
            internal LandingTouch.LandingField Field;
            internal double Weight;
        }
        readonly List<Vote> votes=new List<Vote>();
        readonly double[] correction=new double[LandingUpdate.Pads];
        LandingTouch.LandingField field;
        LandingUpdate scored;
        LandingSupport support;
        int offset;
        double previousGrip;
        bool pending,observed,active;
        internal bool Active {get{return observed&&active;}}
        internal void Clear(){
            votes.Clear();field=null;scored=null;observed=pending=active=false;trial.Measured=0;
        }
        internal void Include(LandingTouch.LandingField entry,double weight){
            votes.Add(new Vote{Field=entry,Weight=weight});
        }
        internal void Begin(LandingTouch.LandingField familiar,int foot,FootPose other){
            if(votes.Count==0||other.Grip>=.2){Clear();return;}
            field=familiar;offset=foot*LandingUpdate.Pads;previousGrip=other.Grip;pending=true;
        }
        internal void Observe(FootPose other,double[] signals,double[] slope,double[] first){
            if(observed){
                // A release and a later regrip could otherwise teach this
                // pressure cue the outcome of an unrelated contact. Keep
                // the independent first-foot prediction in LandingTrace.
                if(other.Load<.001||other.Grip<previousGrip||!support.Holds(other,signals,offset))Clear();
                else previousGrip=other.Grip;
                return;
            }
            if(!pending)return;
            if(other.Grip>.95||other.Grip<previousGrip){pending=false;return;}
            previousGrip=other.Grip;
            if(other.Load<.01||other.Lift>0||other.Grip<.2)return;
            pending=false;
            if(!LandingSupport.Bearing(other,signals,offset))return;
            double sum=0;
            for(int d=0;d<4;d++){
                int k=offset+3*d;
                double v=signals[k]/other.Load;
                if(!(v>=0&&v<=1+1e-8))return;
                sum+=v;
                // Retain the original shared-slope predictor as a control.
                // The trailing foot also learns from its own raw pressure.
                trial.Initial[d]=Life.Unit(v);
                cue[d]=trial.Initial[d]+slope[d]*(1-other.Grip)-first[k];
            }
            if(!(sum>0))return;
            support=new LandingSupport(other);
            observed=true;trial.Grip=other.Grip;
            Array.Clear(correction,0,correction.Length);
            // Keep the unique learner's raw trial separate from the mixture.
            // Evaluate it last so the scratch values used for scoring are its own.
            double mass=0,local=0;
            foreach(var vote in votes){
                mass+=vote.Weight;
                if(vote.Field==field)local=vote.Weight;
                else Accumulate(vote.Field.Update,vote.Weight,first);
            }
            if(field!=null){
                scored=field.Update;
                Accumulate(scored,local,first);
            }
            // A weak match fades into the first-touch prediction. A field
            // with no tested update contributes only the original estimate.
            for(int i=0;i<correction.Length;i++){
                correction[i]/=Math.Max(1,mass);
                if(Math.Abs(correction[i])>1e-12)active=true;
            }
        }
        void Accumulate(LandingUpdate update,double weight,double[] first){
            trial.Measured=0;
            if(update==null){
                Array.Copy(first,offset,candidate,0,LandingUpdate.Pads);
                return;
            }
            update.Predict(cue,first,offset,candidate,weights);
            if(update.Flexion!=null)update.Flexion.Predict(trial);
            for(int i=0;i<LandingUpdate.Pads;i++){
                double original=first[offset+i];
                trial.Previous[i]=original+weights[i]*(candidate[i]-original);
                correction[i]+=weight*(trial.Estimate(i)-original);
            }
        }
        internal double Estimate(int k,double original){
            int i=k-offset;
            return Active&&i>=0&&i<LandingUpdate.Pads?Life.Unit(original+correction[i]):original;
        }
        internal void Learn(LandingTouch.LandingField target,double[] first,double[] settled){
            if(!observed||target!=field||target.Update!=scored)return;
            if(target.Update==null)target.Update=new LandingUpdate();
            if(target.Update.Flexion==null)target.Update.Flexion=new TrailingFlexion();
            target.Update.Flexion.Learn(trial,first,offset,settled);
            target.Update.Learn(cue,first,offset,candidate,settled);
        }
    }
}
