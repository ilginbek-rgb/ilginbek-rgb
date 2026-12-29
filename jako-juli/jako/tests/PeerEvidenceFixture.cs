using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly int[][] PeerOrders={
            new[]{0,1,2},new[]{0,2,1},new[]{1,0,2},new[]{1,2,0},new[]{2,0,1},new[]{2,1,0}
        };

        // Synthetic profiles. Only measured differences enter the fixture.
        // Channel 0 is pigment change, 1 head motion and 2 body motion.
        static PlumageMemory PeerProfile(double colour=0,int missing=-1,int count=0){
            var p=new PlumageMemory{Colors=Grey(0,0).Colors,MotionSamples=8};
            p.Colors[0]=colour;p.Colors[1]=1-colour;
            if(missing>=0){
                p.RegionSamples=new[]{8,8,8};
                p.RegionSamples[missing]=count;
            }
            return p;
        }
        static PeerTrack PeerObservation(){
            return new PeerTrack{Sight=Grey(0,0),Samples=8};
        }
        static double RegionDelta(int channel,double distance){
            return distance*(channel==0?2:Math.Sqrt(2));
        }
        // Return a stable profile number, independent of list order.
        // An unresolved observation must not grow the list on a second read.
        static int PeerResult(PeerTrack track,PlumageMemory[] profiles,int[] order,
            byte[] voice=null,bool background=false,PlumageMemory occupied=null){
            var memory=new PeerMemory();
            foreach(int i in order)memory.Known.Add(profiles[i]);
            if(background)for(int n=1;n<=3;n++)PeerCall.RecordAmbient(memory.Ambient,voice,45*n);
            var busy=occupied==null?new PlumageMemory[0]:new[]{occupied};
            var first=memory.Identify(track,voice,busy,false);
            var again=memory.Identify(track,voice,busy,true);
            if(first!=again||memory.Known.Count!=profiles.Length||!memory.Valid())
                throw new Exception("Reading a match changed the candidate list");
            return first==null?0:Array.IndexOf(profiles,first)+1;
        }

        static double[][] PeerEvidenceSweep(){
            var rows=new List<double[]>();
            for(int channel=0;channel<3;channel++)
            for(int history=0;history<3;history++)
            foreach(double difference in new[]{.12,.20,.30})
            foreach(double colour in new[]{.04,.12,.24,.32})
            foreach(bool swapped in new[]{false,true}){
                var track=PeerObservation();
                var profiles=new[]{PeerProfile(),PeerProfile(),PeerProfile(colour,channel,history)};
                profiles[1].Movement[3+channel]=RegionDelta(channel,difference);
                if(swapped)track.Movement[3+channel]=profiles[1].Movement[3+channel];
                for(int k=0;k<PeerOrders.Length;k++){
                    var order=PeerOrders[k];
                    int expected=colour<.075?0:(swapped?2:1);
                    int result=PeerResult(track,profiles,order);
                    int busy=PeerResult(track,profiles,order,null,false,profiles[2]);
                    rows.Add(new double[]{channel,history,difference,colour,swapped?2:1,k,expected,result,busy});
                }
            }
            return rows.ToArray();
        }

        static double[][] MissingHistorySweep(){
            var rows=new List<double[]>();
            for(int channel=0;channel<3;channel++)
            for(int history=0;history<3;history++)
            foreach(double difference in new[]{0,.02,.12,.20,.25,.30})
            foreach(bool reverse in new[]{false,true})
            foreach(int source in new[]{0,1,2}){
                var track=PeerObservation();
                var profiles=new[]{PeerProfile(),PeerProfile()};
                profiles[0].Movement[3+channel]=RegionDelta(channel,difference);
                profiles[1].MotionSamples=history;
                var order=reverse?new[]{1,0}:new[]{0,1};
                var sound=source==0?null:SyntheticCallBand(4);
                if(source!=0)for(int n=1;n<=3;n++)PeerCall.Record(profiles[source-1].Calls,sound,n);
                int result=PeerResult(track,profiles,order,sound);
                int masked=source==0?result:PeerResult(track,profiles,order,sound,true);
                rows.Add(new double[]{channel,history,difference,reverse?1:0,source,result,masked});
            }
            return rows.ToArray();
        }
    }
}
