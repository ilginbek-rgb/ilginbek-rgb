using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void SoleSectionChecks(){
            BarkReachChecks();
            LegProjectionChecks();
            var x=new ShiftedSoles.Section();
            var middle=PerchSurface.Surface(0,0);
            if(!x.Sample(0,middle,.02)||!x.Sample(6,PerchSurface.Surface(0,Math.PI,.04),.02)||
                !x.Sample(9,PerchSurface.Surface(0,0,-.045),.02)||
                !x.Sample(23,PerchSurface.Surface(PerchSurface.HalfLength+.1,0),.02)||
                x.Sample(8,new Point3D(double.NaN,0,0),.02)||x.Surface!=1||x.Deep!=(1<<9)||x.PastEnd!=(1<<23)||x.Opposed!=0)
                throw new Exception("Unclassified section");
            var pose=new BirdMotion();var zero=new Vector3D();
            foreach(var f in pose.Feet){f.Grip=1;f.Load=.5;}
            var placed=ShiftedSoles.Compare(pose,zero,zero);
            if(!placed.HasValue||!placed.Value.Retained.Equals(placed.Value.Rendered)||
                ShiftedSoles.Compare(pose,zero,new Vector3D(0,0,double.NaN)).HasValue)throw new Exception("Invalid translation");
            pose.Feet[0].Lift=.1;
            if(ShiftedSoles.Compare(pose,zero,zero).HasValue)throw new Exception("Lifted foot");
            pose.Feet[0].Lift=0;pose.Feet[1].RemoteWeight=1;
            Check(!ShiftedSoles.Compare(pose,zero,zero).HasValue,"Kendi dalındaki örnekler · yüzey, boşluk, ahşap içi ve uçtan taşma");
        }

        static void ShiftedSoleChecks(Rect home,Point anchor,Rect[] regions,NeighbourHabitat folded,
            Func<int,int,NeighbourHabitat> spread,int sign,int scale){
            var scene=new AviaryScene();var size=new Size(632,400);
            scene.Measure(size);scene.Arrange(new Rect(size));scene.UpdateLayout();
            int cases=0,original=0,adjusted=0,deep=0,stillDeep=0,both=0,after=0;
            int separate=0,separateDeep=0,separateBoth=0;
            int held=0,shown=0,wood=0;
            foreach(double angle in new[]{13.0,21,29})foreach(int jump in new[]{38,62,78}){
                scene.SetCamera(new Point3D(0,1.27,0),6.32,0,angle);
                scene.ComposeLocal(new Vector());
                var b=Fresh();b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
                var room=b.Room;At(b,100);scene.Pose(b);
                var origin=scene.GroundBelowFeet();
                room.SetRail(scene.BranchProfile().Select(p=>anchor+(p-origin)*scale).ToArray(),null);
                var seed=b.Seed;var decision=b.Mind.Intention;
                for(int frame=0;frame<4;frame++){
                    At(b,100+frame*.025);
                    room.UpdatePeer(frame<2?folded:spread(frame*500,jump));
                    scene.Pose(b);
                    scene.MeasureFlightLayout(room,home,anchor,regions,scale);
                    var delta=room.Position(b,home);
                    var offset=new Vector(Math.Round(delta.X),Math.Round(delta.Y))/scale;
                    if(frame==3){
                        // The renderer still has the preceding transform.
                        scene.SenseFeathers(b);
                        var pending=room.RecentRailShift(b.ObservationTime);
                        if(!pending.HasValue||pending.Value.Geometry.HasValue||!pending.Value.AfterWing||
                            offset.X!=-sign*jump)throw new Exception("Stale transform or wrong correction");
                    }
                    scene.ComposeLocal(offset);
                    scene.SenseFeathers(b);
                    if(frame<3&&room.RecentRailShift(b.ObservationTime).HasValue)throw new Exception("Premature correction");
                }
                var shift=room.RecentRailShift(b.ObservationTime).Value;
                var pair=shift.Geometry.Value;
                var views=pair.Silhouette.Value;
                if(views.Held.Legs!=0)held++;
                if(views.Shown.Legs!=0)shown++;
                if(views.OnWood.Legs!=0)wood++;
                if(!CareReading.RailShiftLine(shift,b.ObservationTime).Contains("Ekranda engellerle örtüşme"))
                    throw new Exception("Missing silhouette comparison");
                var reach=pair.Reach.Value;
                if(reach.Reachable!=2||reach.Opposed!=2||!(reach.Longest<BarkReach.Span&&reach.MaxPalmChange>0)||
                    !CareReading.RailShiftLine(shift,b.ObservationTime).Contains("erişebilecek bacak 2/2"))
                    throw new Exception("Missing fixed-hip comparison");
                if(ShiftedSoles.Count(pair.Retained.Surface)!=24||pair.Retained.Opposed!=2||
                    b.Attention.Soles.Current(b.ObservationTime)||!CareReading.RailShiftLine(shift,b.ObservationTime).Contains("/ 24"))
                    throw new Exception("Geometry mistaken for measured pressure");
                var current=scene.ReadEyes().Shift;
                var pose=new BirdMotion();pose.Sample(b,b.ObservationTime,false);
                // Offline only. Minimize the two bark-height registration
                // errors along the viewing ray, keeping both projected feet
                // exactly where they were. Never send this vector to the scene.
                double rad=angle*Math.PI/180;
                var ray=new Vector3D(0,Math.Sin(rad),Math.Cos(rad));
                double depth=0;
                var individual=new ShiftedSoles.Section();
                for(int i=0;i<2;i++){
                    var f=pose.Feet[i];
                    var start=PerchSurface.Surface(f.X,0);
                    var target=PerchSurface.Surface(f.X+current.X,0);
                    double local=Vector3D.DotProduct(ray,target-start-current);
                    depth+=.5*local;
                    // This second alternative relaxes rigid translation.
                    // It says nothing about whether the leg can reach.
                    var localPair=ShiftedSoles.Compare(pose,current,current+local*ray).Value.Rendered;
                    int mask=4095<<(12*i);
                    individual.Surface|=localPair.Surface&mask;
                    individual.Deep|=localPair.Deep&mask;
                    if((localPair.PastEnd&mask)!=0)throw new Exception("Cut end");
                }
                separate+=ShiftedSoles.Count(individual.Surface);
                separateDeep+=ShiftedSoles.Count(individual.Deep);
                if(individual.Opposed==2)separateBoth++;
                var candidate=current+depth*ray;
                var alternative=ShiftedSoles.Compare(pose,current,candidate).Value;
                if(!alternative.Retained.Equals(pair.Rendered)||candidate.X!=current.X||
                    Math.Abs(Vector3D.DotProduct(candidate-current,new Vector3D(0,Math.Cos(rad),-Math.Sin(rad))))>1e-12)
                    throw new Exception("Projection changed");
                var real=pair.Rendered;var alternativeEnd=alternative.Rendered;
                int a=ShiftedSoles.Count(real.Surface),z=ShiftedSoles.Count(alternativeEnd.Surface);
                if(z<=a||real.PastEnd!=0||alternativeEnd.PastEnd!=0)throw new Exception("Surface alignment");
                if(angle==21&&jump==62&&(a!=(sign>0?5:8)||z!=(sign>0?15:17)))
                    throw new Exception("Reference contact");
                // Rounding at double scale costs one opposing pair on
                // the two largest left shifts in the steeper views.
                bool missed=scale==2&&sign>0&&angle>=21&&jump==78;
                if((alternativeEnd.Opposed!=2)!=missed)throw new Exception("Unexpected contact geometry");
                original+=a;adjusted+=z;
                deep+=ShiftedSoles.Count(real.Deep);stillDeep+=ShiftedSoles.Count(alternativeEnd.Deep);
                if(real.Opposed==2)both++;
                if(alternativeEnd.Opposed==2)after++;
                scene.SenseFeathers(b);
                if(!room.RecentRailShift(b.ObservationTime).Value.Geometry.Value.Equals(pair)||scene.ReadEyes().Shift!=current||
                    b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Dinleniyor||b.Target!=Place.Tunek)
                    throw new Exception("Readout changed state");
                room.Reset();
                if(room.RecentRailShift(b.ObservationTime).HasValue)throw new Exception("Expired geometry");
                cases++;
            }
            Console.WriteLine("    Sole {0} x{1} · surface {2}/{3} · deep {4}/{5} · opposed {6}/{7}",
                sign,scale,original,adjusted,deep,stillDeep,both,after);
            Console.WriteLine("    Independent {0} x{1} · surface {2} · deep {3} · opposed {4}",
                sign,scale,separate,separateDeep,separateBoth);
            Console.WriteLine("    Projected legs {0} x{1} · held {2} · shown {3} · wood {4}",sign,scale,held,shown,wood);
            Check(held==3&&shown==0&&wood==0,"Kanat izdüşümü ve bacak üçgenleri aynı engellerle karşılaştırılıyor · "+sign+" × "+scale);
            Check(cases==9&&after>both&&stillDeep<deep&&separateDeep==0&&separateBoth>both,
                "Aynı ekran konumunda derinlik ile taban geometrisi ayrı ölçülüyor · "+sign+" × "+scale);
            ProjectedShiftChecks(scene,anchor,folded,spread,sign,scale);
        }

        static void ProjectedShiftChecks(AviaryScene scene,Point anchor,NeighbourHabitat folded,
            Func<int,int,NeighbourHabitat> spread,int sign,int scale){
            int shifts=0,eligible=0,held=0,shown=0,wood=0,stale=0,paired=0;
            foreach(double angle in new[]{13.0,21,29})foreach(int jump in new[]{38,62,78}){
                scene.SetCamera(new Point3D(0,1.27,0),6.32,0,angle);
                scene.ComposeLocal(new Vector());
                var b=Fresh();b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
                var room=b.Room;At(b,100);scene.Pose(b);
                var origin=scene.GroundBelowFeet();
                var rail=scene.BranchProfile().Select(p=>anchor+(p-origin)*scale).ToArray();
                room.SetRail(rail,null);
                for(int frame=0;frame<4;frame++){
                    At(b,100+frame*.025);
                    room.UpdatePeer(frame<2?folded:spread(frame*500,jump));
                    scene.Pose(b,current=>{
                        var regions=scene.ContactParts().Select(p=>p.IsEmpty?Rect.Empty:new Rect(
                            anchor+(p.TopLeft-origin)*scale,anchor+(p.BottomRight-origin)*scale)).ToArray();
                        var bounds=regions.Aggregate(Rect.Empty,Rect.Union);
                        scene.MeasureFlightLayout(room,bounds,anchor,regions,scale);
                        var delta=room.Position(current,bounds);
                        scene.ComposeLocal(new Vector(Math.Round(delta.X),Math.Round(delta.Y))/scale);
                    });
                    var shift=room.RecentRailShift(b.ObservationTime);
                    if(frame==0&&VisibleFootShadows(scene)==2)paired++;
                    if(shift.HasValue&&shift.Value.At==b.ObservationTime){
                        shifts++;
                        if(VisibleFootShadows(scene)>0)stale++;
                        // A new fixture arriving between composition and observation
                        // must not be attributed to the just-completed correction.
                        room.SetRail(rail,new[]{new Rect(anchor-new Vector(1000,1000),new Size(2000,2000))});
                        scene.SenseFeathers(b);
                        room.SetRail(rail,null);
                        var pair=room.RecentRailShift(b.ObservationTime).Value.Geometry;
                        if(!pair.HasValue||!pair.Value.Silhouette.HasValue)continue;
                        eligible++;
                        var v=pair.Value.Silhouette.Value;
                        if(v.Held.Legs!=0)held++;
                        if(v.Shown.Legs!=0)shown++;
                        if(v.OnWood.Legs!=0)wood++;
                    }else scene.SenseFeathers(b);
                }
            }
            Console.WriteLine("    WPF shadows {0} x{1} · paired {2} · stale {3}",sign,scale,paired,stale);
            Check(paired==9&&stale==0,"İki ayak gölgesi, destek kaydığı karede eski yerde kalmıyor · "+sign+" × "+scale);
            Console.WriteLine("    WPF legs {0} x{1} · shifts {2} · eligible {3} · held {4} · shown {5} · wood {6}",
                sign,scale,shifts,eligible,held,shown,wood);
            Check(shifts==9&&eligible==9&&held==3&&shown==0&&wood==0,
                "WPF gövdesinde sonradan gelen engel önceki ayak geometrisine karışmıyor · "+sign+" × "+scale);
        }
    }
}
