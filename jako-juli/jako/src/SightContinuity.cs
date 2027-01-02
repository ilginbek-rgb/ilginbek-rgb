namespace Tunek
{
    // One session-local observer per detector. Order is over eligible
    // pair windows, irrespective of the familiar word or its position.
    // Only the most recent window can supply the next predecessor.
    internal sealed partial class SightContinuity
    {
        static readonly double Keep=PairedSight.ScoreWeight(1);
        struct Row {
            internal double Hits,Mass;
            internal Intervals Time;
            internal Row Scale(double weight){
                var r=this;
                r.Hits*=weight;r.Mass*=weight;r.Time.Fade(weight);
                return r;
            }
            internal void Update(bool include,bool hit,double gap){
                Time.Fade(Keep);
                if(include)Time.Add(Keep*Mass,Keep*Hits,gap,hit);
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
            Neighbours nearby;
            internal Binding(int camera){this.camera=camera;}
            internal bool Current(int series){return camera==series;}
            internal void Add(long step,bool previous,bool hit,double gap,double origin){
                double weight=PairedSight.ScoreWeight(step-updated-1);
                afterHit=afterHit.Scale(weight);afterMiss=afterMiss.Scale(weight);
                afterHit.Update(previous,hit,gap);afterMiss.Update(!previous,hit,gap);
                nearby.Add(new Location(gap,origin),step,previous,hit,gap);
                updated=step;
            }
            internal void PredictLocal(SightContinuity stream,ref Trial t){
                stream.PredictNearby(Current(stream.series)?nearby:default(Neighbours),ref t);
            }
            internal void Compare(SightContinuity stream,bool previous,ref Trial t){
                if(!Current(stream.series))return;
                double weight=PairedSight.ScoreWeight(stream.completed-updated);
                var yes=afterHit.Scale(weight);var no=afterMiss.Scale(weight);
                t.Difference=Contrast(yes,no,stream.afterHit,stream.afterMiss,previous);
                t.SeparateWord=Separate(yes,no,stream.afterHit,stream.afterMiss,previous,t.LogGap);
            }
        }
        // The four cells cross this word vs others with previous hit vs
        // miss. Remove the weighted additive fit. The residuals have
        // alternating signs and magnitudes inversely proportional to
        // cell mass. Penalize the squared difference of the two slopes
        // with unit weight. No contrast is identifiable from three cells.
        static double? Contrast(Row yes,Row no,Row allYes,Row allNo,bool previous){
            double otherYes=allYes.Mass-yes.Mass,otherNo=allNo.Mass-no.Mass;
            const double floor=1e-8;
            if(yes.Mass<floor||no.Mass<floor||otherYes<floor||otherNo<floor)return null;
            double slope=yes.Hits/yes.Mass-no.Hits/no.Mass;
            double other=(allYes.Hits-yes.Hits)/otherYes-(allNo.Hits-no.Hits)/otherNo;
            double sum=1/yes.Mass+1/no.Mass+1/otherYes+1/otherNo;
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
            internal double LogGap,IntervalCorrection,Timed,Separated,Combined;
            internal double? SeparateWord;
            internal double NearShift,NearTime,Near,Blend;
            internal double? NearWord;
            internal double? DistantWord;
            internal double Transfer,Revised;
            internal double? LocalError;
            internal double Calibrated;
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
            if(t.Previous.HasValue){
                double gap=at-m.latest;
                if(!SensoryTrace.Finite(gap))return null;
                t.LogGap=System.Math.Log(gap);
            }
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
            if(word!=null)word.Compare(m,t.Previous.Value,ref t);
            // Share only the reliability of this correction across words.
            // The contrast itself can have either sign for a given word.
            double share=Life.Unit(m.relationCross/(1+m.relationEnergy));
            t.Related=Life.Unit(t.Adjusted+share*t.Difference.GetValueOrDefault());
            t.IntervalCorrection=row.Time.Correction(t.LogGap);
            t.Timed=m.intervalGain.Apply(t.Adjusted,t.IntervalCorrection);
            t.Separated=m.separatedGain.Apply(t.Timed,t.SeparateWord.GetValueOrDefault());
            t.Combined=m.Combine(t.Related,t.Separated);
            if(word==null)m.PredictNearby(default(Neighbours),ref t);
            else word.PredictLocal(m,ref t);
            return t;
        }

        internal static void Complete(SightContinuity[] models,int cue,int camera,double at,Trial t,bool hit,
                                      SoloContrast word=null){
            var m=models[cue-LanguageMemory.ObjectStart];
            if(camera!=m.series||at!=m.latest||m.result.HasValue)return;
            m.result=hit;
            if(!t.Previous.HasValue)return;
            m.afterHit.Update(t.Previous.Value,hit,t.LogGap);
            m.afterMiss.Update(!t.Previous.Value,hit,t.LogGap);
            m.completed++;
            if(word!=null&&(word.Binding==null||!word.Binding.Current(camera)))word.Binding=new Binding(camera);
            m.LearnNearby(t,hit,word==null?null:word.Binding);
            double x=t.Conditional-t.Rate,y=(hit?1:0)-t.Context;
            m.cross=Keep*m.cross+x*y;
            m.energy=Keep*m.energy+x*x;
            double delta=t.Difference.GetValueOrDefault();
            m.relationCross=Keep*m.relationCross+delta*((hit?1:0)-t.Adjusted);
            m.relationEnergy=Keep*m.relationEnergy+delta*delta;
            m.intervalGain.Add(t.IntervalCorrection,t.Adjusted,hit);
            m.separatedGain.Add(t.SeparateWord.GetValueOrDefault(),t.Timed,hit);
            m.Compare(t.Related,t.Separated,hit);
        }

        // Every speech window has unit weight in the report, regardless
        // of how many detector classes could be compared in that window.
        internal struct Summary {
            internal long Windows,Classes;
            internal double Context,Rate,Conditional,Adjusted;
            internal long Matched;
            internal double Related;
            internal long Distinct;
            internal double Timed,Separated,Combined;
            internal long LocalMatches;
            internal double NearTime,Near,Blend;
            internal long DistantMatches,TransferWindows;
            internal double Transfer,Revised;
            internal long ErrorClasses,ErrorMatches;
            internal double BeforeCorrection,AfterCorrection;
            internal void Include(Trial t,bool hit){
                if(!t.Previous.HasValue)return;
                Classes++;
                Context+=PairedSight.Loss(t.Context,hit);
                Rate+=PairedSight.Loss(t.Rate,hit);
                Conditional+=PairedSight.Loss(t.Conditional,hit);
                Adjusted+=PairedSight.Loss(t.Adjusted,hit);
                Related+=PairedSight.Loss(t.Related,hit);
                if(t.Difference.HasValue)Matched=1;
                Timed+=PairedSight.Loss(t.Timed,hit);
                Separated+=PairedSight.Loss(t.Separated,hit);
                Combined+=PairedSight.Loss(t.Combined,hit);
                if(t.SeparateWord.HasValue)Distinct=1;
                NearTime+=PairedSight.Loss(t.NearTime,hit);
                Near+=PairedSight.Loss(t.Near,hit);
                Blend+=PairedSight.Loss(t.Blend,hit);
                if(t.NearWord.HasValue)LocalMatches=1;
                Transfer+=PairedSight.Loss(t.Transfer,hit);
                Revised+=PairedSight.Loss(t.Revised,hit);
                if(t.LocalError.HasValue){
                    ErrorClasses++;
                    BeforeCorrection+=PairedSight.Loss(t.Revised,hit);
                    AfterCorrection+=PairedSight.Loss(t.Calibrated,hit);
                }
                if(t.DistantWord.HasValue)DistantMatches=1;
                if(t.DistantWord.HasValue&&!t.NearWord.HasValue)TransferWindows=1;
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
                Timed+=(window.Timed/window.Classes-Timed)/Windows;
                Separated+=(window.Separated/window.Classes-Separated)/Windows;
                Combined+=(window.Combined/window.Classes-Combined)/Windows;
                Distinct+=window.Distinct;
                NearTime+=(window.NearTime/window.Classes-NearTime)/Windows;
                Near+=(window.Near/window.Classes-Near)/Windows;
                Blend+=(window.Blend/window.Classes-Blend)/Windows;
                LocalMatches+=window.LocalMatches;
                Transfer+=(window.Transfer/window.Classes-Transfer)/Windows;
                Revised+=(window.Revised/window.Classes-Revised)/Windows;
                // Compare exactly the same classes within each supported
                // window. A busy scene still has the weight of one window.
                if(window.ErrorClasses>0){
                    ErrorMatches++;
                    BeforeCorrection+=(window.BeforeCorrection/window.ErrorClasses-BeforeCorrection)/ErrorMatches;
                    AfterCorrection+=(window.AfterCorrection/window.ErrorClasses-AfterCorrection)/ErrorMatches;
                }
                DistantMatches+=window.DistantMatches;
                TransferWindows+=window.TransferWindows;
            }
        }
    }
}
