using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Offline oblique impact in a fixed local tangent plane. The
        // support centre translates freely. Optional rotation about the
        // centre responds to shear only. No grip or external impulse.
        internal sealed partial class ObliqueContact
        {
            internal readonly YieldingContact Normal;
            // Relative sliding speed first reaches zero during the
            // force pulse, or remains nonzero through separation.
            internal readonly double? Stop;
            readonly double sign,speed,along,rail,share,other,friction,limit,rebound;
            readonly double heat,latent,rim,turn,pad,padTurn;
            internal readonly bool RollingPad;
            // Amplitude of the carrier. Friction can cut the wave off
            // before maximum compression, so this need not be attained.
            internal double ShearAmplitude {get{return sign*friction*Normal.Peak;}}

            // tangent is body speed relative to the centre. rimSpeed
            // is surface speed relative to that same centre (R*omega).
            // spinFactor = M*R^2/I for the wood. For the pad use m*r^2/I
            // and speed -r*omega at its facing edge. Zero locks each axis.
            internal ObliqueContact(double closing,double normalSupport,double ratio,double restitution,
                double compression,double tangent,double tangentSupport,double coefficient,
                double heatFraction,double latentJPerMg,double spinFactor=0,double rimSpeed=0,
                double padFactor=0,double padSpeed=0){
                Validate(tangent,"tangent",true);Validate(tangentSupport,"tangentSupport",true);
                Validate(coefficient,"coefficient");
                Validate(spinFactor,"spinFactor");Validate(rimSpeed,"rimSpeed",true);
                if(spinFactor==0&&rimSpeed!=0)throw new ArgumentOutOfRangeException("rimSpeed");
                Validate(padFactor,"padFactor");Validate(padSpeed,"padSpeed",true);
                if(padFactor==0&&padSpeed!=0)throw new ArgumentOutOfRangeException("padSpeed");
                RollingPad=padFactor!=0;pad=padSpeed;
                Normal=new YieldingContact(closing,normalSupport,ratio,restitution,compression,heatFraction,latentJPerMg);
                double slip=Finite((tangent-rimSpeed)+padSpeed).Value;
                speed=Math.Abs(slip);sign=Math.Sign(slip);along=tangent;rail=tangentSupport;rim=rimSpeed;
                // The same impulse slows the rolling pad and accelerates
                // the wood. Divide by the normal inverse mass first.
                double k=spinFactor/(1+ratio),p=padFactor*(ratio/(1+ratio));
                double gain=Finite(1+k+p).Value;
                padTurn=p/gain;
                share=(ratio/(1+ratio))/gain;other=(1/(1+ratio))/gain;turn=k/gain;
                heat=heatFraction;latent=latentJPerMg;friction=coefficient;
                limit=Finite(coefficient*closing*gain).Value;
                rebound=limit*restitution;
                Finite(coefficient*Normal.Peak);
                if(speed==0){Stop=0;return;}
                // Cut shear off when foot and surface velocities match.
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
            // Integral of Reduction up to the end of sliding. Integrate
            // directly so a tiny first rim motion survives cancellation.
            double RemovedTravel(double t){
                double first=Math.Min(t,Normal.Compression);
                double angle=(Math.PI/2)*(first/Normal.Compression);
                double distance=first*(limit*OneMinusSinc(angle));
                if(t>first){
                    double dt=t-first;
                    double phase=(Math.PI/2)*(dt/(Normal.Duration-first));
                    double s=Math.Sin(.5*phase);
                    distance+=dt*(limit+rebound*(phase==0?0:2*s*s/phase));
                }
                return Finite(distance).Value;
            }

            double Travel(double sliding,out double reduction){
                reduction=RemovedTravel(sliding);
                return Finite(sign*(speed*sliding-reduction)).Value;
            }
            // Locating a surface feature needs only relative displacement.
            // Do not construct an energy or force sample at every trial time.
            internal double SlipAt(double seconds){
                Validate(seconds,"seconds");
                double ignored;
                return Normal.Peak==0?0:Travel(Math.Min(seconds,Stop??Normal.Duration),out ignored);
            }

            internal struct Sample {
                internal double SlipM,RelativeMps,BodyMps,SupportMps,ShearPerKg,ImpulsePerKg;
                // RelativeMps and SlipM refer to the material surface.
                // SupportMps and SupportJ describe centre translation.
                internal double RimMps,SurfaceMps,RimTravelM;
                internal double BodyJ,SupportJ,SpinJ;
                // BodyMps is the pad centre. PadMps is the velocity
                // contribution of rotation at the contacting surface.
                internal double PadMps,PadTravelM,PadSpinJ;
                internal ClosingWork Loss;
            }
            internal Sample At(double seconds){
                Validate(seconds,"seconds");
                bool stopped=Stop.HasValue&&seconds>=Stop.Value;
                double end=stopped?Stop.Value:Math.Min(seconds,Normal.Duration);
                double removed=stopped?speed:Math.Min(speed,Reduction(end));
                double impulse=sign*share*removed;
                double recoil=sign*other*removed;
                double spin=sign*turn*removed;
                double relative=sign*(speed-removed);
                // Rolling can continue after slip ceases. Both lengths
                // end at separation and neither includes free travel.
                double loaded=Normal.Peak==0?0:Math.Min(seconds,Normal.Duration);
                double sliding=Math.Min(loaded,end);
                double travel,slip=Travel(sliding,out travel);
                double rolling=sign*turn*(travel+removed*(loaded-sliding));
                double surface=Finite((rail+recoil)+(rim+spin)).Value;
                double body=RollingPad?rail+(along-impulse):
                    turn==0?rail+(relative+recoil):stopped?surface:rail+(along-impulse);
                double unwind=sign*padTurn*removed;
                // Work in the ground frame may have either sign.
                // Relative dissipation is frame independent.
                return new Sample{
                    SlipM=slip,
                    RimTravelM=Finite(rim*loaded+rolling).Value,
                    PadMps=Finite(pad-unwind).Value,
                    PadTravelM=Finite(pad*loaded-sign*padTurn*(travel+removed*(loaded-sliding))).Value,
                    PadSpinJ=Finite(-impulse*(pad-.5*unwind)).Value,
                    RelativeMps=relative,
                    BodyMps=Finite(body).Value,
                    SupportMps=Finite(rail+recoil).Value,
                    RimMps=Finite(rim+spin).Value,
                    SurfaceMps=surface,
                    ShearPerKg=stopped?0:sign*friction*Normal.At(end).ForcePerKg,
                    ImpulsePerKg=impulse,
                    BodyJ=Finite(-impulse*(rail+(along-.5*impulse))).Value,
                    SupportJ=Finite(impulse*(rail+.5*recoil)).Value,
                    SpinJ=Finite(impulse*(rim+.5*spin)).Value,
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
