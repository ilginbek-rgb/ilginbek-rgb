using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // A measured departure on the other rail in this test scene.
        internal void StartCrossingFixture(int side){
            Abroad=true;supportSession=Peer.Session;restOffset=new Vector(-side*350,0);
        }
    }

    public static partial class Checks
    {
        // A body on the rail rises into a crossing after toe-off. A
        // second run with the identical flight provides the old path.
        sealed class RailCrossing
        {
            internal readonly Bird Bird=Fresh();
            internal RoomTravel Room {get{return Bird.Room;}}
            internal readonly Point Goal;
            internal readonly int Side;
            internal RailCrossing(int side,bool returning){
                Side=side;Goal=new Point(side*480,0);
                var feet=new Point();var body=new Rect(-53,-110,106,110);
                Bird.Time=1000;Bird.Station=Bird.Target=Place.Yemlik;
                Room.SetAnchor(Place.Yemlik,feet);
                Room.SetAnchor(Place.Tunek,new Point(side*240,0));
                Room.SetAnchor(Place.Suluk,Goal);
                Room.SetRail(side>0?new[]{feet,Goal}:new[]{Goal,feet},new Rect[0]);
                Room.Layout(body,feet,null,85);Room.Position(Bird,body);
                Room.Peer=new NeighbourHabitat{Session="rail",Scale=1,Left=new Point(-80,0),Right=new Point(80,0)};
                Raise(38);
                Bird.Target=Place.Suluk;Bird.Action=Act.Ucuyor;
                Room.Abroad=returning;
                Bird.Duration=returning?Room.Begin(Bird,Bird.Target,Act.Iciyor):Room.ResidentOverflight(Bird);
                if(Bird.Duration<=0||!Room.Travelling)throw new Exception("Missing measured crossing");
            }
            internal void Raise(double height){
                Room.Peer.Body=new Rect(240*Side-38,-height,76,height+7);
            }
            internal void At(double phase){
                double seconds=phase*Bird.Duration;
                Bird.Elapsed=(int)seconds;Bird.Time=1000+Bird.Elapsed;Bird.Fraction=seconds-Bird.Elapsed;
            }
            internal Rect Body(double phase){return Room.ForecastBody(Goal,phase);}
            internal double Gap(){
                double gap=double.PositiveInfinity;
                var previous=Body(.2);var other=Room.Peer.Body;
                for(int i=1;i<=2000;i++){
                    var current=Body(.2+(FlightPath.Contact-.2)*i/2000);
                    var swept=Rect.Union(previous,current);
                    if(swept.Right>other.Left&&swept.Left<other.Right)gap=Math.Min(gap,other.Top-swept.Bottom);
                    previous=current;
                }
                return gap;
            }
        }
        static void ChangingClearanceChecks(){
            double before=0,after=double.PositiveInfinity,peak=0;
            foreach(int side in new[]{-1,1})foreach(bool returning in new[]{false,true}){
                var r=new RailCrossing(side,returning);var b=r.Bird;
                var seed=b.Seed;var decision=b.Mind.Intention;var target=b.Target;
                var grip=b.Mind.Travel.GoalGrip;int duration=b.Duration;
                var phases=Enumerable.Range(0,1001).Select(i=>i/1000.0).ToArray();
                var old=phases.Select(r.Body).ToArray();
                var turns=phases.Select(p=>r.Room.StrokeTurns(b,p)).ToArray();
                r.At(.2);r.Raise(80);
                before=Math.Min(before,r.Gap());
                if(!r.Room.NewObstruction(b,r.Goal,.2))throw new Exception("Missing changed space");
                r.Room.CheckSupport(b);
                after=Math.Min(after,r.Gap());
                var corrected=phases.Select(r.Body).ToArray();
                r.Room.CheckSupport(b);
                for(int i=0;i<phases.Length;i++){
                    double p=phases[i],rise=old[i].Y-corrected[i].Y;
                    if(old[i].X!=corrected[i].X||rise<0||corrected[i]!=r.Body(p)||
                       (p<=.2||p>=FlightPath.Contact)&&rise!=0||turns[i]!=r.Room.StrokeTurns(b,p))
                        throw new Exception("Discontinuous crossing or repeated correction");
                    peak=Math.Max(peak,rise);
                }
                if(b.Seed!=seed||decision!=b.Mind.Intention||target!=b.Target||grip!=b.Mind.Travel.GoalGrip||
                   b.Action!=Act.Ucuyor||b.Duration!=duration||r.Room.FlightGoal(b)!=r.Goal)
                    throw new Exception("Changed choice or motor clock");
            }
            Console.WriteLine("    Crossing gap {0:F3} -> {1:F3} px, peak {2:F3} px",before,after,peak);
            Check(before< -5&&after>=.5&&peak>0&&peak+before<1.5,
                "Kalkıştan sonra yükselen komşu için her iki yönde de dal geçişi ve dönüş aynı hedefle açıklık kazanıyor");
            CrossingLimits();
            CrossingMatrixChecks();
            ProjectedCrossingChecks();
            GripIntervalChecks();
        }
        static int Intersections(RailCrossing trial,double start){
            var old=trial.Body(start);int count=0;
            for(int i=1;i<=2000;i++){
                var current=trial.Body(start+(FlightPath.Contact-start)*i/2000);
                if(NeighbourHabitat.Blocks(old,current,trial.Room.Peer.Body))count++;
                old=current;
            }
            return count;
        }
        static void CrossingMatrixChecks(){
            int safe=0,raised=0,retained=0;
            foreach(double start in new[]{.12,.20,.26,.30,.34}){
                int updates=0,conflicts=0;
                foreach(int side in new[]{-1,1})foreach(bool returning in new[]{false,true})
                foreach(double height in new[]{45.0,65,75,85,110,140})foreach(int dx in new[]{-60,-30,0,30,60}){
                    var c=new RailCrossing(side,returning);
                    c.At(start);c.Raise(height);c.Room.Peer.Body.Offset(side*dx,0);
                    var first=c.Body(start);var end=c.Body(FlightPath.Contact);
                    bool conflict=Intersections(c,start)>0;
                    if(conflict)conflicts++;else safe++;
                    c.Room.CheckSupport(c.Bird);
                    if(!c.Room.AdjustedCrossing)continue;
                    if(!conflict||first!=c.Body(start)||end!=c.Body(FlightPath.Contact)||Intersections(c,start)!=0)
                        throw new Exception("Unsafe or unnecessary correction");
                    updates++;
                }
                Console.WriteLine("    Phase {0:F2} · {1} conflicts, {2} corrections",start,conflicts,updates);
                raised+=updates;retained+=conflicts-updates;
            }
            Check(safe>0&&raised>0&&retained>0&&raised+safe+retained==600,
                "600 geçişte açık yola dokunulmuyor, kabul edilen düzeltmeler 2.000 aralıkta gövdeyi geçiriyor");
        }
        static void CrossingLimits(){
            foreach(int side in new[]{-1,1}){
                foreach(string kind in new[]{"clear","ceiling","late","high","paused","landed","below"}){
                    var c=new RailCrossing(side,false);
                    var poses=Enumerable.Range(0,101).Select(i=>c.Body(i*.01)).ToArray();
                    c.At(kind=="late"?.345:kind=="landed"?.9:.2);
                    c.Raise(kind=="clear"?50:kind=="high"?200:80);
                    if(kind=="paused")c.Bird.Paused=true;
                    if(kind=="ceiling")c.Room.Peer.Fixtures=new[]{new Rect(240*side-20,-202,40,17)};
                    if(kind=="below")c.Room.Peer.Body=new Rect(240*side-20,-220,40,50);
                    c.Room.CheckSupport(c.Bird);
                    if(c.Room.AdjustedCrossing||poses.Where((p,i)=>c.Body(i*.01)!=p).Any())
                        throw new Exception("Unexpected motion in "+kind);
                }
                var test=new RailCrossing(side,false);
                test.At(.2);test.Raise(80);test.Room.CheckSupport(test.Bird);
                var held=test.Body(.225);
                test.At(.225);test.Raise(84);test.Room.CheckSupport(test.Bird);
                if(test.Body(.225)!=held||test.Gap()<.5)throw new Exception("Discontinuous second correction");
                test.Room.Reset();
                if(test.Room.AdjustedCrossing)throw new Exception("Lift survived reset");
            }
            Check(true,"Alçak tavan, yüksek engel ve geç temas ek sıçrama üretmiyor, art arda iki ölçüm konumu koruyor");
        }
        // Replay the measured return on two clocks. Freeze learning
        // before two new speeds. Duplicate reads must not create trials.
        static void CrossingForecasts(Point[] poses,bool[] touched,int start,double unit,double rate){
            var goal=poses.Last();var origin=poses[start];double radius=(goal-origin).Length*.05;
            string reference=null;double[] predicted=new double[2],feet=new double[2];
            foreach(int copies in new[]{1,8}){
                var memory=new FlightTiming();
                for(int trial=0;trial<66;trial++){
                    double factor=trial<64?(trial%2==0?.86:1.13):(trial==64?.94:1.055);
                    double dt=factor/25,now=1000+trial*5;
                    var trace=new FlightTimingTrace(origin,goal,unit,now,memory,3);
                    double? approach=null,alignment=null;
                    int entered=0,landed=0;
                    for(int i=start+1;i<poses.Length;i++){
                        double stamp=now+(i-start)*dt;
                        for(int j=0;j<copies;j++)trace.Observe(poses[i],goal,stamp,touched[i]);
                        double? remaining=trace.Remaining(stamp),contact=trace.TouchdownRemaining(stamp);
                        if(remaining.HasValue&&!approach.HasValue)approach=stamp-now+remaining.Value;
                        if(contact.HasValue&&!alignment.HasValue)alignment=stamp-now+contact.Value;
                        if(entered==0&&(poses[i]-goal).Length<=radius)entered=i-start;
                        if(landed==0&&touched[i])landed=i-start;
                    }
                    if(trial==0&&(approach.HasValue||alignment.HasValue))throw new Exception("Untrained forecast");
                    if(trial<64){
                        trace.Finish(memory,now+(poses.Length-1-start)*dt,rate);
                        continue;
                    }
                    if(!approach.HasValue||!alignment.HasValue||entered<=0||landed<=entered||
                        Math.Abs(approach.Value-entered*dt)>dt||Math.Abs(alignment.Value-landed*dt)>dt)
                        throw new Exception("Timing outside the measured frame");
                    int k=trial-64;
                    if(copies==1){
                        predicted[k]=approach.Value;feet[k]=alignment.Value;
                        Console.WriteLine("    Clock {0:F3} · near {1:F4}/{2:F4}, feet {3:F4}/{4:F4}",
                            factor,approach.Value,entered*dt,alignment.Value,landed*dt);
                    }else if(predicted[k]!=approach.Value||feet[k]!=alignment.Value)
                        throw new Exception("Repeated sample changed estimate");
                }
                var xml=new System.Xml.Serialization.XmlSerializer(typeof(FlightTiming));
                using(var writer=new System.IO.StringWriter(System.Globalization.CultureInfo.InvariantCulture)){
                    xml.Serialize(writer,memory);
                    if(!memory.Valid()||reference!=null&&reference!=writer.ToString())
                        throw new Exception("Changed crossing memory");
                    reference=writer.ToString();
                }
            }
            Check(true,"64 geçiş ardından iki yeni süre deneniyor, her kareyi sekiz kez okumak belleği veya tahmini değiştirmiyor");
        }
        static void ProjectedCrossingChecks(){
            int failed=0,landed=0;double worst=0,shortest=1,longest=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{17,25,60})foreach(bool update in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=side==1?Place.Yemlik:Place.Suluk;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
                var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
                Func<Point,Point> project=p=>origin+(Vector)p*scale;
                Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
                room.SetRail(scene.BranchProfile().Select(project).ToArray(),new Rect[0],true);
                double x=1550-side*170;
                var launch=project(scene.GroundBelowFeet())-new Vector(side*350,0);
                room.Peer=new NeighbourHabitat{Session="other",Scale=1,Body=new Rect(x,892,78,80),
                    Left=launch-new Vector(100,0),Right=launch+new Vector(100,0)};
                room.StartCrossingFixture(side);
                Func<Point> frame=()=>{
                    scene.Pose(b);var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                    var parts=scene.ContactParts().Select(box).ToArray();
                    scene.MeasureFlightLayout(room,body,feet,parts,scale);
                    var shift=room.Position(b,body);
                    return feet+shift;
                };
                var last=frame();b.Target=side==1?Place.Suluk:Place.Yemlik;b.Action=Act.Ucuyor;b.Elapsed=0;
                b.Duration=room.Begin(b,b.Target,Act.Dinleniyor);
                if(b.Duration<=0)throw new Exception("Missing return");
                int blocked=0;var goal=room.FlightGoal(b);
                var poses=new Point[hz*b.Duration+1];var touched=new bool[poses.Length];
                int change=(int)Math.Round(.2*hz*b.Duration);
                for(int i=0;i<=hz*b.Duration;i++){
                    double time=i/(double)hz;b.Elapsed=(int)time;b.Time=1000+b.Elapsed;b.Fraction=time-b.Elapsed;
                    if(i==change){
                        room.Peer.Body=new Rect(x,804,78,168);
                        if(update){room.CheckSupport(b);room.CheckSupport(b);}
                    }
                    var cur=frame();
                    scene.SenseFeathers(b);
                    poses[i]=cur;touched[i]=room.Touchdown;
                    if(room.Blocked)blocked++;
                    if(update)worst=Math.Max(worst,(cur-last).Length*hz);
                    last=cur;
                }
                var memory=b.Mind.Travel;
                bool touch=room.Touchdown;
                var interval=b.Attention.Soles.ClosureTiming.LastDelay;
                if(update){
                    if(!interval.HasValue||memory.GripTiming==null||memory.GripTiming.Landings!=1)
                        throw new Exception("Missing measured two-foot closure");
                    var pressure=memory.GripTiming.Pressure;
                    if(pressure==null||pressure.Pairs!=1||pressure.Gain.Checks!=0||!pressure.Valid(1))
                        throw new Exception("Missing physical pressure or premature confidence");
                    shortest=Math.Min(shortest,interval.Value);
                    longest=Math.Max(longest,interval.Value);
                }else if(interval.HasValue||memory.GripTiming!=null)throw new Exception("Blocked feet learned a closure");
                if(memory.CrossingTiming.Evidence.Sum()!=0)throw new Exception("Premature learning");
                room.Arrive(b);room.Arrive(b);
                double evidence=memory.CrossingTiming.Evidence.Sum();
                if(!memory.Valid()||memory.Timing.Evidence.Sum()!=0)throw new Exception("Mixed flight measurements");
                if(update&&side==1&&hz==25){
                    double unit=(project(scene.Support(Place.Suluk))-project(scene.Support(Place.Tunek))).Length;
                    CrossingForecasts(poses,touched,change-1,unit,b.Traits.LearningRate);
                    var xml=new System.Xml.Serialization.XmlSerializer(typeof(TravelLearning));
                    using(var stream=new System.IO.MemoryStream()){
                        xml.Serialize(stream,memory);
                        stream.Position=0;
                        var copy=(TravelLearning)xml.Deserialize(stream);
                        if(!copy.Valid()||copy.GripTiming==null||copy.GripTiming.Delay!=interval.Value||
                            copy.GripTiming.Pressure==null||copy.GripTiming.Pressure.Share!=memory.GripTiming.Pressure.Share||
                            !copy.CrossingTiming.Evidence.SequenceEqual(memory.CrossingTiming.Evidence)||
                            !copy.CrossingTiming.Seconds.SequenceEqual(memory.CrossingTiming.Seconds))
                            throw new Exception("Crossing memory changed after saving");
                        copy.CrossingTiming.Seconds[0]=double.NaN;
                        if(copy.Valid())throw new Exception("Invalid learned duration");
                    }
                }
                if(!update&&blocked>0&&!touch&&evidence==0)failed++;
                if(update&&blocked==0&&touch&&(last-goal).Length<=2&&
                    Near(evidence,b.Traits.LearningRate)&&memory.CrossingTiming.Midflight!=null)landed++;
            }
            Console.WriteLine("    WPF · blocked controls {0}/6, clear arrivals {1}/6, peak {2:F2} px/s",failed,landed,worst);
            Console.WriteLine("    Two-foot interval {0:F2} to {1:F2} ms",shortest*1000,longest*1000);
            Check(shortest>.08&&longest<.16&&longest-shortest<.012,
                "İki ayağın yük altında kapanması altı inişte birer kez ölçülüyor, engellenen altı uçuşta öğrenilmiyor");
            Check(failed==6&&landed==6&&worst<540,
                "İki yönde üç çizim hızında takılmadan iniş, her tamamlanmış geçişten tek ve ayrı zaman ölçümü");
        }
    }
}
