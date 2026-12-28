using System;
using System.Linq;
using System.Collections.Generic;

namespace Tunek
{
    // Competitive, bounded prototypes. Recruitment and attraction use only
    // independent visual encounters. Indices are stable across save/reload.
    public sealed class VisualUnit
    {
        public double[] Centre;
        public int Visits;
        internal double Distance(double[] input){return Distance(Centre,input);}
        internal static double Distance(double[] a,double[] b){
            double sum=0;
            for(int i=0;i<a.Length;i++){double d=a[i]-b[i];sum+=d*d;}
            return Math.Sqrt(sum);
        }
        internal void Adjust(double[] input){
            Visits=Math.Min(10000,Visits+1);
            for(int i=0;i<input.Length;i++)Centre[i]+=(input[i]-Centre[i])/Math.Min(24,Visits);
        }
    }
    // Paired measurements of one stable patch, grouped by the colour
    // identified independently in both. Opposite changes must recur in
    // the same channel. A constant drift cannot broaden a boundary.
    public sealed class HueVariation
    {
        [System.Xml.Serialization.XmlAttribute] public int Unit;
        [System.Xml.Serialization.XmlAttribute] public double Weight;
        public double[] Rise=new double[Appearance.Hues],Fall=new double[Appearance.Hues];
        const double Retain=.92;
        internal void Observe(double[] change){
            Weight=Retain*Weight+1;
            // Limit the influence of a rare large shift without changing
            // its direction or treating a stable patch as missing.
            double length=0;
            foreach(double d in change)length+=d*d;
            double gain=length>0?Math.Min(1,.25*VisualMap.HueRadius/Math.Sqrt(length)):1;
            for(int i=0;i<change.Length;i++){
                Rise[i]=Retain*Rise[i]+gain*Math.Max(0,change[i]);
                Fall[i]=Retain*Fall[i]+gain*Math.Max(0,-change[i]);
            }
        }
        internal double Scale(int i){
            return Weight<5?0:2*Math.Min(Rise[i],Fall[i])/(Weight+2);
        }
        internal bool Valid(List<VisualUnit> bank){
            if(Unit<0||Unit>=bank.Count||!(Weight>=1&&Weight<=1/(1-Retain)+1e-6&&Weight<=bank[Unit].Visits+1e-6)||
               Rise==null||Fall==null||Rise.Length!=Appearance.Hues||Fall.Length!=Appearance.Hues)return false;
            // Normalisation conserves chroma. The two sides of the
            // difference have equal mass, with a bounded total length.
            double plus=0,minus=0,norm=0;
            for(int i=0;i<Rise.Length;i++){
                if(!(Rise[i]>=0&&Fall[i]>=0))return false;
                plus+=Rise[i];minus+=Fall[i];
                norm+=(Rise[i]+Fall[i])*(Rise[i]+Fall[i]);
            }
            return Math.Sqrt(norm)<=.25*VisualMap.HueRadius*Weight+1e-6&&Math.Abs(plus-minus)<1e-6;
        }
    }

