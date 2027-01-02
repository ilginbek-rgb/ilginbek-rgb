using System;

namespace Tunek
{
    internal sealed partial class SightContinuity
    {
        // Center the log interval separately after hits and misses. All
        // timestamps refer to speech captures, not decoder completion.
        struct Intervals {
            internal double Mean,Spread,Cross;
            internal void Fade(double w){Spread*=w;Cross*=w;}
            internal void Add(double mass,double hits,double gap,bool hit){
                if(mass<=0){Mean=gap;return;}
                double d=gap-Mean;
                Mean+=d/(1+mass);
                Spread+=d*d*(mass/(1+mass));
                Cross+=d*((hit?mass:0)-hits)/(1+mass);
            }
            internal double Correction(double gap){
                return Signed((gap-Mean)*Cross/(1+Spread));
            }
        }

        // Regress the current-word indicator and the hit bit on log
        // interval within each preceding state. Only the remaining
        // variation can distinguish this word from the timing pattern.
        struct Remainder {
            internal double Input,Power,Cross;
            internal static Remainder Remove(Row all,Row word,double gap){
                const double floor=1e-8;
                if(word.Mass<floor||all.Mass-word.Mass<floor)return new Remainder();
                double other=1-word.Mass/all.Mass;
                var r=new Remainder{Input=other,Power=word.Mass*other,
                    Cross=word.Hits-word.Mass*(all.Hits/all.Mass)};
                var time=all.Time;
                if(time.Spread>1e-14*all.Mass){
                    double shared=word.Mass*(word.Time.Mean-time.Mean);
                    double slope=shared/time.Spread;
                    r.Input-=slope*(gap-time.Mean);
                    r.Power-=slope*shared;
                    r.Cross-=slope*time.Cross;
                }
                return r;
            }
        }
        static double Signed(double value){return Math.Max(-1,Math.Min(1,value));}
        static double? Separate(Row yes,Row no,Row allYes,Row allNo,bool previous,double gap){
            var a=Remainder.Remove(allYes,yes,gap);var b=Remainder.Remove(allNo,no,gap);
            if(a.Power<1e-8||b.Power<1e-8)return null;
            // Fit a shared word slope, then two slopes with unit penalty
            // on their difference. Compare on the current design row.
            double contrast=a.Cross/a.Power-b.Cross/b.Power;
            double sum=1/a.Power+1/b.Power;
            double input=previous?a.Input/a.Power:-b.Input/b.Power;
            return Signed(contrast*input/(sum*(1+sum)));
        }

        // Estimate gains from errors made before each observation.
        // Train the second correction only against the timing baseline.
        struct Gain {
            double cross,power;
            internal double Apply(double baseline,double value){
                return Life.Unit(baseline+Life.Unit(cross/(1+power))*value);
            }
            internal void Add(double value,double baseline,bool hit){
                cross=Keep*cross+value*((hit?1:0)-baseline);
                power=Keep*power+value*value;
            }
        }
        Gain intervalGain,separatedGain;
        // A good timing fit can fail when word and interval cease to
        // coincide. Keep the original estimate as a separate competitor.
        // The odds depend only on previously frozen squared errors.
        double logOdds;
        double Combine(double original,double separate){
            double share=1/(1+Math.Exp(-logOdds));
            return original+share*(separate-original);
        }
        void Compare(double original,double separate,bool hit){
            logOdds=Keep*logOdds+2*(PairedSight.Loss(original,hit)-PairedSight.Loss(separate,hit));
        }
    }
}
