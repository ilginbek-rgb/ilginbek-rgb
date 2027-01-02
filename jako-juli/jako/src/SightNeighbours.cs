using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class SightContinuity
    {
        // The global linear fit can attribute a U-shaped time effect to
        // a word. Compare histories near the CURRENT pause as well. This
        // grid is relative to the first completed transition per detector.
        // Store only weighted totals, never speech or a list of episodes.
        struct Location {
            static readonly double Step=Math.Log(1.25);
            internal readonly int Index;
            internal readonly double Position;
            internal readonly double Left,Right;
            internal Location(double gap,double origin){
                double x=Position=(gap-origin)/Step;
                Index=(int)Math.Floor(x);
                double v=x-Index,u=1-v;
                double length=Math.Sqrt(u*u+v*v);
                Left=u/length;Right=v/length;
            }
        }

        // Two linear basis functions per observation and per query.
        // The effective weight of an observation is their dot product,
        // exactly one at equal pauses and zero two grid steps away.
        partial struct Neighbours {
            struct Cell {
                internal long At;
                internal Row Data,Split;
            }
            Dictionary<int,Cell> cells;

            static Row Merge(Row a,Row b){
                if(b.Mass==0)return a;
                if(a.Mass==0)return b;
                double total=a.Mass+b.Mass,d=b.Time.Mean-a.Time.Mean;
                a.Time.Cross+=b.Time.Cross+d*(a.Mass*b.Hits-b.Mass*a.Hits)/total;
                a.Time.Spread+=b.Time.Spread+d*d*(a.Mass/total)*b.Mass;
                a.Time.Mean+=d*(b.Mass/total);
                a.Mass=total;a.Hits+=b.Hits;
                return a;
            }
            Row Read(int index,long step,double weight,bool split=false){
                Cell cell;
                if(weight==0||cells==null||!cells.TryGetValue(index,out cell))return default(Row);
                return (split?cell.Split:cell.Data).Scale(weight*PairedSight.ScoreWeight(step-cell.At));
            }
            void Insert(int index,long step,double weight,double gap,double value){
                if(weight==0)return;
                var point=new Row{Mass=weight,Hits=value*weight,Time=new Intervals{Mean=gap}};
                var row=Merge(Read(index,step,1),point);
                // Distant comparisons sum across bands without a query
                // kernel. Squared weights split one observation across them.
                var split=Merge(Read(index,step,1,true),point.Scale(weight));
                cells[index]=new Cell{At=step,Data=row,Split=split};
            }
            internal void Add(Location at,long step,bool previous,bool hit,double gap){
                AddValue(at,step,previous,hit?1:0,gap,1);
            }
            internal void AddValue(Location at,long step,bool previous,double value,double gap,double weight){
                if(cells==null)cells=new Dictionary<int,Cell>();
                int key=2*at.Index+(previous?1:0);
                Insert(key,step,at.Left*weight,gap,value);
                Insert(key+2,step,at.Right*weight,gap,value);
            }
            internal Row At(Location at,long step,bool previous){
                int key=2*at.Index+(previous?1:0);
                return Merge(Read(key,step,at.Left),Read(key+2,step,at.Right));
            }
        }

        double origin;
        Neighbours nearby;
        Gain nearbyTime,nearbyWord;
        double nearbyOdds;

        void PredictNearby(Neighbours own,ref Trial t){
            bool previous=t.Previous.Value;
            var at=new Location(t.LogGap,origin);
            var yes=nearby.At(at,completed,true);
            var no=nearby.At(at,completed,false);
            var local=previous?yes:no;
            var global=previous?afterHit:afterMiss;
            // Regularize the local rate with one observation at the
            // earlier pooled rate for this same preceding outcome.
            if(global.Mass>0)t.NearShift=(local.Hits-local.Mass*(global.Hits/global.Mass))/(1+local.Mass);
            t.NearWord=Separate(own.At(at,completed,true),own.At(at,completed,false),yes,no,previous,t.LogGap);
            t.NearTime=nearbyTime.Apply(t.Adjusted,t.NearShift);
            t.Near=nearbyWord.Apply(t.NearTime,t.NearWord.GetValueOrDefault());
            t.Blend=t.Combined+(t.Near-t.Combined)/(1+Math.Exp(-nearbyOdds));
            PredictTransfer(own,at,ref t);
            PredictResidual(at,ref t);
        }
        // Only confirmed, nonduplicate outcomes reach this method.
        void LearnNearby(Trial t,bool hit,Binding word){
            if(completed==1)origin=t.LogGap;
            var at=new Location(t.LogGap,origin);
            nearby.Add(at,completed,t.Previous.Value,hit,t.LogGap);
            if(word!=null)word.Add(completed,t.Previous.Value,hit,t.LogGap,origin);
            nearbyTime.Add(t.NearShift,t.Adjusted,hit);
            nearbyWord.Add(t.NearWord.GetValueOrDefault(),t.NearTime,hit);
            nearbyOdds=Keep*nearbyOdds+2*(PairedSight.Loss(t.Combined,hit)-PairedSight.Loss(t.Near,hit));
            LearnTransfer(at,t,hit);
            LearnResidual(at,t,hit);
        }
    }
}
