using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ObliqueContact
        {
            // Detached extension in the tangent plane at first touch.
            // A constant external force keeps accelerating the axle during
            // loading. The normal pulse, recoil and free spin are unchanged.
            internal sealed partial class DrivenSlip
            {
                internal enum DriveLimit { Separation, HoldStart, HoldEnd }
                readonly ObliqueContact hit;
                readonly double drive;
                struct Part {
                    internal double Start,End,X,V,Reduced,Travel,BeforeJ,AfterJ;
                    internal int Sign;
                }
                readonly List<Part> parts=new List<Part>();
                internal int Count {get{return parts.Count;}}
                internal double End(int i){return parts[i].End;}
                internal int Direction(int i){return parts[i].Sign;}
                internal double Distance {get;private set;}
                internal double Stuck {get;private set;}
                internal readonly double DriveSeconds;
                // Signed force per bird mass acting on the support. A
                // drive can start slip even at zero initial relative speed.
                internal double ShearLimit {get{return hit.friction*hit.Normal.Peak;}}
                internal readonly double HoldShear;
                internal double LossJ {get;private set;}
                internal double Impulse {get;private set;}
                double speed,position;

                internal DrivenSlip(ObliqueContact contact,double acceleration,DriveLimit until=DriveLimit.Separation){
                    if(contact==null)throw new ArgumentNullException("contact");
                    if(until!=DriveLimit.Separation&&until!=DriveLimit.HoldStart&&until!=DriveLimit.HoldEnd)
                        throw new ArgumentOutOfRangeException("until");
                    Validate(acceleration,"acceleration",true);
                    if(contact.Normal.Peak==0)throw new ArgumentException("Expected a loaded contact");
                    hit=contact;drive=acceleration;
                    speed=hit.sign*hit.speed;
                    double rise=hit.Normal.Compression,end=hit.Normal.Duration;
                    DriveSeconds=end;
                    Finite(drive*end);
                    // Relative acceleration from limiting friction has the
                    // same profile as the normal force. Split at the two
                    // instants at which it equals the imposed acceleration.
                    double peak=Finite(hit.limit*(Math.PI/2)/rise).Value;
                    if(drive==0){
                        double stop=hit.Stop??end;
                        Add(0,stop,Math.Sign(speed),hit.Stop.HasValue);
                        Add(stop,end,0,false);
                    }else if(Math.Abs(drive)>=peak){
                        Resolve(0,end,false);
                    }else{
                        double f=(2/Math.PI)*Math.Asin(Math.Abs(drive)/peak);
                        double enter=rise*f,leave=end-(end-rise)*f;
                        Resolve(0,enter,false);
                        Resolve(enter,leave,true);
                        // The cuts have identical slip and sliding loss.
                        // Only the later cut requires sustained traction.
                        // A freely rolling toe can reach different bark.
                        if(until!=DriveLimit.HoldStart&&Stuck>0)HoldShear=-drive*hit.share;
                        if(until!=DriveLimit.Separation&&Stuck>0){
                            DriveSeconds=until==DriveLimit.HoldStart?leave-Stuck:leave;
                            Add(leave,end,0,false);
                        }else Resolve(leave,end,false);
                    }
                    double removed=hit.sign*hit.speed-speed;
                    Impulse=hit.limit==0?0:Finite(hit.share*(removed-drive*DriveSeconds)).Value;
                }

                Part Begin(double a,double b,int sign){
                    return new Part{Start=a,End=b,Sign=sign,X=position,V=speed,
                        Reduced=hit.Reduction(a),Travel=hit.RemovedTravel(a)};
                }
                double Velocity(Part p,double t){
                    return p.Sign==0?0:p.V-drive*(t-p.Start)-p.Sign*(hit.Reduction(t)-p.Reduced);
                }
                double Along(Part p,double t){
                    if(p.Sign==0)return p.X;
                    double dt=t-p.Start;
                    return p.X+dt*(p.V-.5*drive*dt)-
                        p.Sign*(hit.RemovedTravel(t)-p.Travel-dt*p.Reduced);
                }
                // Integrate friction times slip speed over one direction
                // of travel. For removed speed r since the start of this
                // part, v = V - drive*dt - sign*r. Integration by parts
                // gives integral(dt dr) = dt*r - integral(r dt).
                // No subtraction of two large ground-frame energies and
                // no sliding loss from static traction during a hold.
                double Dissipated(Part p,double t){
                    if(p.Sign==0||hit.limit==0||t==p.Start)return 0;
                    double dt=t-p.Start,r=hit.Reduction(t)-p.Reduced;
                    double area=hit.RemovedTravel(t)-p.Travel-dt*p.Reduced;
                    double work=r*(p.Sign*p.V-.5*r)-p.Sign*drive*(dt*r-area);
                    return Math.Max(0,Finite(hit.share*work).Value);
                }
                internal double LossAt(double seconds){
                    Validate(seconds,"seconds");
                    foreach(var p in parts)if(seconds<p.End)
                        return Math.Min(p.AfterJ,p.BeforeJ+Dissipated(p,seconds));
                    return LossJ;
                }
                void Add(double a,double b,int sign,bool stop){
                    if(b<=a)return;
                    var p=Begin(a,b,sign);
                    p.BeforeJ=LossJ;
                    p.AfterJ=LossJ=Finite(LossJ+Dissipated(p,b)).Value;
                    parts.Add(p);
                    double next=Finite(Along(p,b)).Value;
                    Distance=Finite(Distance+Math.Abs(next-position)).Value;
                    if(sign==0)Stuck+=b-a;
                    position=next;speed=stop?0:Finite(Velocity(p,b)).Value;
                }

                // Within one regime an initially sliding contact can reach
                // zero speed at most once. Below capacity it then sticks.
                // Otherwise it resumes sliding against the imposed drive.
                void Resolve(double a,double b,bool hold){
                    if(b<=a)return;
                    int sign=speed==0?(hold?0:-Math.Sign(drive)):Math.Sign(speed);
                    var p=Begin(a,b,sign);
                    if(speed==0||sign*Velocity(p,b)>0){Add(a,b,sign,false);return;}
                    double lo=a,hi=b;
                    for(int i=0;i<60;i++){
                        double t=lo+.5*(hi-lo);
                        if(t==lo||t==hi)break;
                        if(sign*Velocity(p,t)>0)lo=t;else hi=t;
                    }
                    Add(a,hi,sign,true);
                    Add(hi,b,hold?0:-Math.Sign(drive),false);
                }
                internal double SlipAt(double seconds){
                    Validate(seconds,"seconds");
                    foreach(var part in parts)if(seconds<part.End)return Along(part,seconds);
                    return position;
                }
                internal double SpeedAt(double seconds){
                    Validate(seconds,"seconds");
                    foreach(var part in parts)if(seconds<part.End)return Velocity(part,seconds);
                    return speed;
                }
                internal ObliqueContact Contact {get{return hit;}}
            }
        }
    }
}
