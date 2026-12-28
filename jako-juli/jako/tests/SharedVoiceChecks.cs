using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Rotate a noisy sample inside its noise space. The alternate source
        // has no private marker dimension, and the two excerpts never share
        // random noise. Neither source is a real speaker.
        static SpeechPrint ReviewDirection(Random r,int axes,double noise,double direction,int axis){
            var sample=StudyVoice(r,1,noise,axes);if(direction==1)return sample;
            var v=sample.Cells;double x=v[0],y=v[axis],s=Math.Sqrt(1-direction*direction);
            v[0]=(float)(x*direction-y*s);v[axis]=(float)(x*s+y*direction);
            return SpeechPrint.From(v,180);
        }
        // Frozen reference for paired comparisons on exactly the same cues.
        static bool FormerReview(SpeakerTrace t,SpeechPrint a,SpeechPrint b){
            double x=FaceModel.Similarity(t.Mean,a.Cells),y=FaceModel.Similarity(t.Mean,b.Cells);
            double z=FaceModel.Similarity(a.Cells,b.Cells),weaker=Math.Min(x,y);
            return z>=.65&&weaker>=Math.Max(.68,t.Coherence-.08)&&Math.Max(z,Math.Max(x,y))-weaker<=.08;
        }
        static void SharedVoiceChecks(){
            int passedPairs=0;
            foreach(double delay in new[]{0,2.75})foreach(double z in new[]{.93,.94}){
                var b=Fresh();var p=SpeakerOwner(b);var t=p.Speaker;var s=b.Attention.Speaker;
                foreach(int at in new[]{45,80,115})t.Learn(SpeechAxis(0),at,1);
                t.Recalls=t.Checks=1;t.Error=.8;
                var prior=t.ProtectedMean;var mean=t.Mean.ToArray();var action=b.Action;int seed=b.Seed;
                var cue=VoiceAtCosine(z,2);
                double initial=t.Evidence(cue,500,1);
                CheckVoiceReview(b,p,220,11,cue,VoiceAtCosine(z,2),delay);
                if(t.Checks!=1||t.Error!=.8||s.Flow.Ambiguous!=1||t.Evidence(cue,500,1)!=initial)
                    throw new Exception("Ortak sapma konuşmacı güvenini değiştirdi");
                CheckVoiceReview(b,p,265,12,cue,VoiceAtCosine(z,3),delay);
                if(t.Checks==2&&Near(t.Error,.4)&&t.Evidence(cue,500,1)>initial&&s.Flow.Compatible==1&&
                    t.Encounters==3&&t.ProtectedMean==prior&&t.Mean.SequenceEqual(mean)&&
                    t.Recalls==3&&b.Seed==seed&&b.Action==action)passedPairs++;
            }
            Check(passedPairs==4,"Aynı yönde sapan iki ses güven kazandırmıyor, bağımsız doğrulama önceki hatayı azaltabiliyor");
            ReviewNoiseStudy(105701);ReviewNoiseStudy(780743);
        }
        static void ReviewNoiseStudy(int seed){
            var r=new Random(seed);int[] n=new int[5],old=new int[5],kept=new int[5];int unsafeChange=0;
            foreach(int axes in new[]{2,8,32,96})foreach(int size in new[]{3,8,20})
            foreach(double noise in new[]{.03,.12,.22,.31,.44})for(int run=0;run<3;run++){
                var t=new SpeakerTrace();
                for(int i=0;i<size;i++)t.Learn(StudyVoice(r,1,noise,axes),40*i+10,1);
                var original=t.ProtectedMean;var mean=t.Mean.ToArray();int encounters=t.Encounters;
                for(int j=0;j<28;j++){
                    int axis=2+r.Next(axes);
                    // A/A, A/B, B/B at two distances, and a very close B/B.
                    for(int k=0;k<5;k++){
                        double d=k==0?1:k==3?.91:k==4?.98:.94;
                        var a=ReviewDirection(r,axes,noise,k==1?1:d,axis);
                        var b=ReviewDirection(r,axes,noise,d,axis);
                        t.Recalls=1;t.Checks=0;t.Error=0;
                        if(t.Evidence(a,1200,1)<.12)continue;
                        bool expected=FormerReview(t,a,b);n[k]++;if(expected)old[k]++;
                        var result=t.Review(a.Cells,b,0);
                        if(result==VoiceComparison.Compatible)kept[k]++;
                        if(result==VoiceComparison.Compatible&&!expected||
                            expected&&result==VoiceComparison.Conflicting||
                            result==VoiceComparison.Ambiguous&&(t.Checks!=0||t.Error!=0))unsafeChange++;
                    }
                }
                if(!mean.SequenceEqual(t.Mean)||t.Encounters!=encounters||t.ProtectedMean!=original)unsafeChange++;
            }
            Console.WriteLine("    Kaynak · {0} · n {1} · önce {2} · sonra {3} · yan etki {4}",seed,
                string.Join(" ",n),string.Join(" ",old),string.Join(" ",kept),unsafeChange);
            // Preserve almost all genuine comparisons. An extremely similar
            // rival and a mixed pair are measured separately, not counted as
            // recovered just because the easier shifted cluster was rejected.
            Check(unsafeChange==0&&old[0]>4500&&kept[0]>=old[0]*.995&&old[2]>3000&&kept[2]<old[2]*.70&&
                kept[3]<old[3]&&Enumerable.Range(0,5).All(k=>kept[k]<=old[k]),
                "Değişken iki kaynakta ortak sapma ayıklanıyor, bağımsız doğrulama ve şablon korunuyor · "+seed);
        }
    }
}
