using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Only the left eight bands were learned before the cue. The new
        // right half contains a conflicting pattern. It may teach vision,
        // but it cannot supply its own independent comparison.
        static Bird PartialRecheck(bool sound,double offset,out Person p,out Motif voice){
            var b=WeakAssociation(sound,out p,out voice);
            var r=b.Attention.Recall;
            p.Engram.Pattern=VisibleBands(BandTest(1),255);
            At(b,140);SocialLearning.Hear(b,p,voice,140);
            At(b,180);r.Cue(b,180,offset+180,voice.Number);
            if(r.Activity!=null||r.Anticipation(180)!=0||r.Strength(180)!=0)
                throw new Exception("Zayıf ipucu kendi başına yüz beklentisi üretti");
            return b;
        }

        static void RecheckOverlapChecks(string dir){
            var original=BandTest(1);var different=BandTest(0);
            int early=0,late=0,ignored=0;
            foreach(bool sound in new[]{false,true})foreach(bool changed in new[]{false,true})
            foreach(double offset in new[]{0.0,10000})for(int common=0;common<=8;common++)
            foreach(double delay in new[]{.25,.75,1.299,1.3,1.301,1.5}){
                Person p;Motif voice;var b=PartialRecheck(sound,offset,out p,out voice);var r=b.Attention.Recall;
                var link=p.SoundLinks.Single();var track=new object();var before=p.Engram.Pattern;
                int seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;var identity=p.Vector.ToArray();
                var view=VisibleBands(original,65280|((1<<common)-1));
                Array.Copy(different,64,view,64,64);FaceModel.Normalize(view);
                At(b,181.55);r.See(b,p,p.Vector,view,offset+181.55,track,offset+180.05);
                bool direct=common>=6,later=!direct&&delay<=1.3;
                if(link.Probes!=(direct?31:30)||p.Engram.Encounters!=2||p.Engram.Pattern==before||
                    !r.Activity.Skip(64).SequenceEqual(view.Skip(64)))throw new Exception("İlk kısmi karşılaşma");
                var saved=p.Engram.ProtectedWeights;
                double at=181.55+delay;
                At(b,at);r.Fade(b);r.See(b,p,p.Vector,changed?different:original,offset+at,track,offset+180.05);
                // Later views have no right to correct or repeat the score.
                for(int j=1;j<=3;j++){
                    At(b,at+.1*j);r.See(b,p,p.Vector,original,offset+at+.1*j,track,offset+180.05);
                }
                double error=direct?11.0/12:!later?1:changed?1-3.0/84:11.0/12;
                if(link.ReviewMass!=(direct||later?31:30)||!Near(link.PredictionError,error)||
                    p.Engram.Tests!=0||p.Engram.Encounters!=2||p.Engram.ProtectedWeights!=saved||
                    r.Anticipation(b.ObservationTime)!=0||r.Surprise(b.ObservationTime)!=0||
                    !identity.SequenceEqual(p.Vector)||seed!=b.Seed||action!=b.Action||intent!=b.Mind.Intention)
                    throw new Exception("Kısmi sessiz sınama "+common+" "+delay+" "+changed+" "+sound);
                if(direct)early++;else if(later)late++;else ignored++;
            }
            Check(early==144&&late==192&&ignored==96,
                "432 zayıf ses bağında ilk 144, sonraki 192 görüntü sınandı, 96 geç görüntü puanlanmadı");
            RecheckTrackBreaks(original,different);
            RecheckIdentityPath(original,different);
            RecheckClockPath();
            RecheckPartialSave(dir,original,different);
        }

        static void RecheckClockPath(){
            int n=0,late=0,early=0,coverage=0,repeat=0;
            var partial=VisibleBands(BandTest(0),65280);var full=BandTest(1);
            foreach(bool weak in new[]{false,true})foreach(bool identity in new[]{false,true})
            foreach(double offset in new[]{0.0,50.5,500.05,10000,65536.0,88001.1,1073741817,2147483631})
            foreach(int side in new[]{-1,0,1}){
                Person p;Motif voice;
                var b=weak?PartialRecheck(false,offset,out p,out voice):OverlapWord(out p,offset);
                var r=b.Attention.Recall;var link=p.SoundLinks.Single();var id=new PeopleMemory();
                int prior=link.Probes;double start=weak?180:150,first=start+1.55;
                var track=new object();double delta=1.30+side*.000001;
                for(int j=0;j<=2;j++){
                    double t=first-(2-j)*.75;At(b,t);
                    if(identity)id.Frame(b,p.Vector,.75,partial,offset+t);
                    else if(j==2)r.See(b,p,p.Vector,partial,offset+t,track,offset+start+.05);
                }
                double next=first+delta,stamp=offset+next;
                if(identity&&id.During(p,stamp,2).Whole!=(side<=0))coverage++;
                At(b,next);r.Fade(b);
                if(identity)id.Frame(b,p.Vector,delta,full,stamp);
                else r.See(b,p,p.Vector,full,stamp,track,offset+start+.05);
                int added=link.Probes-prior;
                if(added==0&&side<=0)late++;
                if(added!=0&&side>0)early++;
                if(added>1||p.Engram.Tests!=(weak?0:added))repeat++;
                n++;
            }
            Console.WriteLine("    İz saati · {0} dizi, kayıp {1}, fazla {2}, kapsama {3}, yinelenen {4}",n,late,early,coverage,repeat);
            Check(n==96&&late+early+coverage+repeat==0,
                "Saat başlangıcı değişince aynı kişinin 1,3 saniye sınırındaki yüzü, ipucu ve sözcük aralığı birlikte korunuyor");
        }

        static void RecheckTrackBreaks(float[] original,float[] different){
            int n=0,accepted=0;
            var right=VisibleBands(different,65280);
            foreach(bool sound in new[]{false,true})foreach(double offset in new[]{0.0,10000})
            foreach(string mode in new[]{"same","track","series","ambiguous","previous","missing","untracked",
                "other","forgotten","erased","permission","speaker","repaired","otherCue","sleep","paused",
                "replay","reverse","noStamp","stale","firstLimit","bothLimit","sampleLate","deliveryLate",
                "partialOnly","repeatLimit","repeatedView","noCamera","badIdentity","holdExpired"}){
                Person p;Motif voice;var b=PartialRecheck(sound,offset,out p,out voice);var r=b.Attention.Recall;
                var link=p.SoundLinks.Single();var track=mode=="untracked"?null:new object();
                var rival=new Person{Vector=SpeechAxis(7).Cells};b.People.Add(rival);
                double first=mode=="previous"?179.99:180.05;
                double t=mode=="bothLimit"||mode=="sampleLate"||mode=="deliveryLate"?182.0:181.55;
                At(b,t);r.See(b,p,p.Vector,mode=="missing"?null:right,offset+t,track,offset+first);
                double now=t+.75,sample=now;
                At(b,t+.2);
                switch(mode){
                    case "track":track=new object();break;
                    case "series":b.Attention.Language.NewCameraSeries(b.ObservationTime);break;
                    case "ambiguous":r.AmbiguousView();break;
                    case "other":r.See(b,rival,rival.Vector,original,offset+t+.2,track,offset+first);break;
                    case "forgotten":p.SoundLinks.Remove(link);break;
                    case "erased":b.People.Remove(p);break;
                    case "permission":r.Enabled=false;r.Enabled=true;break;
                    case "speaker":b.Attention.Speaker.Enabled=true;break;
                    case "repaired":SocialLearning.Hear(b,p,voice,b.ObservationTime);break;
                    case "otherCue":r.Cue(b,t+.2,offset+t+.2,voice.Number+999);break;
                    case "sleep":b.Action=Act.Uyuyor;r.Fade(b);b.Action=Act.Bakiniyor;break;
                    case "paused":b.Paused=true;r.Fade(b);b.Paused=false;break;
                    case "replay":sample=t;break;
                    case "reverse":sample=t-.05;break;
                    case "noStamp":sample=double.NaN;break;
                    case "stale":first=179.95;break;
                    case "firstLimit":now=sample=t+1.3;break;
                    case "bothLimit":now=sample=183;break;
                    case "sampleLate":sample=183.001;break;
                    case "deliveryLate":now=183.001;break;
                    case "repeatLimit":case "repeatedView":case "holdExpired":
                        r.See(b,p,p.Vector,right,offset+t+.2,track,offset+first);
                        if(link.Probes!=30)throw new Exception("Yeni sağ yarı kendini doğruladı");
                        if(mode=="repeatLimit")sample=t+1.301;
                        if(mode=="holdExpired")now=t+1.301;
                        break;
                    case "noCamera":r.See(b,p,p.Vector,null,offset+t+.2,track,offset+first);break;
                    case "badIdentity":r.See(b,p,rival.Vector,original,offset+t+.2,track,offset+first);break;
                }
                At(b,now);r.Fade(b);
                r.See(b,p,p.Vector,mode=="partialOnly"?right:original,offset+sample,track,offset+first);
                bool valid=mode=="same"||mode=="firstLimit"||mode=="bothLimit"||mode=="repeatedView";
                if(link.Probes!=(valid?31:30)||!Near(link.PredictionError,valid?11.0/12:1)||p.Engram.Tests!=0)
                    throw new Exception("Kesintiden sonra sessiz puan "+mode+" "+offset+" "+link.Probes);
                if(valid)accepted++;n++;
            }
            Check(n==120&&accepted==16,"İki saat ve iz birlikte geçerliyken 16 puan, 104 kesintide yeni kanıt yok");
        }

        static void RecheckIdentityPath(float[] original,float[] different){
            int n=0;
            var right=VisibleBands(different,65280);
            foreach(bool sound in new[]{false,true})foreach(int hz in new[]{2,4,8})
            foreach(bool lost in new[]{false,true})foreach(bool changed in new[]{false,true}){
                Person p;Motif voice;var b=PartialRecheck(sound,5000,out p,out voice);var r=b.Attention.Recall;
                var link=p.SoundLinks.Single();var id=new PeopleMemory();
                for(int j=0;j<9;j++){
                    double t=180.1+(double)j/hz;At(b,t);
                    if(lost&&j==3)id.NoFace();
                    id.Frame(b,p.Vector,1.0/hz,j<=3?right:changed?different:original,5000+t);
                    r.Fade(b);
                }
                if(id.Current!=p||link.Probes!=(lost?30:31)||!Near(link.PredictionError,lost?1:changed?1-3.0/84:11.0/12)||
                    p.Engram.Encounters!=2||p.Engram.Tests!=0)throw new Exception("Gerçek iz zinciri "+hz+" "+lost);
                n++;
            }
            Check(n==24,"Üç farklı kare hızında aynı kişi izlenirken tek karşılaştırma, kaybolup döndüğünde sıfır");
        }

        static void RecheckPartialSave(string dir,float[] original,float[] different){
            Person p;Motif voice;var b=PartialRecheck(false,0,out p,out voice);
            var track=new object();At(b,181.55);
            b.Attention.Recall.See(b,p,p.Vector,VisibleBands(different,65280),181.55,track,180.05);
            var storage=new Store(System.IO.Path.Combine(dir,"kismi-sinama"));storage.Save(b);
            var copy=Store.Read(storage.FileName);var restored=copy.People.Single();restored.Unlock();
            copy.Attention.Recall.Enabled=true;At(copy,182.3);
            copy.Attention.Recall.See(copy,restored,restored.Vector,original,182.3,track,180.05);
            Check(restored.SoundLinks.Single().Probes==30&&restored.Engram.Encounters==2&&restored.Engram.Tests==0,
                "Kısmi görsel öğrenme kayıtlı, yarım kalmış karşılaştırma sonraki oturuma geçmiyor");
        }
    }
}
