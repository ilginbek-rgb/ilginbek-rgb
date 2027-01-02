using System;
using System.Xml.Serialization;

namespace Tunek
{
    // One observer per word, position and detector. Every labeling of the
    // four contexts competes with its inverse. Neither sign is preferred.
    public sealed class SightPolarity
    {
        const int Rate=32,Fair=45;
        [XmlAttribute] public long Updates;
        [XmlAttribute] public double Support;
        [XmlAttribute] public double[] Weights;
        public Reliability Confidence;

        // A reversal can preserve predictive information. Losing the
        // association altogether can make the same forecast overconfident.
        // Compare its realized advantage over equal odds on two time scales.
        // Always score the original, so the correction cannot reward itself.
        public sealed class Reliability
        {
            [XmlAttribute] public long Updates;
            [XmlAttribute] public double Fast,Slow,FastMass,SlowMass;
            static double Retain(long gap){return Math.Pow(.5,gap/64.0);}

            internal double Predict(double p,long gap){
                if(Updates==0||Slow<=0)return p;
                double recent=Fast/FastMass,baseline=Slow/SlowMass;
                // A reference advantage of .25 is the most a perfect
                // forecast can earn. Weak references get little influence.
                double drop=Life.Unit(8*(.5*baseline-recent));
                double shrink=PairedSight.ShortWeight(gap)*Life.Unit(4*baseline)*drop;
                return p+shrink*(.5-p);
            }
            internal void Learn(double p,bool hit,long gap){
                if(gap<=0)return;
                double gain=.25-PairedSight.Loss(p,hit);
                double fast=PairedSight.ShortWeight(gap),slow=Retain(gap);
                Fast=fast*Fast+gain;Slow=slow*Slow+gain;
                FastMass=fast*FastMass+1;SlowMass=slow*SlowMass+1;
                Updates++;
            }
            internal bool Valid(long limit,double support){
                const double tol=1e-10;
                if(Updates<1||Updates>limit)return false;
                double extra=SlowMass-FastMass;
                // Both sums contain exactly the same observations. The
                // difference is itself a sum with nonnegative weights.
                return FastMass>=1&&extra>=-tol&&SlowMass<=support+tol&&
                    FastMass<=(1-PairedSight.ShortWeight(Updates))/(1-PairedSight.ShortWeight(1))+tol&&
                    SlowMass<=(1-Retain(Updates))/(1-Retain(1))+tol&&
                    Fast>=-.75*FastMass-tol&&Fast<=.25*FastMass+tol&&
                    Slow-Fast>=-.75*extra-tol&&Slow-Fast<=.25*extra+tol;
            }
        }

        static double Prior(int i){return i<Rate?1.0/256:i==Rate?.5:i==Fair?.125:1.0/48;}
        static double FixedRate(int i){return (i-Rate-.5)/12;}
        static double Keep(long gap){return Math.Pow(.5,gap/256.0);}
        double Before(int i,double keep){
            return Updates==0?Prior(i):keep*Weights[i]+(1-keep)*Prior(i)/(i<Rate?5:1);
        }

        // A forecast reads the old weights only. On delivery, include
        // the likelihood of the frozen rate forecast, never a hindsight
        // estimate from the detector that just returned.
        double Filter(SightTriples.Trial t,long gap,bool? hit){
            double keep=Keep(gap),swap=.5*(1-Math.Pow(.5,gap/16.0));
            double result=0,remaining=1;
            for(int i=Rate;i<Fair;i++){
                double w=Before(i,keep),p=i==Rate?t.RateMix:FixedRate(i);
                remaining-=w;result+=w*p;
                if(hit.HasValue)Weights[i]=w*(hit.Value?p:1-p);
            }
            // Evidence for a structured mapping can also fade to equal
            // odds. This clock runs four times as fast as the common
            // return to the prior. Together they give five times the
            // rate and one fifth of the initial steady-state weight.
            double sequence=keep*Math.Pow(.5,gap/64.0);
            int bit=1<<(t.Row/2);
            for(int offset=0;offset<=16;offset+=16)for(int mask=0;mask<8;mask++){
                int i=offset+mask,j=offset+15-mask;
                double left=Before(i,sequence),right=Before(j,sequence);
                remaining-=left+right;
                // One copy stays stable. In the other, weight can move
                // between a mapping and its complement without erasing
                // which partition of contexts was informative.
                double move=offset==0?0:swap*(right-left);
                left+=move;right-=move;
                double p=(mask&bit)!=0?15.0/16:1.0/16;
                result+=left*p+right*(1-p);
                if(hit.HasValue){
                    Weights[i]=left*(hit.Value?p:1-p);
                    Weights[j]=right*(hit.Value?1-p:p);
                }
            }
            // Equal odds also receive the weight shed by all mappings.
            result+=remaining*.5;
            if(hit.HasValue){
                Weights[Fair]=remaining*.5;
                double total=0;
                for(int i=0;i<Weights.Length;i++)total+=Weights[i];
                for(int i=0;i<Weights.Length;i++)Weights[i]/=total;
            }
            return Life.Unit(result);
        }
        internal double Predict(SightTriples.Trial t,long gap){
            double mass=Keep(gap)*Support;
            if(mass==0)return t.RateMix;
            return Life.Unit(t.RateMix+mass/(16+mass)*(Filter(t,gap,null)-t.RateMix));
        }
        internal void Learn(SightTriples.Trial t,bool hit,long gap){
            if(gap<=0)return;
            if(Confidence==null)Confidence=new Reliability();
            Confidence.Learn(t.Polarity,hit,gap);
            if(Updates==0)Weights=new double[Fair+1];
            Filter(t,gap,hit);
            Support=1+Keep(gap)*Support;
            Updates++;
        }
        internal bool Valid(long limit,double observed){
            if(Updates<1||Updates>limit||Weights==null||Weights.Length!=Fair+1||
               !(Support>=1&&Support<=observed+1e-10&&Support<=(1-Keep(Updates))/(1-Keep(1))+1e-10)||
               Updates==limit&&Math.Abs(observed-Support)>1e-10)return false;
            double sum=0,reset=Updates==1?1:1-Keep(1);
            for(int i=0;i<Weights.Length;i++){
                double minimum=i<Rate?1.0/16:i==Rate?0:i==Fair?.5:Math.Min(FixedRate(i),1-FixedRate(i));
                double floor=Prior(i)*reset*minimum/(i<Rate&&Updates>1?5:1);
                if(!(Weights[i]>=0&&Weights[i]>=floor-1e-14&&Weights[i]<=1))return false;
                sum+=Weights[i];
            }
            return Math.Abs(1-sum)<1e-10&&(Confidence==null||Confidence.Valid(Updates,Support));
        }
    }
}
