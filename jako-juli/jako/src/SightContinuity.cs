namespace Tunek
{
    // One session-local observer per detector. Order is over eligible
    // pair windows, irrespective of the familiar word or its position.
    // Only the most recent window can supply the next predecessor.
    internal sealed class SightContinuity
    {
        static readonly double Keep=PairedSight.ScoreWeight(1);
        struct Row {
            internal double Hits,Mass;
            internal void Update(bool include,bool hit){
                Hits=Keep*Hits+(include&&hit?1:0);
                Mass=Keep*Mass+(include?1:0);
            }
        }
        Row afterHit,afterMiss;
        double cross,energy;
        readonly int series;
        double latest=double.NegativeInfinity;
        bool? result;
        SightContinuity(int series){this.series=series;}

        internal struct Trial {
            internal bool? Previous;
            internal double Context,Rate,Conditional,Adjusted;
        }
        internal static Trial? Freeze(ref SightContinuity[] models,int cue,int camera,double at,double context){
            if(camera<0||!SensoryTrace.Finite(at))return null;
            int index=cue-LanguageMemory.ObjectStart;
            if(models==null)models=new SightContinuity[LanguageMemory.Dimensions-LanguageMemory.ObjectStart];
            var m=models[index];
            if(m==null||m.series<camera)models[index]=m=new SightContinuity(camera);
            if(m.series!=camera||at<=m.latest)return null;
            var t=new Trial{Previous=m.result,Context=context};
            m.latest=at;m.result=null;
            // Decoding consumes the predecessor even when the new result
            // never arrives. A late outcome cannot fill this slot later.
            if(!t.Previous.HasValue)return t;
            var a=m.afterHit;var b=m.afterMiss;
            t.Rate=(a.Hits+b.Hits+.5)/(a.Mass+b.Mass+1);
            var row=t.Previous.Value?a:b;
            t.Conditional=a.Mass>0&&b.Mass>0?(row.Hits+.5)/(row.Mass+1):t.Rate;
            // Only the difference between the two detector forecasts
            // competes to explain residual error in the word forecast.
            double gain=Life.Unit(m.cross/(1+m.energy));
            t.Adjusted=Life.Unit(context+gain*(t.Conditional-t.Rate));
            return t;
        }

        internal static void Complete(SightContinuity[] models,int cue,int camera,double at,Trial t,bool hit){
            var m=models[cue-LanguageMemory.ObjectStart];
            if(camera!=m.series||at!=m.latest||m.result.HasValue)return;
            m.result=hit;
            if(!t.Previous.HasValue)return;
            m.afterHit.Update(t.Previous.Value,hit);
            m.afterMiss.Update(!t.Previous.Value,hit);
            double x=t.Conditional-t.Rate,y=(hit?1:0)-t.Context;
            m.cross=Keep*m.cross+x*y;
            m.energy=Keep*m.energy+x*x;
        }

        // Every speech window has unit weight in the report, regardless
        // of how many detector classes could be compared in that window.
        internal struct Summary {
            internal long Windows,Classes;
            internal double Context,Rate,Conditional,Adjusted;
            internal void Include(Trial t,bool hit){
                if(!t.Previous.HasValue)return;
                Classes++;
                Context+=PairedSight.Loss(t.Context,hit);
                Rate+=PairedSight.Loss(t.Rate,hit);
                Conditional+=PairedSight.Loss(t.Conditional,hit);
                Adjusted+=PairedSight.Loss(t.Adjusted,hit);
            }
            internal void AddWindow(Summary window){
                if(window.Classes==0)return;
                Windows++;Classes+=window.Classes;
                Context+=(window.Context/window.Classes-Context)/Windows;
                Rate+=(window.Rate/window.Classes-Rate)/Windows;
                Conditional+=(window.Conditional/window.Classes-Conditional)/Windows;
                Adjusted+=(window.Adjusted/window.Classes-Adjusted)/Windows;
            }
        }
    }
}
