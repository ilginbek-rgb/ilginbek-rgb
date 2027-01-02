using System;
using System.Collections.Generic;

namespace Tunek
{
    // Only retinal measurements, never a scene identifier or a physical
    // orientation. This short trace does not enter the saved prototype.
    internal struct FormFootprint {
        internal double X,Y;
        internal int Pixels;
        internal bool Near(FormFootprint other){
            double x=X-other.X,y=Y-other.Y;
            return Math.Min(Pixels,other.Pixels)>=.45*Math.Max(Pixels,other.Pixels)&&
                x*x+y*y<=Math.Max(4,.25*Math.Min(Pixels,other.Pixels));
        }
    }

    public sealed partial class FormMemory
    {
        struct TurnPoint {
            internal DateTime At;
            internal double X,Y;
            internal FormFootprint Area;
            internal double AngleTo(TurnPoint next){
                // Axis codes turn twice per physical turn. Work with
                // oriented differences so 179 to 1 degrees is a short arc.
                return .5*Math.Atan2(X*next.Y-Y*next.X,X*next.X+Y*next.Y);
            }
            internal bool Predicts(TurnPoint middle,TurnPoint end){
                double first=(middle.At-At).TotalSeconds,last=(end.At-middle.At).TotalSeconds;
                if(!(first>0&&last>0&&last<=2*first&&first+last<=3))return false;
                double before=AngleTo(middle),change=middle.AngleTo(end);
                if(before*change<=0||Math.Abs(before)<2*Math.PI/180)return false;
                double error=Math.Abs(change-before*(last/first));
                // Extrapolation must beat a stationary view by a factor
                // of two as well as being close in absolute angle.
                return error<=2*Math.PI/180&&2*error<Math.Abs(change);
            }
        }

        sealed class TurnTrace {
            internal int Index;
            internal Candidate View;
            internal TurnPoint First,Last;
            internal bool Tentative;
            internal DriftWindow Window;
            internal DriftScore Drift;
        }
        readonly List<TurnTrace> turns=new List<TurnTrace>();
        internal int PossibleTurn {get;private set;}
        int TurnIndex(Candidate c){
            if(c.Match==Ambiguous||c.Appearance.Axis==null||c.Area.Pixels==0)return Novel;
            if(c.Match>=0)return c.Match;
            // Do not relax colour, contour, fine shape or competition.
            // A novel view can be considered only when the axis alone
            // rejected a unique appearance that was just in sight.
            if(!turns.Exists(t=>t.View.External==c.External&&t.View.Stream==c.Stream))return Novel;
            var a=c.Appearance;
            return Match(new FormSignal(a.Raw,a.Graded,a.Spread,a.Contrast,a.Outline,a.CrossBands,a.Detail));
        }
        void ReadTurns(List<Candidate> views,DateTime lastRoom,DateTime lastMesh){
            PossibleTurn=TurnSupported=TurnConflicted=0;
            var next=new List<TurnTrace>();
            foreach(var c in views)c.TurnIndex=TurnIndex(c);
            foreach(var c in views){
                int index=c.TurnIndex;
                if(index<0||c.Copies!=1||c.Covered||Patterns[index].ShapeAxis==null||
                    Patterns[index].ShapeAxis.Visits<2)continue;
                if(views.Exists(v=>v!=c&&v.External==c.External&&v.TurnIndex==index))continue;
                var axis=c.Appearance.Axis;
                var point=new TurnPoint{At=c.Sample,Area=c.Area,X=2*axis[0]-1,Y=2*axis[1]-1};
                if(point.X*point.X+point.Y*point.Y<.25)continue;
                var prior=turns.Find(t=>t.Index==index&&t.View.External==c.External&&t.View.Stream==c.Stream);
                if(c.Sample<=(c.External?lastMesh:lastRoom)){
                    // A redraw can preserve an identical reading, never
                    // create a trajectory or supply another time interval.
                    if(prior!=null&&c.Sample==prior.Last.At&&c.Area.Equals(prior.Last.Area)&&
                        c.Appearance.Same(prior.View.Appearance)&&c.Match==prior.View.Match){
                        next.Add(prior);
                        if(prior.Tentative)ReportTurn(prior);
                    }
                    continue;
                }
                bool follow=prior!=null&&!prior.Tentative&&prior.Last.Area.Near(c.Area)&&
                    CareReading.Recent(point.At,prior.Last.At,1.5);
                if(c.Match==Novel){
                    if(!follow||!prior.First.Predicts(prior.Last,point))continue;
                    var tentative=new TurnTrace{Index=index,View=c,Last=point,Tentative=true};
                    tentative.Drift=CompareDrift(prior,tentative);
                    ReportTurn(tentative);
                    next.Add(tentative);
                    continue;
                }
                var start=point;
                if(follow){
                    start=prior.First;
                    // Keep the baseline through small steps. A fresh
                    // stationary sample ends motion, a reversal starts
                    // the next estimate at the preceding extremum.
                    double step=prior.Last.AngleTo(point);
                    if(step==0)start=point;
                    else if(!CareReading.Recent(point.At,start.At,1.5)||
                        start.AngleTo(prior.Last)*step<0)start=prior.Last;
                }
                var direct=new TurnTrace{Index=index,View=c,First=start,Last=point};
                CompareDrift(follow?prior:null,direct);
                next.Add(direct);
            }
            turns.Clear();turns.AddRange(next);
        }
    }
}
