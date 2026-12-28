using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void At(Bird bird,double when){
            bird.Time=Math.Floor(when);bird.Fraction=when-bird.Time;
        }
        static void VisualTiming(string dir){
            CameraTimelineChecks();
            VisualReturnChecks();
            MotionForecastChecks(dir);
            const int kind=41;
            var cup=new[]{new RoomItem{Class=kind,X=.65,Y=.1}};
            var empty=new RoomItem[0];var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision;
            var first=TimeSpan.FromSeconds(7);var second=TimeSpan.FromSeconds(8.25);
            At(bird,100);CameraView(bird,cup,0,first);
            for(int i=1;i<=16;i++){At(bird,100+i*.0625);CameraView(bird,cup,0,first);}
            Check(memory.Encounters[kind]==0&&scene.VisualInterest(bird)==0,"Aynı donanım karesi farklı teslim zamanlarıyla yinelendiğinde nesne doğrulanmıyor");
            At(bird,102.75);CameraView(bird,cup,1.5,second);
            Check(memory.Encounters[kind]==1&&Near(memory.Last[kind],101.25)&&scene.VisualInterest(bird)>0,
                "İkinci bağımsız kare görüntüyü doğruluyor ve karşılaşma kesirli alım zamanıyla kaydediliyor");
            int seed=bird.Seed;
            At(bird,103);CameraView(bird,empty,2);CameraView(bird,empty,1.75);
            Check(scene.VisualInterest(bird)>0&&bird.Seed==seed,"Ters sırada ve aynı damgayla gelen boş görüntüler güncel fincanı silmiyor");
            At(bird,104.30);double interest=scene.VisualInterest(bird);
            bird.WaterBowl=2;Life.FillWater(bird);
            Check(interest==0&&memory.Trials[kind]==0,"Görsel iz alımdan üç saniye sonra sönüyor ve eski fincan sonraki su eklemeye bağlanmıyor");

            var delayed=Fresh();var lateScene=delayed.Attention.Language;At(delayed,150);CameraView(delayed,cup);
            At(delayed,151.5);delayed.WaterBowl=2;Life.FillWater(delayed);
            At(delayed,152.25);CameraView(delayed,cup,1);
            Check(delayed.Mind.Vision.Encounters[kind]==1&&delayed.Mind.Vision.Trials[kind]==0,
                "İkinci görüntü çözülmeden önce gelen su geriye dönük bir sonuç üretmiyor");
            At(delayed,153);CameraView(delayed,empty,2.5);CameraView(delayed,empty,-.25);
            Check(lateScene.VisualInterest(delayed)>0,"Süresi geçen veya ileri tarihli boş görüntü geçerli izi kapatmıyor");
            delayed.Action=Act.Uyuyor;delayed.Attention.Tick(delayed);delayed.Action=Act.Bakiniyor;
            At(delayed,153.25);CameraView(delayed,cup);delayed.WaterBowl=2;Life.FillWater(delayed);
            Check(lateScene.VisualInterest(delayed)==0&&delayed.Mind.Vision.Trials[kind]==0,
                "Uyku öncesindeki görüntü uyanışın ilk karesini doğrulamıyor");

            var stored=Fresh();At(stored,200);CameraView(stored,cup);
            At(stored,201.625);CameraView(stored,cup);
            var store=new Store(dir);store.Save(stored);var reloaded=Store.Read(store.FileName);
            Check(Near(reloaded.Mind.Vision.Last[kind],201.625)&&reloaded.Mind.Vision.Encounters.SequenceEqual(stored.Mind.Vision.Encounters)
                &&reloaded.Attention.Language.VisualInterest(reloaded)==0,"Kayıt yeniden açıldığında kesirli karşılaşma bellekte, canlı görüntü ise yeni kare bekliyor");

            var lexical=Fresh();var context=lexical.Attention.Language;At(lexical,300);
            var speech=context.Begin(lexical,"zaman");
            At(lexical,305);CameraView(lexical,cup);At(lexical,307.25);CameraView(lexical,cup,1.75);
            int cell=LanguageMemory.ObjectStart+kind;
            Check(Near(speech.Scene[cell],1-.40*5.5/6),"Gecikmeli görsel sonuç açık işitme bölümüne alım zamanının ağırlığıyla giriyor");
            context.Clear();At(lexical,320);var old=context.Begin(lexical,"önce");At(lexical,325.5);CameraView(lexical,cup);
            At(lexical,327);CameraView(lexical,cup,.5);
            Check(old.Scene[cell]==0,"Pencere dışındaki ikinci kare eski sözcüğe nesne bağlamı eklemiyor");
            context.Clear();At(lexical,330);CameraView(lexical,cup);At(lexical,331.5);old=context.Begin(lexical,"sonra");
            At(lexical,332.5);CameraView(lexical,cup,1.25);
            Check(Near(old.Scene[cell],1-.40*.25/6),"Sözden hemen önce alınan görüntü sonradan tanındığında yakın geçmişin ağırlığı korunuyor");

            var lost=Fresh();var gap=Fresh();var uninterrupted=Fresh();var decoy=Fresh();
            foreach(var subject in new[]{lost,gap,uninterrupted,decoy}){
                for(int trial=0;trial<20;trial++){
                    double t=500+trial*40;At(subject,t);CameraView(subject,cup);At(subject,t+1.25);CameraView(subject,cup);
                    if(trial<10){At(subject,t+2);subject.WaterBowl=2;Life.FillWater(subject);}
                    else if(subject==uninterrupted||subject==decoy){
                        for(int i=1;i<=8;i++){
                            At(subject,t+1.25+i*1.25);CameraView(subject,subject==decoy&&i==2?empty:cup);
                        }
                    }else if(subject==gap){
                        // A new sighting before expiry cannot repair the missing interval.
                        At(subject,t+6);CameraView(subject,cup);At(subject,t+7.25);CameraView(subject,cup);
                    }
                    At(subject,t+12);subject.Attention.Language.Tick(subject);CameraView(subject,empty);
                }
            }
            double full=uninterrupted.Mind.Vision.Consequences[kind*3+1],blind=lost.Mind.Vision.Consequences[kind*3+1];
            Console.WriteLine("    Fincan→su desteği · sürekli görüş {0:F3}, kamera kesintisi {1:F3}, uzun ara {2:F3}, nesne kaybı {3:F3}",
                full,blind,gap.Mind.Vision.Consequences[kind*3+1],decoy.Mind.Vision.Consequences[kind*3+1]);
            Check(full<blind*.30&&lost.Mind.Vision.Trials[kind]<uninterrupted.Mind.Vision.Trials[kind]&&
                gap.Mind.Vision.Consequences.SequenceEqual(lost.Mind.Vision.Consequences)&&decoy.Mind.Vision.Trials.SequenceEqual(lost.Mind.Vision.Trials),
                "Gözlenen sonuçsuz fırsatlar bağı zayıflatıyor, veri kesilmesi ve nesnenin kaybolması bağı koruyor");
            for(int i=0;i<8;i++){
                double t=1400+i*40;At(uninterrupted,t);CameraView(uninterrupted,cup);
                At(uninterrupted,t+1.25);CameraView(uninterrupted,cup);
                At(uninterrupted,t+2);uninterrupted.WaterBowl=2;Life.FillWater(uninterrupted);
            }
            double regained=uninterrupted.Mind.Vision.Consequences[kind*3+1];
            Check(regained>full*3,"Zayıflayan görsel bağ sonraki sekiz doğrulanmış su olayında yeniden güçleniyor · "+regained.ToString("F3"));
            SamplingVisualOutcomes(cup);
            DelayedVisualOutcomes();
        }
        static void DelayedVisualOutcomes(){
            int paths=0;
            var cup=new[]{new RoomItem{Class=41,X=.4,Y=.1}};
            foreach(double origin in new[]{100.0,3000000.0})
            foreach(double lag in new[]{0.0,.625,1.875,2.375})
            foreach(double since in new[]{7.75,8,8.125,8.5}){
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Vision;
                At(b,origin-1.25);CameraView(b,cup);
                At(b,origin+lag);CameraView(b,cup,lag);
                // Continue seeing the same cup. Only the processing delay
                // of the confirmation differs between these observations.
                for(int i=0;i<=5;i++){At(b,origin+2.5+i);CameraView(b,cup);}
                At(b,origin+since);scene.Mark(b,Surrounding.Water);
                At(b,origin+9);CameraView(b,cup);
                if(memory.Trials[41]!=1||memory.Consequences[41*3+1]!=(since<=8?1:0))
                    throw new Exception("Görüntü işleme süresi sonuç aralığını değiştirdi · "+lag+" / "+since);
                paths++;
            }
            foreach(double lag in new[]{.5,1.25,2.375})foreach(double fraction in new[]{-.125,0,.5,1})
            foreach(bool eventFirst in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Vision;
                const double origin=180;At(b,origin-1.5);CameraView(b,cup);
                bool before=fraction<1||eventFirst;
                if(before){At(b,origin+fraction*lag);scene.Mark(b,Surrounding.Water);}
                At(b,origin+lag);CameraView(b,cup,lag);
                if(!before)scene.Mark(b,Surrounding.Water);
                for(int i=0;i<8;i++){At(b,origin+3+i);CameraView(b,cup);}
                if(memory.Trials[41]!=(fraction<0?1:0)||memory.Consequences[41*3+1]!=0)
                    throw new Exception("Ölçüme denk gelen olay, sonuçsuz görüş sayıldı · "+lag+" / "+fraction+" / "+eventFirst);
                paths++;
            }
            Check(paths==56,"56 dizide sonuç aralığı görsel alımla başlıyor, görüntünün işlenmesi sırasında gerçekleşen olay bağı güçlendirmiyor ya da zayıflatmıyor");
            var other=new RoomItem{Class=42,X=-.4,Y=.1};
            foreach(double lag in new[]{.5,1.25,2.25})foreach(bool reverse in new[]{false,true})foreach(bool before in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Vision;
                var both=reverse?new[]{cup[0],other}:new[]{other,cup[0]};
                At(b,98);CameraView(b,new[]{other});At(b,99);CameraView(b,both);
                At(b,before?99.875:100.125);scene.Mark(b,Surrounding.Water);
                At(b,100+lag);CameraView(b,both,lag);
                At(b,102.5);CameraView(b,both);At(b,102.75);scene.Mark(b,Surrounding.Food);
                if(memory.Trials[42]!=1||memory.Consequences[42*3+1]!=1||
                    memory.Trials[41]!=(before?1:0)||memory.Consequences[41*3]!=(before?1:0))
                    throw new Exception("Geciken fincan aynı andaki açık nesnenin payını değiştirdi");
            }
            Check(true,"12 sahnede bir nesnenin geç işlenmesi, önceden görülen diğer nesnenin olayla bağını değiştirmiyor");
        }
        static void SamplingVisualOutcomes(RoomItem[] cup){
            var sparse=Fresh();var dense=Fresh();var empty=new RoomItem[0];
            foreach(var bird in new[]{sparse,dense})for(int episode=0;episode<16;episode++){
                double t=2000+40*episode;At(bird,t);CameraView(bird,cup);
                At(bird,t+1.25);CameraView(bird,cup);
                for(int i=1;i<=40;i++){
                    At(bird,t+1.25+i*.25);
                    if(i%5==0||bird==dense)CameraView(bird,cup);
                    if(episode%2==0&&i==11){bird.WaterBowl=2;Life.FillWater(bird);}
                }
                At(bird,t+12);CameraView(bird,empty);
            }
            var a=sparse.Mind.Vision;var b=dense.Mind.Vision;
            Check(a.Trials[41]>5&&a.Encounters.SequenceEqual(b.Encounters)&&a.Last.SequenceEqual(b.Last)&&
                a.Trials.SequenceEqual(b.Trials)&&a.Consequences.SequenceEqual(b.Consequences),
                "Aynı 16 fırsatta beş kat sık ara görüntü 480 kalıcı görsel değeri değiştirmiyor");
        }
    }
}
