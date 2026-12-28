using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird CurvedStroke(int hz,double size,double length,int cycles,double angle,
            double x0,double y0,Random jitter,bool repeat=false,bool interrupted=false){
            var b=Fresh();var s=b.Attention;int seed=b.Seed;var action=b.Action;
            for(int i=0;i<=hz*4;i++){
                double offset=jitter!=null&&i%hz!=0?.54*(jitter.NextDouble()-.5):0;
                double t=(i+offset)/hz;
                SetAuditoryTime(b,400+t);
                double u=Life.Unit(t-1);
                double d=size*length*(1-Math.Cos(2*Math.PI*cycles*u))/(4*cycles);
                var p=new Point(Math.Round(x0+d*Math.Cos(angle)),Math.Round(y0+d*Math.Sin(angle)));
                if(t>=2.5)b.Stress=.35;
                bool on=t>1&&t<=2;
                for(int j=0;j<(repeat?3:1);j++){
                    s.Touch.Sample(p,size,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    s.ObserveSenses(b,!interrupted||t<1.75||t>2.1,false);
                }
            }
            if(!b.Mind.Senses.Contact.Valid()||seed!=b.Seed||action!=b.Action||b.VocalMotif!=0)
                throw new Exception("Yön değiştiren temasın kayıt veya seçim bütünlüğü bozuldu");
            return b;
        }

        static void StrokeMotionChecks(){
            StrokeIntervalChecks();
            var motion=new StrokeMotion();var point=new TouchSense();
            point.Sample(new Point(0,0),100,1,ContactSite.None,0);
            int[] x={1,2,1,0,1};
            for(int i=0;i<x.Length;i++){
                double at=.1*(i+1);
                point.Sample(new Point(x[i],0),100,0,ContactSite.Head,at);
                motion.Add(point,at,.1,i%2==0);
                if(i<4&&motion.Refine(1,.7)!=.7)throw new Exception("Tek dönüş düz geçişi bozdu");
            }
            double expected=.1/2.4;
            Check(Near(motion.Refine(1,expected),expected)&&Near(motion.Refine(1,0),expected*.5)&&
                Near(motion.Refine(1,expected),expected),"Ters yönler hızı sıfırlamıyor ve hız okuması yeni örnek üretmiyor");

            double worst=0;
            foreach(int hz in new[]{20,40,60,80,120,160}){
                var one=CurvedStroke(hz,75,.24,4,0,.66,0,null);
                var repeated=CurvedStroke(hz,75,.24,4,0,.66,0,null,true);
                var a=one.Mind.Senses.Contact;var b=repeated.Mind.Senses.Contact;
                worst=Math.Max(worst,Math.Abs(CursorFraction(one)-.24*Math.PI*Math.PI/(8*2.4)));
                if(!ContactState(a).SequenceEqual(ContactState(b))||
                    !ContactErrorState(a.Errors[HeadCue]).SequenceEqual(ContactErrorState(b.Errors[HeadCue]))||
                    !ContactHistoryState(a.Past[HeadCue]).SequenceEqual(ContactHistoryState(b.Past[HeadCue])))
                    throw new Exception("Aynı damganın yinelenmesi temas belleğini değiştirdi");
            }
            var stopped=CurvedStroke(120,75,.24,4,0,.66,0,null,true,true).Mind.Senses.Contact;
            Check(worst<.015&&stopped.Episodes.Sum()==0&&stopped.Past==null&&stopped.Errors==null,
                "İki piksellik kısa dönüşlerde altı hız ve üçlü okumada tek deneyim var, kesilen akış öğrenilmiyor");

            double sum=0,peak=0;int samples=0;
            foreach(int hz in new[]{20,40,80,120})for(int seed=1;seed<=96;seed++){
                var rng=new Random(3157*seed);
                double angle=rng.NextDouble()*2*Math.PI,x0=rng.NextDouble(),y0=rng.NextDouble();
                double size=70+100*rng.NextDouble(),length=.14+1.3*rng.NextDouble();
                var b=CurvedStroke(hz,size,length,rng.Next(1,5),angle,x0,y0,rng);
                // For sinusoidal displacement at this amplitude the peak
                // speed stays below saturation. Integrating speed squared
                // and dividing by path length yields pi^2 * length / 8.
                double error=Math.Abs(CursorFraction(b)-length*Math.PI*Math.PI/(8*2.4));
                sum+=error;peak=Math.Max(peak,error);samples++;
            }
            Console.WriteLine("    Yön değişimi · {0} iz, ortalama hata {1:F6}, en büyük {2:F6}",samples,sum/samples,peak);
            Check(samples==384&&sum/samples<.012&&peak<.075,
                "Değişken yön, ölçek ve düzensiz zaman aralıklarında hızın mesafeye göre ağırlığı korunuyor");

            double pauseError=0;
            foreach(int hz in new[]{20,40,80,120}){
                var b=Fresh();var s=b.Attention;
                for(int i=0;i<=4*hz;i++){
                    double t=i/(double)hz;SetAuditoryTime(b,400+t);
                    double position=0;
                    for(int j=0;j<4;j++)position+=(j%2==0?1:-1)*10*Life.Unit(10*(t-1-.3*j));
                    bool on=t>1&&t<=2;
                    s.Touch.Sample(new Point(Math.Round(position),0),100,on?0:1,
                        on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    s.ObserveSenses(b,true,false);
                }
                pauseError=Math.Max(pauseError,Math.Abs(CursorFraction(b)-1/2.4));
            }
            Check(pauseError<.025,"Duraklamalı dört ters geçişin hareket süresi ayrı, tamamlanmış deneyim sayısı bir");
        }
    }
}
