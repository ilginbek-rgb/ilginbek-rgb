using System;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void SomaticGapChecks(){
            int head=(int)ContactSite.Head-1,face=ContactLearning.Face;
            int lost=0,missingFrame=0,extra=0,badSpeed=0,touchErrors=0,stale=0;
            foreach(double origin in new[]{9.0,30,61,1021,65533,86400,1073741821,2147483645,2209032000})
            for(int j=0;j<20;j++)foreach(int side in new[]{-1,0,1}){
                double start=origin+.05*j;
                foreach(bool frame in new[]{false,true}){
                    var b=Fresh();var p=new Person();b.People.Add(p);
                    b.PersonSeen=true;b.VisiblePerson=p;b.FaceArea=.06;
                    double gap=(frame?.75:.4)+side*.000001;
                    for(int i=0;i<=(frame?24:15);i++){
                        double t=frame?i*gap/3:i*gap;
                        double captured=frame?(i/3)*gap:t;
                        At(b,start+t);b.FaceX=-.65+.2*captured;
                        if(t>=2)b.Stress=.32;
                        b.Attention.ObserveSenses(b,true,false,false,true,new FaceObservation(start+captured,1));
                    }
                    var m=b.Mind.Senses.Contact;
                    if(side<=0&&m.Episodes[face]==0){if(frame)missingFrame++;else lost++;}
                    if(side>0&&m.Episodes[face]!=0)extra++;
                    if(m.Episodes[face]!=p.Contact.Episodes[face]||m.Episodes[face]>1||
                        m.Episodes[face]==1&&!Near(MotionFraction(m),.15))badSpeed++;
                }
                var bird=Fresh();var a=bird.Attention;var memory=bird.Mind.Senses.Contact;
                memory.Learn(head,.5,1,1);
                double step=.4+side*.000001;
                bool ok=true;
                for(int i=0;i<=9;i++){
                    double now=start+i*step;At(bird,now);
                    a.Touch.Sample(new Point(Math.Min(4,i)*20,0),100,0,ContactSite.Head,now);
                    a.ObserveSenses(bird,true,false);
                    if(i>=1&&i<=4&&((a.Touch.Activity!=0)!=(side<=0)||
                        (a.Touch.Pressure(now)>0)!=(side<=0)))ok=false;
                    if(i==4&&side<=0)foreach(int offset in new[]{-1,0,1}){
                        double read=now+.4+offset*.000001;
                        if((a.BodySense.Activation(read)>0)!=(offset<=0)||
                           (a.BodySense.Tone(read)>0)!=(offset<=0))stale++;
                    }
                }
                if(!ok||memory.Episodes[head]!=(side<=0?2:1)||bird.Seed!=77||bird.Action!=Act.Bakiniyor)touchErrors++;
            }
            Console.WriteLine("    Beden aralığı · kayıp {0}/{1} · fazla {2} · hız {3} · temas {4} · etkinlik {5}",
                lost,missingFrame,extra,badSpeed,touchErrors,stale);
            Check(lost+missingFrame+extra+badSpeed==0,
                "400 ms beden ve 750 ms kamera aralıkları tek yüz olayını koruyor, bir mikrosaniye aşımı kesiyor");
            Check(touchErrors+stale==0,
                "Basınç, temas, uyarılma ve duygusal iz aynı örnek sınırına uyuyor");
            SomaticRecoveryChecks();
        }

        static void SomaticRecoveryChecks(){
            int tested=0;
            foreach(double origin in new[]{9.0,30,61,1021,65533,86400,1073741821,2147483645,2209032000})
            for(int j=0;j<20;j++)for(int fault=0;fault<4;fault++){
                double start=origin+.05*j;
                var b=Fresh();var p=new Person();b.People.Add(p);
                b.PersonSeen=true;b.VisiblePerson=p;b.FaceArea=.06;
                for(int i=0;i<=20;i++){
                    double now=start+i*.4,captured=now;
                    // A rollback or a jump starts a fresh baseline at sample 8.
                    // A replay followed by a gap, or a loss of continuity, at 9.
                    if(i>=8&&fault==0)captured-=2;
                    if(i>=8&&fault==1)captured+=.4;
                    if(i==8&&fault==2)captured=start+7*.4;
                    At(b,now);b.FaceX=-.7+.07*i;
                    b.Attention.ObserveSenses(b,!(fault==3&&i==8),false,false,true,new FaceObservation(captured,1));
                    int expected=i<(fault<2?18:19)?0:1;
                    if(b.Mind.Senses.Contact.Episodes[ContactLearning.Face]!=expected||
                        p.Contact.Episodes[ContactLearning.Face]!=expected)
                        throw new Exception("Kesinti sonrası yüz kanıtı "+fault+"/"+i);
                }
                tested++;
            }
            Check(tested==720,"720 kesinti dizisinde yalnız yeni ve tam dört saniyelik gözlem bir kez öğreniliyor");
        }
    }
}
