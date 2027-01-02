using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class SightContinuity
    {
        partial struct Neighbours {
            // Does the familiar word predict a different change after a
            // detection than after a miss at OTHER pauses? Compare within
            // bands before pooling. No list of encounters is retained.
            internal double? Distant(Neighbours all,Location query,long step,bool previous){
                if(cells==null)return null;
                double evidence=0,product=0;
                foreach(var entry in cells){
                    int key=entry.Key;
                    if((key&1)!=0)continue;
                    // An observation contributes to at most two adjacent
                    // bands. Leave a guard band so no local observation
                    // also supplies this contrast, even at a grid knot.
                    if(Math.Abs(key/2-query.Position)<=2+1e-10)continue;
                    var miss=Remainder.Remove(all.Read(key,step,1,true),Read(key,step,1,true),0);
                    if(miss.Power<1e-8)continue;
                    var hit=Remainder.Remove(all.Read(key+1,step,1,true),Read(key+1,step,1,true),0);
                    if(hit.Power<1e-8)continue;
                    // Remove a separate main word effect in each band.
                    // Only the difference between the two slopes is shared.
                    double total=hit.Power+miss.Power;
                    evidence+=hit.Power*miss.Power/total;
                    product+=(hit.Cross*miss.Power-miss.Cross*hit.Power)/total;
                }
                if(evidence==0)return null;
                // Unit penalty on the common interaction. Evaluate on a
                // balanced design, independent of distant word frequencies.
                return Signed((previous ? .25 : -.25)*product/(1+evidence));
            }
        }

        // Learn from errors near the query pause. Two alternatives to the
        // earlier blend: keep just the timing baseline or also transfer
        // the association. Their scores share exactly the same outcomes.
        // Once a local word comparison is possible, defer to the old
        // blend. Validation scores cover only the earlier evidence gap.
        struct Scores {
            internal long At;
            internal double Time,Transfer;
        }
        Gain transferGain;
        Dictionary<int,Scores> scores;
        Scores Earlier(int index){
            Scores s;
            if(scores==null||!scores.TryGetValue(index,out s))return default(Scores);
            double age=PairedSight.ScoreWeight(completed-s.At);
            s.Time*=age;s.Transfer*=age;
            return s;
        }
        void PredictTransfer(Neighbours own,Location at,ref Trial t){
            t.DistantWord=own.Distant(nearby,at,completed,t.Previous.Value);
            t.Transfer=transferGain.Apply(t.NearTime,t.DistantWord.GetValueOrDefault());
            t.Revised=t.Blend;
            if(!t.DistantWord.HasValue||t.NearWord.HasValue)return;
            var a=Earlier(at.Index);var b=Earlier(at.Index+1);
            double time=Math.Exp(at.Left*a.Time+at.Right*b.Time);
            double transfer=Math.Exp(at.Left*a.Transfer+at.Right*b.Transfer);
            t.Revised=(t.Blend+time*t.NearTime+transfer*t.Transfer)/(1+time+transfer);
        }
        void RecordScore(int index,double weight,Trial t,bool hit){
            if(weight==0)return;
            var s=Earlier(index);
            double original=PairedSight.Loss(t.Blend,hit);
            s.Time+=2*weight*(original-PairedSight.Loss(t.NearTime,hit));
            s.Transfer+=2*weight*(original-PairedSight.Loss(t.Transfer,hit));
            s.At=completed;
            scores[index]=s;
        }
        void LearnTransfer(Location at,Trial t,bool hit){
            transferGain.Add(t.DistantWord.GetValueOrDefault(),t.NearTime,hit);
            if(!t.DistantWord.HasValue||t.NearWord.HasValue)return;
            if(scores==null)scores=new Dictionary<int,Scores>();
            RecordScore(at.Index,at.Left,t,hit);
            RecordScore(at.Index+1,at.Right,t,hit);
        }
    }
}
