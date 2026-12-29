using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // The last stable pose was captured at 1 s. The rendering clock
        // can start late. Until the next capture, a redraw may also bring
        // a genuinely new observation from an unrelated source.
        static double[][] PoseIntervalSweep(){
            const long second=TimeSpan.TicksPerSecond;
            var rows=new List<double[]>();
            var frames=new Dictionary<long,SpatialFrame>();
            for(int source=0;source<3;source++){
                bool mesh=source!=2;
                var views=new[]{"still","head","tail"}.ToDictionary(mode=>mode,
                    mode=>PlumageView(10,source,mode).Evidence.Birds.Single());
                foreach(long gap in new[]{2*second,3*second-1,3*second,3*second+1,
                    13*second/4,4*second,21*second/4})
                foreach(int lag in new[]{0,500,1250})
                foreach(int context in new[]{0,1,2})
                foreach(string change in new[]{"head","tail"}){
                    var eye=new EyeFlock();
                    Action<long,long,string> show=(render,captured,mode)=>{
                        SpatialFrame f;
                        if(!frames.TryGetValue(render,out f)){
                            f=new SpatialFrame(EyeSample(0),CameraEpoch.AddTicks(render));
                            frames.Add(render,f);
                        }
                        f.Evidence=new EyeEvidence();
                        var sample=TimedView(views[mode],0);
                        sample.CapturedUtc=CameraEpoch.AddTicks(captured);
                        f.Evidence.Birds.Add(sample);
                        if(context==2){
                            var other=Grey(450,10);
                            other.MeshSample=!mesh;
                            other.CapturedUtc=f.At;
                            f.Evidence.Birds.Add(other);
                        }
                        eye.Observe(f);
                    };
                    Func<bool,PeerTrack> track=isMesh=>eye.Visible.SingleOrDefault(p=>p.Sight.MeshSample==isMesh);
                    for(int i=0;i<5;i++){
                        long captured=i*second/4;
                        show(captured+lag*TimeSpan.TicksPerMillisecond,captured,"still");
                    }
                    var first=track(mesh);var otherTrack=track(!mesh);
                    if(first==null||first.Hits!=5||first.Samples!=4)throw new Exception("Invalid starting pose");
                    if(context!=0)foreach(long step in new[]{3*second/2,5*second/2,3*second})
                        if(step<gap)show(second+step,second,"still");
                    if(first.Hits!=5||first.Samples!=4)throw new Exception("A redraw produced a measurement");
                    long end=second+gap;
                    show(end,end,change);
                    var current=track(mesh);
                    if(current!=null)current.ReadSampleTime(CameraEpoch.AddTicks(end),100+end/(double)second,0);
                    var row=new double[]{source,gap,lag,context,change=="head"?1:0,
                        current==first?1:0,current==null?0:current.Motion,
                        current!=null&&current.MotionSince(101)?1:0,
                        otherTrack!=null&&otherTrack==track(!mesh)?1:0,0,0};
                    // Two fresh endpoints after an interruption can support
                    // a new motion interval, independent of the old one.
                    long again=end+second/4;
                    show(again,again,"still");
                    var resumed=track(mesh);
                    if(resumed!=null){
                        resumed.ReadSampleTime(CameraEpoch.AddTicks(again),100+again/(double)second,0);
                        row[9]=resumed.MotionSince(100+end/(double)second)?1:0;
                        row[10]=resumed.Samples;
                    }
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
    }
}
