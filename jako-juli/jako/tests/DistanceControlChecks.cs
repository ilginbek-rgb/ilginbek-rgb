using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Compare with literal leave-one-out calculations, independent of
        // how the predictor keeps the two nearest values on each side.
        static void DurationBounds(){
            var rows=new List<VoiceConfidence.Sample>();
            Action<double,double,bool> add=(x,d,high)=>{
                var entry=new TrialError();int n=0;double error=0;
                TrialError.Observe(entry,high?.82:.06,12,ref n,ref error);
                rows.Add(new VoiceConfidence.Sample{At=10+rows.Count,X=x,Outcome=entry,
                    Match=new CueMatch{Measured=true,Distance=d}});
            };
            Func<bool> supported=()=>{
                double estimate,mid;bool high,stable;
                return CueMatch.TryInterval(rows,null,0,0,out estimate,out high,out stable,out mid)&&stable;
            };
            int intervals=0,overlaps=0;
            double[] offsets={-.09,-.054,-.032,-.011,0,.011,.032,.054,.09};
            for(int serial=0;serial<6561;serial++){
                rows.Clear();add(-.145,.08,true);add(.145,.08,true);
                for(int i=0,k=serial;i<4;i++,k/=9)add(offsets[k%9],.08,false);
                bool enough=true;
                for(int omit=2;omit<6;omit++){
                    double left=1,right=1;
                    for(int i=2;i<6;i++)if(i!=omit){
                        if(rows[i].X<=0)left=Math.Min(left,-rows[i].X);
                        if(rows[i].X>=0)right=Math.Min(right,rows[i].X);
                    }
                    if(left+right>.075)enough=false;
                }
                if(supported()!=enough)throw new Exception("Süre aralığı "+serial);
                if(enough)intervals++;
            }
            double[] distances={.05,.07,.12,.16};
            for(int serial=0;serial<4096;serial++){
                rows.Clear();
                for(int i=0,k=serial;i<6;i++,k/=4)add(i<3?0:.14,distances[k%4],i>=3);
                bool enough=true;
                for(int omit=0;omit<6;omit++){
                    double lo0=1,lo1=1,hi0=0,hi1=0;
                    for(int i=0;i<6;i++)if(i!=omit){
                        double d=rows[i].Match.Distance;
                        if(i<3){lo0=Math.Min(lo0,d);hi0=Math.Max(hi0,d);}
                        else{lo1=Math.Min(lo1,d);hi1=Math.Max(hi1,d);}
                    }
                    if(hi0<lo1||hi1<lo0)enough=false;
                }
                if(supported()!=enough)throw new Exception("Akustik aralık "+serial);
                if(enough)overlaps++;
            }
            Check(intervals==1509,"6.561 süre dizisinde her tekil gözlemi çıkarma ile aralık hesabı uyuşuyor");
            Check(overlaps==2590,"4.096 uzaklık dizisinde iki hata düzeyinin bağımsız örtüşmesi doğrudan hesapla uyuşuyor");
        }
        enum DistanceSeries { Aligned,One,Two,Crossed,Jitter,Prior,PastOnly }
        static void DistanceControlChecks(){
            DurationBounds();
            LocalDistanceChecks();
            LengthSupportChecks();
            int held=0,active=0,expired=0;
            foreach(int middle in new[]{130,175,209,274})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{true,false})foreach(int repeats in new[]{1,9})
            foreach(DistanceSeries mode in Enum.GetValues(typeof(DistanceSeries))){
                var h=new MatchHistory();
                for(int i=0;i<48;i++){
                    int dx=(i%6)*6-15;
                    bool edge=Math.Abs(dx)>6;
                    bool cross=mode==DistanceSeries.One&&i==38||mode==DistanceSeries.Two&&(i==37||i==38)||
                        mode==DistanceSeries.Crossed&&i/6%2==0||mode==DistanceSeries.Prior&&(i==14||i==38)||
                        mode==DistanceSeries.PastOnly&&(i==13||i==14);
                    double jitter=mode==DistanceSeries.Jitter?.018*((i/6)%3-1):0;
                    var cue=h.Probe(middle+dx,((edge^reverse^cross)?.160:.065)+jitter);
                    var entry=new TrialError();
                    for(int j=0;j<repeats;j++)h.Review(cue,(edge^invert)?.82:.06,entry);
                }
                // A new combination, with the acoustic distance formerly
                // associated with the outer band and the duration in the middle.
                double d=reverse?.065:.160;
                var p=h.Probe(middle,d);double estimate=h.Memory.Estimate(p,h.Prior);
                if(!p.InInterval||h.Checks!=48||h.Memory.Count!=24||h.Memory.EarlierCount!=24)
                    throw new Exception("Süre denetimi girdi sayısı");
                if(mode==DistanceSeries.Two||mode==DistanceSeries.Crossed||mode==DistanceSeries.Prior){
                    if(p.UseInterval&&Math.Abs(estimate-(invert?.82:.06))<.10)active++;
                }else if(!p.UseInterval&&Near(estimate,h.Prior))held++;
                if(mode!=DistanceSeries.Prior)continue;
                double at=120+14*24+1800-1;
                h.Memory.Expire(at);
                var later=h.Memory.Predict(middle,at,1-d*d/2,h.Prior);
                if(!later.UseInterval&&Near(estimate,h.Memory.Estimate(p,h.Prior)))expired++;
            }
            Check(held==128,"Yakın ama ayrık sesler, tek kesişme ve yalnız eski kanıt süreye ek güven vermiyor");
            Check(active==96,"İki bağımsız kesişmede süre tahmini yeni uzunluğa taşınıyor, tekrarlar kanıtı artırmıyor");
            Check(expired==32,"Eski kesişme süresi dolunca tek güncel gözlem yetmiyor, önceki tahmin korunuyor");
            IndependentDurationFlow();
        }
        static void IndependentDurationFlow(){
            int verified=0,ambiguous=0;
            foreach(bool vary in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{true,false}){
                var b=Fresh();var p=SpeakerOwner(b);var t=p.Speaker;var s=b.Attention.Speaker;
                var centre=SpeechAxis(0);var other=SpeechAxis(1);
                foreach(int time in new[]{45,80,115})t.Learn(centre,time,1);
                var frozen=t.ProtectedMean;int seed=b.Seed;var purpose=b.Mind.Intention;var action=b.Action;
                for(int i=0;i<48;i++){
                    int at=415+22*i,d=i%6*6-15;
                    bool edge=Math.Abs(d)>6,far=edge^reverse^(vary&&i/6%2==0);
                    var cue=SpeechAxis(0,far?.172:.062,180+d);
                    s.Receive(b,ReplayCue(b,at,82311+2*i),cue,true);
                    VisibleAfterCue(b,p,BandTest(1),at);
                    var review=VariedUtterance(b,p,at+5,82312+2*i,false);
                    s.Receive(b,review,(edge^invert)?other:centre,true);
                    s.Receive(b,review,other,true);
                }
                var fresh=SpeechAxis(0,reverse?.062:.172,181);
                double baseline=t.Evidence(fresh,1500,b.Traits.Retention);
                VoiceConfidence.Sample sample;
                double adjusted=t.RecallEvidence(fresh,1500,b.Traits.Retention,out sample);
                s.Receive(b,ReplayCue(b,1500,85941),fresh,true);
                double anticipation=b.Attention.Recall.Anticipation(1500);
                if(t.Checks<36||t.Encounters!=3||frozen!=t.ProtectedMean||!t.Mean.SequenceEqual(centre.Cells)||
                    b.Seed!=seed||b.Action!=action||b.Mind.Intention!=purpose||!Near(adjusted,anticipation)||
                    !sample.InInterval||sample.Match.Supported||s.Flow.Waiting!=0)
                    throw new Exception("Süre sınamasında bağımsızlık");
                if(vary&&sample.UseInterval&&(adjusted-baseline)*(invert?-1:1)>.05)verified++;
                if(!vary&&!sample.UseInterval&&Near(adjusted,baseline))ambiguous++;
            }
            Check(ambiguous==4&&verified==4,
                "Sesten yüzü hatırlamada yalnız bağımsız süre kanıtı güveni değiştiriyor, kimlik ve kararlar korunuyor");
        }
    }
}
