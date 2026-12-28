using System;
using System.Diagnostics;
using System.Globalization;

namespace Tunek
{
    // Isolate source attribution from microphone and timing errors. All
    // windows are assumed to have passed the earlier synchrony checks.
    internal static class SpeakerStudy
    {
        [STAThread] public static int Main(string[] args){
            try{
                Process.GetCurrentProcess().PriorityClass=ProcessPriorityClass.BelowNormal;
                int count=Int32.Parse(args[0],CultureInfo.InvariantCulture),seed=Int32.Parse(args[1],CultureInfo.InvariantCulture),
                    axes=Int32.Parse(args[2],CultureInfo.InvariantCulture);
                if(args.Length==5&&args[4]=="paths")Checks.StudySpeakerPaths(count,seed,axes);
                else if(args.Length==5&&args[4]=="factors")Checks.StudyVoiceFactors(count,seed,axes);
                else if(args.Length==5&&args[4]=="scores")Checks.StudySpeakerScores(count,seed,axes,Int32.Parse(args[3],CultureInfo.InvariantCulture));
                else Checks.StudySpeakerMixtures(count,seed,axes,args.Length>3?Int32.Parse(args[3],CultureInfo.InvariantCulture):6);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public static partial class Checks
    {
        // Classify a missed session by its last blocking stage. Event counts
        // below are separate: one session can contain several rejected clips.
        sealed class SpeakerLosses
        {
            internal int Restart,Spread,Fourth,Pending,Repeat,FinalPair,Verified;
            internal long Restarts,Deferrals,Repeats,HardSpread,Ambiguous,Floor;
            internal void Record(SpeakerFlow f,int encounters,int pairedAt,int opportunities,VoiceResult last){
                if(f.Started!=opportunities||f.Waiting!=0||Ended(f)!=opportunities)
                    throw new Exception("Kesit sayısı ile işlem sonuçları uyuşmuyor.");
                Restarts+=f[VoiceResult.Restarted];Deferrals+=f[VoiceResult.Deferred];
                Repeats+=f[VoiceResult.Repeat];HardSpread+=f[VoiceResult.Mismatch];
                Ambiguous+=f[VoiceResult.Inconclusive];Floor+=f[VoiceResult.VerifiedMismatch];
                if(encounters>=3)return;
                if(pairedAt==opportunities){FinalPair++;return;}
                switch(last){
                    case VoiceResult.Restarted:Restart++;break;
                    case VoiceResult.Mismatch:Spread++;break;
                    case VoiceResult.Inconclusive:Fourth++;break;
                    case VoiceResult.Deferred:Pending++;break;
                    case VoiceResult.Repeat:Repeat++;break;
                    case VoiceResult.VerifiedMismatch:Verified++;break;
                    default:throw new Exception("Açıklanamayan eksik ses dizisi · "+last);
                }
            }
            internal string Columns(int expected){
                if(Restart+Spread+Fourth+Pending+Repeat+FinalPair+Verified!=expected)
                    throw new Exception("Eksik oturumlar bir defa sayılmalı.");
                return String.Join(",",Restart,Spread,Fourth,Pending,Repeat,FinalPair,Verified,
                    Restarts,Deferrals,Repeats,HardSpread,Ambiguous,Floor);
            }
        }
        // Two known directions in a plane. Concentrating the same expected
        // noise power on fewer orthogonal axes stresses correlated errors.
        static SpeechPrint StudyVoice(Random random,double cosine,double noise,int axes,int frames=180){
            var v=new float[SpeechPrint.Size];
            v[0]=(float)cosine;v[1]=(float)Math.Sqrt(1-cosine*cosine);
            double scale=noise/Math.Sqrt(axes);
            for(int i=2;i<axes+2;i+=2){
                double r=scale*Math.Sqrt(-2*Math.Log(1-random.NextDouble()));
                double theta=2*Math.PI*random.NextDouble();
                v[i]=(float)(r*Math.Cos(theta));v[i+1]=(float)(r*Math.Sin(theta));
            }
            return SpeechPrint.From(v,frames);
        }
        static void StudyWindow(Bird b,Person p,SpeechPrint voice,int j,Random random){
            var speaker=b.Attention.Speaker;b.Time=80+35*j;
            var w=new SpeakerBinding.Window{Ticket=speaker.Flow.Open(b.Time),At=b.Time,Owner=p,Duration=3,End=b.Time,
                PeerVisible=true,Distinct=true,Measured=true,Synchrony=.94,Rhythm=random.Next(1,1<<24)};
            speaker.Receive(b,w,voice,true);
        }
        internal static void StudySpeakerMixtures(int count,int seed,int axes,int opportunities=6){
            if(count<1||count>4096)throw new ArgumentOutOfRangeException("count");
            if(axes<2||axes>SpeechPrint.Size-2||axes%2!=0)throw new ArgumentOutOfRangeException("axes");
            if(opportunities!=6&&opportunities!=12&&opportunities!=24)throw new ArgumentOutOfRangeException("opportunities");
            Console.WriteLine("sequence,cosine,noise,sessions,paired,mature,mixed,mixed_mature,initial_a,replaced,seed,axes,"+
                "miss_restart,miss_spread,miss_ambiguous,miss_pending,miss_repeat,miss_final_pair,miss_verified,"+
                "clips_restart,clips_deferred,clips_repeat,clips_spread,clips_ambiguous,clips_verified,opportunities");
            var reasons=new[]{VoiceResult.Restarted,VoiceResult.Mismatch,VoiceResult.Inconclusive,
                VoiceResult.Deferred,VoiceResult.Repeat,VoiceResult.VerifiedMismatch};
            foreach(double noise in new[]{.10,.28,.45,.60})
            foreach(string sequence in new[]{"AAAAAA","ABABAB","AABAAB","AAABBB"})
            foreach(double cosine in new[]{.0,.60,.72,.80,.90}){
                if(sequence=="AAAAAA"&&cosine!=0)continue;
                int paired=0,mature=0,mixed=0,mixedMature=0,initial=0,replaced=0;
                var losses=new SpeakerLosses();
                for(int trial=0;trial<count;trial++){
                    var random=new Random(seed+trial*3469);
                    var b=Fresh();var p=SpeakerOwner(b);var speaker=b.Attention.Speaker;
                    bool firstVerified=false;int pairedAt=0;
                    var counts=new long[reasons.Length];var last=VoiceResult.Provisional;
                    for(int j=0;j<opportunities;j++){
                        // A switch stays switched. The other source schedules
                        // repeat their pattern, always with new independent noise.
                        char who=sequence=="AAABBB"&&j>=3?'B':sequence[j%sequence.Length];
                        var voice=StudyVoice(random,who=='A'?1:cosine,noise,axes);
                        StudyWindow(b,p,voice,j,random);
                        for(int k=0;k<reasons.Length;k++){
                            long current=speaker.Flow[reasons[k]];
                            if(current>counts[k]){last=reasons[k];counts[k]=current;}
                        }
                        if(pairedAt==0&&p.Speaker.Encounters>=2)pairedAt=j+1;
                        if(j==2&&sequence=="AAABBB"&&p.Speaker.Encounters>=2){firstVerified=true;initial++;}
                    }
                    losses.Record(speaker.Flow,p.Speaker.Encounters,pairedAt,opportunities,last);
                    if(p.Speaker.Encounters<2)continue;
                    paired++;
                    if(p.Speaker.Encounters>=3)mature++;
                    // Project onto the known source plane. Nuisance variation
                    // is orthogonal, so nonzero coefficients reveal mixing.
                    double shareB=p.Speaker.Mean[1]/Math.Sqrt(1-cosine*cosine);
                    double shareA=p.Speaker.Mean[0]-cosine*shareB;
                    if(firstVerified&&shareA<=.05*(shareA+shareB))replaced++;
                    if(Math.Min(shareA,shareB)>.05*(shareA+shareB)){
                        mixed++;
                        if(p.Speaker.Encounters>=3)mixedMature++;
                    }
                }
                Console.WriteLine(String.Format(CultureInfo.InvariantCulture,"{0},{1:F2},{2:F2},{3},{4},{5},{6},{7},{8},{9},{10},{11}",
                    sequence,cosine,noise,count,paired,mature,mixed,mixedMature,initial,replaced,seed,axes)+","+losses.Columns(count-mature)+","+opportunities);
            }
        }
    }
}