    public sealed class VisualMap
    {
        internal const int Aspect=80,Hue=Aspect+3,Shape=Hue+24,Width=Shape+32;
        internal const double HueRadius=.29;
        internal static int Band(int index){return index<Aspect?0:index<Hue?1:index<Shape?2:3;}
        internal static bool HasBand(double[] code,int band){
            if(band==0)return true;
            int start=band==1?Aspect:band==2?Hue:Shape,end=band==1?Hue:band==2?Shape:Width;
            for(int i=start;i<end;i++)if(code[i]>0)return true;
            return false;
        }
        public List<VisualUnit> Colours=new List<VisualUnit>(),Contours=new List<VisualUnit>();
        public List<HueVariation> Variation;
        public bool ShouldSerializeVariation(){return Variation!=null&&Variation.Count!=0;}
        static bool ValidBank(List<VisualUnit> bank,int size,int width,bool colour){
            return bank!=null&&bank.Count<=size&&bank.All(u=>u!=null&&u.Visits>0&&u.Visits<=10000&&
                u.Centre!=null&&u.Centre.Length==width&&u.Centre.All(v=>v>=0&&v<=1.000001)&&
                (!colour||Math.Abs(u.Centre.Sum()-1)<.000001));
        }
        internal bool Valid(){
            if(!ValidBank(Colours,Shape-Hue,Appearance.Hues,true)||!ValidBank(Contours,Width-Shape,Silhouette.Width,false))return false;
            if(Variation==null)return true;
            if(Variation.Count>Colours.Count)return false;
            uint seen=0;
            foreach(var v in Variation){
                if(v==null||!v.Valid(Colours)||(seen&(1u<<v.Unit))!=0)return false;
                seen|=1u<<v.Unit;
            }
            return true;
        }
        internal sealed class Capture {
            internal readonly int Colours,Contours;
            Dictionary<VisualUnit,List<double[]>> evidence;
            readonly VisualMap owner;
            Dictionary<int,double[]> changes;
            internal Capture(VisualMap map){owner=map;Colours=map.Colours.Count;Contours=map.Contours.Count;}
            internal void Change(int unit,double[] delta){
                if(changes==null)changes=new Dictionary<int,double[]>();
                // Multiple carriers in one scene cannot provide independent
                // samples of a local fluctuation. Leave this unit out.
                changes[unit]=changes.ContainsKey(unit)?null:delta;
            }
            internal void Record(VisualUnit unit,double[] sample){
                if(evidence==null)evidence=new Dictionary<VisualUnit,List<double[]>>();
                List<double[]> samples;
                if(!evidence.TryGetValue(unit,out samples))evidence[unit]=samples=new List<double[]>();
                samples.Add(sample);
            }
            internal void Commit(){
                if(changes!=null)foreach(var entry in changes)
                    if(entry.Value!=null)owner.RecordChange(entry.Key,entry.Value);
                if(evidence==null)return;
                foreach(var entry in evidence){
                    var unit=entry.Key;var samples=entry.Value;
                    if(samples.Count==1){unit.Adjust(samples[0]);continue;}
                    // The adaptation gain still accounts for every measured
                    // object, but simultaneous members have no temporal order.
                    double retain=1;
                    foreach(var sample in samples){
                        unit.Visits=Math.Min(10000,unit.Visits+1);
                        retain*=1-1.0/Math.Min(24,unit.Visits);
                    }
                    for(int i=0;i<unit.Centre.Length;i++){
                        double sum=0;foreach(var sample in samples)sum+=sample[i];
                        unit.Centre[i]+=(1-retain)*(sum/samples.Count-unit.Centre[i]);
                    }
                }
            }
        }
        void RecordChange(int unit,double[] delta){
            if(Variation==null)Variation=new List<HueVariation>();
            var history=Variation.Find(v=>v.Unit==unit);
            if(history==null){history=new HueVariation{Unit=unit};Variation.Add(history);}
            history.Observe(delta);
        }
        internal void MeasureChange(double[] code,RoomItem before,RoomItem current,Capture capture){
            int count=capture==null?Colours.Count:capture.Colours;
            for(int i=0;i<count;i++)if(code[Hue+i]==1){
                if(capture==null&&Colours[i].Visits<2)return;
                var previous=HueSpectrum(before.Attributes);var delta=HueSpectrum(current.Attributes);
                for(int j=0;j<delta.Length;j++)delta[j]-=previous[j];
                if(capture==null)RecordChange(i,delta);else capture.Change(i,delta);
                return;
            }
        }
        const int Novel=-1,Ambiguous=-2;
        const double TieFraction=.15;
        static int Nearest(List<VisualUnit> bank,int count,double[] signal,double radius){
            int winner=-1;double first=Double.PositiveInfinity,second=first;
            for(int i=0;i<count;i++){
                double distance=bank[i].Distance(signal);
                if(distance<first){second=first;first=distance;winner=i;}
                else second=Math.Min(second,distance);
            }
            if(first>radius)return Novel;
            return second-first<radius*TieFraction?Ambiguous:winner;
        }
        uint AmbiguousHues(double[] signal,int known){
            if(Nearest(Colours,known,signal,HueRadius)!=Ambiguous)return 0;
            uint mask=0;
            for(int i=0;i<known;i++)if(Colours[i].Distance(signal)<=HueRadius)mask|=1u<<i;
            return mask;
        }
        // A tie can still be informative for a word that covers both
        // alternatives. It is never a measured colour for learning.
        internal uint HueOptions(double[] stable,RoomItem before,RoomItem current,Capture capture){
            if((DominantPairs(stable)&DominantPairs(before.Attributes)&DominantPairs(current.Attributes))==0)return 0;
            int known=capture==null?Colours.Count:capture.Colours;
            var x=HueSpectrum(before.Attributes);var y=HueSpectrum(current.Attributes);
            var mean=new double[x.Length];
            for(int i=0;i<mean.Length;i++)mean[i]=.5*(x[i]+y[i]);
            uint mask=AmbiguousHues(mean,known);
            // A runner-up just outside the radius can trigger a tie with
            // only one in-range unit. That is not a bounded set of choices.
            if(mask==0||(mask&(mask-1))==0)return 0;
            if(mask==AmbiguousHues(x,known)&&mask==AmbiguousHues(y,known))return mask;
            return WithinVariation(x,y,mask,known)?mask:0;
        }
        // The midpoint alone can put a changing object near a boundary.
        // Require two established neighbours and support from BOTH of
        // their earlier histories. Never select one of them as the colour.
        bool WithinVariation(double[] x,double[] y,uint mask,int known){
            if(Variation==null||Variation.Count<2)return false;
            int a=-1,b=-1;
            for(int i=0;i<known;i++)if((mask&(1u<<i))!=0){
                if(a<0)a=i;else if(b<0)b=i;else return false;
                if(Colours[i].Distance(x)>HueRadius||Colours[i].Distance(y)>HueRadius)return false;
            }
            var first=Variation.Find(v=>v.Unit==a);var second=Variation.Find(v=>v.Unit==b);
            if(first==null||second==null)return false;
            double gap=Colours[a].Distance(Colours[b].Centre),shift=VisualUnit.Distance(x,y);
            if(shift<=0||shift>.25*gap)return false;
            // Allow at most one learned scale on either side of the
            // midpoint. Variation along the two colours cannot excuse
            // a new component in an unrelated receptor channel.
            double along=0,residual=0;
            for(int i=0;i<x.Length;i++){
                double scale=Math.Min(first.Scale(i),second.Scale(i));
                along+=Math.Abs(Colours[a].Centre[i]-Colours[b].Centre[i])*scale;
                double extra=Math.Max(0,Math.Abs(x[i]-y[i])-2*scale);
                residual+=extra*extra;
            }
            if(shift*gap>2*along||Math.Sqrt(residual)>HueRadius*TieFraction)return false;
            // A third prototype can intersect the segment between captures
            // without being in range at either endpoint or at the midpoint.
            for(int i=0;i<known;i++)if(i!=a&&i!=b){
                var centre=Colours[i].Centre;
                double dot=0,distance=0;
                for(int j=0;j<x.Length;j++)dot+=(centre[j]-x[j])*(y[j]-x[j]);
                double t=Life.Unit(dot/(shift*shift));
                for(int j=0;j<x.Length;j++){
                    double d=centre[j]-x[j]-t*(y[j]-x[j]);
                    distance+=d*d;
                }
                if(distance<=HueRadius*HueRadius)return false;
            }
            return true;
        }
        static int Project(List<VisualUnit> bank,int known,int capacity,double[] before,double[] after,double radius,bool adapt,Capture capture){
            int winner=Nearest(bank,known,before,radius);
            if(winner==Ambiguous||Nearest(bank,known,after,radius)!=winner)return -1;
            var mean=new double[before.Length];
            for(int i=0;i<mean.Length;i++)mean[i]=.5*(before[i]+after[i]);
            // Even two novel measurements can straddle a familiar prototype.
            if(Nearest(bank,known,mean,radius)!=winner)return -1;
            if(winner==Novel){
                // First corroborate the two measurements of this object. A
                // neighbour enrolled in this capture is not prior experience.
                if(!adapt||VisualUnit.Distance(before,after)>radius)return -1;
                if(known<bank.Count){
                    winner=Nearest(bank,bank.Count,before,radius);
                    if(winner==Ambiguous||Nearest(bank,bank.Count,after,radius)!=winner||Nearest(bank,bank.Count,mean,radius)!=winner)return -1;
                }
                if(winner==Novel){
                    if(bank.Count>=capacity)return -1;
                    bank.Add(new VisualUnit{Centre=mean,Visits=1});
                    return bank.Count-1;
                }
            }
            if(adapt){
                if(capture==null)bank[winner].Adjust(mean);
                else capture.Record(bank[winner],mean);
            }
            return winner;
        }
        static double[] HueSpectrum(double[] activity){
            var spectrum=new double[Appearance.Hues];double intensity=0;
            for(int i=0;i<spectrum.Length;i++)intensity+=activity[i];
            for(int i=0;i<spectrum.Length;i++)spectrum[i]=activity[i]/intensity;
            return spectrum;
        }
        // Bit i identifies two neighbouring hue channels that together
        // account for most of the measured chroma in this capture.
        static int DominantPairs(double[] activity){
            double total=0;
            for(int i=0;i<Appearance.Hues;i++)total+=activity[i];
            if(total<Appearance.MinimumChroma)return 0;
            int pairs=0;
            for(int i=0;i<Appearance.Hues;i++){
                if(activity[i]+activity[(i+1)%Appearance.Hues]>=.83*total)pairs|=1<<i;
            }
            return pairs;
        }
        internal static double[] ClassOnly(int kind){
            var code=new double[Width];code[kind]=1;return code;
        }
        internal double[] Encode(int kind,double[] stable,RoomItem before,RoomItem current,bool adapt,double[] learned=null,Capture capture=null){
            if(stable==null)return null;
            var code=ClassOnly(kind);
            // Taking channel minima can remove different secondary colours
            // from each capture and make a patterned surface seem uniform.
            if((DominantPairs(stable)&DominantPairs(before.Attributes)&DominantPairs(current.Attributes))!=0){
                // Normalize each observed surface before averaging. A dimmer
                // capture otherwise sets most of the channel-wise minima.
                bool learnHue=adapt&&(learned==null||!HasBand(learned,2));
                int hue=Project(Colours,capture==null?Colours.Count:capture.Colours,Shape-Hue,HueSpectrum(before.Attributes),HueSpectrum(current.Attributes),HueRadius,learnHue,capture);
                if(hue>=0)code[Hue+hue]=1;
            }
            if(before.Contour!=null&&current.Contour!=null){
                bool learnShape=adapt&&(learned==null||!HasBand(learned,3));
                int shape=Project(Contours,capture==null?Contours.Count:capture.Contours,Width-Shape,before.Contour,current.Contour,.029,learnShape,capture);
                if(shape>=0)code[Shape+shape]=1;
            }else if(before.Contour==null&&current.Contour==null){
                // Keep the coarser projection separate from the outline code.
                for(int j=0;j<3;j++)code[Aspect+j]=stable[Appearance.Hues+j];
            }
            return code;
        }
    }

