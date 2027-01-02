using System;

namespace Tunek
{
    // One observer per uninterrupted sensory stream. The first five whole
    // body ticks after selection are aligned by index, never by frame count.
    // The raw stress channel is distinct from stress plus feather sensation.
    internal sealed class StressCourse
    {
        const double Keep=.97;
        internal struct Forecast {
            internal double Start,WithCue,Adaptive,Share,StartError,AdaptiveError;
            internal bool Comparable;
        }
        internal struct Reading {
            internal double At,Deviation;
            internal Forecast? Before;
        }
        static bool Ready(double mass,double squares){
            return mass>=1&&squares>0&&mass*mass>=6*squares;
        }
        struct Moments {
            internal double Mass,Squares,X,Y,XX,XY;
            internal void Add(double x,double y,double w){
                Mass=Keep*Mass+w;Squares=Keep*Keep*Squares+w*w;
                XX*=Keep;XY*=Keep;
                if(w==0)return;
                double r=w/Mass,dx=x-X,dy=y-Y;
                X+=r*dx;Y+=r*dy;
                XX+=w*dx*(x-X);XY+=w*dx*(y-Y);
            }
        }
        struct Errors {
            internal double Mass,Squares,Cross,Power,Base,Learned;
            internal void Add(Forecast? before,double y,double credit){
                var p=before.GetValueOrDefault();
                double w=before.HasValue?credit:0;
                double gap=p.WithCue-p.Start,residual=y-p.Start,error=y-p.Adaptive;
                Mass=Keep*Mass+w;Squares=Keep*Keep*Squares+w*w;
                Cross=Keep*Cross+w*gap*residual;Power=Keep*Power+w*gap*gap;
                Base=Keep*Base+w*residual*residual;Learned=Keep*Learned+w*error*error;
            }
        }
        Moments pooled;
        readonly Moments[] group=new Moments[SensoryCircuit.Channels];
        readonly Errors[] scores=new Errors[SensoryCircuit.Channels];

        // First regress on the starting level. Project that same level
        // out of the cue indicator before estimating its extra contribution.
        // Penalize only the additional coefficient by one unit of weight.
        Forecast? Predict(int index,double x){
            var a=pooled;var c=group[index];
            if(!Ready(c.Mass,c.Squares)||!Ready(a.Mass-c.Mass,a.Squares-c.Squares))return null;
            double dx=x-a.X,xz=c.Mass*(c.X-a.X);
            double zz=c.Mass*(1-c.Mass/a.Mass),zy=c.Mass*(c.Y-a.Y);
            double indicator=1-c.Mass/a.Mass,baseLine=a.Y;
            if(a.XX>1e-14*a.Mass){
                baseLine+=dx*a.XY/a.XX;
                indicator-=dx*xz/a.XX;
                zz-=xz*xz/a.XX;zy-=xz*a.XY/a.XX;
            }
            // No separate cue comparison if its presence can be inferred
            // exactly from the starting level.
            if(!(zz>1e-10*a.Mass))return null;
            double extra=indicator*zy/(1+zz);
            // The three middle values and the last endpoint lie in [0,1].
            double low=-.5*(x+1),high=1-.5*x;
            double start=Math.Max(low,Math.Min(high,baseLine));
            double cueValue=Math.Max(low,Math.Min(high,baseLine+extra));
            var e=scores[index];
            bool ready=Ready(e.Mass,e.Squares);
            double share=ready?Life.Unit(e.Cross/(e.Power+1e-12*e.Mass)):0;
            return new Forecast{Start=start,WithCue=cueValue,Share=share,
                Adaptive=start+share*(cueValue-start),Comparable=ready,
                StartError=ready?Math.Sqrt(e.Base/e.Mass):0,
                AdaptiveError=ready?Math.Sqrt(e.Learned/e.Mass):0};
        }

        int cue=-1,count;
        double tick,last,initial,middle;
        internal Forecast? Pending {get;private set;}
        internal Reading? Latest {get;private set;}
        internal void Cancel(){
            cue=-1;count=0;initial=middle=tick=last=0;Pending=null;
        }
        internal void Clear(){
            Cancel();Latest=null;pooled=default(Moments);
            Array.Clear(group,0,group.Length);Array.Clear(scores,0,scores.Length);
        }
        internal void Open(int index,double now){
            Cancel();
            if(index<0||index>=group.Length||!SensoryTrace.Finite(now))return;
            cue=index;tick=Math.Floor(now);
        }
        internal void Sample(double at,double stress){
            if(cue<0)return;
            if(at==tick){
                if(count>0&&stress!=last)Cancel();
                return;
            }
            if(count==5&&at>tick&&SensoryTrace.Finite(at))return;
            if(at!=tick+1||!SensoryTrace.Finite(at)||!(stress>=0&&stress<=1)){Cancel();return;}
            tick=at;last=stress;count++;
            if(count==1){initial=stress;Pending=Predict(cue,initial);}
            else if(count<5)middle+=stress;
        }
        // Only a validated outcome settles the forecast. A short episode
        // supplies neither an example nor a decay step. The panel dates the
        // result to the fifth sample, even if settlement comes much later.
        internal void Close(int index,double now,double credit){
            if(cue==index&&count==5&&SensoryTrace.Finite(now)&&now>=tick&&credit>0&&credit<=1){
                double y=middle/3-.5*(initial+last);
                Latest=new Reading{At=tick,Deviation=y,Before=Pending};
                pooled.Add(initial,y,credit);
                for(int i=0;i<group.Length;i++){
                    group[i].Add(initial,y,i==cue?credit:0);
                    scores[i].Add(i==cue?Pending:null,y,credit);
                }
            }
            Cancel();
        }
    }
}
