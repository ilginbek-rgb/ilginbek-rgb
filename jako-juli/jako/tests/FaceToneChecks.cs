using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // The camera supplies identical half-second observations to each
        // body clock. Only the timing and number of extra reads change.
        static double[] FaceValueSeries(int hz,string mode,int sign,double origin,bool repeats){
            var b=Fresh();var s=b.Attention.BodySense;var m=b.Mind.Senses.Contact;
            int ch=ContactLearning.Face;
            var p=new Person();var q=new Person();b.People.Add(p);b.People.Add(q);
            if(mode!="outcome")for(int i=0;i<24;i++)for(int j=0;j<2;j++){
                if(mode=="identity"){
                    p.Contact.Learn(ch,j,sign*.8,1);q.Contact.Learn(ch,j,-sign*.8,1);
                }else m.Learn(ch,j,(mode=="speed"&&j==1?-sign:sign)*.8,1);
            }
            var z=new double[61];
            for(int i=0;i<=6*hz;i++){
                double t=i/(double)hz,now=origin+t;At(b,now);
                double frame=(2*i/hz)*.5;
                bool visible=mode!="arrival"||frame>=1&&frame<3;
                b.PersonSeen=visible;b.VisiblePerson=mode=="identity"?(frame<2?p:q):null;
                b.FaceArea=visible?.06:0;
                b.FaceX=mode=="speed"&&frame>=1?(frame%1==0?.4:-.4):0;
                b.Stress=mode=="outcome"&&t>=3?.28-sign*.06:.28;
                var v=new FaceObservation(1000+frame,visible?1:0,visible?1:0);
                s.Sample(b,now,true,true,v);
                if(repeats){
                    s.Tone(now+.19);s.Tone(now+.01);s.Sample(b,now,true,true,v);
                }
                if(i%(hz/10)==0)z[i/(hz/10)]=s.Tone(now);
            }
            if(b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0||!m.Valid())
                throw new Exception("Yüz değeri seçimi veya belleğin geçerliliğini değiştirdi");
            return z;
        }

        static void FaceToneChecks(){
            int cases=0,reads=0,mixed=0;double worst=0;
            foreach(string mode in new[]{"arrival","outcome","identity","speed"})
            foreach(double origin in new[]{100.0,86400.3,2209032000.0}){
                var fine=FaceValueSeries(1000,mode,1,origin,false);
                foreach(int hz in new[]{10,20,30,40,60,80,100,120,240}){
                    var series=FaceValueSeries(hz,mode,1,origin,false);
                    var opposed=FaceValueSeries(hz,mode,-1,origin,true);
                    if(!series.SequenceEqual(FaceValueSeries(hz,mode,1,origin,true)))
                        throw new Exception("Ara okumalar yüz beklentisini pekiştirdi");
                    for(int i=0;i<series.Length;i++){
                        worst=Math.Max(worst,Math.Abs(series[i]-fine[i]));
                        if(!Near(series[i],-opposed[i]))throw new Exception("Karşıt yüz değerleri karıştı");
                    }
                    int edge=mode=="outcome"?40:10;
                    if((mode=="arrival"||mode=="outcome")&&(series[edge]!=0||series[edge+1]<=0)||
                        mode=="identity"&&!(series[20]>0&&series[40]<0)||
                        mode=="speed"&&!(series[10]>series[20]&&series[40]<0))
                        throw new Exception("Yüz değeri zamanlaması "+mode);
                    cases++;
                }
            }
            Console.WriteLine("    Yüz değeri · {0} geçmiş · en büyük fark {1:E3}",cases,worst);
            Check(cases==108&&worst<1e-8,
                "Görünüm, yeni öğrenme, kişi ve hız değişimi geçmiş aralığa yayılmıyor, karşıt işaretler korunuyor");

            int face=ContactLearning.Face;
            foreach(string loss in new[]{"absent","group","invalid","anonymous","other"})
            foreach(int sign in new[]{-1,1}){
                var b=Fresh();var s=b.Attention.BodySense;var p=new Person();var q=new Person();
                b.People.Add(p);b.People.Add(q);
                for(int i=0;i<24;i++){
                    p.Contact.Learn(face,0,sign*.8,1);q.Contact.Learn(face,0,-sign*.8,1);
                }
                b.VisiblePerson=p;b.PersonSeen=true;b.FaceArea=.06;At(b,100);s.Sample(b,100,true);
                double target=Math.Tanh(.55*b.Mind.Senses.Contact.Expected(face,0,p.Contact));
                double before=target*(1-Math.Exp(-.25/1.7));
                if(!Near(s.Tone(100.25),before)||s.Tone(100)!=0)throw new Exception("İlk yüz aralığı kayıp");
                b.VisiblePerson=loss=="other"?q:loss=="invalid"?p:null;
                b.PersonSeen=loss!="absent";if(loss=="invalid")b.FaceX=Double.NaN;
                At(b,100.25);s.Sample(b,100.25,true,true,new FaceObservation(100.25,loss=="group"?2:b.PersonSeen?1:0));
                double next=loss=="other"?-target:0;
                foreach(double dt in new[]{.4,.001,.125,.275,0}){
                    double expected=next+(before-next)*Math.Exp(-dt/1.7);
                    if(!Near(s.Tone(100.25+dt),expected))throw new Exception("Eski yüzün beklentisi sürdü "+loss);
                    reads++;
                }
                if(s.Tone(100.651)!=0||s.Tone(100.249)!=0||s.Tone(Double.NaN)!=0)
                    throw new Exception("Geçersiz zaman eski değeri okudu");
                s.Sample(b,100.3,false);
                if(s.Tone(100.35)!=0)throw new Exception("Kesintiden eski yüz değeri sızdı");
            }
            Check(reads==50,"Yüz kaybı, grup, bozuk konum ve kişi geçişinde 50 ara okuma analitik eğriyle eşleşiyor");

            foreach(int hz in new[]{10,30,120})foreach(int faceSign in new[]{-1,0,1})foreach(int touchSign in new[]{-1,1}){
                var b=Fresh();var m=b.Mind.Senses.Contact;
                for(int i=0;i<24;i++)for(int j=0;j<2;j++){
                    m.Learn(face,j,faceSign*.8,1);m.Learn(HeadCue,j,touchSign*.8,1);
                }
                double predicted=0,head=m.Expected(HeadCue,0),visual=.55*m.Expected(face,0);
                for(int i=0;i<=2*hz;i++){
                    double t=i/(double)hz,now=100+t;
                    b.PersonSeen=t>=1&&t<1.5;b.FaceArea=b.PersonSeen?.06:0;
                    RegionalSample(b,t,t*30,t<.5?ContactSite.None:ContactSite.Head);
                    double force=b.Attention.Touch.Pressure(ContactSite.Head,now);
                    double v=i>hz&&i<=hz*3/2?visual:0;
                    predicted+=(Math.Tanh(force*head+v)-predicted)*(1-Math.Exp(-1.0/(hz*1.7)));
                    if(!Near(b.Attention.BodySense.Tone(now),predicted))throw new Exception("Görünüm temasın zamanını kaydırdı");
                }
                mixed++;
            }
            Check(mixed==18,"18 eşzamanlı geçişte yeni yüz beklerken ölçülen deri teması kendi aralığında kalıyor");
            IrregularFaceToneChecks();
        }

        static void IrregularFaceToneChecks(){
            var random=new Random(516);int total=0;double worst=0;
            foreach(double origin in new[]{100.0,86400.3,2209032000.0})
            for(int trial=0;trial<64;trial++){
                var b=Fresh();var s=b.Attention.BodySense;var m=b.Mind.Senses.Contact;
                var p=new Person();var q=new Person();b.People.Add(p);b.People.Add(q);
                int ch=ContactLearning.Face;
                for(int i=0;i<18;i++){
                    p.Contact.Learn(ch,0,.8,1);q.Contact.Learn(ch,0,-.6,1);
                }
                double start=origin,expected=0;
                for(int frame=0;frame<32;frame++){
                    double end=start+.08+.59*random.NextDouble();
                    int n=(frame+trial)%4;
                    b.PersonSeen=n!=0;b.VisiblePerson=n==1?p:n==2?q:null;
                    b.FaceArea=b.PersonSeen?.05:0;
                    var view=new FaceObservation(start,n==3?2:b.PersonSeen?1:0,frame);
                    double target=n==1||n==2?Math.Tanh(.55*m.Expected(ch,0,b.VisiblePerson.Contact)):0;
                    // Only one real camera observation. Vary how many body
                    // ticks occur before the next frame, including held views.
                    int steps=2+random.Next(14);
                    for(int j=0;j<steps;j++){
                        double now=start+(end-start)*j/steps;
                        At(b,now);s.Sample(b,now,true,false,view);
                        double read=start+(end-start)*(j+.5)/steps;
                        double exact=target+(expected-target)*Math.Exp(-(read-start)/1.7);
                        worst=Math.Max(worst,Math.Abs(s.Tone(read)-exact));total++;
                    }
                    expected=target+(expected-target)*Math.Exp(-(end-start)/1.7);start=end;
                }
                if(m.Episodes.Sum()!=0)throw new Exception("Kısa yüz bölümleri ortak bir sonuç üretti");
            }
            Console.WriteLine("    Değişken yüz saati · {0} okuma · hata {1:E3}",total,worst);
            Check(total>40000&&worst<1e-10,
                "192 düzensiz geçmişte aynı kareyi tutmak kişi ve grup geçişlerindeki değer eğrisini değiştirmiyor");
        }
    }
}
