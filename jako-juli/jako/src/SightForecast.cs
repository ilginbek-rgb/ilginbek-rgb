using System;
using System.Collections.Generic;

namespace Tunek
{
    // One session, no saved vocabulary, speech, images or links to a motor.
    // Ask whether a detector class missing at decode becomes confirmed later.
    internal sealed class SightForecast
    {
        const int Kinds=LanguageMemory.Dimensions-LanguageMemory.ObjectStart;
        // Four outcomes per key form a short comparison. Never remove an
        // observation from the original full-session word or class counts.
        struct Recent
        {
            byte bits;
            internal int Size,Hits;
            internal double Probability {get{return (1.0+Hits)/(2.0+Size);}}
            internal void Add(bool hit){
                if(Size==4)Hits-=bits>>3;
                else Size++;
                if(hit)Hits++;
                bits=(byte)(((bits<<1)&15)|(hit?1:0));
            }
        }
        struct History
        {
            internal Counts Total;
            internal Recent Tail;
            internal void Add(bool hit,ref Counts shortPool){
                Total.Add(hit);
                shortPool.Trials-=Tail.Size;shortPool.Hits-=Tail.Hits;
                Tail.Add(hit);
                shortPool.Trials+=Tail.Size;shortPool.Hits+=Tail.Hits;
            }
        }
        struct Sequence
        {
            internal bool? Older,Last;
            internal Recent AfterHit,AfterMiss;
            Recent missMiss,missHit,hitMiss,hitHit;
            internal void Break(){Older=Last=null;}
            internal double PairProbability {
                get{
                    if(Older==true)return Last==true?hitHit.Probability:hitMiss.Probability;
                    return Last==true?missHit.Probability:missMiss.Probability;
                }
            }
            internal double Probability {get{return Last==true?AfterHit.Probability:AfterMiss.Probability;}}
            internal void Add(bool hit){
                // The two predecessors must come from one uninterrupted run.
                // Keep learned transitions across a gap, never a partial key.
                if(Older==true){
                    if(Last==true)hitHit.Add(hit);else hitMiss.Add(hit);
                }else if(Older==false){
                    if(Last==true)missHit.Add(hit);else missMiss.Add(hit);
                }
                if(Last==true)AfterHit.Add(hit);
                if(Last==false)AfterMiss.Add(hit);
                Older=Last;Last=hit;
            }
        }
        struct Counts
        {
            internal long Trials,Hits;
            internal double Probability {get{return (1.0+Hits)/(2.0+Trials);}}
            internal void Add(bool hit){Trials++;if(hit)Hits++;}
        }
        struct Candidate
        {
            internal bool Exclude,Seen,Previous,EverSeen,Confirmed,Test;
            internal double Pooled,Word;
            internal bool Compare,ComparePair;
            internal double ShortPool,ShortWord,PreviousOutcome,PreviousPair;
        }
        readonly Counts[] all=new Counts[Kinds];
        readonly Dictionary<int,History[]> learned=new Dictionary<int,History[]>();
        readonly Sequence[] sequence=new Sequence[Kinds];
        readonly Counts[] shortPool=new Counts[Kinds];
        readonly Candidate[] pending=new Candidate[Kinds];
        double at,through,end,lastEnd=double.NegativeInfinity;
        int word,frames;
        internal bool Active {get;private set;}
        internal long Completed {get;private set;}
        internal long Scored {get;private set;}
        internal double PooledError {get;private set;}
        internal double WordError {get;private set;}
        // The three controls always score exactly the same observations.
        internal long Compared {get;private set;}
        internal double ShortPoolError {get;private set;}
        internal double ShortWordError {get;private set;}
        internal double SequenceError {get;private set;}
        // Match all three estimates again on the subset with two predecessors.
        internal long PairCompared {get;private set;}
        internal double PairWordError {get;private set;}
        internal double PairSingleError {get;private set;}
        internal double PairSequenceError {get;private set;}
        internal long Trials(int kind){return all[kind].Trials;}
        internal long Hits(int kind){return all[kind].Hits;}
        internal void Interrupt(){
            for(int k=1;k<Kinds;k++)sequence[k].Break();
            CloseWindow();
        }
        void CloseWindow(){
            Active=false;word=frames=0;
            Array.Clear(pending,0,pending.Length);
        }
        internal void Clear(){
            Interrupt();
            Array.Clear(sequence,0,sequence.Length);Array.Clear(shortPool,0,shortPool.Length);
            Compared=0;ShortPoolError=ShortWordError=SequenceError=0;
            PairCompared=0;PairWordError=PairSingleError=PairSequenceError=0;
            learned.Clear();Array.Clear(all,0,all.Length);
            Completed=Scored=0;PooledError=WordError=0;
            lastEnd=double.NegativeInfinity;
        }
        internal void Start(int number,double clipStart,double decoded,double capture,IEnumerable<int> visible){
            // A new trial needs distinct sound and opening image evidence.
            if(Active||number>=0||!SensoryTrace.Finite(decoded)||!SensoryTrace.Finite(capture)||
                !(clipStart>=0&&clipStart<=decoded&&capture>=0&&capture<=decoded)||
                !VisualClock.By(decoded,capture+LanguageScenes.SightLifetime)||
                VisualClock.By(clipStart,lastEnd)||VisualClock.By(capture,lastEnd))return;
            at=decoded;through=capture;end=decoded+LanguageScenes.Window;
            word=number;Active=true;
            foreach(int k in visible)if(k>0&&k<Kinds)pending[k].Exclude=true;
            History[] prior;
            if(!learned.TryGetValue(number,out prior))return;
            // Eligibility and all probabilities are fixed before the outcome.
            for(int k=1;k<Kinds;k++){
                if(all[k].Hits==0||prior[k].Total.Trials==0||prior[k].Total.Trials>=all[k].Trials)continue;
                pending[k].Test=true;
                pending[k].Pooled=all[k].Probability;
                pending[k].Word=prior[k].Total.Probability;
                if(!sequence[k].Last.HasValue)continue;
                pending[k].Compare=true;
                pending[k].ShortPool=shortPool[k].Probability;
                pending[k].ShortWord=prior[k].Tail.Probability;
                pending[k].PreviousOutcome=sequence[k].Probability;
                if(!sequence[k].Older.HasValue)continue;
                pending[k].ComparePair=true;
                pending[k].PreviousPair=sequence[k].PairProbability;
            }
        }
        internal void Frame(double captured,RoomItem[] items,bool unresolved){
            if(!Active||!SensoryTrace.Finite(captured)||captured<=through)return;
            if(!VisualClock.By(captured,end)){
                Finish();return;
            }
            if(unresolved||items==null||!VisualClock.By(captured,through+LanguageScenes.SightLifetime)){
                Interrupt();return;
            }
            through=captured;
            // A delayed pre-decode frame can withdraw a candidate. It can
            // never confirm an appearance or advance the outcome counter.
            if(VisualClock.By(captured,at)){
                foreach(var item in items)if(item.Class>0&&item.Class<Kinds)pending[item.Class].Exclude=true;
                return;
            }
            frames++;
            for(int k=1;k<Kinds;k++)pending[k].Seen=false;
            foreach(var item in items){
                int k=item.Class;
                if(k<1||k>=Kinds)continue;
                pending[k].Seen=true;
                if(pending[k].Previous)pending[k].Confirmed=true;
            }
            for(int k=1;k<Kinds;k++){
                pending[k].Previous=pending[k].Seen;
                if(pending[k].Seen)pending[k].EverSeen=true;
            }
            if(captured>=end)Finish();
        }
        internal void Expire(double now){
            if(Active&&now>=end+LanguageScenes.DeliveryLimit)Finish();
        }
        static double Loss(double probability,bool hit){
            double error=probability-(hit?1:0);
            return error*error;
        }
        void Finish(){
            if(frames<2||!VisualClock.By(end,through+LanguageScenes.SightLifetime)){
                Interrupt();return;
            }
            History[] own;
            if(!learned.TryGetValue(word,out own))learned.Add(word,own=new History[Kinds]);
            for(int k=1;k<Kinds;k++){
                var p=pending[k];
                if(p.Exclude||p.EverSeen&&!p.Confirmed){
                    sequence[k].Break();
                    continue;
                }
                if(p.Test){
                    Scored++;
                    PooledError+=(Loss(p.Pooled,p.Confirmed)-PooledError)/Scored;
                    WordError+=(Loss(p.Word,p.Confirmed)-WordError)/Scored;
                }
                if(p.Compare){
                    Compared++;
                    ShortPoolError+=(Loss(p.ShortPool,p.Confirmed)-ShortPoolError)/Compared;
                    ShortWordError+=(Loss(p.ShortWord,p.Confirmed)-ShortWordError)/Compared;
                    SequenceError+=(Loss(p.PreviousOutcome,p.Confirmed)-SequenceError)/Compared;
                }
                if(p.ComparePair){
                    PairCompared++;
                    PairWordError+=(Loss(p.ShortWord,p.Confirmed)-PairWordError)/PairCompared;
                    PairSingleError+=(Loss(p.PreviousOutcome,p.Confirmed)-PairSingleError)/PairCompared;
                    PairSequenceError+=(Loss(p.PreviousPair,p.Confirmed)-PairSequenceError)/PairCompared;
                }
                sequence[k].Add(p.Confirmed);
                own[k].Add(p.Confirmed,ref shortPool[k]);
                all[k].Add(p.Confirmed);
            }
            Completed++;
            lastEnd=end;
            CloseWindow();
        }
    }
}
