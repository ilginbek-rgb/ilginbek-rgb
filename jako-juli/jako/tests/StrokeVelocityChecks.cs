using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static StrokeVelocity PixelRamp(double period,bool reverse,int steps,out double mean){
            var velocity=new StrokeVelocity();var touch=new TouchSense();
            mean=0;
            for(int i=0;i<steps;i++){
                double root=Math.Sqrt((reverse?steps-i-1:i)+.5);
                double mid=1+(reverse?-1:1)*period*root;
                mean+=2*root/(period*100*CursorPass.FullSpeed*steps);
                touch.Sample(new Point(i,0),100,0,ContactSite.Head,mid-.001);
                touch.Sample(new Point(i+1,0),100,0,ContactSite.Head,mid+.001);
                velocity.Add(touch,mid+.001,.002);
            }
            return velocity;
        }

        static Bird RampContact(int seed,int hz,bool fast,bool reverse,bool repeat,out double expected){
            var r=new Random(13829*seed);var timing=new Random(7919*seed);
            double size=70+100*r.NextDouble(),x=r.NextDouble(),y=r.NextDouble(),angle=2*Math.PI*r.NextDouble();
            double speed=fast?1.2+1.6*r.NextDouble():.27+.81*r.NextDouble();
            double offset=.04+.03*r.NextDouble(),span=.08+.07*r.NextDouble();
            // For x(u) = u² the distance measure is 2u du. Integrate
            // min(1,2u*speed/2.4) against it, including partial saturation.
            expected=fast?1-Math.Pow(2.4/speed,2)/12:4*speed/(3*2.4);
            var b=Fresh();var s=b.Attention;int initial=b.Seed;var action=b.Action;
            int steps=5*hz;
            var times=new double[steps+1];
            for(int i=0;i<=steps;i++)
                times[i]=(i+(i%(hz/4)==0?0:.54*(timing.NextDouble()-.5)))/hz;
            for(int i=0;i<=steps;i++){
                double stamp=times[reverse?steps-i:i],now=reverse?5-stamp:stamp;
                double d=0;
                for(int j=0;j<4;j++){
                    double u=Life.Unit((stamp-1.5-offset-.3*j)/span);
                    d+=(j%2==0?1:-1)*span*speed*size*u*u;
                }
                var p=new Point(Math.Round(x+Math.Cos(angle)*d),Math.Round(y+Math.Sin(angle)*d));
                SetAuditoryTime(b,400+now);
                if(now>=3.65)b.Stress=.35;
                bool on=now>1.25&&now<=3.75;
                for(int read=0;read<(repeat?3:1);read++){
                    s.Touch.Sample(p,size,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    s.ObserveSenses(b,true,false);
                }
            }
            if(!b.Mind.Senses.Contact.Valid()||b.Seed!=initial||b.Action!=action||b.VocalMotif!=0)
                throw new Exception("İvmeli geçiş kaydı veya seçim değişti");
            return b;
        }

        // Each profile moves the same distance. Integrate the clipped
        // speed against displacement on a separate, fine time grid.
        static double BrushPosition(int shape,double u){
            switch(shape){
                case 0:return u;
                case 1:return u*u;
                case 2:return u*u*(3-2*u);
                case 3:return .5-.5*Math.Cos(Math.PI*u);
                case 4:return u*u*u;
                case 5:return u*u*u*(10+u*(6*u-15));
                case 6:return u<.5?.25*u:1.75*u-.75;
                case 7:return u+.8*Math.Sin(2*Math.PI*u)/(2*Math.PI);
                case 8:return u+.45*Math.Sin(4*Math.PI*u)/(4*Math.PI);
                case 9:return u-.75*Math.Sin(4*Math.PI*u)/(4*Math.PI);
                case 10:return u+.60*Math.Sin(6*Math.PI*u)/(6*Math.PI);
                case 11:return u<.35?1.72*u:u<.65?.602+.14*(u-.35):.644+(.356/.35)*(u-.65);
                default:throw new ArgumentException();
            }
        }
        static double BrushReference(int shape,double speed){
            double sum=0,last=0;
            const int n=4096;
            for(int i=1;i<=n;i++){
                double x=BrushPosition(shape,i/(double)n);
                sum+=(x-last)*Life.Unit((x-last)*n*speed/CursorPass.FullSpeed);
                last=x;
            }
            return sum;
        }
        static double BrushEpisode(int shape,int key,int hz,bool reverse,bool repeat,double speed){
            var r=new Random(key);var clk=new Random(unchecked(19937*key));
            double size=80+120*r.NextDouble(),x=r.NextDouble(),y=r.NextDouble(),a=2*Math.PI*r.NextDouble();
            double span=.35+.21*r.NextDouble(),start=1.83+.09*r.NextDouble();
            var b=Fresh();var s=b.Attention;
            int steps=9*hz/2;
            var times=new double[steps+1];
            for(int k=0;k<=steps;k++)times[k]=(k+(k%hz==0?0:.50*(clk.NextDouble()-.5)))/hz;
            for(int i=0;i<=steps;i++){
                int k=reverse?steps-i:i;
                double t=times[k];
                double now=reverse?4.5-t:t;
                double d=BrushPosition(shape,Life.Unit((t-start)/span))*span*speed*size;
                var point=new Point(Math.Round(x+Math.Cos(a)*d),Math.Round(y+Math.Sin(a)*d));
                SetAuditoryTime(b,400+now);
                bool on=now>.8&&now<=3.2;
                if(now>=3)b.Stress=.35;
                for(int j=0;j<(repeat?3:1);j++){
                    s.Touch.Sample(point,size,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    s.ObserveSenses(b,true,false);
                }
            }
            if(!b.Mind.Senses.Contact.Valid()||b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                throw new Exception("Temas sayımı veya seçim değişti");
            return CursorFraction(b);
        }
        static double[] ChangingBrush(int shape,int seed,int n){
            double error=0,gap=0,maximum=0;
            for(int j=0;j<n;j++){
                int key=seed+j*379,hz=new[]{30,60,90,120}[j%4];
                double k=.27+1.09*(new Random(unchecked(key*31))).NextDouble();
                for(int q=0;q<2;q++){
                    double speed=k+q*1.12,target=BrushReference(shape,speed);
                    double a=BrushEpisode(shape,key,hz,false,false,speed);
                    double b=BrushEpisode(shape,key,hz,true,false,speed);
                    if(j<2&&a!=BrushEpisode(shape,key,hz,false,true,speed))
                        throw new Exception("Yinelenen damga temas hızını değiştirdi");
                    error+=Math.Abs(a-target)+Math.Abs(b-target);
                    gap+=Math.Abs(a-b);
                    maximum=Math.Max(maximum,Math.Max(Math.Abs(a-target),Math.Abs(b-target)));
                }
            }
            Console.WriteLine("    Yüzey geçişi · yol {0} · {1} geçiş · ortalama hata {2:F6}, ters sıra farkı {3:F6}, en büyük hata {4:F6}",
                shape,4*n,error/(4*n),gap/(2*n),maximum);
            return new[]{error/(4*n),gap/(2*n),maximum};
        }
        // Cross single pixel boundaries at known times. The independent
        // integral includes zero, one (tangent), or two ceiling contacts.
        static double ExactCrossings(double speed,bool reverse){
            const int steps=128,size=256;
            var velocity=new StrokeVelocity();var touch=new TouchSense();
            for(int i=0;i<steps;i++){
                double x=(i+.5)/steps,lo=0,hi=1;
                for(int j=0;j<52;j++){
                    double mid=.5*(lo+hi);
                    if(BrushPosition(2,mid)<x)lo=mid;else hi=mid;
                }
                double t=1000+.5*lo/speed;
                int a=reverse?steps-i:i;
                touch.Sample(new Point(a,0),size,0,ContactSite.Head,t-.00001);
                touch.Sample(new Point(a+(reverse?-1:1),0),size,0,ContactSite.Head,t+.00001);
                velocity.Add(touch,t+.00001,.00002);
            }
            if(velocity.Refine(.17,.5,.001)!=.17)throw new Exception("Temas bitmeden hız değişti");
            double exact=velocity.Refine(.17,.5,3);
            if(exact!=velocity.Refine(.17,.5,3,0)||exact!=velocity.Refine(.17,.5,3,1))
                throw new Exception("Kesin kübik ölçümün yerine yerel tahmin geçti");
            return 2*exact;
        }
        static void LocalBrushChecks(){
            var motion=new StrokeMotion();var touch=new TouchSense();
            touch.Sample(new Point(),100,0,ContactSite.Body,0);
            // Same five-pixel increment. The ends straddle rest, whereas
            // the central increment occupies the full sample interval.
            foreach(int x in new[]{3,8,11}){
                double at=x==3?.1:x==8?.2:.3;
                touch.Sample(new Point(x,0),100,0,ContactSite.Body,at);
                motion.Add(touch,at,.1,true);
            }
            // Both midpoint secants give .4. In the interior, uncertainty
            // of two pixels across five gives the secant a weight of 4/25.
            double middle=.5+(.4-.5)*4/25;
            double expected=(6*.4+5*middle)/(11*CursorPass.FullSpeed);
            double read=motion.StraightRate.Value;
            Check(Near(read,expected)&&motion.StraightRate.Value==read,
                "İki uçtaki hız komşu geçişle ölçülüyor, ikinci okuma mesafe ağırlıklı sonucu değiştirmiyor");
            foreach(double x in new[]{10.0,11.5}){
                var copy=motion;var tail=new TouchSense();
                tail.Sample(new Point(11,0),100,0,ContactSite.Body,.4);
                tail.Sample(new Point(x,0),100,0,ContactSite.Body,.5);
                copy.Add(tail,.5,.1,true);
                if(copy.StraightRate.HasValue)throw new Exception("Ters veya kesirli geçiş yerel hız verdi");
            }
            const int seed=191911,count=36;
            var two=ChangingBrush(8,seed,count);
            var shifted=ChangingBrush(9,seed,count);
            var three=ChangingBrush(10,seed,count);
            var uneven=ChangingBrush(11,seed,count);
            Check(two[0]<.014&&shifted[0]<.012&&three[0]<.020&&uneven[0]<.020,
                "Tek temas içinde iki ve üç hız dalgası ile asimetrik yavaşlama ayrı ayrı ölçülüyor");
            Check(two[1]<.004&&shifted[1]<.005&&three[1]<.005&&uneven[1]<.006,
                "Yön tersine çevrildiğinde değişken hızlı geçişin bellek payı korunuyor");
        }
        static void LocalBrushTransfer(){
            // Prediction precedes learning on each new profile. The two
            // synthetic outcomes depend on the independent speed integral,
            // never on the value read back from the simulated contact.
            const int histories=28,train=120,novel=4;
            double linear=0,middle=0;
            for(int i=0;i<histories;i++){
                var random=new Random(731947+i*7919);
                var a=new ContactLearning();var b=new ContactLearning();
                int site=i%7;
                for(int n=0;n<train+novel;n++){
                    int shape=n<train?random.Next(8):8+(n+i)%novel;
                    int hz=new[]{30,60,90,120}[random.Next(4)];
                    double speed=.24+2.42*random.NextDouble();
                    double actual=BrushReference(shape,speed);
                    double sensed=BrushEpisode(shape,random.Next(1,10000000),hz,random.Next(2)==0,false,speed);
                    double sign=i%2==0?1:-1;
                    double u=sign*.8*(2*actual-1),v=sign*.72*Math.Cos(2*Math.PI*actual);
                    if(n>=train){
                        double x=a.Expected(site,sensed)-u,y=b.Expected(site,sensed)-v;
                        linear+=x*x;
                        middle+=y*y;
                    }
                    a.LearnStroke(site,sensed,u,1,new StrokeShape());
                    b.LearnStroke(site,sensed,v,1,new StrokeShape());
                }
                if(!a.Valid()||!b.Valid()||a.Episodes.Sum()!=train+novel||b.Episodes.Sum()!=train+novel)
                    throw new Exception("Temas belleğinde eksik veya fazladan olay");
            }
            linear/=histories*novel;
            middle/=histories*novel;
            Console.WriteLine("    Yeni hız biçimleri · {0} ilk karşılaşma, doğrusal {1:F6}, orta hızda değişen {2:F6}",histories*novel,linear,middle);
            Check(linear<.0035&&middle<.016,
                "Önceki hızlarla kurulan iki ayrı yük beklentisi yeni geçişlerin ilk ölçümünde sınanıyor");
        }
        static void VariableBrushChecks(){
            foreach(double speed in new[]{.30,1.1,1.6,2.0,2.4,3.8}){
                double a=ExactCrossings(speed,false),b=ExactCrossings(speed,true);
                if(!Near(a,b)||Math.Abs(a-BrushReference(2,speed))>.001)
                    throw new Exception("İki hız eşiği arasındaki dokunma etkisi hatalı");
            }
            Check(true,"128 piksel geçişinde hız duyusu doyuma değdiğinde ve doyumu iki kez geçtiğinde mesafe integrali korunuyor");
            const int seed=191911,count=36;
            var steady=ChangingBrush(0,seed,count);
            var ramp=ChangingBrush(1,seed,count);
            var peak=ChangingBrush(2,seed,count);
            var wave=ChangingBrush(3,seed,count);
            var rising=ChangingBrush(4,seed,count);
            var gradual=ChangingBrush(5,seed,count);
            var sudden=ChangingBrush(6,seed,count);
            var dip=ChangingBrush(7,seed,count);
            Check(peak[0]<.007&&peak[1]<.002&&peak[2]<.03&&wave[0]<.010&&wave[1]<.003,
                "Hızlanıp yavaşlayan dokunuşun bellek payı, değişken kare aralıklarında iki yönde de ölçülüyor");
            Check(dip[0]<.027&&dip[1]<.007&&gradual[0]<.041,
                "Ortada yavaşlayan geçişler ve uzun yumuşak uçlar, aynı ortalama hızdaki düz geçişten ayrılıyor");
            Check(steady[0]<.006&&ramp[0]<.005&&rising[0]<.012&&sudden[0]<.025,
                "Sabit ve tek yönde artan hızda, ani hız değişiminde ve yinelenen damgalarda tek temas korunuyor");
        }

        static void StrokeVelocityChecks(){
            VariableBrushChecks();
            LocalBrushChecks();
            LocalBrushTransfer();
            double mean,unused;
            var line=PixelRamp(.04,false,16,out mean);
            var back=PixelRamp(.04,true,16,out unused);
            double result=line.Refine(.02,.16,.3);
            Check(Near(result,.16*mean)&&Near(result,back.Refine(.02,.16,.3))&&
                result==line.Refine(.02,.16,.3)&&line.Refine(.02,.16,.01)==.02,
                "İvmeli piksel geçişinin mesafe ağırlıklı hızı zaman tersine çevrildiğinde korunuyor");
            var shortLine=PixelRamp(.04,false,4,out unused);
            Check(shortLine.Refine(.02,.04,.3)==.02,
                "Dört veya daha az geçişten ivme kestirilmiyor");
            foreach(var end in new[]{new Point(15,0),new Point(16,6),new Point(16.5,0)}){
                var broken=line;var touch=new TouchSense();
                touch.Sample(new Point(16,0),100,0,ContactSite.Head,1.17);
                touch.Sample(end,100,0,ContactSite.Head,1.18);
                broken.Add(touch,1.18,.01);
                if(broken.Rest(.3)||broken.Refine(.02,.17,.3)!=.02)
                    throw new Exception("Geçersiz doğrultuda ivme düzeltmesi");
            }
            Check(line.Rest(.3),"Dönüş, köşe ve kesirli adım aynı ivmeli piksel çizgisine eklenmiyor");
            foreach(bool rapid in new[]{false,true}){
                double error=0,gap=0;int samples=0;
                foreach(int hz in new[]{80,120})for(int seed=17;seed<=64;seed++){
                    double target;
                    var first=RampContact(seed,hz,rapid,false,false,out target);
                    var second=RampContact(seed,hz,rapid,true,false,out unused);
                    double v=CursorFraction(first),u=CursorFraction(second);
                    error+=.5*(Math.Abs(v-target)+Math.Abs(u-target));
                    gap+=Math.Abs(v-u);samples++;
                    if(seed>20)continue;
                    var repeat=RampContact(seed,hz,rapid,false,true,out unused);
                    if(!ContactState(first.Mind.Senses.Contact).SequenceEqual(ContactState(repeat.Mind.Senses.Contact))||
                        CursorFraction(repeat)!=v)throw new Exception("Tekrarlı damga ivmeli teması değiştirdi");
                }
                Console.WriteLine("    İvmeli temas · {0} çift, doyum {1}, hız hatası {2:F6}, yön farkı {3:F6}",
                    samples,rapid,error/samples,gap/samples);
                Check(samples==96&&error/samples<(rapid?.018:.024)&&gap/samples<(rapid?.012:.02),
                    "Düzensiz 80 ve 120 Hz geçişler tek temas bırakıyor, ters sıra ve piksel hatası sınırlı · "+rapid);
            }
        }
    }
}
