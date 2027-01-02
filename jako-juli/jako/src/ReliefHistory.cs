using System;

namespace Tunek
{
    // Adjacent changes can have a common endpoint. Compare the preceding
    // change with the load already present at selection, using exactly the
    // same cue, episodes and weights. Session-local and observation only.
    internal sealed partial class ReliefHistory
    {
        const double Keep=.97,Ridge=.0001;
        internal struct Estimates {
            internal double Mean,Previous,Start,Both,Adaptive;
            static double Limit(double y){return Math.Max(-1,Math.Min(1,y));}
            internal Estimates(double mean,double prior,double start,double both,double influence){
                Mean=Limit(mean);Previous=Limit(prior);Start=Limit(start);Both=Limit(both);
                Adaptive=Start+influence*(Both-Start);
            }
            static double Square(double value){return value*value;}
            internal Estimates Errors(double value){
                return new Estimates{Mean=Square(value-Mean),Previous=Square(value-Previous),
                    Start=Square(value-Start),Both=Square(value-Both),Adaptive=Square(value-Adaptive)};
            }
            internal void Update(Estimates errors,double rate){
                Mean+=rate*(errors.Mean-Mean);Previous+=rate*(errors.Previous-Previous);
                Start+=rate*(errors.Start-Start);Both+=rate*(errors.Both-Both);
                Adaptive+=rate*(errors.Adaptive-Adaptive);
            }
        }
        internal struct Prediction {
            internal Estimates Expected,PriorErrors;
            internal MixForecast? Mix;
            internal double Influence;
            internal bool Comparable;
        }
        internal struct Reading {
            internal Prediction Before;
            internal double Value,At;
        }
        // One unit of outcome credit advances one step. Both moments
        // integrate the same amount of evidence. Splitting a constant
        // input cannot increase its effective sample count.
        internal struct EvidenceStep {
            internal readonly double Retain,Added,Squared;
            EvidenceStep(double retain){Retain=retain;Added=Squared=0;}
            // Other cues age on the same clock, without receiving a
            // measurement. So do scores before a forecast is available.
            internal EvidenceStep AgeOnly {get{return new EvidenceStep(Retain);}}
            internal EvidenceStep(double keep,double credit){
                if(credit==1){Retain=keep;Added=Squared=1;return;}
                Retain=Math.Pow(keep,credit);
                // Sum fractional geometric weights without subtracting
                // two nearly equal doubles when credit approaches zero.
                double speed=-Math.Log(keep),x=credit*speed;
                Added=x<1e-5?credit*(speed/(1-keep))*(1-x*(.5-x/6)):(1-Retain)/(1-keep);
                Squared=Added*(1+Retain)/(1+keep);
            }
        }
        struct Weight {
            double total,squares;
            internal bool Ready {get{return total>=1&&total*total>=6*squares;}}
            internal double Add(double credit){
                var step=new EvidenceStep(Keep,credit);
                total=step.Retain*total+step.Added;
                squares=step.Retain*step.Retain*squares+step.Squared;
                return step.Added/total;
            }
        }
        // Centered moments for initial load x, last signed relief z and
        // new signed relief y. Only the two slopes receive a ridge penalty.
        struct Fit {
            Weight samples,scored;
            double x,z,y,xx,xz,zz,xy,zy;
            double improvement,contrast;
            Estimates errors;
            Composition mix;
            internal Prediction? Predict(double load,double previous,double[] row){
                if(!samples.Ready)return null;
                double a=xx+Ridge,b=zz+Ridge,det=a*b-xz*xz;
                double dx=load-x,dz=previous-z;
                double both=y+((b*xy-xz*zy)*dx+(a*zy-xz*xy)*dz)/det;
                double influence=Life.Unit(improvement/(contrast+Ridge));
                var estimates=new Estimates(y,y+zy*dz/b,y+xy*dx/a,both,influence);
                return new Prediction{Expected=estimates,Influence=influence,PriorErrors=errors,
                    Comparable=scored.Ready,Mix=mix.Predict(row,estimates.Adaptive)};
            }
            internal void Learn(double load,double previous,double value,double credit,Prediction? frozen,double[] row){
                if(frozen.HasValue){
                    // Did adding the previous outcome help on forecasts
                    // issued earlier? Fit a bounded fraction of the extra
                    // prediction from those errors, before refitting either model.
                    var p=frozen.Value.Expected;
                    double rate=scored.Add(credit),extra=p.Both-p.Start;
                    improvement+=rate*((value-p.Start)*extra-improvement);
                    contrast+=rate*(extra*extra-contrast);
                    errors.Update(p.Errors(value),rate);
                }
                double k=samples.Add(credit),dx=load-x,dz=previous-z,dy=value-y;
                if(mix==null)mix=new Composition();
                mix.Add(row,value,k,credit,frozen.GetValueOrDefault().Mix);
                x+=k*dx;z+=k*dz;y+=k*dy;
                xx+=k*((1-k)*dx*dx-xx);zz+=k*((1-k)*dz*dz-zz);
                xz+=k*((1-k)*dx*dz-xz);
                xy+=k*((1-k)*dx*dy-xy);zy+=k*((1-k)*dz*dy-zy);
            }
        }

