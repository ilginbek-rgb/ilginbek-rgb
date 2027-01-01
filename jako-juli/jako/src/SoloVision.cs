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
        [XmlAttribute] public long Count;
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

    public sealed class SoloObject
    {
        [XmlAttribute] public int Cue;
        [XmlAttribute] public long Hits,Unclear;
        public SoloDirection First,Second;
    }

    // Denominators include clear negatives, even before the first hit.
    // One unresolved class does not hide a confirmed neighbour.
    public sealed class SoloVision
    {
        [XmlAttribute] public long Windows;
        [XmlElement("Object")] public List<SoloObject> Objects=new List<SoloObject>();
        internal SoloObject Find(int cue){return Objects.Find(item=>item.Cue==cue);}
        void Observe(double[] scene,HashSet<int> uncertain){
            Windows++;
            for(int i=LanguageMemory.ObjectStart;i<LanguageMemory.Dimensions;i++){
                bool hit=scene[i]>0;
                if(!hit&&(uncertain==null||!uncertain.Contains(i)))continue;
                var row=Find(i);
                if(row==null){row=new SoloObject{Cue=i};Objects.Add(row);}
                if(hit)row.Hits++;else row.Unclear++;
            }
        }
        internal bool Valid(ReceptiveMemory pool,ReceptiveNeuron word=null){
            long total=word==null?pool.Windows[2]:word.Trials[2];
            if(Windows<1||Windows>total||Objects==null||
                Objects.Count>LanguageMemory.Dimensions-LanguageMemory.ObjectStart)return false;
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
                    row.First!=null&&(!row.First.Valid(clearPairs)||row.Hits==0)||
                    row.Second!=null&&(!row.Second.Valid(clearPairs)||row.Hits==0)||
                    (row.First==null?0:row.First.Count)+(row.Second==null?0:row.Second.Count)>clearPairs)return false;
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
            internal SoloObject Row;
            internal bool First;
            internal double Pooled,Word,Transfer,Combined;
            internal void Score(bool hit){
                var direction=First?Row.First:Row.Second;
                if(direction==null){
                    direction=new SoloDirection();
                    if(First)Row.First=direction;else Row.Second=direction;
                }
                direction.Score(Pooled,Word,Transfer,Combined,hit?1:0);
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
            foreach(var row in single.Objects){
                if(row.Hits==0)continue;
                var total=Find(row.Cue);
                long own=single.Windows-row.Unclear,all=Windows-total.Unclear;
                if(own<=0||all<=own)continue;
                // Shrink the difference, not the two rates separately.
                // An object always in view provides no contrast.
                double pooled=(double)total.Hits/all;
                double word=ReceptiveSynapse.Shrink(pooled,(double)row.Hits/own,own,all);
                if(Math.Abs(word-pooled)<1e-12)continue;
                var opposite=first?row.Second:row.First;
                double scale=opposite==null?0:opposite.Scale;
                double transfer=pooled+scale*(word-pooled);
                var local=first?row.First:row.Second;
                double combined=local==null?(pooled+word+transfer)/3:local.Combine(pooled,word,transfer);
                if(w.SoloTrials==null)w.SoloTrials=new List<Trial>();
                w.SoloTrials.Add(new Trial{Row=row,First=first,Pooled=pooled,Word=word,
                    Transfer=transfer,Combined=combined});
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
                foreach(var t in w.SoloTrials){
                    bool hit=scene[t.Row.Cue]>0;
                    if(hit||uncertain==null||!uncertain.Contains(t.Row.Cue))t.Score(hit);
                }
                w.SoloTrials=null;
            }
        }
    }
}
