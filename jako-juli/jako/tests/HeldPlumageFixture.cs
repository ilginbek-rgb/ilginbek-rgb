using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Reuse synthetic retinal surfaces, with independent capture and
        // delivery clocks. No camera, microphone or running simulation.
        static double[][] HeldPlumageSweep(){
            var rows=new List<double[]>();
            var frames=new Dictionary<int,SpatialFrame>();
            for(int source=0;source<3;source++){
                var views=new[]{"still","mask","head","tail"}.ToDictionary(mode=>mode,
                    mode=>PlumageView(10,source,mode).Evidence.Birds.Single());
                foreach(bool mixed in new[]{false,true})
                foreach(int renders in new[]{1,2,4,8})
                foreach(bool early in new[]{false,true})
                foreach(bool covered in new[]{false,true})
                for(int end=0;end<3;end++){
                    var eye=new EyeFlock();
                    Action<int,int,string> send=(ms,capture,mode)=>{
                        SpatialFrame f;
                        if(!frames.TryGetValue(ms,out f)){
                            f=new SpatialFrame(EyeSample(0),CameraEpoch.AddMilliseconds(ms));
                            frames.Add(ms,f);
                        }
                        f.Evidence=new EyeEvidence();
                        var sample=TimedView(views[mode],capture);
                        f.Evidence.Birds.Add(sample);
                        if(mixed){
                            // A second source can refresh independently on
                            // the very frame where the first is still held.
                            var distant=Grey(450,10);
                            distant.MeshSample=!sample.MeshSample;
                            distant.CapturedUtc=f.At;
                            f.Evidence.Birds.Add(distant);
                        }
                        eye.Observe(f);
                    };
                    for(int i=0;i<=8;i++)send(250*i,250*i,"still");
                    bool mesh=source!=2;
                    Func<PeerTrack> track=()=>eye.Visible.Single(p=>p.Sight.MeshSample==mesh);
                    var prior=track();
                    int hits=prior.Hits,measures=prior.Samples;
                    for(int i=1;i<=renders;i++){
                        bool hide=covered&&i==(early?1:renders);
                        send(2000+200*i/renders,2000,hide?"mask":"still");
                    }
                    var held=track();
                    if(held!=prior||held.Hits!=hits||held.Samples!=measures||
                        held.Sight.CapturedUtc!=CameraEpoch.AddSeconds(2))
                        throw new Exception("Repeated surface acquired another sample");
                    int before=held.MotionMask;
                    string change=end==0?"still":end==1?"head":"tail";
                    send(2250,2250,change);
                    var t=track();
                    t.ReadSampleTime(t.Sight.CapturedUtc,102.25,0);
                    var profile=new PlumageMemory{Colors=views["still"].Colors,MotionSamples=8,LastSeen=100};
                    profile.Movement[4]=.60;
                    profile.See(t,102.25);
                    int head=profile.RegionSamples==null?profile.MotionSamples:profile.RegionSamples[1];
                    int body=profile.RegionSamples==null?profile.MotionSamples:profile.RegionSamples[2];
                    var row=new double[]{source,mixed?1:0,renders,early?1:0,covered?1:0,end,before,t.MotionMask,
                        t.Motion,t.MotionSince(102)?1:0,t.Movement[4],t.Movement[5],head,body,profile.Movement[4],
                        t.Hits,t.Samples,0,0};
                    // The next two fresh views can support a new comparison.
                    send(2500,2500,"still");
                    row[17]=track().Motion;row[18]=track().MotionMask;
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
    }
}
