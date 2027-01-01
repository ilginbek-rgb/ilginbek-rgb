using System;
using System.Collections.Generic;

namespace Tunek
{
    // Only the current observation carries word references. Delayed camera
    // delivery must use the same eligibility decision as the acoustic event.
    internal sealed class ReceptiveWindow
    {
        internal string Session;
        internal double At;
        internal int Series=-1;
        internal readonly List<WordExperience> Active=new List<WordExperience>();
        internal readonly List<WordExperience> Repeated=new List<WordExperience>();
        internal int[] Sequence {get;private set;}
        internal List<SoloVision.Trial> SoloTrials;
        internal bool Incomplete {get;private set;}

        // Snapshot the hearing counts here. By the time the camera result
        // arrives a companion may already have occurred in another clip.
        // Zero means all words qualify, a negative number is the sole
        // exception, and null means this cannot be a new companion set.
        internal int? FirstExcept {get;private set;}
        internal int? SecondExcept {get;private set;}
        int? Except(int count){
            if(Repeated.Count!=0||Active.Count==0)return null;
            int exception=0;
            foreach(var word in Active){
                if(word.Voice.Heard==count)continue;
                if(exception!=0||word.Voice.Number>=0)return null;
                exception=word.Voice.Number;
            }
            return exception;
        }

        // Read order and multiplicity from the original decoded tokens
        // instead of the grouped types. Only transient word numbers travel with
        // delayed observations. Never infer order from decoder arrival.
        internal void RecordSequence(LanguageMemory memory,IList<HeardWord> tokens,WordClock? clock,double now){
            Sequence=null;FirstExcept=SecondExcept=null;SoloTrials=null;
            // Missing types and unknown timing are distinct. An untimed
            // but complete list still tells us which companions were heard.
            Incomplete=false;
            foreach(var token in tokens)if(token.IncompleteSequence){Incomplete=true;return;}
            double start,end;
            if(!clock.HasValue||!clock.Value.TryClip(out start,out end)||!VisualClock.By(end,now))return;
            int[] ids=new int[tokens.Count];
            double last=0;
            for(int i=0;i<tokens.Count;i++){
                var token=tokens[i];
                if(!(clock.Value.EndOf(token)>=0))return;
                double from=Math.Round(token.Start*Acoustics.Rate),to=Math.Round(token.End*Acoustics.Rate);
                if(from<last||to<=from||token.CoreEndSample.HasValue&&token.CoreEndSample.Value<to)return;
                ids[i]=memory.Lookup(token.Key).Voice.Number;
                last=to;
            }
            Sequence=ids;
            FirstExcept=Except(1);SecondExcept=Except(2);
        }

        internal void RecordCompany(double[] scene,int available){
            if(Incomplete)return;
            // A repeated word is still audible. Subtract only this word's
            // own bits, preserving any collisions with other words.
            uint all=0,shared=0;
            foreach(var w in Repeated)all|=ReceptiveCompany.Tag(w.Voice.Number);
            foreach(var w in Active){
                uint tag=ReceptiveCompany.Tag(w.Voice.Number);
                shared|=all&tag;all|=tag;
            }
            foreach(var w in Active){
                uint others=(all&~ReceptiveCompany.Tag(w.Voice.Number))|shared;
                foreach(var link in w.Receptive.Links){
                    if((available&(1<<ReceptiveMemory.Band(link.Cue)))==0||scene[link.Cue]<=0)continue;
                    if(link.Company==null)link.Company=new ReceptiveCompany();
                    link.Company.Observe(others);
                }
            }
        }
    }

    // On measured word/cue matches only, bound how many times ANY one
    // other word must have been missing. This is neither a causal estimate
    // nor a multiplier for the predictive connection. No phrases are saved.
    public sealed class ReceptiveCompany
    {
        [System.Xml.Serialization.XmlAttribute] public long Measured,Alone;
        [System.Xml.Serialization.XmlAttribute] public long[] Bins;

