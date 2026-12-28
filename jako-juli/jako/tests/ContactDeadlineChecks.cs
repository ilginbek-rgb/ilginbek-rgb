using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        enum AfterStroke { Unknown, Known, Switch, Stable, SecondTouch, LostPointer, LostInput,
            SkippedTrack, MissingClock, RemovedPerson, EarlyChange, ReplayedFrame }

        // The final movement is at 1.5 s. Vary the first following observation
        // near 2.75 s without changing the state already measured at 2.6 s.
        static Bird StrokeBoundary(double start,AfterStroke test,double offset,bool witness=false,
            double? cameraOffset=null,bool reverseLoad=false,bool follow=false){
            var b=Fresh();var a=b.Attention;
            var first=new Person();var other=new Person();b.People.Add(first);b.People.Add(other);
            bool initial=test==AfterStroke.Switch||test==AfterStroke.RemovedPerson;
            for(int i=0;i<=(follow?72:28);i++){
                if(i==27&&!witness)continue;
                double t=i<27?i*.1:i==27?2.75:2.75+offset+(i-28)*.1;
                bool after=i>=28;
                bool arrives=(after||test==AfterStroke.EarlyChange&&i>=24)&&
                    test!=AfterStroke.Stable&&test!=AfterStroke.SecondTouch;
                if(i==28&&test==AfterStroke.RemovedPerson)b.People.Remove(first);
                b.VisiblePerson=arrives?(test==AfterStroke.Unknown?null:other):initial?first:null;
                b.PersonSeen=arrives||initial;b.FaceArea=b.PersonSeen?.06:0;
                At(b,start+t);
                var site=i>=10&&i<=15?ContactSite.Head:
                    i==28&&test==AfterStroke.SecondTouch?ContactSite.Beak:ContactSite.None;
                a.Touch.Sample(new Point(25*t,0),100,site==ContactSite.None?1:0,site,b.ObservationTime);
                if(t>=2)b.Stress=after&&reverseLoad?.75:.35;
                bool valid=!(i==28&&test==AfterStroke.LostInput);
                bool pointer=!(i==28&&test==AfterStroke.LostPointer);
                if(cameraOffset.HasValue){
                    // Independent epoch, including cameras that report later
                    // than their acquisition time. Do not compare absolute ages.
                    double read=300+t;
                    double capture=i==28?300+2.75+cameraOffset.Value:read;
                    if(i==28&&test==AfterStroke.ReplayedFrame)capture=300+26*.1;
                    long segment=arrives?(test==AfterStroke.SkippedTrack?3:2):1;
                    var frame=new FaceObservation(capture,b.PersonSeen?1:0,segment);
                    a.ObserveSenses(b,valid,false,false,pointer,frame,test==AfterStroke.MissingClock?(double?)null:read);
                }else a.ObserveSenses(b,valid,false,false,pointer);
            }
            if(b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                throw new Exception("Temas zamanı davranış üretti");
            return b;
        }

        static void ContactDeadlineChecks(){
            int head=(int)ContactSite.Head-1,beak=(int)ContactSite.Beak-1,face=ContactLearning.Face;
            int kept=0,overlap=0,paired=0;
            foreach(double origin in new[]{9.0,30,61,1021,65533,86400,1073741821,2147483645,2209032000})
            for(int j=0;j<20;j++)foreach(var test in new[]{AfterStroke.Known,AfterStroke.Unknown}){
                double start=origin+.05*j;
                foreach(int side in new[]{-1,0,1}){
                    var b=StrokeBoundary(start,test,side*.000001,reverseLoad:true);
                    var m=b.Mind.Senses.Contact;
                    if(b.People.Any(p=>p.Contact.Episodes.Sum()!=0))throw new Exception("Sonradan gelen kişiye aktarım");
                    if(side<=0){if(m.Episodes.Sum()==0)overlap++;continue;}
                    var control=StrokeBoundary(start,test,.000001,true).Mind.Senses.Contact;
                    if(m.Episodes[head]==1&&m.Expected(head,.1)>0)kept++;
                    if(control.Episodes[head]==1&&control.Weights.SequenceEqual(m.Weights)&&
                        control.Support.SequenceEqual(m.Support))paired++;
                }
            }
            Console.WriteLine("    Temas bitimi · korunan {0} · eşdeğer {1} · çakışma {2}",kept,paired,overlap);
            Check(kept==360&&paired==360&&overlap==720,
                "Sonradan gelen yüz eski teması silmiyor, sonradan değişen yük önceki dokunuşa yazılmıyor");
            int protectedCount=0,independent=0,merged=0;
            foreach(double start in new[]{61.05,65533.7,86400.95,1073741821.25,2147483645.3,2209032000.85}){
                foreach(var test in new[]{AfterStroke.LostPointer,AfterStroke.LostInput,AfterStroke.SkippedTrack,
                    AfterStroke.MissingClock,AfterStroke.RemovedPerson,AfterStroke.EarlyChange,AfterStroke.ReplayedFrame}){
                    var b=StrokeBoundary(start,test,.10,cameraOffset:.05);
                    if(b.Mind.Senses.Contact.Episodes.Sum()==0&&b.People.All(p=>p.Contact.Episodes.Sum()==0))protectedCount++;
                }
                foreach(int side in new[]{-1,0,1}){
                    var b=StrokeBoundary(start,AfterStroke.Switch,.10,cameraOffset:side*.000001,reverseLoad:true,follow:true);
                    var common=b.Mind.Senses.Contact;var old=b.People[0].Contact;var next=b.People[1].Contact;
                    if(side<=0){
                        if(common.Episodes.Sum()==0&&old.Episodes.Sum()==0&&next.Episodes.Sum()==0)protectedCount++;
                    }else if(common.Episodes[head]==1&&old.Episodes[head]==1&&old.Expected(head,.1)>0&&
                        next.Episodes[head]==0&&next.Episodes[face]==1&&common.Episodes[face]==1)independent++;
                    var m=StrokeBoundary(start,AfterStroke.SecondTouch,side*.000001,follow:true).Mind.Senses.Contact;
                    if(m.Episodes[head]==1&&m.Episodes[beak]==(side<0?0:1))merged++;
                }
                var steady=StrokeBoundary(start,AfterStroke.Stable,.10,reverseLoad:true).Mind.Senses.Contact;
                if(steady.Episodes[head]==1&&steady.Expected(head,.1)>0)independent++;
            }
            Console.WriteLine("    Gecikmiş ölçüm · şüpheli {0} · ayrık {1} · yeni dokunuş {2}",protectedCount,independent,merged);
            Check(protectedCount==54&&independent==12&&merged==18,
                "Kamera çekim anı, kayıp iz, kişi değişimi ve ikinci dokunuş ayrı sınanıyor");
        }
    }
}
