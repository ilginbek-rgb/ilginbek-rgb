using System;

namespace Tunek
{
    // Replaying the same cue can retrieve the image again. New observations
    // may revise the reliability of that prediction, not multiply its votes.
    // These scalar summaries belong to the existing session-only cue marks.
    internal sealed class CueEvidence
    {
        internal readonly TrialError View=new TrialError(),Speech=new TrialError();
    }

    internal sealed class TrialError
    {
        int index,count;
        double mean;
        internal bool Recorded {get{return count>0;}}
        internal double Mean {get{return mean;}}

        internal static void Observe(TrialError trial,double value,int span,ref int trials,ref double error){
            if(trial==null||!trial.Recorded){
                trials=Math.Min(1000000000,trials+1);
                error+=(value-error)/Math.Min(span,trials);
                if(trial!=null){trial.index=trials;trial.mean=value;trial.count=1;}
                return;
            }
            // Replace only this cue's term in the running mean. Up to span
            // each observation has weight 1/n. After that, every intervening
            // independent trial attenuates the old term by (1 - 1/span).
            double change=(value-trial.mean)/++trial.count;
            trial.mean+=change;
            int intervening=Math.Max(0,trials-Math.Max(span,trial.index));
            double weight=Math.Pow(1-1.0/span,intervening)/Math.Min(trials,span);
            error=Life.Unit(error+weight*change);
        }
    }
}
