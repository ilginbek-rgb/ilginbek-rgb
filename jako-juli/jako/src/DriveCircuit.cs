using System;

namespace Tunek
{
    // One set of connections responds to one polarity of change in the source.
    // The sign of a connection is learned independently of that polarity.
    public class DriveConnections
    {
        internal const int Size=8;
        public double[] Synapses=new double[Size*Size],RecentUpdates=new double[Size*Size];
        public double[] DelayedSynapses=new double[Size*Size],DelayedUpdates=new double[Size*Size];
        public double[] Support=new double[Size*Size],DelayedSupport=new double[Size*Size];
        readonly double[] trace=new double[Size],relay=new double[Size],delayed=new double[Size];
        protected static double Signed(double value){return Math.Max(-1,Math.Min(1,value));}

        internal void ClearActivity()
        {
            Array.Clear(trace,0,Size);
            Array.Clear(relay,0,Size);Array.Clear(delayed,0,Size);
        }
        internal void ClearActivity(int src){
            trace[src]=relay[src]=delayed[src]=0;
        }
        // For an isolated cue, slow/fast equals its age in time constants.
        // The late population peaks at one time constant; the overlap tapers
        // to zero half a time constant on either side.
        static double RelayActivity(double fast,double slow){
            return Life.Unit(Math.E*(fast-2*Math.Abs(fast-slow)));
        }
        // As the relay takes over, the early response subsides. A delayed
        // outcome can then acquire credit without exciting the onset of a cue.
        static double EarlyActivity(double fast,double slow){return Math.Max(0,fast-slow/.75);}
        internal double Input(int row)
        {
            double sum=0;
            for(int src=0;src<Size;src++)sum+=Synapses[row+src]*EarlyActivity(trace[src],relay[src])+DelayedSynapses[row+src]*delayed[src];
            return sum;
        }
        static void UpdateLink(double[] weights,double[] updates,double[] support,int link,double activity,
            double prediction,double observed,double errorOverPower,double rate)
        {
            if(activity<.01)return;
            // Compare this sample's error with the error the circuit would have made without this link.
            double weight=weights[link];
            double benefit=Math.Abs(observed-Signed(prediction-weight*activity))-Math.Abs(observed-Signed(prediction));
            double evidence=Life.Unit(Math.Abs(benefit));
            double resistance=weight*errorOverPower<0?1-.6*support[link]:1;
            if(benefit>0)support[link]+=.16*evidence*(1-support[link]);
            else if(benefit<0)support[link]*=1-.40*evidence;
            double gradient=Signed(errorOverPower*activity);
            // An omitted outcome can extinguish a prediction. On its own it
            // provides no evidence for a new prediction of the opposite sign.
            if(observed==0&&weight*gradient>=0)gradient=0;
            double agreement=Math.Max(0,Math.Sign(gradient)*updates[link]);
            double next=Signed(weight+rate*resistance*(.065+.25*agreement)*gradient);
            weights[link]=observed==0&&weight*next<0?0:next;
            updates[link]+=.27*(gradient-updates[link]);
        }
        internal double Propagate(int src,double interval,double decay){
            relay[src]=decay*(relay[src]+interval*trace[src]);
            trace[src]*=decay;
            delayed[src]=RelayActivity(trace[src],relay[src]);
            double early=EarlyActivity(trace[src],relay[src]);
            return early*early+delayed[src]*delayed[src];
        }
        internal void Learn(int dest,double prediction,double change,double errorOverPower,double rate){
            for(int src=0;src<Size;src++){
                if(src==dest)continue;
                int link=dest*Size+src;
                UpdateLink(Synapses,RecentUpdates,Support,link,EarlyActivity(trace[src],relay[src]),prediction,change,errorOverPower,rate);
                UpdateLink(DelayedSynapses,DelayedUpdates,DelayedSupport,link,delayed[src],prediction,change,errorOverPower,rate);
            }
        }
        // The relay carries the first temporal moment of the remaining
        // activation. Withdrawing part of a pulse must preserve its mean
        // age (slow/fast). An exhausted pulse cannot age a later one.
        // When a new onset saturates the population, divide both moments
        // by the same total rather than clipping only the fast component.
        static void ApplyChange(ref double fast,ref double slow,double change){
            double total=fast+change,remaining=Life.Unit(total);
            if(fast==0||remaining==0)slow=0;
            else if(change<0)slow*=remaining/fast;
            else if(total>1)slow/=total;
            fast=remaining;
        }
        internal void Activate(int src,double change){
            ApplyChange(ref trace[src],ref relay[src],change);
            delayed[src]=RelayActivity(trace[src],relay[src]);
        }
        internal void Preview(int src,double interval,double decay,double change,double[] prediction){
            double fast=trace[src]*decay;
            double slow=decay*(relay[src]+interval*trace[src]);
            ApplyChange(ref fast,ref slow,change);
            double late=RelayActivity(fast,slow);
            double early=EarlyActivity(fast,slow);
            for(int dest=0;dest<Size;dest++){
                int link=dest*Size+src;
                prediction[dest]+=early*Synapses[link]+late*DelayedSynapses[link];
            }
        }
        static bool ValidLinks(double[] weights,double[] updates,double[] support)
        {
            if(weights==null||updates==null||support==null||weights.Length!=Size*Size||updates.Length!=Size*Size||support.Length!=Size*Size)return false;
            for(int i=0;i<weights.Length;i++){
                if(!(Math.Abs(weights[i])<=1&&Math.Abs(updates[i])<=1&&support[i]>=0&&support[i]<=1))return false;
                if(i%(Size+1)==0&&(weights[i]!=0||updates[i]!=0||support[i]!=0))return false;
            }
            return true;
        }
        internal bool ValidConnections(){return ValidLinks(Synapses,RecentUpdates,Support)&&ValidLinks(DelayedSynapses,DelayedUpdates,DelayedSupport);}
    }

