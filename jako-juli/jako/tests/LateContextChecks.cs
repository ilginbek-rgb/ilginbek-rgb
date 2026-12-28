using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void MoveContextClock(Bird b,double until,bool smallSteps){
            if(smallSteps)while(until-b.ObservationTime>.125)Life.Advance(b,.125);
            Life.Advance(b,until-b.ObservationTime);
        }
        static WordExperience BoundaryWord(double start,double capture,double delay,bool smallSteps,bool slow,bool gap){
            var b=Fresh();var s=b.Attention.Language;At(b,start);
            // Vary the acquisition timestamp while holding circadian phase fixed.
            b.DayOffset=(int)((12*3600-start%86400+86400)%86400);
            var empty=new RoomItem[0];var cup=new[]{new RoomItem{Class=41,X=.15}};
            CameraView(b,empty);var item=s.Begin(b,"t",false,true);
            var tokens=new List<HeardWord>{Symbol('x')};
            if(!slow)s.Recognized(b,item,tokens);
            if(!gap){MoveContextClock(b,start+2,smallSteps);CameraView(b,empty);}
            MoveContextClock(b,start+4,smallSteps);CameraView(b,cup);
            MoveContextClock(b,start+capture+delay,smallSteps);CameraView(b,cup,delay);
            MoveContextClock(b,start+10,smallSteps);
            if(slow)s.Recognized(b,item,tokens);
            s.Tick(b);s.Tick(b);
            var m=b.Mind.Language;var w=m.Lookup(tokens[0].Key);
            if(item.Field!=null||item.Example!=null||w.Voice.Heard!=1||m.Observations!=1||
                !Near(m.Background[TrendCue],w.Scenes[TrendCue])||!Near(m.CueExposure[TrendCue],w.Support[TrendCue])||
                !m.Valid(b.ObservationTime))throw new Exception("Geç görüntü eski sözcüğü veya görsel alanı değiştirdi");
            return w;
        }
        static void LateContextChecks(){
            int cases=0;
            foreach(bool gap in new[]{false,true})foreach(bool small in new[]{false,true})
            foreach(double start in new[]{1000.0,1000.125,1000.625,1000.99})
            foreach(double capture in new[]{5.99,6,6.01})
            foreach(double delay in new[]{0,.375,1.25,2.499,2.5}){
                var early=BoundaryWord(start,capture,delay,small,false,gap);
                var late=BoundaryWord(start,capture,delay,small,true,gap);
                double weight=capture<=6&&delay<2.5?1-.40*capture/6:0;
                foreach(var w in new[]{early,late}){
                    var link=w.Receptive.Links.FirstOrDefault(l=>l.Cue==TrendCue);
                    if(!Near(w.Scenes[TrendCue],weight)||!Near(w.Support[TrendCue],weight)||
                        !w.Receptive.Trials.SequenceEqual(new long[]{1,1,gap?0:1})||
                        (link==null?0:link.Hits)!=(!gap&&weight>0?1:0))
                        throw new Exception("Görsel bağlam sınırı "+start+" "+capture+" "+delay+" "+small+" "+gap);
                }
                cases++;
            }
            Check(cases==240,"240 eşlenik dizide altı saniye dahil, 2,5 saniye teslim hariç, kamera kesintisi yokluk sayılmıyor");
            int pairs=0;
            foreach(bool prior in new[]{false,true})foreach(bool repeated in new[]{false,true})
            foreach(int n in new[]{1,2,4,8})foreach(double capture in new[]{5.25,6,6.22,6.65}){
                var fast=OverlapMemory(prior,repeated,n,capture,false);
                var ordered=OverlapMemory(prior,repeated,n,capture,true);
                if(!Near(fast.Observations,ordered.Observations)||fast.Entries.Count!=ordered.Entries.Count||
                    !fast.Background.Zip(ordered.Background,Near).All(x=>x)||
                    !fast.CueExposure.Zip(ordered.CueExposure,Near).All(x=>x)||
                    !fast.ReceptivePool.Present.SequenceEqual(ordered.ReceptivePool.Present))
                    throw new Exception("Gecikmeli nesne arka planın sırasını değiştirdi");
                foreach(var w in fast.Entries){
                    var other=ordered.Lookup(w.Key);
                    if(!w.Support.Zip(other.Support,Near).All(x=>x)||!w.Scenes.Zip(other.Scenes,Near).All(x=>x)||
                        w.Voice.Heard!=other.Voice.Heard||!w.Receptive.Trials.SequenceEqual(other.Receptive.Trials))
                        throw new Exception("Rakip sözcüğün bağlamı fazladan aşındı");
                }
                pairs++;
            }
            Check(pairs==64,"64 örtüşen konuşmada kısmi ipucu, tekrar ve rakiplerin desteği sıralı öğrenmeyle aynı");
        }
        static LanguageMemory OverlapMemory(bool prior,bool repeated,int n,double capture,bool slow){
            var b=Fresh();var m=b.Mind.Language;var s=b.Attention.Language;var r=new Random(365993);
            var cup=new[]{new RoomItem{Class=41,X=.15}};
            for(int i=0;i<32;i++){
                var scene=new double[LanguageMemory.Dimensions];scene[TrendCue]=r.NextDouble();scene[1]=r.NextDouble();
                At(b,10+20*i);m.Learn(b,new[]{Symbol((char)('a'+r.Next(8)))},scene,b.ObservationTime,"p",null);
            }
            const double t=1000.25;
            if(prior){At(b,t-7);CameraView(b,cup);At(b,t-5.75);CameraView(b,cup);}
            At(b,t);CameraView(b,new RoomItem[0]);
            SpeechEpisode first=null;List<HeardWord> deferred=null;
            for(int i=0;i<n;i++){
                At(b,t+.60*i/n);var item=s.Begin(b,"t",false,true);
                var tokens=new List<HeardWord>{Symbol((char)('a'+i))};
                if(repeated)tokens.Add(Symbol('x'));
                if(slow&&i==0){first=item;deferred=tokens;}
                else s.Recognized(b,item,tokens);
            }
            At(b,t+2);CameraView(b,new RoomItem[0]);At(b,t+4);CameraView(b,cup);
            At(b,t+7);s.Tick(b);
            if(!slow&&m.Lookup(Symbol('a').Key).LastEvidence!=t)throw new Exception("Sözcük kamerayı bekledi");
            At(b,t+7.5);CameraView(b,cup,7.5-capture);CameraView(b,cup,7.5-capture);
            At(b,t+10);if(slow)s.Recognized(b,first,deferred);
            s.Tick(b);s.Tick(b);
            if(!m.Valid(b.Time))throw new Exception("Geç nesne düzeltmesinin bellek sınırı aşıldı");
            return m;
        }
    }
}
