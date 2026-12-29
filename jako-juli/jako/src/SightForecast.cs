using System;
using System.Collections.Generic;

namespace Tunek
{
    // One session, no saved vocabulary, speech, images or links to a motor.
    // Ask whether a detector class missing at decode becomes confirmed later.
    internal sealed class SightForecast
    {
        const int Kinds=LanguageMemory.Dimensions-LanguageMemory.ObjectStart;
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
        }
        readonly Counts[] all=new Counts[Kinds];
        readonly Dictionary<int,Counts[]> learned=new Dictionary<int,Counts[]>();
        readonly Candidate[] pending=new Candidate[Kinds];
        double at,through,end,lastEnd=double.NegativeInfinity;
        int word,frames;
        internal bool Active {get;private set;}
        internal long Completed {get;private set;}
        internal long Scored {get;private set;}
        internal double PooledError {get;private set;}
        internal double WordError {get;private set;}
        internal long Trials(int kind){return all[kind].Trials;}
        internal long Hits(int kind){return all[kind].Hits;}
        internal void Interrupt(){
            Active=false;word=frames=0;
            Array.Clear(pending,0,pending.Length);
        }
        internal void Clear(){
            Interrupt();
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
            Counts[] prior;
            if(!learned.TryGetValue(number,out prior))return;
            // Eligibility and both probabilities are fixed before the outcome.
            for(int k=1;k<Kinds;k++){
                if(all[k].Hits==0||prior[k].Trials==0||prior[k].Trials>=all[k].Trials)continue;
                pending[k].Test=true;
                pending[k].Pooled=all[k].Probability;
                pending[k].Word=prior[k].Probability;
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
            Counts[] own;
            if(!learned.TryGetValue(word,out own))learned.Add(word,own=new Counts[Kinds]);
            for(int k=1;k<Kinds;k++){
                var p=pending[k];
                if(p.Exclude||p.EverSeen&&!p.Confirmed)continue;
                if(p.Test){
                    Scored++;
                    PooledError+=(Loss(p.Pooled,p.Confirmed)-PooledError)/Scored;
                    WordError+=(Loss(p.Word,p.Confirmed)-WordError)/Scored;
                }
                own[k].Add(p.Confirmed);
                all[k].Add(p.Confirmed);
            }
            Completed++;
            lastEnd=end;
            Interrupt();
        }
    }
}
