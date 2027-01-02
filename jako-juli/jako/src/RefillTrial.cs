using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class SkinSeries
        {
            // Isolated, millisecond replay from the first observation. The
            // release-dependent part of the price can follow the recovery of
            // terminal supply instead of being paid entirely on arrival.
            internal sealed class RefillTrial
            {
                readonly SkinSeries series;
                readonly double fraction;
                readonly long padGeneration,leftGeneration,rightGeneration;
                long ticks;
                bool failed;
                internal sealed class Reading {
                    internal readonly FootBalance Balance;
                    internal readonly double LeftDueJ,RightDueJ;
                    internal readonly double LeftUnits,RightUnits;
                    internal Reading(FootBalance balance,double left,double right,double rate){
                        Balance=balance;LeftUnits=left;RightUnits=right;
                        LeftDueJ=left*rate;RightDueJ=right*rate;
                    }
                }
                Reading current;
                internal RefillTrial(SkinSeries series,double fraction){
                    if(!(fraction>=0&&fraction<=1))throw new ArgumentOutOfRangeException("fraction");
                    if(series==null||series.pads==null||(series.left==null)!=(series.right==null)||
                        series.left!=null&&series.left==series.right)throw new ArgumentException("Expected distinct sources");
                    this.series=series;this.fraction=fraction;
                    padGeneration=series.pads.Generation;
                    if(series.left!=null){
                        leftGeneration=series.left.Generation;rightGeneration=series.right.Generation;
                    }
                }
                bool Aligned(double now,long t){
                    return series.pads.Generation==padGeneration&&series.pads.AtTick(now,t)&&
                        (series.left==null||series.left.Generation==leftGeneration&&series.right.Generation==rightGeneration&&
                         series.left.AtTick(now,t)&&series.right.AtTick(now,t));
                }
                int Width {get{return GripMemory.Pads+(series.left==null?0:2);}}
                StretchChannel Channel(int side,int i){
                    if(i<GripMemory.Pads)return series.pads.Read(GripMemory.Pads*side+i);
                    var leg=side==0?series.left:series.right;
                    return i==GripMemory.Pads?leg.Opening:leg.Closing;
                }
                static double Missing(StretchChannel channel){
                    return channel.Deficit(0)+channel.Deficit(1)+channel.Deficit(2);
                }

                // For each ending D' = D - restored + Use * new release.
                // Thus new release + (D-D')/Use is work on the old pool.
                // Keep physical signal counts intact, including quiet ticks.
                Reading Integrate(long from,int length,StretchChannel[] detached){
                    var s=series;
                    int count=Width;
                    double a=current==null?0:current.LeftUnits,b=current==null?0:current.RightUnits;
                    var result=AdvanceFootEvents(from,checked(from+length),current==null?null:current.Balance,
                        s.other,s.baseline,s.energy,s.water,s.emit,s.arrival,s.relay,s.total,0,null,s.respiratory,
                        s.release,(tick,foot)=>{
                            if(detached==null){
                                var w=s.pads.LatestTick(foot);
                                if(s.left!=null)w.Include((foot==0?s.left:s.right).LatestTick());
                                return w;
                            }
                            var next=new PlantarAfferents.ReleaseWindow();
                            for(int i=foot*count;i<(foot+1)*count;i++){
                                long arrived=detached[i].Received,relayed=detached[i].Relayed;
                                next.Sum+=detached[i].Advance(0,tick);
                                next.Arrivals+=(int)(detached[i].Received-arrived);
                                next.RelayPulses+=(int)(detached[i].Relayed-relayed);
                            }
                            return next;
                        },(tick,foot,weight)=>{
                            if(fraction==0||s.release==0)return weight;
                            double previous=foot==0?a:b,missing=0;
                            for(int j=0;j<count;j++)
                                missing+=Missing(detached==null?Channel(foot,j):detached[foot*count+j]);
                            double due=fraction*missing/PlantarAfferents.Use;
                            if(foot==0)a=due;else b=due;
                            double work=weight+(previous-due);
                            if(work < -1e-10)throw new InvalidOperationException("Negative refill work");
                            return Math.Max(0,work);
                        });
                    return result==null?null:new Reading(result,a,b,s.release);
                }

                // Accept one completed tick per call. Re-reading is free.
                // A missing tick cannot be treated as a rested terminal.
                internal Reading Read(double now){
                    if(failed)return null;
                    if(current==null&&Aligned(now,0))return null;
                    if(current!=null&&Aligned(now,ticks))return current;
                    if(!Aligned(now,ticks+1)){failed=true;return null;}
                    current=Integrate(ticks,1,null);
                    if(current==null)failed=true;
                    else ticks++;
                    return current;
                }

                // Stop new emissions in a copy. Traffic in transit, relay
                // firing, terminal refill and respiratory lag can all persist.
                internal Reading IfEmissionsStop(double now,int aheadMs){
                    if(aheadMs<0)throw new ArgumentOutOfRangeException("aheadMs");
                    if(failed||current==null||!Aligned(now,ticks))return null;
                    if(aheadMs==0)return current;
                    int count=Width;
                    var copy=new StretchChannel[2*count];
                    for(int i=0;i<copy.Length;i++)copy[i]=Channel(i/count,i%count);
                    return Integrate(ticks,aheadMs,copy);
                }
            }
        }
    }
}
