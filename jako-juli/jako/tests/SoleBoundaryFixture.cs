using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // One reading at each of four toe bases, then the second foot, then
        // both full soles. No coordinates or object labels enter the cue.
        sealed class SoleProbe
        {
            internal const double Step=3.0/512;
            readonly LandingTrace trace=new LandingTrace();
            readonly LandingTouch[] maps={new LandingTouch(),new LandingTouch()};
            readonly BirdMotion pose=new BirdMotion();
            readonly double[] pads=new double[24];
            readonly int lead,other;
            double time;
            internal double Prior,Prediction;
            internal LandingTouch Map {get{return maps[lead];}}
            internal SoleProbe(int foot){lead=foot;other=1-foot;}
            void Load(int foot,double grip,double load,double reading){
                var f=pose.Feet[foot];
                f.Load=load;f.Grip=grip;f.Lift=load>0?0:.1;
                for(int p=0;p<12;p++)pads[foot*12+p]=load*reading;
            }
            internal void Open(double x,int sign,int repeats=1){
                time+=1;
                Load(lead,0,0,0);Load(other,0,0,0);
                trace.Observe(maps,pose,pads,time);
                double cue=.5+x*Step;
                Load(lead,.35,1,cue);
                trace.Observe(maps,pose,pads,time+.04);
                Prior=trace.Expected(other*12)??.5;
                Load(lead,.65,.75,cue);Load(other,.4,.25,.5+sign*.25);
                for(int i=0;i<repeats;i++)trace.Observe(maps,pose,pads,time+.08);
                Prediction=trace.Revised(other*12)??Prior;
                for(int p=0;p<12;p++){
                    var first=trace.Expected(lead*12+p);
                    if((trace.Revised(lead*12+p)??first)!=first||
                        !Near(trace.Revised(other*12+p)??Prior,Prediction))
                        throw new Exception("İlk ayak tahmini veya taban simetrisi değişti");
                }
            }
            internal void Settle(double value){
                Load(lead,1,.5,.5);Load(other,1,.5,value);
                trace.Observe(maps,pose,pads,time+.12);
                trace.Observe(maps,pose,pads,time+.12);
                if(!Map.Valid())throw new Exception("İniş basıncı geçersiz");
            }
            internal void Train(bool agree){
                for(int n=0;n<16;n++)foreach(int side in new[]{-1,1}){
                    int sign=n%2==0?1:-1;
                    Open(side,sign);
                    Settle(.5+.2*sign*(agree?1:side));
                }
                if(Map.Fields.Count!=2||Map.Pressure.Patterns.Count!=2)
                    throw new Exception("İki ayrı ilk temas bekleniyordu");
            }
            internal double? RevisedError {get{return trace.RevisedError(time+.12);}}
            internal double? FirstError {get{return trace.RecentError(time+.12);}}
        }

        static double[] SoleBoundary(int foot,bool agree,bool reverse,double x,int sign){
            var probe=new SoleProbe(foot);probe.Train(agree);
            var map=probe.Map;
            if(reverse){map.Fields.Reverse();map.Pressure.Patterns.Reverse();}
            probe.Open(x,sign);
            double before=probe.Prediction;
            probe.Settle(.61);
            var a=map.Fields.Single(f=>f.Initial[0]<.5);
            var b=map.Pressure.Patterns.Single(f=>f.Cue[0]<.5);
            return new double[]{probe.Prior,before,a.Samples,b.Samples,map.Contacts,map.Pressure.Closures};
        }
    }
}