        // Two stable partitions of the existing anonymous word numbers.
        // Each bin counts windows, not tokens. Collisions only lower the bound.
        internal static uint Tag(int number){
            unchecked{
                int a=(int)(((uint)number*2654435761u)>>28);
                int b=(int)(((uint)number*2246822519u)>>28);
                return (1u<<a)|(1u<<(16+b));
            }
        }
        internal void Observe(uint others){
            Measured++;
            if(others==0){Alone++;return;}
            if(Bins==null)Bins=new long[32];
            for(int i=0;others!=0;i++,others>>=1)if((others&1)!=0)Bins[i]++;
        }
        internal long MinimumOmissions(){
            if(Bins==null)return Alone;
            long a=0,b=0;
            for(int i=0;i<16;i++){a=Math.Max(a,Bins[i]);b=Math.Max(b,Bins[i+16]);}
            return Measured-Math.Min(a,b);
        }
        internal bool Valid(long hits){
            if(Measured<1||Measured>hits||Alone<0||Alone>Measured)return false;
            long mixed=Measured-Alone;
            if(mixed==0)return Bins==null;
            if(Bins==null||Bins.Length!=32)return false;
            for(int offset=0;offset<32;offset+=16){
                long sum=0;
                for(int i=offset;i<offset+16;i++){
                    if(Bins[i]<0||Bins[i]>mixed)return false;
                    sum+=Bins[i];
                }
                if(sum<mixed)return false;
            }
            return true;
        }
    }

    // One trace per word and cue. Only comparisons against other words
    // actually heard with it can move its relative reliability. No partner
    // identifiers, token order or audio are part of the trace.
    public sealed class CueReliability
    {
        const double Retain=15.0/16;
        [System.Xml.Serialization.XmlAttribute] public long Tests;
        [System.Xml.Serialization.XmlAttribute] public double Savings,Squares,PoolGain,Contribution;
        internal double Weight(){
            // A single win, or even two, cannot clear this margin. This is
            // a noise discount, not a significance test on independent data.
            double supported=Math.Max(0,Savings-1.5*Math.Sqrt(Squares));
            return Math.Exp(Math.Min(3,4*supported));
        }
        internal void Score(double pooled,double own,double equal,double without){
            Tests++;
            // Compete against the same unweighted mean even when one link
            // has dominated recent forecasts. Its weight cannot grade itself.
            double gain=equal-own;
            Savings=Retain*Savings+gain;
            Squares=Retain*Retain*Squares+gain*gain;
            PoolGain+=(equal-pooled-PoolGain)/Tests;
            Contribution+=(without-pooled-Contribution)/Tests;
        }
        internal bool Valid(long probes){
            if(Tests<1||Tests>probes)return false;
            double r=Math.Pow(Retain,Tests);
            return Math.Abs(Savings)<=(1-r)/(1-Retain)+1e-10&&
                Squares>=0&&Squares<=(1-r*r)/(1-Retain*Retain)+1e-10&&
                Savings*Savings<=Tests*Squares+1e-10&&(Tests>1||Math.Abs(Savings*Savings-Squares)<1e-10)&&
                Math.Abs(PoolGain)<=1&&Math.Abs(Contribution)<=1;
        }
    }

