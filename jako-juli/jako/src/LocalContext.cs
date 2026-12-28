using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Predict the difference in a cue between two nearby speech windows,
    // one with this word and one without it. Score with the opposite order
    // before learning the outcome. A fixed sequence alone cannot qualify.
    public sealed class LocalContext
    {
        public sealed class Direction
        {
            [XmlAttribute] public long WithOnly,WithoutOnly,Both,Neither;
            [XmlAttribute] public double Gain,Recent,RecentGain;
            internal long Count {get{return WithOnly+WithoutOnly+Both+Neither;}}
            internal double Mean {get{return (WithOnly-WithoutOnly)/(Count+2.0);}}
            internal double Short {get{return Recent*Count/(Count+2.0);}}
            internal bool SubsetOf(Direction all){
                return WithOnly<=all.WithOnly&&WithoutOnly<=all.WithoutOnly&&Both<=all.Both&&Neither<=all.Neither;
            }
            internal bool Valid(long max){
                return WithOnly>=0&&WithOnly<=max&&WithoutOnly>=0&&WithoutOnly<=max&&
                    Both>=0&&Both<=max&&Neither>=0&&Neither<=max&&Count<=max&&
                    Gain>=-3&&Gain<=1&&RecentGain>=-3&&RecentGain<=1&&Recent>=-1&&Recent<=1&&
                    (Count>5||Math.Abs(Recent*Count-WithOnly+WithoutOnly)<1e-8)&&
                    (Count!=0||Gain==0&&RecentGain==0&&Recent==0);
            }
            internal void Observe(bool seen,bool background,Direction previous){
                double target=(seen?1:0)-(background?1:0);
                double gain=previous.Mean*(2*target-previous.Mean);
                double shortGain=previous.Short*(2*target-previous.Short);
                if(seen){if(background)Both++;else WithOnly++;}
                else if(background)WithoutOnly++;else Neither++;
                Recent+=(target-Recent)/Math.Min(5L,Count);
                Gain+=(gain-Gain)/Math.Min(6L,Count);
                RecentGain+=(shortGain-RecentGain)/Math.Min(6L,Count);
            }
        }
        public Direction First=new Direction(),Second=new Direction();
        internal const int Minimum=3;
        internal bool BothOrders {get{return First.Count>=Minimum&&Second.Count>=Minimum;}}
        internal bool SubsetOf(LocalContext all){
            return all!=null&&First.SubsetOf(all.First)&&Second.SubsetOf(all.Second);
        }
        internal void Observe(bool earlier,bool seen,bool background){
            (earlier?First:Second).Observe(seen,background,earlier?Second:First);
        }
        // Signed predictive contrast. It cannot select a word or an action.
        [XmlIgnore] public double Contrast {get{
            if(!BothOrders)return 0;
            // A shorter history can replace a stale association only after
            // beating both the stable estimate and zero in both orders.
            if(First.RecentGain>Math.Max(0,First.Gain)&&Second.RecentGain>Math.Max(0,Second.Gain)&&
               First.Short*Second.Short>0)return (First.Short+Second.Short)*.5;
            if(First.Gain<=0||Second.Gain<=0||First.Mean*Second.Mean<=0)return 0;
            return (First.WithOnly-First.WithoutOnly+Second.WithOnly-Second.WithoutOnly)/(First.Count+Second.Count+4.0);
        }}
        internal bool Valid(long hits,long active,long background,long other){
            if(First==null||Second==null||!First.Valid(active)||!Second.Valid(active))return false;
            long total=First.Count+Second.Count;
            long seen=First.WithOnly+Second.WithOnly+First.Both+Second.Both;
            long control=First.WithoutOnly+Second.WithoutOnly+First.Both+Second.Both;
            return total>0&&seen<hits&&total-seen<=active-hits&&control<=background&&
                total-control<=other-background&&(First.Count>0&&Second.Count>0||
                    First.Gain==0&&Second.Gain==0&&First.RecentGain==0&&Second.RecentGain==0);
        }
    }

    // Estimate a cue difference when only one decoded word changes.
    // Exact matches can be sparse. Fit the contribution of the broader
    // estimate by discounted least squares on earlier matched pairs only.
    public sealed class MatchedContext
    {
        public LocalContext Pairs=new LocalContext();
        [XmlAttribute] public long Probes;
        [XmlAttribute] public double Cross,Spread;
        const double Retain=15.0/16;
        internal double Forecast(LocalContext all){
            double exact=Pairs.Contrast;
            // Unit regularization starts at the matched estimate. Neither
            // extrapolate beyond the two forecasts nor count a pair twice.
            double share=Math.Min(1,Math.Max(0,Cross/(1+Spread)));
            return exact+share*(all.Contrast-exact);
        }
        internal void Observe(LocalContext all,bool earlier,bool seen,bool background){
            if(Pairs.BothOrders){
                double exact=Pairs.Contrast,delta=all.Contrast-exact;
                double outcome=(seen?1:0)-(background?1:0);
                Cross=Retain*Cross+delta*(outcome-exact);
                Spread=Retain*Spread+delta*delta;
                Probes++;
            }
            Pairs.Observe(earlier,seen,background);
        }
        internal bool Valid(LocalContext all,long hits,long active,long background,long other){
            if(Pairs==null||!Pairs.Valid(hits,active,background,other)||!Pairs.SubsetOf(all))return false;
            if(!Pairs.BothOrders)return Probes==0&&Cross==0&&Spread==0;
            long first=Pairs.First.Count,second=Pairs.Second.Count;
            if(Probes<Math.Min(first,second)-LocalContext.Minimum||Probes>first+second-2*LocalContext.Minimum)return false;
            if(Probes==0||Spread==0)return Cross==0&&Spread==0;
            // Both the residual and the difference of two forecasts are
            // bounded by two. Apply Cauchy-Schwarz with the same discount.
            double limit=4*(1-Math.Pow(Retain,Probes))/(1-Retain);
            return Spread>0&&Spread<=limit+1e-10&&Cross*Cross<=limit*Spread+1e-10;
        }
    }

    // Does an existing word/cue contrast survive a complete change of
    // companions? Each order learns an attenuation from the other order.
    // The target is the signed cue difference, in [-1,1]. No speech,
    // companion numbers or sentence patterns are part of these totals.
    public sealed class ContextTransfer
    {
        // Same word and cue, one presentation order. Score the two fits on
        // the next independent pair before either one sees its outcome.
        public sealed class RecentFit
        {
            const double Keep=1-1.0/ReceptiveTrend.Span;
            [XmlAttribute] public long Count;
            [XmlAttribute] public double Energy,Cross,Gap,GapSecond;
            // Bound the fit where almost no predictive signal was measured.
            internal double Scale {get{return Life.Unit(Cross/Math.Max(1,Energy));}}
            static double Mass(long n,double factor){return (1-Math.Pow(factor,n))/(1-factor);}
            internal double Mix(double lifetime){
                if(Count<4||Gap<=0)return lifetime;
                long scores=Count-1;
                double supported=OutcomeCalibration.PairedAdvantage(
                    Mass(scores,Keep),Mass(scores,Keep*Keep),Gap,GapSecond);
                // Only the share of the measured advantage left after the
                // paired error allowance can displace the lifetime fit.
                return lifetime+Life.Unit(supported/Gap)*(Scale-lifetime);
            }
            internal void Observe(double prediction,double outcome,double lifetime){
                if(Count>0){
                    double a=lifetime*prediction-outcome,b=Scale*prediction-outcome;
                    double gap=a*a-b*b;
                    Gap=Keep*Gap+gap;
                    GapSecond=Keep*GapSecond+gap*gap;
                }
                Energy=Keep*Energy+prediction*prediction;
                Cross=Keep*Cross+prediction*outcome;
                Count++;
            }
            internal bool Valid(TransferOrder all){
                if(Count<1||Count>all.Count)return false;
                double mass=Mass(Count,Keep),scores=Mass(Count-1,Keep);
                // Each outcome has magnitude at most one. Recent evidence
                // and the remaining lifetime evidence must both be feasible.
                double rest=all.Energy-Energy,missing=all.Count-mass;
                if(!(Energy>=0&&Energy<=mass+1e-10&&rest>=-1e-10&&rest<=missing+1e-10))return false;
                double residual=all.Cross-Cross;
                // Two attenuations of the same prediction can differ in
                // squared error by at most three. The first pair has no score.
                return Cross*Cross<=mass*Energy+1e-10&&
                    residual*residual<=Math.Max(0,rest)*missing+1e-9*Math.Max(1,all.Count)&&
                    GapSecond>=0&&GapSecond<=9*scores+1e-10&&Gap*Gap<=scores*GapSecond+1e-10&&
                    (Count!=1||Gap==0&&GapSecond==0)&&(Count!=2||Math.Abs(Gap*Gap-GapSecond)<1e-10);
            }
        }
        public sealed class TransferOrder
        {
            [XmlAttribute] public long Count;
            [XmlAttribute] public double Energy,Cross,Gain;
            public RecentFit Recent;
            internal double AdaptiveScale {get{return Recent==null?Scale:Recent.Mix(Scale);}}
            // Ridge fit through zero. Weak evidence may attenuate the
            // original forecast, never reverse it or increase its magnitude.
            internal double Scale {get{return Life.Unit(Cross/(1+Energy));}}
            internal void Observe(double prediction,double outcome,TransferOrder opposite){
                // Gain keeps its original lifetime meaning across upgrades.
                double adjusted=opposite.Scale*prediction;
                Gain+=adjusted*(2*outcome-adjusted);
                if(prediction!=0){
                    if(Recent==null)Recent=new RecentFit();
                    Recent.Observe(prediction,outcome,Scale);
                }
                Energy+=prediction*prediction;
                Cross+=prediction*outcome;
                Count++;
            }
            internal bool Valid(long limit){
                if(Count<0||Count>limit||!(Energy>=0&&Energy<=Count))return false;
                double bound=Math.Sqrt(Count*Energy);
                return Math.Abs(Cross)<=bound+1e-10&&Gain>=-2*bound-Energy-1e-10&&
                    Gain<=Count&&Gain<=2*bound+1e-10&&(Energy>0||Cross==0&&Gain==0)&&
                    (Recent==null||Recent.Valid(this));
            }
        }
        public TransferOrder First=new TransferOrder(),Second=new TransferOrder();
        internal void Observe(bool earlier,double prediction,bool seen,bool background){
            (earlier?First:Second).Observe(prediction,(seen?1:0)-(background?1:0),earlier?Second:First);
        }
        // Keep a lack of support distinct from evidence for no transfer.
        internal double? Forecast(bool earlier,double prediction){
            if(First.Count<LocalContext.Minimum||Second.Count<LocalContext.Minimum||
               First.Energy==0||Second.Energy==0)return null;
            return (earlier?Second:First).AdaptiveScale*prediction;
        }
        internal bool Valid(MatchedContext ordered){
            if(ordered==null||!ordered.Pairs.BothOrders||First==null||Second==null)return false;
            return First.Valid(ordered.Pairs.First.Count-LocalContext.Minimum)&&
                Second.Valid(ordered.Pairs.Second.Count-LocalContext.Minimum)&&
                First.Count+Second.Count>0&&First.Count+Second.Count<=ordered.Probes&&
                (First.Energy>0||Second.Gain==0)&&(Second.Energy>0||First.Gain==0);
        }
    }

    // Transient state belongs to one sensor band. Do not retain tokens,
    // camera frames or any part of an unfinished comparison in the save.
    internal sealed class ContextWindow
    {
        readonly HashSet<int> heard=new HashSet<int>();
        readonly List<WordExperience> eligible=new List<WordExperience>();
        readonly sbyte[] previous=new sbyte[LanguageMemory.Dimensions];
        int[] sequence;
        int? firstExcept;
        bool incomplete;
        string session;
        int series;
        double last=double.NegativeInfinity,used=double.NegativeInfinity;
        const double Lifetime=120;
        internal void Clear(){
            heard.Clear();eligible.Clear();Array.Clear(previous,0,previous.Length);
            session=null;sequence=null;firstExcept=null;incomplete=false;last=used=double.NegativeInfinity;
        }
        // Removing the one extra occurrence must recover every other
        // token in order, including repeats. No hash or stored phrase.
        static bool SingleInsertion(int[] longer,int[] shorter,int extra){
            if(longer==null||shorter==null||longer.Length!=shorter.Length+1)return false;
            int matched=0;
            foreach(int id in longer){
                if(id==extra)continue;
                if(matched>=shorter.Length||id!=shorter[matched])return false;
                matched++;
            }
            return matched==shorter.Length;
        }
        void Compare(WordExperience word,bool earlier,bool matched,ReceptiveWindow current,int band,double[] scene,HashSet<int> uncertain){
            int id=word.Voice.Number;
            var shorter=earlier?current.Sequence:sequence;
            bool ordered=matched&&SingleInsertion(earlier?sequence:current.Sequence,shorter,id);
            // The familiar word must be the sole addition. Every other
            // type has its first independent hearing in the first window
            // and its second in the next, whichever contains the addition.
            bool newCompany=ordered&&shorter.Length>0&&firstExcept==(earlier?id:0)&&
                current.SecondExcept==(earlier?0:id);
            foreach(var link in word.Receptive.Links){
                int k=link.Cue;
                if(ReceptiveMemory.Band(k)!=band||previous[k]<0||
                    (uncertain!=null&&uncertain.Contains(k)&&scene[k]<=0))continue;
                bool before=previous[k]>0,now=scene[k]>0;
                // Require a link from before the pair. Otherwise its first
                // appearance in the earlier window selects its own outcome.
                if(earlier&&before&&link.Hits==1)continue;
                if(link.Local==null)link.Local=new LocalContext();
                bool seen=earlier?before:now,background=earlier?now:before;
                // Fit before either history can include this outcome.
                if(matched){
                    if(link.Matched==null)link.Matched=new MatchedContext();
                    // The ordered subset competes with the type-matched
                    // estimate before the latter receives this outcome.
                    if(ordered)link.ObserveOrdered(earlier,seen,background,newCompany);
                    link.Matched.Observe(link.Local,earlier,seen,background);
                }
                link.Local.Observe(earlier,seen,background);
            }
        }
        // Called before any counts from the current speech window change.
        internal void Observe(ReceptiveWindow w,int band,double[] scene,HashSet<int> uncertain){
            if(string.IsNullOrEmpty(w.Session)||!(w.At>=0)||double.IsInfinity(w.At)){Clear();return;}
            if(session!=w.Session||series!=w.Series||w.At<last||w.At-last>Lifetime)Clear();
            if(w.At==last)return;
            double gap=w.At-last;
            session=w.Session;series=w.Series;last=w.At;
            // Both the look-back and look-ahead occupy a full window.
            if(last-used<=2*LanguageScenes.Window)return;
            if(eligible.Count>0&&gap>2*LanguageScenes.Window){
                // Compare exact sets of decoded types, including repetitions.
                // A substitution changes two types. A repeated token is
                // audible as context but cannot supply the extra observation.
                var current=new HashSet<int>();
                foreach(var word in w.Active)current.Add(word.Voice.Number);
                foreach(var word in w.Repeated)current.Add(word.Voice.Number);
                // A retained word still supplies positive evidence. Only
                // a complete opposite window establishes its absence.
                // Exact companion sets require both windows to be complete.
                bool matched=!incomplete&&!w.Incomplete&&
                    (heard.Count==current.Count+1&&current.IsSubsetOf(heard)||
                     current.Count==heard.Count+1&&heard.IsSubsetOf(current));
                if(!w.Incomplete)foreach(var word in eligible)
                    if(!current.Contains(word.Voice.Number))Compare(word,true,matched,w,band,scene,uncertain);
                if(!incomplete)foreach(var word in w.Active)
                    if(!heard.Contains(word.Voice.Number))Compare(word,false,matched,w,band,scene,uncertain);
                Clear();session=w.Session;series=w.Series;used=last=w.At;
                return;
            }
            // In a burst keep only the latest unpaired opportunity.
            eligible.Clear();heard.Clear();sequence=w.Sequence;firstExcept=w.FirstExcept;incomplete=w.Incomplete;
            foreach(var word in w.Active){eligible.Add(word);heard.Add(word.Voice.Number);}
            foreach(var word in w.Repeated)heard.Add(word.Voice.Number);
            for(int i=0;i<scene.Length;i++)if(ReceptiveMemory.Band(i)==band)
                previous[i]=(sbyte)(scene[i]>0?1:uncertain!=null&&uncertain.Contains(i)?-1:0);
        }
    }
}
