using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        // Only synthetic detector outputs. Alternate the largest of two
        // stationary boxes without ever moving either centre.
        static Bird FaceStream(int hz,int display,int end,Func<double,int> count,
            bool registered=false,bool brush=false,bool hidden=false,bool replay=false){
            var b=Fresh();var person=new Person();b.People.Add(person);
            using(var camera=new CameraSense()){
                int previous=-1;
                for(int i=0;i<=display*end;i++){
                    double t=i/(double)display;SetAuditoryTime(b,1000+t);
                    int frame=i*hz/display;
                    double at=frame/(double)hz;
                    if(previous!=frame){
                        previous=frame;
                        int visible=count(at);
                        if((hidden||replay)&&frame==2*hz){
                            camera.NoteDelivery(CameraEpoch.AddSeconds(at-.06),
                                replay?CameraSample.Duplicate:CameraSample.Fresh,900+at-.06,2);
                        }
                        camera.NoteDelivery(CameraEpoch.AddSeconds(at),CameraSample.Fresh,900+at,visible);
                        b.PersonSeen=visible>0;
                        b.VisiblePerson=registered&&visible==1?person:null;
                        b.FaceX=visible>1?(frame%2==0?-.52:.52):visible==1?-.5+.08*at:0;
                        b.FaceArea=visible==0?0:.06;
                    }
                    if(brush){
                        bool moving=t>=1&&t<=1.5;
                        b.Attention.Touch.Sample(new Point(20*t,0),100,moving?0:1,
                            moving?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    }
                    if(t>=2)b.Stress=.32;
                    b.Attention.ObserveSenses(b,true,false,false,true,camera.Observation);
                }
            }
            return b;
        }
        internal static void FaceContinuityChecks(){
            int face=ContactLearning.Face,head=(int)ContactSite.Head-1;
            int falseEpisodes=0,wrongSpeed=0,missedSingle=0,joined=0;
            foreach(int hz in new[]{2,4,8,10})foreach(int display in new[]{20,40,80}){
                var group=FaceStream(hz,display,6,t=>2);
                var single=FaceStream(hz,display,6,t=>1);
                var partial=FaceStream(hz,display,5,t=>t>=2&&t<2.5?2:1);
                falseEpisodes+=group.Mind.Senses.Contact.Episodes[face];
                if(MotionFraction(group.Mind.Senses.Contact)>.99)wrongSpeed++;
                joined+=partial.Mind.Senses.Contact.Episodes[face];
                if(single.Mind.Senses.Contact.Episodes[face]!=1||
                    !Near(MotionFraction(single.Mind.Senses.Contact),.06))missedSingle++;
            }
            Console.WriteLine("    Birden çok yüz · yanlış deneyim {0}/12 · yüksek hız {1}/12 · birleşen parçalar {2}/12 · kaçan tek yüz {3}/12",
                falseEpisodes,wrongSpeed,joined,missedSingle);
            Check(falseEpisodes==0&&wrongSpeed==0&&joined==0&&missedSingle==0,
                "En büyük yüz değişince sabit iki kişi tek bir hızlı yüze veya kesintisiz deneyime dönüşmüyor");
            int split=0,kept=0,occluded=0,restored=0;
            foreach(int hz in new[]{4,8,10})foreach(int display in new[]{20,40,80})
            foreach(bool known in new[]{false,true}){
                var between=FaceStream(hz,display,5,t=>1,known,hidden:true);
                var duplicate=FaceStream(hz,display,5,t=>1,known,replay:true);
                if(between.Mind.Senses.Contact.Episodes[face]==0)split++;
                if(duplicate.Mind.Senses.Contact.Episodes[face]==1&&
                    Near(MotionFraction(duplicate.Mind.Senses.Contact),.06))kept++;
                foreach(int people in new[]{0,2}){
                    var back=FaceStream(hz,display,10,t=>t>=5&&t<5.25?people:1,known);
                    if(back.Mind.Senses.Contact.Episodes[face]==1&&back.People[0].Contact.Episodes[face]==(known?1:0))
                        occluded++;
                    var clear=FaceStream(hz,display,8,t=>t<3?people:1,known);
                    if(clear.Mind.Senses.Contact.Episodes[face]==1&&Near(MotionFraction(clear.Mind.Senses.Contact),.06)&&
                        clear.People[0].Contact.Episodes[face]==(known?1:0))restored++;
                }
            }
            Check(split==18&&kept==18,"İki çizim arasındaki 18 gerçek kesinti izi ayırıyor, yinelenen 18 tampon ayırmıyor");
            Check(occluded==36&&restored==36,"Kısa örtülme tamamlanmış deneyimi yenilemiyor, sonra tek başına görünen yüz öğrenilebiliyor");
            var touch=FaceStream(4,40,6,t=>2,true,true);
            var incoming=FaceStream(4,40,6,t=>t<1.25?1:2,false,true);
            var third=FaceStream(4,40,6,t=>t<2?2:3,false,true);
            Check(touch.Mind.Senses.Contact.Episodes[head]==1&&touch.People[0].Contact.Episodes.Sum()==0&&
                incoming.Mind.Senses.Contact.Episodes.Sum()==0&&third.Mind.Senses.Contact.Episodes.Sum()==0&&
                touch.Action==Act.Bakiniyor&&touch.Seed==77&&touch.VocalMotif==0,
                "Birden çok kişiyle bağımsız temas hissediliyor, yeni gelenin etkisi dokunuşa veya kişiye yazılmıyor");
            using(var camera=new CameraSense()){
                var b=Fresh();var person=SpeakerOwner(b);
                for(int i=0;i<3;i++)camera.Identity.Frame(b,person.Vector,.75);
                camera.NoteDelivery(CameraEpoch,CameraSample.Fresh,2,1);
                bool initial=camera.ObservedPerson==person;
                camera.NoteDelivery(CameraEpoch.AddSeconds(.25),CameraSample.Fresh,2.25,2);
                bool group=camera.ObservedPerson==null;
                camera.NoteDelivery(CameraEpoch.AddSeconds(.5),CameraSample.Fresh,2.5,1);
                bool anonymous=camera.ObservedPerson==null;
                for(int i=0;i<3;i++)camera.Identity.Frame(b,person.Vector,.75);
                Check(initial&&group&&anonymous&&camera.ObservedPerson==person,
                    "İkinci yüz görülünce eski kimlik tek yüzlü sonraki kareye taşınmıyor, yeni eşleşme mümkün");
                camera.NoteDelivery(CameraEpoch.AddSeconds(.75),CameraSample.Fresh,2.75,1,false);
                Check(camera.ObservedPerson==null&&camera.Observation.Value.Count==1,
                    "Kimlik için yetersiz büyüklükteki yüz görünür kalıyor, önceki kişi ona atanmıyor");
            }
        }
    }
}