    // Produce a single forecast from the known links to one sensory cue.
    // This transient object has no access to the outcome while forecasting.
    internal sealed class CueEnsemble
    {
        struct Vote
        {
            public ReceptiveSynapse Link;
            public double Value,Weight;
        }
        readonly List<Vote> votes=new List<Vote>();
        double weighted,mass;
        internal double Forecast {get;private set;}
        internal double Equal {get;private set;}
        bool Combine(){
            if(votes.Count<2)return false;
            // Canonical summation order, independent of the decoder order.
            votes.Sort((a,b)=>a.Value!=b.Value?a.Value.CompareTo(b.Value):a.Weight.CompareTo(b.Weight));
            if(votes[votes.Count-1].Value-votes[0].Value<1e-12)return false;
            double sum=0;
            foreach(var vote in votes){
                sum+=vote.Value;
                weighted+=vote.Weight*vote.Value;
                mass+=vote.Weight;
            }
            Equal=Life.Unit(sum/votes.Count);
            Forecast=Life.Unit(weighted/mass);
            return true;
        }
        internal static CueEnsemble[] Predict(ReceptiveWindow window,ReceptiveMemory pool,int available){
            // Do not mistake a rejected token or a recent repetition for
            // a new, independently measured set of competitors.
            if(window.Sequence==null||window.Active.Count<2||window.Repeated.Count!=0)return null;
            var cues=new CueEnsemble[LanguageMemory.Dimensions];
            foreach(var word in window.Active){
                var unit=word.Receptive;
                foreach(var link in unit.Links){
                    int k=link.Cue,band=ReceptiveMemory.Band(k);
                    if((available&(1<<band))==0)continue;
                    double? vote=link.ComparisonForecast(pool,unit);
                    if(!vote.HasValue)continue;
                    if(cues[k]==null)cues[k]=new CueEnsemble();
                    cues[k].votes.Add(new Vote{Link=link,Value=vote.Value,
                        Weight=link.Reliability==null?1:link.Reliability.Weight()});
                }
            }
            for(int k=0;k<cues.Length;k++)if(cues[k]!=null&&!cues[k].Combine())cues[k]=null;
            return cues;
        }
        static double Loss(double value,double target){return (value-target)*(value-target);}
        internal void Score(bool hit){
            double target=hit?1:0,pooled=Loss(Forecast,target),equal=Loss(Equal,target);
            foreach(var vote in votes){
                // Remove only this vote, without fitting the others again.
                double without=Life.Unit((weighted-vote.Weight*vote.Value)/(mass-vote.Weight));
                if(vote.Link.Reliability==null)vote.Link.Reliability=new CueReliability();
                vote.Link.Reliability.Score(pooled,Loss(vote.Value,target),equal,Loss(without,target));
            }
        }
    }

    public sealed class ExcludedCue
    {
        [System.Xml.Serialization.XmlAttribute] public int Cue;
        [System.Xml.Serialization.XmlAttribute] public long Hits;
    }

    // The ensemble is graded only on resolved outcomes. A solitary sighting
    // must not enter its next forecast as a measured absence, even if it
    // predates the first positive link. Count it once per word and camera
    // class, without storing the episode or altering raw detection rates.
    internal static class CameraOmissions
    {
        const int Start=LanguageMemory.ObjectStart,Size=LanguageMemory.Dimensions-Start;
        internal static long Count(long[] counts,int cue){return counts==null?0:counts[cue-Start];}
        internal static void Record(ref long[] counts,double[] scene,int available,HashSet<int> unconfirmed){
            if((available&ReceptiveMemory.Camera)==0||unconfirmed==null)return;
            foreach(int k in unconfirmed){
                if(k<Start||k>=LanguageMemory.Dimensions||scene[k]>0)continue;
                if(counts==null)counts=new long[Size];
                counts[k-Start]++;
            }
        }
        internal static bool Valid(long[] counts,long trials){
            if(counts==null)return true;
            if(counts.Length!=Size)return false;
            foreach(long n in counts)if(n<0||n>trials)return false;
            return true;
        }
    }

