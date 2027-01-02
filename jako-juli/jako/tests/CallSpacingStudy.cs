using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class SpacingLoss {
            internal double Base,Adapted,Raw,Weight;
            internal int Count;
            internal void Note(CallShift.Trial s){
                var t=s.Timing.Value;
                Base+=s.Error;Adapted+=t.Error;Raw+=t.CandidateError;Weight+=t.Share;
                Count++;
                if(!(t.Error>=0&&t.Error<=1+1e-10&&t.Share>=0&&t.Share<=1))
                    throw new Exception("Invalid prediction");
            }
            internal void Report(string mode,int wins){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Spacing {0} n={1} base={2:F6} corrected={3:F6} combined={4:F6} weight={5:F5}{6}",
                    mode,Count,Base/Count,Raw/Count,Adapted/Count,Weight/Count,wins<0?"":" wins="+wins));
            }
        }

        // All observations form one continuous stream. Only the scorer
        // knows which sound closes a group. The predictor receives the
        // same 36 spectral shares and clip times as the existing reader.
        static void CallSpacingStudy(){
            foreach(string mode in new[]{"clean","extra","equal","shuffle","faster","jitter","switch","independent","new"}){
                var all=new SpacingLoss();var endings=new SpacingLoss();var first=new SpacingLoss();
                int wins=0;
                for(int run=0;run<64;run++){
                    var rng=new Random((mode=="new"?71893:600221)+run);
                    var timing=new Random(71113+run);
                    var noise=mode=="extra"||mode=="new"?new Random(901+run):null;
                    var model=new CallTransition();double t=1,saved=0;
                    double longRatio=mode=="new"?1.2+1.5*timing.NextDouble():2;
                    var x=new int[3];var y=new int[3];var z=new int[3];
                    for(int n=0;n<112;n++){
                        int start=n<64?2:7;
                        for(int p=0;p<3;p++){
                            int sign=2*rng.Next(2)-1;
                            rng.Next(2); // Keep the original spectral draws.
                            y[p]=start+1+rng.Next(3);x[p]=y[p]-sign;z[p]=y[p]+sign;
                            if(mode=="independent"){
                                x[p]=start+rng.Next(5);y[p]=start+rng.Next(5);z[p]=start+rng.Next(5);
                            }
                        }
                        int gap=mode=="shuffle"?timing.Next(3):mode=="switch"&&n>=64?2:0;
                        for(int pos=0;pos<3;pos++){
                            double dt=pos==gap?.75*longRatio:.75;
                            if(mode=="equal")dt=1;
                            if(mode=="faster"&&n>=64)dt*=.65;
                            if(mode=="jitter")dt*=.7+.6*timing.NextDouble();
                            if(mode=="new")dt*=.85+.30*timing.NextDouble();
                            if(pos>0||n>0)t+=dt;
                            var shape=ShiftPattern(pos==0?x:pos==1?y:z,start,noise);
                            model.Observe(SequenceClip(t),shape,t+.1);
                            if(n<64)continue;
                            var a=model.Latest.Value.Shift.Value;var b=a.Timing.Value;
                            if(b.Prior!=3*n+pos-3||model.Timed!=b.Prior+1)
                                throw new Exception("Missed or repeated timing evidence");
                            all.Note(a);
                            if(pos==2){
                                endings.Note(a);
                                if(n==64)first.Note(a);
                            }
                            saved+=a.Error-b.Error;
                        }
                    }
                    if(saved>1e-10)wins++;
                }
                all.Report(mode,wins);endings.Report(mode+" endings",-1);first.Report(mode+" first ending",-1);
                bool ok=all.Count==9216&&endings.Count==3072&&first.Count==64;
                if(mode=="clean"||mode=="extra"||mode=="faster"||mode=="jitter")
                    ok&=all.Adapted<all.Base&&endings.Adapted<endings.Base&&wins>48;
                if(mode=="equal")ok&=wins==0&&all.Weight==0&&Math.Abs(all.Adapted-all.Base)<1e-9;
                if(mode=="switch")ok&=first.Adapted>first.Base&&endings.Adapted<endings.Base;
                if(mode=="new")ok&=all.Adapted<all.Base;
                if(mode=="shuffle"||mode=="independent")ok&=Math.Abs(all.Adapted-all.Base)<.01*all.Count;
                Check(ok,"Başlangıç aralıkları · "+mode+" · 64 kesintisiz dizide tüm tahminler ve grup sonları ayrı ölçüldü");
            }
        }
    }
}
