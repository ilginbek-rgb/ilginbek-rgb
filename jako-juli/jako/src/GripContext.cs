using System;

namespace Tunek
{
    // The effect of one visual contrast can reverse with the prior loading
    // of the receiving foot. Keep joint moments local to that tactile pair.
    public sealed class GripContext : PairedForecastScore
    {
        const int Pads=GripMemory.Pads;
        const double Ridge=GripTone.Ridge;
        public long Sightings;
        public double Red,Blue,RedVariance,BlueVariance,Cross,Loss;
        public double[] Mean=new double[Pads],Links;
        // A single discrepancy is not a lasting change. Keep its direction
        // in working memory for the next eligible contact in this field.
        double recentRed,recentBlue;
        double[] residual;

        internal bool Forecast(GripTone tone,double[] estimate,out double weight){
            weight=0;
            if(Sightings<3)return false;
            double x=tone.RedGreen-Red,y=tone.BlueYellow-Blue;
            double a=RedVariance+Ridge,b=BlueVariance+Ridge,det=a*b-Cross*Cross;
            double u=(b*x-Cross*y)/det,v=(a*y-Cross*x)/det;
            // In a narrow colour cloud an unseen direction can be close in
            // RGB yet far outside the evidence. Also reject flat surfaces.
            double distance=x*u+y*v;
            if(distance<.125||distance>6.25||Ridge*(u*u+v*v)>.5*distance)return false;
            for(int k=0;k<Pads;k++)
                estimate[k]=Life.Unit(Mean[k]+Links[k]*u+Links[k+Pads]*v);
            if(Checks>3){
                double gain=OutcomeCalibration.PairedAdvantage(Checks,WeightSquares,Advantage,GapSecond);
                weight=gain/(gain+Loss+.0001*Checks);
            }
            return true;
        }

        internal void Learn(GripTone tone,double[] baseline,double[] estimate,double[] actual){
            // Both the existing blend and this group's unconditional mean
            // compete with the joint forecast on the same future contact.
            double? gain=null;
            double x=tone.RedGreen-Red,y=tone.BlueYellow-Blue;
            double rate=1.0/(1+Math.Min(15,Sightings));
            Loss*=.95;
            if(estimate!=null){
                double first=0,local=0,joint=0,adjusted=0;
                double projection=(x*recentRed+y*recentBlue)/(recentRed*recentRed+recentBlue*recentBlue+Ridge);
                projection=Math.Max(-1,Math.Min(1,projection));
                if(residual==null)residual=new double[Pads];
                for(int k=0;k<Pads;k++){
                    double f=baseline[k]-actual[k],m=Mean[k]-actual[k],p=estimate[k]-actual[k];
                    double corrected=p+projection*residual[k];
                    first+=f*f;local+=m*m;joint+=p*p;adjusted+=corrected*corrected;
                    residual[k]=-p;
                }
                recentRed=x;recentBlue=y;
                // Only a second error predicted by the first accelerates
                // adaptation. Never score the corrected value as a forecast.
                double change=Life.Unit((joint-adjusted)/(joint+adjusted+.000025*Pads));
                rate=Math.Max(rate,.3*change);
                double retain=1-.5*change;
                Checks*=retain;WeightSquares*=retain*retain;
                Advantage*=retain;GapSecond*=retain;Loss*=retain;
                double rival=Math.Min(first,local),scale=rival+joint+.000025*Pads;
                gain=(rival-joint)/scale;
                Loss+=joint/scale;
            }else recentRed=recentBlue=0;
            Record(gain);
            if(Checks<1e-10)Checks=WeightSquares=Advantage=GapSecond=Loss=0;
            double keep=1-rate;
            RedVariance=keep*(RedVariance+rate*x*x);
            BlueVariance=keep*(BlueVariance+rate*y*y);
            Cross=keep*(Cross+rate*x*y);
            Red+=rate*x;Blue+=rate*y;
            if(Sightings==1)Links=new double[2*Pads];
            for(int k=0;k<Pads;k++){
                double d=actual[k]-Mean[k];
                if(Links!=null){
                    Links[k]=keep*(Links[k]+rate*x*d);
                    Links[k+Pads]=keep*(Links[k+Pads]+rate*y*d);
                }
                Mean[k]+=rate*d;
            }
            Sightings++;
        }

        internal bool Valid(long samples){
            if(!(Sightings>0&&Sightings<=samples&&ValidScore(Math.Max(0,Sightings-3))&&
                Checks<=20&&WeightSquares<=Checks*Checks+1e-10&&
                Loss>=0&&Loss<=Checks&&Advantage+Loss>=-1e-10&&Advantage+2*Loss<=Checks+1e-10&&GapSecond<=Checks&&
                Math.Abs(Red)<=1&&Math.Abs(Blue)<=1&&
                RedVariance>=0&&RedVariance<=1&&BlueVariance>=0&&BlueVariance<=1&&
                Cross*Cross<=RedVariance*BlueVariance+1e-10&&GripMemory.ValidMean(Mean)))return false;
            if(Sightings==1)return Links==null&&RedVariance==0&&BlueVariance==0&&Cross==0;
            if(Links==null||Links.Length!=2*Pads)return false;
            for(int k=0;k<Pads;k++){
                double bound=Mean[k]*(1-Mean[k]);
                double r=Links[k],b=Links[k+Pads];
                if(!(r*r<=RedVariance*bound+1e-10&&b*b<=BlueVariance*bound+1e-10&&
                    r*r*BlueVariance+b*b*RedVariance-2*r*b*Cross<=
                    bound*(RedVariance*BlueVariance-Cross*Cross)+1e-10))return false;
            }
            return true;
        }
    }
}
