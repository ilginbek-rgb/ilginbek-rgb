using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static RoomItem TurnItem(double? angle,double x=0,int hue=0,int kind=41){
            var a=new double[Appearance.Width];a[hue]=1;a[Appearance.Hues+1]=1;
            return new RoomItem{Class=kind,X=x,Attributes=a,MotionDirection=angle,
                Bounds=new System.Drawing.Rectangle(20,30,40,40),VisibleExtent=new System.Drawing.SizeF(.2f,.2f)};
        }
        static void TurnSample(Bird b,double at,RoomItem item,double delay=0){
            At(b,at+delay);
            CameraView(b,item==null?new RoomItem[0]:new[]{item},delay);
        }
        static void TurnStart(Bird b,double at,double angle){
            TurnSample(b,at,TurnItem(null));
            TurnSample(b,at+1.25,TurnItem(angle,.01));
        }
        static void MotionTurnChecks(string dir){
            var b=Fresh();var m=b.Mind.Vision;
            TurnStart(b,100,0);
            for(int i=1;i<=200;i++)TurnSample(b,101.25+i*.005,TurnItem(Math.PI));
            bool quiet=m.Turns.Count==0;
            TurnSample(b,102.5,TurnItem(Math.PI/2),1.8);
            var fit=m.Turns.Single();
            for(int i=0;i<48;i++)TurnSample(b,104.4+.01*i,TurnItem(Math.PI));
            Check(quiet&&fit.Evidence==1&&fit.Confidence==0&&Near(fit.Sine,1)&&fit.Gain==0&&
                fit.Finish.Evidence==1&&fit.Finish.Advantage==0&&fit.Finish.Gap==0&&Near(fit.Finish.Y,1)&&
                Near(m.Directions.Sum(),1)&&m.Encounters[41]==1,
                "İlk dönüş tek iz bırakıyor, erken ve yinelenen kareler ile teslim gecikmesi kanıtı çoğaltmıyor");

            for(int i=0;i<10;i++){
                double at=140+30*i;
                TurnStart(b,at,.25);
                var next=TurnItem(0);
                if(i==0)next.Clipped=true;
                if(i==1)next=TurnItem(null);
                if(i==2)next=TurnItem(double.NaN);
                if(i==3)next=TurnItem(.1,.8);
                if(i==4)next=TurnItem(0,0,3);
                if(i==5)next.Twins=new[]{TurnItem(.1,-.28),TurnItem(.2,.28)};
                if(i==6)next=null;
                if(i==7)b.Attention.Language.NewCameraSeries(b.ObservationTime);
                if(i==8)next.AppearanceDeferred=true;
                TurnSample(b,at+(i==9?3.251:2.5),next);
                TurnSample(b,at+3.45,TurnItem(.2));
            }
            Check(fit.Evidence==1&&fit.Second==0&&fit.Axis.Evidence==1&&fit.Axis.Gain==0&&
                fit.Finish.Evidence==1&&fit.Finish.Second==0&&m.Valid(b.ObservationTime),
                "Örtülü, ölçülemeyen, karışan veya kesilen hareketin yerine sonraki kare seçilmiyor");
            TurnSample(b,500,TurnItem(null));TurnSample(b,501.25,TurnItem(.3),1.2);
            TurnSample(b,503.25,TurnItem(.3+Math.PI/2));
            Check(Near(fit.Evidence,1.9)&&Near(fit.Sine,1.9)&&Near(fit.Advantage,.75)&&fit.Gain==0,
                "İki saniye sınırındaki dönüş önce geçmiş tahmini sınayıp sonra öğreniliyor");
            Check(Near(fit.Axis.Evidence,1.9)&&Near(fit.Axis.RelativeGain,.75)&&
                Near(fit.Axis.FixedGain,Math.Cos(2*.3)-.25)&&fit.Axis.Gain==0,
                "İlk iki dönüş yalnızca önceki eksenleri sınayıp henüz ortak tahmine güven eklemiyor");
            double cosine=fit.Axis.Cosine;fit.Axis.Cosine=0;
            bool invalid=!m.Valid(b.ObservationTime);fit.Axis.Cosine=cosine;
            Check(invalid&&m.Valid(b.ObservationTime),"Öğrenilen işaretli dönüşlerle bağdaşmayan eksen toplamı reddediliyor");
            TurnTransfer(dir);
            TurnFromRetina();
            TurnAxisTransfer(dir);
            TurnAxesFromRetina();
            FinishHeadingTransfer(dir);
            ReflectedMotionChecks(dir);
        }
        static void ReflectedMotionChecks(string dir){
            var original=Fresh();
            int samples=0;
            foreach(bool signed in new[]{true,false})foreach(int count in new[]{2,8}){
                var b=signed&&count==8?original:Fresh();
                var m=b.Mind.Vision;var goal=b.Target;var action=b.Action;var intent=b.Mind.Intention;
                for(int i=0;i<64;i++){
                    double start=WrapFlow((i%count)*Math.PI/4),at=100+30*i;
                    double end=WrapFlow(.37-start+(!signed&&(i/count+i)%2==1?Math.PI:0));
                    TurnStart(b,at,start);TurnSample(b,at+2.5,TurnItem(end,.03));
                }
                var history=m.Turns.Single();var reflection=history.Finish.Reflection;
                double before=reflection.Relative.Gap,axis=history.Axis.Reflection.Fixed.Gap;
                for(int i=0;i<96;i++){
                    double start=WrapFlow((i+.5)*Math.PI/48),end=.37-start;
                    var p=m.AnticipateTurn(41,CameraEpoch,start);
                    var target=new Vector(Math.Cos(end),Math.Sin(end));
                    if((signed?p.Prediction*target<.75:p.Prediction.Length>1e-8)||
                        p.AxisPrediction*MotionForecast.DoubleAngle(target)<.75)
                        throw new Exception("Ters yönde değişen hareketin ekseni ve yönü karıştı");
                    samples++;
                }
                if(before!=reflection.Relative.Gap||axis!=history.Axis.Reflection.Fixed.Gap||
                    reflection.Evidence!=history.Evidence||m.AnticipateTurn(42,CameraEpoch,1).Prediction.Length!=0||
                    b.Target!=goal||b.Action!=action||b.Mind.Intention!=intent||!m.Valid(b.ObservationTime))
                    throw new Exception("Görsel hareketin aktarımı sırasında kanıt veya karar değişti");
            }
            Check(samples==384,"384 yeni açıda ilk yöne ters değişen ikinci açı öğreniliyor, iki ucu eşit sıklıkta görülen eksene yön atanmıyor");

            var disk=new Store(Path.Combine(dir,"reflected-flow"));disk.Save(original);
            var copy=Store.Read(disk.FileName);var vision=copy.Mind.Vision;var fit=vision.Turns.Single();
            var old=original.Mind.Vision.AnticipateTurn(41,CameraEpoch,.9);
            var restored=vision.AnticipateTurn(41,CameraEpoch,.9);
            Check(vision.Valid(copy.ObservationTime)&&restored.Prediction==old.Prediction&&restored.AxisPrediction==old.AxisPrediction,
                "İki yöne ait ortak ölçümler ve hata karşılaştırmaları kayıttan dönüyor");
            var h=fit.Finish.Reflection;var a=fit.Axis.Reflection;
            double cosine=a.Cosine,sine=a.Sine,gap=h.Fixed.GapSecond,mass=h.Evidence;
            a.Cosine=-sine;a.Sine=cosine;bool bad=!vision.Valid(copy.ObservationTime);a.Cosine=cosine;a.Sine=sine;
            h.Fixed.GapSecond=0;bad&=!vision.Valid(copy.ObservationTime);h.Fixed.GapSecond=gap;
            h.Evidence+=1;bad&=!vision.Valid(copy.ObservationTime);h.Evidence=mass;
            a.Relative.Distance=double.NaN;bad&=!vision.Valid(copy.ObservationTime);
            Check(bad,"Eksenle tutarsız yön, geçersiz hata, fazla örnek ve bozuk uzaklık kabul edilmiyor");
            fit.Finish.Reflection=fit.Axis.Reflection=null;disk.Save(copy);
            var prior=Store.Read(disk.FileName);
            var first=prior.Mind.Vision.Turns.Single();
            if(first.Finish.Reflection!=null||first.Axis.Reflection!=null)
                throw new Exception("Eski kayda yeni karşılaşma eklendi");
            // A recently changed outcome can be easier to fit on a short
            // suffix. One starting axis still cannot distinguish the maps.
            for(int i=0;i<24;i++){
                double start=WrapFlow(.31+(i%2)*Math.PI),at=2200+30*i;
                TurnStart(prior,at,start);TurnSample(prior,at+2.5,TurnItem(WrapFlow(1.7-start)));
                var p=prior.Mind.Vision.AnticipateTurn(41,CameraEpoch,1.3);
                if(p.Prediction!=first.Finish.Combine(p.FixedHeading,p.Candidate,first.Confidence)||
                    p.AxisPrediction!=first.Axis.Combine(p.FixedAxis,p.RelativeAxis)||
                    i==0&&(first.Finish.Reflection.Evidence!=1||first.Axis.Reflection.Evidence!=1))
                    throw new Exception("Önceki gözlemler tek eksenli yeni ilişkiyi doğruladı");
            }
            Check(prior.Mind.Vision.Valid(prior.ObservationTime),"Eski belleğin ardından tek başlangıç ekseniyle görülen 24 hareket fazladan güven kazanmıyor");

            double min=1;
            for(int i=0;i<80;i++){
                double start=WrapFlow(i*Math.PI/4),at=2300+30*i;
                TurnStart(original,at,start);
                TurnSample(original,at+2.5,TurnItem(WrapFlow(start+.87)));
                min=Math.Min(min,original.Mind.Vision.AnticipateTurn(41,CameraEpoch,0).Prediction.Length);
            }
            var last=original.Mind.Vision.AnticipateTurn(41,CameraEpoch,.7);
            Check(min<.1&&last.Prediction.Y>.75&&original.Mind.Vision.Valid(original.ObservationTime),
                "İlişki değişince ters yön tahmini zayıflıyor ve sonraki karşılaşmalarda sabit açılı dönüş öğreniliyor");
        }
        static void FinishHeadingTransfer(string dir){
            int seen=0;
            foreach(bool fixedEnd in new[]{true,false}){
                var b=Fresh();var m=b.Mind.Vision;
                var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                // Two nearby starts make both explanations look useful.
                // Test their predictions far from either training direction.
                for(int i=0;i<64;i++){
                    double start=i%2*Math.PI/4,at=100+30*i;
                    TurnStart(b,at,start);
                    TurnSample(b,at+2.5,TurnItem(fixedEnd?.41:start+.41));
                }
                var fit=m.Turns.Single();var f=fit.Finish;
                double before=f.Evidence,gap=f.Gap,loss=0;
                for(int i=0;i<96;i++){
                    double start=WrapFlow((i+.5)*Math.PI/48),end=fixedEnd?.41:start+.41;
                    var p=m.AnticipateTurn(41,CameraEpoch,start);
                    var expected=new Vector(Math.Cos(end),Math.Sin(end));
                    if(!(p.Prediction*expected>.75))throw new Exception("İkinci yön karıştı");
                    loss+=(expected-p.Prediction).LengthSquared;
                    seen++;
                }
                if(!(loss/96<.05&&fit.Confidence>0&&f.Advantage>0&&(fixedEnd?gap>0:gap<0)&&
                    f.Evidence==before&&f.Gap==gap&&b.Action==action&&b.Target==goal&&b.Mind.Intention==intent&&
                    m.AnticipateTurn(42,CameraEpoch,.9).Prediction.Length==0&&m.Valid(b.ObservationTime)))
                    throw new Exception("İkinci yönün aktarımı veya kanıt sınırı");
                if(fixedEnd)FinishHeadingStorage(b,dir);
            }
            Check(seen==192,"Yakın iki başlangıçtan 192 yeni örneğe aktarımda sabit ikinci yönle göreli dönüş ayrılıyor");
            var one=Fresh();
            for(int i=0;i<48;i++){
                TurnStart(one,100+30*i,.33);
                TurnSample(one,102.5+30*i,TurnItem(.79));
            }
            var familiar=one.Mind.Vision.AnticipateTurn(41,CameraEpoch,.33);
            var opposite=one.Mind.Vision.AnticipateTurn(41,CameraEpoch,.33-Math.PI);
            var history=one.Mind.Vision.Turns.Single();
            Check(familiar.Prediction.Length>.75&&Near(familiar.Prediction.Length,history.Confidence*familiar.Candidate.Length)&&
                opposite.Prediction.Length<1e-8&&opposite.AxisPrediction.Length>.75,
                "Tek başlangıçtan iki kez güven kazanılmıyor, karşı yönde eksen bilinirken yön belirsiz kalıyor");
        }
        static void FinishHeadingStorage(Bird b,string dir){
            var store=new Store(Path.Combine(dir,"finish-heading"));store.Save(b);
            var copy=Store.Read(store.FileName);var m=copy.Mind.Vision;
            var fit=m.Turns.Single();var f=fit.Finish;
            Check(f!=null&&m.Valid(copy.ObservationTime)&&
                m.AnticipateTurn(41,CameraEpoch,-2).Prediction==b.Mind.Vision.AnticipateTurn(41,CameraEpoch,-2).Prediction,
                "İkinci hareketin yönü ve aynı ölçümdeki hata farkları kayıtla dönüyor");
            double x=f.X,y=f.Y,dist=f.Distance,gap=f.Gap;
            f.X=-y;f.Y=x;bool bad=!m.Valid(copy.ObservationTime);f.X=x;f.Y=y;
            f.Gap-=.001;bad&=!m.Valid(copy.ObservationTime);f.Gap=gap;
            f.Distance=0;bad&=!m.Valid(copy.ObservationTime);
            f.Distance=double.NaN;bad&=!m.Valid(copy.ObservationTime);f.Distance=dist;
            Check(bad&&m.Valid(copy.ObservationTime),"Eksenle çelişen yön, tutarsız hata farkı ve geçersiz tahmin uzaklığı reddediliyor");
            var previous=fit.Confidence*fit.Candidate(new Vector(1,0));
            fit.Finish=null;store.Save(copy);
            var old=Store.Read(store.FileName);var prior=old.Mind.Vision;
            bool clean=prior.Turns.Single().Finish==null&&prior.AnticipateTurn(41,CameraEpoch,0).Prediction==previous;
            TurnStart(old,2150,.3);TurnSample(old,2152.5,TurnItem(-.6));
            var first=prior.Turns.Single().Finish;
            Check(clean&&first.Evidence==1&&first.Advantage==0&&first.Gap==0&&first.Distance==0&&prior.Valid(old.ObservationTime),
                "Eski kaydın göreli tahmini korunuyor, yeni yön belleği yalnız yeni çiftle başlıyor");
        }
        static void TurnAxesFromRetina(){
            const int w=210,h=150;
            var region=new System.Drawing.Rectangle(30,26,174,94);
            var original=RetinalPattern(w,h,0);
            var angles=new double[4];
            for(int i=0;i<4;i++){
                int shift=i<2?3:-3;
                var moved=RetinalPattern(w,h,shift);
                if(i%2==1)for(int y=0;y<h;y++)
                    Buffer.BlockCopy(original,4*w*y,moved,4*w*((y+h+shift)%h),4*w);
                var eye=new Retina();eye.Read(original,w,h,null,CameraEpoch,100);
                angles[i]=eye.Read(moved,w,h,null,CameraEpoch.AddSeconds(.08),100.08).LocalDirection(region).Value;
            }
            var b=Fresh();var m=b.Mind.Vision;
            for(int i=0;i<48;i++){
                int start=i%4,finish=(start+(i/4%2==0?1:3))%4;
                TurnStart(b,100+30*i,angles[start]);
                TurnSample(b,102.5+30*i,TurnItem(angles[finish]));
            }
            foreach(double angle in angles){
                var p=m.AnticipateTurn(41,CameraEpoch,angle);
                if(p.Prediction.Length>1e-8||p.AxisPrediction*MotionForecast.DoubleAngle(p.Start)>-.75)
                    throw new Exception("Retina ölçümü dönüş eksenine aktarılmadı");
            }
            Check(m.ExpectMotion(41).Axis.Predicted.Length<1e-8&&m.Valid(b.ObservationTime),
                "Dört retina akışında başlangıç ekseni ve dönüş tarafı belirsizken sonraki eksen öngörülüyor");
            var second=Fresh();var vision=second.Mind.Vision;
            for(int i=0;i<48;i++){
                TurnStart(second,100+30*i,angles[i%4]);
                TurnSample(second,102.5+30*i,TurnItem(angles[1],.03));
            }
            var target=new Vector(Math.Cos(angles[1]),Math.Sin(angles[1]));
            Check(m.Directions.SequenceEqual(vision.Directions)&&m.Encounters.SequenceEqual(vision.Encounters)&&
                vision.ExpectMotion(41).Heading.Predicted.Length<1e-8&&
                angles.All(a=>vision.AnticipateTurn(41,CameraEpoch,a).Prediction*target>.75)&&vision.Valid(second.ObservationTime),
                "Aynı ilk retina akışlarından sonra ikinci hareketin sabit yönü ayrı öğreniliyor");
        }
        static void TurnAxisTransfer(string dir){
            int checks=0,changed=0;
            foreach(string mode in new[]{"relative","fixed","both"}){
                var b=Fresh();var m=b.Mind.Vision;
                var goal=b.Target;var action=b.Action;var intent=b.Mind.Intention;
                for(int i=0;i<64;i++){
                    double start=mode=="both"?0:WrapFlow((i%8)*Math.PI/4);
                    // Both signs of the same ending axis occur at each start.
                    double end=WrapFlow((mode=="fixed"?.41:start+.41)+((i/8+i)%2==0?0:Math.PI));
                    TurnStart(b,100+30*i,start);TurnSample(b,102.5+30*i,TurnItem(end,.03));
                }
                var f=m.Turns.Single();var axis=f.Axis;double evidence=axis.Evidence,score=axis.Gain;
                if(mode=="both"){
                    // At one familiar start both models have the same fit.
                    // At an orthogonal start they make incompatible forecasts.
                    Check(m.AnticipateTurn(41,CameraEpoch,0).AxisPrediction.Length>.75&&
                        m.AnticipateTurn(41,CameraEpoch,Math.PI/2).AxisPrediction.Length<1e-8,
                        "Tek başlangıç ekseniyle eşit destek alan iki açıklama dik bir başlangıçta uyuşmayınca güven sönüyor");
                    continue;
                }
                double loss=0;
                for(int i=0;i<96;i++){
                    double start=WrapFlow((i+.5)*Math.PI/48),end=mode=="fixed"?.41:start+.41;
                    var p=m.AnticipateTurn(41,CameraEpoch,start);
                    var reversed=m.AnticipateTurn(41,CameraEpoch,WrapFlow(start+Math.PI));
                    var target=new Vector(Math.Cos(2*end),Math.Sin(2*end));
                    if(p.Prediction.Length>1e-8||(p.AxisPrediction-reversed.AxisPrediction).Length>1e-8||
                        !(target*p.AxisPrediction>.75))throw new Exception("Eksen ve yön karıştı");
                    loss+=(target-p.AxisPrediction).LengthSquared;
                    checks++;
                }
                if(loss/96>.05||score<8||axis.Evidence!=evidence||axis.Gain!=score||
                    (mode=="fixed"?axis.FixedGain<=axis.RelativeGain:axis.RelativeGain<=axis.FixedGain)||
                    m.AnticipateTurn(42,CameraEpoch,0).AxisPrediction.Length!=0||
                    b.Action!=action||b.Target!=goal||b.Mind.Intention!=intent||!m.Valid(b.ObservationTime))
                    throw new Exception("Eksen aktarımı eski ölçüme veya karara karıştı");
                Console.WriteLine("    Eksen · {0} · 96 yeni açı · hata {1:F6}",mode,loss/96);
                if(mode=="fixed")TurnAxisStorage(b,dir);
                double weakest=1;
                for(int i=0;i<64;i++){
                    double start=WrapFlow((i%8)*Math.PI/4),at=2300+30*i;
                    double end=WrapFlow((mode=="fixed"?.41:start+.41)+Math.PI/2+((i/8+i)%2==0?0:Math.PI));
                    TurnStart(b,at,start);TurnSample(b,at+2.5,TurnItem(end,.03));
                    weakest=Math.Min(weakest,m.AnticipateTurn(41,CameraEpoch,0).AxisPrediction.Length);
                }
                var after=m.AnticipateTurn(41,CameraEpoch,0).AxisPrediction;
                if(weakest<1e-8&&after*new Vector(Math.Cos(.82),Math.Sin(.82))<-.7)changed++;
            }
            Check(checks==192,"192 yeni yönde sabit eksen ile ilk harekete göre dönen eksen ayrılıyor, yön ve karar değişmiyor");
            Check(changed==2,"İki farklı eksen ilişkisi değiştiğinde önce eski destek sönüyor, sonra yeni doğrultu öğreniliyor");
        }
        static void TurnAxisStorage(Bird b,string dir){
            var store=new Store(Path.Combine(dir,"turn-axis"));store.Save(b);
            var copy=Store.Read(store.FileName);var m=copy.Mind.Vision;var f=m.Turns.Single();var a=f.Axis;
            var expected=b.Mind.Vision.AnticipateTurn(41,CameraEpoch,-.1).AxisPrediction;
            Check(expected==m.AnticipateTurn(41,CameraEpoch,-.1).AxisPrediction&&m.Valid(copy.ObservationTime),
                "Ölçülen iki eksen ve karşılaşma öncesi güven ağırlıkları kayıtla dönüyor");
            a.Evidence+=1;bool bad=!m.Valid(copy.ObservationTime);a.Evidence-=1;
            double second=a.FixedSecond;a.FixedSecond=0;bad&=!m.Valid(copy.ObservationTime);a.FixedSecond=second;
            double sine=a.Sine;a.Sine=double.NaN;bad&=!m.Valid(copy.ObservationTime);a.Sine=sine;
            a.X=11;bad&=!m.Valid(copy.ObservationTime);
            f.Axis=null;store.Save(copy);
            var legacy=Store.Read(store.FileName);var prior=legacy.Mind.Vision;
            bool clean=prior.Turns.Single().Axis==null&&prior.AnticipateTurn(41,CameraEpoch,0).AxisPrediction.Length==0;
            TurnStart(legacy,2150,0);TurnSample(legacy,2152.5,TurnItem(.7));
            var first=prior.Turns.Single().Axis;
            Check(bad&&clean&&first.Evidence==1&&first.FixedGain==0&&first.RelativeGain==0&&
                first.Gain==0&&prior.Valid(legacy.ObservationTime),
                "Bozuk eksen kayıtları reddediliyor, eski yön kayıtlarına geçmiş eksen çifti eklenmiyor");
        }
        static void TurnTransfer(string dir){
            var b=Fresh();var m=b.Mind.Vision;var control=Fresh();
            var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            for(int i=0;i<48;i++){
                double start=WrapFlow((i%8)*Math.PI/4),at=100+30*i;
                TurnStart(b,at,start);TurnStart(control,at,start);
                TurnSample(b,at+2.5,TurnItem(WrapFlow(start-Math.PI/2),.03));
                TurnSample(control,at+2.5,TurnItem(null,.03));
            }
            double worst=0,loss=0;
            for(int i=0;i<96;i++){
                double start=WrapFlow((i+.5)*Math.PI/48);
                var p=m.AnticipateTurn(41,CameraEpoch,start).Prediction;
                var target=new Vector(Math.Sin(start),-Math.Cos(start));
                worst=Math.Max(worst,Math.Abs(Vector.AngleBetween(p,target)));
                loss+=(target-p).LengthSquared;
            }
            var f=m.Turns.Single();
            Console.WriteLine("    Yön değişimi · 96 yeni açı · hata {0:F6} · güven ağırlığı {1:F6}",loss/96,f.Confidence);
            Check(worst<.00001&&loss/96<.06&&f.Gain>8&&m.AnticipateTurn(42,CameraEpoch,1).Prediction.Length==0&&
                m.Directions.SequenceEqual(control.Mind.Vision.Directions)&&m.Encounters.SequenceEqual(control.Mind.Vision.Encounters)&&
                b.Seed==control.Seed&&action==b.Action&&goal==b.Target&&intent==b.Mind.Intention&&
                b.Attention.Language.VisualInterest(b)==control.Attention.Language.VisualInterest(control),
                "96 ayrı başlangıç yönüne aktarım sınıfa özgü kalıyor, ilk ölçüm, dikkat ve karar değişmiyor");
            var folder=new Store(Path.Combine(dir,"turn"));
            TurnStart(b,1600,.2);folder.Save(b);
            var copy=Store.Read(folder.FileName);var restored=copy.Mind.Vision;
            var before=restored.Turns.Single().Evidence;
            TurnSample(copy,1602.5,TurnItem(.2));
            Check(restored.Turns.Single().Evidence==before&&restored.Turns.Single().Confidence==f.Confidence&&
                !File.ReadAllText(folder.FileName).Contains("PendingTurn")&&restored.Valid(copy.ObservationTime),
                "Dönüş bağlantıları kayıttan dönerken tamamlanmamış görüntü çifti taşınmıyor");
            var bad=restored.Turns.Single();restored.Turns.Add(bad);
            bool invalid=!restored.Valid(copy.ObservationTime);restored.Turns.RemoveAt(1);
            double s=bad.Sine;bad.Sine=11;invalid&=!restored.Valid(copy.ObservationTime);bad.Sine=s;
            bad.Second=double.NaN;invalid&=!restored.Valid(copy.ObservationTime);
            restored.Turns.Clear();folder.Save(copy);
            var old=Store.Read(folder.FileName);
            Check(invalid&&old.Mind.Vision.Turns.Count==0&&!File.ReadAllText(folder.FileName).Contains("<Turns")&&
                old.Mind.Vision.Directions.SequenceEqual(restored.Directions),
                "Bozuk veya yinelenen dönüş kaydı reddediliyor, önceki yön belleği geriye dönük kanıt üretmiyor");
            double weakest=1;
            for(int i=0;i<52;i++){
                double start=WrapFlow(i*Math.PI/4),at=1700+30*i;
                TurnStart(b,at,start);
                TurnSample(b,at+2.5,TurnItem(WrapFlow(start+Math.PI/2)));
                weakest=Math.Min(weakest,f.Confidence);
            }
            Check(weakest==0&&m.AnticipateTurn(41,CameraEpoch,0).Prediction.Y>.65&&m.Valid(b.ObservationTime),
                "Yön değişimleri tersine döndüğünde eski bağlantının desteği sönüyor, yeni doğrultu öğreniliyor");
        }
        static void TurnFromRetina(){
            var b=Fresh();var m=b.Mind.Vision;
            const int w=210,h=150;
            var region=new System.Drawing.Rectangle(30,26,174,94);
            Func<int,double?> sample=shift=>{
                var eye=new Retina();eye.Read(RetinalPattern(w,h,0),w,h,null,CameraEpoch,100);
                return eye.Read(RetinalPattern(w,h,shift),w,h,null,CameraEpoch.AddSeconds(.08),100.08).LocalDirection(region);
            };
            double left=sample(3).Value,right=sample(-3).Value;
            for(int i=0;i<32;i++){
                double at=100+i*30;
                TurnStart(b,at,i%2==0?left:right);
                TurnSample(b,at+2.5,TurnItem(i%2==0?right:left));
            }
            var p=m.AnticipateTurn(41,CameraEpoch,left);
            Check(m.ExpectMotion(41).Heading.Predicted.Length<1e-8&&p.Start*p.Prediction<-.74&&m.Valid(b.ObservationTime),
                "Yapay retina akışında tek yönlü tercih yokken aynı karşılaşmadaki ters hareket öngörülebiliyor");
        }
    }
}
