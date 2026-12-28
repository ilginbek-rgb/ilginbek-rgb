using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum CueTiming {
            Timed, MissingEnd, MissingFirst, MissingThird, MissingFourth, Repeated, Backwards, Gap,
            BeforeDecode, AfterDecode, NewSession, LostPermission, Shared, VoiceProfile
        }

        // Run both routes through the speech queue, not a direct error update.
        // Each identity decision uses three frames on the acquisition clock.
        static bool CheckCueTime(double end,double delta,bool sound,bool deferred,bool changed,CueTiming timing){
            var b=Fresh();var p=SpeakerOwner(b);var recall=b.Attention.Recall;
            b.Attention.Speaker.Enabled=false;
            var language=b.Attention.Language;var word=Symbol('k');
            var code=ThreeIntervals(new[]{10,8,12},0);
            foreach(double t in new[]{100.0,140.0}){
                At(b,t);
                if(sound)language.Nonverbal(b,language.Begin(b,"deney"),code);
                else b.Mind.Language.Learn(b,new[]{word},new double[LanguageMemory.Dimensions],t,"deney",p);
            }
            b.VisiblePerson=null;b.PersonSeen=false;recall.Clear();At(b,150);
            var link=p.SoundLinks.Single();int visits=p.Engram.Encounters;
            var vector=(float[])p.Vector.Clone();
            if(timing==CueTiming.LostPermission)recall.Enabled=false;
            if(timing==CueTiming.VoiceProfile)b.Attention.Speaker.Enabled=true;
            var episode=language.Begin(b,"deney",shared:timing==CueTiming.Shared,
                soundEnd:timing==CueTiming.MissingEnd?double.NaN:end);
            if(timing==CueTiming.BeforeDecode)language.NewCameraSeries(b.ObservationTime);
            if(timing==CueTiming.NewSession){recall.Enabled=false;recall.Enabled=true;}
            if(timing==CueTiming.LostPermission)recall.Enabled=true;
            if(timing==CueTiming.VoiceProfile)b.Attention.Speaker.Enabled=false;
            At(b,150.1);
            if(sound)language.Nonverbal(b,episode,code);
            else language.Recognized(b,episode,new[]{word}.ToList());
            bool inhibited=timing==CueTiming.BeforeDecode||timing==CueTiming.NewSession||
                timing==CueTiming.LostPermission||timing==CueTiming.Shared||timing==CueTiming.VoiceProfile;
            if((recall.Anticipation(b.ObservationTime)>.1)==inhibited)
                throw new Exception("Beklenti başlangıcı "+timing);
            if(timing==CueTiming.AfterDecode)language.NewCameraSeries(b.ObservationTime);
            var identity=new PeopleMemory();var edges=BandTest(changed?0:1);
            int seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
            for(int k=0;k<6;k++){
                At(b,153.25+.25*k);
                double stamp=end+delta+.25*k;
                if(timing==CueTiming.MissingFirst&&k==0||timing==CueTiming.MissingThird&&k==2||
                    timing==CueTiming.MissingFourth&&k==3)stamp=double.NaN;
                if(timing==CueTiming.Repeated&&k==1)stamp=end+delta;
                if(timing==CueTiming.Backwards&&k==1)stamp=end+delta-.125;
                if(timing==CueTiming.Gap&&k>0)stamp+=1.5;
                identity.Frame(b,p.Vector,.25,deferred&&k==2?null:edges,stamp);
            }
            bool expected=timing==CueTiming.Timed&&delta>0;
            if(identity.Current!=p||p.Engram.Encounters!=visits+1||p.Engram.Tests!=(expected?1:0)||
                link.Probes!=p.Engram.Tests||!Near(link.PredictionError,p.Engram.Error)||
                !Near(link.PredictionError,expected&&changed?4.0/7:0)||!p.Vector.SequenceEqual(vector)||
                b.Seed!=seed||b.Action!=action||b.Mind.Intention!=intent||recall.Anticipation(b.ObservationTime)!=0)
                throw new Exception("Görsel sınama zamanı "+timing+" "+end+" "+delta+" "+sound+" "+deferred+" "+changed);
            return expected;
        }

        static void CueClockChecks(){
            int scored=0,neutral=0,interrupted=0;
            foreach(double end in new[]{150.0,10150.0})
            foreach(bool sound in new[]{false,true})
            foreach(bool deferred in new[]{false,true}){
                foreach(bool changed in new[]{false,true})
                foreach(double delta in new[]{-.5,-.25,0,.001,.25,.5}){
                    if(CheckCueTime(end,delta,sound,deferred,changed,CueTiming.Timed))scored++;
                    else neutral++;
                }
                foreach(CueTiming mode in Enum.GetValues(typeof(CueTiming))){
                    if(mode==CueTiming.Timed||mode==CueTiming.MissingFourth&&!deferred)continue;
                    if(!CheckCueTime(end,.25,sound,deferred,true,mode))interrupted++;
                }
            }
            Check(scored==48&&neutral==48,
                "Sözcük ve ses ipucunda üç kimlik oyundan ilki ses sonrasındaysa tek sınama yapılıyor");
            Check(interrupted==100,
                "100 belirsiz veya kesintili dizide yüz gözlemi korunuyor, tahmine puan yazılmıyor");
            Person person;var bird=WordExpectation(out person,10150);
            var recall=bird.Attention.Recall;var link=person.SoundLinks.Single();
            At(bird,151);recall.See(bird,person,person.Vector,BandTest(0),10149.75);
            bool untouched=link.Probes==0&&person.Engram.Tests==0&&person.Engram.Encounters==2;
            // The next view also meets the 30-second visual learning interval.
            At(bird,180);recall.Cue(bird,180,10180,link.Number);
            At(bird,181);recall.See(bird,person,person.Vector,BandTest(0),10180.25);
            Check(untouched&&link.Probes==1&&person.Engram.Tests==1&&person.Engram.Encounters==3,
                "Geç gelen eski görüntü bir sonraki bağımsız ses ve görüntü sınamasını engellemiyor");
        }
    }
}
