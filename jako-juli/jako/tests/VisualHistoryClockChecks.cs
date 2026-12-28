using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Present the same pair of projected objects with independent
        // delivery delays. Extra captures cannot move the opening image.
        static void VisualPairAt(Bird b,RoomItem[] items,string label,double at,double delay,bool repeat=false){
            var client=b.Attention.Language;
            At(b,at-1.25+delay);CameraView(b,items,delay);
            At(b,at+delay);CameraView(b,items,delay);
            var shot=client.Begin(b,"deney");
            if(shot.Field==null||Math.Abs(shot.Field.Captured-at)>1e-6)throw new Exception("Beklenen kamera ölçümü alınamadı");
            client.Recognized(b,shot,label.Select(Symbol).ToList());
            if(repeat)for(int n=1;n<=10;n++){
                At(b,at+delay+n*.1);CameraView(b,items,delay);
            }
            At(b,at+delay+9);client.Tick(b);CameraView(b,new RoomItem[0]);
        }
        static Bird SplitVisualPairAt(double offset,double wait1,double wait2,double span,bool dense=false){
            var b=Fresh();
            var split=new[]{Cutout(20,0,1),Cutout(35,1,0)};
            var joint=new[]{Cutout(20,0,0),Cutout(35,1,1)};
            VisualPairAt(b,split,dense?"yzyz":"yz",offset,wait1,dense);
            VisualPairAt(b,joint,dense?"xzxz":"xz",offset+span,wait2,dense);
            return b;
        }

        static Bird TimedConjunction(double span,double a,double b,bool repeat=false){
            var bird=Fresh();
            for(int i=0;i<24;i++){
                int k=20+i%5,other=35+i%7,c=1+i%2,f=1+(i/2)%2;
                var split=new[]{Cutout(k,0,f),Cutout(other,c,0)};
                var joint=new[]{Cutout(k,0,0),Cutout(other,c,f)};
                if(i%2==0)Array.Reverse(split);
                if(i%3==0)Array.Reverse(joint);
                double at=bird.ObservationTime+50;
                VisualPairAt(bird,split,repeat?"yzyz":"yz",at,a,repeat);
                VisualPairAt(bird,joint,repeat?"xzxz":"xz",at+span,b,repeat);
            }
            return bird;
        }
        static int NewCarrierMatches(Bird bird){
            int count=0;
            var seed=bird.Seed;var intent=bird.Mind.Intention;var action=bird.Action;
            var word=Learned(bird,'x').Concepts;
            var mass=word.Mass;
            var order=new Random(846);
            for(int i=0;i<12;i++){
                int id=60+i%4;
                var field=new[]{Cutout(id,0,0,68+2*i),Cutout(65+i%3,0,1,80),Cutout(69+i%3,1,0,88)};
                PresentField(bird,field.OrderBy(x=>order.Next()).ToArray(),bird.ObservationTime+35);
                if(FieldProbe(bird,"x")==id)count++;
                At(bird,bird.ObservationTime+2);CameraView(bird,new RoomItem[0]);
            }
            if(seed!=bird.Seed||bird.Mind.Intention!=intent||bird.Action!=action||mass!=word.Mass||
                !bird.Mind.Language.Valid(bird.ObservationTime))throw new Exception("Yeni örnek belleği veya kararı değiştirdi");
            return count;
        }

        static void VisualHistoryClockChecks(){
            var history=new VisualHistory();
            var words=new ReceptiveWindow();
            var view=new object();
            Func<int,double,object,VisualField> sample=(kind,time,id)=>new VisualField(
                new System.Collections.Generic.Dictionary<int,double[]>{{kind,VisualMap.ClassOnly(kind)}},
                null,null){Captured=time,View=id};
            history.Record(sample(20,100,view),100,words,true);
            foreach(var frame in new[]{sample(21,99,new object()),sample(22,100,new object()),sample(23,101,view)}){
                if(history.Comparison(101,-1,frame)!=null)throw new Exception("Bağımsız olmayan kıyas");
                history.Record(frame,101,words,true);
            }
            var prior=history.Comparison(220,-1,sample(24,220,new object()));
            Check(prior!=null&&prior[20]==1&&history.Comparison(221,-1,sample(24,221,new object()))==null,
                "Eski, eşzamanlı veya süren görüntü kıyasın başlangıcını değiştirmiyor");
            int valid=0,stale=0;
            foreach(double start in new[]{96.0,8153.1,1119700.3})
            foreach(double span in new[]{119.999999,120,120.000001,900})
            foreach(double first in new[]{0,2.1})
            foreach(double second in new[]{0,2.1})
            foreach(bool repeat in new[]{false,true}){
                var b=SplitVisualPairAt(start,first,second,span,repeat);
                var word=Learned(b,'x').Concepts;
                var shared=Learned(b,'z').Concepts;
                if(!Near(word.Mass,1)||!Near(shared.Mass,1.96)||shared.Shared!=null||
                    shared.Conjunctions!=null||!b.Mind.Language.Valid(b.ObservationTime))
                    throw new Exception("Görüntü veya ortak söz ikinci örnek sayıldı");
                if(span<=120){
                    if(Near(CommonHue(b,'x'),1)&&word.Conjunctions!=null&&
                        word.Conjunctions.All(p=>Near(p.Contrast,1)))valid++;
                }else if(word.Shared==null&&word.Conjunctions==null&&word.Support[20]>0)stale++;
            }
            Check(valid==48,"48 dizide renk ve biçim kıyası iki görüntünün ölçüm zamanına dayanıyor");
            Check(stale==48,"48 eski görüntü güncel kıyasa katılmıyor, yeni nesnenin kendi kanıtı korunuyor");

            int a,c;
            var fast=TimedConjunction(120,0,0);
            var late=TimedConjunction(120,0,2.1,true);
            var expired=TimedConjunction(120.001,2.1,0);
            double reference=Learned(fast,'x').Concepts.JointTuning(out a,out c);
            double delayed=Learned(late,'x').Concepts.JointTuning(out a,out c);
            Check(reference>.6&&Near(delayed,reference)&&NewCarrierMatches(fast)==12&&NewCarrierMatches(late)==12,
                "12 yeni görünümde aynı renk ve biçim bağı gecikme ve tekrardan bağımsız aktarılıyor");
            Check(Learned(expired,'x').Concepts.JointTuning(out a,out c)==0&&NewCarrierMatches(expired)==0,
                "İlk görüntünün gecikmesi süresi geçmiş kıyası yeni nesneye taşımıyor");
        }
    }
}
