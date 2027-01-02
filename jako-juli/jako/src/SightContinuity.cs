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
            internal Row Scale(double weight){
                return new Row{Hits=Hits*weight,Mass=Mass*weight};
            }
            internal Row Without(Row part){
                return new Row{Hits=Hits-part.Hits,Mass=Mass-part.Mass};
            }
            internal void Update(bool include,bool hit){
                Hits=Keep*Hits+(include&&hit?1:0);
                Mass=Keep*Mass+(include?1:0);
            }
        }
        // Per familiar word and detector, pooled across positions. Age a
        // sparse row by all completed transitions for that detector, so
        // subtraction from the total leaves just the other words.
        internal sealed class Binding {
            readonly int camera;
            long updated;
            Row afterHit,afterMiss;
            internal Binding(int camera){this.camera=camera;}
            internal bool Current(int series){return camera==series;}
            internal void Add(long step,bool previous,bool hit){
                double weight=PairedSight.ScoreWeight(step-updated-1);
                afterHit=afterHit.Scale(weight);afterMiss=afterMiss.Scale(weight);
                afterHit.Update(previous,hit);afterMiss.Update(!previous,hit);
                updated=step;
            }
            internal double? Difference(SightContinuity stream,bool previous){
                if(!Current(stream.series))return null;
                double weight=PairedSight.ScoreWeight(stream.completed-updated);
                return Contrast(afterHit.Scale(weight),afterMiss.Scale(weight),stream.afterHit,stream.afterMiss,previous);
            }
        }
        // The four cells cross this word vs others with previous hit vs
        // miss. Remove the weighted additive fit. The residuals have
        // alternating signs and magnitudes inversely proportional to
        // cell mass. Penalize the squared difference of the two slopes
        // with unit weight. No contrast is identifiable from three cells.
        static double? Contrast(Row yes,Row no,Row allYes,Row allNo,bool previous){
            var otherYes=allYes.Without(yes);var otherNo=allNo.Without(no);
            const double floor=1e-8;
            if(yes.Mass<floor||no.Mass<floor||otherYes.Mass<floor||otherNo.Mass<floor)return null;
            double slope=yes.Hits/yes.Mass-no.Hits/no.Mass;
            double other=otherYes.Hits/otherYes.Mass-otherNo.Hits/otherNo.Mass;
            double sum=1/yes.Mass+1/no.Mass+1/otherYes.Mass+1/otherNo.Mass;
            double cell=previous?1/yes.Mass:-1/no.Mass;
            return (slope-other)*cell/(sum*(1+sum));
        }
        Row afterHit,afterMiss;
        double cross,energy;
        long completed;
        double relationCross,relationEnergy;
        readonly int series;
        double latest=double.NegativeInfinity;
        bool? result;
        SightContinuity(int series){this.series=series;}

        internal struct Trial {
            internal bool? Previous;
            internal double Context,Rate,Conditional,Adjusted;
            internal double? Difference;
            internal double Related;
        }
        internal static Trial? Freeze(ref SightContinuity[] models,int cue,int camera,double at,double context,
                                      Binding word=null){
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
            if(word!=null)t.Difference=word.Difference(m,t.Previous.Value);
            // Share only the reliability of this correction across words.
            // The contrast itself can have either sign for a given word.
            double share=Life.Unit(m.relationCross/(1+m.relationEnergy));
            t.Related=Life.Unit(t.Adjusted+share*t.Difference.GetValueOrDefault());
            return t;
        }

        internal static void Complete(SightContinuity[] models,int cue,int camera,double at,Trial t,bool hit,
                                      SoloContrast word=null){
            var m=models[cue-LanguageMemory.ObjectStart];
            if(camera!=m.series||at!=m.latest||m.result.HasValue)return;
            m.result=hit;
            if(!t.Previous.HasValue)return;
            m.afterHit.Update(t.Previous.Value,hit);
            m.afterMiss.Update(!t.Previous.Value,hit);
            m.completed++;
            if(word!=null){
                if(word.Binding==null||!word.Binding.Current(camera))word.Binding=new Binding(camera);
                word.Binding.Add(m.completed,t.Previous.Value,hit);
            }
            double x=t.Conditional-t.Rate,y=(hit?1:0)-t.Context;
            m.cross=Keep*m.cross+x*y;
            m.energy=Keep*m.energy+x*x;
            double delta=t.Difference.GetValueOrDefault();
            m.relationCross=Keep*m.relationCross+delta*((hit?1:0)-t.Adjusted);
            m.relationEnergy=Keep*m.relationEnergy+delta*delta;
        }

        // Every speech window has unit weight in the report, regardless
        // of how many detector classes could be compared in that window.
        internal struct Summary {
            internal long Windows,Classes;
            internal double Context,Rate,Conditional,Adjusted;
            internal long Matched;
            internal double Related;
            internal void Include(Trial t,bool hit){
                if(!t.Previous.HasValue)return;
                Classes++;
                Context+=PairedSight.Loss(t.Context,hit);
                Rate+=PairedSight.Loss(t.Rate,hit);
                Conditional+=PairedSight.Loss(t.Conditional,hit);
                Adjusted+=PairedSight.Loss(t.Adjusted,hit);
                Related+=PairedSight.Loss(t.Related,hit);
                if(t.Difference.HasValue)Matched=1;
            }
            internal void AddWindow(Summary window){
                if(window.Classes==0)return;
                Windows++;Classes+=window.Classes;
                Context+=(window.Context/window.Classes-Context)/Windows;
                Rate+=(window.Rate/window.Classes-Rate)/Windows;
                Conditional+=(window.Conditional/window.Classes-Conditional)/Windows;
                Adjusted+=(window.Adjusted/window.Classes-Adjusted)/Windows;
                Related+=(window.Related/window.Classes-Related)/Windows;
                Matched+=window.Matched;
            }
        }
    }
}
