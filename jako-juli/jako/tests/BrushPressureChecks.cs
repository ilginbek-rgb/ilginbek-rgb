using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ExamPressure(int hz,int size,double velocity,double angle,double phase,bool quantized,ContactSite site){
            var s=new TouchSense();double peak=0,mass=0,initial=0;bool has=false;
            for(int i=0;i<=3*hz;i++){
                double t=i/(double)hz,x=t*size*velocity*Math.Cos(angle)+phase,y=t*size*velocity*Math.Sin(angle)+phase*.37;
                var p=quantized?new Point(Math.Round(x),Math.Round(y)):new Point(x,y);
                bool on=t>=1&&t<=2;
                s.Sample(p,size,on?0:1,on?site:ContactSite.None,t);
                if(on&&s.Travel>0&&!has){initial=s.Pressure(t);has=true;}
                if(t>=1.2&&t<=2)peak=Math.Max(peak,s.Pressure(t));
                if(t>=1&&t<=3)mass+=s.Pressure(t)/hz;
            }
            return new[]{initial,peak,mass};
        }
        // The post-pause jump ends exactly where uninterrupted motion would.
        // Intermediate stationary readings are the only way to tell them apart.
        static void PauseAndJump(){
            int n=0;double largest=0,pressureError=0;
            foreach(int hz in new[]{20,40,80,160})foreach(double size in new[]{80.0,160.0})
            foreach(int sign in new[]{-1,1})foreach(double rest in new[]{.15,.25,.35}){
                var b=Fresh();var s=b.Attention.Touch;double lastPressure=0;
                for(int i=0;i<=hz*4;i++){
                    double t=i/(double)hz,u=Math.Max(0,t-1);
                    bool jump=i==hz*2+(int)Math.Round(rest*hz);
                    if(u>1)u=t<2+rest?1:1+rest;
                    bool on=t>1&&t<=2+rest;
                    SetAuditoryTime(b,200+t);
                    s.Sample(new Point(sign*Math.Round(u*size*.5),0),size,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    b.Attention.ObserveSenses(b,true,false);
                    if(jump)lastPressure=s.Pressure(b.ObservationTime);
                }
                double target=(.5/2.4+rest*Life.Unit(.5*rest*hz/2.4))/(1+rest);
                double diff=Math.Abs(CursorFraction(b)-target);
                double expected=.86*Life.Unit(.5*rest*hz/2.4)*(1-.65*(1-Math.Exp(-.5/.8))*Math.Exp(-(rest-1.0/hz)/.45));
                pressureError=Math.Max(pressureError,Math.Abs(lastPressure-expected));
                largest=Math.Max(largest,diff);n++;
            }
            Console.WriteLine("    Duraklama · basınç hatası {0:F6}, hız hatası {1:F6}",pressureError,largest);
            Check(n==48&&pressureError<.006&&largest<.005,
                "48 duraklamadan sonraki hızlı temas önceki yavaş geçişin devamı sayılmıyor");
        }
        static double ProbeAdaptation(int hz,int size,double v,double angle,bool pixels,bool rest,bool other){
            var s=new TouchSense();var p=new Point();
            for(int i=0;i<=hz*7;i++){
                double t=i/(double)hz,x=t*size*v*Math.Cos(angle),y=t*size*v*Math.Sin(angle);
                p=pixels?new Point(Math.Round(x),Math.Round(y)):new Point(x,y);
                s.Sample(p,size,0,ContactSite.LeftWing,t);
            }
            if(rest)for(int i=1;i<=hz*2;i++)s.Sample(p,size,0,ContactSite.LeftWing,7+i/(double)hz);
            double end=rest?9.05:7.05;
            s.Sample(new Point(p.X+size*.3,p.Y),size,0,other?ContactSite.RightWing:ContactSite.LeftWing,end);
            return s.Pressure(end);
        }
        static void BrushPressureChecks(){
            HeldPixelVelocityChecks();
            PointerApproachSpeed();
            MovingSurfaceApproach();
            int comparisons=0,weak=0;
            var error=new double[3];var largest=new double[3];
            foreach(double v in new[]{.125,.25,.5,1.0,2.0,3.0})
            foreach(int hz in new[]{20,40,80,160})
            foreach(int size in new[]{100,200})
            foreach(double angle in new[]{0.0,Math.PI/5,-Math.PI/3})
            foreach(double phase in new[]{0,.13,.37,.56,.83})
            foreach(var site in new[]{ContactSite.Beak,ContactSite.Head,ContactSite.LeftWing}){
                var reference=ExamPressure(hz,size,v,angle,phase,false,site);
                var observed=ExamPressure(hz,size,v,angle,phase,true,site);
                double gain=site==ContactSite.Beak?1:site==ContactSite.Head?.86:.72;
                if(!Near(reference[0],gain*(.48+.52*Life.Unit(v/2.4))))
                    throw new Exception("Kesirli başvuru yolu ilk basıncı değiştirdi");
                comparisons++;if(observed[0]<reference[0]*.75)weak++;
                for(int k=0;k<3;k++){
                    double d=Math.Abs(observed[k]-reference[k]);
                    error[k]+=d;largest[k]=Math.Max(largest[k],d);
                }
            }
            Console.WriteLine("    Basınç · zayıf başlangıç {0}/{1}, ortalama ilk {2:F6}, tepe {3:F6}, toplam {4:F6}",
                weak,comparisons,error[0]/comparisons,error[1]/comparisons,error[2]/comparisons);
            Check(comparisons==2160&&weak==0&&largest[0]<.003&&largest[1]<.04&&largest[2]<.01,
                "Piksel aralarında hareketsiz kareler olsa da aynı geçişin başlangıcı, tepesi ve toplam basıncı korunuyor");
            int adaptationCases=0;
            foreach(bool rest in new[]{false,true})foreach(bool other in new[]{false,true}){
                double sum=0,max=0,min=1;int total=0;
                foreach(int hz in new[]{20,40,80,160})
                foreach(int size in new[]{100,200})
                foreach(double v in new[]{.125,.25,.5})
                foreach(double angle in new[]{0,Math.PI/5,-Math.PI/3}){
                    double a=ProbeAdaptation(hz,size,v,angle,true,rest,other);
                    double b=ProbeAdaptation(hz,size,v,angle,false,rest,other);
                    double d=Math.Abs(a-b);
                    total++;sum+=d;max=Math.Max(max,d);min=Math.Min(min,a);
                }
                adaptationCases+=total;
                if(other){
                    if(!Near(min,.72)||max>1e-7)throw new Exception("Alışma diğer kanada yayıldı");
                }else if(rest){
                    if(min<.71||max>.001)throw new Exception("Gerçek duraklamada duyarlılık dönmedi");
                }else{
                    Console.WriteLine("    Alışma · {0} dizide ortalama {1:F6}, en büyük {2:F6}",total,sum/total,max);
                    if(total!=72||min>.3||max>.02)throw new Exception("Kesintisiz geçişte piksel durakları duyarlılığı yeniledi");
                }
            }
            Check(adaptationCases==288,"288 geçişte alışma yalnız temas edilen tarafta birikiyor, gerçek duraklamadan sonra duyarlılık geri geliyor");
            PauseAndJump();
            PendingContactChecks();
        }
        static void HeldPixelVelocityChecks(){
            int cases=0;
            foreach(int x in new[]{-1,0,1})foreach(int y in new[]{-1,0,1}){
                if(x==0&&y==0)continue;
                foreach(int draws in new[]{1,3,6})foreach(double origin in new[]{10.0,10000000.0})
                foreach(bool jump in new[]{false,true}){
                    const double size=50;
                    var touch=new TouchSense();var bird=Fresh();var local=bird.Attention.Touch;
                    double direction=Math.Sqrt(x*x+y*y),final=jump?6:3;
                    Action<double,double> trace=(at,pixel)=>{
                        var p=new Point(x*pixel,y*pixel);SetAuditoryTime(bird,origin+at);
                        var site=at==.12?ContactSite.Beak:ContactSite.None;
                        touch.Sample(p,size,site==ContactSite.None?.5:0,site,bird.ObservationTime);
                        bool on=at<=.12;
                        local.Sample(p,size,on?0:1,on?ContactSite.Head:ContactSite.None,bird.ObservationTime);
                        bird.Attention.ObserveSenses(bird,true,false);
                    };
                    trace(0,0);trace(.04,2);
                    for(int i=1;i<=draws;i++)trace(.04+.06*i/draws,2);
                    trace(.12,final);
                    // The initial two pixels imply 25..75 px/s. At 100 ms
                    // the held reading lowers the upper limit to 30 px/s.
                    double slow=direction*27.5/size/2.4;
                    double expected=jump?1:.48+.52*slow;
                    if(!Near(touch.Pressure(origin+.12),expected))
                        throw new Exception("Duran pikselin hız sınırı sonraki gaga temasına taşınmadı");
                    for(int i=1;i<=15;i++)trace(.12+i*.1,final);
                    double learned=jump?(direction/2.4+2)/3:slow;
                    if(!Near(CursorFraction(bird),learned))throw new Exception("Temas belleği piksel aralığını atladı");
                    cases++;
                }
            }
            Check(cases==96,"96 kısa geçişte sabit piksel aynı hızda sürmeyi ayrı bir hızlı dokunuştan ayırıyor, basınç ve bölgesel hız belleği doğrulanıyor");
        }
        static void PointerApproachSpeed(){
            int paths=0;double worst=0;
            foreach(int hz in new[]{20,60,120,160})foreach(int size in new[]{80,160})
            foreach(int sign in new[]{-1,1})foreach(double speed in new[]{.125,.5,3.2})
            foreach(double inward in new[]{.25,1.0}){
                var s=new TouchSense();
                double end=1+.8/(speed*inward);int measured=0;
                for(int i=0;i<=Math.Ceiling(hz*end);i++){
                    double t=i/(double)hz,x=Math.Round(.27+size*speed*t);
                    double gap=.95+(speed-(x-.27)/size)*inward;
                    s.Sample(new Point(sign*x,0),size,gap,ContactSite.None,t);
                    if(s.Travel==0||gap<.15||gap>.42)continue;
                    double expected=.36*(1-gap/.8)*Life.Unit(inward*speed/1.8);
                    worst=Math.Max(worst,Math.Abs(s.Salience(t)-expected));
                    if(s.Pressure(t)!=0||expected<.03&&s.Activity!=0)throw new Exception("Yaklaşma yüzeye basınç veya fazladan eşik geçişi verdi");
                    measured++;
                }
                if(measured==0)throw new Exception("Yaklaşma yolu ölçülmedi");
                paths++;
            }
            Check(paths==96&&worst<.004,"96 yatay veya eğik yaklaşmada beden boyuna göre ölçülen hız ekranın örnek sıklığından korunuyor · "+worst.ToString("F5"));
            foreach(int sign in new[]{-1,1}){
                var s=new TouchSense();
                for(int i=0;i<80;i++){
                    double gap=i<40?.21:.21+(i-40)*.003;
                    s.Sample(new Point(sign*i,0),100,gap,ContactSite.None,i/60.0);
                    if(s.Activity!=0||s.Salience(i/60.0)!=0)throw new Exception("Teğet veya uzaklaşan hareket yaklaşma üretti");
                }
            }
            Check(true,"Yüzeye paralel ve yüzeyden uzaklaşan imleç geçişleri yaklaşma üretmiyor");
        }
        static void MovingSurfaceApproach(){
            int cases=0;
            foreach(bool vertical in new[]{true,false})foreach(int sign in new[]{-1,1})
            foreach(int normal in new[]{-5,0,8})foreach(int surfaceMotion in new[]{-17,-4,0,4,12}){
                Func<double,double,Point> point=(u,v)=>vertical?new Point(v,u*sign):new Point(u*sign,v);
                Func<double,Rect[]> parts=u=>new[]{Rect.Empty,new Rect(point(u,-80),point(u+24,80))};
                var start=point(0,-7);var end=point(normal,7);
                var first=parts(40);var later=parts(40+surfaceMotion);
                var sense=new TouchSense();
                sense.Sample(start,100,AviaryScene.GapToParts(first,start)/100,ContactSite.None,10);
                double gap=AviaryScene.GapToParts(later,end)/100;
                sense.Sample(end,100,gap,ContactSite.None,10.1,AviaryScene.GapToParts(later,sense.PreviousPoint)/100);
                double speed=Math.Min(normal,normal-surfaceMotion)/10.0;
                double expected=.36*(1-gap/.8)*Life.Unit(speed/1.8);
                if(!Near(sense.Salience(10.1),expected)||sense.Pressure(10.1)!=0||
                    (sense.Activity!=0)!=(expected>.035))
                    throw new Exception("Gövdenin kendi hareketi imleç yaklaşmasına karıştı · "+normal+" / "+surfaceMotion);
                cases++;
            }
            Check(cases==60,"60 göreli harekette yaklaşma için hem mesafe kapanıyor hem de imleç yüzeye doğru ilerliyor");
            foreach(double missing in new[]{double.NaN,double.PositiveInfinity})foreach(bool prior in new[]{false,true}){
                var sense=new TouchSense();
                sense.Sample(new Point(0,0),100,prior?missing:.5,ContactSite.None,10);
                sense.Sample(new Point(12,0),100,.30,ContactSite.None,10.1,prior?.42:missing);
                if(sense.Activity!=0||sense.Salience(10.1)!=0)throw new Exception("Eksik açıklıktan yaklaşma çıkarıldı");
                sense.Sample(new Point(24,0),100,.18,ContactSite.None,10.2,.30);
                if(sense.Activity==0||sense.Salience(10.2)<=0)throw new Exception("Geçerli mesafe ölçümü yeniden alınamadı");
            }
            Check(true,"Önceki veya güncel izdüşümde ölçülemeyen mesafe yaklaşma üretmiyor, sonraki geçerli aralık ölçülüyor");
        }
        static void PendingContactChecks(){
            int cases=0;
            foreach(int hz in new[]{20,40,80,160})foreach(bool enter in new[]{false,true}){
                var s=new TouchSense();var p=new Point(20,30);
                for(int i=0;i<=hz;i++){
                    s.Sample(p,100,0,i<hz/2?ContactSite.None:ContactSite.Head,i/(double)hz);
                    if(s.Activity!=0||s.Pressure(i/(double)hz)!=0)
                        throw new Exception("Sabit imleç altında hareket eden yüzey basınç oluşturdu");
                }
                double now=1+1.0/hz;
                s.Sample(new Point(50,30),100,enter?0:1,enter?ContactSite.Head:ContactSite.None,now);
                double peak=s.Pressure(now);int mask=s.Activity;
                s.Sample(p,100,0,ContactSite.Beak,now);
                if(!Near(peak,enter?.86:0)||mask!=(enter?1<<HeadCue:0)||s.Pressure(now)!=peak||s.Activity!=mask)
                    throw new Exception("Bekleyen başlangıç yanlış yüzeye veya ikinci okumaya aktarıldı");
                s.Sample(p,100,0,ContactSite.Beak,now+.6);
                if(s.Pressure(now+.6)==0&&s.Activity==0&&s.Travel==0)cases++;
            }
            Check(cases==8,"Yüzey tek başına temas başlatmıyor, ilk hareket bir kez algılanıyor ve kesintide iz temizleniyor");
        }
    }
}
