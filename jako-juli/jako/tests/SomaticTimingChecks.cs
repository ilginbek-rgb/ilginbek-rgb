using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        // Recover the actual input of the two speed populations from a
        // single update. This does not depend on the individual's learning rate.
        static double MotionFraction(ContactLearning memory){
            int k=2*ContactLearning.Face;
            return memory.Support[k+1]/(memory.Support[k]+memory.Support[k+1]);
        }
        static Bird FaceTrajectory(int cameraHz,int displayHz,double velocity,
            bool delayed=false,bool hold=false,bool interrupt=false,bool reset=false){
            var b=Fresh();var p=new Person();b.People.Add(p);
            int frame=0;
            for(int i=0;i<=displayHz*5;i++){
                double t=i/(double)displayHz;
                int next=frame+1;
                double delay=delayed?(next%3)*.018:0;
                if(t>=next/(double)cameraHz+delay&&(!hold||t<2))frame++;
                double sample=frame/(double)cameraHz;
                SetAuditoryTime(b,300+t);
                b.PersonSeen=sample>=.5;b.VisiblePerson=b.PersonSeen?p:null;
                b.FaceX=b.PersonSeen?(velocity<0?.7:-.7)+velocity*(sample-.5):0;
                b.FaceArea=b.PersonSeen?.06:0;
                if(t>=3)b.Stress=.35;
                double acquired=1200+sample-(reset&&sample>=2?10:0);
                b.Attention.ObserveSenses(b,!interrupt||i!=2*displayHz,false,false,true,new FaceObservation(acquired,b.PersonSeen?1:0));
            }
            return b;
        }
        static Bird MixedCues(double appears,double disappears,int hz,bool known){
            var b=Fresh();var p=new Person();b.People.Add(p);
            for(int i=0;i<=hz*7;i++){
                double t=i/(double)hz;SetAuditoryTime(b,400+t);
                b.PersonSeen=t>=appears&&t<disappears;
                b.VisiblePerson=known&&b.PersonSeen?p:null;
                b.FaceArea=b.PersonSeen?.05:0;
                bool brushing=t>=1&&t<=1.5;
                b.Attention.Touch.Sample(new Point(25*t,0),100,brushing?0:1,
                    brushing?ContactSite.Head:ContactSite.None,b.ObservationTime);
                if(t>=2)b.Stress=.35;
                b.Attention.ObserveSenses(b,true,false);
            }
            return b;
        }
        static void FaceImageSpeed(){
            int measured=0;double worst=0;
            foreach(double aspect in new[]{.5625,.75,1,1.5})
            foreach(int rate in new[]{4,10})foreach(double angle in new[]{0,45,90,135,210,315})
            foreach(double radial in new[]{0.0,.6,1.0}){
                var b=Fresh();var owner=new Person();b.People.Add(owner);b.PersonSeen=true;b.VisiblePerson=owner;
                double radians=angle*Math.PI/180,planar=Math.Sqrt(1-radial*radial),speed=.09;
                for(int sample=0;sample<=5*rate;sample++){
                    double t=sample/(double)rate;
                    At(b,100+t);
                    b.FaceX=speed*t*planar*Math.Cos(radians);
                    b.FaceY=speed*t*planar*Math.Sin(radians)/aspect;
                    double extent=.15+.5*speed*radial*t;
                    b.FaceArea=extent*extent/aspect;
                    b.Stress=t<2?.32:.20;
                    b.Attention.ObserveSenses(b,true,false,false,true,new FaceObservation(600+t,1,1,aspect));
                }
                var trace=b.Mind.Senses.Contact;
                if(trace.Episodes[ContactLearning.Face]!=1||owner.Contact.Episodes[ContactLearning.Face]!=1)
                    throw new Exception("Yüzün görüntü düzlemindeki hız gözlemi eksik");
                worst=Math.Max(worst,Math.Max(Math.Abs(MotionFraction(trace)-.75*speed),Math.Abs(MotionFraction(owner.Contact)-.75*speed)));
                measured++;
            }
            Check(measured==144&&worst<1e-8,"144 yapay görünümde eşit görüntü hızı yön, büyüme ve kamera oranından bağımsız olarak aynı bedensel belleğe ulaşıyor");
        }
        internal static void SomaticTimingChecks(){
            FaceImageSpeed();
            ContactDeadlineChecks();
            SomaticDriftChecks();
            FaceOutcomeChecks();
            SomaticGapChecks();
            IndependentBodyInputs();
            VisualOnsetChecks();
            FaceToneChecks();
            RegionalBodyChecks();
            CursorTimingChecks();
            var rates=new[]{2,4,8,10};
            var movement=rates.Select(h=>MotionFraction(FaceTrajectory(h,80,.32).Mind.Senses.Contact)).ToArray();
            double still=MotionFraction(FaceTrajectory(4,80,0).Mind.Senses.Contact);
            int mixed=new[]{1.0,1.25,2.0}.Sum(t=>MixedCues(t,10,40,false).Mind.Senses.Contact.Episodes.Sum());
            Console.WriteLine("    Yüz hızı · 2/4/8/10 Hz {0} · sabit {1:F6} · karışık olay {2}",
                String.Join(" / ",movement.Select(x=>x.ToString("F6"))),still,mixed);
            Check(movement.All(x=>Near(x,.24))&&Near(still,0),
                "Yüzün belirmesi harekete eklenmiyor, hız bağımsız kamera karelerinin süresinden öğreniliyor");
            int face=ContactLearning.Face,head=(int)ContactSite.Head-1;
            int tested=0;
            foreach(int hz in rates)foreach(int ui in new[]{20,40,80})
                foreach(double v in new[]{0,.08,-.12,.32})foreach(bool delayed in new[]{false,true}){
                    var b=FaceTrajectory(hz,ui,v,delayed);
                    var common=b.Mind.Senses.Contact;var person=b.People[0].Contact;
                    if(common.Episodes[face]!=1||person.Episodes[face]!=1||
                        !Near(MotionFraction(common),Math.Abs(v)*.75)||
                        !Near(MotionFraction(person),Math.Abs(v)*.75)||!common.Valid()||!person.Valid()||
                        b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0)
                        throw new Exception("Yüz örnekleme deneyi "+hz+"/"+ui+" "+v+" "+delayed);
                    tested++;
                }
            Check(tested==96,"96 kamera, ekran, hız ve gecikme birleşiminde kişiye ve genel belleğe yalnız birer deneyim gidiyor");
            Check(new[]{FaceTrajectory(4,80,.32,hold:true),FaceTrajectory(4,80,.32,interrupt:true),
                FaceTrajectory(4,80,.32,reset:true)}.All(b=>b.Mind.Senses.Contact.Episodes.Sum()==0&&
                b.People[0].Contact.Episodes.Sum()==0),
                "Donmuş yüz, kopan duyu akışı ve geriye giden kamera saati yarım bir deneyimi tamamlamıyor");
            bool separate=true,ambiguous=mixed==0;
            foreach(int hz in new[]{20,40,80})foreach(bool known in new[]{false,true}){
                foreach(var b in new[]{MixedCues(.95,10,hz,known),MixedCues(1,10,hz,known),
                    MixedCues(1.25,10,hz,known),MixedCues(2,10,hz,known),MixedCues(0,1.25,hz,known)})
                    ambiguous&=b.Mind.Senses.Contact.Episodes.Sum()==0&&b.People[0].Contact.Episodes.Sum()==0;
                var steady=MixedCues(.25,10,hz,known);
                separate&=steady.Mind.Senses.Contact.Episodes.Sum()==1&&steady.Mind.Senses.Contact.Episodes[head]==1&&
                    steady.People[0].Contact.Episodes[head]==(known?1:0)&&steady.Mind.Senses.Contact.Expected(head,.1)>0;
            }
            Check(ambiguous,"30 çakışmada kimliği olmayan yüz dahil geliş ve ayrılışın ortak etkisi tek bir temasa yazılmıyor");
            Check(separate,"Daha önce görünen yüzün yanında ayrı bir temas hâlâ öğreniliyor, kişisel kayıt yalnız eşleşen profile gidiyor");
            PopulationEvidenceChecks();
            FaceContinuityChecks();
        }
        static void PopulationEvidenceChecks(){
            double largestLoss=0,remainingLoss=0;
            int comparisons=0;
            for(int site=0;site<ContactLearning.Count;site++)foreach(int trained in new[]{0,1})
            foreach(int sign in new[]{-1,1}){
                var common=new ContactLearning();var local=new ContactLearning();
                double other=1-trained;
                for(int n=0;n<40;n++){
                    common.Learn(site,other,sign*.8,1);
                    common.Learn(site,trained,-sign*.7,1);
                    local.Learn(site,trained,-sign*.7,1);
                }
                double prior=common.Expected(site,other);
                double old=prior+(local.Expected(site,other)-prior)*local.Episodes[site]/(3.0+local.Episodes[site]);
                largestLoss=Math.Max(largestLoss,Math.Abs(old-prior));
                remainingLoss=Math.Max(remainingLoss,Math.Abs(common.Expected(site,other,local)-prior));
                double personal=common.Expected(site,trained,local);
                for(int j=0;j<=20;j++){
                    double fraction=j/20.0;
                    double actual=common.Expected(site,other+(trained-other)*fraction,local);
                    if(!Near(actual,prior+(personal-prior)*fraction)||Math.Abs(actual)>1)
                        throw new Exception("Geçişte kişiye özgü hız kanıtı karıştı");
                    comparisons++;
                }
                // Observe one contradictory outcome, then a run of independent
                // ones. Only the newly sampled population may change its value.
                local.Learn(site,other,-sign*.8,1);
                double first=common.Expected(site,other,local)*sign;
                for(int i=1;i<40;i++)local.Learn(site,other,-sign*.8,1);
                if(first<=0||first>=prior*sign||common.Expected(site,other,local)*sign>-.75||
                    !Near(common.Expected(site,trained,local),personal)||!local.Valid())
                    throw new Exception("Hız kanıtı değişince beklenti seçici biçimde güncellenmedi");
            }
            Console.WriteLine("    Denenmemiş hızda en büyük kayıp · önce {0:F6} · şimdi {1:F6}",largestLoss,remainingLoss);
            Check(largestLoss>.74&&remainingLoss<1e-10&&comparisons==672,
                "Sekiz bölge ve 672 hız karşılaştırmasında kişisel deneyim bağımsız hız bilgisini bastırmıyor");
            var general=new ContactLearning();var person=new ContactLearning();
            for(int i=0;i<15;i++){
                general.Learn(1,.35,.65,1);person.Learn(1,.35,.65,1);
            }
            Check(Near(general.Expected(1,.35,person),general.Expected(1,.35))&&
                general.Expected(2,.35,person)==0,"Aynı olay genel ve kişisel belleğe yazılınca iki kez güçlenmiyor");
        }
    }
}
