using System;

namespace Tunek
{
    // Dimensionless trajectories for the male digital bird. Arousal and gonadal
    // activity have separate time courses. Neither is an assay or a fertility rate.
    public sealed class ReproductiveState
    {
        public double BodySupport {get;set;}
        public double GonadalActivity {get;set;}
        public bool Sampled {get;set;}

        const double Day=86400;
        static readonly double BodyGain=1-Math.Exp(-1/Day);
        static readonly double GonadalGain=1-Math.Exp(-1/(7*Day));

        internal static double Maturation(Bird bird)
        {
            double progress=Life.Unit(bird.AgeDays/365.25-bird.Traits.MaturityMidYears+.5);
            return progress*progress*(3-2*progress);
        }

        static double ResourceSupport(Bird bird)
        {
            // Condition is the existing energy reserve index (midpoint 0.5).
            double reserveBalance=1-Math.Abs(2*bird.Condition-1);
            double remaining=Life.Unit(1-bird.Vitals.Illness-bird.Vitals.EnergyDamage-bird.Vitals.FluidDamage);
            return reserveBalance*remaining;
        }

        internal void Tick(Bird bird)
        {
            if(bird.Sex!=BirdSex.Male||!bird.Vitals.Alive)return;
            double support=ResourceSupport(bird);
            BodySupport=Sampled?BodySupport+BodyGain*(support-BodySupport):support;
            Sampled=true;
            double target=Maturation(bird)*BodySupport*(1-bird.Vitals.Strain);
            GonadalActivity+=GonadalGain*(target-GonadalActivity);
        }

        internal double Motivation(Bird bird)
        {
            if(bird.Sex!=BirdSex.Male||!bird.Vitals.Alive)return 0;
            double support=Sampled?BodySupport:ResourceSupport(bird);
            double drive=.5+.5*GonadalActivity;
            return Maturation(bird)*bird.Traits.ReproductiveResponsiveness*support*drive*
                (1-bird.Stress)*(1-Math.Max(bird.Thirst,bird.Hunger));
        }

        internal bool Valid()
        {
            return BodySupport>=0&&BodySupport<=1&&GonadalActivity>=0&&GonadalActivity<=1&&
                (Sampled||BodySupport==0&&GonadalActivity==0);
        }
    }
}
