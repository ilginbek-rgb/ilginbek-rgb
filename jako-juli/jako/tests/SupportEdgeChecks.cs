using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Tunek
{
    // Geometry only. Compare two clocks at one fixed, already chosen
    // support, with equal incoming motion and the same projected solid.
    internal sealed partial class RoomTravel
    {
        const double BoxSide=176;
        void ApproachSetup(Point end,double time,int side){
            ProjectionCase(0,3,side,BoxSide);
            SetAnchor(Place.Tunek,new Point());
            SetAnchor(Place.Suluk,new Point(BoxSide/PixelsPerUnitAt(1),0));
            projectedRise=BoxSide;
            localFlight=new FlightPath(new FlightPlan{From=Place.Tunek,To=Place.Suluk,Mass=380},7);
            routeStart=.31+(FlightPath.Contact-.31)*(time/SweepSeconds);
            footTurn=routeStart;
            foldedAtFeet=new Rect(-BoxSide/2,-BoxSide,BoxSide,BoxSide);
            IntegratePath(end);
        }
        // Bottom or top of the swept silhouette over an X strip.
        // Clip each linear segment at the two side edges in time, not
        // just at the frames whose centres fall within the strip.
        static bool StripHalf(double start,double finish,ref double a,ref double b){
            if(start<0&&finish<0)return false;
            if(start<0)a=Math.Max(a,start/(start-finish));
            if(finish<0)b=Math.Min(b,start/(start-finish));
            return a<=b;
        }
        double StripEdge(Point end,double centre,double width,int count,bool top=false){
            var prior=ForecastBody(end,routeStart);
            double edge=double.NegativeInfinity;
            for(int i=1;i<=count;i++){
                var current=ForecastBody(end,routeStart+(FlightPath.Contact-routeStart)*i/count);
                double a=0,b=1;
                if(StripHalf(prior.Right-centre+width/2,current.Right-centre+width/2,ref a,ref b)&&
                    StripHalf(centre+width/2-prior.Left,centre+width/2-current.Left,ref a,ref b)){
                    double y=top?-prior.Top:prior.Bottom;
                    double dy=(top?-current.Top:current.Bottom)-y;
                    edge=Math.Max(edge,y+dy*(dy<0?a:b));
                }
                prior=current;
            }
            if(!SensoryTrace.Finite(edge))throw new Exception("Missing strip");
            return top?-edge:edge;
        }
        // Reference for the previous ordering. The entry velocity was
        // projected onto the path only after clearance had been planned.
        double ReferenceRate(Point end,Vector velocity,double seconds){
            var first=OnPath(end,Knot(1))-departure;
            if(Blocked||first.Length<=.00001)return 0;
            double dot=(first.X*velocity.X+first.Y*velocity.Y)/first.Length;
            return Math.Max(0,Math.Min(2.8,dot*seconds/Math.Max(1,pathLength.Last())));
        }
        double[] FitStrip(Point end,Rect solid,Vector velocity,double seconds,double prior,bool revised){
            Peer=new NeighbourHabitat{Body=Rect.Empty,Fixtures=new[]{solid}};
            entryRate=prior;
            if(revised){
                ReplanClearance(end,velocity,seconds);
            }else{
                PlanClearance(end);
                entryRate=ReferenceRate(end,velocity,seconds);
            }
            if(Math.Abs(entryRate-ReferenceRate(end,velocity,seconds))>1e-8||
                AirProgress(routeStart)!=0||AirProgress(FlightPath.Contact)!=1||
                (OnPath(end,0)-departure).Length>1e-8||(OnPath(end,1)-end).Length>1e-8)
                throw new Exception("Revised endpoints or speed");
            return new[]{pathRise.Max(),entryRate,ClearSweep(end,routeStart)?1.0:0,pathLength.Last()};
        }
        // Use the ordinary support update with a synthetic frame. No life
        // tick, choices, sensor readings, live window or shared files.
        internal bool ShiftedGrip(Bird b,int side,bool vertical,int step,double gap,bool covered=false){
            var original=new Point(side*1100,0);
            ApproachSetup(original,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.2;
            entryRate=routeStart=0;footTurn=-1;
            outbound=true;perchStation=b.Target;supportSession="test-rail";gripFraction=.5;
            to=original-HomeAnchor(b.Target);lastSupport=original;
            IntegratePath(original);
            var arrival=original+(vertical?new Vector(0,step):new Vector(step,0));
            double phase=LegProgress(b),remaining=b.Duration*(FlightPath.Contact-phase);
            var start=OnPath(original,AirProgress(phase));
            var velocity=(start-OnPath(original,AirProgress(phase-.025/b.Duration)))/.025;
            homeFeet=new Point();displayed=start-homeFeet;
            // Put a fixture one pixel above or below the direct sweep.
            var control=new RoomTravel();
            control.ApproachSetup(arrival,0,side);control.departure=start;
            control.footTurn=control.routeStart=phase;control.IntegratePath(arrival);
            double x=(arrival.X+start.X)*.5;
            control.entryRate=control.ReferenceRate(arrival,velocity,remaining);
            double y=control.StripEdge(arrival,x,44,4*PathSegments);
            var solid=new Rect(x-22,y+gap,44,BoxSide);
            var fixtures=new[]{solid};
            if(covered){
                double top=control.StripEdge(arrival,x,44,4*PathSegments,true);
                fixtures=new[]{solid,new Rect(x-22,top-28,44,12)};
            }
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=fixtures,
                Left=arrival-new Vector(100,0),Right=arrival+new Vector(100,0)};
            var seed=b.Seed;var intent=b.Mind.Intention;
            double turns=StrokeTurns(b,phase);
            double heading,reachBefore;FootApproach(b,phase,out heading,out reachBefore);
            CheckSupport(b);
            double afterHeading,reachAfter;FootApproach(b,phase,out afterHeading,out reachAfter);
            if(!Travelling||!outbound||incoming.HasValue||!ClearSweep(arrival,phase)||
                (FlightGoal(b)-arrival).Length>1e-8||(departure-start).Length>1e-8||
                Math.Abs(routeStart-phase)>1e-9||Math.Abs(LegProgress(b)-phase)>1e-9||
                Math.Abs(StrokeTurns(b,phase)-turns)>1e-8||Math.Abs(heading-afterHeading)>1e-8||
                Math.Abs(reachBefore-reachAfter)>1e-8||b.Seed!=seed||b.Mind.Intention!=intent||
                b.Target!=Place.Suluk||b.Action!=Act.Ucuyor||b.Duration!=5||
                Math.Abs(entryRate-ReferenceRate(arrival,velocity,remaining))>1e-8)
                throw new Exception("Inconsistent support revision "+side+" / "+vertical+" / "+step+" / "+gap);
            if(covered&&(!ClearSweep(arrival,phase,.5)||
                StripEdge(arrival,x,44,4*PathSegments,true)<=fixtures[1].Bottom))return false;
            return (pathRise.Max()>0)==(gap<0);
        }
        internal bool RevisionLimits(){
            var end=new Point(800,0);
            ApproachSetup(end,.8,1);
            ReplanClearance(end,new Vector(2000,0),2);
            if(entryRate!=2.8||incoming.HasValue)return false;
            ReplanClearance(end,new Vector(-400,20),2);
            if(entryRate!=0)return false;
            Blocked=true;ReplanClearance(end,new Vector(300,0),2);
            if(entryRate!=0)return false;
            Blocked=false;
            toDepth=600;
            ReplanClearance(end,new Vector(400,0),2);
            // Depth follows a smoothstep, so the 3D length exceeds the
            // 1000 px chord. Integrate its analytic derivative separately.
            double length=0;
            for(int i=0;i<8192;i++){
                double u=(i+.5)/8192,dz=3600*u*(1-u);
                length+=Math.Sqrt(800*800+dz*dz)/8192;
            }
            if(Math.Abs(entryRate-800/length)>.00001||incoming.HasValue)return false;
            entryRate=.38;PlanClearance(end);
            return entryRate==.38;
        }
        internal static double[] EdgeComparison(int axis,int side,int change,int prior,double fraction,double gap){
            const double time=1.1,width=44;
            double seconds=SweepSeconds-time;
            var span=ToSupport(axis,time);span.X=side*(span.X-.05*change);
            var end=(Point)span;
            var velocity=new Vector(side*(SweepSpeed+change),0);
            var direct=new RoomTravel();direct.ApproachSetup(end,time,side);
            direct.entryRate=Vector.Multiply(span,velocity)*seconds/span.LengthSquared;
            double x=end.X*fraction;
            double edge=direct.StripEdge(end,x,width,PathSegments);
            double dense=direct.StripEdge(end,x,width,4*PathSegments);
            var solid=new Rect(x-width/2,edge+gap,width,BoxSide);
            direct.plannedSolids=new[]{solid};
            if(direct.ClearSweep(end,direct.routeStart)!=(gap>0))
                throw new Exception("Direct reference");
            var earlier=new RoomTravel();earlier.ApproachSetup(end,time,side);
            var later=new RoomTravel();later.ApproachSetup(end,time,side);
            var a=earlier.FitStrip(end,solid,velocity,seconds,prior,false);
            var b=later.FitStrip(end,solid,velocity,seconds,prior,true);
            return new[]{(double)axis,side,change,prior,fraction,gap,edge,dense,
                direct.entryRate,a[0],b[0],a[1],b[1],a[2],b[2],a[3],b[3]};
        }
    }

    public static partial class Checks
    {
        static void SupportEdgeChecks(){
            WindowChecks();
            FollowRailChecks();
            var rows=SupportEdgeRows();
            int clear=0,rise=0,staleRise=0,staleHit=0;
            double max=0,uncertainty=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[14]!=1||r[12]<0||r[12]>2.8||r[16]>2.1*540)
                    throw new Exception("Unsafe revised strip "+i);
                if(r[5]>0){
                    if(r[9]>0)staleRise++;
                    if(r[10]==0&&Near(r[8],r[12]))clear++;
                    max=Math.Max(max,r[9]);
                }else{
                    if(r[13]==0)staleHit++;
                    if(r[10]>0)rise++;
                }
                uncertainty=Math.Max(uncertainty,Math.Abs(r[6]-r[7]));
                if(i%2==1&&(!Near(r[10],rows[i-1][10])||!Near(r[12],rows[i-1][12])||
                    !Near(r[16],rows[i-1][16])))throw new Exception("Old rate leaked through");
            }
            Check(clear==324&&rise==324&&rows.Length==648&&uncertainty<.001,
                "Güncel giriş hızıyla 324 açık kesite yükselti eklenmiyor, diğer 324 geçiş engeli aşıyor");
            Check(staleRise==184&&staleHit==24&&max>55&&max<56,
                "Eski hesap sırasının ürettiği gereksiz yükselme ve açık sanılan çakışma ayrı ölçülüyor");
            Check(new RoomTravel().RevisionLimits(),
                "Giriş hızı sınırı, engellenmiş duruş, derinlik ve olağan uçuşun ayrı saati korunuyor");
            int shifted=0;
            foreach(int side in new[]{-1,1})foreach(bool vertical in new[]{false,true})
            foreach(int step in new[]{-8,8})foreach(double gap in new[]{-1.0,1.0}){
                var b=Fresh();
                if(b.Room.ShiftedGrip(b,side,vertical,step,gap))shifted++;
            }
            Check(shifted==16,"16 yapay dal kaymasında seçili hedef, ayak uzanımı ve kanat evresi kesintisiz kalıyor");
        }
        static double[][] SupportEdgeRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            foreach(int side in new[]{-1,1})
            foreach(int change in new[]{-65,0,65})
            foreach(double fraction in new[]{.25,.5,.75})
            foreach(double gap in new[]{-4.0,-1,-.25,.25,1,4})
            foreach(int prior in new[]{0,1})
                rows.Add(RoomTravel.EdgeComparison(axis,side,change,prior,fraction,gap));
            return rows.ToArray();
        }
    }
}
