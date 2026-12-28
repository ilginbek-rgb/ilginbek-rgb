using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void FaceOutcomeChecks(){
            int oldLate=0,newLate=0,inTime=0,observed=0,unseen=0,stable=0;
            foreach(double change in new[]{2.0,3.8,4.0,4.03,4.15,4.36,5.8})
            foreach(int hz in new[]{10,20,40,60,100,120})
            foreach(double origin in new[]{100.0,255.27,86400.03,2209032000.0})
            foreach(int sign in new[]{-1,1})
            foreach(int ms in new[]{125,190,200,220,250,270,300,370,500,740}){
                var b=Fresh();var p=new Person();b.People.Add(p);
                var jump=Fresh();
                b.PersonSeen=jump.PersonSeen=true;b.VisiblePerson=p;b.FaceArea=jump.FaceArea=.06;
                double period=ms*.001,confirmed=-1,latest=0;
                for(int i=0;i<=5*hz;i++){
                    double t=i/(double)hz,frame=Math.Floor(t/period+1e-8)*period;
                    if(confirmed<0&&frame>=4-1e-8)confirmed=t;
                    if(frame<=4+1e-8)latest=frame;
                    At(b,origin+t);At(jump,origin+t);
                    b.FaceX=-.5+frame*.12;b.Stress=.2+(t>=change?sign*.09:0);
                    jump.FaceX=frame>=change?sign*.25:0;jump.Stress=t>=2?.29:.2;
                    var view=new FaceObservation(origin+frame,1,1);
                    b.Attention.BodySense.Sample(b,origin+t,true,true,view);
                    jump.Attention.BodySense.Sample(jump,origin+t,true,true,view);
                }
                int k=ContactLearning.Face;
                var m=b.Mind.Senses.Contact;var motion=jump.Mind.Senses.Contact;
                double weight=m.Weights[2*k]+m.Weights[2*k+1];
                if(confirmed<0||m.Episodes[k]!=1||motion.Episodes[k]!=1||p.Contact.Episodes[k]!=1||
                    !p.Contact.Weights.SequenceEqual(m.Weights)||!p.Contact.Support.SequenceEqual(m.Support)||
                    !Near(MotionFraction(m),.09)||b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0)
                    throw new Exception("Yüz olayının süresi, hızı veya kişisi değişti "+ms+" / "+hz);
                // The old update read the body's current load at confirmation.
                if(change>4){
                    if(confirmed>=change)oldLate++;
                    if(Math.Abs(weight)>.000001||MotionFraction(motion)>.000001)newLate++;
                }else{
                    if(weight*sign<-.03)inTime++;
                    if(latest>=change){
                        if(MotionFraction(motion)<=.001)throw new Exception("Gözlenen yüz hareketi kayboldu");
                        observed++;
                    }else{
                        if(MotionFraction(motion)>.000001)throw new Exception("Sınırı kesen hareket erkene taşındı");
                        unseen++;
                    }
                }
                stable++;
            }
            Console.WriteLine("    Yüz bitişi · {0} dizi, geç yük {1} → {2}, zamanında {3}, gözlenen hareket {4}, arada kalan {5}",
                stable,oldLate,newLate,inTime,observed,unseen);
            Check(stable==3360&&oldLate==528&&newLate==0&&inTime==1440,
                "Geç gelen kamera karesi ilk dört saniyedeki beden sonucunu değiştiremiyor");
            Check(observed==1008&&unseen==432,
                "Yalnız zamanında ölçülen yüz hareketi öğreniliyor, belirsiz aralığın hareketi başa yazılmıyor");
            FaceOutcomeClocks();
            FaceOutcomeBreaks();
            MissingFaceGeometryChecks();
            FaceGridChecks();
        }

        // Exercise the same integer detector boxes as the camera adapter,
        // with no camera, profile match or stored image.
        static void FaceGridChecks(){
            var b=Fresh();var body=b.Attention.BodySense;
            int k=ContactLearning.Face;
            using(var camera=new CameraSense()){
                var small=TimedPortrait(CameraEpoch,20,null,0);
                var large=TimedPortrait(CameraEpoch,20,null,0,256,192);
                long first=0;int series=0;
                for(int i=0;i<=26;i++){
                    var view=i<9?small:large;
                    var field=view.Room.Input;
                    double t=i*.25;At(b,100+t);
                    field.CameraAt=CameraEpoch.AddSeconds(t);field.Acquired=20+t;
                    int width=field.RoomWidth,height=field.RoomHeight;
                    int side=32+i%2,left=40-i%2,top=28;
                    var box=new Windows.Graphics.Imaging.BitmapBounds{
                        X=(uint)left,Y=(uint)top,Width=(uint)side,Height=(uint)side};
                    view.Box=new System.Drawing.Rectangle(left,top,side,side);
                    view.Direction=CameraSense.FaceDirection(box,width,height);
                    view.Area=side*side/(double)(width*height);
                    camera.ApplyView(b,view,false,false);
                    var sample=camera.Observation.Value;
                    if(sample.GridWidth!=width)throw new Exception("Yüz ölçüm ölçeği kayboldu");
                    if(i==0)first=sample.Segment;
                    if(sample.Segment!=first){series++;first=sample.Segment;}
                    b.PersonSeen=camera.Seen;b.FaceX=camera.FaceX;b.FaceY=camera.FaceY;b.FaceArea=camera.Area;
                    body.Sample(b,100+t,true,true,sample);
                    if(b.Mind.Senses.Contact.Episodes[k]!=(i<25?0:1))throw new Exception("İki farklı ızgara birleşti");
                }
                Check(series==1&&MotionFraction(b.Mind.Senses.Contact)==0&&b.People.Count==0,
                    "Görüntü oranı aynı kalsa da yeni ızgara ayrı ölçülüyor, tek hücrelik kutu değişimi hız üretmiyor");
            }

            int count=0;
            foreach(int width in new[]{128,192,320,512})
            foreach(int hz in new[]{2,3,4,8,12})
            foreach(double aspect in new[]{.5625,.75,1.0})
            foreach(int sign in new[]{-1,1})
            foreach(string path in new[]{"still","step","turn","scale","fast"}){
                int multiplier=hz<=3?4:2;
                var test=Fresh();var person=new Person();test.People.Add(person);
                test.PersonSeen=true;test.VisiblePerson=person;
                var action=test.Action;var seed=test.Seed;var intent=test.Mind.Intention;
                for(int i=0;i<=4*hz*multiplier;i++){
                    int frame=i/multiplier;
                    double t=frame/(double)hz,now=100+i/(double)(hz*multiplier);
                    double progress=path=="turn"?1-Math.Abs(t*.5-1):t*.25;
                    double x=path=="still"?frame%2:path=="fast"?(t==2?.4*width:0):Math.Round(12*progress);
                    double y=path=="still"?frame%2:path=="fast"||path=="scale"?0:Math.Round(5*progress);
                    double extent=.15+(path=="scale"?Math.Round(5*progress)/width:0);
                    At(test,now);test.Stress=t<2?.34:.24;
                    test.FaceX=sign*2*x/width;test.FaceY=2*y/(width*aspect);
                    test.FaceArea=extent*extent/aspect;
                    var view=new FaceObservation(600+t,1,1,aspect,width);
                    test.Attention.BodySense.Sample(test,now,true,true,view);
                    test.Attention.BodySense.Sample(test,now,true,true,view);
                }
                // A 12 by 5 displacement has length 13, even if the two
                // components first change in different frames.
                double expected=path=="still"?0:path=="fast"?.5/hz:1.5*(path=="turn"?26:13)/(4*width);
                var m=test.Mind.Senses.Contact;
                if(m.Episodes[k]!=1||person.Contact.Episodes[k]!=1||!m.Valid()||!person.Contact.Valid()||
                    !Near(MotionFraction(m),expected)||!person.Contact.Support.SequenceEqual(m.Support)||
                    !person.Contact.Weights.SequenceEqual(m.Weights)||test.Action!=action||test.Seed!=seed||
                    test.Mind.Intention!=intent||test.VocalMotif!=0)
                    throw new Exception("Yüz ızgarası "+path+" / "+hz+" / "+width+" "+MotionFraction(m)+" vs "+expected);
                count++;
            }
            Check(count==600,"600 dizide tekrarlı kutu, düz ilerleme, boyut değişimi, dönüş ve hız doygunluğu ayrılıyor");

            int edges=0;
            foreach(int width in new[]{128,256,320,512})
            foreach(int sign in new[]{-1,1})
            foreach(string cause in new[]{"later","now","segment","many","care","gap"}){
                var test=Fresh();var person=new Person();test.People.Add(person);
                test.PersonSeen=true;test.VisiblePerson=person;test.FaceArea=.05;
                for(int i=0;i<=22;i++){
                    double now=100+i*.2,frame=i==20&&cause=="later"?3.8:i*.2;
                    At(test,now);
                    // The first step alone cannot distinguish the two cells.
                    // A second one can resolve it only inside this encounter.
                    test.FaceX=sign*2.0/width*(frame<3.8-1e-8?0:frame<4?1:2);
                    if(cause=="care"&&i==19)test.LastBond++;
                    int countFaces=cause=="many"&&i==19?2:1;
                    int series=cause=="segment"&&i>=19?2:1;
                    var view=new FaceObservation(600+frame,countFaces,series,.75,width);
                    test.Attention.BodySense.Sample(test,now,!(cause=="gap"&&i==19),true,view);
                }
                var m=test.Mind.Senses.Contact;
                int expected=cause=="now"||cause=="later"?1:0;
                if(m.Episodes[k]!=expected||person.Contact.Episodes[k]!=expected||
                    expected>0&&!Near(MotionFraction(m),cause=="now"?.75/width:0))
                    throw new Exception("Yüz ölçüm sınırı "+cause+" / "+width);
                edges++;
            }
            Check(edges==48,"48 dizide yalnız zamanında doğrulanan ilerleme öğreniliyor, kesilen yüz izleri birbirine eklenmiyor");
        }

        static void FaceOutcomeClocks(){
            int n=0;
            foreach(double start in new[]{15.75,1023.25,86400.03,2209032000.0})
            foreach(double clock in new[]{500.0,32767.27,2209032000.0})
            foreach(int bodySide in new[]{-1,0,1})foreach(int cameraSide in new[]{-1,0,1}){
                var b=Fresh();var body=b.Attention.BodySense;var memory=b.Mind.Senses.Contact;
                int k=ContactLearning.Face;
                b.PersonSeen=true;b.FaceArea=.05;b.Stress=.2;
                for(int i=0;i<=19;i++){
                    double t=i*.2;At(b,start+t);
                    body.Sample(b,start+t,true,true,new FaceObservation(clock+t,1));
                }
                double age=4+bodySide*.000001,sample=4+cameraSide*.000001;
                At(b,start+age);b.Stress=.1;b.FaceX=.1;
                body.Sample(b,start+age,true,true,new FaceObservation(clock+sample,1));
                if(memory.Episodes[k]!=(bodySide>=0&&cameraSide>=0?1:0))
                    throw new Exception("İki saatin de kapsaması beklenmedi "+start+" / "+clock);
                b.Stress=.4;At(b,start+4.2);
                // When the camera finished first, reuse the same stamp. It
                // supplies no motion and cannot extend the camera interval.
                var lastView=new FaceObservation(clock+(cameraSide<0?4.2:sample),1);
                body.Sample(b,start+4.2,true,true,lastView);
                body.Sample(b,start+4.2,true,true,lastView);
                if(memory.Episodes[k]!=1||(MotionFraction(memory)>.001)!=(cameraSide<=0)||
                    (bodySide<=0?memory.Weights[2*k]<.03:Math.Abs(memory.Weights[2*k])>1e-9))
                    throw new Exception("İki saatin ayrı sonuçları karıştı "+start+" / "+clock+" / "+bodySide+" / "+cameraSide);
                n++;
            }
            Check(n==108,"108 bağımsız saat ve eşik birleşiminde iki ölçüm de tamamlanınca tek sonuç yazılıyor");
        }
        static void MissingFaceGeometryChecks(){
            int total=0,touches=0;
            foreach(string component in new[]{"x","y","area","duplicate"})
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity})
            foreach(int fault in new[]{0,1,10,18,19,20})foreach(bool brush in new[]{false,true}){
                var b=Fresh();var s=b.Attention.BodySense;var p=new Person();
                b.People.Add(p);b.PersonSeen=true;b.VisiblePerson=p;
                int k=ContactLearning.Face,head=(int)ContactSite.Head-1;
                for(int i=0;i<=28;i++){
                    double t=i*.2,now=100+t;At(b,now);
                    b.FaceX=component=="x"&&i==fault?bad:t*.04;
                    b.FaceY=component=="y"&&i==fault?bad:0;
                    b.FaceArea=component=="area"&&i==fault?bad:.05;
                    b.Stress=t>=2?.35:.25;
                    bool on=brush&&i>=12&&i<=17;
                    b.Attention.Touch.Sample(new Point(t*30,0),100,on?0:1,on?ContactSite.Head:ContactSite.None,now);
                    var view=new FaceObservation(1300+t,1,1);
                    s.Sample(b,now,true,true,view);
                    if(component=="duplicate"&&i==fault){
                        b.Stress=bad;s.Sample(b,now,true,true,view);b.Stress=t>=2?.35:.25;
                    }
                    if(!SensoryTrace.Finite(s.Activation(now))||!SensoryTrace.Finite(s.Tone(now)))
                        throw new Exception("Yüz ölçümü beden sinyalini bozdu "+component);
                }
                // Only faults in the first two samples leave at least four
                // uninterrupted seconds after a fresh motion baseline.
                var m=b.Mind.Senses.Contact;
                int expected=!brush&&(component=="duplicate"||fault<=1)?1:0;
                if(!m.Valid()||!p.Contact.Valid()||m.Episodes[k]!=expected||p.Contact.Episodes[k]!=expected||
                    m.Episodes[head]!=(brush?1:0)||p.Contact.Episodes[head]!=m.Episodes[head])
                    throw new Exception("Geçersiz yüz konumu bağımsız teması etkiledi "+component+" / "+fault);
                touches+=m.Episodes[head];total++;
            }
            Check(total==144&&touches==72,
                "144 bozuk konum veya tekrarda genel ve kişisel izler geçerli kalıyor, 72 bağımsız dokunuş korunuyor");
        }
        static void FaceOutcomeBreaks(){
            int count=0,kept=0;
            foreach(double origin in new[]{200.0,2209032000.0})
            foreach(bool known in new[]{false,true})
            foreach(string fault in new[]{"none","inside","edge","after","person","several","lost","segment",
                "replayChange","replaySegment","gap","rollback","reset","invalidClock","invalidLoad","missing","hold"}){
                var b=Fresh();var p=new Person();var other=new Person();
                b.People.Add(p);b.People.Add(other);b.PersonSeen=true;b.VisiblePerson=known?p:null;
                int k=ContactLearning.Face;
                for(int i=0;i<=42;i++){
                    double t=i*.1,now=origin+t,sample=i<39?t:i<42?3.8:4.2;
                    int faces=1;long segment=1;
                    At(b,now);b.Stress=i<20?.3:i<=40?.15:.45;b.FaceArea=.06;
                    bool brush=fault=="inside"&&i==39||fault=="edge"&&i==40||fault=="after"&&i==41;
                    b.Attention.Touch.Sample(new Point(30*t,0),100,brush?0:1,brush?ContactSite.Beak:ContactSite.None,now);
                    if(i==41){
                        if(fault=="replayChange")b.VisiblePerson=other;
                        if(fault=="replaySegment")segment=2;
                        if(fault=="invalidClock")now=double.NaN;
                        if(fault=="invalidLoad")b.Stress=double.NaN;
                        if(fault=="reset")b.Attention.BodySense.Clear();
                    }
                    if(i==42){
                        if(fault=="person")b.VisiblePerson=other;
                        if(fault=="several")faces=2;
                        if(fault=="lost"){faces=0;b.PersonSeen=false;b.VisiblePerson=null;}
                        if(fault=="segment")segment=3;
                        if(fault=="gap")sample=4.56;
                        if(fault=="rollback")sample=3.6;
                        if(fault=="hold")sample=3.8;
                    }
                    b.Attention.BodySense.Sample(b,now,!(i==41&&fault=="missing"),true,
                        new FaceObservation(1200+sample,faces,segment));
                }
                bool valid=fault=="none"||fault=="after";
                var m=b.Mind.Senses.Contact;
                if(m.Episodes[k]!=(valid?1:0)||p.Contact.Episodes[k]!=(known&&valid?1:0)||
                    other.Contact.Episodes[k]!=0||valid&&m.Weights[2*k]<=0||!m.Valid()||
                    b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                    throw new Exception("Yüz deneyimi karıştı "+fault+" / "+known);
                if(valid)kept++;
                count++;
            }
            Check(count==68&&kept==8,"Temasın zamanı, kişi değişimi, yinelenen kamera karesi ve kesinti 68 dizide ayrılıyor");
        }
    }
}
