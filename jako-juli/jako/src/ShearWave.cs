using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // Detached force profile, in seconds since first touch. Only
            // the part inside a completed tick contributes to its charge.
            internal sealed class Wave {
                readonly double peak,rise,fall,cut;
                readonly ObliqueContact.DrivenSlip driven;
                readonly double hold;
                internal Wave(ObliqueContact contact,double scale,ObliqueContact.DrivenSlip driven=null){
                    if(contact==null)throw new ArgumentNullException("contact");
                    if(driven!=null&&driven.Contact!=contact)throw new ArgumentException("Different impact","driven");
                    Validate(scale,"scale");
                    double amplitude=driven==null?contact.ShearAmplitude:driven.ShearLimit;
                    if(scale==0||Math.Abs(amplitude)>scale)
                        throw new ArgumentOutOfRangeException("scale");
                    peak=amplitude/scale;
                    this.driven=driven;
                    hold=driven==null?0:driven.HoldShear/scale;
                    rise=contact.Normal.Compression;
                    fall=contact.Normal.Duration-rise;
                    cut=driven==null?(contact.Stop??contact.Normal.Duration):contact.Normal.Duration;
                }
                void Sliding(ref Charge q,double sign,double first,double last,bool rate){
                    double mid=Math.Min(last,Math.Max(first,rise));
                    if(mid>first)q.Add(new Segment(sign*peak,first,rise),mid-first,rate);
                    if(last>mid)q.Add(new Segment(sign*peak,(rise-mid)+fall,-fall),last-mid,rate);
                }
                internal double Drive(double x,double start,bool rate,out double positive,out double negative){
                    Validate(start,"start",true);
                    if(!(x>=-1&&x<=1))throw new ArgumentOutOfRangeException("x");
                    if(peak==0||start>=cut||start<=-Dt)return Integrate(x,0,rate,out positive,out negative);
                    double first=Math.Max(0,start),last=Math.Min(cut,start+Dt);
                    var q=new Charge{Strain=x};
                    var quiet=new Segment();
                    q.Add(quiet,first-start,rate);
                    if(driven==null)Sliding(ref q,1,first,last,rate);
                    else for(int i=0;i<driven.Count&&first<last;i++){
                        double to=Math.Min(last,driven.End(i));
                        if(to<=first)continue;
                        int sign=driven.Direction(i);
                        if(sign==0){
                            double until=Math.Max(first,Math.Min(to,driven.DriveSeconds));
                            q.Add(new Segment(hold,0,0),until-first,rate);
                            q.Add(quiet,to-until,rate);
                        }else Sliding(ref q,sign,first,to,rate);
                        first=to;
                    }
                    q.Add(quiet,start+Dt-last,rate);
                    positive=q.Positive/(1-Leak);negative=q.Negative/(1-Leak);
                    return SignedUnit(q.Strain);
                }
            }

            // u(t) = amplitude * sin(phase + frequency*t). A falling
            // quarter wave uses negative frequency. A zero quarter
            // gives a constant load, including the default quiet case.
            struct Segment {
                readonly double amplitude,offset,quarter;
                internal Segment(double amplitude,double offset,double quarter){
                    this.amplitude=amplitude;this.offset=offset;this.quarter=quarter;
                }
                double Angle(double t){
                    double fraction=(offset+(quarter>0?t:-t))/Math.Abs(quarter);
                    return (Math.PI/2)*Math.Max(0,Math.Min(1,fraction));
                }
                internal double Load(double t){return amplitude==0||quarter==0?amplitude:amplitude*Math.Sin(Angle(t));}

                // Particular solution of tau*y' + y = u. Scale by the
                // smaller ratio to avoid squaring a large frequency.
                double Particular(double t,double tau){
                    double a=Angle(t),r=quarter*(2/Math.PI)/tau;
                    if(Math.Abs(r)<=1)return amplitude*r*(r*Math.Sin(a)-Math.Cos(a))/(1+r*r);
                    double k=1/r;
                    return amplitude*(Math.Sin(a)-k*Math.Cos(a))/(1+k*k);
                }
                internal double Filter(double t,double tau,double decay){
                    if(quarter==0)return amplitude*(1-decay);
                    return amplitude==0?0:Particular(t,tau)-decay*Particular(0,tau);
                }
                internal double Strain(double x,double t){
                    double decay=Math.Exp(-t/Tissue);
                    return x*decay+Filter(t,Tissue,decay);
                }
                // Two filters in series. The complementary drive u-s
                // uses the same membrane leak as the strain drive s.
                internal double SignedDose(double x,double t,bool rate,out double end){
                    end=Strain(x,t);
                    double decay=Math.Exp(-t/Membrane);
                    double input=Filter(t,Membrane,decay);
                    double skin=Factor*(end-x*decay)-(Factor-1)*input;
                    return rate?input-skin:skin;
                }
            }

            static double SignedUnit(double x){return Math.Max(-1,Math.Min(1,x));}
            struct Charge {
                internal double Strain,Positive,Negative;

                // During a monotone quarter wave s can change sign at
                // most once because u has fixed sign. For v=u-s the
                // same bound follows from v'+v/T=u'. Split before
                // rectification so opposite directions cannot cancel.
                internal void Add(Segment wave,double width,bool rate){
                    if(width<=0)return;
                    double decay=Math.Exp(-width/Membrane),end;
                    double signed=wave.SignedDose(Strain,width,rate,out end);
                    double a=rate?wave.Load(0)-Strain:Strain;
                    double b=rate?wave.Load(width)-end:end;
                    double pos=Math.Max(0,signed),neg=Math.Max(0,-signed);
                    if(a*b<0){
                        double lo=0,hi=width;
                        for(int i=0;i<48;i++){
                            double t=.5*(lo+hi),s=wave.Strain(Strain,t);
                            double value=rate?wave.Load(t)-s:s;
                            if((value>0)==(a>0))lo=t;else hi=t;
                        }
                        double zero=.5*(lo+hi),unused;
                        double before=wave.SignedDose(Strain,zero,rate,out unused)*Math.Exp((zero-width)/Membrane);
                        pos=Math.Max(0,a>0?before:signed-before);
                        neg=Math.Max(0,a>0?before-signed:-before);
                    }
                    Positive=Positive*decay+pos;Negative=Negative*decay+neg;
                    Strain=end;
                }
            }

            internal void Observe(Wave wave,double start){
                if(wave==null)throw new ArgumentNullException("wave");
                if(Ticks==Window)throw new InvalidOperationException("Shear window full");
                double a,b;
                strain=wave.Drive(strain,start,rate,out a,out b);
                Record(a,b);
            }
        }
    }
}
