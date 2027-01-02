using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Detached point toe and circular cross section, in metres and
        // seconds. Translation may accelerate until first contact. The
        // existing impact model takes over in the local tangent plane.
        internal sealed class RoundEntry {
            internal readonly double Time,Closing,Tangent,NormalSupport,TangentSupport,Rim;
            internal readonly Vector Outward;
            // Shift of the initial nearest material point to the contact
            // coordinate, modulo the circumference, in the positive tangent.
            internal readonly double MaterialM;
            RoundEntry(double time,double radius,Vector start,Vector at,Vector toe,Vector support,double rim){
                Time=time;Rim=rim;
                Outward=at/at.Length;
                var along=new Vector(-Outward.Y,Outward.X);
                Closing=-Vector.Multiply(Outward,toe-support);
                Tangent=Vector.Multiply(along,toe-support);
                NormalSupport=-Vector.Multiply(Outward,support);
                TangentSupport=Vector.Multiply(along,support);
                double angle=Math.Atan2(Vector.CrossProduct(start,Outward),Vector.Multiply(start,Outward));
                MaterialM=Finite(radius*angle-rim*time).Value;
                Finite(Closing);Finite(Tangent);Finite(NormalSupport);Finite(TangentSupport);
                if(!(Closing>0))throw new InvalidOperationException("No resolved inward speed");
            }

            internal ObliqueContact Impact(double ratio,double restitution,double compression,double friction,
                double heatFraction,double latentJPerMg,double spinFactor){
                return new ObliqueContact(Closing,NormalSupport,ratio,restitution,compression,Tangent,
                    TangentSupport,friction,heatFraction,latentJPerMg,spinFactor,Rim);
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

            // offset = toe minus centre at the forecast. Only the support
            // accelerates. Its acceleration changes sign once at 'turn'.
            // Constant rim speed before contact. No future measurements.
            internal static RoundEntry First(double radius,Vector offset,Vector toe,Vector centre,
                Vector acceleration,double turn,double horizon,double rim){
                Validate(radius,"radius");Validate(turn,"turn");Validate(horizon,"horizon");
                Validate(rim,"rim",true);
                if(radius==0||horizon==0||turn>horizon)throw new ArgumentOutOfRangeException();
                foreach(var v in new[]{offset,toe,centre,acceleration}){
                    Validate(v.X,"x",true);Validate(v.Y,"y",true);
                }
                var start=offset/radius;
                double clock=0;
                for(int i=0;i<2;i++){
                    double span=(i==0?turn:horizon)-clock;
                    var a=i==0?acceleration:-acceleration;
                    if(span==0)continue;
                    var part=new Piece{P=offset/radius,U=(toe-centre)*span/radius,
                        H=-.5*span*span*a/radius};
                    Finite(part.P.LengthSquared+part.U.LengthSquared+part.H.LengthSquared);
                    var f=part.First();
                    if(f.HasValue)return new RoundEntry(clock+span*f.Value,radius,start,part.Point(f.Value),
                        toe,centre+a*(span*f.Value),rim);
                    offset+=span*((toe-centre)-.5*span*a);
                    centre+=a*span;clock+=span;
                }
                return null;
            }
        }
    }
}
