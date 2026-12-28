using System;

namespace Tunek
{
    // Both predictions are fixed before the choice and share exactly the
    // same subsequent body measurement. This is association, not causation.
    internal struct OutcomeForecast
    {
        internal int Cue;
        internal double Specific,Other;
        internal bool Available;
    }

    public sealed class OutcomeCalibration
    {
        const int Count=SensoryCircuit.Channels;
        public double[] Evidence=new double[Count],CueError=new double[Count],OtherError=new double[Count];
        public double[] GapSecond=new double[Count],WeightSquares=new double[Count];

        internal void Score(OutcomeForecast prediction,double value,double weight){
            int i=prediction.Cue;
            double rate=.12*Life.Unit(weight);
            double specific=value-prediction.Specific,other=value-prediction.Other;
            double gap=other*other-specific*specific;
            GapSecond[i]+=rate*(gap*gap-GapSecond[i]);
            WeightSquares[i]=(1-rate)*(1-rate)*WeightSquares[i]+rate*rate;
            Evidence[i]+=rate*(1-Evidence[i]);
            CueError[i]+=rate*(specific*specific-CueError[i]);
            OtherError[i]+=rate*(other*other-OtherError[i]);
        }
        internal double Expectation(OutcomeForecast prediction){
            if(!prediction.Available)return 0;
            int i=prediction.Cue;
            // Only independent outcomes that the cue predicted more accurately
            // than the comparison can support a cue-specific expectation.
            double advantage=PairedAdvantage(Evidence[i],WeightSquares[i],OtherError[i]-CueError[i],GapSecond[i]);
            return prediction.Specific*Evidence[i]*advantage/(.25+OtherError[i]);
        }
        internal static double PairedAdvantage(double mass,double weights,double gap,double second){
            if(weights<=0)return 0;
            double effective=mass*mass/weights;
            if(effective<=2)return 0;
            // Paired errors share one outcome. Estimate the spread of
            // their difference, accounting for unequal recency weights.
            double spread=Math.Sqrt(Math.Max(0,mass*second-gap*gap)/(effective-1));
            return Math.Max(0,gap-2*spread);
        }
        internal bool Valid(){
            if(Evidence==null||CueError==null||OtherError==null||GapSecond==null||WeightSquares==null||
                Evidence.Length!=Count||CueError.Length!=Count||OtherError.Length!=Count||
                GapSecond.Length!=Count||WeightSquares.Length!=Count)return false;
            for(int i=0;i<Count;i++)if(!(Evidence[i]>=0&&Evidence[i]<=1&&CueError[i]>=0&&
                CueError[i]<=4*Evidence[i]+1e-10&&OtherError[i]>=0&&OtherError[i]<=4*Evidence[i]+1e-10&&
                WeightSquares[i]>=0&&WeightSquares[i]<=Evidence[i]*Evidence[i]+1e-10&&
                GapSecond[i]>=0&&GapSecond[i]<=16*Evidence[i]+1e-10&&
                Math.Pow(OtherError[i]-CueError[i],2)<=Evidence[i]*GapSecond[i]+1e-10))return false;
            return true;
        }
    }
}
