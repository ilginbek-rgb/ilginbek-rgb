using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static StrokeShape MeasuredShape(double directness){
            return new StrokeShape(directness,1,0);
        }
        static ContactLearning PathSeries(int site,int sign,int count=72){
            var m=new ContactLearning();
            for(int i=0;i<count;i++){
                bool straight=i%2==0;
                m.LearnStroke(site,.5,sign*(straight?.7:-.7),1,MeasuredShape(straight?1:0));
            }
            return m;
        }
        static void PathShapeChecks(string dir){
            var line=MeasuredShape(1);var back=MeasuredShape(0);
            int regions=0;
            for(int site=0;site<ContactLearning.Face;site++){
                var general=PathSeries(site,1);var local=PathSeries(site,-1);
                double a=general.ExpectedStroke(site,.5,line),b=general.ExpectedStroke(site,.5,back);
                if(!general.Valid()||!local.Valid()||a<.55||b>-.55||
                    general.ExpectedStroke(site,.5,line,local)>-.55||
                    general.ExpectedStroke(site,.5,back,local)<.55||
                    !Near(general.ExpectedStroke(site,.5,line,general),a)||
                    general.ExpectedStroke((site+1)%7,.5,line)!=0||general.ExpectedStroke(site,1,back)!=0||
                    general.ExpectedStroke(site,.5,new StrokeShape())!=general.Expected(site,.5))
                    throw new Exception("Temas biçimi yanlış bölgeye veya kişiye geçti");
                regions++;
            }
            Check(regions==7&&PathSeries(ContactLearning.Face,1).Paths==null,
                "Aynı hızda düz ve geri dönen temas yedi bölgede deneyimle ayrışıyor, yüz hareketine taşınmıyor");

            var uniform=new ContactLearning();var runs=new ContactLearning();var linked=new ContactLearning();
            for(int i=0;i<80;i++){
                bool high=i%2==0;
                uniform.LearnStroke(HeadCue,.5,high?.6:-.6,1,line);
                runs.LearnStroke(HeadCue,.5,i<40?.6:-.6,1,i<40?line:back);
                linked.LearnStroke(HeadCue,high?.48:.52,high?.6:-.6,1,high?line:back);
            }
            Check(new[]{uniform,runs,linked,PathSeries(HeadCue,1,6)}.All(m=>m.Valid()&&
                m.ExpectedStroke(HeadCue,.5,line)==m.Expected(HeadCue,.5)&&
                m.ExpectedStroke(HeadCue,.5,back)==m.Expected(HeadCue,.5)),
                "Tek biçim, tek geçiş, hızla tam örtüşme ve iki karşılaştırma bağlantıyı doğrulamıyor");

            var change=PathSeries(HeadCue,1,80);
            var field=change.Paths[HeadCue].Fields[2];
            change.LearnStroke(HeadCue,.5,-.7,1,line);
            bool isolated=field.Scale.Discount==0&&change.ExpectedStroke(HeadCue,.5,line)>.25;
            for(int j=1;j<4;j++)change.LearnStroke(HeadCue,.5,j%2==0?-.7:.7,1,j%2==0?line:back);
            bool persistent=field.Scale.Discount>.85&&Math.Abs(change.ExpectedStroke(HeadCue,.5,line))<.1;
            for(int j=4;j<20;j++)change.LearnStroke(HeadCue,.5,j%2==0?-.7:.7,1,j%2==0?line:back);
            Check(isolated&&persistent&&change.Valid()&&field.Scale.Discount<.1&&
                change.ExpectedStroke(HeadCue,.5,line)<-.25&&change.ExpectedStroke(HeadCue,.5,back)>.25,
                "Tek ters sonuç hızlı baskı yaratmıyor, süren hatada katkı azalıyor ve yeni ilişkiyle geri geliyor");

            var varied=new ContactLearning();
            for(int j=0;j<90;j++)varied.LearnStroke(HeadCue,.5,j%2==0?.72:-.72,1,MeasuredShape(j%2==0?.86:.14));
            bool within=Near(varied.ExpectedStroke(HeadCue,.5,back),varied.ExpectedStroke(HeadCue,.5,MeasuredShape(.14)))&&
                Near(varied.ExpectedStroke(HeadCue,.5,line),varied.ExpectedStroke(HeadCue,.5,MeasuredShape(.86)));
            double straight=varied.ExpectedStroke(HeadCue,.5,line),curved=varied.ExpectedStroke(HeadCue,.5,back);
            double mid=varied.ExpectedStroke(HeadCue,.5,MeasuredShape(.5));
            bool unseen=within&&straight>.50&&curved<-.50&&Near(mid,.5*(straight+curved));
            for(int j=0;j<200;j++)varied.LearnStroke(HeadCue,.5,j%2==0?-.72:.72,1,MeasuredShape(j%2==0?.86:.14));
            Check(unseen&&varied.Valid()&&varied.ExpectedStroke(HeadCue,.5,line)<-.45&&
                varied.ExpectedStroke(HeadCue,.5,back)>.45,
                "Görülmemiş ara biçimde kestirim sürekli, uçlar deneyim aralığında kalıyor ve değişen ilişki öğreniliyor");
            PathInputChecks();
            PathRecordChecks(dir);
        }

        static double PathSignal(Bird b,bool straight,int hz,double size,int copies,int breakAt=0){
            var s=b.Attention;s.Clear();b.Stress=.4;
            double answer=0,start=b.Time+5;
            for(int i=0;i<=hz*2.25;i++){
                double t=i/(double)hz,a=Math.Max(0,Math.Min(.5,t-.25));
                double distance=(straight?a:Math.Min(a,.5-a))*1.2;
                var pos=new Point(.6*size*distance,.8*size*distance);
                double now=start+t;SetAuditoryTime(b,now);
                bool active=t>.25&&t<=.75;
                if(breakAt==1&&t==.5)active=false;
                var site=active?ContactSite.Head:ContactSite.None;
                if(t>=1)b.Stress=straight?.38:.42;
                for(int j=0;j<copies;j++){
                    s.Touch.Sample(pos,breakAt==2&&t>=.5?size*2:size,active?0:1,site,now);
                    s.BodySense.Sample(b,now,true,true);
                }
                if(i==hz*3/4||i==hz*3/4+1){
                    double tone=s.BodySense.Tone(now);
                    double z=tone+(s.BodySense.Tone(now+.1)-tone)/(1-Math.Exp(-.1/1.7));
                    double signal=.5*Math.Log((1+z)/(1-z))/s.Touch.Pressure(now);
                    var m=b.Mind.Senses.Contact;
                    if(i==hz*3/4&&breakAt==0&&!Near(signal,m.Expected(HeadCue,.5)))
                        throw new Exception("Süren geçiş tamamlanmış yol sanıldı");
                    answer=signal;
                }
            }
            return answer;
        }
        static void PathInputChecks(){
            var one=Fresh();var many=Fresh();
            double error=0;
            for(int j=0;j<84;j++){
                bool straight=j%2==0;
                double a=PathSignal(one,straight,20,127,1),b=PathSignal(many,straight,80,183,5);
                if(j>=40){
                    if(a*(straight?1:-1)<.45||b*(straight?1:-1)<.45)
                        throw new Exception("Biten dokunuşun izi eksik "+j+" / "+a+" / "+b);
                    error=Math.Max(error,Math.Abs(a-b));
                }
            }
            var first=one.Mind.Senses.Contact;var other=many.Mind.Senses.Contact;
            Check(error<1e-6&&first.Episodes.Sum()==84&&other.Episodes.Sum()==84&&first.Valid()&&other.Valid()&&
                Near(first.Paths[HeadCue].Fields[2].Upper.Evidence,other.Paths[HeadCue].Fields[2].Upper.Evidence)&&
                one.Seed==77&&many.Seed==77&&one.Action==Act.Bakiniyor&&many.Action==Act.Bakiniyor,
                "Açık geçiş erken sınıflanmıyor, 20 ve 80 Hz ile beş tekrar aynı 84 sonuçta aynı beklentiyi üretiyor");
            var interrupted=Fresh();var resized=Fresh();
            PathSignal(interrupted,false,40,120,1,1);PathSignal(resized,true,40,120,1,2);
            var bad=new StrokeShape(0,.01,.02);
            Check(interrupted.Mind.Senses.Contact.Paths==null&&resized.Mind.Senses.Contact.Paths==null&&
                bad.Quality==0&&new StrokeShape(1,0,0).Quality==0&&new StrokeShape(double.NaN,1,0).Quality==0&&
                new StrokeShape(.9,1,.1).Quality<1,
                "Bölgeden çıkıp dönme, ölçek geçişi ve çözülemeyen kısa yol tek bir eğri oluşturmuyor");
        }
        static void PathRecordChecks(string dir){
            var b=Fresh();var m=b.Mind.Senses.Contact=PathSeries(HeadCue,1);
            var p=new Person{Contact=PathSeries(HeadCue,-1)};b.People.Add(p);
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            var read=copy.Mind.Senses.Contact;var f=read.Paths[HeadCue].Fields[2];
            double before=f.Lower.Evidence;
            for(int i=0;i<100;i++)read.ExpectedStroke(HeadCue,.5,MeasuredShape(i*.01),copy.People.Single().Contact);
            Check(read.Valid()&&f.Lower.Evidence==before&&read.ExpectedStroke(HeadCue,.5,MeasuredShape(.8))==
                m.ExpectedStroke(HeadCue,.5,MeasuredShape(.8))&&copy.People.Single().Contact.ExpectedStroke(HeadCue,.5,MeasuredShape(1))<-.55,
                "Yol momentleri ve kişisel karşılaştırmalar kayıttan dönüyor, okuma kanıt üretmiyor");
            double c=f.ShapeValue;f.ShapeValue=1;bool invalid=!read.Valid();f.ShapeValue=c;
            f.Minimum=.9;invalid&=!read.Valid();f.Minimum=0;
            var scale=f.Scale;f.Scale=null;invalid&=!read.Valid();f.Scale=scale;
            f.Lower.GapSecond=double.NaN;invalid&=!read.Valid();read.Paths=new ContactPath[1];
            Check(invalid&&!read.Valid(),"Geçersiz ilişki, aralık, hata kaydı ve eksik bölge dizisi reddediliyor");
            m.Paths=null;double expected=m.Expected(HeadCue,.5);
            store.Save(b);var old=Store.Read(store.FileName).Mind.Senses.Contact;
            bool original=old.Paths==null&&old.ExpectedStroke(HeadCue,.5,MeasuredShape(1))==expected;
            old.LearnStroke(HeadCue,.5,.5,1,MeasuredShape(1));
            Check(original&&old.Valid()&&old.Paths[HeadCue].Fields[2].Upper==null&&
                old.Paths[HeadCue].Fields[2].Lower==null,"Eski hız belleği korunuyor, geçmiş için dokunuş biçimi uydurulmuyor");
        }
    }
}
