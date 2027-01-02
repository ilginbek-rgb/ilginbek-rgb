using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Indices on a ten-band ring. The new call spans 0..3. The two
        // earlier calls span -1..2 and 1..4. Each third of a later
        // encounter independently narrows to three bands or widens to six.
        static byte[] MixSpectrum(int rotation,int side,int mask=-1,int change=0){
            var spectrum=new byte[9*WordVoice.Width];
            for(int f=0;f<9;f++){
                int p=f/3;
                int width=mask<0?4:(mask&(1<<p))==0?3:6;
                int start=width==4?side:side<0?(width==3?-1:-3):(width==3?2:1);
                for(int i=start;i<start+width;i++){
                    int band=2+(rotation+3*p+i+10)%10;
                    bool lower=Math.Abs(change)==p+1&&i==(change<0?0:3);
                    spectrum[f*WordVoice.Width+1+4*band]=(byte)(lower?172:180);
                }
            }
            return PeerCall.FromSpectrum(spectrum);
        }

        // Per third, the narrower update gives query overlap
        // 1/4 + 1/4 + 3/16. The wider one gives 3*(3/16 + 1/24).
        // Both totals are 11/16, regardless of the rounded code mass.
        static void CallMixStudy(){
            int ties=0,onlyA=0,onlyB=0,controls=0,correct=0;
            double worst=0;
            for(int rotation=0;rotation<10;rotation++){
                var a=MixSpectrum(rotation,-1);var b=MixSpectrum(rotation,1);
                var probes=Enumerable.Range(-3,7).Select(k=>MixSpectrum(rotation,0,-1,k)).ToArray();
                for(int left=0;left<8;left++)for(int right=0;right<8;right++){
                    var x=MixSpectrum(rotation,-1,left);var y=MixSpectrum(rotation,1,right);
                    foreach(bool room in new[]{false,true})foreach(bool reverse in new[]{false,true})
                    foreach(bool updateBFirst in new[]{false,true}){
                        var calls=new List<PeerCall>();
                        Action<List<PeerCall>,byte[],double> hear=(list,shape,at)=>{
                            if(room)PeerCall.RecordAmbient(list,shape,at,true);
                            else PeerCall.Record(list,shape,at);
                        };
                        hear(calls,reverse?b:a,45);hear(calls,reverse?a:b,90);
                        hear(calls,updateBFirst?y:x,135);hear(calls,updateBFirst?x:y,180);
                        if(calls.Count!=2||calls.Any(c=>c.Votes!=2))throw new Exception("Unmatched update");
                        int ia=reverse?1:0,ib=1-ia;
                        for(int k=-3;k<=3;k++){
                            var query=probes[k+3];
                            double da=calls[ia].Distance(query),db=calls[ib].Distance(query);
                            var trial=calls.ConvertAll(c=>c.Snapshot());
                            hear(trial,query,225);hear(trial,query,225);
                            if(trial.Count!=2||!PeerCall.Valid(trial,room))throw new Exception("Invalid learned call");
                            int va=trial[ia].Votes-2,vb=trial[ib].Votes-2;
                            if(k==0){
                                worst=Math.Max(worst,Math.Max(Math.Abs(da-.3125),Math.Abs(db-.3125)));
                                ties++;onlyA+=va;onlyB+=vb;
                            }else{
                                controls++;
                                if(k<0?db<da&&vb==1&&va==0:da<db&&va==1&&vb==0)correct++;
                            }
                        }
                    }
                }
            }
            Console.WriteLine("    Call mix ties {0} A {1} B {2} worst {3:E7} controls {4}/{5}",
                ties,onlyA,onlyB,worst,correct,controls);
            Check(ties==5120&&onlyA==0&&onlyB==0&&worst<1e-14,
                "Öğrenmeden sonra 5.120 eşit karşılaştırmada yuvarlama bir ses izine fazladan ağırlık vermiyor");
            Check(correct==30720&&correct==controls,
                "Tek zaman diliminde bir bant zayıflayınca 30.720 örnekte yalnız daha yakın ses izi bir kez güçleniyor");
        }
    }
}
