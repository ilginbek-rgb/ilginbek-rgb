using System;

namespace Tunek
{
    // One example per observed loss and return of support. No access to
    // flight plans, destinations or intended leg poses. Both the average
    // and the relationship to prior joint signals are learned in session.
    internal sealed class HockReturn
    {
        const double Window=PlantarAfferents.WindowMs*PlantarAfferents.Step;
        internal struct Trial {
            internal long Prior,Contrast;
            internal double Boundary,Issued,At,LastUnloaded,Average,Prediction,Observed;
            internal bool Varied;
        }
        // Weighted centred moments keep a persistent bias towards one
        // foot out of the learned slope. A constant cue predicts the mean.
        struct Fit {
            const double Retain=.95,Ridge=1;
            internal long Count;
            double mass,x,y,xx,xy,yy;
            internal Trial Issue(long contrast,double boundary,double now){
                double mean=Count==0?.5:y;
                return new Trial{Prior=Count,Contrast=contrast,Boundary=boundary,Issued=now,Average=mean,
                    Varied=xx>1e-10&&yy>1e-10,
                    Prediction=Math.Max(0,Math.Min(1,mean+(contrast-x)*xy/(Ridge+xx)))};
            }
            internal void Learn(Trial t){
                double dx=t.Contrast-x,dy=t.Observed-y;
                mass=Retain*mass+1;
                x+=dx/mass;y+=dy/mass;
                xx=Retain*xx+dx*(t.Contrast-x);
                xy=Retain*xy+dx*(t.Observed-y);
                yy=Retain*yy+dy*(t.Observed-y);
                if(Count<long.MaxValue)Count++;
            }
        }
        struct Episode {
            internal bool Armed,Unloaded;
            internal long Prefix;
            internal double Boundary,LastUnloaded;
            internal Trial? Forecast;
        }
        Fit learned;
        Episode previous,current;
        Trial? pending;
        double last=double.NaN;
        long leftGeneration,rightGeneration,pressureGeneration;
        internal Trial? Latest {get;private set;}
        internal long Examples {get{return learned.Count;}}
        internal Trial? Forecast {get{return current.Forecast;}}
        internal void Interrupt(){
            previous=current=default(Episode);pending=Latest=null;last=double.NaN;
        }
        internal void Clear(){Interrupt();learned=default(Fit);}

        internal void Observe(double now,HockAfferents[] joints,PlantarSense soles){
            if(!soles.Afferents.AtAnchor(now)){Interrupt();return;}
            double a=0,b=0;
            if(soles.BearingDigits(0)+soles.BearingDigits(1)>0)
                for(int d=0;d<4;d++)for(int pad=0;pad<3;pad++){
                    a+=soles.Signal(0,d,pad);b+=soles.Signal(1,d,pad);
                }
            Observe(now,joints[0],joints[1],soles.Afferents.Generation,a,b);
        }
        internal void Observe(double now,HockAfferents left,HockAfferents right,long generation,double a,double b){
            if(left==right||!left.AtAnchor(now)||!right.AtAnchor(now)||!(a>=0&&b>=0&&SensoryTrace.Finite(a+b))){
                Interrupt();return;
            }
            if(now<last||now-last>PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance||
                left.Generation!=leftGeneration||right.Generation!=rightGeneration||generation!=pressureGeneration)
                Interrupt();
            // Until a later sample confirms this timestamp we can replace
            // the entire frame, including an apparent return of pressure.
            if(now!=last){
                if(pending.HasValue){Latest=pending;learned.Learn(pending.Value);}
                previous=current;
            }
            last=now;leftGeneration=left.Generation;rightGeneration=right.Generation;pressureGeneration=generation;
            current=previous;pending=null;
            if(a+b>1e-8){
                if(current.Forecast.HasValue){
                    var t=current.Forecast.Value;
                    t.At=now;t.LastUnloaded=current.LastUnloaded;t.Observed=a/(a+b);pending=t;
                }
                current=new Episode{Armed=true};
                return;
            }
            if(!current.Armed)return;
            current.LastUnloaded=now;
            if(current.Unloaded&&now+SensoryTrace.TimeTolerance<current.Boundary+Window)return;
            double edge=current.Unloaded?current.Boundary+Window:now;
            var value=left.ContrastAt(now,edge)-right.ContrastAt(now,edge);
            if(!value.HasValue){Interrupt();return;}
            if(current.Unloaded)current.Forecast=learned.Issue(value.Value-current.Prefix,edge,now);
            current.Unloaded=true;current.Boundary=edge;current.Prefix=value.Value;
        }
    }
}