    // A suppressed token was present, but did not provide independent
    // evidence. Keep sparse aggregate counts, even before a link exists.
    public sealed class ReceptiveExclusions
    {
        public long[] Windows=new long[3];
        [System.Xml.Serialization.XmlAttribute] public long[] Unresolved;
        public List<ExcludedCue> Present=new List<ExcludedCue>();
        internal long Count(int cue){
            foreach(var value in Present)if(value.Cue==cue)return value.Hits;
            return 0;
        }
        internal void Observe(double[] scene,int available,HashSet<int> unconfirmed=null){
            CameraOmissions.Record(ref Unresolved,scene,available,unconfirmed);
            for(int i=0;i<3;i++)if((available&(1<<i))!=0)Windows[i]++;
            for(int k=0;k<scene.Length;k++){
                if(scene[k]<=0||(available&(1<<ReceptiveMemory.Band(k)))==0)continue;
                var item=Present.Find(x=>x.Cue==k);
                if(item==null){item=new ExcludedCue{Cue=k};Present.Add(item);}
                item.Hits++;
            }
        }
        internal bool Valid(ReceptiveMemory pool){
            if(Windows==null||Windows.Length!=3||Windows[0]<=0||Present==null||Present.Count>LanguageMemory.Dimensions)return false;
            if(!CameraOmissions.Valid(Unresolved,Windows[2]))return false;
            for(int b=0;b<3;b++)if(Windows[b]<0||Windows[b]>pool.Windows[b]||Windows[b]>Windows[0]||
                Windows[0]-Windows[b]>pool.Windows[0]-pool.Windows[b])return false;
            var unique=new HashSet<int>();
            foreach(var item in Present)if(item==null||item.Cue<0||item.Cue>=LanguageMemory.Dimensions||
                !unique.Add(item.Cue)||item.Hits<1||item.Hits>Windows[ReceptiveMemory.Band(item.Cue)]||
                item.Hits>pool.Present[item.Cue])return false;
            for(int k=0;k<pool.Present.Length;k++){
                int b=ReceptiveMemory.Band(k);
                long total=pool.Windows[b],excluded=Windows[b],hits=Count(k);
                if(b==2){
                    long unknown=CameraOmissions.Count(pool.Unresolved,k),skipped=CameraOmissions.Count(Unresolved,k);
                    if(skipped>unknown||skipped>excluded-hits)return false;
                    total-=unknown;excluded-=skipped;
                }
                if(pool.Present[k]-hits>total-excluded)return false;
            }
            return true;
        }
    }

    // A receptive field only. No bird, motor outputs, RNG or voice selection here.
    // One trial is an independent speech window, never a video frame or token count.
    public sealed class ReceptiveMemory
    {
        readonly ContextWindow[] nearby={new ContextWindow(),new ContextWindow(),new ContextWindow()};
        internal const int Events=1,Screen=2,Camera=4;
        internal static int Band(int k){return k<4?0:k<LanguageMemory.ObjectStart?1:2;}
        public long[] Windows=new long[3];
        public long[] Present=new long[LanguageMemory.Dimensions];
        public SoloVision Solo;
        [System.Xml.Serialization.XmlAttribute] public long[] Unresolved;
        internal bool Valid(){
            if(Windows==null||Windows.Length!=3||Present==null||Present.Length!=LanguageMemory.Dimensions)return false;
            if(Windows[0]<0||Windows[0]>1000000000000L||Windows[1]<0||Windows[2]<0||
               Windows[1]>Windows[0]||Windows[2]>Windows[0])return false;
            if(!CameraOmissions.Valid(Unresolved,Windows[2])||Solo!=null&&!Solo.Valid(this))return false;
            for(int k=0;k<Present.Length;k++)if(Present[k]<0||Present[k]>Windows[Band(k)])return false;
            if(Unresolved!=null)for(int k=LanguageMemory.ObjectStart;k<Present.Length;k++)
                if(CameraOmissions.Count(Unresolved,k)>Windows[2]-Present[k])return false;
            return true;
        }
        internal void Observe(ReceptiveWindow window,double[] scene,int available,HashSet<int> unconfirmed=null){
            if(window.Active.Count==0)return;
            if((available&Events)!=0&&Solo!=null)Solo.Freeze(window);
            if((available&Camera)!=0)SoloVision.Record(this,window,scene,unconfirmed);
            var predictions=CueEnsemble.Predict(window,this,available);
            if(predictions!=null)for(int k=0;k<predictions.Length;k++){
                if(predictions[k]==null||scene[k]<=0&&unconfirmed!=null&&unconfirmed.Contains(k))continue;
                predictions[k].Score(scene[k]>0);
            }
            for(int band=0;band<nearby.Length;band++){
                if((available&(1<<band))!=0)nearby[band].Observe(window,band,scene,unconfirmed);
                else if(band==1&&(available&Events)!=0)nearby[band].Clear();
            }
            Observe(window.Active,scene,available,unconfirmed);
            window.RecordCompany(scene,available);
            foreach(var word in window.Repeated){
                var neuron=word.Receptive;
                if(neuron.Excluded==null)neuron.Excluded=new ReceptiveExclusions();
                neuron.Excluded.Observe(scene,available,unconfirmed);
            }
        }
        internal void Observe(List<WordExperience> words,double[] scene,int available,HashSet<int> unconfirmed=null){
            if(words.Count==0)return;
            // Every active neuron is scored against the same pre-event state.
            foreach(var w in words)w.Receptive.Observe(this,scene,available,unconfirmed);
            CameraOmissions.Record(ref Unresolved,scene,available,unconfirmed);
            for(int i=0;i<3;i++)if((available&(1<<i))!=0)Windows[i]++;
            for(int k=0;k<Present.Length;k++)if((available&(1<<Band(k)))!=0&&scene[k]>0)Present[k]++;
        }
    }