    // One transient reference per camera series. Ordinal IDs distinguish
    // words heard in this field from a later, unrelated audio-only event.
    internal sealed class VisualHistory
    {
        const double ComparisonWindow=120;
        sealed class Sample {
            internal double At,Captured;
            internal object View;
            internal bool IncompleteSpeech;
            internal readonly HashSet<int> Mentions=new HashSet<int>();
            internal FeatureLayout Layout;
            internal readonly double[] Upper=new double[VisualMap.Width];
        }
        Sample last;
        readonly Dictionary<int,HueObservation> hues=new Dictionary<int,HueObservation>();
        internal HueObservation ExchangeHues(int word,HueObservation current){
            HueObservation previous;
            hues.TryGetValue(word,out previous);
            if(current.Seen==0)hues.Remove(word);else hues[word]=current;
            return previous;
        }
        bool NewView(VisualField current){
            return current.Captured>last.Captured&&(current.View==null||current.View!=last.View);
        }
        internal double[] Comparison(double at,int number,VisualField current=null){
            // Speech order determines whether this word was already heard.
            // Only the two frozen camera stamps determine the age of the
            // visual control, for both individual features and their layout.
            if(last==null||last.IncompleteSpeech||!(at>last.At)||last.Mentions.Contains(number))return null;
            if(current!=null&&(!NewView(current)||
                !VisualClock.By(current.Captured,last.Captured+ComparisonWindow)))return null;
            return last.Upper;
        }
        internal FeatureLayout SeparatedBefore(double at,int number,VisualField current){
            if(current==null||current.View==null||Comparison(at,number,current)==null||last.View==null)return null;
            return last.Layout;
        }
        internal void Record(VisualField field,double at,ReceptiveWindow words,bool independent,bool incompleteSpeech=false){
            if(last!=null&&at<last.At)return;
            if(independent&&(last==null||at>last.At&&NewView(field))){
                last=new Sample{At=at,Captured=field.Captured,View=field.View,IncompleteSpeech=incompleteSpeech};
                if(field.Evidence.Count>1)last.Layout=field.Layout;
                uint unresolved=field.UnresolvedHues();
                for(int i=1;i<last.Upper.Length;i++){
                    if(field.MayBeHidden(i,unresolved))last.Upper[i]=1;
                    else foreach(var code in field.Evidence.Values)last.Upper[i]=Math.Max(last.Upper[i],code[i]);
                }
            }
            // More speech during this same view can rule out a control.
            // It never supplies a second visual sample or extends the window.
            if(last==null||field.View==null||field.View!=last.View)return;
            last.IncompleteSpeech|=incompleteSpeech;
            foreach(var word in words.Active)last.Mentions.Add(word.Voice.Number);
            foreach(var word in words.Repeated)last.Mentions.Add(word.Voice.Number);
        }
    }

