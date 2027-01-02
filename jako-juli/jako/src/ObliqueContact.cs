using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Offline oblique impact of two translating masses. Positive
        // shear acts on the support. No rotation, active grip, anchored
        // branch, rolling or external tangential impulse is assumed.
        internal sealed class ObliqueContact
        {
            internal readonly YieldingContact Normal;
            // Relative sliding speed first reaches zero during the
            // force pulse, or remains nonzero through separation.
            internal readonly double? Stop;
            readonly double sign,speed,along,rail,share,other,friction,limit,rebound;
            readonly double heat,latent;
            // Amplitude of the carrier. Friction can cut the wave off
            // before maximum compression, so this need not be attained.
            internal double ShearAmplitude {get{return sign*friction*Normal.Peak;}}

            internal ObliqueContact(double closing,double normalSupport,double ratio,double restitution,
                double compression,double tangent,double tangentSupport,double coefficient,
                double heatFraction,double latentJPerMg){
                Validate(tangent,"tangent",true);Validate(tangentSupport,"tangentSupport",true);
                Validate(coefficient,"coefficient");
                Normal=new YieldingContact(closing,normalSupport,ratio,restitution,compression,heatFraction,latentJPerMg);
                speed=Math.Abs(tangent);sign=Math.Sign(tangent);along=tangent;rail=tangentSupport;
                share=ratio/(1+ratio);other=1/(1+ratio);
                heat=heatFraction;latent=latentJPerMg;friction=coefficient;
                limit=Finite(coefficient*closing).Value;
                rebound=limit*restitution;
                Finite(coefficient*Normal.Peak);
                if(speed==0){Stop=0;return;}
                // Integrating mu times the normal force gives the loss
                // of relative speed, independent of the mass ratio.
                if(speed<=limit){
                    Stop=speed==limit?compression:compression*(4/Math.PI)*Math.Asin(Math.Sqrt(.5*(speed/limit)));
                }else if(speed<=Finite(limit+rebound).Value&&rebound>0){
                    double fraction=Math.Min(1,(speed-limit)/rebound);
                    Stop=speed==limit+rebound?Normal.Duration:compression+
                        (Normal.Duration-compression)*(2/Math.PI)*Math.Asin(fraction);
                }
            }

            // Positive magnitude removed before the slip limit. The
            // half-angle identity preserves small impulses near onset.
            double Reduction(double t){
                if(t>=Normal.Duration)return limit+rebound;
                if(t>=Normal.Compression)
                    return limit+rebound*Math.Sin((Math.PI/2)*((t-Normal.Compression)/(Normal.Duration-Normal.Compression)));
                double s=Math.Sin((Math.PI/4)*(t/Normal.Compression));
                return limit*(2*s*s);
            }
            static double OneMinusSinc(double x){
                if(x>=.05)return 1-Math.Sin(x)/x;
                double u=x*x;
                return u*(1.0/6-u*(1.0/120-u*(1.0/5040-u/362880)));
            }
            // Integral of remaining tangential speed while loaded.
            // Do not count subsequent free travel as sliding on wood.
            double Distance(double t){
                double first=Math.Min(t,Normal.Compression);
                double angle=(Math.PI/2)*(first/Normal.Compression);
                double distance=first*(speed-limit*OneMinusSinc(angle));
                if(t>first){
                    double dt=t-first;
                    double phase=(Math.PI/2)*(dt/(Normal.Duration-first));
                    double s=Math.Sin(.5*phase);
                    distance+=dt*((speed-limit)-rebound*(phase==0?0:2*s*s/phase));
                }
                return Finite(sign*distance).Value;
            }

            internal struct Sample {
                internal double SlipM,RelativeMps,BodyMps,SupportMps,ShearPerKg,ImpulsePerKg;
                internal double BodyJ,SupportJ;
                internal ClosingWork Loss;
            }
            internal Sample At(double seconds){
                Validate(seconds,"seconds");
                bool stopped=Stop.HasValue&&seconds>=Stop.Value;
                double end=stopped?Stop.Value:Math.Min(seconds,Normal.Duration);
                double removed=stopped?speed:Math.Min(speed,Reduction(end));
                double impulse=sign*share*removed;
                double recoil=sign*other*removed;
                double relative=sign*(speed-removed);
                // Work in the ground frame may have either sign.
                // Relative dissipation is frame independent.
                return new Sample{
                    SlipM=Normal.Peak==0?0:Distance(end),
                    RelativeMps=relative,
                    BodyMps=Finite(rail+(relative+recoil)).Value,
                    SupportMps=Finite(rail+recoil).Value,
                    ShearPerKg=stopped?0:sign*friction*Normal.At(end).ForcePerKg,
                    ImpulsePerKg=impulse,
                    BodyJ=Finite(-impulse*(rail+(along-.5*impulse))).Value,
                    SupportJ=Finite(impulse*(rail+.5*recoil)).Value,
                    Loss=ClosingWork.Partition(share*removed*(speed-.5*removed),heat,latent)
                };
            }

            // A bin can begin before contact and end after sliding stops.
            // Average over the original width, including both quiet tails.
            internal double SampleShear(double start,double end){
                Validate(start,"start",true);Validate(end,"end",true);
                if(end<=start)throw new ArgumentOutOfRangeException("end");
                double a=Math.Max(0,start),b=Math.Min(end,Stop??Normal.Duration);
                if(b<=a)return 0;
                double ratio=start>=0?(b-a)/(end-start):
                    end>=-start?(b/end)/(1-start/end):(b/-start)/(1+end/-start);
                return sign*friction*Normal.MeanLoad(a,b)*ratio;
            }
        }
    }
}
