using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ObliqueContact
        {
            internal sealed partial class DrivenSlip
            {
                // In the tangent plane, the toe centre can keep moving over
                // the wood even when the contacting surfaces do not slip.
                // Keep the original slip trajectory for shear and work.
                internal sealed class FootprintPath
                {
                    readonly DrivenSlip motion;
                    readonly double end,drift,acceleration,share;
                    readonly List<double> ends=new List<double>();
                    internal int Count {get{return ends.Count;}}
                    internal double End(int i){return ends[i];}
                    internal double Distance {get;private set;}

                    internal FootprintPath(DrivenSlip path){
                        if(path==null)throw new ArgumentNullException("path");
                        var m=path.hit;
                        if(!m.RollingPad)throw new ArgumentException("Expected a rotating pad");
                        motion=path;end=m.Normal.Duration;
                        // For initial slip v, pad surface speed u, toe fraction
                        // p and drive a, the pad contribution at t is
                        // u - p*(v - a*min(t,cut) - current slip speed).
                        // Subtract it before integrating. With no traction
                        // only the two centre motions and the wood spin matter.
                        share=m.limit==0?0:m.share+m.other+m.turn;
                        double p=m.limit==0?1:m.padTurn;
                        drift=Finite(p*(m.along-m.rim)-share*m.pad).Value;
                        acceleration=p*path.drive;
                        if(path.drive==0){
                            double? turn=m.FootprintTurn();
                            if(turn.HasValue)ends.Add(turn.Value);
                        }else FindTurns();
                        ends.Add(end);
                        double start=0;
                        foreach(double t in ends){
                            double to=At(t);
                            Distance=Finite(Distance+Math.Abs(to-start)).Value;
                            start=to;
                        }
                    }

                    internal double SpeedAt(double seconds){
                        Validate(seconds,"seconds");
                        double t=Math.Min(end,seconds);
                        return Finite(share*motion.SpeedAt(t)+(drift-acceleration*Math.Min(t,motion.DriveSeconds))).Value;
                    }

                    internal double At(double seconds){
                        Validate(seconds,"seconds");
                        if(motion.drive==0)return motion.hit.FootprintAt(seconds);
                        double t=Math.Min(end,seconds),active=Math.Min(t,motion.DriveSeconds);
                        return Finite(share*motion.SlipAt(t)+active*(drift-.5*acceleration*active)
                            +(t-active)*(drift-acceleration*active)).Value;
                    }

                    // In a sliding piece the derivative of footprint speed
                    // is -drive minus signed friction scaled by share. Its
                    // zeros differ from the slip solver's cuts. During a
                    // hold the derivative is constant until the drive ends.
                    void FindTurns(){
                        var m=motion.hit;
                        var cuts=new List<double>{0,motion.DriveSeconds};
                        foreach(var part in motion.parts)cuts.Add(part.End);
                        double rise=m.Normal.Compression;
                        double peak=share*m.limit*(Math.PI/2)/rise;
                        if(Math.Abs(motion.drive)<peak){
                            double f=2/Math.PI*Math.Asin(Math.Abs(motion.drive)/peak);
                            cuts.Add(rise*f);cuts.Add(end-(end-rise)*f);
                        }
                        cuts.Sort();
                        // A zero exactly at a cut counts only if the
                        // direction changes. Merge equal-direction spans
                        // to preserve the approached side of a band edge.
                        int sign=0;double previous=0;
                        foreach(double t in cuts){
                            double v=SpeedAt(t);
                            if(v==0)continue;
                            int next=Math.Sign(v);
                            if(sign!=0&&sign!=next){
                                double a=previous,b=t;
                                for(int j=0;j<60;j++){
                                    double mid=a+.5*(b-a);
                                    if(mid==a||mid==b)break;
                                    if(Math.Sign(SpeedAt(mid))==sign)a=mid;else b=mid;
                                }
                                ends.Add(a+.5*(b-a));
                            }
                            sign=next;previous=t;
                        }
                    }
                }
            }
        }
    }
}
