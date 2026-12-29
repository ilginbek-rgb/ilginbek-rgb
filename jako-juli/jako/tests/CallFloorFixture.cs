using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Nine windows, three per phase. The peak in phase one is 55
        // codes above the other two. Swap their order for the control.
        static byte[] FloorShape(int band,int level,bool exchange){
            int second=2+(band-2+3)%10,third=2+(band-2+7)%10;
            var input=new byte[9*WordVoice.Width];
            for(int i=0;i<9;i++){
                int active=i<3?band:((i<6)^exchange?second:third);
                input[i*WordVoice.Width+1+4*active]=(byte)(i<3?level+55:level);
            }
            return PeerCall.FromSpectrum(input);
        }

        static int FloorFamilies(byte[] a,byte[] b){
            var calls=new List<PeerCall>();
            PeerCall.Record(calls,a,10);PeerCall.Record(calls,b,80);
            return calls.Count;
        }

        static double[][] CallFloorSweep(){
            var rows=new List<double[]>();
            for(int band=2;band<12;band++){
                var full=FloorShape(band,125,false);
                var reference=new PeerCall{Shape=full};
                for(int level=30;level<=121;level++){
                    var soft=FloorShape(band,level,false);
                    var other=FloorShape(band,level,true);
                    var quiet=new PeerCall{Shape=soft};
                    rows.Add(new double[]{band,level,reference.Distance(soft),quiet.Distance(other),
                        FloorFamilies(full,soft),FloorFamilies(soft,other),soft.Skip(PeerCall.Bands).Count(b=>b!=0)});
                }
            }
            return rows.ToArray();
        }

        // Separate check before spectral encoding. Only generated mono arrays
        // in memory. An exact integer gain changes neither shape nor duration.
        static double[][] CallGainSweep(){
            var rows=new List<double[]>();
            var original=new List<byte[]>();var amplified=new List<byte[]>();
            int third=Acoustics.Rate*80/1000;
            for(int hz=1000;hz<=6500;hz+=500)
            foreach(int amplitude in new[]{600,700,800})
            foreach(int ratio in new[]{5,6,7})
            foreach(bool first in new[]{false,true}){
                var quiet=new short[3*third];var loud=new short[quiet.Length];
                for(int i=0;i<quiet.Length;i++){
                    int edge=Math.Min(i,quiet.Length-1-i);
                    double taper=Math.Min(1,edge/(.002*Acoustics.Rate));
                    double gain=(first?i<third:i>=2*third)?amplitude/(double)ratio:amplitude;
                    quiet[i]=(short)Math.Round(gain*taper*Math.Sin(2*Math.PI*hz*i/Acoustics.Rate));
                    loud[i]=(short)(4*quiet[i]);
                }
                var a=PeerCall.Describe(quiet,Acoustics.Encode(quiet));
                var b=PeerCall.Describe(loud,Acoustics.Encode(loud));
                if(a==null||b==null)throw new InvalidOperationException("Synthetic tone rejected");
                original.Add(a);amplified.Add(b);
                rows.Add(new double[]{hz,amplitude,ratio,first?1:0,new PeerCall{Shape=a}.Distance(b),
                    FloorFamilies(a,b),0,0}.Concat(a.Select(v=>(double)v)).Concat(b.Select(v=>(double)v)).ToArray());
            }
            // Pair each tone with its amplified counterpart 3000 Hz away.
            // Keep duration and amplitude envelope fixed.
            for(int i=0;i<rows.Count;i++){
                int j=(i+rows.Count/2)%rows.Count;
                rows[i][6]=new PeerCall{Shape=original[i]}.Distance(amplified[j]);
                rows[i][7]=FloorFamilies(original[i],amplified[j]);
            }
            return rows.ToArray();
        }
    }
}
