using System;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void RelativeApproachChecks(){
            ApproachResidualChecks();
            FlightBendChecks();
            // Same change of gap in all five pairs. One point moves away
            // and another stays still. Mirror, rotate, rescale and translate
            // both points. No flight plan or bird is needed for this part.
            int total=0,stationary=0,receding=0,rounded=0;
            foreach(double scale in new[]{.5,1.0,2.0})
            foreach(double time in new[]{0.0,1234567.0})
            foreach(Vector axis in new[]{new Vector(1,0),new Vector(-1,0),new Vector(.6,.8),new Vector(-.8,.6)})
            foreach(double shift in new[]{-1.5,-1.25,-.5,.5,1.5}){
                Point from=new Point(11520,-2160),goal=from+axis*(100*scale);
                // The acceptance limit is physical pixels. Preserve the
                // movement near the boundary across the three spans.
                Point moved=goal+axis*shift;
                if((moved-goal).Length>1.5)rounded++;
                var trace=new FlightTimingTrace.MovingSupport(from,goal,20*scale,time,"section");
                trace.Observe(goal-axis*(5*scale+.75),goal,time+.3,"section");
                var position=moved-axis*(5*scale-.5);
                trace.Observe(position,moved,time+.325,"section");
                trace.Observe(position,moved,time+.325,"section");
                trace.Observe(moved,moved,time+.35,"section");
                FlightTimingTrace.NearChange? sample;
                var fixedTime=trace.TakeNear(moved,time+.35,"section",out sample);
                if(!fixedTime.HasValue||!sample.HasValue)throw new Exception("Missing approach "+axis+" "+shift);
                var r=sample.Value;
                if(r.Residual.HasValue)throw new Exception("Launch used as a prior outside measurement");
                if(Math.Abs(r.From-.3)>1e-9||Math.Abs(r.To-.325)>1e-9||
                    Math.Abs(r.Closing-50)>1e-5||Math.Abs(r.Anchor-40*(1.25+shift))>1e-5||
                    Math.Abs(r.Goal+40*shift)>1e-5||!NearToe(r.Anchor+r.Goal,r.Closing))
                    throw new Exception("Relative projection wrong");
                if(Math.Abs(r.Anchor)<1e-6)stationary++;
                if(r.Anchor< -1e-6)receding++;
                if(trace.TakeNear(moved,time+.35,"section",out sample).HasValue||sample.HasValue)
                    throw new Exception("Repeated observation");
                if(Math.Abs(shift)==1.5){
                    Point over=goal+axis*(shift*1.000001);
                    var invalid=new FlightTimingTrace.MovingSupport(from,goal,20*scale,time,"section");
                    invalid.Observe(goal-axis*(5*scale+.75),goal,time+.3,"section");
                    invalid.Observe(position,over,time+.325,"section");
                    invalid.Observe(moved,moved,time+.35,"section");
                    if(invalid.TakeNear(moved,time+.35,"section",out sample).HasValue||sample.HasValue)
                        throw new Exception("Real excess lost at later sample");
                }
                total++;
            }
            Check(total==120&&stationary==24&&receding==24,
                "Aynı 50 piksel/sn yaklaşmada ayak izdüşümü 24 kez sabit, 24 kez uzaklaşıyor");
            Check(rounded==12,"Uzak ekran başlangıcında yuvarlama yüzünden kaybolan 12 sınır örneği geri geliyor, gerçek aşım reddediliyor");

            var origin=new Point();var start=new Point(100,0);var target=new Point(101,0);
            // A 3-4-5 offset and a turn. Compare with direct differences,
            // not speed along the chord. A later exit discards this bracket.
            foreach(string mode in new[]{"turn","again","gap","expired","conflict","session","large","short","fixed"}){
                var trace=new FlightTimingTrace.MovingSupport(origin,start,20,0,"section");
                var goal=mode=="fixed"?start:target;
                trace.Observe(new Point(94,0),start,.3,"section");
                double at=mode=="short"?.30000001:.325;
                trace.Observe(new Point(98,4),goal,at,"section");
                if(mode=="again")trace.Observe(new Point(95,0),goal,.35,"section");
                if(mode=="conflict")trace.Observe(new Point(98,4),start,at,"section");
                if(mode=="large")trace.Observe(goal,new Point(102,0),.35,"section");
                double end=mode=="gap"?.6:.375;
                trace.Observe(goal,goal,end,"section");
                FlightTimingTrace.NearChange? sample;
                var fixedTime=trace.TakeNear(goal,end+(mode=="expired"?.25:0),
                    mode=="session"?"different":"section",out sample);
                bool coarse=mode=="gap"||mode=="expired"||mode=="short";
                if(mode=="turn"||mode=="again"){
                    if(!sample.HasValue||!fixedTime.HasValue)throw new Exception("No measured crossing");
                    var r=sample.Value;
                    if(mode=="turn"&&(!NearToe(r.Closing,40)||!NearToe(r.Goal,-360.0/11)||
                        !NearToe(r.Anchor,800.0/11)))throw new Exception("Turn or tangent");
                    if(mode=="again"&&(!NearToe(r.From,.35)||!NearToe(r.To,end)||!NearToe(r.Closing,240)))
                        throw new Exception("Old bracket survived exit");
                }else if(sample.HasValue||fixedTime.HasValue!=coarse)throw new Exception("Missing rejection "+mode);
            }
            Check(true,"Dönüşte radyal hız korunuyor, yeniden giriş ölçülüyor, zaman boşluğu ve çelişkili veriler dışarıda kalıyor");
            RelativeRouteChecks();
        }

        static void RelativeRouteChecks(){
            int retained=0,outside=0,crossed=0;
            double least=double.PositiveInfinity,most=0;
            foreach(int tick in new[]{40,60})foreach(int side in new[]{1,-1})
            foreach(bool depth in new[]{false,true})foreach(double speed in new[]{250,400,475})
            foreach(double shift in new[]{0,-.25,.25,1.5,1.51}){
                var bird=Fresh();
                var row=bird.Room.RevisedTiming(bird,side,speed,depth,shift,tick);
                var sample=bird.Room.LastRelativeApproach;
                if(!sample.HasValue){
                    if(shift!=0&&Math.Abs(shift)<=1.5)throw new Exception("Lost complete pair");
                    continue;
                }
                retained++;
                var r=sample.Value;
                var miss=r.Residual.Value;
                if(!NearToe(miss.PriorSeconds,.025)||miss.Goal.Length>1e-9||Math.Abs(miss.Anchor.Y)>1e-9||
                    side*miss.Anchor.X>=0||miss.ExpectedGap>=miss.ObservedGap||miss.ObservedGap>40)
                    throw new Exception("Unexpected deviation on the final approach");
                least=Math.Min(least,miss.Relative.Length);most=Math.Max(most,miss.Relative.Length);
                if(row[17]<r.From||row[17]>r.To)outside++;
                if(speed==475&&!depth&&tick==40&&shift==1.5){
                    if(!NearToe(r.From,1.6)||!NearToe(r.To,1.625)||Math.Abs(r.Closing-243.55616074)>1e-6||
                        row[17]>=1.6||row[6]-r.Closing<19)throw new Exception("Wrong moving interval");
                    var stamp=new DateTime(2026,1,1);
                    Func<bool,string> read=fresh=>CareReading.Read(bird,stamp,new CareSignals(),fresh,false,stamp,0,false,false,stamp,0).FootDetail;
                    string detail=read(true);
                    if(!detail.Contains("Ayak izdüşümünün payı")||detail!=read(true)||!detail.Contains("Önceki 25 ms")||
                        !detail.Contains("±2,00 piksel")||
                        read(false).Contains("Ayak izdüşümünün payı")||read(false).Contains("Önceki 25 ms"))
                        throw new Exception("Relative panel");
                    bird.Room.Reset();
                    if(bird.Room.LastRelativeApproach.HasValue)throw new Exception("Stale relative approach");
                    crossed++;
                }
            }
            Check(retained==72&&outside==2&&crossed==2,
                "72 dal düzeltmesinin ikisinde ilk hedefe yaklaşma anı güncel iniş aralığının dışında kalıyor");
            Check(Math.Abs(least-.47266055)<1e-7&&Math.Abs(most-.63415978)<1e-7,
                "72 yaklaşmada ayak izdüşümü önceki hıza göre 0,473–0,634 piksel geride kalıyor, iniş noktası sabit");
        }
    }
}
