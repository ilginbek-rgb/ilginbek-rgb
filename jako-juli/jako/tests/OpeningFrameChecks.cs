using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void OpeningFrameChecks(){
            var cup=Cutout(41,0,1);
            int valid=0,unavailable=0;
            foreach(bool visible in new[]{false,true})foreach(bool slow in new[]{false,true})
            foreach(double capture in new[]{-2.4,-1.8,-1,-.25,-.01,0,.01})
            foreach(double delay in new[]{0,.1,.7,1.25,2.499,2.5})
            foreach(string mode in new[]{"normal","reset","gap","frozen"}){
                const double t=1000.25;var b=Fresh();var s=b.Attention.Language;
                var objects=visible?new[]{cup}:new RoomItem[0];
                Action<double,double,int> frame=(at,lag,seq)=>{
                    At(b,t+at+lag);
                    var stamp=TimeSpan.FromSeconds(mode=="frozen"?1:seq+1);
                    for(int k=0;k<3;k++)CameraView(b,objects,lag,stamp);
                };
                if(capture+delay<=0)frame(capture,delay,0);
                At(b,t);var item=s.Begin(b,"t",false,true);
                var words=new List<HeardWord>{Symbol('x')};int sensors=item.Sensors;
                if(!slow)s.Recognized(b,item,words);
                if(mode=="reset")s.NewCameraSeries(b.ObservationTime);
                if(capture+delay>0)frame(capture,delay,0);
                int index=0;
                foreach(double at in new[]{.50,2.25,4,5.75}){
                    index++;if(mode=="gap"&&index==2)continue;
                    frame(at,Math.Min(2.4,delay),index);s.Tick(b);
                }
                At(b,t+10);if(slow)s.Recognized(b,item,words);
                s.Tick(b);s.Tick(b);
                bool observed=mode=="normal"&&capture<=0&&delay<2.5;
                var m=b.Mind.Language;var w=m.Entries.Single();
                if(item.Sensors!=sensors||w.Attributes.Mass!=0||w.Concepts.Mass!=0||w.Voice.Heard!=1||
                    !w.Receptive.Trials.SequenceEqual(new long[]{1,1,observed?1:0})||
                    m.ReceptivePool.Present[TrendCue]!=(observed&&visible?1:0)||!m.Valid(b.Time))
                    throw new Exception("Başlangıç karesi "+mode+" "+capture+" "+delay+" "+visible+" "+slow);
                if(observed)valid++;else unavailable++;
            }
            Check(valid==120&&unavailable==552,
                "120 geçerli açılış ölçüldü, kesinti, sonradan başlayan görüntü, eski seri ve tekrar kanıt olmadı");
            OpeningConflictChecks(cup);
            PairOpeningConflicts();
        }
        static void PairOpeningConflicts(){
            var pair=PairStimuli(2,1);
            var missing=PairStimuli(2,1);
            missing[0].Contour=null;
            var alternatives=new[]{
                pair.Reverse().ToArray(),
                new[]{pair[0]},
                new[]{pair[0],pair[1],Cutout(61,1,1)},
                missing,
                new[]{Cutout(64,2,2),Cutout(65,2,0)}
            };
            const double speechAt=1000;
            int kept=0,withdrawn=0;
            foreach(double first in new[]{-2.5,-7.75})
            foreach(double capture in new[]{-.25,0,.25})
            foreach(bool slowSpeech in new[]{false,true})
            for(int change=0;change<alternatives.Length;change++){
                var b=Fresh();
                var language=b.Attention.Language;
                for(double offset=first;offset<=-1.25;offset+=1.25){
                    At(b,speechAt+offset);
                    CameraView(b,pair);
                }
                At(b,speechAt);
                var episode=language.Begin(b,"ilk görüş");
                if(episode.Comparison==null)throw new Exception("Başlangıç çifti eksik");
                var words=new List<HeardWord>{Symbol('x')};
                if(!slowSpeech)language.Recognized(b,episode,words);
                At(b,speechAt+capture+1.25);
                CameraView(b,alternatives[change],1.25);
                // Seeing the original pair later cannot restore revoked evidence.
                At(b,speechAt+2.25);CameraView(b,pair);
                At(b,speechAt+3.5);CameraView(b,pair);
                At(b,speechAt+10);
                if(slowSpeech)language.Recognized(b,episode,words);
                language.Tick(b);
                var word=Learned(b,'x');
                bool expected=capture>0||change==0;
                var environment=b.Mind.Language.Pairs;
                bool stored=environment!=null&&environment.Clock==1&&environment.Transfer.Pairs.Count==1;
                if(stored!=expected||(word.PairLink!=null)!=expected||word.Voice.Heard!=1||
                    !b.Mind.Language.Valid(b.Time))
                    throw new Exception("Çiftte alım zamanı veya kimlik uyuşmuyor "+first+"/"+capture+"/"+change+"/"+slowSpeech);
                if(stored)kept++;else withdrawn++;
            }
            Check(kept==28&&withdrawn==32,
                "60 durumda geç gelen görüntü sözün anındaki çifti denetler, sonraki değişim eski kanıtı korur");
            var experienced=Fresh();PairSeries(experienced,25);
            var model=experienced.Mind.Language;
            var link=Learned(experienced,'a').PairLink;
            long previous=model.Pairs.Clock;
            int known=model.Pairs.Transfer.Pairs.Count;
            var unseen=new[]{Cutout(67,1,1,72),Cutout(72,1,2,90)};
            double start=experienced.ObservationTime+35;
            PresentField(experienced,unseen,start);
            At(experienced,start+2);
            var learner=experienced.Attention.Language;
            var hearing=learner.Begin(experienced,"yeni çift");
            learner.Recognized(experienced,hearing,new List<HeardWord>{Symbol('a')});
            if(hearing.PairExpectation==null||hearing.PairExpectation.Read(0)<=.5||hearing.Comparison==null)
                throw new Exception("Önceden öğrenilmiş renk beklentisi eksik");
            double utterance=hearing.At;
            At(experienced,utterance+.75);CameraView(experienced,new RoomItem[0],1);
            At(experienced,utterance+9);learner.Tick(experienced);
            Check(link.Transfer==null&&model.Pairs.Clock==previous&&model.Pairs.Transfer.Pairs.Count==known,
                "Örtülü bir ilk çift önceden öğrenilmiş sözün aktarım hanesine isabet veya hata yazmaz");
            FieldTrial(experienced,unseen,"a");
            Check(model.Pairs.Clock==previous+1&&link.Transfer!=null&&link.Transfer.Trials[1]==1&&link.Transfer.Correct[1]==1,
                "Aynı sınıflar açıkça görülünce ilk doğrulanabilir aktarım bir kez sayılır");
        }
        static void OpeningConflictChecks(RoomItem original){
            var cup=new[]{original};var empty=new RoomItem[0];
            var changed=new[]{Cutout(41,1,0)};var crowded=new[]{original,Cutout(42,2,0)};
            int withdrawn=0,kept=0;
            foreach(var latest in new[]{empty,cup,changed,crowded})
            foreach(double capture in new[]{-.25,0,.25})
            foreach(double delay in new[]{0,.125,.5,1.5,2.375})foreach(bool slow in new[]{false,true}){
                const double t=3020.5;var b=Fresh();var s=b.Attention.Language;
                Action<double,double,RoomItem[]> frame=(at,lag,items)=>{
                    At(b,t+at+lag);CameraView(b,items,lag);CameraView(b,items,lag);
                };
                frame(-2.65,0,cup);frame(-1.4,0,cup);
                if(capture+delay<=0)frame(capture,delay,latest);
                At(b,t);var item=s.Begin(b,"t",false,true);
                var tokens=new List<HeardWord>{Symbol('x')};
                if(!slow)s.Recognized(b,item,tokens);
                if(capture+delay>0)frame(capture,delay,latest);
                foreach(double at in new[]{.85,2.25,4.35,5.75}){frame(at,delay,empty);s.Tick(b);}
                At(b,t+10);if(slow)s.Recognized(b,item,tokens);s.Tick(b);
                bool stable=capture>0||latest==cup;
                var m=b.Mind.Language;var w=m.Entries.Single();
                if(w.Scenes[TrendCue]<=0||w.Receptive.Trials[2]!=1||
                    m.ReceptivePool.Present[TrendCue]!=(capture<=0&&latest==empty?0:1)||
                    w.Attributes.Mass!=(stable?1:0)||w.Concepts.Mass!=(stable?1:0)||
                    b.Mind.Vision.Encounters[41]!=1||w.Voice.Heard!=1||!m.Valid(b.Time))
                    throw new Exception("Çelişkili açılış görüntüsü "+capture+" "+delay);
                if(stable)kept++;else withdrawn++;
            }
            Check(kept==60&&withdrawn==60,
                "Sonraki kare eski kanıtı silmiyor, söz öncesindeki boş, değişmiş veya karışık sahne eski örneği doğrulamıyor");
        }
    }
}
