using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void HandoverChecks(){
            var rows=HandoverSweep();
            var resumed=rows.Where(r=>r[3]>=1&&r[3]<=3).ToArray();
            var rejected=rows.Where(r=>r[3]>=4).ToArray();
            Check(resumed.Length==144&&resumed.All(r=>r[7]==1&&r[8]==1-r[5]&&r[9]==1),
                "144 kısa dosya geçişinde dalın dönüşü ve değişmesi doğru süreye birer kez yazılıyor");
            Check(rejected.Length==288&&rejected.All(r=>r[7]==0&&r[8]==-1&&r[9]==0),
                "288 eksik, bozuk, eski veya farklı oturumlu ölçümden dal kanıtı çıkmıyor");
            Check(rows.Length==480&&rows.All(r=>r[6]==0)&&rows.Where(r=>r[3]==0).All(r=>
                r[7]==1&&r[8]==1-r[5]&&r[9]==1),
                "480 dizide ilk açılma tek başına yeterli değil, kesintisiz 48 sonuç korunuyor");

            var file=Path.GetTempFileName();
            try{
                var at=CameraEpoch.AddSeconds(6);
                var a=AperturePacket(at.AddMilliseconds(-80),at,0,ApertureEye(0));
                var b=AperturePacket(at.AddMilliseconds(-79),at,0,ApertureEye(0));
                var notice=ApertureReport(file,at,0,0,new{utcMs=NeighbourHabitat.Milliseconds(a.At),support=(object)null});
                string pending;
                Check(SpatialInput.SelectMesh(notice,at,true,a,null,out pending)==a&&pending==null&&
                    SpatialInput.SelectMesh(notice,at,false,null,a,out pending)==a&&pending==null&&
                    SpatialInput.SelectMesh(notice,at,true,null,a,out pending)==a&&pending==null&&
                    SpatialInput.SelectMesh(notice,at,true,null,b,out pending)==null&&pending==null&&
                    SpatialInput.SelectMesh(notice,at,true,b,a,out pending)==null&&pending==notice.Session&&
                    SpatialInput.SelectMesh(notice,at,true,a,b,out pending)==a&&pending==null,
                    "Doğru dosya hemen kullanılıyor, yeni bir uyuşmazlık önceki çizimi yeniden göstermiyor");

                foreach(int ticks in new[]{0,1}){
                    var trace=new SupportRecall();var memory=new ObjectContinuity();
                    trace.Observe(SupportView(5,9,2,0,4.96,SurfaceSession),memory);
                    trace.Observe(SupportView(5.4,9,2,0,5.36,SurfaceSession),memory);
                    trace.Observe(SupportView(5.6,1,1,0,5.56,SurfaceSession),memory);
                    for(int i=1;i<=11;i++)trace.Observe(HandoverGap(file,5.6+i*.125,"between",2,2),memory);
                    if(!trace.Recalling||memory.Supports.Count!=0)throw new Exception("Gap changed the prediction");
                    var stamp=CameraEpoch.AddSeconds(7.1).AddTicks(ticks);
                    var view=SupportView(7.1,9,2,0,7.06,SurfaceSession);
                    var back=new SpatialFrame(view.Eyes,stamp){HasMesh=true,MeshAt=view.MeshAt,MeshSession=SurfaceSession,CameraAt=stamp};
                    Array.Copy(view.Source,back.Source,view.Source.Length);
                    Array.Copy(view.Distance,back.Distance,view.Distance.Length);
                    Array.Copy(view.Bgr,back.Bgr,view.Bgr.Length);
                    trace.Observe(back,memory);
                    trace.Observe(SupportView(7.5,9,2,0,7.46,SurfaceSession),memory);
                    Check(memory.Supports.Count==(ticks==0?1:0)&&memory.Supports.All(x=>x.Kind==2&&x.Matches==1),
                        "Bekleyen raporlar 1,5 saniyelik ölçüm aralığını uzatmıyor · ek saat adımı "+ticks);
                }

                foreach(string kind in new[]{"blocker","outside","blink","late","replay","independent"}){
                    var trace=new SupportRecall();var memory=new ObjectContinuity();
                    byte wood=kind=="independent"?(byte)2:(byte)9;
                    Action<double,double> branch=(t,stamp)=>trace.Observe(SupportView(t,wood,2,0,stamp,SurfaceSession),memory);
                    branch(5,4.96);branch(5.4,5.36);
                    trace.Observe(SupportView(5.6,1,1,0,5.56,SurfaceSession),memory);
                    branch(6.4,6.36);
                    var gap=HandoverGap(file,6.525,"cache",kind=="blocker"?(byte)1:(byte)2,kind=="blocker"?1:2);
                    if(kind=="outside"||kind=="blink"){
                        gap=SupportView(6.525,2,2,kind=="outside"?150:0,null,closure:kind=="blink"?.7:0);
                        gap.PendingMeshSession=SurfaceSession;
                    }
                    trace.Observe(gap,memory);
                    if(kind=="late")trace.Observe(SupportView(6.5,1,1),memory);
                    branch(6.8,kind=="replay"?6.36:6.76);
                    bool immediate=kind=="late"||kind=="independent";
                    if(memory.Supports.Count!=(immediate?1:0))throw new Exception("First return: "+kind);
                    branch(7.2,7.16);
                    Check(memory.Supports.Count==(kind=="blocker"||kind=="outside"?0:1)&&memory.Supports.All(x=>
                        x.Matches==1&&x.Kind==1&&x.Evidence==1),"Dosya aralığında bağımsız göz kanıtı korunuyor · "+kind);
                }
            }finally{File.Delete(file);}
        }
    }
}
