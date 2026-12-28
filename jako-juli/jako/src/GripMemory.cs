using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    // A pressure mixture can use several neighbours. Colour predictions
    // and updates of one particular history need a unique match as well.
    internal struct GripMatch<T> where T:class
    {
        readonly double limit;
        double first,second;
        T closest;
        internal GripMatch(double mergeSquared){
            limit=first=second=mergeSquared;closest=null;
        }
        internal void Consider(T item,double distanceSquared){
            if(distanceSquared<first){
                second=first;first=distanceSquared;closest=item;
            }else if(distanceSquared<second)second=distanceSquared;
        }
        // Allow for roundoff when adding the squared pad differences.
        internal bool Ambiguous {get{return second<limit&&second-first<=limit*1e-12;}}
        internal T Unique {get{return Ambiguous?null:closest;}}
        // Fade at the boundary with a rival or with the edge of the field.
        internal double Separation {get{return Unique==null?0:1-first/second;}}
    }

    // One directed association per receiving foot. Inputs and outputs are
    // pad pressures per unit of foot load, with no station or object labels.
    public sealed class GripMemory
    {
        internal const int Pads=12;
        // Distances are measured across the twelve normalised pad signals.
        // A field collects nearby contacts and overlaps neighbouring fields.
        const double MergeSquared=Pads*.02*.02,RangeSquared=Pads*.04*.04;
        public sealed class Field
        {
            public long Samples;
            public double[] Centre=new double[Pads],Result=new double[Pads];
            public GripColour Colour;

            internal double DistanceSquared(double[] cue){
                double sum=0;
                for(int i=0;i<Pads;i++){
                    double d=cue[i]-Centre[i];
                    sum+=d*d;
                }
                return sum;
            }
            internal void Update(double[] cue,double[] observed){
                double rate=1.0/(1+Math.Min(15,Samples));
                for(int i=0;i<Pads;i++){
                    Centre[i]+=rate*(cue[i]-Centre[i]);
                    Result[i]+=rate*(observed[i]-Result[i]);
                }
                Samples++;
            }
        }
        public List<Field> Fields=new List<Field>();
        public List<GripSequence> Sequences=new List<GripSequence>();
        public bool ShouldSerializeSequences(){return Sequences.Count!=0;}
        public long Transfers;
        public double[] CueMean=new double[Pads],TouchMean=new double[Pads],CueVariance=new double[Pads];
        public double[] Weights=new double[Pads*Pads];

        // Outside the familiar range, trust less of the learned adjustment
        // to the current pressure. A 1% floor protects near-constant pads.
        double Familiarity(double[] cue){
            double peak=0;
            for(int i=0;i<Pads;i++){
                double dx=cue[i]-CueMean[i];
                peak=Math.Max(peak,dx*dx/(CueVariance[i]+.0001));
            }
            return 1/Math.Max(1,peak/9);
        }
        // Centre the shared linear links on the active pressure patterns.
        // Unrelated contacts cannot pull the local mean across surfaces.
        // Older records have aggregate statistics only. Retain their prior
        // in proportion to the number of transfers without a local field.
        bool Context(double[] cue,double trust,double[] deviation,double[] shift,out GripMatch<Field> match){
            double mass=0,peak=0;
            long unlocalised=Transfers;
            match=new GripMatch<Field>(MergeSquared);
            if(shift!=null)Array.Clear(shift,0,Pads);
            foreach(var field in Fields){
                unlocalised-=field.Samples;
                double distance=field.DistanceSquared(cue);
                match.Consider(field,distance);
                if(distance>=RangeSquared)continue;
                double proximity=1-distance/RangeSquared;
                peak=Math.Max(peak,proximity*proximity);
                double weight=proximity*proximity*proximity*Math.Min(8,field.Samples);
                mass+=weight;
                for(int i=0;i<Pads;i++){
                    deviation[i]+=weight*(cue[i]-field.Centre[i]);
                    if(shift!=null)shift[i]+=weight*(field.Result[i]-field.Centre[i]);
                }
            }
            double legacy=Transfers==0?0:(1-peak)*unlocalised/Transfers;
            double scale=mass>0?peak/mass:0;
            for(int i=0;i<Pads;i++){
                deviation[i]=scale*deviation[i]+legacy*(cue[i]-CueMean[i]);
                if(shift!=null)shift[i]=scale*shift[i]+legacy*trust*(TouchMean[i]-CueMean[i]);
            }
            return peak>0||legacy>0;
        }

        internal bool Forecast(double[] cue,double[] expected){
            bool linked;
            return Forecast(cue,expected,out linked);
        }
        internal bool Forecast(double[] cue,double[] expected,out bool linked){
            GripMatch<Field> match;
            return Forecast(cue,expected,out linked,out match);
        }
        internal bool Forecast(double[] cue,double[] expected,out bool linked,out GripMatch<Field> match){
            match=default(GripMatch<Field>);
            linked=false;
            if(Transfers==0)return false;
            double trust=Familiarity(cue);
            var deviation=new double[Pads];
            linked=Context(cue,trust,deviation,expected,out match);
            for(int j=0;j<Pads;j++){
                double adjust=-deviation[j];
                for(int i=0;i<Pads;i++)adjust+=Weights[j*Pads+i]*deviation[i];
                expected[j]=Life.Unit(cue[j]+expected[j]+trust*adjust);
            }
            return true;
        }

        // Score the forecast frozen at lift-off before either mean changes.
        // Centring keeps the pressure common to every grip out of the links.
        internal double Learn(double[] cue,double[] expected,double[] observed){
            Field field;
            return Learn(cue,expected,observed,out field);
        }
        internal double Learn(double[] cue,double[] expected,double[] observed,out Field nearest){
            double power=.01,error=0,trust=Familiarity(cue);
            var deviation=new double[Pads];
            GripMatch<Field> match;
            Context(cue,trust,deviation,null,out match);
            nearest=match.Unique;
            // Keep the measured error but never let list order train a
            // neighbour or turn this contact into a legacy observation.
            if(match.Ambiguous){
                for(int j=0;j<Pads;j++)error+=Math.Abs(observed[j]-expected[j]);
                return error/Pads;
            }
            for(int i=0;i<Pads;i++)power+=deviation[i]*deviation[i];
            if(Transfers>0)for(int j=0;j<Pads;j++){
                double residual=observed[j]-expected[j];
                error+=Math.Abs(residual);
                double gain=.30*trust*residual/power;
                for(int i=0;i<Pads;i++){
                    int k=j*Pads+i;
                    double w=Weights[k]+gain*deviation[i];
                    Weights[k]=Math.Max(-2,Math.Min(2,w));
                }
            }
            double rate=1.0/(1+Math.Min(31,Transfers));
            for(int i=0;i<Pads;i++){
                double dx=cue[i]-CueMean[i];
                CueVariance[i]=(1-rate)*(CueVariance[i]+rate*dx*dx);
                CueMean[i]+=rate*dx;
                TouchMean[i]+=rate*(observed[i]-TouchMean[i]);
            }
            if(Transfers<long.MaxValue){
                if(nearest==null){nearest=new Field();Fields.Add(nearest);}
                nearest.Update(cue,observed);
                Transfers++;
            }else nearest=null;
            return error/Pads;
        }

        internal static bool ValidMean(double[] a){return a!=null&&a.Length==Pads&&a.All(x=>x>=0&&x<=1);}
        internal bool Valid(){
            if(Fields==null||Sequences==null)return false;
            long remaining=Transfers;
            foreach(var field in Fields){
                if(field==null||field.Samples<=0||field.Samples>remaining||
                    !ValidMean(field.Centre)||!ValidMean(field.Result)||
                    field.Colour!=null&&!field.Colour.Valid(field.Samples))return false;
                remaining-=field.Samples;
            }
            // Sequence evidence is a subset of the local contacts. Older
            // aggregate-only transfers have no recoverable previous pattern.
            remaining=Transfers-remaining;
            foreach(var sequence in Sequences){
                if(sequence==null||!sequence.Valid(remaining))return false;
                remaining-=sequence.Samples;
            }
            return Transfers>=0&&ValidMean(CueMean)&&ValidMean(TouchMean)&&
                CueVariance!=null&&CueVariance.Length==Pads&&CueVariance.All(x=>x>=0&&x<=.250000001)&&
                Weights!=null&&Weights.Length==Pads*Pads&&Weights.All(x=>Math.Abs(x)<=2)&&
                (Transfers>0||CueMean.Concat(TouchMean).Concat(Weights).Concat(CueVariance).All(x=>x==0));
        }
    }

    // One uninterrupted release and return can supply at most one pair.
    // The pending cue and forecast live only in working memory.
    internal sealed class GripTransfer
    {
        readonly double[] cue=new double[GripMemory.Pads],forecast=new double[GripMemory.Pads];
        readonly double[] contact=new double[GripMemory.Pads];
        readonly double[] alternative=new double[GripMemory.Pads];
        readonly double[] previous=new double[GripMemory.Pads],reference=new double[GripMemory.Pads];
        readonly double[] sequence=new double[GripMemory.Pads],individual=new double[GripMemory.Pads];
        GripSequence scored;
        readonly double[] baseline=new double[GripMemory.Pads],joint=new double[GripMemory.Pads];
        GripContext candidate;
        GripColour predictedColour;
        GripTone? tone;
        LandingSupport support;
        DateTime consumed;
        double weight;
        bool armed,pending,predicted,recent;
        double started,heldAt;
        // A new eye pose can project the very same shared measurement again.
        // Keep only per-foot source clocks, outside the learned colour weights.
        readonly List<KeyValuePair<string,DateTime>> seenMeshes=new List<KeyValuePair<string,DateTime>>();
        bool ConsumeMesh(string session,DateTime at,DateTime utc){
            var sample=new KeyValuePair<string,DateTime>(session,at);
            for(int i=seenMeshes.Count-1;i>=0;i--){
                var previousMesh=seenMeshes[i];
                if(!CareReading.Recent(utc,previousMesh.Value,GripTone.Window))seenMeshes.RemoveAt(i);
                else if(session==previousMesh.Key){
                    if(at<=previousMesh.Value)return false;
                    seenMeshes[i]=sample;
                    return true;
                }
            }
            seenMeshes.Add(sample);
            return true;
        }
        internal void Clear(){armed=pending=predicted=recent=false;scored=null;tone=null;candidate=null;predictedColour=null;weight=0;}
        double Combined(int pad){return baseline[pad]+weight*(joint[pad]-baseline[pad]);}
        internal double? Expected(int pad){return pending&&predicted?(double?)Combined(pad):null;}

        static bool Bearing(FootPose foot){
            return foot.Lift==0&&foot.Grip>=1-1e-8&&foot.Load>=.001&&foot.Load<=1;
        }
        bool SameHold(FootPose foot,int index,double[] signals,bool returned){
            // During a sparse observation the stance foot can already be
            // in the next swing. Its unloaded position is not a slip.
            if(foot.Load==0)return returned;
            // Even the last frame of double support can reveal sliding.
            // Compare against lift-off, not against the preceding frame.
            return foot.Load>0&&foot.Load<=1&&foot.Grip>=1-1e-8&&foot.Grip<=1&&
                support.Holds(foot,signals,index*GripMemory.Pads);
        }
        static bool Read(double[] signals,int foot,double load,double[] result){
            double sum=0;
            for(int i=0;i<result.Length;i++){
                double x=signals[foot*GripMemory.Pads+i]/load;
                if(!(x>=0&&x<=1+1e-8))return false;
                result[i]=Life.Unit(x);sum+=result[i];
            }
            return sum>1e-8;
        }

        internal double? Observe(Bird bird,int index,BirdMotion pose,double[] signals,double now,DateTime utc){
            var memory=bird.Mind.Travel.Grips[index];
            var foot=pose.Feet[index];var opposite=pose.Feet[1-index];
            bool returned=Bearing(foot);
            if(pending&&(now-started>2||!SameHold(opposite,1-index,signals,returned)))Clear();
            if(returned){
                if(!Read(signals,index,foot.Load,contact)){Clear();return null;}
                armed=true;heldAt=now;
                if(!pending)return null;
                pending=false;
                double error=0;
                for(int k=0;k<GripMemory.Pads;k++)error+=Math.Abs(contact[k]-Combined(k));
                // Preserve an independent pressure-only baseline. Neither the
                // new image nor the response at touchdown can alter the cue.
                GripMemory.Field field;
                memory.Learn(cue,forecast,contact,out field);
                if(tone.HasValue&&field!=null){
                    if(field.Colour==null)field.Colour=new GripColour();
                    field.Colour.Learn(tone.Value,forecast,field.Colour==predictedColour?alternative:null,contact);
                }
                if(recent&&field!=null){
                    var group=GripSequence.Learn(memory.Sequences,previous,cue,reference,individual,contact,scored);
                    if(tone.HasValue&&group!=null){
                        if(group.Context==null)group.Context=new GripContext();
                        group.Context.Learn(tone.Value,baseline,candidate==group.Context?joint:null,contact);
                    }
                }
                scored=null;tone=null;candidate=null;predictedColour=null;weight=0;
                return predicted?(double?)(error/GripMemory.Pads):null;
            }
            if(!Bearing(opposite)||pending&&!Read(signals,1-index,opposite.Load,contact)){
                Clear();return null;
            }
            if(armed&&foot.Load==0&&foot.Lift>FootPose.TipPad&&foot.Grip<=.1){
                armed=false;
                if(!Read(signals,1-index,opposite.Load,cue))return null;
                // contact still holds this foot's last loaded reading. Copy it
                // before airborne support checks reuse the scratch buffer.
                recent=now-heldAt<=.25+SensoryTrace.TimeTolerance;
                if(recent)Array.Copy(contact,previous,GripMemory.Pads);
                support=new LandingSupport(opposite);
                started=now;pending=true;
                // No nearby evidence means the current foot is only a
                // reference. Never report that baseline as a learned hit.
                GripMatch<GripMemory.Field> match;
                memory.Forecast(cue,forecast,out predicted,out match);
                var field=match.Unique;
                var frame=bird.Mind.Vision.Spatial.Last;
                GripTone colour;DateTime meshAt;
                double colourWeight=0;
                tone=null;predictedColour=null;
                if(frame!=null&&frame.At>consumed&&
                    GripTone.Read(frame,utc,bird.Room,opposite,1-index,out colour,out meshAt)&&
                    (meshAt==DateTime.MinValue||ConsumeMesh(frame.MeshSession,meshAt,utc))){
                    consumed=frame.At;tone=colour;
                    if(field!=null&&field.Colour!=null){
                        predictedColour=field.Colour;
                        colourWeight=match.Separation*predictedColour.Predict(colour,forecast,alternative);
                    }
                }
                for(int k=0;k<GripMemory.Pads;k++)
                    reference[k]=forecast[k]+colourWeight*(alternative[k]-forecast[k]);
                double influence=0;
                var pair=default(GripMatch<GripSequence>);
                if(recent)GripSequence.Predict(memory.Sequences,previous,cue,sequence,out influence,out pair);
                var group=pair.Unique;
                if(!predicted)influence=0;
                // Compare the closest field's own pre-contact estimate with
                // the pressure/colour reference, even while its weight is zero.
                scored=predicted?group:null;
                if(scored!=null)Array.Copy(scored.Result,individual,GripMemory.Pads);
                for(int k=0;k<GripMemory.Pads;k++)
                    baseline[k]=reference[k]+influence*(sequence[k]-reference[k]);
                weight=0;candidate=null;
                if(predicted&&tone.HasValue&&group!=null&&group.Context!=null&&
                    group.Context.Forecast(tone.Value,joint,out weight)){
                    candidate=group.Context;
                    weight*=pair.Separation;
                }
            }
            return null;
        }
    }
}