    // Compare two estimates of P(cue | word) only when this word is observed.
    // Both are scored before either can see the outcome. No clock, unrelated
    // word, missing sensor or lookup advances this short-lived evidence.
    public sealed class ReceptiveTrend
    {
        internal const int Span=8;
        const double Floor=-5,Ceiling=2;
        // A small fixed share lets either predictor recover after a long run.
        // These are simulation parameters per independent trial, not per frame.
        const double RecentPrior=1.0/16,Share=1.0/32;
        public double Rate,LogOdds=Floor;
        internal bool Valid(){return Rate>=0&&Rate<=1&&LogOdds>=Floor&&LogOdds<=Ceiling;}
        internal double Mix(double lifetime){
            return lifetime+(Rate-lifetime)/(1+Math.Exp(-LogOdds));
        }
        internal void Observe(double lifetime,bool hit){
            // Symmetric smoothing keeps an unexpected outcome finite even
            // after a perfect run. A capped log odds retains both time scales.
            double recent=hit?Rate:1-Rate,prior=hit?lifetime:1-lifetime;
            // Identical forecasts give no evidence for changing their mix.
            // Still update the recent estimate once, even on the first miss.
            if(recent!=prior){
                double evidence=LogOdds+Math.Log((recent+.02)/(prior+.02));
                double posterior=1/(1+Math.Exp(-evidence));
                double next=posterior+Share*(RecentPrior-posterior);
                LogOdds=Math.Max(Floor,Math.Min(Ceiling,Math.Log(next/(1-next))));
            }
            Rate+=((hit?1:0)-Rate)/Span;
        }
    }

    // Sensitivity of the measured gain to unresolved camera labels. Hold the
    // actual forecasts fixed, score both possible labels, average the extrema.
    // This is neither a confidence interval nor an alternate learning path.
    public sealed class CameraGainRange
    {
        [System.Xml.Serialization.XmlAttribute] public long Measured,Unresolved;
        [System.Xml.Serialization.XmlAttribute] public double Lower,Upper;
        internal void Observe(double gain,double alternative,bool uncertain){
            Measured++;
            if(uncertain)Unresolved++;
            Lower+=(Math.Min(gain,alternative)-Lower)/Measured;
            Upper+=(Math.Max(gain,alternative)-Upper)/Measured;
        }
        internal bool Valid(long probes){
            return Measured>0&&Measured<=probes&&Unresolved>=0&&Unresolved<=Measured&&
                Lower>=-1&&Lower<=Upper&&Upper<=1&&Upper-Lower<=2.0*Unresolved/Measured+1e-10;
        }
    }

