using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void RegionalSample(Bird b,double t,double x,ContactSite site,double size=100){
            double now=100+t;SetAuditoryTime(b,now);
            b.Attention.Touch.Sample(new Point(x,0),size,site==ContactSite.None?1:0,site,now);
            b.Attention.BodySense.Sample(b,now,true,true);
        }

        static void RegionalBodyChecks(){
            int runs=0,compared=0;
            foreach(int hz in new[]{20,60})foreach(double speed in new[]{.25,1,2.5})
            foreach(double gap in new[]{0,.25,1})
            for(int first=1;first<=7;first++)for(int second=1;second<=7;second++){
                if(first==second)continue;
                var both=Fresh();var a=Fresh();var b=Fresh();
                for(int i=0;i<=hz*5;i++){
                    double t=i/(double)hz,x=t*100*speed,now=100+t;
                    var u=t>=.5&&t<2.5?(ContactSite)first:ContactSite.None;
                    var v=t>=2.5+gap&&t<2.9+gap?(ContactSite)second:ContactSite.None;
                    RegionalSample(both,t,x,u!=ContactSite.None?u:v);
                    RegionalSample(a,t,x,u);RegionalSample(b,t,x,v);
                    if(t<2.5+gap)continue;
                    double input=Math.Max(a.Attention.Touch.Pressure(now),b.Attention.Touch.Pressure(now));
                    double control=Math.Max(a.Attention.BodySense.Activation(now),b.Attention.BodySense.Activation(now));
                    if(!Near(input,both.Attention.Touch.Pressure(now))||
                        !Near(control,both.Attention.BodySense.Activation(now))||
                        !Near(a.Attention.Touch.Pressure(now+.01),both.Attention.Touch.Pressure((ContactSite)first,now+.01))||
                        !Near(b.Attention.Touch.Pressure(now+.01),both.Attention.Touch.Pressure((ContactSite)second,now+.01)))
                        throw new Exception("Temas bölgeleri arası taşma "+first+" / "+second+" / "+hz);
                    compared++;
                }
                runs++;
            }
            Check(runs==756&&compared==63756,"42 bölge çiftinde 63756 ölçüm iki bağımsız basınç ve uyarım iziyle uyuşuyor");
            RegionalRepeatChecks();
            RegionalValueChecks();
            RegionalSpeedChecks();
            RegionalProfileChecks();
        }

        static void RegionalRepeatChecks(){
            int runs=0,adapted=0;
            double oldError=0,newError=0,worst=0;
            foreach(int hz in new[]{20,60})foreach(double speed in new[]{.25,1,2.5})
            for(int site=1;site<=7;site++){
                var b=Fresh();double level=0,previous=0,adaptation=0,initial=0;
                var reference=new PressureReference();
                for(int i=0;i<=4*hz;i++){
                    double t=i/(double)hz,now=100+t,dt=1.0/hz;
                    bool on=t>=.5&&t<2||t>=2.25&&t<2.75;
                    RegionalSample(b,t,t*100*speed,on?(ContactSite)site:ContactSite.None);
                    double signal=b.Attention.Touch.Pressure(now);
                    if(i==hz/2)initial=signal;
                    if(i==hz*9/4&&signal<initial)adapted++;
                    // Keep the former frame-based calculation as a control.
                    if(i>0)reference.Advance(previous,dt);
                    double delta=Math.Max(0,signal-previous);previous=signal;
                    adaptation+=(signal-adaptation)*(1-Math.Exp(-dt/2.1));
                    double drive=Life.Unit(signal*(1-.76*adaptation)+.6*delta);
                    level+=(drive-level)*(1-Math.Exp(-dt*(drive>level?10:1.25)));
                    var body=b.Attention.BodySense;
                    double measured=body.Activation(now);
                    body.Sample(b,now,true,true);
                    if(measured!=body.Activation(now))throw new Exception("Aynı örnek bölgeyi iki kez uyardı");
                    double error=Math.Abs(reference.Level-measured);
                    worst=Math.Max(worst,error);newError+=error;
                    oldError+=Math.Abs(reference.Level-level);
                }
                b.Attention.BodySense.Sample(b,104.1,false,false);
                b.Attention.BodySense.Sample(b,104.2,true,false);
                b.Attention.BodySense.Sample(b,104.3,true,false);
                if(b.Attention.BodySense.Activation(104.3)!=0||b.Mind.Senses.Contact.Episodes.Sum()!=1)
                    throw new Exception("Bölge tekrarı çoğaldı veya kesinti aşılabildi");
                runs++;
            }
            Check(runs==42&&adapted==42,"Aynı bölgeye dönüşte alışma ve tek deneyim korunuyor, kesintide bütün izler sıfırlanıyor");
            Console.WriteLine("    Sürekli dokunma · toplam eski ve yeni hata {0:F6} / {1:F6} · tepe {2:E3}",oldError,newError,worst);
            Check(worst<.00001&&newError<oldError*.001,
                "42 kesintili fırçalamada uyarılma bağımsız basınç çözümüne eski kare filtresinden daha yakın");
            PressureTimingChecks();
        }

        static void RegionalValueChecks(){
            int cases=0;
            foreach(int hz in new[]{20,60})foreach(double speed in new[]{.25,1,2.5})
            foreach(double gap in new[]{0,.25,.75})
            for(int first=1;first<=7;first++)for(int second=1;second<=7;second++){
                if(first==second)continue;
                // The first four traces compare one learned patch with and
                // without a neighbouring neutral patch. The last three test
                // opposite values, their reversal and two equal values.
                var birds=new[]{Fresh(),Fresh(),Fresh(),Fresh(),Fresh(),Fresh(),Fresh()};
                for(int k=0;k<birds.Length;k++){
                    var m=birds[k].Mind.Senses.Contact;
                    for(int i=0;i<25;i++)for(int bin=0;bin<2;bin++){
                        if(k<2||k>=4)m.Learn(first-1,bin,k==5?-1:1,1);
                        if(k>=2)m.Learn(second-1,bin,k==4?-1:1,1);
                    }
                }
                double gain=birds[0].Mind.Senses.Contact.Expected(first-1,0);
                double opposed=0,same=0,alpha=1-Math.Exp(-1.0/(hz*1.7));
                for(int i=0;i<=hz*5;i++){
                    double t=i/(double)hz,now=100+t;
                    int step=t>=.5&&t<2.5?1:t>=2.5+gap&&t<2.9+gap?2:0;
                    for(int k=0;k<birds.Length;k++){
                        bool hit=step!=0&&(k==1?step==1:k==3?step==2:true);
                        RegionalSample(birds[k],t,t*100*speed,hit?(ContactSite)(step==1?first:second):ContactSite.None);
                    }
                    if(t>=2.9+gap)continue;
                    double p=birds[1].Attention.Touch.Pressure(now),q=birds[3].Attention.Touch.Pressure(now);
                    opposed+=alpha*(Math.Tanh(gain*(p-q))-opposed);
                    same+=alpha*(Math.Tanh(gain*Math.Max(p,q))-same);
                    if(step!=2)continue;
                    var tone=birds.Select(b=>b.Attention.BodySense.Tone(now)).ToArray();
                    if(!Near(tone[0],tone[1])||!Near(tone[2],tone[3])||!Near(tone[4],opposed)||
                        !Near(tone[5],-opposed)||!Near(tone[6],same)||tone[3]<=0)
                        throw new Exception("Öğrenilmiş bölge değeri taştı "+first+" / "+second+" / "+gap);
                }
                for(int k=0;k<birds.Length;k++){
                    var b=birds[k];var m=b.Mind.Senses.Contact;
                    if(m.Episodes.Sum()!=(k<4?51:101)||!m.Valid()||b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0)
                        throw new Exception("Tek geçiş birden fazla sonuç üretti veya seçimi değiştirdi");
                }
                cases++;
            }
            Check(cases==756,"756 geçişte nötr komşu öğrenilmiş değeri taşımıyor, aynı ve zıt işaretli kanıtlar ayrılıyor");
        }

        static void AmbiguousStrokeSite(){
            int cases=0;
            foreach(int hz in new[]{20,60,120})foreach(int size in new[]{100,200})
            foreach(bool reversed in new[]{false,true})foreach(int extra in new[]{0,1,8}){
                var b=Fresh();var person=new Person();b.People.Add(person);b.VisiblePerson=person;
                var first=reversed?ContactSite.Head:ContactSite.Beak;
                var second=reversed?ContactSite.Beak:ContactSite.Head;
                var sensed=new bool[2];
                for(int i=0;i<=hz*4;i++){
                    double t=i/(double)hz,a=Life.Unit(2*(t-.5)),c=Life.Unit(2*(t-1));
                    var site=t>.5&&t<=1?first:t>1&&t<=1.5?second:ContactSite.None;
                    double x=Math.Round(.4*size*a+(.4*size+extra)*c);
                    RegionalSample(b,t,x,site,size);
                    if(site!=ContactSite.None&&b.Attention.Touch.Pressure(site,b.ObservationTime)>.1)sensed[site==first?0:1]=true;
                }
                foreach(var m in new[]{b.Mind.Senses.Contact,person.Contact}){
                    int expected=extra==8?1:0;
                    if(m.Episodes.Take(ContactLearning.Face).Sum()!=expected||m.Episodes[(int)second-1]!=expected||
                        !sensed[0]||!sensed[1])throw new Exception("Bölgeye özgü sonuç ölçülemeyen yol farkına bağlandı · "+extra+" / "+hz);
                }
                cases++;
            }
            Check(cases==36,"36 geçişte yakın uzunluktaki iki dokunuş hissediliyor, bölgesel sonuç ancak yol farkı çözülebilince öğreniliyor");
            foreach(bool split in new[]{false,true})foreach(bool resolved in new[]{false,true}){
                var b=Fresh();double x=.37;
                for(int i=0;i<180;i++){
                    var site=ContactSite.None;
                    if(i>=20&&i<40){x+=.613;site=ContactSite.Head;}
                    if(i>=40&&i<60){x+=.613+(resolved?.007:0);site=ContactSite.Beak;}
                    if(split&&i>=60&&i<70){x+=.391;site=ContactSite.Body;}
                    RegionalSample(b,i/40.0,x,site,100);
                }
                var m=b.Mind.Senses.Contact;
                Check(m.Episodes.Sum()==(resolved?1:0)&&m.Episodes[BeakCue]==(resolved?1:0),
                    "Kesirli konumlarda eşitlik ve gerçek küçük fark ayrılıyor · üçüncü bölge "+split+" / ölçülebilir fark "+resolved);
            }
        }
        static void RegionalSpeedChecks(){
            AmbiguousStrokeSite();
            int tested=0;double worst=0;
            foreach(bool pixels in new[]{false,true})foreach(int hz in new[]{20,60,80,120})
            foreach(bool swap in new[]{false,true})foreach(double a in new[]{.2,.5,1.2,2.4})
            foreach(double c in new[]{.25,.75,1.5,3}){
                double early=swap?c:a,late=swap?a:c,split=swap?.2:1.8;
                var b=Fresh();
                for(int i=0;i<=hz*4;i++){
                    double t=i/(double)hz,dt=t-.5;
                    var site=dt<=0||dt>2?ContactSite.None:dt<=split?ContactSite.Head:ContactSite.Beak;
                    double x=137.123*(early*Math.Max(0,Math.Min(dt,split))+late*Math.Max(0,Math.Min(dt,2)-split));
                    RegionalSample(b,t,pixels?Math.Round(x):x,site,137.123);
                }
                var m=b.Mind.Senses.Contact;int chosen=early*split>late*(2-split)?HeadCue:BeakCue;
                if(m.Episodes[chosen]!=1||m.Episodes.Sum()!=1)throw new Exception("Temasın baskın bölgesi kayboldu");
                int k=2*chosen;
                double learned=m.Support[k+1]/(m.Support[k]+m.Support[k+1]);
                double expected=Math.Min(1,(chosen==HeadCue?early:late)/2.4);
                double error=Math.Abs(learned-expected);
                if(!pixels&&!Near(learned,expected))throw new Exception("Komşu hız öğrenilen bölgeye taşındı");
                worst=Math.Max(worst,error);tested++;
            }
            Check(tested==256&&worst<.002,"İki farklı hızda geçen 256 izde tek sonuca yalnızca ilgili bölgenin hızı bağlanıyor");
        }

        static void RegionalProfileChecks(){
            int cases=0;
            foreach(int hz in new[]{20,60})foreach(bool change in new[]{false,true}){
                var birds=new[]{Fresh(),Fresh()};
                foreach(var b in birds){
                    b.People.Add(new Person());b.People.Add(new Person());
                    for(int person=0;person<2;person++)for(int i=0;i<30;i++){
                        var m=b.People[person].Contact;
                        m.Learn(HeadCue,i%2,person==0?1:-1,1);
                        m.Learn(BeakCue,i%2,person==0?-1:1,1);
                    }
                }
                double before=0;
                for(int i=0;i<=4*hz;i++){
                    double t=i/(double)hz,now=100+t;
                    for(int k=0;k<2;k++){
                        var b=birds[k];b.PersonSeen=true;b.FaceArea=.05;
                        b.VisiblePerson=b.People[change&&t>=1.5?1-k:k];
                        RegionalSample(b,t,50*t,t<.5||t>=2?ContactSite.None:t<1.5?ContactSite.Head:ContactSite.Beak);
                    }
                    double tone=birds[0].Attention.BodySense.Tone(now);
                    if(!Near(tone,-birds[1].Attention.BodySense.Tone(now)))
                        throw new Exception("İki kişinin bölge beklentileri karıştı");
                    if(i==hz*3/2-1)before=tone;
                    if(change&&t>=1.5&&!Near(tone,before*Math.Exp(-(t-1.5+1.0/hz)/1.7)))
                        throw new Exception("Yeni kişiye önceki temasın beklentisi aktarıldı");
                }
                for(int k=0;k<2;k++){
                    var b=birds[k];int extra=change?0:1;
                    if(!(before>0)||b.Mind.Senses.Contact.Episodes.Sum()!=extra||
                        b.People[k].Contact.Episodes.Sum()!=60+extra||b.People[1-k].Contact.Episodes.Sum()!=60)
                        throw new Exception("Kişi değişiminde bölgesel öğrenme sonucu karıştı");
                }
                cases++;
            }
            Check(cases==4,"Aynı geçişte kişiye özgü karşıt beklentiler korunuyor, kişi değişirse sonuç yazılmıyor");
        }
    }
}
