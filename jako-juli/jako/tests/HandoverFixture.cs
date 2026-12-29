using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly string[] HandoverCases={"uninterrupted","earlier","later","cache",
            "withdrawn","malformed","missing","session","expired","stale"};

        // Use the reader's actual selection path. No mesh may enter the gap.
        // What remains visible there is a synthetic local background.
        static SpatialFrame HandoverGap(string file,double t,string mode,byte background,float z){
            var frame=SupportView(t,background,z);
            var at=frame.At;
            long ms=NeighbourHabitat.Milliseconds(at);
            object marker=new{utcMs=ms-(mode=="expired"?3001:80),support=(object)null};
            if(mode=="malformed")marker=new{utcMs=ms-80};
            var report=ApertureReport(file,at,0,0,marker,mode=="withdrawn");
            int lag=mode=="stale"?3001:mode=="later"?79:mode=="cache"?205:81;
            var packet=AperturePacket(at.AddMilliseconds(-Math.Min(lag,3000)),at,0,ApertureEye(0));
            if(mode=="stale")packet.At=at.AddMilliseconds(-lag);
            if(mode=="session")packet.Session=report.Session=new string('b',32);
            bool read=mode!="cache"&&mode!="between";
            string waiting;
            var mesh=SpatialInput.SelectMesh(mode=="withdrawn"?null:report,at,read,
                read&&mode!="missing"?packet:null,mode=="cache"?packet:null,out waiting);
            if(mesh!=null)throw new Exception("Unpaired file reached the retina");
            frame.PendingMeshSession=waiting;
            return frame;
        }

        static double[][] HandoverSweep(){
            var rows=new List<double[]>();
            var file=Path.GetTempFileName();
            try{
                foreach(bool shared in new[]{true,false})
                foreach(bool screen in new[]{true,false})
                foreach(int stage in new[]{0,1,2}){
                    // Before the cover appears, only the branch can depend on the file.
                    if(!shared&&(!screen||stage==0))continue;
                    byte rail=shared?(byte)9:(byte)2;
                    var first=SupportView(5,rail,2,0,4.96,SurfaceSession);
                    var next=SupportView(5.4,rail,2,0,5.36,SurfaceSession);
                    var cover=SupportView(5.6,screen?(byte)8:(byte)1,1,0,5.56,SurfaceSession);
                    double t=stage==0?5.125:stage==1?5.725:6.525;
                    foreach(int mode in Enumerable.Range(0,HandoverCases.Length))
                    foreach(int backdrop in new[]{0,1,2}){
                        byte tag=backdrop==2?(byte)3:(byte)2;
                        float z=backdrop==0?0:backdrop==1?2:3;
                        var gap=mode==0?null:HandoverGap(file,t,HandoverCases[mode],tag,z);
                        var between=mode==0?null:HandoverGap(file,t+.125,"between",tag,z);
                        foreach(bool changed in new[]{false,true}){
                            var trace=new SupportRecall();var memory=new ObjectContinuity();
                            Action<int> pause=step=>{
                                if(stage==step&&gap!=null){
                                    trace.Observe(gap,memory);
                                    trace.Observe(between,memory);
                                }
                            };
                            trace.Observe(first,memory);pause(0);
                            trace.Observe(next,memory);trace.Observe(cover,memory);pause(1);
                            byte result=changed?(byte)(rail+1):rail;
                            trace.Observe(SupportView(6.4,result,changed?3:2,0,6.36,SurfaceSession),memory);
                            pause(2);
                            bool early=memory.Supports.Count>0;
                            trace.Observe(SupportView(6.8,result,changed?3:2,0,6.76,SurfaceSession),memory);
                            var score=memory.Supports.SingleOrDefault();
                            rows.Add(new double[]{shared?1:0,screen?1:0,stage,mode,backdrop,changed?1:0,
                                early?1:0,score==null?0:score.Evidence,score==null?-1:score.Matches,
                                score==null?0:score.Kind});
                        }
                    }
                }
            }finally{File.Delete(file);}
            return rows.ToArray();
        }
    }
}
