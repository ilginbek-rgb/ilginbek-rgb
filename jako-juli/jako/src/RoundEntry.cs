using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Detached point or circular pad and round branch, in metres and
        // seconds. Translation may accelerate until first contact. The
        // existing impact model takes over in the local tangent plane.
        internal sealed class RoundEntry {
            // Tangential speed (m/s) and two prescribed accelerations
            // (m/s²) at the rim before contact. These are R times the
            // corresponding angular quantities. The drive ends at impact.
            internal struct RimMotion {
                readonly double initial,first,second;
                internal readonly double SwitchAt;
                internal RimMotion(double speed,double a,double change,double b){
                    Validate(speed,"speed",true);Validate(a,"a",true);
                    Validate(change,"change");Validate(b,"b",true);
                    initial=speed;first=a;SwitchAt=change;second=b;
                }
                internal double Travel(double time,out double speed){
                    Validate(time,"time");
                    double before=Math.Min(time,SwitchAt),after=time-before;
                    double mid=Finite(initial+first*before).Value;
                    speed=Finite(mid+second*after).Value;
                    return Finite(before*(initial+.5*first*before)+after*(mid+.5*second*after)).Value;
                }
            }

            internal readonly double Time,Closing,Tangent,NormalSupport,TangentSupport,Rim,RimTravel;
            internal readonly Vector Outward;
            readonly double radius,angle,padRadius;
            // Shift of the initial nearest material point to the contact
            // coordinate, modulo the circumference, in the positive tangent.
            internal readonly double MaterialM;
            RoundEntry(double time,double radius,Vector start,Vector at,Vector toe,Vector support,RimMotion motion,double padRadius){
                this.padRadius=padRadius;
                Time=time;
                RimTravel=motion.Travel(time,out Rim);
                Outward=at/at.Length;
                var along=new Vector(-Outward.Y,Outward.X);
                Closing=-Vector.Multiply(Outward,toe-support);
                Tangent=Vector.Multiply(along,toe-support);
                NormalSupport=-Vector.Multiply(Outward,support);
                TangentSupport=Vector.Multiply(along,support);
                this.radius=radius;
                angle=Math.Atan2(Vector.CrossProduct(start,Outward),Vector.Multiply(start,Outward));
                MaterialM=Finite(radius*angle-RimTravel).Value;
                Finite(Closing);Finite(Tangent);Finite(NormalSupport);Finite(TangentSupport);
                if(!(Closing>0))throw new InvalidOperationException("No resolved inward speed");
            }

            // An integer number of texture periods closes the circle.
            // Remove whole revolutions before combining a potentially long
            // rim travel with the much smaller geometric contact offset.
            internal double SurfacePhase(int periods,double initial){
                Validate(initial,"initial");
                if(initial>=1||periods<=0)throw new ArgumentOutOfRangeException();
                double remaining=RimTravel%(2*Math.PI*radius);
                double cycles=periods*((angle-remaining/radius)/(2*Math.PI));
                double phase=initial+(cycles%1);
                phase-=Math.Floor(phase);
                return phase<1?phase:0;
            }

            internal ObliqueContact Impact(double ratio,double restitution,double compression,double friction,
                double heatFraction,double latentJPerMg,double spinFactor,double padFactor=0,double padRate=0){
                // Positive angular rates turn both circles the same way.
                // The velocities at their facing points have opposite signs.
                Validate(padRate,"padRate",true);
                if(padRadius==0&&(padFactor!=0||padRate!=0))throw new ArgumentException("Point has no axis");
                if(padFactor==0&&padRate!=0)throw new ArgumentOutOfRangeException("padRate");
                return new ObliqueContact(Closing,NormalSupport,ratio,restitution,compression,Tangent,
                    TangentSupport,friction,heatFraction,latentJPerMg,spinFactor,Rim,padFactor,-padRate*padRadius);
            }

            // Scale each piece to one unit of time and one unit of radius.
            // q(s)=p+s*(u+s*h). Distances at the two ends alone can miss
            // a complete traverse, even twice on a single parabola.
            struct Piece {
                internal Vector P,U,H;
                internal Vector Point(double s){return P+s*(U+s*H);}
                double Slope(double s){return Vector.Multiply(Point(s),U+(2*s)*H);}
                double Gap(double s){return Point(s).LengthSquared-1;}
                static void Cut(List<double> cuts,double x){
                    if(x>0&&x<1)cuts.Add(x);
                }
                // The derivative of q dot q' is quadratic. Its zeros
                // isolate monotone pieces of the radial slope.
                List<double> Turns(){
                    var cuts=new List<double>{0,1};
                    double a=6*H.LengthSquared,b=6*Vector.Multiply(U,H);
                    double c=U.LengthSquared+2*Vector.Multiply(P,H);
                    double scale=Finite(Math.Max(a,Math.Max(Math.Abs(b),Math.Abs(c)))).Value;
                    if(scale==0)return cuts;
                    a/=scale;b/=scale;c/=scale;
                    double d=b*b-4*a*c;
                    if(a>0&&d>0){
                        double q=-.5*(b+(b<0?-1:1)*Math.Sqrt(d));
                        Cut(cuts,q/a);Cut(cuts,c/q);
                    }else if(a==0&&b!=0)Cut(cuts,-c/b);
                    cuts.Sort();
                    for(int i=cuts.Count-1;i>0;i--){
                        double l=cuts[i-1],r=cuts[i],x=Slope(l),y=Slope(r);
                        if(!(x<0&&y>0||x>0&&y<0))continue;
                        for(int k=0;k<60;k++){
                            double s=l+(r-l)*.5;
                            if(s==l||s==r)break;
                            if((Slope(s)<0)==(x<0))l=s;else r=s;
                        }
                        cuts.Insert(i,l+(r-l)*.5);
                    }
                    return cuts;
                }
                internal double? First(){
                    const double roundoff=2e-14;
                    if(Gap(0)<-roundoff)throw new ArgumentException("Point already inside the branch");
                    if(Math.Abs(Gap(0))<=roundoff&&Slope(0)<-roundoff)return 0;
                    var cuts=Turns();
                    for(int i=1;i<cuts.Count;i++){
                        double l=cuts[i-1],r=cuts[i],end=Gap(r);
                        // Ignore a pure graze at a radial minimum. An
                        // inward crossing exactly at the horizon counts.
                        if(end>=-roundoff){
                            if(r==1&&end<=roundoff&&Slope(r)<-roundoff)return r;
                            continue;
                        }
                        // A point already resting on the boundary can be
                        // pressed in without an impact. That needs a load
                        // model. Do not invent a tiny collision by bisection.
                        if(Math.Abs(Gap(l))<=roundoff&&Math.Abs(Slope(l))<=roundoff)
                            throw new InvalidOperationException("Unresolved load from rest");
                        for(int k=0;k<60;k++){
                            double s=l+(r-l)*.5;
                            if(s==l||s==r)break;
                            if(Gap(s)>0)l=s;else r=s;
                        }
                        return l+(r-l)*.5;
                    }
                    return null;
                }
            }

            // The original forecast assumes a constant toe velocity.
            internal static RoundEntry First(double radius,Vector offset,Vector toe,Vector centre,
                Vector acceleration,double turn,double horizon,double rim){
                return First(radius,offset,toe,centre,acceleration,turn,horizon,rim,new Vector(),0,0);
            }

            // offset = toe minus centre at the forecast. Compare prescribed
            // free paths up to the first inward crossing. The support
            // acceleration reverses at turn. The toe acceleration reverses
            // between toeFirst and toeSecond. Rim speed stays constant.
            internal static RoundEntry First(double radius,Vector offset,Vector toe,Vector centre,
                Vector acceleration,double turn,double horizon,double rim,
                Vector toeAcceleration,double toeFirst,double toeSecond){
                return First(radius,offset,toe,centre,acceleration,turn,horizon,
                    new RimMotion(rim,0,0,0),toeAcceleration,toeFirst,toeSecond);
            }

            // Rotating a circular cross section does not alter its outline.
            // Find the crossing once, then evaluate the bark position and
            // velocity at that instant, even if a drive change lies ahead.
            internal static RoundEntry First(double radius,Vector offset,Vector toe,Vector centre,
                Vector acceleration,double turn,double horizon,RimMotion motion,
                Vector toeAcceleration,double toeFirst,double toeSecond,double padRadius=0){
                Validate(padRadius,"padRadius");
                Validate(radius,"radius");Validate(turn,"turn");Validate(horizon,"horizon");
                Validate(toeFirst,"toeFirst");Validate(toeSecond,"toeSecond");
                if(radius==0||horizon==0||turn>horizon||motion.SwitchAt>horizon||toeFirst>toeSecond||toeSecond>horizon)
                    throw new ArgumentOutOfRangeException();
                foreach(var v in new[]{offset,toe,centre,acceleration,toeAcceleration}){
                    Validate(v.X,"x",true);Validate(v.Y,"y",true);
                }
                // The offset is measured between centres. Inflate the
                // crossing radius only. Bark travel and texture pitch
                // still belong to the wood. Pad rotation affects the
                // surface velocity at impact but not the crossing.
                double reach=Finite(radius+padRadius).Value;
                var start=offset/reach;
                double clock=0;
                bool pulse=toeFirst<toeSecond&&(toeAcceleration.X!=0||toeAcceleration.Y!=0);
                while(clock<horizon){
                    // Take each common boundary once. Advance to the exact
                    // cut rather than adding rounded durations to the clock.
                    double end=clock<turn?turn:horizon;
                    if(pulse&&clock<toeSecond)end=Math.Min(end,clock<toeFirst?toeFirst:toeSecond);
                    double span=end-clock;
                    var a=clock<turn?acceleration:-acceleration;
                    var foot=clock>=toeFirst&&clock<toeSecond?-toeAcceleration:toeAcceleration;
                    var relative=a-foot;
                    var part=new Piece{P=offset/reach,U=(toe-centre)*span/reach,
                        H=-.5*span*span*relative/reach};
                    Finite(part.P.LengthSquared+part.U.LengthSquared+part.H.LengthSquared);
                    var f=part.First();
                    if(f.HasValue){
                        double dt=span*f.Value;
                        return new RoundEntry(clock+dt,radius,start,part.Point(f.Value),
                            toe+foot*dt,centre+a*dt,motion,padRadius);
                    }
                    offset+=span*((toe-centre)-.5*span*relative);
                    toe+=foot*span;centre+=a*span;clock=end;
                }
                return null;
            }
        }
    }
}
