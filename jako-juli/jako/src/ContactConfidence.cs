using System;

namespace Tunek
{
    // Fit a non-amplifying scale to earlier forecasts p and outcomes y.
    // The excess over the best linear scale is sum(p*(p-y))/sum(p*p).
    // Omit the largest single contribution to that excess. One unexpected
    // episode cannot by itself discount the next prediction.
    public sealed class ContactCalibration
    {
        public double Mass,Power,Excess,Peak;

        internal void Observe(double rate,double prediction,double outcome){
            double keep=1-rate;
            double error=rate*prediction*(prediction-outcome);
            Mass+=rate*(1-Mass);
            Power=keep*Power+rate*prediction*prediction;
            Excess=keep*Excess+error;
            Peak=Math.Max(keep*Peak,error);
        }

        internal double Discount {
            get{return Power>0?Mass*Life.Unit((Excess-Peak)/Power):0;}
        }

        internal bool Valid(int episodes,double support){
            // |p| and |y| are at most 1. The smallest p*(p-y) is -1/4.
            // A trace needs a previously supported prediction. The fast
            // update consumes at most twice the local exposure step.
            if(!(episodes>=2&&Mass>0&&Mass<=1&&Mass<=2*support+1e-10&&
                Mass<=.64*(episodes-1)+1e-10&&Power>=0&&Power<=Mass+1e-10))return false;
            double cross=Math.Sqrt(Mass*Power);
            return Math.Abs(Power-Excess)<=cross+1e-10&&Peak>=0&&Peak<=1.28+1e-10&&
                Peak<=Power+cross+1e-10&&Excess>=Peak-.25*Mass-1e-10&&
                Excess<=(episodes-1)*Peak+1e-10&&
                (episodes>2||Peak==Math.Max(0,Excess));
        }
    }

    // Both predictions are scored before either learns the outcome.
    // This trace records their paired errors, never another exposure.
    public sealed class ContactConfidence
    {
        public double Evidence,Squares,BroadLoss,FineLoss,GapSecond;
        public ContactCalibration Positive,Negative;

        // A mistake while expecting an increase is not evidence against
        // a decrease. Never let the discounted output train its own gain.
        internal void Calibrate(double rate,double prediction,double value){
            if(prediction>0){
                if(Positive==null)Positive=new ContactCalibration();
                Positive.Observe(rate,prediction,value);
            }else if(prediction<0){
                if(Negative==null)Negative=new ContactCalibration();
                Negative.Observe(rate,prediction,value);
            }
        }

        internal double Discount(double prediction){
            if(prediction==0)return 0;
            var trace=prediction>0?Positive:Negative;
            return trace==null?0:trace.Discount;
        }

        internal double Influence {
            get {
                if(BroadLoss<=0)return 0;
                double gain=OutcomeCalibration.PairedAdvantage(Evidence,Squares,BroadLoss-FineLoss,GapSecond);
                if(gain<=0)return 0;
                // Fraction of the broad forecast's loss reliably avoided.
                // Fade in continuously above two effective comparisons.
                return Life.Unit((1-2*Squares/(Evidence*Evidence))*gain/BroadLoss);
            }
        }

        internal void Score(double rate,double broad,double fine){
            double gap=broad-fine;
            Evidence+=rate*(1-Evidence);
            Squares=(1-rate)*(1-rate)*Squares+rate*rate;
            BroadLoss+=rate*(broad-BroadLoss);
            FineLoss+=rate*(fine-FineLoss);
            GapSecond+=rate*(gap*gap-GapSecond);
        }

        internal bool Valid(int episodes,double support=0){
            return (Positive==null||Positive.Valid(episodes,support))&&
                (Negative==null||Negative.Valid(episodes,support))&&
                (episodes>2||Positive==null||Negative==null)&&
                Evidence>=0&&Evidence<=1&&Evidence<=.04*(episodes-1)+1e-10&&
                Squares>=0&&Squares<=Evidence*Evidence+1e-10&&
                Squares<=.04*Evidence+1e-10&&Squares+1e-10>=Evidence*Evidence/System.Math.Max(1,episodes-1)&&
                BroadLoss>=0&&BroadLoss<=4*Evidence+1e-10&&FineLoss>=0&&FineLoss<=4*Evidence+1e-10&&
                GapSecond>=0&&GapSecond<=16*Evidence+1e-10&&
                (BroadLoss-FineLoss)*(BroadLoss-FineLoss)<=Evidence*GapSecond+1e-10&&
                (episodes>1||Evidence==0)&&(Evidence>0||Squares==0&&BroadLoss==0&&FineLoss==0&&GapSecond==0);
        }
    }
}
