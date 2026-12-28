using System;
using System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static CameraSense.FaceView TimedPortrait(DateTime at,double acquired,float[] vector,double motion,
            int width=128,int height=96){
            var input=new SpatialFrame(EyeSample(0),at){RoomWidth=width,RoomHeight=height,CameraAt=at,Acquired=acquired};
            for(int i=0;i<input.Source.Length;i++)input.Source[i]=7;
            input.Pixels[7]=input.Source.Length;
            return new CameraSense.FaceView{Room=EyeRoom.From(input),Box=new Rectangle(32,16,64,64),
                Count=1,Suitable=true,Matched=vector!=null,Vector=vector,Contrast=motion,Reference=.05};
        }
        static void FaceTimingChecks(){
            FaceLocationBreakChecks();
            var b=Fresh();var p=SpeakerOwner(b);b.PersonSeen=false;b.VisiblePerson=null;
            var s=b.Attention.Speaker;var action=b.Action;int seed=b.Seed;
            var start=DateTime.UtcNow;
            using(var camera=new CameraSense{ProfilesAllowed=true,VoiceAllowed=true}){
                for(int i=0;i<5;i++){
                    var now=start.AddMilliseconds(i*250);
                    bool due=camera.IdentityDue(now);
                    if(due!=(i<=2))throw new Exception("Yüzün doğrulama aralığı değişti");
                    var view=TimedPortrait(now,40+i*.25,due?p.Vector:null,i%2==0?.08:.22);
                    camera.ApplyView(b,view,true,true);
                    if((camera.Identity.Current==p)!=(i>=2)||camera.IdentityDue(now.AddMilliseconds(120)))
                        throw new Exception("Yetersiz veya yinelenen kareyle yüz doğrulandı");
                }
                b.PersonSeen=true;b.VisiblePerson=camera.ObservedPerson;
                var clip=s.Capture(b,41,1,false);
                Check(clip!=null&&clip.Owner==p&&p.Speaker.Encounters==0&&b.Action==action&&b.Seed==seed,
                    "Üç ayrı doğrudan yüz kanıtı aynı kısa ses kesitine yetişir, tek başına ses öğretmez ve davranış seçmez");
                s.Discard(clip);
                var r=new CareReading();RecognitionFlow.Describe(r,camera,b);
                Check(r.FaceLearning.Contains("3 karşılaştırma")&&r.FaceLearning.Contains("1 bakıcı eşleşmesi")&&
                    r.VoiceLearning.Contains("1 ses kesiti"),"Panelde kareler, kimlik karşılaştırmaları ve ses kesitleri ayrı sayılır");
                var small=TimedPortrait(start.AddSeconds(2),42,null,.12);small.Suitable=false;small.Box=new Rectangle(38,20,52,52);
                camera.ApplyView(b,small,true,true);
                RecognitionFlow.Describe(r,camera,b);
                Check(r.FaceLearning.Contains("1 küçük")&&camera.ObservedPerson==null&&camera.Identity.DirectRun==null,
                    "Küçük yüz algılansa da kimlik sayılmaz ve önceki doğrulama kesilir");
                camera.VoiceAllowed=false;RecognitionFlow.Describe(r,camera,b);
                Check(r.VoiceLearning.Contains("kapalı")&&!r.VoiceLearning.Contains("kesit"),"Ses izni olmadan eşleşme tanısı gösterilmez");
                camera.Stop();
                Check(camera.Recognition.FaceSummary().Contains("henüz"),"Kamera durduğunda yüz sayımları silinir");
            }
            // Same candidate on either side of an interruption is not the
            // same observation. No late evidence can fix an earlier clip.
            foreach(string mode in new[]{"geç","kayıp","başka","belirsiz","örtülü","sessiz","kopuk","tekrar","ayrı iz"}){
                var test=Fresh();var owner=SpeakerOwner(test);var speaker=test.Attention.Speaker;
                var run=new object();var guest=new Person();
                for(int i=0;i<5;i++){
                    var observed=i<2?null:owner;
                    if(mode=="başka"&&i==1)observed=guest;
                    double t=50+.4*i;
                    if(mode=="tekrar"&&i==1)t=50;
                    if(mode=="kopuk"&&i>0)t+=.4;
                    if(mode=="geç")t=50+.5*i;
                    speaker.ViewAt(t,!(mode=="kayıp"&&i==1),observed,mode=="örtülü"&&i==1?double.NaN:
                        mode=="sessiz"||i%2==0?.08:.2,.04,mode=="belirsiz"&&i==1?null:mode=="ayrı iz"&&i==1?new object():run);
                }
                double end=mode=="geç"?50.95:51.6;
                if(speaker.Capture(test,end,end-50,false)!=null||owner.Speaker.Encounters!=0)
                    throw new Exception("Yetersiz görüş sesle ilişkilendirildi · "+mode);
            }
            var later=Fresh();var face=SpeakerOwner(later);var stream=later.Attention.Speaker;
            var series=new object();
            // A clip may start between the first and second match.
            stream.ViewAt(69.7,true,null,.08,.04,series);
            stream.ViewAt(70,true,null,.22,.04,series);
            stream.ViewAt(70.4,true,face,.08,.04,series);
            stream.ViewAt(70.8,true,face,.22,.04,series);
            var middle=stream.Capture(later,70.8,.82,false);
            Check(middle!=null&&middle.Owner==face,"Konuşma ikinci karede başlarsa, ilk kare kesintisiz diziyi doğrulayabilir");
            stream.Discard(middle);
            // Three in-window frames, but identity confirmation just too late.
            stream.ViewAt(79.9,true,face,.08,.04);
            stream.ViewAt(80.15,true,null,.22,.04,series);
            stream.ViewAt(80.50,true,null,.08,.04,series);
            stream.ViewAt(80.900001,true,face,.22,.04,series);
            Check(stream.Capture(later,80.90,1,false)==null&&stream.Flow[VoiceResult.UncertainFace]==1,
                "Kesit sonrasındaki, eksik, çelişkili veya kopuk kareler geçmişe kanıt eklemez");
            var memory=new PeopleMemory();memory.Frame(b,p.Vector,0,null,65);
            var first=memory.DirectRun;
            memory.Frame(b,p.Vector,.25,null,65.25);
            Check(first!=null&&first==memory.DirectRun&&memory.Current==null,"İki doğrudan eşleşme kimlik ataması yapmaz");
            memory.Frame(b,p.Vector,.25,null,65.25);
            Check(memory.DirectRun==null&&!memory.Gathering,"Tekrarlanan zaman damgası kesintisiz ses kanıtı oluşturamaz");
        }
    }
}
