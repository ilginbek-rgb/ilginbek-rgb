using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Energy transitions inside device windows. Neither the cut points
        // nor the synthetic waveform labels are given to the segmenter.
        static void HearingEdgeChecks(){
            int paths=0,near=0;
            foreach(string kind in new[]{"soft","hum","click","wave","ambient","pulse","faint"})
            foreach(int gap in new[]{4480,5119,5120,5280,5760}){
                int split=0;
                for(int phase=0;phase<640;phase+=10){
                    int first=16000+phase,second=first+gap,last=second+16000;
                    var stream=new short[last+6400];var random=new Random(94+phase);
                    for(int k=0;k<stream.Length;k++){
                        bool quiet=k>=first&&k<second||k>=last;
                        double value=quiet?0:kind=="soft"?TimingSample(k,280):kind=="wave"?1800*Math.Sin(2*Math.PI*k/64):
                            kind=="pulse"?(k%5==0?1500:0):kind=="faint"?340*Math.Sin(2*Math.PI*253*k/16000):TimingSample(k,1800);
                        if(quiet&&kind=="hum")value=115*Math.Cos(2*Math.PI*k/240);
                        if(quiet&&kind=="click"&&k==first+2210)value=900;
                        if(quiet&&kind=="ambient"){
                            double noise=-3;
                            for(int j=0;j<6;j++)noise+=random.NextDouble();
                            value=126*noise;
                        }
                        stream[k]=(short)value;
                    }
                    int calls=0,through=0;
                    using(var ear=new Hearing()){
                        FeedChunks(ear,stream,0,8,100,11000,clip=>{
                            int end=(int)Math.Round((ear.BlockEnd-ear.TailSeconds-11100)*16000);
                            int begin=end-clip.Length;
                            double word=ear.Timing(clip.Length*SampleTime).EndOf(TimedSymbol('m',.04,.12));
                            if(begin<through||end>stream.Length||!Near(word,100+begin*SampleTime+.12))
                                throw new Exception("Kesit saati veya yinelenen örnek "+kind);
                            for(int i=through;i<begin;i++)
                                if((i<first||i>=second&&i<last)&&stream[i]!=0)
                                    throw new Exception("Kenar kaybı "+kind+" / "+gap+" / "+phase+" / "+i);
                            for(int i=0;i<clip.Length;i++)
                                if(clip[i]!=stream[begin+i])throw new Exception("Örnek sırası");
                            through=end;calls++;
                        });
                    }
                    if(calls<1||calls>2||through<last)throw new Exception("Ses kesildi "+kind+" / "+gap+" / "+phase);
                    if(calls==2)split++;
                    paths++;
                }
                bool exact=kind=="soft"||kind=="hum"||kind=="click";
                if((gap==4480&&split!=0)||(gap>=5280&&split!=64)||
                    (exact&&split!=(gap>=5120?64:0))||(gap==5120&&split<60))
                    throw new Exception("Sessizlik ayrımı "+kind+" / "+gap+" / "+split);
                if(gap==5120)near+=split;
            }
            Check(paths==2240&&near>=440,"2240 yapay ses dizisinde ikinci sesin başı, örnek sırası ve kişi saati korunuyor");
        }
    }
}
