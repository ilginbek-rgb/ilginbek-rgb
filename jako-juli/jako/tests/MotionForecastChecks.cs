using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void FlowView(Bird b,double t,int kind,double? radians,double lag=0){
            At(b,t+lag);
            CameraView(b,new[]{new RoomItem{Class=kind,MotionDirection=radians}},lag);
        }
        static void FlowEncounter(Bird b,double t,int kind,double? radians){
            FlowView(b,t,kind,null);
            FlowView(b,t+1,kind,radians);
        }
        static void MotionForecastChecks(string dir){
            var bird=Fresh();var m=bird.Mind.Vision;
            var action=bird.Action;var goal=bird.Target;var intent=bird.Mind.Intention;
            FlowEncounter(bird,100,41,0);
            var first=m.ExpectMotion(41);
            Check(m.MotionFits.Count==0&&Near(first.Heading.Basis.X,.5)&&first.Heading.Predicted.Length==0,
                "İlk yerel hareket güven puanı kazanmadan yalnız yön belleğini oluşturuyor");
            FlowEncounter(bird,130,41,0);
            var fit=m.MotionFits.Single();
            var frozen=m.ExpectMotion(41);
            double q=.4*1.9/2.9;
            Check(fit.Evidence==1&&fit.Heading.Gain==0&&Near(frozen.Heading.Predicted.X,q)&&
                Near(frozen.Axis.Predicted.X,q),"İkinci karşılaşma ilk gözlemi sınadıktan sonra ileriye dönük ağırlık oluşuyor");
            FlowEncounter(bird,160,41,null);
            FlowView(bird,162,41,double.NaN);FlowView(bird,163,41,Math.PI+.001);
            FlowView(bird,164,41,0,2.5);
            Check(fit.Evidence==1&&Near(m.Directions.Sum(),1.9),
                "Eksik, geçersiz veya geç teslim edilen yön hareket tahminini puanlamıyor");
            FlowView(bird,165,41,Math.PI,1.8);
            for(int i=1;i<=200;i++)FlowView(bird,166.8+i*.01,41,0);
            Check(Near(fit.Evidence,1.9)&&Near(fit.Heading.Gain,-2*q-q*q)&&Near(fit.Axis.Gain,2*q-q*q)&&
                Near(frozen.Heading.Predicted.X,q)&&Near(m.Directions.Sum(),2.71),
                "Ters yöndeki ilk ölçüm önceden kurulan yön beklentisini zayıflatıp ekseni doğruluyor, 200 ek kare puanı değiştirmiyor");
            FlowEncounter(bird,190,41,null);
            for(int i=2;i<=8;i++)FlowView(bird,190+i,41,null);
            FlowView(bird,198.001,41,0);
            Check(Near(fit.Evidence,1.9)&&bird.Action==action&&bird.Target==goal&&bird.Mind.Intention==intent,
                "Süresi geçen tahmin öğrenmeye katılmıyor, eylem ve hedef aynı kalıyor");
            FlowMemoryRoundTrip(bird,dir);
            RetinalForecasts();
            CircularTransfer();
            UnseenFlowAngles();
            MotionTurnChecks(dir);
        }
        static void FlowMemoryRoundTrip(Bird bird,string dir){
            var store=new Store(Path.Combine(dir,"motion-forecast"));
            store.Save(bird);var copy=Store.Read(store.FileName);
            var restored=copy.Mind.Vision;var m=bird.Mind.Vision;
            var original=m.ExpectMotion(41);var next=restored.ExpectMotion(41);
            Check(restored.Valid(copy.ObservationTime)&&restored.Directions.SequenceEqual(m.Directions)&&
                next.Axis.Predicted==original.Axis.Predicted&&next.Heading.Predicted==original.Heading.Predicted&&
                restored.MotionFits.Single().Heading.Gain==m.MotionFits[0].Heading.Gain&&
                copy.Attention.Language.VisibleKinds(copy.ObservationTime).Length==0&&
                !File.ReadAllText(store.FileName).Contains("MotionForecast"),
                "Kayıt yalnız öğrenilen yön dağılımını ve doğrulama toplamlarını taşıyor, o anki nesne izini taşımıyor");
            var f=restored.MotionFits.Single();restored.MotionFits.Add(f);
            bool invalid=!restored.Valid(copy.ObservationTime);
            restored.MotionFits.RemoveAt(1);f.Heading.Agreement=double.NaN;
            invalid&=!restored.Valid(copy.ObservationTime);
            f.Heading.Agreement=0;f.Evidence=9;
            invalid&=!restored.Valid(copy.ObservationTime);
            f.Evidence=1.9;f.Axis.Gain=4;
            Check(invalid&&!restored.Valid(copy.ObservationTime),
                "Yinelenen sınıf, sayısal bozulma, gözlemi aşan kanıt ve olanaksız kazanç reddediliyor");
            restored.MotionFits.Clear();store.Save(copy);
            var old=Store.Read(store.FileName);
            bool clean=old.Mind.Vision.MotionFits.Count==0&&old.Mind.Vision.Directions.SequenceEqual(m.Directions)&&
                !File.ReadAllText(store.FileName).Contains("MotionFits");
            FlowEncounter(old,240,41,0);
            Check(clean&&old.Mind.Vision.MotionFits.Single().Evidence==1&&old.Mind.Vision.Valid(old.ObservationTime),
                "Eski yön kanalları korunuyor ve geriye dönük başarı yazılmadan ilk yeni ölçümle sınanıyor");
        }
        static void RetinalForecasts(){
            const int w=210,h=150;
            var region=new System.Drawing.Rectangle(30,26,174,94);
            var bird=Fresh();var m=bird.Mind.Vision;var control=Fresh();
            for(int i=0;i<24;i++){
                var eye=new Retina();double at=100+i*30;
                var t=CameraEpoch.AddSeconds(at);
                eye.Read(RetinalPattern(w,h,0),w,h,null,t,at);
                var field=eye.Read(RetinalPattern(w,h,i%2==0?3:-3),w,h,null,t.AddSeconds(.08),at+.08);
                var flow=field.LocalDirection(region);
                if(!flow.HasValue)throw new Exception("Test dokusunda hareket ölçülmedi");
                FlowView(bird,at,41,null);FlowView(bird,at+.08,41,flow);
                FlowView(control,at,41,null);FlowView(control,at+.08,41,null);
                for(int j=1;j<=i;j++){
                    FlowView(bird,at+.08+j*.05,41,flow);
                    FlowView(control,at+.08+j*.05,41,null);
                }
                if(control.Seed!=bird.Seed||control.Attention.Language.VisualInterest(control)!=bird.Attention.Language.VisualInterest(bird))
                    throw new Exception("Yön tahmini nesne ilgisini veya seçim dizisini değiştirdi");
            }
            var p=m.ExpectMotion(41);var f=m.MotionFits.Single();
            Check(m.Encounters[41]==24&&Near(f.Evidence,10*(1-Math.Pow(.9,23)))&&
                p.Heading.Predicted.Length<1e-8&&p.Axis.Predicted.X>.8&&f.Axis.Gain/f.Evidence>.90&&m.Valid(bird.ObservationTime),
                "Retinada 24 kez tersine dönen doku yatay ekseni öngörüyor, sağ veya sol yönüne güven oluşturmuyor");
        }
        static void CircularTransfer(){
            var bird=Fresh();var m=bird.Mind.Vision;
            for(int i=0;i<36;i++){
                FlowEncounter(bird,100+32*i,41,i%2==0?Math.PI-.02:-Math.PI+.02);
                FlowEncounter(bird,105+32*i,42,(i%4-2)*Math.PI/2);
                FlowEncounter(bird,110+32*i,43,i%2==0?Math.PI/2:-Math.PI/2);
            }
            var edge=m.ExpectMotion(41);var mixed=m.ExpectMotion(42);var vertical=m.ExpectMotion(43);
            Check(edge.Heading.Predicted.X<-.85&&Math.Abs(edge.Heading.Predicted.Y)<.01&&
                mixed.Heading.Predicted.Length<1e-8&&mixed.Axis.Predicted.Length<1e-8&&
                vertical.Axis.Predicted.X<-.85&&vertical.Heading.Predicted.Length<1e-8&&m.ExpectMotion(44).Mass==0,
                "Açı sınırında yön korunuyor, dikey gidiş dönüş ile dört yöne dağılan hareket ve yeni sınıf ayrılıyor");
            for(int i=0;i<36;i++)FlowEncounter(bird,1400+32*i,41,0);
            Check(m.ExpectMotion(41).Heading.Predicted.X>.8&&m.ExpectMotion(43).Axis.Predicted==vertical.Axis.Predicted&&
                m.Valid(bird.ObservationTime),"Değişen yöne güven yeni deneyimle geri geliyor, başka bir sınıfın ekseni değişmiyor");
        }
        static double WrapFlow(double angle){
            return Math.Atan2(Math.Sin(angle),Math.Cos(angle));
        }
        static void UnseenFlowAngles(){
            // Hold the centre angle out of the training samples. Three
            // classes get one-way, reversing and four-way motion respectively.
            const int count=96;
            double worst=0,headingGain=0,axisGain=0,quiet=0;
            for(int k=0;k<count;k++){
                var b=Fresh();var m=b.Mind.Vision;
                double centre=Math.PI*(k/48.0-1)+.003;
                for(int n=0;n<28;n++){
                    double jitter=(n%2==0?1:-1)*(.04+.001*n);
                    FlowEncounter(b,100+32*n,1,WrapFlow(centre+jitter));
                    FlowEncounter(b,105+32*n,2,WrapFlow(centre+(n%2==0?.02:Math.PI-.02)));
                    FlowEncounter(b,110+32*n,3,WrapFlow(centre+n*Math.PI/2));
                }
                var single=m.ExpectMotion(1);var reverse=m.ExpectMotion(2);var mixed=m.ExpectMotion(3);
                var target=new Vector(Math.Cos(centre),Math.Sin(centre));
                var line=new Vector(Math.Cos(2*centre),Math.Sin(2*centre));
                var heading=single.Heading.Predicted;
                double h=1-(heading-target).LengthSquared;
                double a=1-(reverse.Axis.Predicted-line).LengthSquared;
                if(h<.95||a<.80||!m.Valid(b.ObservationTime))throw new Exception("Yeni açıda hareket tahmini bozuldu");
                worst=Math.Max(worst,Math.Abs(Vector.AngleBetween(heading,target)));
                headingGain+=h;axisGain+=a;
                quiet=Math.Max(quiet,Math.Max(reverse.Heading.Predicted.Length,
                    Math.Max(mixed.Heading.Predicted.Length,mixed.Axis.Predicted.Length)));
            }
            Console.WriteLine("    Ayrı açılar · {0} merkez, yön kazancı {1:F6}, eksen kazancı {2:F6}, en büyük açı hatası {3:F6}°",
                count,headingGain/count,axisGain/count,worst);
            Check(worst<1&&quiet<1e-8,
                "96 yeni açıda yön ve eksen ayrı aktarılıyor, karşılıklı hareketten tek yön çıkarılmıyor");
        }
    }
}
