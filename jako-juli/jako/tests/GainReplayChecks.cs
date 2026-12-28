using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] GainLevels(int slots,int key){
            var random=new Random(key);
            return Enumerable.Range(0,slots+1).Select(i=>.1+.8*random.NextDouble()).ToArray();
        }
        static short[] GainCopy(double[] levels,int ms,double gain,double depth,double frequency,double phase){
            return GainCopy(EdgeEnvelope(levels),ms,gain,depth,frequency,phase);
        }
        static short[] GainCopy(short[] input,int ms,double gain,double depth,double frequency,double phase){
            var output=new short[input.Length];
            int offset=ms*Acoustics.Rate/1000;
            for(int j=offset;j<input.Length;j++){
                double modulation=1+depth*Math.Sin(2*Math.PI*frequency*j/Acoustics.Rate+phase);
                output[j]=(short)(gain*input[j-offset]*modulation);
            }
            return output;
        }
        static SpeakerBinding.Window GainWindow(Bird b,Person p,int end,double[] levels,short[] pcm,int ms){
            b.Time=end;b.Fraction=0;b.PersonSeen=true;b.VisiblePerson=p;
            var s=b.Attention.Speaker;double duration=(levels.Length-1)*.25;
            for(int i=0;i<levels.Length;i++){
                double t=end-duration+i*.25+ms/1000.0;
                if(t<=end)s.ViewAt(t,true,p,levels[i]*.25,.2);
            }
            return s.Capture(b,end,duration,false,pcm);
        }
        static void GainReplayChecks(){
            int cases=0,eligible=0,blocked=0;
            foreach(bool varied in new[]{false,true})foreach(int slots in new[]{8,12}){
                // Reproduce the original 16 order inversions and the four
                // additional cases with independent rates, phases and depths.
                int[] selected=varied?(slots==8?new[]{1016}:new[]{267,495,498}):
                    (slots==8?new[]{171,228,253,659,790,810,851}:new[]{8,293,429,524,526,709,809,825,832});
                var r=new Random((varied?1907077:7991173)+slots);
                for(int i=0;i<=selected.Last();i++){
                    int ms=r.Next(1,120);double gain=.4+.6*r.NextDouble();
                    r.Next(250,1100);r.Next(750,2900); // noise and clipping draws in the original study
                    double depth=varied?.3+.5*r.NextDouble():.65;
                    double frequency=varied?.35+1.4*r.NextDouble():1,phase=varied?2*Math.PI*r.NextDouble():0;
                    if(!selected.Contains(i))continue;
                    var levels=GainLevels(slots,(varied?1300631:750533)+37427*i);
                    var one=EdgeEnvelope(levels);var two=GainCopy(levels,ms,gain,depth,frequency,phase);
                    var a=VoiceReplay.Describe(one);var b=VoiceReplay.Describe(two);
                    int code=VoiceReplay.Cadence(a,0);
                    if(!Enumerable.Range(-12,25).All(lag=>VoiceReplay.ReversedPair(code,VoiceReplay.Cadence(b,lag)))||
                        VoiceReplay.DifferentChanges(VoiceReplay.Changes(a),b))
                        throw new Exception("Beklenen kazanç karşı örneği kayboldu "+i);
                    cases++;
                    Person p;var bird=TrainingVoice(out p);var s=bird.Attention.Speaker;
                    var axis=SpeechAxis(0);var action=bird.Action;int seed=bird.Seed;
                    var first=GainWindow(bird,p,220,levels,one,0);var detail=first.ReplayShape;
                    s.Receive(bird,first,axis,true);var mean=p.Speaker.ProtectedMean;
                    var replay=GainWindow(bird,p,281,levels,two,ms);
                    bool passed=replay!=null&&replay.Distinct;
                    if(passed)eligible++;
                    s.Receive(bird,replay,axis,true);s.Receive(bird,replay,axis,true);
                    if(passed&&s.Flow[VoiceResult.Repeat]==1)blocked++;
                    if(p.Speaker.Encounters!=4||p.Speaker.ProtectedMean!=mean||detail.Any(x=>x!=0)||
                        s.Flow.Waiting!=0||s.Flow.Started!=Ended(s.Flow)||seed!=bird.Seed||action!=bird.Action)
                        throw new Exception("Dalgalanan aynı ses ikinci kez öğrenildi "+i);
                    s.Clear();
                }
            }
            Check(cases==20&&eligible==5&&blocked==eligible,
                "Değişken kazançta 20 ters sıralamadan zamanlamayı geçen beş kopya da engelleniyor");
            IndependentGainChecks();
            NoisyGainChecks();
            RecentGainChecks();
        }
        static void NoisyGainChecks(){
            var r=new Random(4199401+8);int blocked=0;
            // Two delayed copies that passed the visual gate. Noise filled
            // valleys so a fixed threshold saw one or two missing edges.
            for(int i=0;i<=200;i++){
                int ms=r.Next(1,120);double gain=.4+.6*r.NextDouble(),depth=.27+.55*r.NextDouble();
                double frequency=.28+1.66*r.NextDouble(),phase=2*Math.PI*r.NextDouble();
                if(i!=5&&i!=200){
                    for(int j=0;j<2*Acoustics.Rate;j++)r.Next(-480,481);
                    continue;
                }
                var levels=GainLevels(8,5086631+36809*i);
                var copy=GainCopy(levels,ms,gain,depth,frequency,phase);
                for(int j=0;j<copy.Length;j++)copy[j]+=(short)r.Next(-480,481);
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var axis=SpeechAxis(0);
                s.Receive(b,GainWindow(b,p,220,levels,EdgeEnvelope(levels),0),axis,true);
                var second=GainWindow(b,p,281,levels,copy,ms);
                if(second==null||!second.Distinct)throw new Exception("Gürültülü ses zamanlama kapısına ulaşmadı");
                s.Receive(b,second,axis,true);
                if(p.Speaker.Encounters==4&&s.Flow[VoiceResult.Repeat]==1)blocked++;
                s.Clear();
            }
            Check(blocked==2,"Gürültü ve seviye değişimi birlikteyken zayıflayan geçiş iki kopyaya yeni oy vermiyor");
        }
        static void IndependentGainChecks(){
            int learned=0,cleared=0;
            foreach(var pair in new[]{new[]{8,249,28},new[]{8,269,139},new[]{12,171,2},new[]{12,52,13}}){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var axis=SpeechAxis(0);
                var x=GainLevels(pair[0],35780003+pair[1]*37427);
                var y=GainLevels(pair[0],94079325+pair[2]*17989);
                s.Receive(b,GainWindow(b,p,220,x,GainCopy(x,30,.82,.65,1,0),30),axis,true);
                var other=GainWindow(b,p,281,y,GainCopy(y,30,.82,.65,1,0),30);
                var old=other.Different.Single();
                s.Receive(b,other,axis,true);
                if(old.Changes!=0&&p.Speaker.Encounters==5&&s.Flow[VoiceResult.Repeat]==0)learned++;
                if(pair[0]==8){At(b,1121);s.Expire(b);}else s.Enabled=false;
                if(old.Changes==0&&old.Cadence==0&&old.Rhythm==0&&old.Shape==null)cleared++;
                s.Clear();
            }
            Check(learned==4,"Aynı dalgalanmayı taşıyan dört ayrı ses çifti birbirini engellemiyor");
            Check(cleared==4,"Hızlı değişim bilgisi süre dolunca veya izin kapanınca siliniyor");
        }
    }
}
