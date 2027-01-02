using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Motion=Tunek.HeatWaterBalance.RoundEntry.RimMotion;
using Shear=Tunek.HeatWaterBalance.ShearTrace;

namespace Tunek
{
    public static partial class Checks
    {
        // Four histories start at rest. Independently change the point
        // on the bark and its instantaneous velocity. Neither factor can
        // change the first crossing of a circular outline.
        static Round[] RimPaths(Random rng,int i,out double direction){
            const double pitch=.00135,radius=64*pitch/(2*Math.PI),t=.006;
            var centre=new Vector(.15,-.05);
            direction=i%2==0?1:-1;
            double along=direction*((i%4<2?.01:.08)+.04*rng.NextDouble());
            var relative=new Vector(-.21-.11*rng.NextDouble(),along);
            double u=2*Math.PI*rng.NextDouble(),v=2*Math.PI*rng.NextDouble();
            var a=4*new Vector(Math.Cos(u),Math.Sin(u));
            var b=8*new Vector(Math.Cos(v),Math.Sin(v));
            // The centre gains a*t²/4, the toe gains zero displacement
            // and both velocities return to their starting values at t.
            var start=new Vector(radius,0)-relative*t+.25*t*t*a;
            var hits=new Round[4];
            for(int k=0;k<4;k++){
                double distance=(k&1)==0?0:direction*.00018;
                double speed=(k&2)==0?0:direction*.06;
                double first=4*distance/(t*t)-speed/t,second=2*speed/t-first;
                var motion=new Motion(0,first,t*.5,second);
                var hit=Round.First(radius,start,centre+relative,centre,a,t*.5,.010,motion,b,t*.25,t*.75);
                if(hit==null||Math.Abs(hit.Time-t)>1e-12||Math.Abs(hit.RimTravel-distance)>1e-12||
                    Math.Abs(hit.Tangent-along)>1e-12||Math.Abs(hit.Rim-speed)>1e-12)
                    throw new Exception("Unmatched drive at entry");
                hits[k]=hit;
                if(hit.Time!=hits[0].Time||hit.Closing!=hits[0].Closing||
                    !NearToe(hit.MaterialM+distance,hits[0].MaterialM))
                    throw new Exception("Surface travel counted twice");
            }
            return hits;
        }

        // A set bit means the comparison held at that clock offset.
        struct RimMasks {
            internal int Different,Positive,Negative;
            internal void Note(int bit,int first,int second){
                if(first!=second)Different|=bit;
                if(first*second>=0)return;
                if(second>0)Positive|=bit;else Negative|=bit;
            }
            internal bool SameFlip(RimMasks other){
                return (Positive&other.Positive)==255||(Negative&other.Negative)==255;
            }
        }

        sealed class RimComparison {
            internal int Arrival,Sign,Flip,Every,Uniform,Preserved,Reversed;
            internal double Energy,Heat,Water;
            internal void Add(RecontactReading a,RecontactReading b,double[] first,double[] other){
                if(RoundDifference(a,b))Arrival++;
                if(a.Sign!=b.Sign)Sign++;
                if(a.Sign*b.Sign<0)Flip++;
                double delta=other[0]-first[0],stored=other[1]-first[1],water=other[2]-first[2];
                if(!NearToe(stored,.625*delta)||!NearToe(water,-.0625*delta))
                    throw new Exception("Unbalanced spin comparison");
                Energy+=Math.Abs(delta);Heat+=Math.Abs(stored);Water+=Math.Abs(water);
            }
        }

