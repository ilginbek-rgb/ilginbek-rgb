using System;
using System.Collections.Generic;

namespace Tunek
{
    public sealed partial class FormMemory
    {
        // A displacement is in retinal pixels. It includes any motion
        // of the eye. No world coordinates or object labels are available.
        internal struct DriftScore {
            internal double Gain,Stationary,Estimated;
            internal bool Reliable;
            // Keep subpixel differences out of the report.
            internal int Evidence {
                get{return !Reliable?0:Stationary-Estimated>=1?1:Estimated-Stationary>=1?-1:0;}
            }
        }

        // Fit one signed multiplier of the preceding velocity. The dot
        // product is unchanged on rotating both displacements together.
        // Evaluate each forecast before learning from its outcome.
        // Penalize the slope with four mean stationary losses. Both
        // decay constants are in seconds of acquisition time.
        internal sealed class DriftFit {
            DateTime last;
            double mass,squares,power,cross,baseline,loss,recentGain;
            internal DriftScore Compare(DateTime at,double x,double y,double dx,double dy,bool direct){
                if(at<=last)return new DriftScore();
                double elapsed=(at-last).TotalSeconds;
                double age=Math.Exp(-elapsed/45);
                double n=mass*age;
                double gain=n>=1&&power>0?Math.Max(-1,Math.Min(1,age*cross/(age*power+4*baseline/mass))):0;
                double a=dx-gain*x,b=dy-gain*y;
                double old=dx*dx+dy*dy,current=a*a+b*b;
                var score=new DriftScore{Gain=gain,Stationary=Math.Sqrt(old),Estimated=Math.Sqrt(current),
                    Reliable=n>=1&&mass*mass>=6*squares&&loss<baseline&&recentGain>0};
                if(direct){
                    mass=n+1;squares=age*age*squares+1;
                    power=age*power+x*x+y*y;cross=age*cross+x*dx+y*dy;
                    baseline=age*baseline+old;loss=age*loss+current;
                    // A long run of good predictions must not hide a
                    // recent change. Score the same forecasts on both clocks.
                    recentGain=Math.Exp(-elapsed/5)*recentGain+(old-current);
                    last=at;
                }
                return score;
            }
        }

        // Short windows contain only unambiguous direct measurements.
        // Consecutive windows can share an endpoint but never a step.
        struct DriftWindow {
            internal TurnPoint Start,Middle;
            internal DriftWindow(TurnPoint start){Start=start;Middle=new TurnPoint();}
        }
        readonly Dictionary<LearnedForm,DriftFit> roomDrift=new Dictionary<LearnedForm,DriftFit>();
        readonly Dictionary<LearnedForm,DriftFit> meshDrift=new Dictionary<LearnedForm,DriftFit>();
        string driftStream;
        internal int TurnSupported {get;private set;}
        internal int TurnConflicted {get;private set;}

        DriftScore CompareDrift(TurnTrace prior,TurnTrace current){
            var end=current.Last;
            current.Window=new DriftWindow(end);
            if(prior==null)return new DriftScore();
            var span=prior.Window;
            var a=span.Start;var b=span.Middle;
            bool first=b.At==DateTime.MinValue;
            double dt=(end.At-(first?a:b).At).TotalSeconds;
            if(!(dt>0&&dt<=1.5))return new DriftScore();
            // Throttle by acquisition time. Intermediate captures may
            // break continuity, but never multiply a step's credit.
            if(dt<.12){
                current.Window=span;
                return new DriftScore();
            }
            if(first){
                if(a.Area.Near(end.Area)){
                    span.Middle=end;
                    current.Window=span;
                }
                return new DriftScore();
            }
            double ratio=dt/(b.At-a.At).TotalSeconds;
            if(ratio<.5){
                current.Window=span;
                return new DriftScore();
            }
            if(ratio>2||!b.Area.Near(end.Area))return new DriftScore();
            double x=b.Area.X-a.Area.X,y=b.Area.Y-a.Area.Y;
            if(x*x+y*y<1)return new DriftScore();
            var bank=current.View.External?meshDrift:roomDrift;
            var key=Patterns[current.Index];
            DriftFit fit;
            if(!bank.TryGetValue(key,out fit)){
                if(current.Tentative)return new DriftScore();
                bank.Add(key,fit=new DriftFit());
            }
            return fit.Compare(end.At,ratio*x,ratio*y,end.Area.X-b.Area.X,end.Area.Y-b.Area.Y,!current.Tentative);
        }
        void ReportTurn(TurnTrace turn){
            PossibleTurn++;
            if(turn.Drift.Evidence>0)TurnSupported++;
            if(turn.Drift.Evidence<0)TurnConflicted++;
        }
    }
}