    // The scene has no target. Every stable object is represented, including
    // distractors. No decoded word, selected referent or action modifies it.
    internal sealed class VisualField
    {
        internal readonly Dictionary<int,double[]> Items;
        // Keep the original measurements for continuity checks. The subset
        // available to words is frozen at utterance time, before decoding.
        internal readonly Dictionary<int,double[]> Evidence;
        readonly VisualExample[] examples;
        internal readonly Dictionary<int,double[]> Legacy;
        internal readonly bool[] Measured=new bool[4];
        internal readonly bool[] Incomplete=new bool[4];
        internal Dictionary<int,uint> HueOptions;
        // A tie can rule out an older prototype. A colour first recruited
        // in this same view was never compared with the ambiguous patch.
        internal uint EstablishedHues=uint.MaxValue;
        internal uint PossibleHues(int kind){
            uint mask=Options(kind);
            return mask==0?uint.MaxValue:mask|~EstablishedHues;
        }
        // A tie cannot supply a colour. In a partially measured scene it
        // can still rule out an unrelated, previously tested hue. Any one
        // unreadable rival keeps all possibilities open. Recompute after
        // delayed captures have had a chance to invalidate the options.
        internal uint UnresolvedHues(){
            if(!Incomplete[2])return 0;
            if(!Measured[2]||HueOptions==null)return uint.MaxValue;
            uint unresolved=0;
            foreach(var item in Evidence){
                if(VisualMap.HasBand(item.Value,2))continue;
                unresolved|=PossibleHues(item.Key);
                if(unresolved==uint.MaxValue)break;
            }
            return unresolved;
        }
        internal bool MayBeHidden(int index,uint unresolved){
            int band=VisualMap.Band(index);
            return band==2?(unresolved&(1u<<(index-VisualMap.Hue)))!=0:Incomplete[band];
        }
        // A delayed capture from before speech may invalidate a tie.
        // No subsequent observation can supply a replacement here.
        internal void CheckOptions(int kind,uint current){
            if(Options(kind)==current||!HueOptions.Remove(kind))return;
            layout=null;measuredLayout=false;
        }
        internal uint Options(int kind){
            uint mask;
            return HueOptions!=null&&HueOptions.TryGetValue(kind,out mask)?mask:0;
        }
        internal VisualHistory History;
        FeatureLayout layout;
        bool measuredLayout;
        internal FeatureLayout Layout {
            get{
                if(!measuredLayout){layout=FeatureLayout.From(this);measuredLayout=true;}
                return layout;
            }
        }
        internal double Captured;
        internal object View;
        internal bool Refined(int kind,VisualExample current){
            return current!=null&&examples.Any(e=>e.Kind==kind&&current.Refines(e)&&Items[kind].SequenceEqual(e.Code));
        }
        internal bool DisputedColour(int kind){
            return Items!=Evidence&&VisualMap.HasBand(Items[kind],2)&&!VisualMap.HasBand(Evidence[kind],2);
        }
        internal VisualField(Dictionary<int,double[]> items,Dictionary<int,double[]> legacy,VisualExample[] examples,Dictionary<int,double[]> evidence=null){
            Items=items;Legacy=legacy;this.examples=examples;Evidence=evidence??items;
            foreach(var vector in Evidence.Values)for(int i=0;i<Measured.Length;i++){
                if(VisualMap.HasBand(vector,i))Measured[i]=true;
                else Incomplete[i]=true;
            }
        }
        internal bool Consume(){
            if(!examples.Any(e=>!e.Consumed))return false;
            foreach(var e in examples)e.Consumed=true;
            return true;
        }
    }

