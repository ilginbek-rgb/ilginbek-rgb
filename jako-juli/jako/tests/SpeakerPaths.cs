using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        // These source labels are known only to the synthetic experiment.
        // 0 = no pair, 1 = A, 2 = B, 3 = both exceed 5% in the source plane.
        static double SourceShareB(SpeakerTrace trace,double cosine){
            if(trace.Encounters<2)return -1;
            double b=trace.Mean[1]/Math.Sqrt(1-cosine*cosine),a=trace.Mean[0]-cosine*b;
            if(!(a+b>0))throw new Exception("Geçersiz yapay kaynak düzlemi");
            return Life.Unit(b/(a+b));
        }
        sealed class VoicePathCounts {
            internal int Sessions,Pair,Mature,PureA,PureB,Mixed,FromPair,FromThird,FromLater,RecoveredA,RecoveredB;
            internal int AcceptA,AcceptB,Both,BOnPureA,WrongHigher,AfterCleanA,KeptA;
            internal int BySix,ByTwelve,ByEnd,UpdatesA,UpdatesB;
            internal double SumB,SumAProbe,SumBProbe,SumAxisA;
            internal void Observe(Bird bird,SpeakerTrace trace,int source,int origin,int firstMix,bool cleanAtSix,
                double shareB,int updatesA,int updatesB,
                SpeechPrint a,SpeechPrint b){
                Sessions++;
                if(source!=0)Pair++;
                if(trace.Encounters<3)return;
                Mature++;SumB+=shareB;SumAxisA+=trace.Mean[0];UpdatesA+=updatesA;UpdatesB+=updatesB;
                if(firstMix>0){
                    if(firstMix<=6)BySix++;else if(firstMix<=12)ByTwelve++;else ByEnd++;
                }
                if(source==1){PureA++;if(firstMix>0)RecoveredA++;}
                if(source==2){PureB++;if(firstMix>0)RecoveredB++;}
                if(source==3){
                    Mixed++;
                    if(origin==1)FromPair++;
                    else if(origin==2)FromThird++;
                    else if(origin==3)FromLater++;
                }
                if(cleanAtSix){AfterCleanA++;if(source==1)KeptA++;}
                // Held-out probes never go through Receive or VoiceCue.
                double x=trace.Evidence(a,bird.Time+1,bird.Traits.Retention);
                double y=trace.Evidence(b,bird.Time+1,bird.Traits.Retention);
                SumAProbe+=x;SumBProbe+=y;
                if(x>=.12)AcceptA++;
                if(y>=.12){
                    AcceptB++;
                    if(x>=.12)Both++;
                    if(source==1)BOnPureA++;
                    if(y>x)WrongHigher++;
                }
            }
            internal string Columns(){
                if(Pair>Sessions||Mature>Pair||PureA+PureB+Mixed!=Mature||FromPair+FromThird+FromLater!=Mixed||
                    Both>Math.Min(AcceptA,AcceptB)||BOnPureA>PureA||KeptA>AfterCleanA||
                    Mixed+RecoveredA+RecoveredB!=BySix+ByTwelve+ByEnd)
                    throw new Exception("Ses geçmişi toplamları tutarsız");
                return String.Join(",",Sessions,Pair,Mature,PureA,PureB,Mixed,FromPair,FromThird,FromLater,
                    RecoveredA,RecoveredB,AcceptA,AcceptB,Both,BOnPureA,WrongHigher,AfterCleanA,KeptA,
                    BySix,ByTwelve,ByEnd,UpdatesA,UpdatesB)+String.Format(CultureInfo.InvariantCulture,
                    ",{0:F7},{1:F7},{2:F7},{3:F7}",SumB,SumAProbe,SumBProbe,SumAxisA);
            }
        }
        static VoicePathCounts[] TraceSources(int count,int seed,int axes,string prefix,string suffix,double cosine,double noise){
            var rows=new[]{new VoicePathCounts(),new VoicePathCounts(),new VoicePathCounts()};
            for(int trial=0;trial<count;trial++){
                int key=seed+3469*trial;
                var inputs=new Random(key);var probes=new Random(key^0x39c5ab23);
                var bird=Fresh();var p=SpeakerOwner(bird);var trace=p.Speaker;
                int origin=0,firstMix=0,updatesA=0,updatesB=0;bool cleanAtSix=false;
                for(int j=0;j<24;j++){
                    // Replaying the prefix with the same seed holds the entire
                    // acquisition history fixed. Only the suffix source varies.
                    char who=j<6?prefix[j%prefix.Length]:suffix[(j-6)%suffix.Length];
                    int before=trace.Encounters;
                    StudyWindow(bird,p,StudyVoice(inputs,who=='A'?1:cosine,noise,axes),j,inputs);
                    if(before>=2&&trace.Encounters>before){if(who=='A')updatesA++;else updatesB++;}
                    double shareB=SourceShareB(trace,cosine);
                    int source=shareB<0?0:shareB<=.05?1:shareB>=.95?2:3;
                    if(source==3&&origin==0)origin=trace.Encounters==2?1:trace.Encounters==3?2:3;
                    if(source==3&&trace.Encounters>=3&&firstMix==0)firstMix=j+1;
                    if(j==5)cleanAtSix=source==1&&trace.Encounters>=3;
                    if(j!=5&&j!=11&&j!=23)continue;
                    rows[j==5?0:j==11?1:2].Observe(bird,trace,source,origin,firstMix,cleanAtSix,shareB,updatesA,updatesB,
                        StudyVoice(probes,1,noise,axes),StudyVoice(probes,cosine,noise,axes));
                }
                var flow=bird.Attention.Speaker.Flow;
                if(flow.Started!=24||Ended(flow)!=24||flow.Waiting!=0||trace.Recalls!=0||trace.Checks!=0)
                    throw new Exception("Ses dizisi veya bağımsız denetim sayısı bozuldu");
            }
            return rows;
        }
        static void SpeakerPathChecks(){
            const int seed=12533867;
            var clean=TraceSources(8,seed,16,"A","A",.9,.10);
            var switched=TraceSources(8,seed,16,"A","B",.9,.10);
            var alternating=TraceSources(8,seed,16,"AB","AB",.9,.45);
            var returnA=TraceSources(8,seed,16,"AB","A",.9,.45);
            Check(clean[0].Columns()==switched[0].Columns()&&alternating[0].Columns()==returnA[0].Columns(),
                "Aynı ilk altı yapay sesin tüm sayaçları sonraki 18 sesin kaynağından bağımsız");
            foreach(var path in new[]{clean,switched,alternating,returnA}){
                foreach(var row in path)row.Columns();
                if(path[0].Mature>path[1].Mature||path[1].Mature>path[2].Mature||
                    path[0].BySix!=path[2].BySix||path[1].ByTwelve!=path[2].ByTwelve)
                    throw new Exception("Sonraki karşılaşma ilk karışma zamanını değiştirdi");
            }
            Check(clean[2].Mature==8&&clean[2].PureA==8&&clean[2].AcceptA==8&&clean[2].UpdatesB==0&&
                clean[2].SumB==0&&clean[2].SumAProbe>clean[2].SumBProbe,
                "Ayrı ses sınamaları öğrenmeye katılmıyor, tek kaynağın ortalaması ve kanıt gücü ayrı izleniyor");
            // Check the measuring instrument without requiring future models
            // to make a particular number of source attribution mistakes.
            var mixture=new SpeakerTrace{Encounters=2,Mean=new float[SpeechPrint.Size]};
            mixture.Mean[0]=.95f;mixture.Mean[1]=(float)(.5*Math.Sqrt(1-.9*.9));
            FaceModel.Normalize(mixture.Mean);
            Check(Near(SourceShareB(mixture,.9),.5)&&alternating[2].FromPair<=alternating[2].Mixed&&
                returnA[2].UpdatesB==returnA[0].UpdatesB,
                "İki yakın kaynağın eşit karışımı doğru ölçülüyor, A’ya dönünce B güncellemesi eklenmiyor");
        }
        internal static void StudySpeakerPaths(int count,int seed,int axes){
            if(count<1||count>4096||axes<2||axes>126||axes%2!=0)throw new ArgumentOutOfRangeException();
            Console.WriteLine("prefix,suffix,cosine,noise,axes,seed,at,sessions,paired,mature,pure_a,pure_b,mixed,"+
                "from_pair,from_third,from_later,recovered_a,recovered_b,accept_a,accept_b,both,b_on_pure_a,b_higher,clean_a_at_6,kept_a,"+
                "first_1_6,first_7_12,first_13_24,updates_a,updates_b,sum_share_b,sum_probe_a,sum_probe_b,sum_axis_a");
            foreach(double cosine in new[]{.80,.90})
            foreach(double noise in new[]{.10,.28,.45,.60})
            foreach(string path in new[]{"A/A","A/AB","A/AAB","A/B","AB/AB","AB/A","AAB/AAB","AAB/A","AAABBB/B","AAABBB/A"}){
                var parts=path.Split('/');
                var counts=TraceSources(count,seed,axes,parts[0],parts[1],cosine,noise);
                for(int i=0;i<3;i++)Console.WriteLine(String.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2:F2},{3:F2},{4},{5},{6},",parts[0],parts[1],cosine,noise,axes,seed,6<<i)+counts[i].Columns());
            }
        }
    }
}
