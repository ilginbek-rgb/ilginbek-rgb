using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Test a visual association learned from one spoken word in isolation.
    // Test transfer from the other position, then compare it with local
    // evidence. No phrase, partner ID or sensor data is saved.
    public sealed class SoloDirection
    {
        internal SightBackground.Trust BackgroundTrust;
        [XmlAttribute] public long Count;
        public PairedSight Pairs;
        [XmlAttribute] public double Cross,Energy,PooledLoss,WordLoss,TransferLoss,CombinedLoss;
        internal double Scale {get{return Life.Unit(Cross/(1+Energy));}}
        // All three candidates receive the same held-out result. Use
        // only earlier errors for THIS position to mix their estimates.
        internal double Combine(double pooled,double word,double transfer){
            double best=Math.Min(PooledLoss,Math.Min(WordLoss,TransferLoss));
            double a=Math.Exp(best-PooledLoss),b=Math.Exp(best-WordLoss),c=Math.Exp(best-TransferLoss);
            return Life.Unit((a*pooled+b*word+c*transfer)/(a+b+c));
        }
        internal void Score(double pooled,double word,double transfer,double combined,double target){
            double x=word-pooled,y=target-pooled;
            PooledLoss+=y*y;
            WordLoss+=(target-word)*(target-word);
            TransferLoss+=(target-transfer)*(target-transfer);
            CombinedLoss+=(target-combined)*(target-combined);
            Energy+=x*x;Cross+=x*y;
            Count++;
        }
        internal bool Valid(long max){
            double tol=1e-10*Math.Max(1L,Count);
            return Count>0&&Count<=max&&Energy>0&&Energy<=Count&&
                PooledLoss>=0&&PooledLoss<=Count&&WordLoss>=0&&WordLoss<=Count&&
                TransferLoss>=0&&TransferLoss<=Count&&CombinedLoss>=0&&CombinedLoss<=Count&&
                Cross*Cross<=Energy*PooledLoss+tol*Math.Max(1L,Count)&&
                Math.Abs(WordLoss-PooledLoss-Energy+2*Cross)<=tol;
        }
    }

    public class SoloContrast
    {
        [XmlAttribute] public int Cue;
        internal SightContinuity.Binding Binding;
        public SoloDirection First,Second;
        internal long Scored {get{return (First==null?0:First.Count)+(Second==null?0:Second.Count);}}
        internal bool Fits(long available,long hits,long hearings){
            var a=First==null?null:First.Pairs;var b=Second==null?null:Second.Pairs;
            long observed=(a==null?0:a.Hits)+(b==null?0:b.Hits);
            long tested=(a==null?0:a.Count)+(b==null?0:b.Count);
            return (First==null||First.Valid(available))&&(Second==null||Second.Valid(available))&&Scored<=available&&
                (a==null||a.Valid(First,hearings))&&(b==null||b.Valid(Second,hearings))&&
                observed<=hits&&tested-observed<=available-hits;
        }
        internal SoloDirection Score(SoloVision.Trial trial,bool hit){
            bool first=trial.First;
            var direction=first?First:Second;
            if(direction==null){
                direction=new SoloDirection();
                if(first)First=direction;else Second=direction;
            }
            direction.Score(trial.Pooled,trial.Word,trial.Transfer,trial.Combined,hit?1:0);
            if(direction.Pairs==null)direction.Pairs=new PairedSight();
            direction.Pairs.Score(trial.Pair,hit);
            return direction;
        }
    }

    public sealed class SoloObject : SoloContrast
    {
        [XmlAttribute] public long Hits,Unclear;
    }

    // Denominators include clear negatives, even before the first hit.
    // One unresolved class does not hide a confirmed neighbour.
    public sealed class SoloVision
    {
        [XmlAttribute] public long Windows;
        internal PairedSight.Comparison Comparison;
        internal PairedSight.Comparison SequenceComparison;
        internal PairedSight.Comparison ContextComparison;
        SightBackground[] backgrounds;
        internal SightContinuity.Summary Continuity;
        SightContinuity[] streams;
        PairedDetection leading,trailing;
        [XmlElement("Object")] public List<SoloObject> Objects=new List<SoloObject>();
        // Never invent an isolated sighting to store a contrast. At the
        // first real hit, carry the earlier errors into the ordinary row.
        [XmlElement("BeforeHit")] public List<SoloContrast> BeforeHit=new List<SoloContrast>();
        internal SoloObject Find(int cue){return Objects.Find(item=>item.Cue==cue);}
        SoloContrast Earlier(int cue){return BeforeHit.Find(item=>item.Cue==cue);}
        SoloContrast ForScore(int cue){
            var measured=Find(cue);
            if(measured!=null&&measured.Hits>0)return measured;
            var row=Earlier(cue);
            if(row==null){row=new SoloContrast{Cue=cue};BeforeHit.Add(row);}
            return row;
        }
        void Observe(double[] scene,HashSet<int> uncertain){
            Windows++;
            for(int i=LanguageMemory.ObjectStart;i<LanguageMemory.Dimensions;i++){
                bool hit=scene[i]>0;
                if(!hit&&(uncertain==null||!uncertain.Contains(i)))continue;
                var row=Find(i);
                if(row==null){row=new SoloObject{Cue=i};Objects.Add(row);}
                if(!hit){row.Unclear++;continue;}
                if(row.Hits==0){
                    var prior=Earlier(i);
                    if(prior!=null){
                        row.First=prior.First;row.Second=prior.Second;row.Binding=prior.Binding;
                        BeforeHit.Remove(prior);
                    }
                }
                row.Hits++;
            }
        }
        internal bool Valid(ReceptiveMemory pool,ReceptiveNeuron word=null){
            long total=word==null?pool.Windows[2]:word.Trials[2];
            int limit=LanguageMemory.Dimensions-LanguageMemory.ObjectStart;
            if(Windows<1||Windows>total||Objects==null||BeforeHit==null||
                Objects.Count>limit||BeforeHit.Count>limit)return false;
            var seen=new HashSet<int>();
            foreach(var row in Objects){
                if(row==null||row.Cue<LanguageMemory.ObjectStart||row.Cue>=LanguageMemory.Dimensions||
                    !seen.Add(row.Cue)||row.Hits<0||row.Hits>Windows||row.Unclear<0||
                    row.Unclear>Windows-row.Hits||row.Hits+row.Unclear==0)return false;
                if(word==null){
                    long unknown=CameraOmissions.Count(pool.Unresolved,row.Cue);
                    if(row.First!=null||row.Second!=null||row.Hits>pool.Present[row.Cue]||
                        row.Unclear>unknown||pool.Present[row.Cue]-row.Hits+unknown-row.Unclear>total-Windows)return false;
                    continue;
                }
                var link=word.Links.Find(x=>x.Cue==row.Cue);
                long missed=CameraOmissions.Count(word.Unresolved,row.Cue);
                long clearPairs=total-Windows-(missed-row.Unclear);
                long hits=link==null?0:link.Hits;
                if(row.Unclear>missed||row.Hits>hits||hits-row.Hits>clearPairs||
                    !row.Fits(clearPairs,hits-row.Hits,word.Trials[0])||row.Hits==0&&row.Scored!=0)return false;
            }
            seen.Clear();
            foreach(var prior in BeforeHit){
                if(word==null||pool.Solo==null||prior==null||prior is SoloObject||
                    prior.Cue<LanguageMemory.ObjectStart||prior.Cue>=LanguageMemory.Dimensions||
                    !seen.Add(prior.Cue))return false;
                var group=pool.Solo.Find(prior.Cue);var own=Find(prior.Cue);
                long unknown=own==null?0:own.Unclear;
                // At least one clear miss and one hit with a different
                // word must still be accounted for. The direction of a
                // contrast can change later, so never regrade it here.
                if(group==null||group.Hits==0||own!=null&&own.Hits!=0||Windows<=unknown)return false;
                long eligible=total-Windows-(CameraOmissions.Count(word.Unresolved,prior.Cue)-unknown);
                var link=word.Links.Find(x=>x.Cue==prior.Cue);
                if(link!=null&&link.Hits>eligible||!prior.Fits(eligible,link==null?0:link.Hits,word.Trials[0])||prior.Scored==0)return false;
            }
            return true;
        }
        // Every isolated window belongs to exactly one word. Check that
        // the sparse records and the pooled denominators agree after loading.
        internal static bool Balanced(SoloVision pool,List<WordExperience> words){
            if(pool==null)return !words.Exists(w=>w.Receptive.Solo!=null);
            var hits=new long[LanguageMemory.Dimensions];var unclear=new long[hits.Length];
            long total=0;
            foreach(var word in words){
                var single=word.Receptive.Solo;
                if(single==null)continue;
                if(single.Windows>pool.Windows-total)return false;
                total+=single.Windows;
                foreach(var row in single.Objects){hits[row.Cue]+=row.Hits;unclear[row.Cue]+=row.Unclear;}
            }
            if(total!=pool.Windows)return false;
            foreach(var row in pool.Objects){hits[row.Cue]-=row.Hits;unclear[row.Cue]-=row.Unclear;}
            for(int i=0;i<hits.Length;i++)if(hits[i]!=0||unclear[i]!=0)return false;
            return true;
        }
        internal struct Trial {
            internal SoloVision Owner;
            internal int Cue;
            internal bool First;
            internal double Pooled,Word,Transfer,Combined,Background,Scoped;
            internal PairedSight.Trial Pair;
            internal PairedDetection Observation;
            internal SightContinuity.Trial? Stream;
            internal SoloDirection Score(bool hit,out SoloContrast entry){
                // Two pending windows can both precede the very first
                // score. Resolve the row once, without refitting either.
                entry=Owner.ForScore(Cue);
                var direction=entry.Score(this,hit);
                Observation.Complete(Cue,hit,Pair.Sequence);
                return direction;
            }
        }
        // The hearing counts are available at decoding. Freeze both
        // probabilities and the opposite-position scale before the camera
        // queue can settle this window or change the training history.
        internal void Freeze(ReceptiveWindow w){
            if(w.Sequence==null||w.Sequence.Length!=2||w.Active.Count!=2||w.Repeated.Count!=0||
                !w.FirstExcept.HasValue||w.FirstExcept.Value>=0)return;
            int id=w.FirstExcept.Value;
            var familiar=w.Active.Find(x=>x.Voice.Number==id);
            var single=familiar==null?null:familiar.Receptive.Solo;
            if(single==null)return;
            bool first=w.Sequence[0]==id;
            var prior=first?single.leading:single.trailing;
            var current=new PairedDetection(w.Series);
            if(prior==null||w.Series>=prior.Series){
                if(first)single.leading=current;else single.trailing=current;
            }
            foreach(var total in Objects){
                if(total.Hits==0)continue;
                var row=single.Find(total.Cue);
                long hits=row==null?0:row.Hits,unknown=row==null?0:row.Unclear;
                long own=single.Windows-unknown,all=Windows-total.Unclear;
                if(own<=0||all<=own)continue;
                // Require a direction even under both extreme assignments
                // of the unresolved glimpses. Counts can reach 10^12 each.
                // Decimal keeps the products exact, including endpoint ties.
                long others=Windows-single.Windows,otherHits=total.Hits-hits;
                bool lower=(decimal)(hits+unknown)*others<(decimal)otherHits*single.Windows;
                bool higher=(decimal)hits*others>(decimal)(otherHits+total.Unclear-unknown)*single.Windows;
                if(!lower&&!higher)continue;
                SoloContrast history=hits==0?single.Earlier(total.Cue):row;
                // Shrink the difference, not the two rates separately.
                // An object always in view provides no contrast.
                double pooled=(double)total.Hits/all;
                double word=ReceptiveSynapse.Shrink(pooled,(double)hits/own,own,all);
                if(Math.Abs(word-pooled)<1e-12)continue;
                var opposite=history==null?null:first?history.Second:history.First;
                double scale=opposite==null?0:opposite.Scale;
                double transfer=pooled+scale*(word-pooled);
                var local=history==null?null:first?history.First:history.Second;
                double combined=local==null?(pooled+word+transfer)/3:local.Combine(pooled,word,transfer);
                if(w.SoloTrials==null)w.SoloTrials=new List<Trial>();
                var trial=new Trial{Owner=single,Cue=total.Cue,First=first,Pooled=pooled,Word=word,
                    Transfer=transfer,Combined=combined,
                    Observation=current,Pair=PairedSight.Freeze(familiar.Receptive.Trials[0]+1,combined,local,
                        opposite,prior==null?null:prior.Result(total.Cue,w.Series),
                        prior==null?null:prior.Result(total.Cue,w.Series,true))};
                var seq=trial.Pair.Sequence;
                if(seq.HasValue&&seq.Value.Context.HasValue){
                    double p=seq.Value.Context.Value.Polarity;
                    var model=backgrounds==null?null:backgrounds[total.Cue-LanguageMemory.ObjectStart];
                    trial.Background=model==null?p:model.Predict(p,w.Series,w.At);
                    double share=local==null?.5:local.BackgroundTrust.Weight(w.Series,w.At);
                    trial.Scoped=p+share*(trial.Background-p);
                }
                double context=!seq.HasValue?trial.Pair.Adaptive:seq.Value.Context.HasValue?trial.Scoped:seq.Value.Mixed;
                trial.Stream=SightContinuity.Freeze(ref streams,trial.Cue,w.Series,w.At,context,
                    history==null?null:history.Binding);
                w.SoloTrials.Add(trial);
            }
        }
        internal static void Record(ReceptiveMemory pool,ReceptiveWindow w,double[] scene,HashSet<int> uncertain){
            if(w.Sequence==null||w.Repeated.Count!=0)return;
            if(w.Sequence.Length==1&&w.Active.Count==1){
                var word=w.Active[0].Receptive;
                if(word.Solo==null)word.Solo=new SoloVision();
                if(pool.Solo==null)pool.Solo=new SoloVision();
                word.Solo.Observe(scene,uncertain);pool.Solo.Observe(scene,uncertain);
            }else if(w.SoloTrials!=null){
                int count=0;double original=0,adaptive=0;
                int comparable=0;double baseline=0,adjusted=0,mixed=0;
                int triples=0;double previous=0,one=0,two=0,revised=0,calibrated=0,pattern=0,rateMix=0,polarity=0,damped=0;
                double background=0,scoped=0;
                var window=new SightContinuity.Summary();
                foreach(var t in w.SoloTrials){
                    bool hit=scene[t.Cue]>0;
                    if(!hit&&uncertain!=null&&uncertain.Contains(t.Cue))continue;
                    SoloContrast entry;
                    var direction=t.Score(hit,out entry);
                    if(t.Stream.HasValue){
                        window.Include(t.Stream.Value,hit);
                        SightContinuity.Complete(pool.Solo.streams,t.Cue,w.Series,w.At,t.Stream.Value,hit,entry);
                    }
                    count++;
                    original+=PairedSight.Loss(t.Pair.Original,hit);
                    adaptive+=PairedSight.Loss(t.Pair.Adaptive,hit);
                    if(t.Pair.Sequence.HasValue){
                        comparable++;
                        baseline+=PairedSight.Loss(t.Pair.Adaptive,hit);
                        adjusted+=PairedSight.Loss(t.Pair.Sequence.Value.Adjusted,hit);
                        var seq=t.Pair.Sequence.Value;
                        double loss=PairedSight.Loss(seq.Mixed,hit);
                        mixed+=loss;
                        if(seq.Context.HasValue){
                            triples++;previous+=loss;
                            one+=PairedSight.Loss(seq.Context.Value.One,hit);
                            two+=PairedSight.Loss(seq.Context.Value.Blend,hit);
                            revised+=PairedSight.Loss(seq.Context.Value.Revised,hit);
                            calibrated+=PairedSight.Loss(seq.Context.Value.Calibrated,hit);
                            pattern+=PairedSight.Loss(seq.Context.Value.Pattern,hit);
                            rateMix+=PairedSight.Loss(seq.Context.Value.RateMix,hit);
                            polarity+=PairedSight.Loss(seq.Context.Value.Polarity,hit);
                            damped+=PairedSight.Loss(seq.Context.Value.Damped,hit);
                            background+=PairedSight.Loss(t.Background,hit);
                            scoped+=PairedSight.Loss(t.Scoped,hit);
                            direction.BackgroundTrust.Learn(seq.Context.Value.Polarity,t.Background,w.Series,w.At,hit);
                            SightBackground.Record(ref pool.Solo.backgrounds,t.Cue,seq.Context.Value.Polarity,w.Series,w.At,hit);
                        }
                    }
                }
                pool.Solo.Comparison.Add(count,original,adaptive);
                pool.Solo.Continuity.AddWindow(window);
                pool.Solo.SequenceComparison.Add(comparable,baseline,adjusted,mixed);
                pool.Solo.ContextComparison.Add(triples,previous,one,two,revised,calibrated,pattern,rateMix,polarity,damped,background,scoped);
                w.SoloTrials=null;
            }
        }
    }
}
