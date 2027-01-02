using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void CornerSlideChecks(){
            int geometry=0;
            foreach(double scale in new[]{.5,1.0,1.75})
            foreach(int sign in new[]{-1,1})
            foreach(double origin in new[]{-1920.5,0,320.75}){
                Func<double,double,double,double,Rect> box=(x,y,w,h)=>new Rect(
                    new Point(origin+sign*x*scale,y*scale),new Point(origin+sign*(x+w)*scale,(y+h)*scale));
                var wall=box(-10,0,10,10);
                var a=box(-3,-.6,.4,.4);var b=box(.75,4,.55,.3);
                if(!NeighbourHabitat.Blocks(a,b,wall)||!RoomTravel.ClearCornerLegs(a,b,wall,true)||
                    RoomTravel.ClearCornerLegs(a,b,wall,false)||RoomTravel.ClearCornerLegs(b,a,wall,true)||
                    RoomTravel.ClearCornerLegs(a,Rect.Empty,wall,true))
                    throw new Exception("Unmatched, inward or non-feather corner slide");
                // Each needle misses the chord and both end poses. One
                // crosses only the first leg and the other only the last.
                foreach(var needle in new[]{box(-1.3,-.5,.01,.1),box(.8,2,.02,.1)}){
                    if(NeighbourHabitat.Blocks(a,b,needle)||RoomTravel.ClearCornerLegs(a,b,needle,true))
                        throw new Exception("Missed an intermediate obstacle");
                }
                if(RoomTravel.ClearCornerLegs(Rect.Offset(a,new Vector(0,.3*scale)),b,wall,true)||
                    RoomTravel.ClearCornerLegs(a,Rect.Offset(b,new Vector(-sign*.8*scale,0)),wall,true))
                    throw new Exception("Unsafe translated corner");
                // Both flanks, fractional origins, a gap in the fan and
                // a strip farther in than the one that touched first.
                var deep=box(-3.25,.25,1.5,.75);
                var near=box(-.75,1,.5,.5);
                double lateral=sign*9;
                var fan=new[]{near,Rect.Empty,deep};
                var column=RoomTravel.TailColumn(fan,wall,0,lateral);
                if(column!=Math.Round(column)||sign*column<=0||sign*column>=9||
                    column!=RoomTravel.TailColumn(new[]{deep,near},wall,0,lateral)||
                    RoomTravel.TailColumn(new[]{near},wall,0,lateral)==column||
                    RoomTravel.TailColumn(fan,wall,0,sign*.5)!=sign*.5||
                    RoomTravel.TailColumn(fan,wall,sign*8,lateral)!=lateral||
                    RoomTravel.TailColumn(new[]{Rect.Empty},wall,0,lateral)!=lateral)
                    throw new Exception("Slide crossed the free pose or left the old bound");
                Func<double,bool> clear=x=>sign>0?deep.Left+x>=wall.Right:deep.Left+x+deep.Width<=wall.Left;
                if(!clear(column)||clear(column-sign))throw new Exception("Not the nearest clear whole column");
                geometry++;
            }
            Check(geometry==18,"18 köşede yalnız dışa kayan teleğin iki parçası da açık olduğunda geçiş korunuyor");
            RotatingTipChecks();

            int cases=0,accepted=0,narrow=0,descending=0;
            foreach(double x in new[]{-9.5,-1.7,.0,2.4,8.5})
            foreach(double y in new[]{-12.5,-.4,0,3.8,11.5})
            foreach(double rx in new[]{-.5,-.17,0,.13,.5})
            foreach(double ry in new[]{-.5,-.17,0,.13,.5})
            foreach(double rise in new[]{-.5,0,.01,.75,3,10})
            foreach(double descent in new[]{-1.0,0,.125,1.5,12})
            foreach(double column in new[]{1.75,1.0,2.0,-.25}){
                var step=new Vector(x,y);var rounding=new Vector(rx,ry);
                var free=new Vector(0,descent-y);var stop=new Vector(1.75,-rise-y);
                var candidate=RoomTravel.CornerBudget(step,rounding,free,stop,column);
                cases++;
                if(candidate==stop)continue;
                if(descent<=0||candidate.X!=column||column<free.X||column>stop.X||candidate.Y<=stop.Y||
                    candidate.Y>free.Y||candidate.Y+y<0)throw new Exception("Changed an unrelated displacement");
                if(rise<=0){
                    if(column>=stop.X||x<=0||Math.Abs(x-rx+Math.Round(candidate.X))>=Math.Abs(x-rx+Math.Round(stop.X))||
                        y-ry+Math.Round(candidate.Y)<0)throw new Exception("Descending shortcut did not reduce lateral travel");
                    descending++;
                }
                if(column!=stop.X)narrow++;
                foreach(bool drawn in new[]{false,true}){
                    var start=drawn?rounding-step:-step;
                    var held=drawn?new Vector(Math.Round(stop.X),Math.Round(stop.Y)):stop;
                    var end=drawn?new Vector(Math.Round(candidate.X),Math.Round(candidate.Y)):candidate;
                    var mid=new Vector(end.X,start.Y);
                    if((mid-start).Length+(end-mid).Length>(held-start).Length+1e-8)
                        throw new Exception("Corner added travel");
                }
                accepted++;
            }
            Console.WriteLine("    Corner budgets {0} · accepted {1} · narrower {2}",cases,accepted,narrow);
            Check(cases==75000&&descending>0&&narrow>descending&&accepted>narrow&&accepted<cases,
                "75.000 karşılaştırmada yana kayma kısalsa da sürekli ve yuvarlanmış yol eski temas adımını aşmıyor");
        }

        static void RotatingTipChecks(){
            int cases=0,accepted=0;
            foreach(int side in new[]{-1,1})
            foreach(double origin in new[]{-1920.5,0,320.75}){
                Func<double,double,Rect> strip=(x,y)=>new Rect(new Point(origin+side*x,y),
                    new Point(origin+side*(x+3),y+1));
                var wall=new Rect(new Point(origin-20*side,0),new Point(origin,20));
                var from=strip(-1,-2);var to=strip(-2,3);
                double reach=RoomTravel.ExposedCorner(from,to,wall);
                if(reach!=3*side||RoomTravel.ExposedCorner(strip(-4,-2),to,wall)!=0||
                    RoomTravel.ExposedCorner(from,strip(-4,3),wall)!=0||
                    RoomTravel.ExposedCorner(from,strip(-10,3),wall)!=0||
                    RoomTravel.ExposedCorner(from,strip(-.25,3),wall)!=0||
                    RoomTravel.ExposedCorner(strip(-1,0),to,wall)!=0||
                    RoomTravel.ExposedCorner(from,Rect.Empty,wall)!=0)
                    throw new Exception("Unexposed corner");
                foreach(double x in new[]{-1,0,.25,1.5})
                foreach(double rise in new[]{-1,0,1.5,5,8})
                foreach(double dx in new[]{-.5,0,.5})
                foreach(double dy in new[]{-.5,0,.5})
                foreach(double distance in new[]{-1,0,1.5,2,3,4}){
                    var step=new Vector(side*x,6);
                    var rounding=new Vector(dx,dy);
                    var stop=new Vector(0,-6-rise);
                    var candidate=RoomTravel.CornerBudget(step,rounding,new Vector(),stop,distance*side,reach);
                    cases++;
                    if(candidate==stop)continue;
                    if(x<=0||rise<=0||distance<2||distance>3||candidate.X!=distance*side||
                        candidate.Length>=stop.Length||candidate.Y>0||
                        !RoomTravel.ClearCornerLegs(from,Rect.Offset(to,new Vector(candidate.X,0)),wall,true))
                        throw new Exception("Reversed trunk or left the near edge");
                    foreach(bool drawn in new[]{false,true}){
                        var start=drawn?rounding-step:-step;
                        var end=drawn?new Vector(candidate.X,Math.Round(candidate.Y)):candidate;
                        var held=drawn?new Vector(0,Math.Round(stop.Y)):stop;
                        double travel=side*(end.X-start.X)+end.Y-start.Y;
                        if((end.X-start.X)*side<=0||end.Y<start.Y||travel>(held-start).Length+1e-8)
                            throw new Exception("Escaped travel bound");
                    }
                    accepted++;
                }
            }
            Check(cases==6480&&accepted>0&&accepted<cases,
                "6.480 köşe örneğinde içe dönen telek gövdeyi ters yöne süremiyor, adım boyu iki izdüşümde de korunuyor");
        }

        static void FlightBendChecks(){
            var trace=new FlightBend();
            int cases=0,unseen=0;
            // Independent changes of approach speed and support speed
            // after the middle report. Superimpose a single-frame pose,
            // carried load and placement correction in separate amounts.
            foreach(double epoch in new[]{0.0,1234567.0})
            foreach(double first in new[]{.01,.025,.04})
            foreach(double second in new[]{.01,.025,.04})
            foreach(int dv in new[]{-140,0,140})
            foreach(int support in new[]{-45,0,45})
            foreach(int carry in new[]{-2,0,2})
            foreach(int placement in new[]{-4,0,4})
            foreach(int pose in new[]{-6,0,6}){
                trace.Begin(epoch);
                double baseline=epoch==0?100:-2160;
                var screen=new double[3];
                for(int i=0;i<3;i++){
                    double t=i==0?-first:i==1?0:second;
                    double at=epoch+first+t;
                    double path=baseline-41.3+80*t+dv*Math.Max(0,t);
                    double goal=baseline+14*t+support*Math.Max(0,t);
                    double foot=baseline+.2*i;
                    int mid=i==1?1:0;
                    double offset=path-foot+mid*(carry+placement);
                    double centre=foot-65+mid*pose;
                    screen[i]=centre+Math.Round(offset);
                    var sample=new FlightBend.Sample(at,path,carry*mid,foot,offset,centre,goal,
                        mid==1&&placement!=0,false);
                    trace.Observe(sample);trace.Observe(sample);
                }
                var report=trace.Read();var p=report.Largest;
                double change=-first*second/(first+second);
                double measured=(screen[1]-screen[0])*second/(first+second)-
                    (screen[2]-screen[1])*first/(first+second);
                if(report.Triples!=1||Math.Abs(p.Screen-measured)>1e-6||Math.Abs(p.Path-dv*change)>1e-6||
                    Math.Abs(p.Goal.Value-support*change)>1e-6||!NearToe(p.Carry,carry)||!NearToe(p.Pose,pose)||
                    !NearToe(p.Solve,placement)||p.Blocked!=(placement!=0)||Math.Abs(p.Pixel)>1+1e-10||
                    !NearToe(report.LargestPlacement,Math.Abs(carry+placement))||
                    !NearToe(p.Path+p.Carry+p.Solve+p.Pose+p.Pixel,p.Screen))
                    throw new Exception("Incorrect projection or time weighting");
                if(Math.Abs(p.Screen)<1e-6&&report.LargestPlacement>1)unseen++;
                cases++;
            }
            Console.WriteLine("    Isolated bends {0} · hidden corrections {1}",cases,unseen);
            Check(cases==4374&&unseen>0,
                "Farklı kare aralıklarında rota, temas, yerleşim, duruş ve piksel payları gövdenin dikey sapmasını veriyor");

            Func<double,double,FlightBend.Sample> sampleAt=(t,y)=>
                new FlightBend.Sample(t,y,0,0,y,0,0,false,false);
            trace.Begin(0);
            trace.Observe(sampleAt(0,0));trace.Observe(sampleAt(.025,0));
            trace.Observe(sampleAt(.050,16));
            if(trace.Read().Largest.Screen!=-8)throw new Exception("Pending triple");
            trace.Observe(sampleAt(.050,0));
            trace.Observe(new FlightBend.Sample(.075,0,-1,0,5,0,200,true,true));
            var changed=trace.Read();
            if(changed.Triples!=2||Math.Abs(changed.Largest.Screen+2.5)>1e-8||changed.Largest.Goal.HasValue||
                !changed.Largest.Blocked||!changed.Largest.Recovery||!NearToe(changed.LargestPlacement,2.5))
                throw new Exception("Correction counted twice or two goals combined");
            trace.Finish();trace.Finish();
            if(trace.Read().Triples!=2)throw new Exception("Repeated close");
            foreach(double gap in new[]{.0000001,.180001,.18}){
                trace.Begin(0);
                trace.Observe(sampleAt(0,.5));trace.Observe(sampleAt(.02,1.5));
                trace.Observe(sampleAt(.02+gap,2.5));
                if(trace.Read().Triples!=(gap==.18?1:0))throw new Exception("Interval boundary");
            }
            trace.Begin(0);
            trace.Observe(sampleAt(0,.5));trace.Observe(sampleAt(.025,1.5));
            trace.Observe(sampleAt(.050,2.5));
            var rounding=trace.Read().Largest;
            if(!NearToe(rounding.Screen,1)||!NearToe(rounding.Pixel,1)||rounding.Path!=0)
                throw new Exception("Offset rounding bound");
            trace.Observe(sampleAt(.075,double.NaN));trace.Observe(sampleAt(.100,2.5));
            trace.Observe(sampleAt(.125,3.5));
            if(trace.Read().Triples!=1)throw new Exception("Bridged missing measurement");
            trace.Begin(0);
            for(int i=0;i<3;i++){
                double free=-.35+.60*i;
                trace.Observe(new FlightBend.Sample(i*.025,free,0,0,free,.2-.4*i,0,false,false));
            }
            if(!NearToe(trace.Read().LargestTurn,.4)||trace.Read().LargestUnroundedTurn!=0)
                throw new Exception("Rounding created a turn");
            trace.Begin(0);
            trace.Observe(sampleAt(0,0));
            trace.Observe(new FlightBend.Sample(.025,0,-1,0,-12,0,0,true,false));
            trace.Observe(new FlightBend.Sample(.025,0,-12,0,-12,0,0,true,false));
            trace.Observe(sampleAt(.050,0));
            var contact=trace.Read().Largest;
            if(contact.Turn!=12||contact.BeforeRounding!=12||contact.Carry!=-1||contact.Solve!=-11)
                throw new Exception("Repaint shifted this correction into the past");
            trace.Begin(1);
            Check(trace.Read().Triples==0&&CareReading.FlightBendLine(trace.Read(),true)=="",
                "Aynı andaki düzeltme önceki sonucu değiştiriyor, kesintiler ve farklı iniş hedefleri birbirine bağlanmıyor");
        }

        // Reconstruct from the actual projected trunk box and the overlay's
        // integer translation. This reference never reads the route or solver.
        sealed class BendAudit {
            readonly List<Point> samples=new List<Point>();
            readonly List<double> horizontal=new List<double>();
            readonly List<double> smooth=new List<double>();
            internal void Add(double now,Rect trunk,Vector shift){
                horizontal.Add((trunk.Left+trunk.Right)/2+Math.Round(shift.X));
                samples.Add(new Point(now,(trunk.Top+trunk.Bottom)/2+Math.Round(shift.Y)));
                smooth.Add((trunk.Top+trunk.Bottom)/2+shift.Y);
            }
            static double Outside(double a,double b,double c){
                return Math.Max(0,Math.Max(b-Math.Max(a,c),Math.Min(a,c)-b));
            }
            double Fraction(int i,int hop){
                return (samples[i].X-samples[i-hop].X)/(samples[i+hop].X-samples[i-hop].X);
            }
            internal void CheckCrossing(int hz){
                // Watch both axes around the other head. Replacing
                // vertical bounce with a sideways jump is still a failure.
                double turnX=0,turnY=0,bend=0;int observed=0;
                for(int i=1;i<samples.Count-1;i++){
                    double t=samples[i].X-samples[0].X;
                    if(t<1.90-1e-8||t>2.42+1e-8)continue;
                    observed++;
                    double q=Fraction(i,1);
                    double dx=horizontal[i]-((1-q)*horizontal[i-1]+q*horizontal[i+1]);
                    double dy=samples[i].Y-((1-q)*samples[i-1].Y+q*samples[i+1].Y);
                    bend=Math.Max(bend,Math.Sqrt(dx*dx+dy*dy));
                    turnX=Math.Max(turnX,Outside(horizontal[i-1],horizontal[i],horizontal[i+1]));
                    turnY=Math.Max(turnY,Outside(samples[i-1].Y,samples[i].Y,samples[i+1].Y));
                }
                Console.WriteLine("    Corner {0} Hz · reversal x {1:F6} y {2:F6} · combined bend {3:F6}",
                    hz,turnX,turnY,bend);
                // Regression limits for this projected scale and fixture.
                if(observed==0||turnY>.05||turnX>2.5||bend>8||
                   hz==30&&(turnX>1||bend>6)||
                   (hz==24||hz==25)&&(turnX>1||bend>4.5))
                    throw new Exception("Tail corner reversed the projected trunk "+hz);
            }
            internal void Verify(Bird b,int hz,string shape){
                var report=b.Room.ProjectedBend;var p=report.Largest;
                double maximum=0,turn=0,raw=0;
                bool found=false;
                for(int i=1;i<samples.Count-1;i++){
                    var a=samples[i-1];var c=samples[i+1];var mid=samples[i];
                    double v=(mid.Y-a.Y)/(mid.X-a.X),w=(c.Y-mid.Y)/(c.X-mid.X);
                    double bend=(v-w)/(1/(mid.X-a.X)+1/(c.X-mid.X));
                    maximum=Math.Max(maximum,Math.Abs(bend));
                    turn=Math.Max(turn,Outside(a.Y,mid.Y,c.Y));
                    raw=Math.Max(raw,Outside(smooth[i-1],smooth[i],smooth[i+1]));
                    if(NearToe(mid.X-samples[0].X,p.SinceStart)&&NearToe(bend,p.Screen)&&
                        NearToe(mid.Y-a.Y,p.In)&&NearToe(c.Y-mid.Y,p.Out))found=true;
                }
                if(!found||report.Triples!=samples.Count-2||!NearToe(maximum,Math.Abs(p.Screen))||
                    !NearToe(turn,report.LargestTurn)||!NearToe(raw,report.LargestUnroundedTurn)||
                    !NearToe(p.Screen,p.Path+p.Carry+p.Solve+p.Pose+p.Pixel)||Math.Abs(p.Pixel)>1+1e-10)
                    throw new Exception("Independent overlay "+shape+" "+hz+" "+report.Triples+" "+samples.Count);
                // Change only the spacing of the observer on the same
                // trajectory. No new contact calculation is made.
                foreach(int rate in new[]{17,30,60})if(hz>rate&&hz%rate==0){
                    double bend=0,retraced=0;int hop=hz/rate;
                    for(int i=hop;i<samples.Count-hop;i+=hop){
                        double a=samples[i-hop].Y,m=samples[i].Y,c=samples[i+hop].Y;
                        double q=Fraction(i,hop);
                        bend=Math.Max(bend,Math.Abs(m-((1-q)*a+q*c)));
                        retraced=Math.Max(retraced,Outside(a,m,c));
                    }
                    Console.WriteLine("    Observed {0} {1} at {2} Hz · bend {3:F6}, turn {4:F6}",
                        shape,hz,rate,bend,retraced);
                }
                Console.WriteLine("    Turn {0} {1} {2:F6} {3:F6} at peak {4:F6} {5:F6}",
                    shape,hz,turn,raw,p.Turn,p.BeforeRounding);
                var stamp=new DateTime(2026,1,1);
                Func<bool,string> read=fresh=>CareReading.Read(b,stamp,new CareSignals(),fresh,false,stamp,0,false,false,stamp,0).FootDetail;
                string detail=read(true);
                if(!detail.Contains("dikey sapması")||detail!=read(true)||read(false).Contains("dikey sapması")||
                    b.Room.ProjectedBend.Triples!=report.Triples)throw new Exception("Read-only bend summary");
                Console.WriteLine("    Bend {0} {1} {2} {3:F6} {4:F6} {5:F6} {6:F6} {7:F6} {8:F6} {9:F6} {10:F6} {11:F6} {12:F6} {13}",
                    shape,hz,report.Triples,p.SinceStart,p.Screen,p.In,p.Out,p.Path,p.Carry,p.Solve,
                    p.Pose,p.Pixel,report.LargestPlacement,p.Blocked);
            }
        }
    }
}
