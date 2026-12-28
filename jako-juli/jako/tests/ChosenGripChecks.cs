using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        // Six rectangles from the joint rail. No face, voice or bird state.
        static NeighbourHabitat RailGuest(string dir,DateTime now,int dx,string pose,bool apart=false){
            var file=Path.Combine(dir,"rail-guest.json");
            var packet=new{version=1,id="guest",session="on-rail",pose=pose,scaleFactor=1,
                utcMs=NeighbourHabitat.Milliseconds(now),
                body=new{x=1335+dx,y=817,width=183,height=183},
                perch=new{x0=807,y0=942,x1=1217,y1=942},
                bodyParts=new[]{
                    BirdRegion("foot",(apart?1452:1423)+dx,922,32,51),
                    BirdRegion("body",1350+dx,860,121,109),
                    BirdRegion("neck",1420+dx,840,58,49),
                    BirdRegion("head",1440+dx,833,58,47),
                    BirdRegion("tail",1356+dx,948,58,53),
                    BirdRegion("foot",1409+dx,923,apart?13:30,50)}};
            File.WriteAllText(file,new JavaScriptSerializer().Serialize(packet));
            return NeighbourHabitat.Read(file,"local",now);
        }

        // Independent quadrature for one measured interval on fixed wood.
        // Recover the muscle load before the shoulder split. Only an
        // existing spring has worked during the interval ending here.
        static double ShoulderWork(PosturalSense p,double dt,double before,double after,double initial,double end,bool hit){
            double ratio=end/FlightPath.FootOffset;
            double muscle=after<=(1+ratio)*.5?after/(1+ratio):(after-ratio)/(1-ratio);
            double split=Math.Min(muscle,1-muscle)*(end-initial)/FlightPath.FootOffset;
            const int count=256;
            double sum=0;
            for(int j=0;j<=count;j++){
                double u=j/(double)count;
                double right=before+(after-before-split)*u;
                if(!hit)right+=split*(1-Math.Exp(-25*dt*u))/(1-Math.Exp(-25*dt));
                double drive=right*right/(.2+p.Right)-(1-right)*(1-right)/(.2+p.Left);
                sum+=(j==0||j==count?1:j%2==0?2:4)*Math.Exp(-dt*(1-u)/45)*drive;
            }
            return p.Fatigue*Math.Exp(-dt/45)+dt*sum/(3*count*45);
        }

        // Use the same landed body throughout. The second contact needs
        // more of its demonstrated reach than the first, with a complete
        // unloading and several clear frames between the two.
        static bool CentredGrip(string dir,Bird b,BirdMotion motion,Func<Point> frame,
                                Point foot,DateTime published,int dx,int hz,double load,int[] intervals){
            var r=b.Room;var soles=b.Attention.Soles;int side=Math.Sign(load);
            int away=dx-14*side;
            b.Fraction=.5;
            r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(500),away,"perched"));
            frame();b.Time++;b.Fraction=0;
            r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(1000),away,"perched"));
            frame();
            var action=b.Action;var seed=b.Seed;var target=b.Target;
            long transfers=b.Mind.Travel.Grips.Sum(g=>g.Transfers);
            double at=b.ObservationTime,first=0;
            for(int cycle=0;cycle<2;cycle++){
                int packet=0,arrival=(int)Math.Round(.36*hz);
                for(int n=1;n<Math.Floor(1.1*hz);n++){
                    double t=cycle*1.1+n/(double)hz;
                    At(b,at+t);
                    var stamp=published.AddMilliseconds(1000+t*1000);
                    if(n==arrival){
                        if(motion.BodyLead!=0)
                            throw new Exception("Açık alanda eski omuz yükü kaldı");
                        r.UpdatePeer(RailGuest(dir,stamp,cycle==0?dx-2*side:dx,"perched"));
                        if(r.PerchedBalance(b.ObservationTime+.2)!=0)
                            throw new Exception("Duruş kesintisinde eski erişim kullanıldı");
                    }
                    if(packet<2&&n>(packet==0?.57:.80)*hz){
                        r.UpdatePeer(RailGuest(dir,stamp,away,"perched"));
                        packet++;
                    }
                    double previous=motion.BodyLead;
                    double expected=r.PerchedBalance(b.ObservationTime);
                    if(cycle==1&&n==arrival+1){
                        r.UpdatePeer(RailGuest(dir,stamp.AddMilliseconds(-9),dx,"perched"));
                        r.UpdatePeer(RailGuest(dir,stamp,dx,"perched"));
                        if(!Near(expected,r.PerchedBalance(b.ObservationTime)))
                            throw new Exception("Aynı yüzey yeniden bildirilince omuz esnemesi kesildi");
                    }
                    if((frame()-foot).Length>.05||!Near(motion.BodyLead,expected)||
                        expected/load<0||expected/load>1)
                        throw new Exception("Merkezdeki tutuş kaydı veya erişim aşıldı");
                    if(n==arrival){
                        if((frame()-foot).Length>.05||!Near(expected,motion.BodyLead))
                            throw new Exception("Tekrar çizilen temasta basınç arttı");
                        if(cycle==0)first=expected;
                        else if(first!=0&&Math.Abs(expected)<=Math.Abs(first))
                            throw new Exception("Küçük temas aynı tutuşun erişimini daralttı");
                    }
                    bool check=n==arrival||n==arrival+1;
                    double work=check?ShoulderWork(soles.Posture,1.0/hz,(1+soles.Posture.Load)*.5,
                        motion.Feet[1].Load,previous,expected,n==arrival):0;
                    soles.Observe(b,motion,stamp);
                    if(check){
                        if(Math.Abs(soles.Posture.Fatigue-work)>1e-11)
                            throw new Exception("İlk temasın veya esnemenin efor zamanı yanlış");
                        if(!Near(previous,expected))intervals[n-arrival]++;
                    }
                    // Muscle tone can shift the split even at zero shoulder displacement.
                    if(!soles.Current(b.ObservationTime)||soles.BearingDigits(0)==0||soles.BearingDigits(1)==0||
                        !Near(motion.Feet[0].Load+motion.Feet[1].Load,1)||
                        !Near(soles.Posture.Load,motion.Feet[1].Load-motion.Feet[0].Load))
                        throw new Exception("İki ayaktaki basınç aktarımla uyuşmadı");
                }
            }
            if(r.Travelling||b.Seed!=seed||b.Mind.Intention!=Intent.Meet||b.Action!=action||b.Target!=target||
                b.Mind.Travel.GoalGrip.HasValue||b.Mind.Travel.RestGrip.HasValue||
                b.Mind.Travel.Grips.Sum(g=>g.Transfers)!=transfers)
                throw new Exception("Omuz yükü harekete veya yeni adıma dönüştü");
            At(b,at+2.2);
            if((frame()-foot).Length>.05||motion.BodyLead!=0)
                throw new Exception("Yük ikinci açılmada sıfırlanmadı");
            At(b,at+2.26);
            var fresh=RailGuest(dir,published.AddMilliseconds(3260),dx,"perched");
            r.UpdatePeer(fresh);
            double pressure=r.PerchedBalance(b.ObservationTime);
            r.LoseSight();
            if(r.PerchedBalance(b.ObservationTime)!=0||(first==0)!=(pressure==0))
                throw new Exception("Görüş kaybı sonrasında temas ölçüldü veya boşluk basınç sayıldı");
            return first!=0;
        }

        // One advancing surface, with or without a smaller contact still
        // bearing on the trunk. Keep the actual landing, mesh and dish rims.
        static void LoadedGrip(string dir,Bird b,BirdMotion motion,Func<Point> frame,
                               Point foot,DateTime published,int dx,int hz,double load,int depth){
            var r=b.Room;int side=Math.Sign(load),away=dx-14*side;
            b.Fraction=.5;
            r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(500),away,"perched"));
            frame();b.Time++;b.Fraction=0;
            r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(1000),away,"perched"));
            frame();
            var seed=b.Seed;var action=b.Action;var target=b.Target;var soles=b.Attention.Soles;
            long transfers=b.Mind.Travel.Grips.Sum(g=>g.Transfers);
            int fps=depth>0?19:(hz==17?18:39);
            int arrival=depth>0?7:(hz==17?11:25);
            double at=b.ObservationTime;
            for(int n=1;n<=Math.Ceiling(.84*fps);n++){
                double t=n/(double)fps;
                At(b,at+t);
                var stamp=published.AddMilliseconds(1000+t*1000);
                if(depth==0&&n==Math.Ceiling(.345*fps))
                    r.UpdatePeer(RailGuest(dir,stamp,dx-2*side,"perched"));
                if(n==arrival){
                    double last=motion.BodyLead;
                    var fresh=RailGuest(dir,stamp,dx+depth*side,"perched");
                    r.UpdatePeer(fresh);
                    if(depth>0){
                        fresh.Fixtures=new[]{new Rect(foot.X-90,foot.Y-120,180,120)};
                        if(r.PerchedBalance(b.ObservationTime,b)!=last)
                            throw new Exception("Sabit yüzeyden geçerek omuz payı kullanıldı");
                        fresh.Fixtures=new Rect[0];
                    }
                    double next=r.PerchedBalance(b.ObservationTime,b);
                    if(next/load<last/load||next/load>1||last!=0&&next==last||
                        depth>0&&!Near(next,load))
                        throw new Exception("Yeni temasta destekli omuz payı kullanılmadı");
                }
                var current=frame();
                double slip=(current-foot).Length;
                if(slip>(depth==0||n<arrival?.05:depth-1.95)||motion.BodyLead/load<0||motion.BodyLead/load>1)
                    throw new Exception("Omuz ve ayak basıncı paylaşılmadı");
                if(n<arrival)continue;
                double before=motion.BodyLead;
                if((frame()-current).Length>.01||!Near(motion.BodyLead,before))
                    throw new Exception("Tekrar çizilen yüzey ikinci bir itki üretti");
                soles.Observe(b,motion,stamp);
                if((depth==0)!=soles.Current(b.ObservationTime)||
                    depth==0&&(soles.BearingDigits(0)==0||soles.BearingDigits(1)==0)||
                    depth>0&&slip<2||!Near(motion.Feet[0].Load+motion.Feet[1].Load,1))
                    throw new Exception("Kayan veya sabit tutuşta basınç kanıtı hatalı");
            }
            if(b.Seed!=seed||b.Action!=action||b.Target!=target||b.Mind.Intention!=Intent.Meet||
                r.Travelling||b.Mind.Travel.GoalGrip.HasValue||b.Mind.Travel.RestGrip.HasValue||
                b.Mind.Travel.Grips.Sum(g=>g.Transfers)!=transfers)
                throw new Exception("Dış basınç yeni niyet veya adım üretti");
        }

        static void ChosenGripChecks(string dir){
            var bird=Fresh();var motor=bird.Mind.Travel;var room=bird.Room;
            bird.Station=Place.Tunek;bird.Target=Place.Yemlik;
            var end=new Point(1433,956);
            room.SetAnchor(bird.Target,end);room.SetAnchor(bird.Station,new Point(1580,955));
            room.SetRail(new[]{new Point(1295,954),new Point(1883,959)},new Rect[0]);
            room.Layout(new Rect(1504,853,131,105),new Point(1580,955));
            var now=DateTime.UtcNow;
            room.UpdatePeer(RailGuest(dir,now,0,"perched"));
            int seed=bird.Seed;var intent=bird.Mind.Intention;
            if(!room.OccupiedFoothold(bird.Target,null,now)||
               room.OccupiedFoothold(bird.Target,.75,now)||
               room.OccupiedFoothold(bird.Target,null,now.AddSeconds(3.1))||
               room.OccupiedFoothold(bird.Target,null,now.AddSeconds(-1))||
               motor.Begin(bird,bird.Target)!=Act.Bakiniyor||motor.Active!=-1||
               bird.Seed!=seed||bird.Mind.Intention!=intent||bird.Target!=Place.Yemlik||room.Travelling)
                throw new Exception("Dolu tutuşta motor veya hedef değişti");
            Check(true,"Yük taşıyan ayaktaki tutuş kalkış üretmiyor, ayrı tutuş ve süresi geçen ölçüm serbest");
            var free=RailGuest(dir,now,0,"perched",true);
            if(!free.Feet.Contains(end)||free.CoversGrip(end)||free.CoversGrip(new Point(1422,956))||
               !free.CoversGrip(new Point(1421,956))||RailGuest(dir,now,0,"airborne").CoversGrip(end))
                throw new Exception("Ayakların arası veya havadaki ayak dalı kapattı");
            room.UpdatePeer(RailGuest(dir,now.AddMilliseconds(10),138,"perched"));
            Check(!room.OccupiedFoothold(bird.Target,null,now.AddMilliseconds(10)),
                "Ölçülen iki ayağın arası, teğet noktası ve boşalan tutuş engel sayılmıyor");

            int done=0,balanced=0,unloaded=0,retained=0,confirmed=0,interrupted=0;
            var intervals=new int[2];
            int continuing=0,partial=0,rim=0;
            int shared=0,returned=0,pressed=0,loadedAgain=0,clearAgain=0;
            foreach(bool narrow in new[]{false,true})
            foreach(bool intermittent in narrow?new[]{false,true}:new[]{false})
            foreach(bool centred in narrow&&!intermittent?new[]{false,true}:new[]{false})
            foreach(int depth in centred?new[]{-1,0,5,13}:new[]{-1})
            foreach(bool right in new[]{true,false})foreach(int hz in new[]{17,35}){
                var b=Fresh();var r=b.Room;b.Time=1000;b.Station=b.Target=right?Place.Yemlik:Place.Suluk;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
                var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
                Func<Point,Point> project=p=>origin+(Vector)p*scale;
                Func<Rect,Rect> box=p=>p.IsEmpty?Rect.Empty:new Rect(project(p.TopLeft),project(p.BottomRight));
                foreach(Place p in Enum.GetValues(typeof(Place)))r.SetAnchor(p,project(scene.Support(p)));
                r.SetRail(scene.BranchProfile().Select(project).ToArray(),
                    new[]{new Rect(1335,962,61,32),new Rect(1777,962,61,32)},true);
                int dx=narrow?(right?(hz==17?204:207):(hz==17?117:124)):138;
                var published=DateTime.UtcNow;
                var guest=RailGuest(dir,published,dx,"perched");
                r.UpdatePeer(guest);
                var motion=(BirdMotion)typeof(AviaryScene).GetField("motion",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(scene);
                Func<Point> frame=()=>{
                    scene.Pose(b);var feet=project(scene.GroundBelowFeet());var body=box(scene.BirdBounds());
                    var parts=scene.ContactParts().Select(box).ToArray();
                    scene.MeasureFlightLayout(r,body,feet,parts,scale);
                    var shift=r.Position(b,body);
                    if(r.Blocked||r.Peer!=null&&parts.Any(p=>!p.IsEmpty&&r.Peer.OccupiedBody.Any(h=>
                        NeighbourHabitat.Penetrates(Shift(p,shift),h))))
                        throw new Exception("Seçilmiş tutuşa uçuşta temas "+right+" / "+hz+" / "+b.ObservationTime);
                    if(narrow&&(!r.Travelling||r.LegProgress(b)>=FlightPath.ExtensionStart)){
                        var trunk=FeedingPose.BodyTransform(motion);
                        for(int i=0;i<2;i++)
                            if((trunk.Transform(FootPose.Hip(i))-motion.Feet[i].Palm).Length>2*FootPose.LegLink)
                                throw new Exception("Omuz yükü bacağın erişimini aştı");
                    }
                    return feet+shift;
                };
                frame();
                double? grip=narrow?(double?)null:(right?.81:.18);
                b.Mind.Travel.GoalGrip=grip;b.Mind.Intention=Intent.Meet;
                var target=right?Place.Suluk:Place.Yemlik;
                b.Target=target;b.Action=Act.Ucuyor;b.Elapsed=0;
                if(narrow){
                    // Inside the shifted shoulder but outside the first core.
                    var endPoint=project(scene.Support(target));
                    double edge=.30*box(scene.BirdBounds()).Height+.25;
                    guest.Fixtures=new[]{new Rect(endPoint.X+(right?edge:-edge-1),endPoint.Y-60,1,16)};
                    if(r.ResidentOverflight(b)!=0||r.Travelling)
                        throw new Exception("Karşı kenardaki sabit cisim atlandı");
                    guest.Fixtures=new Rect[0];
                }
                seed=b.Seed;b.Duration=r.ResidentOverflight(b);
                var goal=r.FlightGoal(b);
                double error=(goal-project(scene.Support(target))).Length;
                if(b.Duration<=0||(narrow?error>.02:error<10))
                    throw new Exception("Seçilmiş tutuş değişti");
                var foot=new Point();
                for(int n=0;n<=b.Duration*hz;n++){
                    b.Elapsed=n/hz;b.Time=1000+b.Elapsed;b.Fraction=(n%hz)/(double)hz;
                    foot=frame();
                }
                if(!r.Touchdown||(foot-goal).Length>.02)throw new Exception("İlk kavrama noktası kaydı");
                double load=motion.BodyLead;
                if(narrow&&Near(motion.Feet[1].Load-motion.Feet[0].Load,load/FlightPath.FootOffset)&&
                    Near(motion.Feet[0].Load+motion.Feet[1].Load,1))shared++;
                Life.AfterRoomFrame(b);
                if(r.Travelling||r.Abroad||b.Station!=target||b.Target!=target||b.Mind.Travel.RestGrip!=grip||
                    b.Mind.Travel.GoalGrip.HasValue||b.Seed!=seed||b.Mind.Intention!=Intent.Meet||
                    (frame()-foot).Length>.05)throw new Exception("Konuşta tutuş farkı iki kez uygulandı");
                if(!narrow){done++;continue;}
                if((right?load:-load)<=0||Math.Abs(load)>FlightPath.FootOffset-FootPose.TipPad||
                    Math.Abs(load-motion.BodyLead)>1e-8)throw new Exception("Konuşta yük aktarımı kesildi");
                for(int n=1;n<=hz/2;n++){
                    b.Fraction=n/(double)hz;
                    if((frame()-foot).Length>.05||Math.Abs(load-motion.BodyLead)>1e-8)
                        throw new Exception("Kısalan siluet boşluk sayıldı");
                }
                if(depth>=0){
                    LoadedGrip(dir,b,motion,frame,foot,published,dx,hz,load,depth);
                    if(depth==0)continuing++;else if(depth==5)partial++;else rim++;
                    continue;
                }
                if(centred){
                    if(CentredGrip(dir,b,motion,frame,foot,published,dx,hz,load,intervals))loadedAgain++;else clearAgain++;
                    continue;
                }
                if(intermittent){
                    // A change seen at the host's 250 ms cadence can span the
                    // entire unloading interval, regardless of render rate.
                    int away=dx+(right?-14:14);
                    var opening=RailGuest(dir,published.AddMilliseconds(250),away,"perched");
                    r.UpdatePeer(opening);
                    for(int n=0;n<=hz/2;n++){
                        b.Fraction=.5+n/(double)hz;
                        if(n==1)r.UpdatePeer(opening);
                        if(n==2)r.UpdatePeer(guest); // delayed packet
                        if(n==(hz+3)/4)r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(500),dx,"perched"));
                        if((frame()-foot).Length>.05||Math.Abs(load-motion.BodyLead)>1e-8)
                            throw new Exception("Tek açıklık yayını tutuşu kaydırdı");
                    }
                    retained++;
                    b.Time++;b.Fraction=0;
                    r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(750),away,"perched"));
                    frame();b.Fraction=.25;
                    r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(1000),away,"perched"));
                }else{
                    balanced++;
                    r.UpdatePeer(null);
                }
                if((frame()-foot).Length>.05)throw new Exception("Yük çözülmeden tutuş kaydı");
                double at=b.ObservationTime;
                if(Math.Abs(load-r.PerchedBalance(at))>1e-8||
                    Math.Abs(load*.5-r.PerchedBalance(at+.125))>1e-8||
                    Math.Abs(load-r.PerchedBalance(at))>1e-8||r.PerchedBalance(at+.25)!=0)
                    throw new Exception("Destek basıncı zamana göre çözülmedi");
                if(intermittent){
                    // Interrupt a confirmed opening while both palms are
                    // still planted. No counter-movement or new grip.
                    double first=1.0/hz;
                    At(b,at+first);
                    if((frame()-foot).Length>.05)throw new Exception("İlk yük değişiminde kayma");
                    double last=motion.BodyLead;
                    if(!(last/load>0&&last/load<1))throw new Exception("Kısmi omuz yükü yok");
                    var returning=RailGuest(dir,published.AddMilliseconds(1160),dx,"perched");
                    r.UpdatePeer(returning);
                    int away=dx+(right?-14:14);
                    var clear=RailGuest(dir,published.AddMilliseconds(1410),away,"perched");
                    var soles=b.Attention.Soles;
                    var action=b.Action;
                    foreach(double elapsed in new[]{.16,.16,.22,.33,.41,.49,.59,.66}){
                        At(b,at+elapsed);
                        if(elapsed==.41||elapsed==.49)r.UpdatePeer(clear);
                        if(elapsed==.59)r.UpdatePeer(returning); // delayed
                        if(elapsed==.66)r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(1660),away,"perched"));
                        if((frame()-foot).Length>.05||Math.Abs(last-motion.BodyLead)>1e-8||
                            Math.Abs(last-r.PerchedBalance(b.ObservationTime))>1e-8)
                            throw new Exception("Yeniden daralan alanda omuz veya tutuş sıçradı");
                        soles.Observe(b,motion,published.AddMilliseconds(1000+elapsed*1000));
                        if(!soles.Current(b.ObservationTime)||soles.BearingDigits(0)==0||soles.BearingDigits(1)==0)
                            throw new Exception("Duran ayaklarda basınç kayboldu");
                    }
                    at=b.ObservationTime;
                    if(b.Action!=action||b.Mind.Travel.RestGrip!=grip||b.Mind.Travel.GoalGrip.HasValue||
                        Math.Abs(last*.5-r.PerchedBalance(at+.125))>1e-8||r.PerchedBalance(at+.25)!=0)
                        throw new Exception("Yük son ölçümden çözülmedi");
                    interrupted++;

                    // This time the solid reaches the already drawn torso.
                    // The preceding frame has spent most of its lean.
                    At(b,at+.08);frame();
                    At(b,at+.17);frame();
                    double before=motion.BodyLead;
                    var torso=box(scene.ContactParts()[0]);
                    var close=RailGuest(dir,published.AddMilliseconds(1854),dx,"perched");
                    At(b,at+.194);r.UpdatePeer(close);
                    close.Fixtures=new[]{new Rect(right?torso.Right+.125:torso.Left-.25,torso.Top,.125,torso.Height)};
                    if(!Near(r.PerchedBalance(b.ObservationTime),before))
                        throw new Exception("Omuz yükü karşı yandaki sabit yüzeyi geçti");
                    close.Fixtures=new Rect[0];
                    double impact=r.PerchedBalance(b.ObservationTime);
                    if(impact/last<before/last-1e-8||impact/last>1||
                        (frame()-foot).Length>.05||!Near(impact,motion.BodyLead))
                        throw new Exception("Geç gelen yüzey tutuşu kaydırdı veya omuz erişimi aşıldı");
                    if(!Near(before,impact))returned++;
                    long steps=b.Mind.Travel.Grips.Sum(g=>g.Transfers);
                    // A read ahead cannot advance a spring or carry its
                    // residual across a discontinuity in projected poses.
                    double single=r.PerchedBalance(at+.31);
                    if(!Near(impact,r.PerchedBalance(at+.38))||!Near(impact,r.PerchedBalance(at+.194)))
                        throw new Exception("Duruş kesintisinde eski basınç sürdü");
                    double pressure=impact;
                    foreach(double elapsed in new[]{.194,.194,.245,.31}){
                        At(b,at+elapsed);
                        double predicted=r.PerchedBalance(b.ObservationTime);
                        var pos=frame();
                        soles.Observe(b,motion,published.AddMilliseconds(1660+1000*elapsed));
                        if((pos-foot).Length>.05||!Near(predicted,motion.BodyLead)||
                            predicted/last<pressure/last-1e-8||predicted/last>1||
                            Math.Abs(predicted-impact)>FootPose.TipPad||elapsed==.194&&!Near(impact,predicted)||
                            !Near(motion.Feet[0].Load+motion.Feet[1].Load,1)||
                            !soles.Current(b.ObservationTime)||soles.BearingDigits(0)==0||soles.BearingDigits(1)==0||
                            !Near(soles.Posture.Load,motion.Feet[1].Load-motion.Feet[0].Load))
                            throw new Exception("Geç temas basıncı veya iki ayaklı destek kayboldu");
                        pressure=predicted;
                    }
                    if(Near(pressure,single)&&soles.Posture.Load*impact>0&&soles.Posture.Fatigue*impact>0&&
                        b.Mind.Travel.Grips.Sum(g=>g.Transfers)==steps)pressed++;
                    At(b,at+.444);r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(2104),away,"perched"));
                    frame();
                    At(b,at+.694);r.UpdatePeer(RailGuest(dir,published.AddMilliseconds(2354),away,"perched"));
                    frame();at=b.ObservationTime;
                    if(!Near(pressure,r.PerchedBalance(at))||!Near(pressure*.5,r.PerchedBalance(at+.125)))
                        throw new Exception("Yeni yük boşalan alanda eski duruştan çözüldü");
                }
                At(b,at+.3);
                if((frame()-foot).Length>.05||motion.BodyLead!=0||b.Seed!=seed||
                    b.Mind.Intention!=Intent.Meet||b.Target!=target)throw new Exception("Denge dönüşünde kayma");
                if(intermittent)confirmed++;else unloaded++;
            }
            Check(done==4,"İki yönde ve iki çizim hızında seçilen tutuşa çarpmadan inildi, ilk destekli karede kayma 0,05 pikselden az");
            Check(balanced==4,"Dar inişte iki yönde yük ayaklar arasında kalıyor ve sabit cisimler korunuyor");
            Check(unloaded==4,"Kısalan gövde görüntüsü dönüş boşluğu sayılmıyor, komşu uzaklaşınca ayaklar kaymadan yük çözülüyor");
            Check(retained==4,"Tek ölçümdeki açıklık, tekrar çizim ve gecikmiş paket omuz yükünü boşaltmıyor");
            Check(confirmed==4,"Ardışık iki ölçümde alan açıldığında ayaklar kaymadan yük merkeze dönüyor");
            Check(interrupted==4,"Alan yeniden daralınca iki ayağın basıncı ve son omuz yükü korunuyor, çözülme o yükten sürüyor");
            Check(intervals[0]==6,"İki yönde altı yeni temas önceki zamana kas yükü eklemiyor");
            Check(intervals[1]==6,"Omuz esnemesi aynı yüzey yeniden yayımlandığında sürüyor ve efor zamanla uyumlu");
            Check(continuing==4,"İkinci basınçta kalan omuz payı iki ayağın tutuşunu koruyor");
            Check(partial==4,"Ölçülmüş omuz sınırından artan basınç dalda çözülüyor, kayan tabanda eski yük sayılmıyor");
            Check(rim==4,"Kap kenarından uzakta kalan ayakların dal üzerindeki yolu görüntüdeki örtüşmeyle kesilmiyor");
            Check(shared==24,"İki ayakla tutuşta basınç merkezi dar inişin gövde yükünü taşıyor");
            Check(returned==3,"Geç gelen üç yüzeyde omuz aktarımı tutuşu koruyor, dördüncü açıklık ek yük oluşturmuyor");
            Check(loadedAgain==3,"Yeniden temas eden üç duruşta küçük ve büyük yükler tutuş kaymadan iki ayağa dağılıyor");
            Check(clearAgain==1,"Gövdeye ulaşmayan yüzey ve kesilen görüş yeni omuz basıncı oluşturmuyor");
            Check(pressed==4,"Dört duruşta basınç ve efor yük taşıyan tarafta artıyor, tekrarlar adım sayılmıyor");
        }
    }
}
