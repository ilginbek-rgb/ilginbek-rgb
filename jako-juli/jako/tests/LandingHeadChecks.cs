using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        internal bool LandingClearance(Vector shift,bool split){
            return ClearGripSweep(parts,Peer.Outline.Strips,shift,split);
        }
        internal bool LandingCorner(Rect from,Rect to,Vector oldRounding,Vector newRounding){
            previousParts=new[]{from};previousRounding=oldRounding;
            to.Offset(newRounding);
            return ClearGripSweep(new[]{to},new[]{new Rect(0,0,1,1)},-newRounding,false);
        }
    }

    public static partial class Checks
    {
        static void LandingPixelChecks(){
            var room=new RoomTravel();
            // Lower right corner from (-2,2+h) to (2,-2+h). Its x and y
            // coincide halfway even after equal offsets along the two axes.
            // Both are positive somewhere iff their midpoint sum is positive.
            foreach(double h in new[]{-.2,.2})
            foreach(double a in new[]{-.3,0,.3})foreach(double b in new[]{-.3,0,.3}){
                var from=new Rect(-3,1+h,1,1);var to=new Rect(1,-3+h,1,1);
                bool clear=h<0&&h+a+b<0;
                if(room.LandingCorner(from,to,new Vector(a,a),new Vector(b,b))!=clear)
                    throw new Exception("Köşe geçişi "+h+" / "+a+" / "+b);
            }
            Check(!room.LandingCorner(Rect.Empty,new Rect(-1.1,0,1,1),new Vector(),new Vector(.3,0))&&
                !room.LandingCorner(Rect.Empty,new Rect(-.9,0,1,1),new Vector(),new Vector(-.3,0))&&
                room.LandingCorner(Rect.Empty,new Rect(-1,0,1,1),new Vector(),new Vector()),
                "Konma düzeltmesi iki ayrı yolu ve yeni görünen yüzeyin iki izdüşümünü denetliyor");
        }

        // A still neighbour fits in the notch between the skull and bill.
        // Freeze both projections from the first load until the flight ends.
        static void LandingHeadChecks(int side,Point home,Rect body,Func<Bird> launch,int[] trunk,int[] cranial){
            var reference=launch();PoseAt(reference,1);
            var free=reference.Room.Position(reference,body);
            var wall=new Rect(home+free+new Vector(side>0?20:-32,-35),new Size(12,5));
            var outline=ProjectedWall(wall);
            int open=0,stops=0,guards=0,learned=0,rejected=0;
            foreach(int hz in new[]{19,40,80})
            foreach(int probe in cranial)
            foreach(string sample in new[]{"notch","corner","hit","across","pixel","missing","stale","lostEdge","gap","fixed","coarse"}){
                if(probe!=cranial[0]&&(sample=="notch"||sample=="gap"||sample=="fixed"||sample=="coarse"))continue;
                var b=launch();var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                // Feed an isolated timing trace the actual positions and
                // alignment bits. It has no feedback path into the flight.
                var memory=new FlightTiming();
                var trace=new FlightTimingTrace(home,home+free,150,0,memory,3);
                double contact=FlightPath.Contact*b.Duration;
                if(sample=="notch"||sample=="hit"){
                    for(int k=-(int)(contact*hz);k< -1;k++){
                        double t=contact+(k+.1)/hz;
                        PoseAt(b,t/b.Duration);
                        var shift=room.Position(b,body);
                        trace.Observe(home+shift,home+free,t,room.Touchdown);
                    }
                }
                Func<int,Vector> frame=k=>{
                    double seconds=sample=="gap"&&k>0?.21:(k+.1)/hz;
                    PoseAt(b,Math.Min(1,FlightPath.Contact+seconds/b.Duration));
                    var patches=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                    Func<double,double,double,double,Rect> piece=(x,y,w,h)=>
                        new Rect(side>0?x+20:-20-x-w,y-35,w,h);
                    foreach(int p in trunk)patches[p]=piece(-35,3,14,20);
                    patches[cranial[0]]=piece(-19,-8,15,16);
                    patches[cranial[1]]=piece(-6,-6,10,4);
                    patches[cranial[2]]=piece(-7,-3,9,2);
                    bool diamond=sample=="corner"||sample=="lostEdge";
                    if(diamond)patches[probe]=piece(-12,-12,14,14);
                    if(sample=="hit"&&k>0)patches[probe]=piece(-2,1,4,3);
                    if(sample=="across")patches[probe]=piece(k<=0?-6:22,1,4,3);
                    if(sample=="pixel"&&k>0){
                        double gap=side*(Math.Round(free.X)-free.X)*.5;
                        if(gap<=0)throw new Exception("Piksel sınaması için dışa yuvarlama gerekiyor");
                        patches[probe]=piece(-3-gap,1,3,3);
                    }
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    parts[0]=Shift(patches[trunk[0]],(Vector)home);
                    foreach(int p in cranial){
                        var r=patches[p];
                        parts[BodyProjection.Head].Union(Shift(r,(Vector)home));
                        var edge=new Rect(r.Left+r.Top,r.Top-r.Right,r.Width+r.Height,r.Width+r.Height);
                        if(diamond&&p==probe)edge.Inflate(-7,-7);
                        if(sample=="lostEdge"&&p==probe&&k>0)edge=Rect.Empty;
                        patches[p+ContactSweep.Diagonal]=edge;
                    }
                    parts[BodyProjection.Feet]=Shift(piece(-25,32,12,8),(Vector)home);
                    var whole=Rect.Union(Rect.Union(parts[0],parts[BodyProjection.Head]),parts[BodyProjection.Feet]);
                    room.Layout(whole,home,parts);
                    if(k>0&&sample=="missing")patches[probe]=Rect.Empty;
                    if(k>0&&sample=="stale")patches[probe].Offset(side*25,0);
                    room.LayoutTrunk(patches,new Point(),1);
                    var shift=room.Position(b,whole);
                    if((sample=="notch"||sample=="hit")&&k<=8)
                        trace.Observe(home+shift,home+free,contact+seconds,room.Touchdown);
                    return shift;
                };
                frame(-1);
                room.Peer=new NeighbourHabitat{Session="edge",Body=outline.Bounds,Outline=outline};
                if((frame(0)-free).Length>1e-6||room.Blocked||!room.Touchdown)
                    throw new Exception("İlk yük "+side+" / "+hz+" / "+probe+" / "+sample);
                if((sample=="notch"||sample=="corner")&&
                    (!room.LandingClearance(free+new Vector(side,0),true)||room.LandingClearance(free,false)))
                    throw new Exception("Konma düzeltmesinde baş ölçüsü kayboldu");
                if(sample=="notch"&&((frame(0)-free).Length>1e-6||room.Blocked||!room.Touchdown))
                    throw new Exception("Aynı karenin tekrarı teması değiştirdi");
                if(sample=="fixed")room.Peer.Fixtures=outline.Strips;
                if(sample=="coarse")room.Peer.Outline=null;
                bool clear=sample=="notch"||sample=="corner";
                int last=clear?(int)Math.Ceiling((1-FlightPath.Contact)*b.Duration*hz):1;
                for(int k=1;k<=last;k++){
                    var actual=frame(k);
                    if(room.Touchdown!=clear||room.Blocked==clear||clear&&(actual-free).Length>1e-6||
                        b.Seed!=seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention||b.Action!=Act.Ucuyor)
                        throw new Exception("Son yük "+side+" / "+hz+" / "+probe+" / "+sample+" / "+k+" / "+(actual-free)+" / "+room.Blocked);
                }
                if(sample=="notch"){
                    trace.Finish(memory,contact+8.1/hz,1);
                    if(memory.Valid()&&memory.Touchdown!=null&&Near(memory.Touchdown.Moments.Mass,1))learned++;
                }
                if(sample=="hit"){
                    trace.Finish(memory,contact+1.1/hz,1);
                    if(memory.Touchdown==null)rejected++;
                }
                if(clear)open++;
                else if(sample=="hit"||sample=="across"||sample=="pixel")stops++;
                else guards++;
            }
            Check(open==12,"Konma boyunca gaga boşluğu ve eğik kenarlar ayak temasını kesmiyor "+side);
            Check(stops==27,"İlk yükten sonra baş temasları, piksel çakışmaları ve ara geçişler hâlâ durduruluyor "+side);
            Check(guards==36,"Konmada kesinti, eski veya eksik ölçü ve sabit yüzey korumayı geri getiriyor "+side);
            Check(learned==3&&rejected==9,"Konma belleğinde kesintisiz temas bir kez sayılıyor, kesilen temas sayılmıyor "+side);
        }
    }
}
