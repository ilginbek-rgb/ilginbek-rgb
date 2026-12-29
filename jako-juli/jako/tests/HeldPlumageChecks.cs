using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void HeldPlumageChecks(){
            var rows=HeldPlumageSweep();
            var hidden=rows.Where(r=>r[4]==1).ToArray();
            var clear=rows.Where(r=>r[4]==0).ToArray();
            Check(rows.Length==288&&rows.All(r=>r[15]==10&&r[16]==9),
                "288 dizide tekrar çizim yeni örnek, duruş veya isabet eklemiyor");
            Check(hidden.Length==144&&hidden.All(r=>r[6]==5&&r[7]==5&&r[10]==0&&r[12]==8&&Near(r[14],.60)),
                "Başın örtüldüğü 144 dizide önceki hareket belleğine durgunluk veya hareket yazılmıyor");
            Check(hidden.Where(r=>r[5]==1).All(r=>r[8]==0&&r[9]==0),
                "Örtünün iki yanındaki baş farkı ses eşleştirmesine zaman kanıtı sağlamıyor");
            Check(clear.Length==144&&clear.All(r=>r[6]==7&&r[7]==7&&r[12]==9&&
                (r[8]>.05)==(r[5]!=0)&&(r[9]==1)==(r[5]!=0)&&(r[10]>.12)==(r[5]==1)),
                "Açık baş ve gövde doğru zaman aralığında ölçülüyor");
            Check(rows.All(r=>r[13]==9&&(r[11]>.12)==(r[5]==2))&&
                hidden.Where(r=>r[5]==2).All(r=>r[8]>.05&&r[9]==1),
                "Başın kısa süre örtülmesi görünür kuyruktaki değişimi silmiyor");
            Check(rows.All(r=>r[18]==7&&(r[17]>.05)==(r[5]!=0)),
                "İlk açık aralıkta baş hareketi yeniden ölçülebiliyor");
            HeldPlumageIntervals();
            PoseIntervalChecks();
        }

        static void HeldPlumageIntervals(){
            for(int source=0;source<3;source++){
                var poses=new[]{"still","mask","head"}.ToDictionary(mode=>mode,
                    mode=>PlumageView(10,source,mode).Evidence.Birds.Single());
                var eye=new EyeFlock();
                // All positions and colours are synthetic. At ms=1050 a
                // foreground surface passes through the *previous* image.
                Action<int,int,string,bool> draw=(ms,capture,pose,pair)=>{
                    var frame=new SpatialFrame(EyeSample(0),CameraEpoch.AddMilliseconds(ms)){Evidence=new EyeEvidence()};
                    if(pose!=null)frame.Evidence.Birds.Add(TimedView(poses[pose],capture));
                    if(pair){
                        var other=Grey(450,10);other.MeshSample=source==2;
                        other.CapturedUtc=CameraEpoch.AddMilliseconds(Math.Min(1000,ms));
                        frame.Evidence.Birds.Add(other);
                    }
                    eye.Observe(frame);
                };
                for(int ms=0;ms<=1000;ms+=250)draw(ms,ms,"still",false);
                var t=eye.Visible.Single();
                bool consumed=eye.Take(CameraEpoch.AddMilliseconds(1000));
                draw(1050,1000,"mask",false);draw(1075,1000,"still",false);
                Check(consumed&&!eye.Take(CameraEpoch.AddMilliseconds(1075))&&t.Hits==5&&
                    (t.MotionMask&PeerTrack.Head)==0,"Aynı örneğin yeniden açılması örtüyü unutturmuyor · "+source);
                // The short comparison can resume inside a longer interval
                // that still includes the interruption.
                draw(1100,1100,"head",false);bool cut=t.Motion==0;
                draw(1200,1200,"still",false);
                Check(cut&&t.Motion>.05&&t.Movement[4]==0&&(t.MotionMask&PeerTrack.Head)==0,
                    "Yeni iki uç kısa hareketi destekliyor, uzun ölçümdeki kesinti korunuyor · "+source);
                draw(1400,1400,"head",false);
                Check(t.Movement[4]>.12&&(t.MotionMask&PeerTrack.Head)!=0,
                    "Sonraki uzun ölçüme örtü taşınmıyor · "+source);

                eye.Reset();
                for(int ms=0;ms<=1000;ms+=250)draw(ms,ms,"still",true);
                var gone=eye.Visible.Single(p=>p.Sight.MeshSample==(source!=2));
                var kept=eye.Visible.Single(p=>p!=gone);
                for(int ms=1025;ms<=1100;ms+=25)draw(ms,1000,null,true);
                draw(1150,1000,"still",true);
                bool broken=eye.Visible.Single()==kept&&kept.Hits==5&&gone.Misses==1;
                draw(1250,1250,"head",true);
                Check(broken&&eye.Visible.Length==2&&gone.Samples==0&&gone.Motion==0&&
                    !gone.MovementFrom.HasValue&&kept.Hits==5,
                    "Bir görüntü kaybolduğunda ikinci kaynak sabitse de hareket aralığı kapanıyor · "+source);
            }
        }
    }
}
