using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        static CallTransition.Trial ShiftTriple(CallTransition model,int n,byte[] a,byte[] b,byte[] c,bool split=true,ShiftLoss stream=null){
            double t=3*n+1;
            if(split)model.Interrupt();
            model.Observe(SequenceClip(t),a,t+.1);
            if(stream!=null)stream.Add(model.Latest.Value);
            model.Observe(SequenceClip(t+.75),b,t+.85);
            if(stream!=null)stream.Add(model.Latest.Value);
            model.Observe(SequenceClip(t+1.5),c,t+1.6);
            if(stream!=null)stream.Add(model.Latest.Value);
            return model.Latest.Value;
        }

        sealed class ShiftLoss {
            internal double Base,Pooled,Relative,Combined,Weight,Offsets;
            internal int Count;
            internal void Add(CallTransition.Trial t){
                var r=t.Shift.Value;
                Base+=t.Error;Pooled+=r.PooledError;Relative+=r.RelativeError;
                Combined+=r.Error;Weight+=r.ContextShare;Offsets+=r.OffsetShare;
                Count++;
            }
            internal void Report(string name){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Call shift {0} n={1} base={2:F6} pooled={3:F6} offsets={4:F6} mixed={5:F6} context={6:F6} offset={7:F6}",
                    name,Count,Base/Count,Pooled/Count,Relative/Count,Combined/Count,Weight/Count,Offsets/Count));
            }
        }

        // One lower peak per frame in a different random band of
        // the same range. The transition model never sees these peaks
        // separately, only the usual code from the spectral encoder.
        static byte[] ShiftPattern(int[] bands,int start,Random noise){
            if(noise==null)return SequenceShape(bands[0],bands[1],bands[2]);
            int[] peaks=new int[9];
            for(int i=0;i<9;i++)peaks[i]=bands[i/3]*4;
            var spectrum=PhasePattern(peaks);
            for(int i=0;i<9;i++){
                int alt=start+noise.Next(4);
                if(alt>=bands[i/3])alt++;
                int row=i*WordVoice.Width+1;
                spectrum[row+4*alt]=(byte)(spectrum[row+peaks[i]]-noise.Next(5,46));
            }
            return PeerCall.FromSpectrum(spectrum);
        }

        // Each third varies independently. No band in the second
        // range appears in training. In the unsegmented control the
        // model also learns across the joins, without a gap marker.
        static void CallShiftStudy(){
            foreach(string mode in new[]{"continued","reversed","random","fixed","independent","broad","continuous","stream"}){
                var first=new ShiftLoss();var all=new ShiftLoss();var stream=new ShiftLoss();
                bool linked=mode=="continuous"||mode=="stream";
                var blocks=new ShiftLoss[6];
                for(int i=0;i<blocks.Length;i++)blocks[i]=new ShiftLoss();
                for(int run=0;run<64;run++){
                    var rng=new Random(600221+run);var model=new CallTransition();
                    var noiseBands=mode=="broad"||mode=="stream"?new Random(901+run):null;
                    var x=new int[3];var y=new int[3];var z=new int[3];
                    for(int n=0;n<112;n++){
                        int start=n<64?2:7;
                        for(int p=0;p<3;p++){
                            int sign=2*rng.Next(2)-1,noise=2*rng.Next(2)-1;
                            y[p]=start+1+rng.Next(3);
                            x[p]=y[p]-sign;
                            z[p]=y[p]+(mode=="random"?noise:mode=="reversed"&&n>=64?-sign:sign);
                            if(mode=="fixed")z[p]=start+2;
                            if(mode=="independent"){
                                x[p]=start+rng.Next(5);y[p]=start+rng.Next(5);z[p]=start+rng.Next(5);
                            }
                        }
                        var t=ShiftTriple(model,n,ShiftPattern(x,start,noiseBands),ShiftPattern(y,start,noiseBands),
                            ShiftPattern(z,start,noiseBands),!linked,linked&&n>=64?stream:null);
                        if(n<64)continue;
                        if(t.Shift.Value.Prior!=(linked?3*n:n))throw new Exception("Triple clock");
                        if(n==64)first.Add(t);
                        all.Add(t);blocks[(n-64)/8].Add(t);
                    }
                }
                first.Report(mode+" first");all.Report(mode+" follow-up");
                if(mode=="reversed")for(int i=0;i<blocks.Length;i++)blocks[i].Report("reversal "+i);
                if(linked)stream.Report(mode+" every onset");
                bool valid=first.Count==64&&all.Count==3072&&(!linked||stream.Count==9216);
                if(linked)valid&=stream.Combined<stream.Base&&all.Combined<all.Pooled;
                if(mode=="continued"||mode=="broad")valid&=first.Combined<first.Pooled&&all.Combined<all.Base;
                if(mode=="reversed")valid&=first.Combined>first.Pooled&&blocks[5].Combined<blocks[5].Pooled;
                if(mode=="random")valid&=all.Weight<.35*all.Count&&all.Offsets>.75*all.Count;
                if(mode=="fixed")valid&=all.Offsets<.1*all.Count;
                if(mode=="independent")valid&=Math.Abs(all.Combined-all.Base)<.025*all.Count;
                Check(valid,"Yeni bantlarda üçüncü sesin ilk tahmini ve devamındaki hatalar · "+mode);
            }
        }
    }
}
