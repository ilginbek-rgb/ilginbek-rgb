using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void MentionAt(Bird b,double at,int kind,string text){
            var s=b.Attention.Language;
            if(kind>0)PresentField(b,new[]{Cutout(kind,0,0),Cutout(50,1,1)},at-1.25);
            else At(b,at);
            var episode=s.Begin(b,"deney");
            s.Recognized(b,episode,text.Select(Symbol).ToList());s.Tick(b);
            At(b,at+.5);CameraView(b,new RoomItem[0]);
        }
        static double CommonHue(Bird b,char key){
            var shared=Learned(b,key).Concepts.Shared;
            var orange=Cutout(20,0,0);
            var code=b.Mind.Language.VisualCodes.Encode(20,orange.Attributes,orange,orange,false);
            int channel=Array.IndexOf(code,1.0,VisualMap.Hue,VisualMap.Shape-VisualMap.Hue);
            if(channel<0)throw new Exception("Karşılaştırma rengi kodlanmadı");
            return shared==null?0:shared[channel];
        }
        static Bird MixedMention(string second,double at,bool audio=false){
            var b=Fresh();
            MentionAt(b,100,20,audio?"y":"x");
            MentionAt(b,at,audio?0:21,second);
            MentionAt(b,130,22,"xz");
            At(b,140);b.Attention.Language.Tick(b);
            return b;
        }
        enum ContinuedView { Same,Simultaneous,Reversed,Lost,Removed,Expired,Reset }
        static Bird ContinuedMention(ContinuedView mode,bool partial=false){
            var b=Fresh();var s=b.Attention.Language;
            var items=new[]{Cutout(20,0,0),Cutout(50,1,1)};
            PresentField(b,items,98.75);
            var first=s.Begin(b,"deney");
            if(mode!=ContinuedView.Reversed)s.Recognized(b,first,"y".Select(Symbol).ToList());
            if(mode==ContinuedView.Reset)s.NewCameraSeries(100);
            if(mode!=ContinuedView.Simultaneous){
                At(b,100.5);
                CameraView(b,mode==ContinuedView.Lost?new RoomItem[0]:
                    mode==ContinuedView.Removed?items.Take(1).ToArray():items.Reverse().ToArray());
                if(mode==ContinuedView.Expired)for(int i=101;i<=109;i++){
                    At(b,i);CameraView(b,items);s.Tick(b);
                }
                else At(b,102);
            }
            var second=s.Begin(b,"deney");
            s.Recognized(b,second,partial?new List<HeardWord>{PartialMention(.32)}:"x".Select(Symbol).ToList());
            if(mode==ContinuedView.Reversed)s.Recognized(b,first,"y".Select(Symbol).ToList());
            At(b,112);s.Tick(b);CameraView(b,new RoomItem[0]);
            MentionAt(b,130,22,"xz");At(b,140);s.Tick(b);
            return b;
        }
        static void VisualMentionChecks(){
            InterruptedMentionChecks();
            MissingMentionChecks();
            foreach(string sequence in new[]{"xy","yx","xyxy"}){
                var b=MixedMention(sequence,105);
                Check(CommonHue(b,'x')==0&&Near(CommonHue(b,'z'),1)&&Learned(b,'x').Voice.Heard==2&&
                    Near(Learned(b,'x').Concepts.Mass,1.96)&&Near(b.Mind.Language.ContextFrequency.Mass,2.8816),
                    "Tekrarlanan sözcük önceki görüntüde ayırt ediliyor, yeni sözcük ayrı sınanıyor · "+sequence);
            }
            var before=MixedMention("xy",109.99);var boundary=MixedMention("xy",110);
            Check(Learned(before,'x').Voice.Heard==2&&Learned(boundary,'x').Voice.Heard==3&&
                CommonHue(before,'x')==0&&CommonHue(boundary,'x')==0&&Near(CommonHue(MixedMention("y",105),'x'),1),
                "Tekrar aralığının iki yanında da karşılaştırma görsel sahnedeki sözcüklere bağlı");
            var audio=MixedMention("x",115,true);
            Check(Near(CommonHue(audio,'x'),1)&&Learned(audio,'x').Voice.Heard==2&&
                Learned(audio,'x').Concepts.Mass==1&&Near(audio.Mind.Language.ContextFrequency.Mass,1.96),
                "Görüntüsüz bir söz önceki bağımsız görsel karşılaştırmayı iptal etmiyor");
            foreach(ContinuedView mode in Enum.GetValues(typeof(ContinuedView))){
                var b=ContinuedMention(mode);
                bool same=mode==ContinuedView.Same||mode==ContinuedView.Reversed||mode==ContinuedView.Simultaneous;
                Check(Near(CommonHue(b,'x'),same||mode==ContinuedView.Reset?0:1)&&
                    Near(CommonHue(b,'z'),mode==ContinuedView.Reset?0:1)&&
                    Learned(b,'x').Concepts.Mass==1&&Near(b.Mind.Language.ContextFrequency.Mass,1.96)&&
                    b.Mind.Language.Valid(b.ObservationTime),
                    "Süren görüntüde yeni söz gözlemi çoğaltmıyor ve görüntü sınırını aşmıyor · "+mode);
            }
        }
        static void InterruptedMentionChecks(){
            var pcm=TimingTone(1500,5*Acoustics.Rate);
            int cases=0,withheld=0;
            foreach(bool omitted in new[]{false,true})foreach(bool prefix in new[]{false,true})
            foreach(int shift in new[]{-1,0,1,2}){
                // First clear view ends at sample 3*rate. A preceding
                // row can occupy the uncertain sound across the boundary.
                var rows=new List<TurkishDecoder.Row>();
                rows.Add(new TurkishDecoder.Row{start=prefix?2.5:1.55,end=prefix?3.1:2.1,word="ön",conf=.95});
                rows.Add(new TurkishDecoder.Row{start=shift==2?(double?)null:3+shift*SampleTime,
                    end=3.45,word="ses",conf=omitted?.4:.9});
                rows.Add(new TurkishDecoder.Row{start=4.2,end=4.7,word="son",conf=.88});
                var words=new List<HeardWord>();
                TurkishDecoder.ExtractWords(rows.ToArray(),pcm,"t",words,null);
                if(words.Count!=rows.Count-(omitted?1:0))throw new Exception("Kesinti sesleri ayrılamadı");
                if(!omitted)words[1].Key=Symbol('x').Key;
                words.Last().Key=Symbol('y').Key;
                bool spans=!prefix&&(shift<0||shift==2);
                foreach(double age in new[]{100.0,315360000.0})foreach(bool queued in new[]{false,true})
                foreach(bool reversed in new[]{false,true}){
                    var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;
                    double start=age+.375*SampleTime;
                    var pair=new[]{Cutout(20,0,1),Cutout(50,1,0)};
                    PresentField(b,pair,start);At(b,start+2);
                    CameraView(b,pair.Concat(new[]{Cutout(61,1,1)}).ToArray());
                    PresentField(b,pair,start+3);At(b,start+4.5);
                    var item=scene.Begin(b,"t",clock:new WordClock(start+4.5,queued?640:0,queued?.46:.5,5));
                    var seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                    if(queued)At(b,start+12);
                    scene.Recognized(b,item,reversed?words.AsEnumerable().Reverse().ToList():words);
                    At(b,start+13);scene.Tick(b);
                    var x=omitted?null:MixedWord(b,'x');var y=MixedWord(b,'y');
                    var history=item.Field.History;
                    if((history.Comparison(start+14,x==null?-150:x.Voice.Number)==null)!=spans||
                        (history.Comparison(start+14,-130)==null)!=(spans&&omitted)||
                        (memory.Pairs.Gaps!=null)!=(spans&&omitted)||y.Concepts.Mass!=1||
                        y.PairLink.Cells.Sum(c=>c.Heard)!=1||memory.Pairs.Clock!=1||
                        x!=null&&(x.Voice.Heard!=1||x.Concepts.Mass!=0||x.PairLink.Cells.Sum(c=>c.Excluded)!=1))
                        throw new Exception("Kesintide doğrulama, belirsizlik ve yokluk karıştı · "+cases);
                    if(seed!=b.Seed||intent!=b.Mind.Intention||action!=b.Action||goal!=b.Target||b.VocalMotif!=0)
                        throw new Exception("Sözün görüş aralığı bir motor kararı değiştirdi");
                    CameraView(b,new RoomItem[0]);MentionAt(b,start+32,22,"xz");At(b,start+42);scene.Tick(b);
                    if(!Near(CommonHue(b,'x'),spans?0:1)||!Near(CommonHue(b,'z'),spans&&omitted?0:1)||
                        !memory.Valid(b.ObservationTime))throw new Exception("Yeni çiftte ortak renk kanıtı değişti · "+cases);
                    cases++;if(spans)withheld++;
                }
            }
            Check(cases==128&&withheld==32,"128 aralıkta kesintiye uzanan 32 ses yokluk sayılmıyor, komşu sözcüğe ait örnekler karşılaştırmayı engellemiyor");
            int clipped=0;
            foreach(int shift in new[]{-1,0,1})foreach(double age in new[]{100.125,2000000000.125})
            foreach(int queue in new[]{0,640,4480}){
                var words=new List<HeardWord>();
                TurkishDecoder.ExtractWords(new[]{new TurkishDecoder.Row{start=3.75+shift*SampleTime,
                    end=5.1,word="son",conf=.85}},pcm,"t",words,null);
                var token=words.Single();
                var clock=new WordClock(age,queue,.25,5);
                double finish=age-(1.5+queue*SampleTime);
                var views=new[]{new ViewInterval{From=finish-2,Until=finish-1},
                    new ViewInterval{From=finish-.5,Until=finish}};
                var unknown=Symbol('u');
                if(clock.DuringView(token,0,age,views)||clock.PossibleMention(token,age,views)!=(shift<0)||
                    clock.DuringView(unknown,0,age,views)||!clock.PossibleMention(unknown,age,views)||
                    clock.PossibleMention(unknown,age,views,finish)||clock.PossibleMention(unknown,age,new ViewInterval[0]))
                    throw new Exception("Kesik sözcüğün olası zaman aralığı kesin bir eşleşmeye veya yokluğa dönüştü");
                clipped++;
            }
            Check(clipped==18,"18 kesik kayıtta duyulabilen bölüm belirsizliği sınırlandırıyor ve kesin görsel kanıt üretmiyor");
        }
        static HeardWord PartialMention(double end,bool secondGap=false){
            var rows=new List<TurkishDecoder.Row>();
            rows.Add(double.IsNaN(end)?null:new TurkishDecoder.Row{start=.01,end=end,word="ara",conf=.4});
            rows.Add(new TurkishDecoder.Row{start=.4,end=.81,word="yan",conf=.96});
            if(secondGap)rows.Add(new TurkishDecoder.Row{start=.93,end=1.20,word="son",conf=.4});
            var words=new List<HeardWord>();
            TurkishDecoder.ExtractWords(rows.ToArray(),TimingTone(1500,Acoustics.Rate),"t",words,null);
            var token=words.Single();
            if(!token.IncompleteSequence||token.OmittedEnds.Length!=(secondGap?2:1))
                throw new Exception("Eksik çözücü satırı");
            token.Key=Symbol('y').Key;
            return token;
        }
        static void MissingMentionChecks(){
            double step=1.0/Acoustics.Rate;
            int cases=0;
            foreach(double now in new[]{100.125,2000000000.125}){
                var clock=new WordClock(now,0,0,1.5);
                var views=new[]{new ViewInterval{From=now-1.25,Until=now-1.125},
                    new ViewInterval{From=now-.625,Until=now-.5}};
                foreach(double edge in new[]{.25,.375,.875,1.0})for(int i=-1;i<=1;i++){
                    bool inside=edge==.25||edge==.875?i>=0:i<0;
                    if(clock.CouldCoverGap(new[]{edge+i*step},now,views)!=inside)
                        throw new Exception("Eksik sözün görüntü sınırı "+edge);
                    cases++;
                }
            }
            Check(cases==24,"Elenen satırların zamanı iki ayrı görüş aralığında başlangıç ve bitişin birer ses örneği iki yanında ayrılıyor");
            int continued=0;
            foreach(ContinuedView mode in Enum.GetValues(typeof(ContinuedView))){
                // A short repetition can still carry a new acoustic gap.
                // It cannot mask an earlier view after that view has ended.
                var b=ContinuedMention(mode,true);
                bool clear=mode==ContinuedView.Lost||mode==ContinuedView.Removed||mode==ContinuedView.Expired;
                if(!Near(CommonHue(b,'x'),clear?1:0)||!Near(CommonHue(b,'z'),clear?1:0)||
                    !Near(b.Mind.Language.ContextFrequency.Mass,1.96)||!b.Mind.Language.Valid(b.ObservationTime))
                    throw new Exception("Süren sahnede eksik çözümleme "+mode);
                continued++;
            }
            Check(continued==7,"Süren görüntüde sonradan duyulan eksik ses yalnız kendi sahnesinin karşılaştırmasını durduruyor");
            int histories=0;
            foreach(string cause in new[]{"before","at","inside","both","missing","noClock","clean","return"}){
                var b=Fresh();var s=b.Attention.Language;var m=b.Mind.Language;
                double end=cause=="missing"?double.NaN:cause=="at"?.25:.32;
                if(cause=="before"||cause=="both")end=.25-step;
                var word=PartialMention(end,cause=="both");
                var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                for(int i=0;i<24;i++){
                    int k=20+i%5,j=35+i%7,c=1+i%2,f=1+(i/2)%2;
                    double t=b.ObservationTime+35;
                    PresentField(b,new[]{Cutout(k,0,f),Cutout(j,c,0)},t);
                    var turn=s.Begin(b,"deney",clock:cause=="noClock"?(WordClock?)null:new WordClock(t+1.25,0,0,1.5));
                    bool clean=cause=="clean"||cause=="return"&&i>=6;
                    s.Recognized(b,turn,new[]{clean?TimedSymbol('y',.4,.81):word}.ToList());
                    At(b,t+9);s.Tick(b);CameraView(b,new RoomItem[0]);
                    FieldTrial(b,new[]{Cutout(k,0,0),Cutout(j,c,f)},"x");
                }
                int hue,form;double joint=Learned(b,'x').Concepts.JointTuning(out hue,out form);
                bool clear=cause=="before"||cause=="clean"||cause=="return";
                if((clear?joint<.35:joint!=0)||(CommonHue(b,'x')>0)!=clear||
                   !Near(Learned(b,'y').Concepts.Mass,(1-Math.Pow(.96,24))/.04)||
                   !m.Valid(b.ObservationTime)||seed!=b.Seed||action!=b.Action||goal!=b.Target||intent!=b.Mind.Intention)
                    throw new Exception("Görsel karşılaştırmada eksik söz "+cause+" / "+joint);
                histories++;
            }
            Check(histories==8,"192 nesne çiftinde eksik ses sahte renk ve biçim bağı kurmuyor, görülen özellikler ve sonraki eksiksiz gözlemler korunuyor");
        }
    }
}