    // Optional for older memories and for scenes without mixed visibility.
    // Samples advances only on determinate observations. Observed and Missing
    // share the clock of all independent scenes, including full occlusion.
    public sealed class VisualCoverage
    {
        internal const int Count=VisualMap.Width-VisualMap.Aspect;
        public double[] Samples=new double[Count],Missing=new double[Count];
        public double[] Observed;
    }

    public sealed partial class VisualLinks
    {
        public VisualCoverage Coverage;
        public double[] Exposure=new double[4];
        internal double Mass {get{return Exposure[0];}}
        public double[] Support=new double[VisualMap.Width];
        // Overlap with the preceding independent comparison, on the word's
        // clock. Optional for old memories and words without a comparison.
        [System.Xml.Serialization.XmlAttribute] public double[] Shared;
        // Cancel opposing votes to estimate how much evidence cannot be
        // attributed to a single object class. Tied locations cast no vote.
        public byte[] Owner=new byte[VisualMap.Width-VisualMap.Aspect];
        public double[] Balance=new double[VisualMap.Width-VisualMap.Aspect];
        public double[] Located=new double[VisualMap.Width-VisualMap.Aspect];
        internal double Samples(int index){
            return index<VisualMap.Aspect||Coverage==null?Exposure[VisualMap.Band(index)]:
                Coverage.Samples[index-VisualMap.Aspect];
        }
        // Pre-existing records do not contain the order of missing scenes.
        // Carry their previous estimate forward once, without inventing samples.
        double PriorObserved(int j){
            double count=Coverage.Samples[j];
            return count==0?0:Support[VisualMap.Aspect+j]/count*Math.Max(0,Mass-Coverage.Missing[j]);
        }
        // Bound the same weighted history on both sides. Multiplying a
        // measured-only rate by recent coverage can exceed the bound obtained
        // even if every unknown observation were resolved against the claim.
        double Rate(int index,bool background){
            double count=Samples(index);
            if(count==0)return background?1:0;
            int j=index-VisualMap.Aspect;
            if(Coverage==null||j<0)return Support[index]/count;
            double seen=Coverage.Observed==null?PriorObserved(j):Coverage.Observed[j];
            return (seen+(background?Coverage.Missing[j]:0))/Mass;
        }
        internal void Observe(VisualField field,double[] previous=null,VisualLinks background=null,VisualMap map=null,int word=0,double at=-1){
            const double decay=.96;
            uint unresolved=field.UnresolvedHues();
            if(background!=null&&map!=null)BeforeOcclusion(field,background,map,unresolved);
            if(map!=null)ObserveAlternations(field,word,map,unresolved,decay);
            ObserveConjunctions(field,previous==null||field.History==null?null:
                field.History.SeparatedBefore(at,word,field),decay);
            if(Coverage==null)for(int band=1;band<Exposure.Length;band++){
                bool partial=field.Incomplete[band]&&(field.Measured[band]||Exposure[band]>0);
                bool previouslyAbsent=field.Measured[band]&&Exposure[band]<Mass;
                if(!partial&&!previouslyAbsent)continue;
                Coverage=new VisualCoverage();
                for(int j=0;j<VisualCoverage.Count;j++){
                    Coverage.Samples[j]=Exposure[VisualMap.Band(VisualMap.Aspect+j)];
                    Coverage.Missing[j]=Math.Max(0,Mass-Coverage.Samples[j]);
                }
                break;
            }
            if(Coverage!=null&&Coverage.Observed==null){
                Coverage.Observed=new double[VisualCoverage.Count];
                for(int j=0;j<VisualCoverage.Count;j++)Coverage.Observed[j]=PriorObserved(j);
            }
            // A frame without a usable contour says nothing about how often
            // a shape accompanies the word. Each modality has its own clock.
            for(int i=0;i<Exposure.Length;i++)if(field.Measured[i])Exposure[i]=decay*Exposure[i]+1;
            for(int i=1;i<Support.Length;i++){
                int band=VisualMap.Band(i),j=i-VisualMap.Aspect;
                if(Shared!=null)Shared[i]*=decay;
                if(Coverage!=null&&j>=0)Coverage.Observed[j]*=decay;
                if(!field.Measured[band]){
                    if(Coverage!=null&&j>=0)Coverage.Missing[j]=decay*Coverage.Missing[j]+1;
                    continue;
                }
                double high=0,second=0;int owner=0;
                foreach(var item in field.Evidence){
                    double activity=item.Value[i];
                    if(activity>high){second=high;high=activity;owner=item.Key;}
                    else second=Math.Max(second,activity);
                }
                bool uncertain=field.MayBeHidden(i,unresolved);
                if(j>=0&&Coverage!=null){
                    // A visible maximum is certain even if another object
                    // is occluded. A lower value could still be exceeded.
                    bool missing=uncertain&&high<1;
                    Coverage.Missing[j]=decay*Coverage.Missing[j]+(missing?1:0);
                    if(missing)continue;
                    Coverage.Observed[j]+=high;
                    Coverage.Samples[j]=decay*Coverage.Samples[j]+1;
                }
                Support[i]=decay*Support[i]+high;
                if(previous!=null&&background!=null&&high>0&&previous[i]>0){
                    if(Shared==null)Shared=new double[VisualMap.Width];
                    // Two adjacent sightings can both be unusual in the room.
                    // Their order alone must not erase that distinction.
                    Shared[i]+=Math.Min(Math.Min(high,previous[i]),background.Rate(i,true));
                }
                if(j<0)continue;
                // Seeing the maximum proves presence. An unreadable rival
                // could still tie it, so this observation cannot distinguish
                // a unique carrier. Keep prior location evidence intact.
                // Two visible maxima already establish a tie.
                if(uncertain&&second<high)continue;
                // One scene contributes at most one sample of each property.
                double credit=high-second;
                Located[j]=decay*Located[j]+credit;
                UpdateCarrier(ref Owner[j],ref Balance[j],owner,credit,decay);
            }
            if(background!=null)ObserveAgreements(field,decay,unresolved);
        }
        internal static void UpdateCarrier(ref byte owner,ref double balance,int kind,double credit,double decay){
            balance=decay*balance+(kind==owner?credit:-credit);
            if(balance<0){balance=-balance;owner=(byte)kind;}
        }
        internal double Tuning(VisualLinks background,out int channel){
            int other;
            return Tuning(background,null,out channel,out other);
        }
        double SingleScore(VisualLinks background,int i){
            if(Samples(i)<3.5||background.Samples(i)<5)return 0;
            double hit=Rate(i,false);
            // A rare word must not acquire contrast solely because the
            // room changed faster than that word was heard again.
            return hit*Math.Max(0,hit-Background(background,i));
        }
        internal double Tuning(VisualLinks background,VisualMap map,out int channel,out int other){
            channel=other=-1;
            if(Mass<3.5||background.Mass<5)return 0;
            double best=0,next=0;
            for(int i=1;i<Support.Length;i++){
                double score=SingleScore(background,i);
                if(score>best){next=best;best=score;channel=i;}
                else next=Math.Max(next,score);
            }
            if(map!=null&&Alternations!=null)foreach(var pair in Alternations){
                double score=CombinedScore(background,map,pair);
                if(score>best){next=best;best=score;channel=pair.Low;other=pair.High;}
                else if(other>=0)next=Math.Max(next,score);
            }
            if(channel<0||channel>=VisualMap.Aspect&&!Diverse(channel))return 0;
            if(other<0)next=CompetingReading(background,channel,next);
            double samples=other<0?Samples(channel):Mass;
            return best*Life.Unit((best-next-.04)/.17)*samples/(samples+3);
        }
        internal bool Valid(VisualMap map){
            int n=VisualMap.Width-VisualMap.Aspect;
            if(Exposure==null||Exposure.Length!=4||Exposure.Any(x=>!(x>=0&&x<=25.000001&&x<=Mass+.000001))||
                Support==null||Support.Length!=VisualMap.Width||Support[0]!=0||
                Shared!=null&&(Shared.Length!=VisualMap.Width||Shared[0]!=0)||
                Owner==null||Owner.Length!=n||Balance==null||Balance.Length!=n||Located==null||Located.Length!=n||
                !ValidAlternations(map)||!ValidConjunctions(map)||!ValidAgreements(map))return false;
            if(Coverage!=null&&(Coverage.Samples==null||Coverage.Samples.Length!=n||
                Coverage.Missing==null||Coverage.Missing.Length!=n||
                Shared!=null&&Coverage.Observed==null||
                Coverage.Observed!=null&&Coverage.Observed.Length!=n))return false;
            for(int i=1;i<Support.Length;i++){
                double available=Exposure[VisualMap.Band(i)],samples=Samples(i);
                if(!(samples>=0&&samples<=available+.000001&&Support[i]>=0&&Support[i]<=samples+.000001))return false;
                if(Shared!=null&&!(Shared[i]>=0&&Shared[i]<=Support[i]+.000001))return false;
                if((i>=VisualMap.Hue+map.Colours.Count&&i<VisualMap.Shape||i>=VisualMap.Shape+map.Contours.Count)&&Support[i]!=0)return false;
                int j=i-VisualMap.Aspect;if(j<0)continue;
                if(Coverage!=null&&!(Coverage.Missing[j]>=0&&Coverage.Missing[j]<=Mass+.000001&&
                    Coverage.Missing[j]+samples>=Mass-.000001))return false;
                if(Coverage!=null&&Coverage.Observed!=null){
                    double seen=Coverage.Observed[j],known=Mass-Coverage.Missing[j];
                    if(!(seen>=0&&seen<=known+.000001&&seen<=Support[i]+.000001&&
                        (Shared==null||Shared[i]<=seen+.000001)&&
                        known-seen<=samples-Support[i]+.000001))return false;
                }
                if(Owner[j]>=80||Balance[j]>0&&Owner[j]==0||
                    !(Balance[j]>=0&&Balance[j]<=Located[j]+.000001&&Located[j]<=Support[i]+.000001))return false;
            }
            return true;
        }
    }
}