    public sealed class ReceptiveSynapse
    {
        public int Cue;
        public long Hits,Probes;
        public double Advantage;
        public ReceptiveTrend Trend;
        public ReceptiveTrend ResolvedTrend;
        public ReceptiveCompany Company;
        public CueReliability Reliability;
        public LocalContext Local;
        public MatchedContext Matched,Ordered;
        public ContextTransfer Transfer;
        internal double? TransferForecast(bool earlier){
            double? prediction=OrderedForecast;
            return Transfer==null||!prediction.HasValue?null:Transfer.Forecast(earlier,prediction.Value);
        }
        // Difference predicted when only this decoded word varies. Missing
        // support must remain distinguishable from a measured zero contrast.
        [System.Xml.Serialization.XmlIgnore] public double? MatchedContrast {get{
            return Matched!=null&&Matched.Pairs.BothOrders?(double?)Matched.Pairs.Contrast:null;
        }}
        [System.Xml.Serialization.XmlIgnore] public double? MatchedForecast {get{
            return Matched!=null&&Matched.Pairs.BothOrders?(double?)Matched.Forecast(Local):null;
        }}
        [System.Xml.Serialization.XmlIgnore] public double? OrderedForecast {get{
            return Ordered!=null&&Ordered.Pairs.BothOrders?(double?)Ordered.Forecast(Matched.Pairs):null;
        }}
        [System.Xml.Serialization.XmlAttribute] public double OrderedGain;
        public bool ShouldSerializeOrderedGain(){return Ordered!=null&&Ordered.Probes>0;}
        internal void ObserveOrdered(bool earlier,bool seen,bool background,bool newCompany){
            if(Ordered==null)Ordered=new MatchedContext();
            // Compare both complete forecasts, not just the two components
            // used to fit the narrower one. A loss is evidence too.
            if(Ordered.Pairs.BothOrders){
                double outcome=(seen?1:0)-(background?1:0);
                double forecast=OrderedForecast.Value;
                if(newCompany){
                    if(Transfer==null)Transfer=new ContextTransfer();
                    Transfer.Observe(earlier,forecast,seen,background);
                }
                double a=MatchedForecast.Value-outcome,b=forecast-outcome;
                OrderedGain+=(a*a-b*b-OrderedGain)/(Ordered.Probes+1);
            }
            Ordered.Observe(Matched.Pairs,earlier,seen,background);
        }
        public CameraGainRange CameraGain;
        // Two populations compete: windows containing this word and all other
        // measured windows. Small or one-sided samples have little leverage.
        internal double Weight(ReceptiveMemory pool,ReceptiveNeuron unit){
            int band=ReceptiveMemory.Band(Cue);
            long active=unit.Trials[band],all=unit.Windows(pool,band),other=all-active;
            if(active<=0||other<=0)return 0;
            double difference=(double)Hits/active-(double)(unit.Present(pool,Cue)-Hits)/other;
            double effective=(double)active*other/all;
            return difference*effective/(effective+4);
        }
        internal double Conditional(long active){
            if(active<=0)return 0;
            double lifetime=(double)Hits/active;
            return Trend==null?lifetime:Trend.Mix(lifetime);
        }
        internal double Forecast(ReceptiveMemory pool,ReceptiveNeuron unit){
            int band=ReceptiveMemory.Band(Cue);
            long active=unit.Trials[band],all=unit.Windows(pool,band);
            if(all==0)return 0;
            double prior=(double)unit.Present(pool,Cue)/all;
            if(active<=0||all<=active)return prior;
            return Shrink(prior,Conditional(active),active,all);
        }
        internal static double Shrink(double prior,double conditional,long active,long all){
            double effective=(double)active*(all-active)/all;
            // Same shrinkage as Weight. Before a trend exists this is
            // algebraically the original prior + weight * (all-active)/all.
            return prior+(conditional-prior)*effective/(effective+4);
        }
        internal double? ComparisonForecast(ReceptiveMemory pool,ReceptiveNeuron unit){
            int band=ReceptiveMemory.Band(Cue);
            long active=unit.Trials[band],all=unit.Windows(pool,band);
            if(band!=2||pool.Unresolved==null)
                return all>active?(double?)Forecast(pool,unit):null;
            long skipped=CameraOmissions.Count(unit.Unresolved,Cue);
            all-=unit.UnresolvedWindows(pool,Cue);
            active-=skipped;
            if(active<=0||all<=active)return null;
            var trend=skipped==0?Trend:ResolvedTrend;
            double rate=(double)Hits/active,prior=(double)unit.Present(pool,Cue)/all;
            return Shrink(prior,trend==null?rate:trend.Mix(rate),active,all);
        }
        internal void Update(ReceptiveMemory pool,ReceptiveNeuron unit,bool hit,bool? uncertain=null){
            int band=ReceptiveMemory.Band(Cue);
            long active=unit.Trials[band],all=unit.Windows(pool,band);
            if(active>0&&all>active){
                double prior=(double)unit.Present(pool,Cue)/all;
                double output=Forecast(pool,unit);
                double target=hit?1:0,e0=target-prior,e1=target-output;
                // Prospective squared-error reduction. Never score a new weight
                // on the observation which produced it. A reversal can cost evidence.
                double gain=e0*e0-e1*e1;
                if(uncertain.HasValue){
                    if(CameraGain==null)CameraGain=new CameraGainRange();
                    // Gain(1) - Gain(0) = 2 * (forecast - baseline).
                    double other=uncertain.Value?(1-prior)*(1-prior)-(1-output)*(1-output):gain;
                    CameraGain.Observe(gain,other,uncertain.Value);
                }
                Probes++;Advantage+=(gain-Advantage)/Math.Min(12L,Probes);
            }
            if(band==2){
                long skipped=CameraOmissions.Count(unit.Unresolved,Cue);
                // Fork before the first ambiguous label reaches the raw
                // trend. On subsequent clear trials use its own sample clock.
                if(uncertain==true){
                    if(skipped==0&&Trend!=null)
                        ResolvedTrend=new ReceptiveTrend{Rate=Trend.Rate,LogOdds=Trend.LogOdds};
                }else if(skipped>0&&active-skipped>=ReceptiveTrend.Span){
                    double resolved=(double)Hits/(active-skipped);
                    if(ResolvedTrend==null)ResolvedTrend=new ReceptiveTrend{Rate=resolved};
                    ResolvedTrend.Observe(resolved,hit);
                }
            }
            if(active>=ReceptiveTrend.Span){
                double lifetime=(double)Hits/active;
                // Old saves have counts but no temporal order. Start neutral.
                if(Trend==null)Trend=new ReceptiveTrend{Rate=lifetime};
                Trend.Observe(lifetime,hit);
            }
            if(hit)Hits++;
        }
    }

