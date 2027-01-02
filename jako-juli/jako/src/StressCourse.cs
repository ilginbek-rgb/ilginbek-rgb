using System;

namespace Tunek
{
    // One observer per uninterrupted sensory stream. The first three and five
    // body ticks after selection have independent fits and evidence clocks.
    // The raw stress channel is distinct from stress plus feather sensation.
    internal sealed partial class StressCourse
    {
        const double Keep=.97;
        internal struct Forecast {
            internal double Start,WithCue,Adaptive,Share,StartError,AdaptiveError;
            internal bool Comparable;
        }
        internal struct Reading {
            internal double At,ConfirmedAt,Deviation;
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
        sealed class Fit {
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
                // The middle average and the last endpoint lie in [0,1].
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
            internal Forecast? Pending {get;private set;}
            internal Reading? Latest {get;private set;}
            internal void Freeze(int index,double initial){Pending=Predict(index,initial);}
            internal void Cancel(){Pending=null;}
            internal void Clear(){
                Cancel();Latest=null;pooled=default(Moments);
                Array.Clear(group,0,group.Length);Array.Clear(scores,0,scores.Length);
            }
            internal void Complete(int cue,double tick,double now,double initial,double y,double weight){
                Latest=new Reading{At=tick,ConfirmedAt=now,Deviation=y,Before=Pending};
                pooled.Add(initial,y,weight);
                for(int i=0;i<group.Length;i++){
                    group[i].Add(initial,y,i==cue?weight:0);
                    scores[i].Add(i==cue?Pending:null,y,weight);
                }
            }
        }

        readonly Fit three=new Fit(),five=new Fit();
        int cue=-1,count;
        double tick,last,initial,middle,early,weight;
        internal Forecast? Pending {get{return five.Pending;}}
        internal Reading? Latest {get{return five.Latest;}}
        internal Forecast? PendingEarly {get{return three.Pending;}}
        internal Reading? Early {get{return three.Latest;}}
        internal void Cancel(){
            priorAlert=default(PreviousAlert);
            cue=-1;count=0;initial=middle=tick=last=early=weight=0;
            firstChange=fourth=0;PendingTrend=null;
            three.Cancel();five.Cancel();CancelSignal();
        }
        internal void Clear(){
            Cancel();three.Clear();five.Clear();ResetTrend();
            Array.Clear(signals,0,signals.Length);
            Array.Clear(peaks,0,peaks.Length);
            Array.Clear(peakScores,0,peakScores.Length);
            Array.Clear(details,0,details.Length);
            Array.Clear(neighbours,0,neighbours.Length);
            Array.Clear(residualScores,0,residualScores.Length);
            Array.Clear(detailScores,0,detailScores.Length);
            Array.Clear(orders,0,orders.Length);
            Array.Clear(scales,0,scales.Length);
        }
        // Freeze cue strength at selection. A delay between the end of
        // a measured window and validation must not reweight that window.
        internal void Open(int index,double now,double strength=1){
            if(cue>=0)Cancel();
            if(index<0||index>=SensoryCircuit.Channels||!SensoryTrace.Finite(now)||
                !(strength>0&&strength<=1)){Cancel();return;}
            if(now<=priorAlert.Confirmed)priorAlert=default(PreviousAlert);
            cue=index;tick=Math.Floor(now);weight=strength;
        }
        internal void Sample(double at,double stress,double rise=0,double peak=0){
            if(cue<0)return;
            if(at==tick){
                if(count>0&&stress!=last)Cancel();
                else if(count==2&&rise!=signedRise)CancelSignal();
                else if(count==2&&peak!=signalPeak)CancelPeak();
                return;
            }
            if(count==5&&at>tick&&SensoryTrace.Finite(at))return;
            if(at!=tick+1||!SensoryTrace.Finite(at)||!(stress>=0&&stress<=1)){Cancel();return;}
            tick=at;last=stress;count++;
            if(count==1){
                initial=stress;
                three.Freeze(cue,initial);five.Freeze(cue,initial);
            }else if(count<5){
                if(count==2){firstChange=stress-initial;PendingTrend=PredictTrend();FreezeSignal(rise,peak);}
                if(count==3)early=middle-.5*(initial+stress);
                if(count==4)fourth=stress;
                middle+=stress;
            }
        }
        // ReliefHistory validates the outcome. A short episode has an
        // observed end before the next body tick. A missing tick with
        // the episode still open is a gap and invalidates the interval.
        internal void Close(int index,double now){
            PreviousAlert next=default(PreviousAlert);
            if(cue==index&&count>=3&&SensoryTrace.Finite(now)&&now>=tick&&(count==5||now<tick+1)){
                three.Complete(cue,tick-(count-3),now,initial,early,weight);
                if(count==5){
                    five.Complete(cue,tick,now,initial,middle/3-.5*(initial+last),weight);
                    CompleteTrend();
                    if(signalPeak>0)next=new PreviousAlert{Valid=true,Cue=cue,Word=signedRise<0,
                        Band=PeakIndex(signalPeak),At=tick-3,Confirmed=now,Weight=weight,Peak=signalPeak};
                }else Trend=null;
            }
            Cancel();
            priorAlert=next;
        }
    }
}