        readonly Fit[] fits=new Fit[SensoryCircuit.Channels];
        internal readonly OpposedLoad Balance=new OpposedLoad();
        internal readonly StressCourse Course=new StressCourse();
        int cue=-1;
        bool linked;
        double load,previous,at=double.NaN,opened;
        double[] distribution;
        internal Prediction? Pending {get;private set;}
        internal Reading? Latest {get;private set;}
        internal void Interrupt(){
            Balance.Interrupt();
            Course.Cancel();
            distribution=null;
            cue=-1;at=double.NaN;linked=false;previous=load=opened=0;Pending=null;Latest=null;
        }
        internal void Clear(){
            Interrupt();
            Balance.Clear();
            Course.Clear();
            Array.Clear(fits,0,fits.Length);
        }
        // The six drive values are the ones used for the subsequent
        // relief calculation. Discard the array immediately.
        internal void Open(int channel,double onset,double now,double[] drives,double courseStrength=1){
            if(cue>=0)Interrupt();
            if(channel<0||channel>=fits.Length||!SensoryTrace.Finite(onset)||!SensoryTrace.Finite(now)||
                onset>now||drives==null||drives.Length<6){Interrupt();return;}
            load=0;
            for(int i=0;i<6;i++){
                double v=drives[i];
                if(!(v>=0&&v<=1)){Interrupt();return;}
                load+=v*v;
            }
            // The cue might have started before the previous outcome was
            // available, even if its confirmation arrived afterwards.
            linked=onset-at>SensoryTrace.TimeTolerance;
            cue=channel;opened=now;
            distribution=linked?Composition.Capture(drives,load,previous):null;
            Pending=linked?fits[cue].Predict(load,previous,distribution):null;
            // The balance forecast needs no previous outcome, but an
            // overlapping episode would use evidence newer than the cue.
            if(linked||double.IsNaN(at)){
                Balance.Open(cue,drives);
                Course.Open(cue,now,courseStrength);
            }else{
                Balance.Interrupt();
                Course.Cancel();
            }
        }
        internal void Observe(double now,double relief,double credit,OpposedLoad.Shift? shift=null){
            if(cue<0||!SensoryTrace.Finite(now)||now<=opened||!SensoryTrace.Finite(relief)||
                !(credit>0&&credit<=1)){Interrupt();return;}
            double value=Math.Tanh(relief);
            if(linked||double.IsNaN(at))Balance.Observe(cue,now,relief,credit,shift);
            Course.Close(cue,now);
            Latest=null;
            if(linked){
                if(Pending.HasValue)Latest=new Reading{Before=Pending.Value,Value=value,At=now};
                fits[cue].Learn(load,previous,value,credit,Pending,distribution);
            }
            distribution=null;
            previous=value;at=now;cue=-1;Pending=null;
        }
    }
}