    public sealed class ReceptiveNeuron
    {
        public long[] Trials=new long[3];
        public SoloVision Solo;
        [System.Xml.Serialization.XmlAttribute] public long[] Unresolved;
        public List<ReceptiveSynapse> Links=new List<ReceptiveSynapse>();
        public ReceptiveExclusions Excluded;
        internal long UnresolvedWindows(ReceptiveMemory pool,int cue){
            return CameraOmissions.Count(pool.Unresolved,cue)-
                (Excluded==null?0:CameraOmissions.Count(Excluded.Unresolved,cue));
        }
        internal long Windows(ReceptiveMemory pool,int band){return pool.Windows[band]-(Excluded==null?0:Excluded.Windows[band]);}
        internal long Present(ReceptiveMemory pool,int cue){return pool.Present[cue]-(Excluded==null?0:Excluded.Count(cue));}
        internal bool Valid(ReceptiveMemory pool,int heard){
            if(Trials==null||Trials.Length!=3||Trials[0]>heard||Links==null||Links.Count>LanguageMemory.Dimensions)return false;
            if(Excluded!=null&&!Excluded.Valid(pool))return false;
            if(!CameraOmissions.Valid(Unresolved,Trials[2]))return false;
            for(int i=0;i<3;i++)if(Trials[i]<0||Trials[i]>Windows(pool,i)||Trials[i]>Trials[0]||
                Trials[0]-Trials[i]>Windows(pool,0)-Windows(pool,i))return false;
            var unique=new HashSet<int>();
            foreach(var link in Links){
                if(link==null||link.Cue<0||link.Cue>=LanguageMemory.Dimensions||!unique.Add(link.Cue))return false;
                int b=ReceptiveMemory.Band(link.Cue);
                long present=Present(pool,link.Cue);
                if(b==2){
                    long skipped=CameraOmissions.Count(Unresolved,link.Cue);
                    long resolved=Trials[b]-skipped;
                    if(link.Hits>resolved||present-link.Hits>Windows(pool,b)-UnresolvedWindows(pool,link.Cue)-resolved||
                        link.Reliability!=null&&link.Reliability.Tests>=resolved||
                        link.ResolvedTrend!=null&&(skipped==0||resolved<=ReceptiveTrend.Span||
                            link.Trend==null||!link.ResolvedTrend.Valid()))return false;
                }else if(link.ResolvedTrend!=null)return false;
                if(link.Hits<1||link.Hits>Trials[b]||link.Hits>present||
                   present-link.Hits>Windows(pool,b)-Trials[b]||
                   link.Company!=null&&!link.Company.Valid(link.Hits)||
                   link.Reliability!=null&&!link.Reliability.Valid(link.Probes)||
                   link.Local!=null&&!link.Local.Valid(link.Hits,Trials[b],present-link.Hits,Windows(pool,b)-Trials[b])||
                   link.Matched!=null&&!link.Matched.Valid(link.Local,link.Hits,Trials[b],present-link.Hits,Windows(pool,b)-Trials[b])||
                   link.Ordered!=null&&(link.Matched==null||link.Ordered.Probes>link.Matched.Probes||
                       !link.Ordered.Valid(link.Matched.Pairs,link.Hits,Trials[b],present-link.Hits,Windows(pool,b)-Trials[b]))||
                   link.Transfer!=null&&!link.Transfer.Valid(link.Ordered)||
                   !(link.OrderedGain>=-4&&link.OrderedGain<=4)||!link.ShouldSerializeOrderedGain()&&link.OrderedGain!=0||
                   link.CameraGain!=null&&(b!=2||link.CameraGain.Unresolved>Trials[b]-link.Hits||
                       !link.CameraGain.Valid(link.Probes))||
                   link.Probes<0||link.Probes>=Trials[b]||!(link.Advantage>=-1&&link.Advantage<=1)||
                   link.Probes==0&&link.Advantage!=0||
                   link.Trend!=null&&(Trials[b]<=ReceptiveTrend.Span||!link.Trend.Valid()))return false;
            }
            if(Solo!=null&&!Solo.Valid(pool,this))return false;
            if(pool.Unresolved!=null||Unresolved!=null){
                for(int k=LanguageMemory.ObjectStart;k<LanguageMemory.Dimensions;k++){
                    long skipped=CameraOmissions.Count(Unresolved,k),all=UnresolvedWindows(pool,k);
                    if(all==0&&skipped==0)continue;
                    if(skipped>all||!unique.Contains(k)&&
                        Present(pool,k)>Windows(pool,2)-all-(Trials[2]-skipped))return false;
                }
            }
            return true;
        }
        internal void Observe(ReceptiveMemory pool,double[] scene,int available,HashSet<int> unconfirmed=null){
            foreach(var link in Links){
                int b=ReceptiveMemory.Band(link.Cue);
                if((available&(1<<b))==0)continue;
                bool hit=scene[link.Cue]>0;
                bool? uncertain=b==2&&unconfirmed!=null?(bool?)(!hit&&unconfirmed.Contains(link.Cue)):null;
                link.Update(pool,this,hit,uncertain);
            }
            CameraOmissions.Record(ref Unresolved,scene,available,unconfirmed);
            for(int k=0;k<scene.Length;k++){
                if(scene[k]<=0||(available&(1<<ReceptiveMemory.Band(k)))==0)continue;
                bool found=false;
                foreach(var link in Links)if(link.Cue==k){found=true;break;}
                if(!found)Links.Add(new ReceptiveSynapse{Cue=k,Hits=1});
            }
            for(int i=0;i<3;i++)if((available&(1<<i))!=0)Trials[i]++;
        }
    }
}