        static RimMasks[,] RimStudy(int samples,RimMasks[,] previous){
            const int paths=96,clocks=8,count=paths*clocks;
            var result=new RimMasks[paths,3];
            var effects=new[]{new RimComparison(),new RimComparison(),new RimComparison()};
            var breath=samples==256?new BreathInputStudy():null;
            var power=new HeatWaterBalance.RefillPower(.25,32,FootTickJ);
            int interaction=0,opposite=0,slipReversals=0;
            double cross=0;
            for(int run=0;run<6;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);
                var rng=new Random(568407+run);
                for(int i=0;i<16;i++){
                    int path=16*run+i;
                    double sign;
                    var hits=RimPaths(rng,i,out sign);
                    double bounce=.25+.75*rng.NextDouble(),mu=.2+.4*rng.NextDouble(),phase=rng.NextDouble();
                    bool reversed=sign*(hits[2].Tangent-hits[2].Rim)<0;
                    if(reversed)slipReversals++;
                    for(int h=0;h<clocks;h++){
                        double at=1000*hits[0].Time+(h+.5)/clocks-.5;
                        var rows=new RecontactReading[4];var bills=new double[4][];
                        for(int k=0;k<4;k++){
                            var hit=hits[k];
                            var impact=hit.Impact(1,bounce,.01025,mu,.25,2,2);
                            double slip=impact.At(0).RelativeMps;
                            if((sign*slip<0)!=(k>=2&&reversed))throw new Exception("Wrong sliding direction");
                            var load=new RecontactLoad(impact,at,hit.SurfacePhase(64,phase),samples:samples);
                            var row=RecontactRecord(null,load,96,at,history.Value,true);
                            var cost=PowerAccount(row.Low,row.High,power);
                            if(cost.Signals.Emissions!=cost.Signals.Arrivals)
                                throw new Exception("Incomplete spin history");
                            rows[k]=row;bills[k]=PhaseComparison.Cost(cost);
                            if(breath!=null&&k<2)breath.Add(k,row,power,cost);
                            if(k==0)continue;
                            effects[k-1].Add(rows[0],row,bills[0],bills[k]);
                            result[path,k-1].Note(1<<h,rows[0].Sign,row.Sign);
                        }
                        // Does the change due to the patch depend on speed?
                        double still=bills[1][0]-bills[0][0],moving=bills[3][0]-bills[2][0];
                        cross+=Math.Abs(moving-still);
                        if(Math.Abs(moving-still)>=.0001)interaction++;
                        if(still*moving<0&&Math.Min(Math.Abs(still),Math.Abs(moving))>=.0001)opposite++;
                    }
                    if(previous==null)continue;
                    for(int k=0;k<3;k++){
                        var a=previous[path,k];var b=result[path,k];
                        if((a.Different&b.Different)==255)effects[k].Every++;
                        if(!a.SameFlip(b))continue;
                        effects[k].Uniform++;
                        if(k>0&&reversed)effects[k].Reversed++;
                        else effects[k].Preserved++;
                    }
                }
            }
            Console.WriteLine("    Rim grid {0} · sliding reversals {1} nonadditive {2} opposite {3} mean absolute interaction {4:F8}",
                samples,slipReversals,interaction,opposite,1000*cross/count);
            for(int k=0;k<3;k++){
                var e=effects[k];
                Console.WriteLine("    Rim {0} arm {1} arrival {2} changed {3} flip {4} all {5} strict {6} same/reverse {7}/{8} energy {9:F8} heat {10:F8} water {11:F8}",
                    samples,k+1,e.Arrival,e.Sign,e.Flip,e.Every,e.Uniform,e.Preserved,e.Reversed,
                    1000*e.Energy/count,1000*e.Heat/count,1e6*e.Water/count);
            }
            if(slipReversals!=paths/2||interaction<opposite||opposite==0||!(cross>0))
                throw new Exception("Missing interaction of surface position with velocity");
            foreach(var e in effects)if(e.Arrival!=count||e.Flip<=0||e.Flip>e.Sign||
                e.Uniform!=e.Preserved+e.Reversed||e.Uniform>e.Every||!(e.Energy>0&&e.Heat>0&&e.Water>0))
                throw new Exception("Incomplete sensory comparison");
            if(breath!=null)breath.Finish();
            if(previous!=null){
                var patch=effects[0];var speed=effects[1];var both=effects[2];
                Check(patch.Every==46&&patch.Preserved==11&&patch.Reversed==0&&
                    speed.Every==49&&speed.Preserved==1&&speed.Reversed==3&&
                    both.Every==41&&both.Preserved==3&&both.Reversed==0,
                    "Yüzey hızını değiştirmeden yalnız kabuğun yeri değişince 96 yaklaşmanın 11’inde iki çözünürlük ve sekiz saat kaymasında sinyal sırası tersine dönüyor");
                Check(interaction==749&&opposite==428&&Math.Abs(1000*cross/count-6.87250375)<1e-7&&
                    Math.Abs(1000*patch.Energy/count-3.97875817)<1e-7,
                    "Yüzeyde aynı yer değişiminin sinyal enerjisine katkısı 768 eşleşmenin 428’inde hızla birlikte işaret değiştiriyor. Isı ve su hesabı kapanıyor");
            }
            return result;
        }
        static void RimMotionChecks(){
            BreathInputChecks();
            RimGeometryChecks();
            RimStudy(256,RimStudy(64,null));
        }
    }
}
