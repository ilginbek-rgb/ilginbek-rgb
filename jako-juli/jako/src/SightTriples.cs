using System;
using System.Xml.Serialization;

namespace Tunek
{
    // Two earlier results, in order, and a later detection. Only weighted
    // totals, counts and model weights survive a session. No current detector result,
    // companion identity, frame or word order is stored here.
    public sealed class SightTriples
    {
        [XmlAttribute] public long Latest;
        [XmlAttribute] public long[] Counts=new long[8];
        [XmlAttribute] public double[] Weights=new double[8];
        [XmlAttribute] public double Mass,Squares,RecentSavings;
        public Contrast AgainstMix=new Contrast(),AgainstOne=new Contrast();
        public SightRecurrence Recurrence;
        public SightPatterns Patterns;

        public sealed class Contrast
        {
            [XmlAttribute] public double Savings,Second,Power;
            internal void Add(double keep,double w,double prior,double candidate,bool hit){
                double gap=PairedSight.Loss(prior,hit)-PairedSight.Loss(candidate,hit);
                double d=candidate-prior;
                Savings=keep*Savings+w*gap;
                Second=keep*Second+w*gap*gap;
                Power=keep*Power+w*d*d;
            }
            internal double Gain(double mass,double squares,double decay){
                double support=OutcomeCalibration.PairedAdvantage(mass,squares,Savings,Second);
                return Life.Unit(decay*support/(.25+decay*Power));
            }
            internal bool Valid(double mass){
                // A squared loss gap is bounded by four times the
                // squared distance of the two frozen probabilities.
                const double tol=1e-10;
                return Power>=0&&Power<=mass+tol&&Second>=0&&Second<=Math.Min(mass,4*Power)+tol&&
                    Savings*Savings<=mass*Second+tol;
            }
        }

        internal struct Trial {
            internal int Row;
            internal double One,Two,Slow,Blend,Return,Revised,Calibrated,Pattern,RateMix,Polarity,Damped;
        }
        internal static Trial Forecast(bool older,bool previous,double mix,long hearing,SightTriples h){
            int row=(older?4:0)+(previous?2:0);
            var t=new Trial{Row=row,One=.5,Two=.5,Slow=mix,Blend=mix,Return=.5,Revised=mix,Calibrated=mix};
            if(h==null){
                t.Damped=t.Polarity=t.RateMix=t.Pattern=SightPatterns.Predict(null,t,0);
                return t;
            }
            long gap=Math.Max(0,hearing-h.Latest);
            double k=PairedSight.ScoreWeight(gap);
            // Hold the most recent result fixed. Pool both possible
            // earlier results for the matched one-step comparison.
            int other=row^4;
            double yes=k*h.Weights[row+1],no=k*h.Weights[row];
            double altYes=k*h.Weights[other+1],altNo=k*h.Weights[other];
            t.One=(.5+yes+altYes)/(1+yes+no+altYes+altNo);
            if(yes+no==0||altYes+altNo==0)t.Two=t.One;
            else{
                t.Two=(.5+yes)/(1+yes+no);
                double g=Math.Min(h.AgainstMix.Gain(h.Mass,h.Squares,k),h.AgainstOne.Gain(h.Mass,h.Squares,k));
                t.Slow=Life.Unit(mix+g*(t.Two-mix));
                double recent=Life.Unit(PairedSight.ShortWeight(gap)*h.RecentSavings/.25);
                t.Blend=Life.Unit(mix+recent*(t.Slow-mix));
            }
            t.Calibrated=t.Revised=t.Blend;
            if(h.Recurrence!=null)h.Recurrence.Forecast(ref t,gap);
            t.Pattern=SightPatterns.Predict(h.Patterns,t,gap);
            var rates=h.Patterns==null?null:h.Patterns.Rates;
            t.RateMix=rates==null?t.Pattern:rates.Predict(t.Pattern,gap);
            var sign=rates==null?null:rates.Polarity;
            t.Polarity=sign==null?t.RateMix:sign.Predict(t,gap);
            t.Damped=sign==null||sign.Confidence==null?t.Polarity:sign.Confidence.Predict(t.Polarity,gap);
            return t;
        }
        internal void Score(Trial t,long hearing,double mix,bool hit){
            long next=Math.Max(hearing,Latest);
            double keep=PairedSight.ScoreWeight(next-Latest),w=PairedSight.ScoreWeight(next-hearing);
            for(int i=0;i<8;i++)Weights[i]*=keep;
            int index=t.Row+(hit?1:0);
            Weights[index]+=w;
            Counts[index]++;
            Mass=keep*Mass+w;Squares=keep*keep*Squares+w*w;
            RecentSavings=PairedSight.ShortWeight(next-Latest)*RecentSavings+
                PairedSight.ShortWeight(next-hearing)*(PairedSight.Loss(mix,hit)-PairedSight.Loss(t.Two,hit));
            AgainstMix.Add(keep,w,mix,t.Two,hit);
            AgainstOne.Add(keep,w,t.One,t.Two,hit);
            if(Recurrence==null)Recurrence=new SightRecurrence();
            Recurrence.Score(t,hit,next-Latest,next-hearing);
            if(hearing>Latest){
                if(Patterns==null)Patterns=new SightPatterns();
                Patterns.Learn(t,hit,hearing-Latest);
            }
            Latest=next;
        }

        internal bool Valid(SightTransitions parent){
            const double tol=1e-10;
            if(Counts==null||Weights==null||Counts.Length!=8||Weights.Length!=8||
                Latest>parent.Latest||Latest<3||AgainstMix==null||AgainstOne==null)return false;
            long count=0;double sum=0;
            for(int i=0;i<8;i++){
                long n=Counts[i];
                if(n<0||n>parent.Count-1-count)return false;
                double bound=(1-PairedSight.ScoreWeight(n))/(1-PairedSight.ScoreWeight(1));
                if(!(Weights[i]>=0&&Weights[i]<=bound+tol))return false;
                count+=n;sum+=Weights[i];
            }
            // A transition can precede one observation and follow one
            // observation. Gaps can reduce either total independently.
            for(int p=0;p<4;p++){
                long allowed=p==0?parent.AfterMiss-parent.MissHit:p==1?parent.MissHit:
                    p==2?parent.AfterHit-parent.HitHit:parent.HitHit;
                if(Counts[2*p]+Counts[2*p+1]>allowed||Counts[p]+Counts[4+p]>allowed)return false;
            }
            double ratio=PairedSight.ScoreWeight(1);
            return count>0&&Latest>=count+2&&Math.Abs(sum-Mass)<=tol&&Mass>=1&&
                Mass<=(1-PairedSight.ScoreWeight(count))/(1-ratio)+tol&&
                PairedSight.ScoreWeight(parent.Latest-Latest)*Mass<=parent.Weight+tol&&
                Squares>=1&&Squares<=Mass+tol&&Mass*Mass<=count*Squares+tol&&
                Squares<=(1-PairedSight.ScoreWeight(2*count))/(1-ratio*ratio)+tol&&
                Math.Abs(RecentSavings)<=(1-PairedSight.ShortWeight(count))/(1-PairedSight.ShortWeight(1))+tol&&
                RecentSavings*RecentSavings<=Mass*AgainstMix.Second+tol&&
                AgainstMix.Valid(Mass)&&AgainstOne.Valid(Mass)&&(Recurrence==null||Recurrence.Valid(this,count))&&
                (Patterns==null||Recurrence!=null&&Patterns.Valid(Recurrence.Evaluated));
        }
    }
}
