using System;

namespace Tunek
{
    internal sealed partial class SightContinuity
    {
        // A contrast learned at other pauses can repeatedly overpredict
        // or underpredict a detection here. Compare earlier signed errors
        // at similar pauses after the same preceding detector state.
        // These rows hold residual sums, separate from the hit counts.
        Neighbours allErrors,positiveErrors;

        void PredictResidual(Location at,ref Trial t){
            t.Calibrated=t.Revised;
            double signal=t.DistantWord.GetValueOrDefault();
            if(signal==0)return;
            bool previous=t.Previous.Value;
            var all=allErrors.At(at,completed,previous);
            var positive=positiveErrors.At(at,completed,previous);
            var r=Remainder.Remove(all,positive,t.LogGap);
            // Decline extrapolation if the local fit puts the chance
            // of a positive sign outside the possible range.
            if(r.Power<1e-8||r.Input<=1e-8||r.Input>=1-1e-8)return;
            // Remove the pause trend from the sign indicator as well
            // as the error. A negative query has indicator zero.
            double direction=Signed(r.Input-(signal>0?0:1));
            double limit=Math.Abs(signal);
            // Share the slope after centering each preceding state
            // separately. The other state cannot unlock this one.
            var peer=Remainder.Remove(allErrors.At(at,completed,!previous),
                positiveErrors.At(at,completed,!previous),t.LogGap);
            double cross=r.Cross,power=r.Power;
            if(peer.Power>=1e-8){cross+=peer.Cross;power+=peer.Power;}
            double change=direction*cross/(1+power);
            t.LocalError=Math.Max(-limit,Math.Min(limit,change));
            t.Calibrated=Life.Unit(t.Revised+t.LocalError.Value);
        }

        void LearnResidual(Location at,Trial t,bool hit){
            double signal=t.DistantWord.GetValueOrDefault();
            if(signal==0)return;
            // Use the frozen prediction before this correction. A small
            // inherited contrast contributes little even if its sign flips.
            double error=(hit?1:0)-t.Revised;
            allErrors.AddValue(at,completed,t.Previous.Value,error,t.LogGap,Math.Abs(signal));
            if(signal>0)positiveErrors.AddValue(at,completed,t.Previous.Value,error,t.LogGap,signal);
        }
    }
}