    public sealed class DriveCircuit:DriveConnections
    {
        // Rising links retain their original XML fields for existing birds.
        public DriveConnections Falling=new DriveConnections();
        readonly double[] previous=new double[Size],change=new double[Size],forecast=new double[Size],sourcePower=new double[Size];
        internal const int EvidencePeriod=4;
        const double TraceSeconds=32;
        readonly double[] lastReading=new double[Size];
        readonly double[] external=new double[Size];
        double lastSample=Double.NaN,lastEvidence,nextEvidence;
        bool haveBoundary;
        internal void Rest(){
            lastSample=Double.NaN;
            ClearActivity();Falling.ClearActivity();Array.Clear(forecast,0,Size);Array.Clear(external,0,Size);
        }
        double Prediction(int dest){return Input(dest*Size)+Falling.Input(dest*Size);}
        void Interrupt(int src){
            // Invalidate only the short-lived baseline and both polarities
            // of this source. Its learned connections survive the gap.
            previous[src]=Double.NaN;
            ClearActivity(src);Falling.ClearActivity(src);
        }
        internal void Observe(double[] needs,double now,double learningRate)
        {
            // Use the simulation clock's supported range (Store.Read).
            if(now==lastSample||!(now>=0&&now<=1e12))return;
            if(needs==null||needs.Length<Size){Rest();return;}
            Array.Clear(external,0,Size);
            if(Double.IsNaN(lastSample)||now<lastSample||now-lastSample>2*EvidencePeriod){
                Rest();Array.Copy(needs,previous,Size);lastEvidence=now;
                haveBoundary=now%EvidencePeriod==0;
                nextEvidence=(Math.Floor(now/EvidencePeriod)+1)*EvidencePeriod;
            }else{
                // A new reading takes effect at its timestamp. Never back-date it
                // to an earlier clock tick when the caller crosses a boundary.
                while(nextEvidence<=now){
                    var reading=nextEvidence==now?needs:lastReading;
                    if(haveBoundary)LearnWindow(reading,learningRate);
                    else Array.Copy(reading,previous,Size); // First full boundary after waking.
                    haveBoundary=true;
                    lastEvidence=nextEvidence;
                    nextEvidence+=EvidencePeriod;
                }
            }
            // Handle an interruption between boundaries only after settling
            // any earlier windows with the readings then available.
            for(int i=0;i<Size;i++)if(!SensoryTrace.Finite(needs[i]))Interrupt(i);
            Array.Copy(needs,lastReading,Size);lastSample=now;
            PreviewReading(needs,now-lastEvidence);
        }
        void PreviewReading(double[] needs,double elapsed){
            if(elapsed==0){
                for(int dest=0;dest<Size;dest++)forecast[dest]=Signed(Prediction(dest));
                return;
            }
            Array.Clear(forecast,0,Size);
            double interval=elapsed/TraceSeconds,decay=Math.Exp(-interval);
            for(int src=0;src<Size;src++){
                if(!SensoryTrace.Finite(previous[src]))continue;
                double delta=Signed((needs[src]-previous[src])/.18);
                Preview(src,interval,decay,delta,forecast);
                Falling.Preview(src,interval,decay,-delta,forecast);
            }
            for(int dest=0;dest<Size;dest++)forecast[dest]=Signed(forecast[dest]);
        }
        void LearnWindow(double[] needs,double learningRate){
            // Regularize the shared error so small, repeatable changes still
            // contribute at the four-second rate when activity is sparse.
            const double interval=EvidencePeriod/TraceSeconds;
            double decay=Math.Exp(-interval),power=.125;
            for(int i=0;i<Size;i++){
                if(!SensoryTrace.Finite(needs[i]))Interrupt(i);
                if(!SensoryTrace.Finite(previous[i])){
                    sourcePower[i]=change[i]=0;
                    continue;
                }
                sourcePower[i]=Propagate(i,interval,decay)+Falling.Propagate(i,interval,decay);
                power+=sourcePower[i];
                change[i]=Signed((needs[i]-previous[i])/.18);
            }
            // Both paths share the prediction error. Only preceding activity receives credit.
            bool plastic=SensoryTrace.Finite(learningRate)&&learningRate>0;
            for(int dest=0;dest<Size;dest++){
                // A missing outcome or the first baseline after a gap
                // cannot establish that a predicted change failed to occur.
                if(!plastic||!SensoryTrace.Finite(previous[dest]))continue;
                double prediction=Prediction(dest);
                double errorOverPower=(change[dest]-Signed(prediction))/(power-sourcePower[dest]);
                Learn(dest,prediction,change[dest],errorOverPower,learningRate);
                Falling.Learn(dest,prediction,change[dest],errorOverPower,learningRate);
            }
            for(int i=0;i<Size;i++){
                Activate(i,change[i]);Falling.Activate(i,-change[i]);previous[i]=needs[i];
            }
        }
        internal void SensoryInput(int source,double intensity){
            double signal=SensoryTrace.Finite(intensity)?Life.Unit(intensity/.18):0;
            for(int i=0;i<Size;i++)external[i]=signal*Synapses[i*Size+source];
        }
        internal double ExpectedChange(int need){return Signed(forecast[need]+external[need]);}
        internal double[] Anticipate(double[] needs){
            var anticipated=new double[Size];
            for(int i=0;i<Size;i++)if(SensoryTrace.Finite(needs[i]))
                anticipated[i]=Life.Unit(needs[i]+.18*(1-needs[i])*ExpectedChange(i));
            return anticipated;
        }
        public bool Valid(){return ValidConnections()&&Falling!=null&&Falling.ValidConnections();}
    }
}
