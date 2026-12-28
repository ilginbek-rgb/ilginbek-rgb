using System;
using System.IO;
using System.Linq;
using System.Threading;

namespace Tunek
{
    internal static class LearningTest
    {
        [STAThread] public static int Main(string[] args){
            try{
                Console.OutputEncoding=System.Text.Encoding.UTF8;
                Checks.BridgeTest(args[0]);return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public static partial class Checks
    {
        static void SyncLearning(LocalLearning service){
            using(var done=new ManualResetEventSlim()){
                service.Post(()=>done.Set());
                if(!done.Wait(5000))throw new Exception(service.Status);
            }
        }
        internal static void BridgeTest(string root){
            var dir=Path.Combine(Path.GetTempPath(),"jako-ml-"+Guid.NewGuid().ToString("N"));
            var store=new Store(dir);
            var b=Fresh();b.Water=2;b.Energy=20;
            store.Save(b);b=Store.Read(store.FileName);
            var vision=b.Mind.Vision;
            var cup=new[]{new RoomItem{Class=41,X=.65,Y=.1}};
            var tone=Acoustics.Encode(Tone(180));
            using(var missing=new LocalLearning(dir))Check(!missing.Ready,"Python yoksa yerel davranış korunuyor");
            using(var worker=new LocalLearning(root)){
                if(!SpinWait.SpinUntil(()=>worker.Ready,18000))throw new Exception(worker.Status);
                vision.Worker=worker;
                At(b,50);CameraView(b,cup);
                Check(!vision.Associations.Any(),"Tek kareyle Python'a deneyim yazılmıyor");
                for(int i=0;i<16;i++){
                    var t=100+40*i;
                    At(b,t);CameraView(b,cup);
                    At(b,t+1.25);CameraView(b,cup);Acoustics.Hear(b,tone,"A");
                    At(b,t+1.4);Acoustics.Hear(b,tone,"A");
                    At(b,t+2);b.Attention.Refilled(b,Place.Yemlik);
                    b.Attention.Language.Mark(b,Surrounding.Water);
                    At(b,t+12);CameraView(b,new RoomItem[0]);
                    SyncLearning(worker);
                }
                var motif=b.Sounds.Single();var visual=vision.Associations.Single();
                Check(visual.Class==41&&visual.Trials==16&&motif.Association.Trials==16,
                    "16 ayrı görsel sonuç ve 16 ses sonucu, tekrarsız öğrenildi");
                At(b,800);CameraView(b,cup);At(b,801.25);CameraView(b,cup);
                motif.FoodExpectation=.44;motif.WaterExpectation=0;
                b.Attention.Hear(b,motif);SyncLearning(worker);
                double baseline=vision.Interest(b,41,1.25),current=b.Attention.Language.VisualInterest(b);
                Check(current>baseline&&current<=baseline*1.12001,"Görsel beklenti mevcut ilgiyi sınırlı artırıyor");
                Check(b.Attention.ExpectedBowl(b.ObservationTime)==Place.Yemlik,"Öğrenilen ses beklentisi yemlik kararına katılıyor");
                store.Save(b);
                var saved=Store.Read(store.FileName);
                Check(saved.Mind.Vision.Worker==null&&saved.Mind.Vision.Associations.Single().V1.SequenceEqual(visual.V1)&&
                    saved.Sounds.Single().Association.V1.SequenceEqual(motif.Association.V1),
                    "Ağırlıklar kayıtla taşınıyor, etkin gözlem ve süreç taşınmıyor");
                b=saved;
            }
            using(var next=new LocalLearning(root)){
                if(!SpinWait.SpinUntil(()=>next.Ready,18000))throw new Exception(next.Status);
                b.Mind.Vision.Worker=next;
                var restored=b.Mind.Vision.BeginCue(b,41);
                SyncLearning(next);
                Check(restored.Estimate(1)>0&&restored.Estimate(0)==0,"Yeni Python sürecinde su ilişkisi hatırlandı");
                for(int i=0;i<24;i++)b.Mind.Vision.BeginCue(b,41).Complete(-1,0);
                SyncLearning(next);
                var faded=b.Mind.Vision.BeginCue(b,41);SyncLearning(next);
                Check(faded.Estimate(1)==0,"Sonuç gelmeyince eski beklenti zayıfladı");
            }
            Check(!NeuralCue.Valid(new byte[15])&&!NeuralCue.Valid(new byte[236]),"Geçersiz model kaydı reddedildi");
            foreach(string name in new[]{"nanodet","mobilenetv2-12","sface"}){
                int n=name=="sface"?112:name=="nanodet"?416:224;
                string path=Path.Combine(root,"assets",name+".onnx");
                var pixels=new float[n*n*3];
                using(var cpu=new Inference(path,false))
                using(var model=new Inference(path,true)){
                    var a=cpu.Evaluate(pixels,n);var y=model.Evaluate(pixels,n);
                    Console.WriteLine(name+" "+(model.OnGpu?"GPU":"CPU"));
                    Check(a.Length==y.Length&&a.Zip(y,(x,z)=>x.Length==z.Length&&x.Zip(z,(u,v)=>Math.Abs(u-v)).Max()<.005).All(ok=>ok),
                        name+" çıktıları tolerans içinde");
                    if(model.OnGpu){
                        int calls=0;
                        int result=model.WithFallback(s=>{if(++calls==1)throw new IOException("test");return 42;});
                        Check(calls==2&&result==42&&!model.OnGpu&&model.Evaluate(pixels,n).Length==a.Length,
                            name+" aygıt hatasından sonra aynı isteği CPU'da yineliyor");
                    }
                }
            }
        }
    }
}
