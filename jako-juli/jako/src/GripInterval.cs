using System;
using System.Xml.Serialization;

namespace Tunek
{
    // One example per sustained two-foot landing. Persist interval and
    // pressure statistics and prospective scores, never individual samples.
    public sealed class GripInterval
    {
        [XmlAttribute] public long Landings;
        [XmlAttribute] public double Closing,Delay;
        public PairedForecastScore Tempo=new PairedForecastScore();
        public GripLoadTiming Pressure;
        public GripCoordination Coordination;

        internal struct Trial
        {
            internal double Mean,Scaled,ByPressure;
            internal double? Share;
            internal bool UseTempo,UsePressure;
            internal GripCoordination.Trial Pair;
            internal double Reference {get{return UseTempo?Scaled:Mean;}}
            internal double Single {get{return UsePressure?ByPressure:Reference;}}
            internal double Expected {get{return Pair.Trusted?Pair.Joint:Single;}}
        }
        internal Trial Predict(double closing,double? share=null){
            var trial=new Trial{Share=share};
            if(Landings<4)return trial;
            trial.Mean=Delay;
            double ratio=closing/Closing;
            if(ratio>=.5&&ratio<=2&&Delay*ratio<=1.5){
                trial.Scaled=Delay*ratio;
                trial.UseTempo=Tempo.Useful;
            }
            if(Pressure!=null&&share.HasValue){
                trial.ByPressure=Pressure.Forecast(share.Value);
                trial.UsePressure=trial.ByPressure>0&&Pressure.Gain.Useful;
                if(Coordination!=null)trial.Pair=Coordination.Predict(closing,share.Value);
            }
            return trial;
        }
        internal void Complete(Trial trial,double closing,double delay){
            if(!(closing>0&&delay>0&&closing+delay<=1.5))return;
            if(trial.Share>0&&trial.Share<1){
                if(Coordination==null)Coordination=new GripCoordination();
                Coordination.Learn(trial,closing,delay);
                if(Pressure==null)Pressure=new GripLoadTiming();
                Pressure.Learn(trial,delay);
            }
            if(trial.Scaled>0){
                // Both predictions were frozen before the second foot closed.
                double mean=Math.Abs(trial.Mean-delay),scaled=Math.Abs(trial.Scaled-delay);
                Tempo.Record((mean-scaled)/1.5);
            }else if(Tempo.Checks>0){
                Tempo.Record(null);
                if(Tempo.Checks<1e-10)Tempo=new PairedForecastScore();
            }
            double rate=1.0/(1+Math.Min(23,Landings));
            Closing+=rate*(closing-Closing);
            Delay+=rate*(delay-Delay);
            if(Landings<long.MaxValue)Landings++;
        }
        internal bool Valid(){
            return Landings>0&&Closing>0&&Delay>0&&Closing+Delay<=1.5+1e-10&&
                (Pressure==null||Pressure.Valid(Landings))&&
                (Coordination==null||Pressure!=null&&Coordination.Valid(Pressure.Pairs))&&
                Tempo!=null&&Tempo.ValidScore(Math.Min(20,Math.Max(0,Landings-4)))&&
                (Landings>4||Tempo.Checks==0)&&
                Tempo.GapSecond<=Tempo.Checks+1e-10&&Tempo.WeightSquares<=Tempo.Checks*Tempo.Checks+1e-10;
        }
    }

