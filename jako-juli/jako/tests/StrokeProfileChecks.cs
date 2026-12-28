using System;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static WingSpanMemory OpposingStrokes(int direction,int repeats,int strokes){
            var m=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            for(int n=0;n<strokes;n++){
                bool left=n%2==1;trace.Clear();
                double height=n%3==0?64:n%3==1?100:180;
                for(int k=0;k<=32;k++){
                    double phase=k/32.0,u=direction*.34*Math.Cos(4*Math.PI*phase);
                    // Opposite turns swap which wing sets the front edge.
                    // The old quarter-turn centres are the same in both histories.
                    for(int side=0;side<2;side++){
                        bool leads=(side==0)==left;
                        double a=leads?.9+u:.16,b=leads?.17:.97-u;
                        parts[side==0?BodyProjection.LeftWing:BodyProjection.RightWing]=
                            new Rect(-height*(left?a:b),-10,height*(a+b),10);
                    }
                    for(int j=0;j<repeats;j++)
                        trace.Observe(m,parts,new Point(),height,left,n+phase*.4,phase,3,1);
                }
            }
            return m;
        }
        // Identical reach histories. Only the relation between the motor
        // signal and each measured extent changes across the two birds.
        static WingSpanMemory PitchStrokes(int sign,int repeats,int strokes){
            var m=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            for(int i=0;i<strokes;i++){
                double z=(i%2==0?1:-1),height=60+30*(i%3);
                double front=.9+.24*z,back=1.1-.18*z;
                bool left=i%4<2;trace.Clear();
                for(int side=0;side<2;side++){
                    double a=side==0?front:.15,b=side==1?back:.15;
                    parts[side==0?BodyProjection.LeftWing:BodyProjection.RightWing]=
                        new Rect(-(left?a:b)*height,-height,height*(a+b),height);
                }
                for(int k=0;k<=16;k++)for(int j=0;j<repeats;j++)
                    trace.Observe(m,parts,new Point(),height,left,i+k*.025,k/16.0,3,1,20+sign*z*12);
            }
            return m;
        }
        static WingSpanMemory RollingWings(int mode,int repeats,int beats){
            var m=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            for(int i=0;i<beats;i++){
                bool left=i%10>=5;
                double sign=left?-1:1,h=60+i%3*50;
                // Interleave aligned and oblique observations at both bearings.
                double yaw=(i%5==4?12:52)*sign;
                double active=WingTurn.Exposure(yaw);
                if(mode==1)active=0;
                if(mode==2)yaw=52*sign;
                if(mode==3)yaw=double.NaN;
                for(int k=0;k<16;k++){
                    double front=.8+.82*active,back=1.1+.44*active;
                    if(mode==5){
                        front+=.36*active*Math.Cos(k*Math.PI/4);
                        back+=.23*active*Math.Sin(k*Math.PI/4);
                    }
                    double a=h*(left?front:back),b=h*(left?back:front);
                    parts[BodyProjection.LeftWing]=new Rect(-a,-h,a,h);
                    parts[BodyProjection.RightWing]=new Rect(0,-h,b,h);
                    for(int j=0;j<repeats;j++)
                        trace.Observe(m,parts,new Point(),h,left,100+i*.32+k*.02,i+k/16.0,mode==4?1:3,1,18,yaw);
                }
            }
            return m;
        }
        static void TurnPose(WingSpanTrace trace,WingSpanMemory memory,double now,double turns,double front,
            double back=1.30,bool left=false,double yaw=0,int free=3,double pitch=15,double rate=1){
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            double h=left?160:60;
            parts[BodyProjection.LeftWing]=new Rect(-(left?front:back)*h,-h,(left?front:back)*h,h);
            parts[BodyProjection.RightWing]=new Rect(0,-h,(left?back:front)*h,h);
            trace.Observe(memory,parts,new Point(),h,left,now,turns,free,rate,pitch,yaw);
        }
        static void FinalTurnChecks(){
            int cases=0;
            foreach(bool left in new[]{false,true})for(int k=0;k<8;k++){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                double yaw=left?-12:12,weight=.8*Math.Sqrt(WingTurn.Exposure(yaw));
                for(int trip=0;trip<9;trip++){
                    double t=5*trip+1,phase=k/8.0;
                    TurnPose(trace,m,t,phase,1.48,1.64,left,yaw,rate:.8);
                    TurnPose(trace,m,t,phase,2);
                    trace.Interrupt(t-.1,true);trace.Interrupt(t+.1);
                    TurnPose(trace,m,t+.2,phase,2);
                    if((trip==0&&m.Turn!=null)||(trip>0&&!Near(m.Turn[k].Front.Mass,trip*weight)))
                        throw new Exception("Kesinti veya tekrarlanan poz uçuşu bitirdi");
                    trace.Interrupt(t+.3,true);trace.Interrupt(t+.4,true);
                    if(m.Turn==null||m.Turn.Count(c=>c!=null)!=1||m.Turn[k]==null||
                        !Near(m.Turn[k].Front.Mass,(trip+1)*weight)||!Near(m.Turn[k].Front.Mean,1.48)||
                        !Near(m.Turn[k].Back.Mean,1.64)||!m.Valid())
                        throw new Exception("Son doğrudan kanat ölçümü uçuşlar arasında kayboldu veya çoğaldı · "+k);
                    cases++;
                }
                if(m.Turn[k].Front.Trust<=0||m.Turn[k].Back.Trust<=0)
                    throw new Exception("Ayrı uçuşların aynı yöndeki açıklık farkı doğrulanmadı");
            }
            Check(cases==144,"İki yönde 144 kısa uçuşun son kanat ölçümü bir kez işleniyor, duraklama ve tekrar uçuşu bitirmiyor");

            int wraps=0;
            foreach(double early in new[]{.03125,.0625})foreach(double late in new[]{.015625,.03125,.09375})
            foreach(bool gap in new[]{false,true}){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                TurnPose(trace,m,10,1-early,1.6);
                if(gap)trace.Interrupt(10.01);
                TurnPose(trace,m,10.02,1+late,1.1);
                trace.Interrupt(10.03,true);
                var edge=m.Turn[0].Front;
                if(!Near(edge.Mass,1-8*Math.Min(early,late))||!Near(edge.Mean,early<=late?1.6:1.1)||
                    !Near(m.Turn[7].Front.Mass,8*early)||!Near(m.Turn[1].Front.Mass,8*late)||!m.Valid())
                    throw new Exception("Aynı kanat geçişinde evre sınırının iki yanı çift sayıldı");
                wraps++;
            }
            Check(wraps==12,"Çevrim sınırındaki 12 geçişte en güçlü tek ölçüm kalıyor, eşitlikte önceki ölçüm korunuyor");

            foreach(double first in new[]{.5,1.0}){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                TurnPose(trace,m,1,0,1.02,rate:first);
                trace.Interrupt(2,true);
                // Both poses are measured before either reaches this cell.
                TurnPose(trace,m,3,.96875,1.8);
                TurnPose(trace,m,4,1.96875,1.8);
                trace.Interrupt(5,true);
                var cell=m.Turn[0].Front;
                if(!Near(cell.Mass,first+1.5)||!Near(cell.Advantage,0)||(cell.Checks>0)!=(first==1)||!m.Valid())
                    throw new Exception("Bekleyen ölçüm daha sonra öğrenilen açıklıkla puanlandı");
            }
            Check(true,"Ardışık iki yaklaşım ayrı kalıyor, değerlendirme ölçüm anındaki tahmini ve kanıt miktarını kullanıyor");

            var sparse=new WingSpanMemory();var clock=new WingSpanTrace();
            TurnPose(clock,sparse,1,.96875,1.3);
            TurnPose(clock,sparse,2,1.015625,1.5);
            TurnPose(clock,sparse,3,.375,2); // older phase, delivered later
            TurnPose(clock,sparse,4,4.03125,1.7);
            clock.Interrupt(5,true);
            Check(sparse.Valid()&&sparse.Turn[3]==null&&Near(sparse.Turn[0].Front.Mass,.875+.75)&&
                Near(sparse.Turn[0].Front.Mean,(.875*1.5+.75*1.7)/(.875+.75)),
                "Geriye giden faz ve atlanan çırpışlar ölçüm eklemiyor, iki ayrı sınırın en yakın pozları korunuyor");

            var old=new WingSpanMemory();var other=new WingSpanMemory();var interrupted=new WingSpanTrace();
            TurnPose(interrupted,old,1,.98,1.2);
            TurnPose(interrupted,old,2,1.25,1.2,yaw:double.NaN);
            interrupted.Clear();interrupted.Interrupt(3,true);
            TurnPose(interrupted,old,4,.12,1.4,free:1);
            TurnPose(interrupted,other,4.01,.13,1.4,free:1);
            TurnPose(interrupted,other,5,.25,1.4,pitch:double.NaN);
            TurnPose(interrupted,other,6,.375,1.4,free:2);
            interrupted.Interrupt(7,true);
            Check(old.Turn!=null&&old.Turn.Count(c=>c!=null)==1&&Near(old.Turn[7].Front.Mass,.16)&&
                other.Turn==null&&other.Evidence.All(v=>v==0),
                "Sıfırlama, başka bellek, eksik açı ve tek kanat yeni dönüş veya ortak geçmiş oluşturmuyor");
        }
        static void TurnContrastChecks(string dir){
            var m=new WingSpanMemory();var trace=new WingSpanTrace();
            double[] yaw={10,17,26,34,41};
            for(int i=0;i<80;i++){
                double angle=yaw[i%yaw.Length],x=WingTurn.Exposure(angle);
                bool left=i%2==0;
                TurnPose(trace,m,i+.3,.25,1.02+.8*x-.15,1.30-.12*x,left,left?-angle:angle);
                trace.Interrupt(i+.5,true);
            }
            var cell=m.Turn[2];
            double error=0;
            foreach(double angle in new[]{12,15,20,23,27,30,39,42}){
                double x=WingTurn.Exposure(angle),required=Math.Max(0,.8*x-.15);
                error+=Math.Abs(required-cell.Allowance(true,x))+Math.Abs(cell.Allowance(false,x));
            }
            Check(m.Valid()&&error<.06&&cell.Allowance(true,0)==0&&Near(cell.Allowance(true,1),cell.Allowance(true,cell.Peak)),
                "Sekiz yeni gövde açısında faz payının yetmediği ön kenar öğreniliyor, arka kenara taşınmıyor");
            var fit=cell.Contrast;
            var constant=new WingSpanMemory();trace=new WingSpanTrace();
            for(int i=0;i<32;i++){
                for(int j=0;j<4;j++)TurnPose(trace,constant,i+.3,.25,1.22+.1*Math.Sin(i),yaw:17);
                trace.Interrupt(i+.5,true);
            }
            var flat=constant.Turn[2].Contrast;
            Check(fit.Front.Checks>0&&fit.Back.Checks==0&&constant.Valid()&&flat.Spread==0&&flat.Front.Checks==0&&
                flat.Front.Trust==0&&flat.Front.Mass==constant.Turn[2].Front.Mass,
                "Sabit açıda değişen açıklık ve yinelenen pozlar açı farkına kanıt sayılmıyor");

            var bird=Fresh();bird.Mind.Travel.Motor.Wings=m;
            var store=new Store(System.IO.Path.Combine(dir,"turn-contrast"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            var xml=XDocument.Load(store.FileName);xml.Descendants("Wings").Descendants("Contrast").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            double e=WingTurn.Exposure(12);
            var current=copy.Turn[2];var old=legacy.Turn[2];
            Check(copy.Valid()&&legacy.Valid()&&old.Contrast==null&&Near(current.Allowance(true,e),cell.Allowance(true,e))&&
                Near(old.Allowance(true,e),cell.Front.Trust*cell.FrontSum/(cell.Power+.25)*e)&&
                current.Allowance(true,e)>old.Allowance(true,e)+.15,
                "İşaretli açıklık hataları yükleniyor, eski kayıt ilk yeni ölçüme dek eski kestirimini koruyor");
            trace=new WingSpanTrace();TurnPose(trace,legacy,1,.25,1.38,yaw:12);trace.Interrupt(1.1,true);
            Check(legacy.Valid()&&Near(old.Contrast.Front.Mass,Math.Sqrt(e))&&old.Contrast.Front.Checks==0&&
                old.Contrast.Spread==0&&old.Contrast.FrontCross==0,
                "Önceki dönüşlerden eksik açı farkı veya tahmin başarısı türetilmiyor");

            var pending=new WingTurn.Sample{Exposure=e,Credit=.6,ExpectedFront=1.02,ExpectedBack=1.30,
                ActualFront=1.07,ActualBack=1.30};
            cell.Predict(ref pending);
            var other=pending;other.ActualFront=1.65;cell.Learn(other);
            double a=.05-pending.BaseFront,b=.05-pending.ProposalFront,r=pending.Credit/12;
            double expected=(1-r)*fit.Front.Advantage+r*(a*a-b*b)/(a*a+b*b+.02*.02);
            cell.Learn(pending);
            Check(m.Valid()&&pending.ProposalFront>pending.BaseFront&&Near(fit.Front.Advantage,expected),
                "Bekleyen ölçüm araya başka öğrenme girse bile yakalandığı andaki iki öngörüyle puanlanıyor");
            var invalid=current.Contrast;double peak=invalid.Peak,mean=invalid.Back.Mean;
            invalid.Peak=1;bool rejected=!copy.Valid();invalid.Peak=peak;
            invalid.Back.Mean=-4.1;rejected&=!copy.Valid();invalid.Back.Mean=mean;
            invalid.FrontCross=double.NaN;
            Check(rejected&&!copy.Valid(),"Ölçülmeyen açıklık, sınır dışı işaretli hata ve bozuk ortak değişim reddediliyor");
        }

        static void TurnStrokeChecks(string dir){
            var m=RollingWings(0,1,65);
            var repeated=RollingWings(0,5,65);
            var level=RollingWings(1,1,65);
            var initial=RollingWings(0,1,6);
            var settled=RollingWings(0,1,7);
            // Each isolated oblique beat includes an exact opening and
            // a half-weight approach (15/16) to the next phase-zero crossing.
            // The approach is still pending at beat 6. Check before and
            // after it settles, and again after the mass cap takes effect.
            double credit=Math.Sqrt(WingTurn.Exposure(12));
            Check(m.Valid()&&repeated.Valid()&&m.Turn!=null&&
                m.Turn.Zip(repeated.Turn,(a,b)=>a.Power==b.Power&&a.FrontSum==b.FrontSum&&
                    a.BackSum==b.BackSum&&a.Front.Trust==b.Front.Trust&&a.Back.Checks==b.Back.Checks).All(x=>x)&&
                initial.Valid()&&settled.Valid()&&initial.Turn.All(c=>Near(c.Front.Mass,credit))&&
                Enumerable.Range(0,8).All(i=>Near(settled.Turn[i].Front.Mass,(i==0?1.5:1)*credit)&&
                    Near(m.Turn[i].Front.Mass,Math.Min(12,(i==0?18:12)*credit))),
                "Her fiziksel kanat geçişinde en çok bir açı örneği sayılıyor, tekrarlar güveni artırmıyor");
            Check(level.Valid()&&level.Turn.All(c=>c.Front.Trust==0&&c.Back.Trust==0)&&
                initial.Turn.All(c=>c.Front.Trust==0&&c.Back.Trust==0),
                "Ek açıklık göstermeyen dönüşler ve ilk örnekler fazladan alan ayırmıyor");
            Check(RollingWings(2,1,24).Turn==null&&RollingWings(3,1,24).Turn==null&&RollingWings(4,1,24).Turn==null,
                "Sabit uçuş doğrultusu, eksik yön ve tek serbest kanat dönüş ölçümü oluşturmuyor");
            var body=new Rect(-.12,-1,.24,1);var prior=new Rect(-1.18,-1,2.08,1);
            var mirrored=new Rect(-.90,-1,2.08,1);int checks=0;
            for(int i=0;i<32;i++){
                double phase=(i+.5)/32;
                var baseline=m.Envelope(body,prior,false,phase,0,18);
                var trained=m.Envelope(body,prior,false,phase,0,18,14);
                var mirror=m.Envelope(body,mirrored,true,phase+1,0,18,-14);
                var reverse=m.Envelope(body,prior,false,phase,0,18,-14);
                var a=m.Envelope(body,prior,false,phase,0,18,-1e-6);
                var b=m.Envelope(body,prior,false,phase,0,18,1e-6);
                if(!trained.Contains(baseline)||trained.Right<baseline.Right+.1||
                    !Near(trained.Right,-mirror.Left)||!Near(-trained.Left,mirror.Right)||
                    !Near(trained.Right-baseline.Right,baseline.Left-reverse.Left)||
                    Math.Abs(a.Right-b.Right)>1e-6||Math.Abs(a.Left-b.Left)>1e-6||
                    m.Envelope(body,prior,false,phase,0,18,52)!=baseline||
                    m.Envelope(body,prior,false,phase,1,18,14)!=m.Envelope(body,prior,false,phase,1,18))
                    throw new Exception("Dönüş izdüşümünde yön, sınır, süreklilik veya iniş koşulu değişti");
                checks++;
            }
            Check(checks==32,"32 yeni evrede öğrenilen dönüş payı iki yönde simetrik, önden görünümde kesintisiz ve kapanışta sıfır");
            var bird=Fresh();bird.Mind.Travel.Motor.Wings=m;
            var store=new Store(System.IO.Path.Combine(dir,"turn-stroke"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            var xml=XDocument.Load(store.FileName);xml.Descendants("Wings").Elements("Turn").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            Check(copy.Valid()&&legacy.Valid()&&legacy.Turn==null&&
                Near(copy.Envelope(body,prior,false,.2,0,18,14).Right,m.Envelope(body,prior,false,.2,0,18,14).Right)&&
                Near(legacy.Envelope(body,prior,false,.2,0,18,14).Right,m.Envelope(body,prior,false,.2,0,18).Right),
                "Kanat dönüş belleği korunuyor, eski kayda deneyim eklenmiyor");
            var cell=copy.Turn[0];double peak=cell.Peak,power=cell.Power;
            cell.Peak=0;bool invalid=!copy.Valid();cell.Peak=peak;
            cell.Power=cell.Front.Mass+1;invalid&=!copy.Valid();cell.Power=power;
            cell.BackSum=double.NaN;invalid&=!copy.Valid();
            copy.Turn=new WingTurn[7];
            Check(invalid&&!copy.Valid(),"Dönüş belleğinde geçersiz açı, kanıttan fazla ağırlık, bozuk ölçüm ve eksik evre reddediliyor");
        }

        static void PitchStrokeChecks(string dir){
            var m=PitchStrokes(1,1,30);var reverse=PitchStrokes(-1,1,30);
            var fixedAngle=PitchStrokes(0,1,30);var copies=PitchStrokes(1,6,30);
            var start=PitchStrokes(1,1,3);
            Check(m.Valid()&&reverse.Valid()&&start.Postures.All(c=>c.Front.Checks==0&&c.Back.Trust==0)&&
                fixedAngle.Postures.All(c=>c.Spread==0&&c.Front.Trust==0&&c.Back.Trust==0)&&
                m.Postures.Zip(copies.Postures,(a,b)=>a.Pitch==b.Pitch&&a.FrontCross==b.FrontCross&&
                    a.BackCross==b.BackCross&&a.Front.Trust==b.Front.Trust&&a.Back.Checks==b.Back.Checks).All(x=>x),
                "Sabit eğim, ilk ölçümler ve aynı pozun yinelenmesi fazladan güven kazandırmıyor");
            int tested=0;
            foreach(bool left in new[]{false,true})for(int i=0;i<32;i++){
                double p=(i+.3)/32;var body=new Rect(-.2,-1,.4,1);
                var prior=new Rect(-(left?.9:1.1),-1,2,1);
                var flat=m.Envelope(body,prior,left,p,0);
                if(flat!=reverse.Envelope(body,prior,left,p,0)||flat!=fixedAngle.Envelope(body,prior,left,p,0,28)||
                    flat!=m.Envelope(body,prior,left,p,0,91)||m.Envelope(body,prior,left,p,1,12)!=reverse.Envelope(body,prior,left,p,1,28))
                    throw new Exception("Eksik eğim, değişmeyen eğim veya kapalı kanat tahmini değişti");
                var a=m.Envelope(body,prior,left,p,0,28);
                var b=reverse.Envelope(body,prior,left,p,0,28);
                var d=m.Envelope(body,prior,left,p+1,0,12);
                if(!a.Contains(body)||!b.Contains(body)||!Near(d.Left,b.Left)||!Near(d.Right,b.Right))
                    throw new Exception("Dönem sınırı veya gövde payı bozuldu");
                if((left?-1:1)*(a.Right-b.Right)>.16&&(left?-1:1)*(a.Left-b.Left)>.16)tested++;
            }
            Check(tested==64,"Aynı kanat evresinde ilk kez ölçülen gövde eğimi iki yönde de geçmiş ilişkiye göre farklı sınır öngörüyor");
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,100.0}){
                var missing=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(new Rect(-90,-30,180,25),BodyProjection.PartCount).ToArray();
                trace.Observe(missing,parts,new Point(),100,false,100,.10,3,1,bad);
                trace.Observe(missing,parts,new Point(),100,false,100.02,.15,3,1,20);
                if(missing.Profile==null||missing.Postures!=null)throw new Exception("Geçersiz eğim öğrenildi");
            }
            var bird=Fresh();bird.Mind.Travel.Motor.Wings=m;
            var store=new Store(System.IO.Path.Combine(dir,"pitch"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Wings").Elements("Postures").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            Check(copy.Valid()&&copy.Postures.Zip(m.Postures,(a,b)=>a.Spread==b.Spread&&a.Pitch==b.Pitch&&
                a.FrontCross==b.FrontCross&&a.BackCross==b.BackCross&&a.Back.Trust==b.Back.Trust).All(x=>x)&&
                legacy.Valid()&&legacy.Postures==null&&legacy.Profile[2].Mean==m.Profile[2].Mean,
                "Gövde ve kanat ölçümleri kayda dönüyor, eksik açıdan veya eski kayıttan ilişki üretilmiyor");
            copy.Postures[1].FrontCross=900;
            Check(!copy.Valid(),"Ölçülen eğim ve kanat çeşitliliğiyle bağdaşmayan kovaryans reddediliyor");
        }

        static void SparseStrokeBoundaryChecks(){
            int paths=0;
            foreach(bool mid in new[]{true,false})foreach(bool reverse in new[]{true,false})
            foreach(bool facing in new[]{true,false})for(int i=0;i<8;i++){
                // A sample exactly at the start has already been processed
                // by the preceding crossing. A sample at the end is current.
                if(reverse&&i==0)continue;
                double centre=mid?.3125:.25,scale=mid?2:1,near=i/128.0;
                Func<double,bool,double[]> read=(distance,farPitch)=>{
                    var m=new WingSpanMemory();var trace=new WingSpanTrace();
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    for(int j=0;j<2;j++){
                        bool far=(j==0)!=reverse;
                        double turn=centre+(j==0?-1:1)*(far?distance:near)/scale;
                        double width=far?1.4:.8;
                        parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=
                            new Rect(facing?-width*100:-60,-10,(width+.6)*100,10);
                        double pitch=far?(farPitch?40:double.NaN):15;
                        double time=100+turn/3.65;
                        trace.Observe(m,parts,new Point(),100,facing,time,turn,3,1,pitch);
                        trace.Observe(m,parts,new Point(),100,facing,time,turn,3,1,-45);
                    }
                    var cells=mid?m.Midpoints:m.Profile;
                    var pose=m.Postures==null?null:m.Postures[mid?5:4];
                    if(!m.Valid()||!Near(cells[2].Mass,cells[10].Mass)||cells[2].Mass>1||
                        !Near(cells[10].Mean,.6)||pose!=null&&!Near(pose.Front.Mass,cells[2].Mass))
                        throw new Exception("Tek kanat geçişinin ölçüm ağırlıkları ayrıldı");
                    return new[]{cells[2].Mass,cells[2].Mean,pose==null?0:pose.Pitch};
                };
                var a=read(.125-1e-8,true);var b=read(.125+1e-8,true);
                var sparse=read(.125+1e-8,false);var both=read(.09375,false);
                if(a.Zip(b,(x,y)=>Math.Abs(x-y)).Max()>1e-6||!Near(sparse[1],.8)||
                    !Near(sparse[2],15)||!Near(both[2],i==0?15:0))
                    throw new Exception("Ölçüm sınırında kanat açıklığı, ağırlık veya gövde eğimi kesildi");
                paths++;
            }
            Check(paths==60,"60 zaman sınırında kanat ölçümü sürekli kalıyor, tek karede ölçülen eğim korunuyor");
        }
        static void MovingEdgeChecks(){
            // Both wings change their reach. An edge can move from one
            // wing to the other between the two frames around a phase.
            int paths=0,individual=0;
            foreach(bool left in new[]{true,false})foreach(bool curved in new[]{false,true})
            foreach(bool swap in new[]{true,false})foreach(int copies in new[]{1,4})
            for(int i=0;i<16;i++){
                var trace=new WingSpanTrace();var m=new WingSpanMemory();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                double centre=1+i/16.0;
                Func<int,double,double> front=(side,t)=>1+(side==0?2*t:swap?-3*t-.01:-.36+t)-(curved?12*t*t:0);
                Func<int,double,double> back=(side,t)=>.9+(side==1?-t:swap?2*t-.02:-.24)+(curved?8*t*t:0);
                foreach(double t in new[]{-.073,-.044,-.017,.021}){
                    double h=left?70-300*t:160+300*t;
                    var feet=new Point(310+190*t,130);
                    for(int side=0;side<2;side++){
                        double f=h*front(side,t),b=h*back(side,t);
                        parts[side==0?BodyProjection.LeftWing:BodyProjection.RightWing]=
                            new Rect(feet.X-(left?f:b),50,f+b,22);
                    }
                    for(int j=0;j<copies;j++)
                        trace.Observe(m,parts,feet,h,left,100+t*.28,centre+t,3,1,18+30*t);
                }
                var edges=i%2==0?m.Profile:m.Midpoints;
                var posture=m.Postures[i];
                double product=.017*.021*(i%2==0?1:4);
                double mass=(1-64*product)/(1+Math.Pow(256*product,2));
                if(!m.Valid()||!Near(edges[i/2].Mean,1)||!Near(edges[i/2+8].Mean,.9)||
                    !Near(edges[i/2].Mass,mass)||!Near(posture.Pitch,18)||
                    !Near(posture.Front.Mean,1)||!Near(posture.Back.Mean,.9))
                    throw new Exception("İki kanadın ortak sınırı aynı evrede ölçülmedi · "+i);
                paths++;
                if(i%4!=2)continue;
                for(int side=0;side<2;side++){
                    int slot=side*4+i/4;
                    if(!Near(m.Evidence[slot],1)||!Near(m.Ahead[slot],front(side,0))||!Near(m.Behind[slot],back(side,0)))
                        throw new Exception("Kanatların ayrı erişimi değişti");
                    individual++;
                }
            }
            Check(paths==256&&individual==128,
                "256 geçişte en dıştaki kanat değişse de iki kenar aynı anda ölçülüyor, 128 tek kanat ölçümü doğrulanıyor");

            int controls=0;
            foreach(string cause in new[]{"clear","new","gap","blocked","turn","missing","change","rate","duplicate"}){
                var trace=new WingSpanTrace();var m=new WingSpanMemory();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                foreach(int n in new[]{-5,-3,-1,1}){
                    double t=n*.01;
                    if(n==-5&&cause=="new")continue;
                    if(n==-5&&cause=="rate")t=-.11;
                    bool left=n==-5&&cause=="turn";
                    double now=100+t*.3-(n==-5&&cause=="gap"?.2:0);
                    if(n==-3&&cause=="blocked")trace.Interrupt(now-.002);
                    double extent=1-100*t*t+(n==1&&cause=="change"?.05:0);
                    parts[BodyProjection.LeftWing]=new Rect(-60,-10,60+100*extent,10);
                    parts[BodyProjection.RightWing]=new Rect(-60,-10,90,10);
                    trace.Observe(m,parts,new Point(),100,left,now,.375+t,n==-5&&cause=="missing"?2:3,1);
                    if(cause=="duplicate")trace.Observe(m,parts,new Point(),100,left,now+.001,.375+t,3,1);
                }
                double expected=cause=="clear"||cause=="duplicate"?1:cause=="change"?1.015:.99;
                if(!m.Valid()||!Near(m.Profile[3].Mean,expected)||!Near(m.Ahead[1],expected))
                    throw new Exception("Kanat eğrisi ölçüm dayanağını kaybetti · "+cause);
                controls++;
            }
            Check(controls==9,"Dokuz dizide kopuk, yetersiz veya çelişkili kanat ölçümü önceki eğriyi taşımıyor");
        }
        static void WingBandChecks(){
            int paths=0,individual=0;
            foreach(bool left in new[]{false,true})foreach(bool curved in new[]{false,true})
            for(int offset=0;offset<3;offset++)for(int i=0;i<16;i++){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                double centre=2+i/16.0;
                foreach(double t in new[]{-.075,-.045,-.015,.015}){
                    var feet=new Point(310+100*t,90);
                    double height=100-300*t;
                    for(int side=0;side<2;side++)for(int j=0;j<3;j++){
                        double f=(side==0?1:.7)+(j==0?4*t:j==1?-2*t:-.06)-(curved?12*t*t:0);
                        double b=(side==0?.6:.9)+(j==1?3*t:j==2?-4*t:-.08)+(curved?8*t*t:0);
                        int k=(side==0?BodyProjection.LeftWing:BodyProjection.RightWing)+(j+offset)%3;
                        parts[k]=new Rect(feet.X-height*(left?f:b),50,height*(f+b),20);
                    }
                    trace.Observe(m,parts,feet,height,left,10+t*.5,centre+t,3,1,18);
                    // Repainting at a different width must not replace the endpoint.
                    trace.Observe(m,parts,feet,height*1.5,left,10+t*.5+.001,centre+t,3,1,24);
                }
                var e=i%2==0?m.Profile:m.Midpoints;
                double gap=.015*.015*(i%2==0?1:4);
                double credit=(1-64*gap)/(1+Math.Pow(256*gap,2));
                if(!m.Valid()||!Near(e[i/2].Mean,1)||!Near(e[8+i/2].Mean,.9)||
                    !Near(e[i/2].Mass,credit)||!Near(e[8+i/2].Mass,credit)||
                    !Near(m.Postures[i].Front.Mean,1)||!Near(m.Postures[i].Back.Mean,.9))
                    throw new Exception("Farklı telek bölgelerinin uçları tek kenar gibi öğrenildi · "+i);
                paths++;
                if(i%4!=2)continue;
                for(int side=0;side<2;side++){
                    int slot=4*side+i/4;
                    if(!Near(m.Evidence[slot],1)||!Near(m.Ahead[slot],side==0?1:.7)||
                        !Near(m.Behind[slot],side==0?.6:.9))throw new Exception("Kanat sınırı evreden koptu");
                    individual++;
                }
            }
            Check(paths==192&&individual==96,
                "192 geçişte en dıştaki telek bölgesi değişse de ölçüm tek kalıyor, 96 ayrı kanat sınırı doğrulanıyor");

            int axes=0;
            foreach(bool left in new[]{false,true})foreach(bool ahead in new[]{false,true})
            foreach(double reach in new[]{-.05,0,.05}){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                foreach(int d in new[]{-1,1}){
                    double x=100*reach+d*15;
                    var patch=new Rect(left==ahead?-x:-60,-10,60+x,10);
                    parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=patch;
                    trace.Observe(m,parts,new Point(),100,left,1+d*.01,.125+d/32.0,3,1);
                }
                double expected=Math.Max(0,reach);
                if(!m.Valid()||!Near((ahead?m.Ahead:m.Behind)[0],expected)||
                    !Near(m.Profile[ahead?1:9].Mean,expected)||!Near(m.Profile[ahead?9:1].Mean,.6))
                    throw new Exception("Gövde ekseninden erken geçen kanat kenarı");
                axes++;
            }
            Check(axes==12,"12 eksen geçişinde kanat karşı tarafa uzanmadan o yönde erişim öğrenilmiyor");

            int losses=0;
            foreach(int side in new[]{0,1})foreach(bool reset in new[]{false,true})
            for(int missing=0;missing<3;missing++){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(new Rect(-60,-10,140,10),BodyProjection.PartCount).ToArray();
                int k=(side==0?BodyProjection.LeftWing:BodyProjection.RightWing)+missing;
                parts[k]=new Rect(-60,-10,170,10);
                trace.Observe(m,parts,new Point(),100,false,1,.09375,3,1);
                parts[k]=Rect.Empty;
                trace.Observe(m,parts,new Point(),100,false,1.02,.15625,3,1,12,22);
                trace.Observe(m,parts,new Point(),100,false,1.07,.34375,3,1,12,22);
                trace.Observe(m,parts,new Point(),100,false,1.09,.40625,3,1,12,22);
                if(reset)trace.Clear();else trace.Interrupt(1.1,true);
                if(!m.Valid()||m.Profile!=null||m.Turn!=null||m.Evidence[4*side]!=0||m.Evidence[4*side+1]!=0||
                    m.Evidence[4-4*side]!=1||m.Evidence[5-4*side]!=1)
                    throw new Exception("Kaybolan telek bölgesi kısa kanat sayıldı veya sağlam ölçüm silindi");
                trace.Observe(m,parts,new Point(),100,false,1.2,.59375,3,1);
                trace.Observe(m,parts,new Point(),100,false,1.22,.65625,3,1);
                if(!m.Valid()||m.Evidence[2]!=1||m.Evidence[6]!=1||!Near(m.Profile[5].Mean,.8))
                    throw new Exception("Yeni uçuşta telek ölçümleri başlamadı");
                losses++;
            }
            Check(losses==12,"12 kayıpta eksik telek bölgesi kanadı kısaltmıyor, diğer kanat ve yeni uçuş ölçülebiliyor");
        }
        static void StrokeInterpolationChecks(){
            WingBandChecks();
            SparseStrokeBoundaryChecks();
            MovingEdgeChecks();
            // Same physical opening on two scales, sampled before and after
            // a maximum. An actual observation at the maximum follows it.
            int paths=0;
            foreach(bool middle in new[]{false,true})foreach(bool left in new[]{false,true})
            foreach(double height in new[]{55.0,170.0}){
                var memory=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                double centre=middle?.3125:.25,half=middle?1.0/32:1.0/16;
                Action<double,double> show=(turn,width)=>{
                    double front=left?.5:width,back=left?width:.5;
                    parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=
                        new Rect(-back*height,-10,(front+back)*height,10);
                    trace.Observe(memory,parts,new Point(),height,left,100+turn*.35,turn,3,1,18);
                };
                show(centre-half,1);show(centre+half,1);
                var cells=middle?memory.Midpoints:memory.Profile;
                var value=cells[2];var opposite=cells[10];
                if(!Near(value.Mass,.375)||!Near(value.Mean,1)||!Near(opposite.Mass,value.Mass)||
                    !Near(opposite.Mean,.5)||!memory.Valid())throw new Exception("Seyrek kanat örneğinin dayanağı yanlış");
                trace.Clear();show(1+centre-half,1);show(1+centre,1.4);show(1+centre,.2);
                if(!Near(value.Mass,1.375)||!Near(value.Mean,(.375+1.4)/1.375)||
                    !Near(opposite.Mean,.5)||!memory.Valid())throw new Exception("Doğrudan kanat ölçümü zayıfladı");
                paths++;
            }
            Check(paths==8,"İki ölçekte ve yönde, gerçek tepe ölçümü iki uzak çırpış pozundan daha fazla ağırlık alıyor");
            var b=Fresh();var scene=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            int count=0;double worst=0;
            for(int run=0;run<32;run++){
                var memory=new WingSpanMemory();var trace=new WingSpanTrace();var rng=new Random(640501+7919*run);
                for(int trip=0;trip<12;trip++){
                    trace.Clear();b.Duration=5+rng.Next(12);
                    for(double t=.112*b.Duration+rng.NextDouble()/25;t<.28*b.Duration;t+=(.7+.6*rng.NextDouble())/25){
                        double turns=b.Room.StrokeTurns(b,t/b.Duration);
                        double wave=.3*Math.Cos(4*Math.PI*turns);
                        scene[BodyProjection.LeftWing]=scene[BodyProjection.RightWing]=new Rect(-100*(1-wave),-10,200,10);
                        trace.Observe(memory,scene,new Point(),100,false,100+t,turns,3,1);
                    }
                }
                if(!memory.Valid())throw new Exception("Kanat belleği bozuldu");
                for(int k=0;k<8;k+=2){
                    double peak=k%4==0?.3:-.3;
                    worst=Math.Max(worst,Math.Abs(memory.Profile[k].Mean-1-peak));
                    worst=Math.Max(worst,Math.Abs(memory.Profile[k+8].Mean-1+peak));
                    count+=2;
                }
            }
            Console.WriteLine("    Seyrek kanat ölçümü · {0} uç değer, en büyük hata {1:F6}",count,worst);
            Check(count==256&&worst<.20*.3,"Düzensiz 25 Hz ölçümlerde iki kenardaki uç değerlerin hatası genliğin beşte birinden az");
        }

        // Same optical measurements and interruptions in every history.
        // Only a recorded end of flight can separate two measured flights.
        static WingSpanMemory RepeatedReach(double first,double second,int count,int copies,bool ended,bool restart=false){
            var memory=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            for(int trip=0;trip<3;trip++){
                if(restart&&trip==2)trace.Clear();
                trace.Interrupt(trip*12,ended);
                trace.Interrupt(trip*12+.1,ended);
                double h=trip==1?64:160,growth=trip==0?1:trip==1?first:second;
                int beats=trip==0?24:trip==1?5:count;
                bool left=trip==1;
                for(int k=0;k<=16*beats;k++){
                    double turn=k/16.0,now=trip*12+1+turn*.35;
                    double wave=.34*Math.Cos(4*Math.PI*turn);
                    double a=growth*(.9+wave),b=.97-wave;
                    parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=
                        new Rect(-h*(left?a:b),-10,h*(a+b),10);
                    for(int j=0;j<copies;j++)trace.Observe(memory,parts,new Point(),h,left,now,turn,3,1,11,52);
                    if(k==48)trace.Interrupt(now-.02,true);
                }
            }
            if(!memory.Valid())throw new Exception("İki uçuşun kanat belleği bozuldu");
            return memory;
        }
        static void StrokeBiasChecks(string dir){
            int checks=0;
            foreach(double scale in new[]{.85,1.15}){
                var fast=RepeatedReach(scale,scale,5,1,true);
                var gap=RepeatedReach(scale,scale,5,1,false);
                var dense=RepeatedReach(scale,scale,5,9,true);
                var reset=RepeatedReach(scale,scale,5,1,true,true);
                var reversed=RepeatedReach(scale,2-scale,5,1,true);
                var opposed=RepeatedReach(scale,2-scale,5,1,false);
                var early=RepeatedReach(scale,scale,2,1,true);
                var afterGap=RepeatedReach(scale,scale,2,1,false);
                var first=RepeatedReach(scale,scale,3,1,true);
                var old=RepeatedReach(scale,scale,3,1,false);
                double excess=0,baseExcess=0,shortage=0,baseShortage=0;
                for(int j=0;j<16;j++){
                    int slot=j/2;
                    Func<WingSpanMemory,int,StrokeExtent> at=(m,edge)=>(j%2==0?m.Profile:m.Midpoints)[slot+8*edge];
                    var cell=at(fast,0);var control=at(gap,0);
                    double truth=scale*(.9+.34*Math.Cos(4*Math.PI*j/16));
                    if(Math.Abs(cell.Mean-truth)>=.75*Math.Abs(control.Mean-truth)||
                        cell.Mass!=control.Mass||cell.Checks!=control.Checks||cell.Squares!=control.Squares||
                        cell.Mean!=at(dense,0).Mean||cell.Variance!=at(dense,0).Variance||cell.Trust!=at(dense,0).Trust||
                        !Near(at(fast,1).Mean,at(gap,1).Mean)||fast.Postures[j].Front.Mean!=gap.Postures[j].Front.Mean)
                        throw new Exception("Kanat belleğinde kenar, eğim veya bağımsız gözlem ağırlığı karıştı");
                    if(at(reset,0).Mean!=control.Mean||at(reversed,0).Mean!=at(opposed,0).Mean||
                        at(early,0).Mean!=at(afterGap,0).Mean||at(first,0).Mean==at(old,0).Mean||
                        at(first,0).Advantage!=at(old,0).Advantage||at(first,0).Loss!=at(old,0).Loss)
                        throw new Exception("Tek uçuş, ters işaret, kesinti veya aynı ölçüm kendi puanını değiştirdi");
                    // Ask about unsampled phases, without feeding them back.
                    double phase=(j+.5)/16,reach=scale*(.9+.34*Math.Cos(4*Math.PI*phase));
                    double a=fast.Forecast(true,phase,.9,11)-reach,b=gap.Forecast(true,phase,.9,11)-reach;
                    excess+=Math.Max(0,a);baseExcess+=Math.Max(0,b);
                    shortage+=Math.Max(0,-a);baseShortage+=Math.Max(0,-b);
                    checks++;
                }
                Check(scale<1?excess<baseExcess&&shortage<=baseShortage+1e-10:shortage<baseShortage,
                    scale<1?"Yeni ara evrelerde daralan kanadın fazladan alan tahmini azalıyor":
                    "Yeni ara evrelerde genişleyen kanadın eksik alan tahmini azalıyor");
            }
            Check(checks==32,"32 ölçümde iki uçuşun uyumlu sapması öğrenmeyi hızlandırıyor, tek uçuş ve zıt sapma hızlandırmıyor");
            var weak=new StrokeBias();var sample=new StrokeExtent{Mass=12,Mean=1};
            for(int trip=0;trip<2;trip++){
                for(int k=0;k<32;k++)if(weak.Retention(1,sample,3,.025)!=1)
                    throw new Exception("Zayıf örnekler tam bir çırpış sayıldı");
                weak.EndFlight();
            }
            for(int k=0;k<32;k++)weak.Retention(4,sample,3,1);
            weak.EndFlight();
            for(int k=0;k<32;k++)if(weak.Retention(20,sample,3,1)!=1)
                throw new Exception("Ana evreden ara evreye kanıt sızdı");
            Check(weak.Retention(4,sample,3,1)==1&&weak.Retention(4,sample,3,1)==1&&
                weak.Retention(4,sample,3,1)<1&&weak.Retention(4,sample,3,1)==.25,
                "Seyrek kanıt ve diğer evreler öğrenme hızını taşımıyor, tek güçlü örnek yetmiyor");
            var bird=Fresh();var wings=RepeatedReach(.85,.85,5,1,true);
            bird.Mind.Travel.Motor.Wings=wings;
            var store=new Store(System.IO.Path.Combine(dir,"stroke-bias"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            Check(copy.Valid()&&copy.Profile.Zip(wings.Profile,(a,b)=>a.Mean==b.Mean&&a.Variance==b.Variance).All(x=>x)&&
                copy.Midpoints.Zip(wings.Midpoints,(a,b)=>a.Mean==b.Mean&&a.Trust==b.Trust).All(x=>x),
                "Yeni açıklık ve saçılım kayıtla dönüyor, yarım uçuş geçici kalıyor");
        }

        // Compare both one-sided derivatives to check the phase boundaries,
        // including the seam between the last beat and the next one.
        static double CheckStrokeArcs(Func<double,double> reach,int count){
            double eps=1e-6,worst=0,range=0;
            for(int i=0;i<count;i++){
                double phase=i/(double)count,a=reach(phase),b=reach(phase+1.0/count);
                range=Math.Max(range,Math.Abs(b-a));
                double jump=Math.Abs(reach(phase+eps)-2*a+reach(phase-eps))/eps;
                worst=Math.Max(worst,jump);
                double last=a;
                for(int j=1;j<=32;j++){
                    double t=phase+j/(32.0*count),x=reach(t);
                    if(!(x>=Math.Min(a,b)-1e-10&&x<=Math.Max(a,b)+1e-10&&
                        (x-last)*(b-a)>=-1e-10&&Near(x,reach(t+1))))
                        throw new Exception("İki ölçüm arasına yeni bir kanat tepesi eklendi");
                    last=x;
                }
            }
            if(!(range>.04))throw new Exception("Çırpış değişimi kayboldu");
            return worst;
        }
        static void StrokeArcChecks(){
            double worst=0;
            foreach(var m in new[]{OpposingStrokes(1,1,24),BetweenEighths(1,16,1,24)}){
                foreach(bool front in new[]{true,false}){
                    double prior=front?.90:1.18;
                    worst=Math.Max(worst,CheckStrokeArcs(t=>m.Forecast(front,t,prior,19),16));
                }
            }
            Check(worst<.001,"64 evre sınırında ön ve arka açıklığın hızı kesintisiz, ara değerler komşu tahminlerin içinde");
            var rolling=RollingWings(5,1,100);
            var body=new Rect(-.12,-1,.24,1);var priorBox=new Rect(-1.18,-1,2.08,1);
            double bend=0;
            foreach(bool front in new[]{true,false}){
                bend=Math.Max(bend,CheckStrokeArcs(t=>{
                    var aligned=rolling.Envelope(body,priorBox,false,t,0,18,52);
                    var turned=rolling.Envelope(body,priorBox,false,t,0,18,12);
                    return front?turned.Right-aligned.Right:aligned.Left-turned.Left;
                },8));
            }
            Check(rolling.Valid()&&bend<.001,"Değişen gövde yönüyle öğrenilen ek kanat payı 16 sınırda kesintisiz, tersine dönen kenar taşmıyor");

            var high=BetweenEighths(1,16,1,24);
            Func<double,double> estimate=t=>high.Forecast(true,t,1,double.NaN);
            double start=estimate(0),end=estimate(1.0/16),full=estimate(1.0/64);
            // Only the preceding midpoint changes. Neither endpoint of
            // the interval nor the coarse fallback uses its measurement.
            high.Midpoints[7]=high.Midpoints[15]=null;
            double fallback=estimate(1.0/64);
            Check(high.Valid()&&Near(fallback,AviaryGeometry.Mix(start,end,AviaryGeometry.Smooth(0,1,.25)))&&
                Math.Abs(full-fallback)>.02,"Eksik komşu evre varken seyrek ölçüm hesabı korunuyor, eksik tepe tamamlanmıyor");
            // Hold the next coarse phase at its unrefined estimate, so
            // changing its exposure alone cannot move the slope endpoints.
            high=BetweenEighths(1,16,1,24);
            high.Profile[1]=high.Profile[9]=null;
            fallback=estimate(1.0/64);
            start=estimate(0);end=estimate(1.0/16);
            high.Profile[1]=new StrokeExtent{Mass=12,Mean=1};
            high.Profile[9]=new StrokeExtent{Mass=12,Mean=1};
            full=estimate(1.0/64);
            int checkedMasses=0;
            foreach(double mass in new[]{.5,1,1.5,2.5,3.5,4,8}){
                high.Profile[1].Mass=high.Profile[9].Mass=mass;
                if(!high.Valid()||!Near(estimate(0),start)||!Near(estimate(1.0/16),end)||
                    !Near(estimate(1.0/64),AviaryGeometry.Mix(fallback,full,AviaryGeometry.Smooth(1,4,mass)))||
                    high.Profile[1].Mass!=mass||high.Profile[1].Checks!=0)
                    throw new Exception("Komşu evrenin kanıtı yanlış uygulandı");
                checkedMasses++;
            }
            Check(checkedMasses==7&&Math.Abs(full-fallback)>.02,
                "Tek geçiş eğriye güven eklemiyor, yedi kanıt düzeyinde ara tahmin değişirken ölçüler sabit kalıyor");
        }

        static void StrokeGapChecks(){
            int cases=0;
            foreach(int offset in new[]{0,1,3,7,31,1000000})foreach(bool left in new[]{false,true})
            foreach(int free in new[]{1,2,3})foreach(double delta in new[]{-1e-8,0,1e-8})
            for(int i=0;i<16;i++){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                double gap=.45+delta,start=offset+(1+i/16.0-gap),end=start+gap;
                TurnPose(trace,m,10,start,.67,1.15,left,0,free,-12);
                TurnPose(trace,m,10.12,end,1.25,.78,left,0,free,23);
                // Repainting a nominally identical phase cannot add a second
                // measurement or replace the original end of the interval.
                TurnPose(trace,m,10.13,offset+1+i/16.0,2,2,left,0,free,41);
                if(!m.Valid())throw new Exception("Geçersiz kanat kesiti");
                if(delta>0){
                    if(m.Evidence.Any(x=>x!=0)||m.Profile!=null||m.Midpoints!=null||m.Postures!=null)
                        throw new Exception("Sınır ötesindeki pozlar birlikte öğrenildi");
                }else{
                    if(i%4==2)for(int side=0;side<2;side++){
                        int slot=4*side+i/4;
                        if(m.Evidence[slot]!=((free&(1<<side))==0?0:1))
                            throw new Exception("Tek kanat ağırlığı tam tur sayısıyla değişti");
                    }
                    if(free==3){
                        var cells=i%2==0?m.Profile:m.Midpoints;
                        if(cells==null||cells[i/2]==null||!Near(cells[i/2].Mass,1)||!Near(cells[i/2].Mean,1.25)||
                            !Near(cells[8+i/2].Mean,.78)||m.Postures==null||!Near(m.Postures[i].Pitch,23))
                            throw new Exception("Evre sınırındaki poz kayboldu · "+offset+" / "+i);
                    }else if(m.Profile!=null||m.Midpoints!=null||m.Postures!=null)
                        throw new Exception("Tek kanat ortak açıklığı değiştirdi");
                }
                cases++;
            }
            Check(cases==1728,"1.728 aralıkta 0,45 devir sınırı tam tur sayısından bağımsız, kısıtlı kanat ve tekrar ek kanıt vermiyor");
        }

        static void StrokeSupportEdges(){
            int cases=0;
            foreach(int offset in new[]{0,1,2,7,10,31,1000000})foreach(double delta in new[]{-1e-8,0,1e-8})
            for(int i=0;i<16;i++){
                double centre=1+i/16.0;
                foreach(bool closing in new[]{true,false}){
                    var m=new WingSpanMemory();var trace=new WingSpanTrace();
                    double start=closing?offset+(centre-.11):offset+centre+.2-.2;
                    double end=closing?start+.11+delta:start+.2;
                    if(!closing)start+=delta;
                    TurnPose(trace,m,5,start,.72,pitch:closing?double.NaN:9);
                    TurnPose(trace,m,5.08,end,1.15,pitch:closing?23:double.NaN);
                    var cells=i%2==0?m.Profile:m.Midpoints;
                    var value=cells==null?null:cells[i/2];
                    // Crossings belong to (start,end]. Only a direct endpoint
                    // can supply pitch if the other pose has no measurement.
                    if(!m.Valid()||(value!=null)!=(closing?delta>=0:delta<0)||
                        closing&&delta==0&&(!Near(value.Mass,1)||!Near(m.Postures[i].Pitch,23)))
                        throw new Exception("Evre sınırında başlangıç veya bitiş yanlış sayıldı");
                    cases++;
                }
                if(i%2==0)continue;
                // The distant pose is outside this midpoint's support. The
                // nearer one has zero weight exactly 1/32 turn past it.
                var sparse=new WingSpanMemory();var path=new WingSpanTrace();
                double a=offset+(centre+.03125-.11);
                TurnPose(path,sparse,5,a,.72);TurnPose(path,sparse,5.08,a+.11+delta,1.15);
                if(!sparse.Valid()||(sparse.Midpoints!=null&&sparse.Midpoints[i/2]!=null)!=(delta<0))
                    throw new Exception("Ölçülmeyen ara evrede açıklık oluştu");
                cases++;
            }
            Check(cases==840,"840 evre sınırında merkez yalnız bitişte sayılıyor, ölçüm aralığı dışında ağırlık kalmıyor");
        }

        static void StrokeCurveBoundaries(){
            int cases=0;
            foreach(int offset in new[]{0,1,3,10,31,1000000})foreach(bool left in new[]{false,true})
            foreach(bool reset in new[]{false,true})foreach(double delta in new[]{-1e-8,0,1e-8})
            for(int i=0;i<8;i++){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                // For a quadratic measured at uneven intervals the true peak
                // is 1.3. Linear interpolation misses by 7 * early * late.
                double first=reset?.125+delta:.02,second=reset?.05:.02,third=reset?.05:.06+delta;
                double before=.5*third;
                var grid=new[]{-before-second-first,-before-second,-before,before};
                for(int j=0;j<4;j++){
                    double t=grid[j];
                    TurnPose(trace,m,2+j*.04,offset+1+i/8.0+t,1.3-7*t*t,.98,left);
                }
                bool curve=reset?delta<0:delta<=0;
                double expected=curve?1.3:1.3-7*before*before;
                if(!m.Valid()||Math.Abs(m.Profile[i].Mean-expected)>1e-8)
                    throw new Exception("Kanat yayı sınırı tam turla değişti · "+offset+" / "+i+" / "+delta+" / "+reset+" / "+m.Profile[i].Mean);
                cases++;
            }
            Check(cases==576,"576 kanat yayında 3 kat adım oranı dahil, sekizde bir devirde önceki eğrilik etkisiz");
        }

        static void WingLandingChecks(){
            var serializer=new System.Xml.Serialization.XmlSerializer(typeof(WingSpanMemory));
            int histories=0,closures=0,retained=0;
            foreach(bool remote in new[]{false,true})foreach(int sign in new[]{-1,1}){
                string reference=null;
                foreach(int frames in new[]{1,0,4}){
                    Rect unused;var b=SharedTimingRoute(out unused);var room=b.Room;
                    var feet=new Point(-740,210);b.Action=Act.Bakiniyor;
                    var folded=new Rect(feet.X-23,feet.Y-90,46,100);
                    room.Layout(folded,feet);room.Position(b,folded);
                    var m=b.Mind.Travel.Motor.Wings;
                    Func<double> mass=()=>m.Turn==null||m.Turn[1]==null?0:m.Turn[1].Front.Mass;
                    double credit=Math.Min(1,b.Traits.LearningRate)*Math.Sqrt(WingTurn.Exposure(12));
                    // Successive flights cover the same phase with different reaches.
                    // A missing resting frame must not merge their partial beats.
                    for(int trip=0;trip<(remote?1:3);trip++){
                        b.Elapsed=0;b.Time=1000+6*trip;b.Fraction=0;
                        b.Duration=remote?room.Begin(b,Place.Tunek,Act.Izliyor):3;
                        if(room.Travelling!=remote)throw new Exception("Kanat belleği için rota kurulamadı");
                        b.Action=Act.Ucuyor;
                        var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                        parts[BodyProjection.Head]=new Rect(feet.X+8*sign,feet.Y-72,6,6);
                        parts[BodyProjection.Tail]=new Rect(feet.X-8*sign,feet.Y-17,6,6);
                        double front=88+trip*12,back=94;
                        parts[BodyProjection.LeftWing]=new Rect(feet.X-(sign>0?back:front),feet.Y-50,front+back,8);
                        parts[BodyProjection.RightWing]=new Rect(feet.X-44,feet.Y-60,88,8);
                        var body=new Rect(feet.X-116,feet.Y-92,232,94);
                        foreach(double phase in new[]{1.09375,1.125,1.15625,1.34375,1.375,1.40625}){
                            b.Fraction=FirstTurnTime(b,phase);
                            room.Layout(body,feet,parts);room.Position(b,body);
                            room.FeelWings(b,1,3,0,15,12*sign);
                        }
                        b.Paused=true;room.FeelWings(b,1,3);b.Paused=false;
                        if(!remote)room.Arrive(b); // No completed local movement yet.
                        b.Time+=b.Duration;b.Elapsed=b.Duration;b.Fraction=0;
                        var foldedParts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                        foldedParts[BodyProjection.Feet]=new Rect(feet.X-6,feet.Y-2,12,4);
                        room.Layout(folded,feet,foldedParts);room.Position(b,folded);room.FeelWings(b,0,0);
                        if(room.Blocked||remote&&!room.Touchdown||!Near(mass(),trip*credit))
                            throw new Exception("Duruş veya kanat kapanışı uçuşu erken bitirdi");
                        if(trip==1){
                            // A lateral block alone cannot establish a grip.
                            room.Blocked=true;
                            if(room.RetainResidentGrip(b)||!Near(mass(),trip*credit))
                                throw new Exception("Dal ölçülmeden tutuş varsayıldı");
                            room.SetRail(new[]{feet-new Vector(150,0),feet+new Vector(150,0)},new Rect[0]);
                            if(!room.RetainResidentGrip(b))throw new Exception("Daldaki tutuş ölçülemedi");
                            retained++;
                        }else room.Arrive(b);
                        if(!m.Valid()||!Near(mass(),(trip+1)*credit)||!Near(m.Turn[1].Front.Mean,.88+.06*trip))
                            throw new Exception("Son serbest kanat ölçümü varışta tamamlanmadı");
                        closures++;
                        for(int i=0;i<frames;i++){
                            b.Action=Act.Bakiniyor;b.Fraction=.04*i;room.FeelWings(b,0,0);
                        }
                    }
                    using(var output=new System.IO.StringWriter()){
                        serializer.Serialize(output,m);
                        if(reference==null)reference=output.ToString();
                        else if(reference!=output.ToString())throw new Exception("Daldaki kare sayısı kanat belleğini değiştirdi");
                        else histories++;
                    }
                }
            }
            Check(closures==24,"24 yerel ve ortak alan varışında son serbest kanat ölçümü inişte bir kez işlendi");
            Check(retained==6,"Yanal engele rağmen dalda kalan altı tutuş, ayak desteği ölçülünce kanat izini kapattı");
            Check(histories==8,"İki yönde, iniş sonrası sıfır, bir veya dört dinlenme karesi aynı kanat belleğini bıraktı");
        }
        static void WingPoseClockChecks(){
            var serializer=new System.Xml.Serialization.XmlSerializer(typeof(WingSpanMemory));
            int histories=0,limits=0;
            foreach(double origin in new[]{10.0,3000000.0})foreach(bool left in new[]{false,true}){
                foreach(int mask in new[]{1,2,3}){
                    string reference=null;
                    for(int mode=0;mode<3;mode++){
                        var m=new WingSpanMemory();var trace=new WingSpanTrace();
                        for(int k=0;k<=80;k++){
                            double stamp=origin+.04*k,turns=k/16.0,yaw=(left?-1:1)*(12+k%23);
                            TurnPose(trace,m,stamp,turns,1+.2*Math.Sin(k),1.2+.15*Math.Cos(k),left,yaw,mask,12+k%7);
                            // Later delivery times, but no new stroke. The stale
                            // widths and pitch deliberately disagree with the pose.
                            if(mode==2&&k>0)TurnPose(trace,m,stamp+.01,turns-1.0/16,2,1.9,left,yaw,mask,-20);
                            if(mode!=0)TurnPose(trace,m,stamp+.02,turns,1.8,2,left,yaw,mask,37);
                        }
                        trace.Interrupt(origin+4,true);
                        if(!m.Valid()||!Near(m.Evidence[0],(mask&1)==0?0:5)||!Near(m.Evidence[4],(mask&2)==0?0:5)||
                            (m.Profile!=null&&m.Midpoints!=null&&m.Postures!=null&&m.Turn!=null)!=(mask==3))
                            throw new Exception("Yinelenen poz çırpış sayısını veya kanat çiftini değiştirdi");
                        using(var output=new System.IO.StringWriter()){
                            serializer.Serialize(output,m);
                            if(mode==0)reference=output.ToString();
                            else if(reference!=output.ToString())throw new Exception("Geç gelen poz ölçümü veya puanlamayı değiştirdi");
                            else histories++;
                        }
                    }
                }
                foreach(double elapsed in new[]{.17999,.18,.18001,.30}){
                    var m=new WingSpanMemory();var trace=new WingSpanTrace();
                    TurnPose(trace,m,origin,.09375,1,1.3,left);
                    TurnPose(trace,m,origin+elapsed-.01,.09375,2,2,left,pitch:-15);
                    // This stamp predates the redraw and cannot become the next endpoint.
                    TurnPose(trace,m,origin+.02,.125,2,2,left);
                    TurnPose(trace,m,origin+elapsed,.15625,1,1.3,left);
                    if(!m.Valid()||(elapsed<=.18
                        ?m.Evidence[0]!=1||m.Profile==null||!Near(m.Profile[1].Mean,1)||!Near(m.Postures[2].Pitch,15)
                        :m.Evidence.Any(v=>v!=0)||m.Profile!=null||m.Postures!=null))
                        throw new Exception("Yeniden çizim ölçüm süresini değiştirdi veya eski teslimata izin verdi");
                    limits++;
                }
            }
            Check(histories==24,"24 tekrarlı ve geriye saran dizide tek kanat, evre, ara evre, eğim ve dönüş belleği temiz akışla aynı");
            Check(limits==16,"16 zaman sınırında pozun yaşı ilk alımdan hesaplanıyor, daha eski teslimat işlenmiyor");

            foreach(int mask in new[]{0,1,2,3}){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                TurnPose(trace,m,1,.09375,1);
                TurnPose(trace,m,1.01,.09375,2,free:mask,left:mask==3);
                TurnPose(trace,m,1.02,.09375,2);
                TurnPose(trace,m,1.04,.15625,1);
                if(!m.Valid()||m.Profile!=null||m.Evidence[0]!=(mask==1?1:0)||m.Evidence[4]!=(mask==2?1:0))
                    throw new Exception("Aynı pozda kaybedilen kanat veya değişen yön eski ölçümle birleştirildi");
                TurnPose(trace,m,1.08,.34375,1);TurnPose(trace,m,1.12,.40625,1);
                if(m.Evidence[1]!=1||m.Evidence[5]!=1||m.Profile[3]==null||!m.Valid())
                    throw new Exception("Yeni serbest pozlar birlikte öğrenilemedi");
            }
            Check(true,"Kısıtlanan kanat ve yön değişimi tekrarla silinmiyor, iki yeni pozla ölçüm sürüyor");

            var state=new WingSpanMemory();var clock=new WingSpanTrace();
            TurnPose(clock,state,1,.09375,1);TurnPose(clock,state,1.02,.15625,1);
            clock.Interrupt(1.03);TurnPose(clock,state,1.04,.09375,2);TurnPose(clock,state,1.06,.15625,2);
            bool once=state.Evidence[0]==1;
            clock.Interrupt(1.07,true);TurnPose(clock,state,1.08,.09375,1);TurnPose(clock,state,1.10,.15625,1);
            clock.Clear();TurnPose(clock,state,0,.09375,1);TurnPose(clock,state,.02,.15625,1);
            Check(once&&state.Valid()&&state.Evidence[0]==3&&Near(state.Profile[1].Mean,1),
                "Kısa kesinti aynı geçişi iki kez öğretmiyor, uçuş bitişi ve oturum sıfırlaması yeni çırpışa izin veriyor");
        }

        static void ConsecutiveTurnChecks(){
            // The samples at 1-early and 1+late compete for the same
            // crossing. The pose at 2-approach belongs to a different one.
            int paths=0;
            foreach(bool left in new[]{false,true})foreach(double yaw in new[]{0,14,32})
            foreach(double early in new[]{.015625,.03125})foreach(double rate in new[]{.65,1})
            foreach(double next in new[]{-1,.015625,.046875,.09375})foreach(bool gap in new[]{false,true}){
                double bearing=left?-yaw:yaw,scale=rate*Math.Sqrt(WingTurn.Exposure(yaw));
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                TurnPose(trace,m,1,1-early,1.21,1.39,left,bearing,rate:rate);
                TurnPose(trace,m,1.02,1.03125,1.87,1.77,left,bearing,rate:rate);
                if(gap)trace.Interrupt(1.05);
                TurnPose(trace,m,1.26,1.953125,1.24,1.41,left,bearing,rate:rate);
                // Neither a delayed redraw nor a missing measurement may
                // occupy the still open second crossing.
                TurnPose(trace,m,1.27,1.953125,2,2,left,bearing,rate:rate);
                TurnPose(trace,m,1.28,1.984375,2,2,left,bearing,1,rate:rate);
                if(next>=0)TurnPose(trace,m,1.31,2+next,.93,1.08,left,bearing,rate:rate);
                trace.Interrupt(1.4,true);trace.Interrupt(1.5,true);
                var cell=m.Turn[0];
                bool replace=next>=0&&next<.046875;
                double a=1-8*early,b=replace?1-8*next:.625;
                if(!m.Valid()||!Near(cell.Front.Mass,(a+b)*scale)||
                    !Near(cell.Front.Mean,(1.21*a+(replace?.93:1.24)*b)/(a+b))||
                    !Near(cell.Back.Mean,(1.39*a+(replace?1.08:1.41)*b)/(a+b)))
                    throw new Exception("Ardışık dönüşlerde bir geçiş diğerinin ölçümünü sildi veya çoğalttı");
                paths++;
            }
            Check(paths==192,"192 ardışık kanat geçişinde aynı evrenin iki yanı tek sayılıyor, sonraki geçişin en iyi ölçümü korunuyor");

            // The earlier approach has less angular support despite being
            // closer in phase. Do not suppress a better opening pose.
            var state=new WingSpanMemory();var clock=new WingSpanTrace();
            TurnPose(clock,state,1,.984375,1.20,yaw:35);
            TurnPose(clock,state,1.02,1.03125,1.42);
            clock.Interrupt(1.1,true);
            var zero=state.Turn[0].Front;
            Check(state.Valid()&&Near(zero.Mass,.75)&&Near(zero.Mean,1.42),
                "Yeni pozun açı desteği güçlüyse aynı geçişin önceki ölçümünü değiştirebiliyor");

            // The first observation committed at the end of the sequence
            // crosses the learning threshold. The next one was measured
            // before that happened and cannot verify its own prediction.
            var shortTrace=new WingSpanTrace();var partial=new WingSpanMemory();
            TurnPose(shortTrace,partial,1,0,1.1,rate:.5);
            shortTrace.Interrupt(1.1,true);
            TurnPose(shortTrace,partial,2,.984375,1.3);
            TurnPose(shortTrace,partial,2.02,1.03125,1.6);
            TurnPose(shortTrace,partial,2.27,1.953125,1.4);
            shortTrace.Interrupt(2.4,true);
            var pair=partial.Turn[0];
            Check(partial.Valid()&&Near(pair.Front.Mass,2)&&pair.Front.Checks==0&&pair.Back.Checks==0&&
                pair.Contrast.Front.Checks==0&&pair.Contrast.Back.Checks==0,
                "Son iki kanat ölçümü belleğe birlikte girerken sonradan kazanılan güven geriye yazılmıyor");

            int ties=0,distinct=0;
            foreach(double origin in new[]{1.0,2,8,32})for(int slot=0;slot<8;slot++)
            for(int j=1;j<=10;j++)foreach(bool closer in new[]{false,true}){
                double centre=origin+slot*.125,offset=.003*j;
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                TurnPose(trace,m,10,centre-offset,1.1);
                TurnPose(trace,m,10.02,centre+offset-(closer?1e-8:0),1.6);
                trace.Interrupt(10.03,true);
                var edge=m.Turn[slot].Front;
                if(!m.Valid()||!Near(edge.Mass,1-8*(offset-(closer?1e-8:0))))
                    throw new Exception("Dönüş ölçümü evre kaymasıyla çoğaldı");
                if(!closer&&Near(edge.Mean,1.1))ties++;
                if(closer&&Near(edge.Mean,1.6))distinct++;
            }
            Check(ties==320&&distinct==320,
                "Sekiz evrede 320 sayısal eşitlikte ilk poz, 320 gerçek farkta daha yakın poz ölçülüyor");
        }

        static void SeparateCrossings(){
            // Translate the same pair of distinct crossings through all
            // eight phases. Their absolute position in the cycle is arbitrary.
            int paths=0;
            for(int slot=0;slot<8;slot++)foreach(bool left in new[]{false,true})
            foreach(double opening in new[]{.015625,.03125,.0625})
            foreach(double closing in new[]{.015625,.03125,.09375})
            foreach(bool prior in new[]{false,true})foreach(int following in new[]{0,1,2,3}){
                var trace=new WingSpanTrace();var m=new WingSpanMemory();
                double centre=1+slot*.125,yaw=left?-12:12;
                if(prior)TurnPose(trace,m,1,centre-.09375,1.9,1.99,left,yaw);
                TurnPose(trace,m,1.05,centre+opening,1.30,1.61,left,yaw);
                TurnPose(trace,m,1.06,centre+opening,2.1,2.2,left,yaw);
                trace.Interrupt(1.1);
                TurnPose(trace,m,1.28,centre+1-closing,1.68,1.27,left,yaw);
                // End here, skip a beat, or let a weaker or stronger pose
                // arrive on the other side of the second crossing.
                if(following==1)TurnPose(trace,m,1.9,centre+3,1.1,1.1,left,double.NaN);
                if(following>=2)TurnPose(trace,m,1.32,centre+1+(following==2?.109375:.0078125),1.1,1.2,left,yaw);
                trace.Interrupt(2,true);trace.Interrupt(2.1,true);
                double a=1-8*opening,b=following==3?.9375:1-8*closing;
                var cell=m.Turn[slot];
                if(!m.Valid()||!Near(cell.Front.Mass,(a+b)*Math.Sqrt(WingTurn.Exposure(yaw)))||
                    !Near(cell.Front.Mean,(1.30*a+(following==3?1.1:1.68)*b)/(a+b))||
                    !Near(cell.Back.Mean,(1.61*a+(following==3?1.2:1.27)*b)/(a+b)))
                    throw new Exception("Farklı kanat geçişleri aynı örneğe dönüştü · "+slot+" / "+following);
                paths++;
            }
            Check(paths==1152,"1.152 dizide iki ayrı kanat geçişi sekiz evrenin tamamında aynı ağırlığı ve iki kenarı koruyor");
        }

        static double BearingYaw(double loss){
            return 180/Math.PI*Math.Asin((1-loss)*Math.Sin(BirdMotion.FlightYaw*Math.PI/180));
        }
        static WingSpanMemory BearingHistory(int mode,int count=144){
            var m=new WingSpanMemory();var trace=new WingSpanTrace();
            for(int i=0;i<count;i++){
                double x=.125+.125*(i%6),pitch=mode==1?4+32*x:6+10*(i/6%3);
                double front=.52+1.1*x+.008*(pitch-16);
                double back=1.2+.004*(pitch-16)-(mode==2?0:.38*x);
                bool left=i%2==0;
                TurnPose(trace,m,i+.1,.25,front,back,left,(left?-1:1)*BearingYaw(x),pitch:pitch);
                trace.Interrupt(i+.2,true);
            }
            return m;
        }
        // Synthetic periodic projections with a known slope. Teach only
        // eight positions and score the first prediction at new angles.
        static void BearingArcChecks(){
            var box=new Rect(-.12,-1,.24,1);var prior=new Rect(-1.18,-1,2.08,1);
            var mirror=new Rect(-.90,-1,2.08,1);
            Func<double,double,double,double> front=(t,x,p)=>.52+1.1*x+.008*(p-16)+.24*Math.Sin(2*Math.PI*t);
            Func<double,double,double,double> back=(t,x,p)=>1.2-.38*x+.004*(p-16)-.20*Math.Cos(2*Math.PI*t);
            var m=new WingSpanMemory();var trace=new WingSpanTrace();
            for(int i=0;i<180;i++){
                double x=.125+.125*(i%6),pitch=6+10*(i/6%3);
                bool left=i%2==0;
                for(int k=0;k<8;k++){
                    double t=k/8.0;
                    // Independent captures keep phase interpolation from
                    // supplying an answer to the bearing estimate.
                    TurnPose(trace,m,2*i+.19*k,t,front(t,x,pitch),back(t,x,pitch),left,
                        (left?-1:1)*BearingYaw(x),pitch:pitch);
                }
                trace.Interrupt(2*i+1.5,true);
            }
            int slopes=0,probes=0;double worst=0,bend=0;
            foreach(double x in new[]{.22,.31,.44,.56,.65})foreach(double pitch in new[]{11,21})
            foreach(bool forward in new[]{true,false}){
                double yaw=BearingYaw(x);
                Func<double,double> predict=t=>{
                    var area=m.Envelope(box,prior,false,t,0,pitch,yaw);
                    return forward?area.Right:-area.Left;
                };
                bend=Math.Max(bend,CheckStrokeArcs(predict,8));
                for(int j=0;j<128;j++){
                    double t=j/128.0;
                    if(j%16==0){
                        const double h=1e-5;
                        double expected=2*Math.PI*(forward?.24*Math.Cos(2*Math.PI*t):.20*Math.Sin(2*Math.PI*t));
                        if(Math.Abs(expected)<.6)continue;
                        double actual=(predict(t+h)-predict(t-h))/(2*h);
                        if(actual*expected<=0||Math.Abs(actual)<.6*Math.Abs(expected))
                            throw new Exception("Dönüşte kanat sınırı evre geçişinde durdu veya yön değiştirdi");
                        slopes++;continue;
                    }
                    var mirrored=m.Envelope(box,mirror,true,1+t,0,pitch,-yaw);
                    double reach=predict(t);
                    if(!Near(reach,forward?-mirrored.Left:mirrored.Right))
                        throw new Exception("Kanat sınırı diğer uçuş yönüne aktarılamadı");
                    worst=Math.Max(worst,Math.Abs(reach-(forward?front(t,x,pitch):back(t,x,pitch))));
                    probes++;
                }
            }
            Check(slopes==120&&bend<.001,"120 yönlü geçişte kanat tahmini evre sınırında durmuyor, hız sıçramıyor");
            Check(m.Valid()&&m.Profile==null&&probes==2400&&worst<.016,
                "2.400 yeni kanat izdüşümünde karşı yön ve komşu sınırlar korunuyor, hata 0,016 gövde boyundan az");
            // The rear edge has zero turn allowance in this history, so
            // the previous smoothstep can be reconstructed from its endpoints.
            var cells=m.Turn.Select(c=>c.Bearing).ToArray();
            Func<double,double> rear=t=>-m.Envelope(box,prior,false,t,0,11,BearingYaw(.44)).Left;
            int missing=0;
            for(int k=0;k<8;k++){
                double t=k/8.0,lo=rear(t),hi=rear(t+.125);
                double fallback=AviaryGeometry.Mix(lo,hi,AviaryGeometry.Smooth(0,1,.25));
                double full=rear(t+.03125);
                for(int mask=0;mask<4;mask++){
                    for(int i=0;i<8;i++){
                        int distance=(i-k+8)&7;
                        bool keep=distance<=1||distance==((mask&1)==0?7:2);
                        m.Turn[i].Bearing=keep?cells[i]:mask<2?null:new WingBearing();
                    }
                    if(!Near(rear(t+.03125),fallback)||!Near(rear(t),lo)||!Near(rear(t+.125),hi))
                        throw new Exception("Kesintili kanat ölçümü ara hıza dönüştü");
                    missing++;
                }
                for(int i=0;i<8;i++)m.Turn[i].Bearing=cells[i];
                if(!Near(rear(t+.03125),full))throw new Exception("Tahmin kanat belleğini değiştirdi");
            }
            Check(missing==32&&m.Valid(),"32 eksik veya deneyimsiz komşu dizisinde üç ölçümden fazladan eğim çıkarılmıyor");
        }
        static void BearingChecks(string dir){
            var box=new Rect(-.12,-1,.24,1);var prior=new Rect(-1.18,-1,2.08,1);
            var mirror=new Rect(-.90,-1,2.08,1);
            var m=BearingHistory(0);var turn=m.Turn[2];var fit=turn.Bearing;
            int both=0;
            foreach(double pitch in new[]{11,21})foreach(double x in new[]{.22,.31,.44,.56,.65}){
                double yaw=BearingYaw(x),front=.52+1.1*x+.008*(pitch-16),back=1.2+.004*(pitch-16)-.38*x;
                var area=m.Envelope(box,prior,false,.25,0,pitch,yaw);
                var other=m.Envelope(box,mirror,true,1.25,0,pitch,-yaw);
                if(Math.Abs(front-area.Right)<.015&&Math.Abs(back+area.Left)<.015&&
                    Near(area.Right,-other.Left)&&Near(area.Left,-other.Right))both++;
            }
            Check(m.Valid()&&both==10&&fit.Front.Trust>0&&fit.Back.Trust>0,
                "Öğrenmede görülmeyen on yön ve eğim birleşiminde iki kanat sınırı da iki uçuş yönüne aktarılıyor");

            var linked=BearingHistory(1);var single=BearingHistory(2);
            var early=BearingHistory(0,4).Turn[2].Bearing;
            Check(linked.Valid()&&single.Valid()&&linked.Turn[2].Bearing.Front.Checks==0&&
                linked.Turn[2].Bearing.Back.Checks==0&&single.Turn[2].Bearing.Front.Trust>0&&
                single.Turn[2].Bearing.Back.Checks==0&&early.Front.Checks==0&&early.Back.Checks==0,
                "Birlikte değişen iki açı ayrı kanıt sayılmıyor, yalnızca eğimi izleyen arka kenara yön etkisi taşınmıyor");

            double angle=BearingYaw(.375);
            Func<double,double,double,Rect> predict=(pitch,yaw,t)=>m.Envelope(box,prior,false,.25,t,pitch,yaw);
            var start=predict(16,angle,0);var end=predict(16,angle,1);
            int neutral=0;
            foreach(double pitch in new[]{double.NaN,16,75})foreach(double yaw in new[]{-angle,angle,BearingYaw(.08),BearingYaw(.82),52}){
                if(pitch==16&&yaw==angle)continue;
                var with=predict(pitch,yaw,0);
                turn.Bearing=null;
                if(with==predict(pitch,yaw,0))neutral++;
                turn.Bearing=fit;
            }
            var folded=new Rect(-1.16,-1,2.17,1);
            var middle=predict(16,angle,.45);
            Check(neutral==14&&Near(middle.Left,.55*start.Left+.45*end.Left)&&
                Near(middle.Right,.55*start.Right+.45*end.Right)&&Near(end.Right,1.02)&&Near(end.Left,-1.30)&&
                m.Envelope(folded,prior,false,.25,0,16,angle).Contains(folded),
                "Desteklenmeyen duruşlarda ek düzeltme yok, katlı gövde korunuyor ve konarken kanat etkisi bir kez sönüyor");

            var bird=Fresh();bird.Mind.Travel.Motor.Wings=m;
            var store=new Store(System.IO.Path.Combine(dir,"bearing"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            var xml=XDocument.Load(store.FileName);xml.Descendants("Wings").Descendants("Bearing").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            turn.Bearing=null;
            var baseline=predict(16,angle,0);turn.Bearing=fit;
            bool legacy=old.Valid()&&old.Turn[2].Bearing==null&&old.Envelope(box,prior,false,.25,0,16,angle)==baseline;
            var path=new WingSpanTrace();TurnPose(path,old,1,.25,.95,yaw:angle);
            path.Interrupt(1.1,true);
            Check(legacy&&copy.Valid()&&copy.Envelope(box,prior,false,.25,0,16,angle)==start&&
                baseline.Right>start.Right+.05&&old.Valid()&&Near(old.Turn[2].Bearing.Front.Mass,.375)&&
                old.Turn[2].Bearing.Front.Trust==0,
                "Kayıtla öğrenilmiş açıklık korunuyor, eski kayıtta yön ve eğim kanıtı ilk ölçümle başlıyor");

            var pending=new WingTurn.Sample{Pitch=16,Exposure=.375*.375,Credit=.3,
                ExpectedFront=1.02,ExpectedBack=1.3,ActualFront=.934,ActualBack=1.06};
            turn.Predict(ref pending);
            var otherSample=pending;otherSample.ActualFront=1.64;turn.Learn(otherSample);
            double a=pending.ActualFront-pending.PriorFront,b=pending.ActualFront-pending.FitFront,w=pending.Credit/12;
            double expected=(1-w)*fit.Front.Advantage+w*(a*a-b*b)/(a*a+b*b+.02*.02);
            turn.Learn(pending);
            Check(m.Valid()&&Math.Abs(a-b)>.05&&Near(fit.Front.Advantage,expected),
                "Bir çırpışın bekleyen açı tahmini aradaki öğrenmeden önceki değerlerle puanlanıyor");

            var bad=copy.Turn[2].Bearing;
            double tilt=bad.FrontTilt,high=bad.High;
            bad.FrontTilt=-.99*Math.Sqrt(bad.TiltVariance*bad.Front.Variance);
            bool rejected=!copy.Valid();bad.FrontTilt=tilt;
            bad.High=1;rejected&=!copy.Valid();bad.High=high;
            bad.TiltCross=double.NaN;
            Check(rejected&&!copy.Valid(),"Birlikte ölçülemeyecek açı ve kenar değerleri, aşırı yön aralığı ve bozuk değişim reddediliyor");
        }

        static void StrokeScoreChecks(){
            // The same means with different scatter should yield the same
            // comparison, but leave more room in the variable history.
            var stable=new WingSpanMemory();var variable=new WingSpanMemory();
            for(int k=0;k<8;k++)foreach(int sign in new[]{-1,1}){
                stable.Learn(k,.8,1.1,1);
                variable.Learn(k,.8+.2*sign,1.1-.1*sign,1);
            }
            int edges=0;
            foreach(bool midpoint in new[]{false,true}){
                var a=new double?[16];var b=new double?[16];
                stable.Snapshot(a,midpoint);variable.Snapshot(b,midpoint);
                for(int slot=0;slot<16;slot++){
                    double centre=slot<8?.8:1.1;
                    double phase=((slot%8)+(midpoint?.5:0))/8;
                    if(!Near(a[slot].Value,centre)||!Near(a[slot].Value,b[slot].Value)||
                        variable.Forecast(slot<8,phase,centre,0)<=stable.Forecast(slot<8,phase,centre,0))
                        throw new Exception("Ölçümün dağılımı merkez ile güvenlik payında karıştı");
                    var measured=new StrokeExtent{Mass=4,Mean=centre+.1,Variance=.01};
                    measured.Learn(centre+.1,1,b[slot]);
                    if(!measured.Valid()||!Near(measured.Loss,0)||measured.Advantage<=0||measured.Variance<=0)
                        throw new Exception("Merkezdeki doğru öngörü belirsizlik payıyla cezalandırıldı");
                    edges++;
                }
            }
            Check(edges==32,"32 kanat sınırında aynı merkez aynı puanı veriyor, değişken kanada daha çok yer kalıyor");

            int angles=0;
            foreach(int direction in new[]{-1,1})foreach(double pitch in new[]{-30.0,-6,9,38}){
                var pose=new WingPosture();
                foreach(double t in new[]{-12.0,12,-6,6})
                    pose.Learn(t,1+direction*.01*t,1-direction*.01*t,1);
                double front,back,v,w;
                pose.Estimate(pose.Front,pose.FrontCross,pitch,out front,out v);
                pose.Estimate(pose.Back,pose.BackCross,pitch,out back,out w);
                double oldFront=pose.Front.Loss,oldBack=pose.Back.Loss;
                pose.Learn(pitch,front,back,.75);
                double keep=1-.75/12;
                if(!pose.Valid(5)||!(v>0&&w>0)||!Near(pose.Front.Loss,keep*oldFront)||
                    !Near(pose.Back.Loss,keep*oldBack)||!(pose.Front.Advantage>0&&pose.Back.Advantage>0))
                    throw new Exception("Eğim öngörüsü gözlemden önceki ortalamayla puanlanmadı");
                angles++;
            }
            Check(angles==8,"Sekiz yeni gövde eğiminde doğru öngörüye açıklık payı kadar hata yazılmıyor");

            // Hold out every half-step. No validation pose is ever learned.
            int count=0;double worst=0,total=0;
            Func<double,double> wave=t=>.28*Math.Sin(4*Math.PI*t+.8)+.11*Math.Cos(2*Math.PI*t);
            foreach(int step in new[]{17,19})for(int origin=0;origin<step;origin++)
            foreach(bool left in new[]{true,false}){
                var m=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                for(int i=origin;i<=128*24;i+=step){
                    double t=i/128.0,u=wave(t);
                    var box=new Rect(-(left?1+u:1-u)*100,-10,200,10);
                    parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=box;
                    trace.Observe(m,parts,new Point(),100,left,50+t*.33,t,3,1,16);
                }
                if(!m.Valid())throw new Exception("Seyrek çırpış belleği bozuldu");
                for(int i=0;i<128;i++){
                    double t=(i+.5)/128.0;
                    for(int edge=0;edge<2;edge++){
                        double error=m.Forecast(edge==0,t,1,16)-(1+(edge==0?1:-1)*wave(t));
                        total+=Math.Abs(error);worst=Math.Max(worst,-error);count++;
                    }
                }
            }
            Check(count==18432&&worst<.05&&total/count<.07,
                "Öğrenmeye katılmayan 18.432 sınır tahmininde eksik açıklık gövde boyunun yüzde beşinden, ortalama mutlak hata yüzde yedisinden az");
        }
        static void StrokeProfileChecks(string dir){
            StrokeScoreChecks();
            BearingChecks(dir);
            BearingArcChecks();
            ConsecutiveTurnChecks();
            SeparateCrossings();
            WingLandingChecks();
            WingPoseClockChecks();
            StrokeGapChecks();
            StrokeSupportEdges();
            StrokeCurveBoundaries();
            StrokeArcChecks();
            StrokeBiasChecks(dir);
            StrokeInterpolationChecks();
            PitchStrokeChecks(dir);
            TurnStrokeChecks(dir);
            TurnContrastChecks(dir);
            FinalTurnChecks();
            StrokeMidpointChecks();
            var folded=new Rect(-.2,-1,.4,1);var prior=new Rect(-1.18,-1,2.08,1);
            var m=OpposingStrokes(1,1,28);var opposite=OpposingStrokes(-1,1,28);
            var peak=m.Envelope(folded,prior,false,0,0);var trough=m.Envelope(folded,prior,false,.25,0);
            var reversed=opposite.Envelope(folded,prior,false,0,0);
            Check(m.Valid()&&opposite.Valid()&&peak.Right>1.18&&trough.Right<.70&&peak.Left>-.8&&trough.Left<-1.22&&
                Near(reversed.Right,trough.Right)&&Near(reversed.Left,trough.Left)&&
                m.Ahead.Zip(opposite.Ahead,(x,y)=>Near(x,y)).All(x=>x),
                "Aynı dört ana ölçüm arasındaki zıt kanat açıklıkları, dönüşte öndeki kanat değişse de ayrılıyor");
            var dense=OpposingStrokes(1,9,28);var early=OpposingStrokes(1,9,1);
            Check(early.Profile.All(cell=>cell.Mass==1&&cell.Trust==0)&&dense.Profile.Zip(m.Profile,(x,y)=>
                x.Mean==y.Mean&&x.Mass==y.Mass&&x.Checks==y.Checks&&x.Trust==y.Trust).All(x=>x),
                "Aynı kanat pozunun dokuz kez iletilmesi ağırlığı ve güveni değiştirmiyor, tek çevrim yeterli sayılmıyor");
            int paths=0;
            foreach(double scale in new[]{.5,1.0,2.75})foreach(bool left in new[]{false,true}){
                var core=new Rect(-.2*scale,-scale,.4*scale,scale);
                var start=new Rect(-(left?.90:1.18)*scale,-scale,2.08*scale,scale);
                for(int k=0;k<=8;k++){
                    double p=k/8.0;
                    var a=m.Envelope(core,start,left,p-1e-8,0);var b=m.Envelope(core,start,left,p+1e-8,0);
                    var fixedPose=m.Envelope(core,start,left,p,1);
                    if(Math.Abs(a.Left-b.Left)>1e-5||Math.Abs(a.Right-b.Right)>1e-5||!a.Contains(core)||
                        !Near(fixedPose.Width,2.32*scale))throw new Exception("Kanat sınırında kopukluk");
                    paths++;
                }
            }
            Check(paths==54,"Üç ölçekte iki yöne dönüşte çevrim sınırı kesintisiz, iniş duruşunda serbest çırpış etkisiz");
            int incomplete=0;
            foreach(string cause in new[]{"seyrek","baskı","kesinti","zaman","yön","bozuk"}){
                var memory=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(new Rect(-70,-12,150,12),BodyProjection.PartCount).ToArray();
                trace.Observe(memory,parts,new Point(),100,false,100,cause=="seyrek"?.125:.21,3,1);
                if(cause=="kesinti")trace.Interrupt(100.01);
                if(cause=="bozuk")parts[BodyProjection.LeftWing]=new Rect(0,-10,420,10);
                trace.Observe(memory,parts,new Point(),100,cause=="yön",cause=="zaman"?100.2:100.08,
                    cause=="seyrek"?.375:.28,cause=="baskı"?2:3,1);
                if(memory.Profile!=null&&memory.Profile[2]!=null)
                    throw new Exception("Eksik ara kanat ölçümü doğrulandı · "+cause);
                incomplete++;
            }
            Check(incomplete==6,"Altı eksik veya kesintili dizide iki serbest kanadın ortak ara ölçüsü uydurulmuyor");
            var bird=Fresh();bird.Mind.Travel.Motor.Wings=m;
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Wings").Elements("Midpoints").Remove();xml.Save(store.FileName);
            var eighths=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            Check(copy.Valid()&&copy.Midpoints.Zip(m.Midpoints,(a,b)=>a.Mass==b.Mass&&a.Mean==b.Mean&&a.Trust==b.Trust).All(x=>x)&&
                eighths.Valid()&&eighths.Midpoints==null&&eighths.Envelope(folded,prior,false,0,0)==peak,
                "Ara kanat ölçümleri kayda dönüyor, önceki sekiz evreli kayıttan yeni ara örnek üretilmiyor");
            copy.Midpoints[0].Mass+=.05;
            Check(!copy.Valid(),"Ön ve arka açıklığın eşleşmeyen ara evre örnekleri reddediliyor");
            copy.Midpoints=null;
            xml.Descendants("Wings").Elements("Profile").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Motor.Wings;
            Check(copy.Valid()&&copy.Envelope(folded,prior,false,0,0)==peak&&legacy.Profile==null&&
                legacy.Ahead.SequenceEqual(m.Ahead)&&legacy.Evidence.SequenceEqual(m.Evidence),
                "İki kanadın ortak tahmini kayıtla dönüyor, eski anatomik ölçümlerden ortak örnek oluşturulmuyor");
            copy.Profile[0].Variance=-.01;legacy.Profile=new StrokeExtent[16];legacy.Profile[2]=m.Profile[2];
            Check(!copy.Valid()&&!legacy.Valid(),"Negatif dağılım ve tek kenarlı ortak kanat kaydı reddediliyor");
        }
        static WingSpanMemory BetweenEighths(int direction,int steps,int repeats,int strokes){
            var memory=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            for(int n=0;n<strokes;n++){
                bool left=n%2==1;trace.Clear();
                double height=50+30*(n%4);
                for(int k=0;k<=steps;k++){
                    double phase=k/(double)steps;
                    double peak=direction*.3*Math.Sin(8*Math.PI*phase);
                    for(int side=0;side<2;side++){
                        bool leading=(side==0)==left;
                        double a=leading?1+peak:.2,b=leading?.2:1-peak;
                        parts[side==0?BodyProjection.LeftWing:BodyProjection.RightWing]=
                            new Rect(-height*(left?a:b),-height,height*(a+b),height);
                    }
                    for(int j=0;j<repeats;j++)
                        trace.Observe(memory,parts,new Point(),height,left,n+phase*.4,phase,3,1);
                }
            }
            return memory;
        }
        static void StrokeMidpointChecks(){
            var sparse=BetweenEighths(1,8,1,24);var first=BetweenEighths(1,16,1,1);
            var high=BetweenEighths(1,16,1,24);var low=BetweenEighths(-1,16,1,24);
            var duplicates=BetweenEighths(1,16,6,24);
            Check(sparse.Valid()&&sparse.Midpoints==null&&first.Midpoints.All(c=>c.Mass==1&&c.Trust==0)&&
                high.Midpoints.Zip(duplicates.Midpoints,(a,b)=>a.Mass==b.Mass&&a.Mean==b.Mean&&
                    a.Variance==b.Variance&&a.Checks==b.Checks&&a.Trust==b.Trust).All(x=>x),
                "İki eski kanat ölçümü ara tepeyi kanıtlamaz, ilk çırpış güven kazanmaz ve yinelenen poz kanıtı artırmaz");
            var core=new Rect(-.2,-1,.4,1);var prior=new Rect(-1,-1,2,1);
            int measured=0;
            foreach(bool left in new[]{true,false})for(int i=0;i<8;i++){
                double centre=(i+.5)/8;
                var a=high.Envelope(core,prior,left,centre,0);var b=low.Envelope(core,prior,left,centre,0);
                var x=high.Envelope(core,prior,left,i/8.0,0);var y=low.Envelope(core,prior,left,i/8.0,0);
                var limit=high.Envelope(core,prior,left,centre,1);
                if(!Near(x.Right,y.Right)||!Near(x.Left,y.Left)||!Near(limit.Width,2.24)||
                    !(a.Contains(core)&&b.Contains(core)))throw new Exception("Ana evre, gövde veya kapalı kanat değişti");
                if((left^(i%2==1)?b.Right-a.Right:a.Right-b.Right)>.45&&Near(a.Right,-b.Left))measured++;
            }
            Check(high.Valid()&&low.Valid()&&measured==16,
                "Sekiz ana ölçüm aynı olsa da aradaki zıt kanat uzanımları iki yönde ayrılır, iniş payı korunur");
            foreach(string cause in new[]{"interrupted","late","opposite","one","invalid"}){
                var trace=new WingSpanTrace();var memory=new WingSpanMemory();
                var parts=Enumerable.Repeat(new Rect(-90,-30,180,25),BodyProjection.PartCount).ToArray();
                trace.Observe(memory,parts,new Point(),100,false,30,.17,3,1);
                if(cause=="interrupted")trace.Interrupt(30.01);
                if(cause=="invalid")parts[BodyProjection.LeftWing]=new Rect(-401,-40,420,30);
                trace.Observe(memory,parts,new Point(),100,cause=="opposite",cause=="late"?30.2:30.02,.205,cause=="one"?1:3,1);
                if(memory.Midpoints!=null)throw new Exception("Kesintili ara kanat gözlemi · "+cause);
            }
            Check(true,"Eksik, geç, geçersiz, kesilen veya yön değiştiren görüntüler ortak ara kanat ölçümü sağlamaz");
        }
    }
}
