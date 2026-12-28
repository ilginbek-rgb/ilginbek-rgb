using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static StrokeInterval IntervalTrace(params Point[] points){
            var interval=new StrokeInterval();var probe=new TouchSense();
            probe.Sample(new Point(),100,1,ContactSite.None,0);
            for(int i=0;i<points.Length;i++){
                double t=(i+1)*.05;
                probe.Sample(points[i],100,0,ContactSite.Head,t);
                interval.Add(probe,t,.05,i==0);
            }
            return interval;
        }

        static Bird IntermittentStroke(int hz,int index,bool rounded,bool repeated,bool interrupted,out double expected){
            var r=new Random(3811*index);var timing=new Random(7247*index);
            double size=70+100*r.NextDouble(),x0=r.NextDouble(),y0=r.NextDouble(),a=2*Math.PI*r.NextDouble();
            double speed=.45+1.35*r.NextDouble();
            var bird=Fresh();var s=bird.Attention;
            var action=bird.Action;int seed=bird.Seed;
            for(int i=0;i<=hz*4;i++){
                double offset=i%hz!=0?.54*(timing.NextDouble()-.5):0;
                double t=(i+offset)/hz;SetAuditoryTime(bird,400+t);
                double d=0;
                for(int j=0;j<4;j++)d+=(j%2==0?1:-1)*.1*speed*size*Life.Unit(10*(t-1-.3*j));
                double x=x0+d*Math.Cos(a),y=y0+d*Math.Sin(a);
                var p=new Point(rounded?Math.Round(x):x,rounded?Math.Round(y):y);
                if(t>=2.5)bird.Stress=.35;
                bool on=t>1&&t<=2;
                for(int j=0;j<(repeated?3:1);j++){
                    s.Touch.Sample(p,size,on?0:1,on?ContactSite.Head:ContactSite.None,bird.ObservationTime);
                    s.ObserveSenses(bird,!interrupted||t<1.75||t>2.1,false);
                }
            }
            if(!bird.Mind.Senses.Contact.Valid()||seed!=bird.Seed||bird.Action!=action||bird.VocalMotif!=0)
                throw new Exception("Aralıklı temas kaydı veya seçim değişti");
            expected=speed/2.4;
            return bird;
        }

        static void StrokeIntervalChecks(){
            StrokeVelocityChecks();
            // Fractional deltas throughout. Integer steps also carry pixel uncertainty.
            var straight=IntervalTrace(new Point(2.25,0),new Point(6.75,0),new Point(11.25,0),new Point(13.5,0));
            double prior=.135*.675/2.4;
            double corrected=straight.Refine(prior,.135,true,true);
            Check(!straight.Rest(.04)&&straight.Rest(.15)&&straight.Refine(prior,.135,false,false)==prior&&
                Near(corrected,.135*.9/2.4)&&straight.Refine(prior,.135,true,true)==corrected,
                "İki yarım uç aralığı yalnız duraklama kanıtıyla düzeltiliyor, okuma yeni hareket sayılmıyor");

            var corner=IntervalTrace(new Point(2.5,0),new Point(2.5,5),new Point(2.5,7.5));
            var turn=IntervalTrace(new Point(2.5,0),new Point(7.5,0),new Point(2.5,0));
            var variable=IntervalTrace(new Point(2.5,0),new Point(6,0),new Point(13.5,0),new Point(15,0));
            var jump=IntervalTrace(new Point(15,0));
            Check(new[]{corner,turn,variable,jump}.All(i=>i.Refine(prior,.15,true,true)==prior),
                "Köşe, yön dönüşü, değişken iç hız ve tek adım sabit hızlı geçişe dönüştürülmüyor");

            double peak=0,pixel=0,exact=0,fast=0;int samples=0;
            foreach(int hz in new[]{20,40,80,120})for(int i=1;i<=64;i++){
                double target;
                var measured=IntermittentStroke(hz,i,true,false,false,out target);
                double error=Math.Abs(CursorFraction(measured)-target);
                pixel+=error;peak=Math.Max(peak,error);samples++;
                var original=IntermittentStroke(hz,i,false,false,false,out target);
                double sub=Math.Abs(CursorFraction(original)-target);
                exact+=sub;
                if(hz>=40)fast=Math.Max(fast,sub);
                if(i>4)continue;
                var repeated=IntermittentStroke(hz,i,true,true,false,out target);
                var a=measured.Mind.Senses.Contact;var b=repeated.Mind.Senses.Contact;
                if(!ContactState(a).SequenceEqual(ContactState(b))||
                    !ContactHistoryState(a.Past[HeadCue]).SequenceEqual(ContactHistoryState(b.Past[HeadCue]))||
                    !ContactErrorState(a.Errors[HeadCue]).SequenceEqual(ContactErrorState(b.Errors[HeadCue])))
                    throw new Exception("Tekrarlı damga aralıklı dokunmayı değiştirdi");
            }
            Console.WriteLine("    Aralıklı dokunma · {0} yol · piksel {1:F6}, en büyük {2:F6}, kesirli {3:F6}",
                samples,pixel/samples,peak,exact/samples);
            Check(samples==256&&pixel/samples<.016&&peak<.08&&exact/samples<.003&&fast<1e-7,
                "Düzensiz 20–120 Hz örneklemede bekleme süresi hareket hızını gereksiz düşürmüyor");
            double ignored;
            var interrupted=IntermittentStroke(40,5,true,true,true,out ignored).Mind.Senses.Contact;
            Check(interrupted.Episodes.Sum()==0&&interrupted.Past==null&&interrupted.Errors==null,
                "Dört kısa geçiş tek deneyim kalıyor, kesilen akışta sinir bağlantısı güncellenmiyor");
        }
    }
}