    // Local to the sensor stream. No destination, identity, animation
    // phase, scheduled duration or motor command enters this observation.
    internal sealed class GripIntervalTrace
    {
        const double Early=.25,Middle=.65,Closed=.90,Hold=.050;
        struct Sample
        {
            internal double Grip,Load,Lift,Pressure;
            internal bool Opposed;
            internal bool Valid {get{return Grip>=0&&Grip<=1&&Load>=0&&Load<=1&&Lift>=0&&SensoryTrace.Finite(Lift);}}
            internal bool Free {get{return Load==0&&Lift>FootPose.TipPad;}}
            internal bool Same(Sample b){return Grip==b.Grip&&Load==b.Load&&Lift==b.Lift&&Opposed==b.Opposed;}
            internal Sample(FootPose foot,double[] pads,int offset){
                Grip=foot.Grip;Load=foot.Load;Lift=foot.Lift;
                double front=Sum(pads,offset),back=Sum(pads,offset+6);
                Opposed=Load>=.01&&Lift==0&&LandingSupport.Bearing(foot,pads,offset)&&front>1e-8&&back>1e-8;
                Pressure=Opposed?front+back:0;
            }
            static double Sum(double[] pads,int offset){
                double sum=0;
                for(int i=offset;i<offset+6;i++)sum+=pads[i];
                return sum;
            }
        }
        readonly Sample[] previous=new Sample[2],current=new Sample[2];
        readonly LandingSupport[] support=new LandingSupport[2];
        double last,early,middle=-1,settled=-1,firstFirm;
        bool seen,air,ambiguousPressure;
        double forecastAt;
        int lead=-1;
        GripInterval.Trial trial;
        internal double? LastDelay {get;private set;}
        internal double? LastEstimate {get;private set;}
        internal bool LastUsedPressure {get;private set;}
        internal bool LastUsedBoth {get;private set;}
        internal double? Remaining(double now){
            if(!seen||middle<0||settled>=0||trial.Expected<=0||now<last||
                now-last>PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance)return null;
            double left=trial.Expected-(now-middle);
            return left>0?(double?)left:null;
        }
        void Disarm(){
            air=ambiguousPressure=false;lead=-1;early=middle=settled=-1;
            trial=default(GripInterval.Trial);
        }
        internal void Clear(){
            Disarm();seen=false;LastDelay=LastEstimate=null;LastUsedPressure=LastUsedBoth=false;
        }
        double Crossing(int foot,double level,double now){
            double start=previous[foot].Grip;
            return last+(now-last)*(level-start)/(current[foot].Grip-start);
        }
        double? LoadShare(){
            // Interpolate pressures before dividing, at the same flexion
            // across sampling rates. Never bridge the onset of a contact.
            if(ambiguousPressure||!current[0].Opposed||!current[1].Opposed)return null;
            double a=current[lead].Pressure,b=current[1-lead].Pressure;
            if(current[lead].Grip>Middle){
                if(!previous[0].Opposed||!previous[1].Opposed)return null;
                double back=(current[lead].Grip-Middle)/(current[lead].Grip-previous[lead].Grip);
                a+=back*(previous[lead].Pressure-a);
                b+=back*(previous[1-lead].Pressure-b);
            }
            return b/(a+b);
        }
        internal void Observe(TravelLearning memory,BirdMotion pose,double[] pads,double now){
            for(int i=0;i<2;i++){
                current[i]=new Sample(pose.Feet[i],pads,i*GripMemory.Pads);
                if(!current[i].Valid){Clear();return;}
            }
            if(seen&&now==last){
                for(int i=0;i<2;i++){
                    if(!previous[i].Same(current[i])||air&&current[i].Opposed&&
                        !support[i].Holds(pose.Feet[i],pads,i*GripMemory.Pads)){Clear();break;}
                    // A revised pressure amplitude can invalidate this cue
                    // without changing the independently timed toe closure.
                    if(air&&(middle<0||forecastAt==now)&&previous[i].Pressure!=current[i].Pressure){
                        ambiguousPressure=true;
                        trial.Share=null;trial.UsePressure=false;
                        trial.Pair=default(GripCoordination.Trial);
                    }
                }
                return;
            }
            if(!SensoryTrace.Finite(now)){Clear();return;}
            if(seen&&(now<last||now-last>PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance))Clear();
            if(current[0].Free&&current[1].Free){
                Disarm();air=true;LastDelay=LastEstimate=null;LastUsedPressure=LastUsedBoth=false;
            }else if(air)Advance(memory,pose,pads,now);
            previous[0]=current[0];previous[1]=current[1];last=now;seen=true;
        }
        void Advance(TravelLearning memory,BirdMotion pose,double[] pads,double now){
            for(int i=0;i<2;i++){
                var s=current[i];
                if(s.Grip>=Closed&&!s.Opposed){Disarm();return;}
                if(previous[i].Opposed){
                    if(!s.Opposed||s.Grip<previous[i].Grip||
                        !support[i].Holds(pose.Feet[i],pads,i*GripMemory.Pads)){Disarm();return;}
                }else if(s.Opposed)support[i]=new LandingSupport(pose.Feet[i]);
            }
            if(lead<0){
                bool a=current[0].Grip>=Early,b=current[1].Grip>=Early;
                if(!a&&!b)return;
                lead=a?0:1;
                // Missing the leading foot or the whole cue in one frame
                // leaves no evidence for a speed measured during closure.
                if(a==b||!current[lead].Opposed||previous[lead].Grip>=Early||
                    current[lead].Grip>=Middle){Disarm();return;}
                early=Crossing(lead,Early,now);
            }
            if(now-early>1.5){Disarm();return;}
            if(middle<0&&current[lead].Grip>=Middle){
                if(current[1-lead].Grip>=Closed){Disarm();return;}
                middle=Crossing(lead,Middle,now);
                if(!(middle>early)){Disarm();return;}
                forecastAt=now;
                double? share=LoadShare();
                trial=memory.GripTiming==null?new GripInterval.Trial{Share=share}:
                    memory.GripTiming.Predict(middle-early,share);
            }
            if(middle<0||current[0].Grip<Closed||current[1].Grip<Closed)return;
            if(settled<0){
                firstFirm=now;
                settled=Math.Max(CrossingOrBefore(0,now),CrossingOrBefore(1,now));
                if(settled<=middle)Disarm();
                return;
            }
            if(now-firstFirm+SensoryTrace.TimeTolerance<Hold)return;
            if(memory.GripTiming==null)memory.GripTiming=new GripInterval();
            memory.GripTiming.Complete(trial,middle-early,settled-middle);
            LastDelay=settled-middle;
            LastUsedBoth=trial.Pair.Trusted;
            LastUsedPressure=trial.UsePressure||LastUsedBoth;
            if(trial.Expected>0)LastEstimate=trial.Expected;
            Disarm();
        }
        double CrossingOrBefore(int i,double now){
            return previous[i].Grip>=Closed?last:Crossing(i,Closed,now);
        }
    }
}
