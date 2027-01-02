using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void CurvedRailChecks(NeighbourHabitat peer){
            var wing=peer.OccupiedBody.First(peer.WingEnvelope);
            var shape=new HeadContour(peer,new Point(),1);
            var p=wing.TopLeft+new Vector(10,-6);
            shape.Add(p,2);shape.Add(p+new Vector(2,2),2);
            shape.Add(p+new Vector(-10,-20),1);shape.Add(p+new Vector(-10,-18),1);
            var line=new[]{new Point(),new Point(1,10),new Point(2,0),new Point(3,0)};
            var start=new Vector();var end=new Vector(2.5,0);
            var boxes=new[]{wing};
            var a=RailTrace.Compare(shape,boxes,line,.25,2.75,start,end,start+end).Value;
            var b=RailTrace.Compare(shape,boxes,line,2.75,.25,end,start,start).Value;
            if(a.Direct!=RailTrace.Region.None||a.Curved!=RailTrace.Region.Bill||!a.Equals(b))
                throw new Exception("Partial forward and reverse rail intervals");
            shape.Yield=new Vector(0,-10);
            if(RailTrace.Compare(shape,boxes,line,.25,2.75,start,end,end).Value.Curved!=RailTrace.Region.None||
                RailTrace.Compare(shape,boxes,line,.25,2.75,start,end,new Vector(0,15)).HasValue||
                RailTrace.Compare(shape,boxes,line,1,1,start,end,end).HasValue)
                throw new Exception("Neck shift or overlapping endpoint");
            if(shape.Beak.Sweeps(wing,start,new Vector(0,4))||
                !shape.Beak.Sweeps(wing,start,new Vector(0,4.0001)))
                throw new Exception("Bill tangency");
        }
        static void SoleSectionChecks(){
            NeckClearanceChecks();
            NeckAfferentChecks();
            HockAfferentChecks();
            HockReturnChecks();
            BarkReachChecks();
            BarkPlacementChecks();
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
            int held=0,shown=0,wood=0,between=0;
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
                if(shift.Inset!=RoomTravel.RailArea.Body)throw new Exception("Simplified torso at inset");
                if(views.Held.Legs!=0)held++;
                if(views.Shown.Legs!=0)shown++;
                if(views.OnWood.Legs!=0)wood++;
                if(views.Between!=0)between++;
                if(jump==78?!(views.ClearTail>.797&&views.ClearTail<.813):views.ClearTail.HasValue)
                    throw new Exception("Simplified leg exit");
                var line=CareReading.RailShiftLine(shift,b.ObservationTime);
                if(!line.Contains("Ekranda engellerle örtüşme")||!line.Contains("Ara konumlar gözlenmedi")||
                    !line.Contains("kanat sınırıyla örtüşme · gövde")||line.Contains("Son örtüşmeden sonra")!=(jump==78))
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
            Console.WriteLine("    Projected legs {0} x{1} · held {2} · shown {3} · wood {4} · between {5}",sign,scale,held,shown,wood,between);
            Check(held==3&&shown==0&&wood==0&&between==0,"Kanat izdüşümü ve bacak üçgenleri aynı engellerle karşılaştırılıyor · "+sign+" × "+scale);
            Check(cases==9&&after>both&&stillDeep<deep&&separateDeep==0&&separateBoth>both,
                "Aynı ekran konumunda derinlik ile taban geometrisi ayrı ölçülüyor · "+sign+" × "+scale);
            ProjectedShiftChecks(scene,anchor,folded,spread,sign,scale,false);
            // Both arms start with their own cervical clock and see the
            // same sequence, including the frames after the wing leaves.
            Func<AviaryScene> fresh=()=>{
                var test=new AviaryScene();
                test.Measure(size);test.Arrange(new Rect(size));test.UpdateLayout();
                return test;
            };
            var rigid=ProjectedShiftChecks(fresh(),anchor,folded,spread,sign,scale,true);
            var flex=ProjectedShiftChecks(fresh(),anchor,folded,spread,sign,scale,true,true);
            Check(flex.Zip(rigid,(a,b)=>a!=b).Count(d=>d)==(sign>0?3:0),
                "Aynı dokuz sahnede yalnız uzun kaymalar değişiyor · "+sign+" × "+scale);
            if(sign>0){
                AdvancingWingChecks(fresh(),anchor,folded,spread,scale,false);
                AdvancingWingChecks(fresh(),anchor,folded,spread,scale,true);
            }
        }

        static void AdvancingWingChecks(AviaryScene scene,Point anchor,NeighbourHabitat folded,
            Func<int,int,NeighbourHabitat> spread,int scale,bool articulated){
            scene.SetCamera(new Point3D(0,1.27,0),6.32,0,13);
            var b=Fresh();b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
            var room=b.Room;At(b,100);scene.Pose(b);
            var origin=scene.GroundBelowFeet();var rig=StandingRig(scene);
            var rail=scene.BranchProfile().Select(p=>anchor+(p-origin)*scale).ToArray();
            room.SetRail(rail,null);
            var seed=b.Seed;var decision=b.Mind.Intention;
            var replay=PadOnset.Integrated();var pads=b.Attention.PadTouch;
            var endpoint=new PadOnset();
            var control=new[]{new HockAfferents(),new HockAfferents()};
            for(int frame=0;frame<14;frame++){
                At(b,100+frame*.025);
                int extent=frame<5?38:frame<8?62:78;
                room.UpdatePeer(frame>=11?null:frame<2?folded:spread(frame*500,extent));
                scene.Pose(b,current=>{
                    var head=scene.FitHead(current,anchor-(Vector)origin*scale,scale,anchor);
                    var regions=scene.ContactParts().Select(p=>p.IsEmpty?Rect.Empty:new Rect(
                        anchor+(p.TopLeft-origin)*scale,anchor+(p.BottomRight-origin)*scale)).ToArray();
                    var bounds=regions.Aggregate(Rect.Empty,Rect.Union);
                    scene.MeasureFlightLayout(room,bounds,anchor,regions,scale);
                    var delta=articulated?scene.PlaceBody(current,bounds,head):room.Position(current,bounds,head);
                    var shown=new Vector(Math.Round(delta.X),Math.Round(delta.Y));
                    int dx=articulated?(frame<6?-26:-51)*scale:scale==1?-180:-381;
                    if(room.Blocked||shown!=new Vector(frame<3?0:dx,0))
                        throw new Exception("Repeated obstruction lost the previous support height");
                    scene.ComposeLocal(shown/scale);
                });
                scene.SenseFeathers(b);
                // Reconstruct from the installed visible segment endpoints
                // and compare all 24 channels without consulting load.
                double now=b.ObservationTime;
                var depth=new double[24];
                var eyes=scene.ReadEyes();
                for(int i=0;i<24;i++){
                    var leg=(Model3DGroup)rig.Children[1+i/12];
                    var bone=leg.Children[2+5*(i%12/3)+i%3].Transform;
                    var a=rig.Transform.Transform(bone.Transform(new Point3D()));
                    var z=rig.Transform.Transform(bone.Transform(new Point3D(0,1,0)));
                    depth[i]=PadOnset.Depth(a+.5*(z-a),i%3);
                    if(i%3==0&&frame>=2){
                        var palm=i<12?eyes.LeftPalm:eyes.RightPalm;
                        if(!palm.HasValue||(palm.Value-a).Length>1e-10)
                            throw new Exception("Visual grip and installed digit root disagree");
                    }
                }
                replay.Observe(now,depth,null);
                endpoint.Observe(now,depth,null);
                for(int side=0;side<2;side++)control[side].Observe(now,b.Attention.Hocks[side].Radians);
                for(int i=0;i<24;i++){
                    var p=pads.Read(i);var q=replay.Read(i);
                    if(p.Sent!=q.Sent||p.Received!=q.Received||p.Relayed!=q.Relayed||p.Last!=q.Last||
                        Math.Abs(p.Conductance-q.Conductance)>1e-10)throw new Exception("Skin signal disagrees with final bones");
                }
                if(pads.ElapsedMs!=25*frame||pads.Latest.HasValue||
                    pads.UnweighedAt(now).HasValue!=(frame>=2)||b.Attention.ReturningLoad.Examples!=0)
                    throw new Exception("Skin timing or pressure crossed an unknown load");
                if(frame<3)continue;
                // In particular, frame 5 has an unconfirmed wing at the
                // trunk. Do not lose the old fit or infer a new load.
                VerifyBarkPose(scene,rig);
                var change=room.RecentRailShift(b.ObservationTime).Value;
                if(change.Level!=articulated||change.Sequence!=(!articulated||frame<6?1:2)||!change.Geometry.Value.Fitted||
                    StandingClawDepth(rig)>0||b.Attention.Soles.Current(b.ObservationTime)||
                    b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Dinleniyor||b.Target!=Place.Tunek)
                    throw new Exception("Unstable support or inferred pressure after a second contact");
            }
            ShiftSkinBalance(b,scale,articulated,endpoint,control);
            scene.ComposeLocal(new Vector());scene.SenseFeathers(b);
            var stale=scene.ReadEyes();
            if(pads.UnweighedAt(b.ObservationTime).HasValue||pads.ElapsedMs!=0||stale.LeftPalm.HasValue||stale.RightPalm.HasValue)
                throw new Exception("Reused an unverified root transform");
            room.Reset();room.SetRail(rail,null);Vector held;
            Check(room.StationaryGrip(anchor,out held)&&held==new Vector(),
                "İlerleyen kanat sınırında ve kanat ayrıldıktan sonra tutuş ile deri sinyalleri · "+
                (articulated?"esnek":"kontrol")+" × "+scale);
        }

        static void ShiftSkinBalance(Bird b,int scale,bool articulated,PadOnset endpoint,HockAfferents[] control){
            double now=b.ObservationTime;
            var pads=b.Attention.PadTouch;var hocks=b.Attention.Hocks;
            var skin=SkinBill(pads,now);
            var current=SkinBill(pads,now,40,hocks[0],hocks[1]);
            if(current.Signals.Emissions!=(articulated?157:scale==1?248:257)||
                current.Signals.Arrivals!=(articulated?157:scale==1?248:254)||
                current.Signals.Relays!=(articulated?21:scale==1?32:33)||
                !NearToe(SkinClosure(current),(articulated?481.5:scale==1?760:781.5)/750))
                throw new Exception("Integrated joint signals during wing passage");
            // Compare the two skin encoders on their original joint input.
            var all=SkinBill(pads,now,40,control[0],control[1]);
            var totals=pads.RecentSignals(now).Value;
            var stamp=DateTime.UtcNow;
            var panel=CareReading.Read(b,stamp,new CareSignals(),true,false,stamp,0,false,false,stamp,0);
            var hidden=CareReading.Read(b,stamp,new CareSignals(),false,false,stamp,0,false,false,stamp,0);
            if(!panel.FootContact.Contains("Yük bilinmiyor")||!panel.FootDetail.Contains("Basınç ölçülmedi")||
                hidden.FootContact==panel.FootContact||hidden.FootDetail.Contains("iki ayağın deri sinyalleri"))
                throw new Exception("Misleading or stale readout");
            if(totals.Emissions!=skin.Signals.Emissions||totals.Arrivals!=skin.Signals.Arrivals||
                totals.Relays!=skin.Signals.Relays||!CareReading.PadOnsetLine(pads,now).Contains("250 ms"))
                throw new Exception("Different skin counts in the panel and balance");
            double cost=SkinClosure(all);
            Console.WriteLine("    Fitted skin x{0} bend {1} {2}/{3}/{4} combined {5}/{6}/{7} input {8:R} stored {9:R} water {10:R}",
                scale,articulated,totals.Emissions,totals.Arrivals,totals.Relays,all.Signals.Emissions,
                all.Signals.Arrivals,all.Signals.Relays,cost,all.Body.StoredJ,all.Body.WaterChangeMg);
            // At double scale on the rigid control a single extra
            // emission and arrival contribute 0.003 J/kg before refill.
            int extra=!articulated&&scale==2?1:0;
            var old=SkinBill(endpoint,now,40,control[0],control[1]);
            if(old.Signals.Emissions+extra!=all.Signals.Emissions||old.Signals.Arrivals+extra!=all.Signals.Arrivals||
                old.Signals.Relays!=all.Signals.Relays||!NearToe(SkinClosure(old)+extra*.003/.75,cost)||
                totals.Emissions!=(articulated?4:125)||totals.Arrivals!=totals.Emissions||
                totals.Relays!=(articulated?0:scale==1?21:20)||all.Signals.Emissions!=(articulated?156:scale==1?248:257)||
                all.Signals.Arrivals!=(articulated?156:scale==1?248:255)||all.Signals.Relays!=(articulated?20:scale==1?32:33)||
                !NearToe(cost,(articulated?478:scale==1?760:783.5)/750))
                throw new Exception("Unexpected sensory cost of displaced contact");
        }

        static Vector[] ProjectedShiftChecks(AviaryScene scene,Point anchor,NeighbourHabitat folded,
            Func<int,int,NeighbourHabitat> spread,int sign,int scale,bool fitHead,bool articulated=false){
            var offsets=new Vector[9];
            int shifts=0,eligible=0,held=0,shown=0,wood=0,stale=0,paired=0,between=0;
            int placed=0,inside=0;double before=0,after=0;
            var rig=StandingRig(scene);
            // Advance past 75 ms only on the last layout. Rewinding the
            // timestamps cannot rewind an integrated cervical pose.
            var views=fitHead&&sign>0?new[]{21.0,29,13}:new[]{13.0,21,29};
            foreach(double angle in views)foreach(int jump in new[]{38,62,78}){
                scene.SetCamera(new Point3D(0,1.27,0),6.32,0,angle);
                scene.ComposeLocal(new Vector());
                var b=Fresh();b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
                var room=b.Room;At(b,100);scene.Pose(b);
                var origin=scene.GroundBelowFeet();
                var rail=scene.BranchProfile().Select(p=>anchor+(p-origin)*scale).ToArray();
                room.SetRail(rail,null);
                var seed=b.Seed;var decision=b.Mind.Intention;
                bool bowed=fitHead&&sign>0&&angle==13;
                bool level=articulated&&bowed;
                int frames=fitHead&&angle==views.Last()&&jump==78?(bowed?8:6):4;
                double originalA=0,originalB=0;
                for(int frame=0;frame<frames;frame++){
                    At(b,100+frame*.025);
                    room.UpdatePeer(frame>=(bowed?6:4)?null:frame<2?folded:spread(frame*500,jump));
                    scene.Pose(b,current=>{
                        var head=fitHead?scene.FitHead(current,anchor-(Vector)origin*scale,scale,anchor):null;
                        var regions=scene.ContactParts().Select(p=>p.IsEmpty?Rect.Empty:new Rect(
                            anchor+(p.TopLeft-origin)*scale,anchor+(p.BottomRight-origin)*scale)).ToArray();
                        var bounds=regions.Aggregate(Rect.Empty,Rect.Union);
                        scene.MeasureFlightLayout(room,bounds,anchor,regions,scale);
                        var delta=articulated?scene.PlaceBody(current,bounds,head):room.Position(current,bounds,head);
                        if(bowed&&frame>3){
                            Vector next;
                            if(room.Blocked||!room.StationaryGrip(anchor,out next)||next!=offsets[shifts-1]||
                                new Vector(Math.Round(delta.X),Math.Round(delta.Y))!=next)
                                throw new Exception("Lost the level correction on a later frame");
                        }
                        scene.ComposeLocal(new Vector(Math.Round(delta.X),Math.Round(delta.Y))/scale);
                        if(frame==3){
                            originalA=HockSpanAngle(rig,0);originalB=HockSpanAngle(rig,1);
                            double penetration=StandingClawDepth(rig);
                            if(penetration>0)inside++;
                            before=Math.Max(before,penetration);
                        }
                    });
                    var shift=room.RecentRailShift(b.ObservationTime);
                    if(frame==0&&VisibleFootShadows(scene)==2)paired++;
                    if(shift.HasValue&&shift.Value.At==b.ObservationTime){
                        shifts++;
                        if(shift.Value.Geometry.HasValue&&shift.Value.Geometry.Value.Fitted){
                            VerifyBarkPose(scene,rig);placed++;
                            after=Math.Max(after,StandingClawDepth(rig));
                        }else if(VisibleFootShadows(scene)>0)stale++;
                        // A new fixture arriving between composition and observation
                        // must not be attributed to the just-completed correction.
                        room.SetRail(rail,new[]{new Rect(anchor-new Vector(1000,1000),new Size(2000,2000))});
                        scene.SenseFeathers(b);
                        room.SetRail(rail,null);
                        var pair=room.RecentRailShift(b.ObservationTime).Value.Geometry;
                        if(!pair.HasValue||!pair.Value.Silhouette.HasValue)continue;
                        var hocks=b.Attention.Hocks;
                        if(!hocks.All(j=>j.Current(b.ObservationTime))||
                            Math.Abs(hocks[0].Radians-HockSpanAngle(rig,0))>1e-8||
                            Math.Abs(hocks[1].Radians-HockSpanAngle(rig,1))>1e-8||
                            Math.Abs(hocks[0].Radians-originalA)+Math.Abs(hocks[1].Radians-originalB)<1e-6)
                            throw new Exception("Expected final joint angles after bark fitting");
                        eligible++;
                        var v=pair.Value.Silhouette.Value;
                        var change=shift.Value;
                        offsets[shifts-1]=change.ResolvedPixels;
                        if(!pair.Value.Fitted||b.Attention.Soles.Current(b.ObservationTime)||
                            !CareReading.RailShiftLine(change,b.ObservationTime).Contains("dala uyarlandı"))
                            throw new Exception("Displayed grip or inferred pressure");
                        var tr=change.Trace.GetValueOrDefault();
                        // At 13 degrees, the loaded beak grazes the wing.
                        // A longer chord clears it once vertical rounding changes.
                        if(change.Level!=level)throw new Exception("Unexpected support mode");
                        if(level){
                            var expected=new Vector(-(jump==38?26:jump==62?51:67)*scale,0);
                            if(change.ResolvedPixels!=expected||change.RetainedPixels!=new Vector()||
                                change.Inset!=RoomTravel.RailArea.Head||change.InsetSweep||
                                !change.Trace.HasValue||tr.Direct!=RailTrace.Region.None||
                                !CareReading.RailShiftLine(change,b.ObservationTime).Contains("Gövde yüksekliği korundu"))
                                throw new Exception("Expected a shorter, clear path with a level trunk");
                            Console.WriteLine("    Level x{0} jump {1} X {2} direct {3} curved {4}",
                                scale,jump,change.ResolvedPixels.X,tr.Direct,tr.Curved);
                        }else if(bowed){
                            if(change.Inset!=RoomTravel.RailArea.None||!change.InsetSweep||
                                change.ResolvedPixels.X!=(scale==1?-180:-381)||change.ResolvedPixels.Y!=0||
                                tr.Shorter!=RailTrace.Region.Bill||tr.Direct!=RailTrace.Region.None||
                                tr.Curved!=(jump==38?RailTrace.Region.Bill:RailTrace.Region.Crown|RailTrace.Region.Bill)||
                                !CareReading.RailShiftLine(change,b.ObservationTime).Contains("dal eğrisinde"))
                                throw new Exception("A clear chord can conceal an overlap along the wood");
                            Console.WriteLine("    Rail {0} x{1} jump {2} X {3} short {4} direct {5} curved {6}",
                                sign,scale,jump,change.ResolvedPixels.X,tr.Shorter,tr.Direct,tr.Curved);
                            Console.WriteLine("    Clearance x{0} jump {1} direct {2:F6} curved {3:F6} limit {4:F6}",
                                scale,jump,tr.DirectBound,tr.CurvedBound,tr.Limit);
                            var neck=b.Attention.Neck;
                            if(!(tr.DirectBound<tr.Limit&&tr.CurvedBound>tr.Limit)||
                                Math.Abs(tr.Limit/scale-5.372951)>1e-5||
                                Math.Abs(tr.DirectBound/scale-3.436619)>1e-5||
                                !CareReading.RailShiftLine(change,b.ObservationTime).Contains("tek başına esnemesi yetmez"))
                                throw new Exception("Passive flexion budget");
                            if(!neck.Current(b.ObservationTime)||neck.ElapsedMs!=75||
                                Math.Abs(neck.Offset.Y+.03436618647)>1e-8||neck.Offset.X!=0||
                                neck.Read(2).Sent!=5||neck.Read(2).Received!=5||neck.Read(2).Relayed!=1||
                                neck.Read(3).Sent+neck.Read(1).Sent+neck.Read(0).Sent!=0||
                                !CareReading.NeckLine(neck,b.ObservationTime).Contains("Boyun esnemesi"))
                                throw new Exception("Only the measured neck offset can supply the afferents");
                            Console.WriteLine("    Actual neck {0} ms {1} upward {2}/{3}/{4} downward {5}",
                                neck.Offset,neck.ElapsedMs,neck.Read(2).Sent,neck.Read(2).Received,neck.Read(2).Relayed,neck.Read(3).Sent);
                        }else if(change.Inset!=(sign>0?RoomTravel.RailArea.Head:RoomTravel.RailArea.Body)||
                            change.InsetSweep||!fitHead&&change.Trace.HasValue||tr.Curved!=RailTrace.Region.None)
                            throw new Exception("Projected head or torso one pixel short");
                        if(v.Held.Legs!=0)held++;
                        if(v.Shown.Legs!=0)shown++;
                        if(v.OnWood.Legs!=0)wood++;
                        if(v.Between!=0)between++;
                        if(jump==78?!(level?v.ClearTail>.781&&v.ClearTail<.782:
                            bowed?v.ClearTail>.918&&v.ClearTail<.924:v.ClearTail>.786&&v.ClearTail<.801):v.ClearTail.HasValue)
                            throw new Exception("Projected leg exit");
                        if(v.ClearTail.HasValue)Console.WriteLine("    WPF clear fraction {0} x{1} angle {2} · {3:F6}",
                            sign,scale,angle,v.ClearTail.Value);
                    }else scene.SenseFeathers(b);
                    if(!fitHead&&b.Attention.Neck.Current(b.ObservationTime))
                        throw new Exception("An unmeasured neck is not a zero observation");
                    if(frame>=4){
                        VerifyBarkPose(scene,rig);
                        if(room.CanReachHome||StandingClawDepth(rig)>0||b.Attention.Soles.Current(b.ObservationTime))
                            throw new Exception("Lost the new geometry or inferred pressure after departure");
                    }
                    if(b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Dinleniyor||b.Target!=Place.Tunek)
                        throw new Exception("Posture readout changed the bird");
                }
                room.UpdatePeer(null);scene.SenseFeathers(b);
                if(b.Attention.Neck.Current(b.ObservationTime))throw new Exception("Neck pose survived the peer");
            }
            Console.WriteLine("    Bark {0} x{1} head {2} placed {3} inside {4} before {5:R} after {6:R}",
                sign,scale,fitHead,placed,inside,before,after);
            Check(placed==9&&inside==9&&before>FootPose.TipPad&&after==0,
                "Kayma sonrası bacak uzunlukları sabit ve tırnak köşeleri dalın dışında · "+sign+" × "+scale);
            Console.WriteLine("    WPF shadows {0} x{1} · paired {2} · stale {3}",sign,scale,paired,stale);
            Check(paired==9&&stale==0,"İki ayak gölgesi, destek kaydığı karede eski yerde kalmıyor · "+sign+" × "+scale);
            Console.WriteLine("    WPF legs {0} x{1} · shifts {2} · eligible {3} · held {4} · shown {5} · wood {6} · between {7}",
                sign,scale,shifts,eligible,held,shown,wood,between);
            Check(shifts==9&&eligible==9&&held==3&&shown==0&&wood==0&&between==0,
                "WPF gövdesinde sonradan gelen engel önceki ayak geometrisine karışmıyor · "+sign+" × "+scale);
            return offsets;
        }
    }
}
