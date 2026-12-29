using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Prescribed incoming track. Its derivative and its displacement
        // are consistent, including at the first 25 ms observation.
        const double Frequency=2*Math.PI/.8;
        static double IncomingX(double t,double amplitude){
            return SweepSpeed*t+amplitude*Math.Sin(Frequency*t)/Frequency;
        }
        // Until issue time both tracks have exactly the same position and
        // speed. Only after issue does the speed change, over a 100 ms ramp.
        internal double[] AfterForecast(int axis,int startTick,int waitTicks,int change){
            double start=startTick/40.0,elapsed=waitTicks/40.0,t=start+elapsed;
            const double ramp=.1;
            double active=Math.Min(elapsed,ramp);
            double dv=change*active/ramp;
            double extra=dv*(elapsed-active/2);
            var span=ToSupport(axis,t);span.X-=extra;
            // Keep the new path shared. Reproject both speeds at the new
            // endpoint so target motion cannot masquerade as a speed error.
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var r=CompareEntry(40,axis,t,(Point)span,SweepSpeed*projection,(SweepSpeed+dv)*projection);
            return new[]{(double)axis,start,elapsed,change,SweepSpeed+dv,extra,span.X,span.Y,r[5],r[6],r[8],r[9]};
        }
        internal double[] SpeedSlice(int hz,int axis,int tick,int estimator,double amplitude){
            double t=tick/(double)hz,x=IncomingX(t,amplitude);
            var span=ToSupport(axis,t);
            span.X+=SweepSpeed*t-x;
            double current=SweepSpeed+amplitude*Math.Cos(Frequency*t);
            double measured=estimator==0?SweepSpeed+amplitude*Math.Cos(Frequency*(t-1.0/hz)):
                (x-IncomingX(t-.025,amplitude))/.025;
            // Keep the new tangent, remaining time and endpoint fixed.
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var r=CompareEntry(hz,axis,t,(Point)span,measured*projection,current*projection);
            return new[]{r[0],r[1],r[2],(double)estimator,measured,current,r[5],r[6],r[7],r[8],r[9]};
        }
    }

    public static partial class Checks
    {
        static double[][] VariableSpeedRows(){
            var rows=new List<double[]>();
            foreach(int hz in new[]{10,20,40})
            for(int axis=0;axis<3;axis++)
            for(int tick=1;tick<=hz*12/5;tick++)
            for(int estimator=0;estimator<2;estimator++)
                rows.Add(new RoomTravel().SpeedSlice(hz,axis,tick,estimator,65));
            return rows.ToArray();
        }
        static double[][] PostForecastRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            foreach(int start in new[]{24,32,40,48})
            foreach(int change in new[]{-65,0,65})
            foreach(int ticks in new[]{0,1,2,3,4,6,8})
                rows.Add(new RoomTravel().AfterForecast(axis,start,ticks,change));
            return rows.ToArray();
        }
        static void PostForecastChecks(){
            var rows=PostForecastRows();
            int same=0,changed=0;
            bool valid=true;
            foreach(var r in rows){
                double dt=r[2],speed=r[4],delta=r[5],end=r[6],vertical=r[7];
                double expected=dt<=.1?r[3]*dt*dt*5:r[3]*(dt-.05);
                valid&=Near(delta,expected)&&Near(speed,385+r[3]*Math.Min(dt*10,1))&&
                    r[8]>0&&r[8]<2.8&&r[9]>0&&r[9]<2.8&&r[11]>=0&&r[11]<=r[10]+1e-12;
                double t=r[1]+dt;
                double offset=8*Math.Sin(t*Math.PI*2/.8);
                valid&=Near(end+delta+385*t,1232+(r[0]==1?offset:0))&&Near(vertical,r[0]==2?offset:0);
                if(dt==0||r[3]==0){
                    if(Near(r[8],r[9])&&Near(r[10],0))same++;
                }else if(r[10]>0&&r[11]>0&&Math.Sign(r[9]-r[8])==Math.Sign(r[3]))changed++;
            }
            Check(rows.Length==252&&valid,"Tahminden sonra hızın değişmesi yeni konuma ve aynı dal geometrisine yansıyor");
            Check(same==108&&changed==144,"Başlangıç ve sabit hız kontrolleri örtüşüyor, 144 gecikmede yalnız hız farkı ölçülüyor");
        }
        static void VariableSpeedChecks(){
            PostForecastChecks();
            var rows=VariableSpeedRows();
            var high=new double[3,3,2];
            bool physical=true,controls=true,identical=true;
            foreach(var r in rows){
                int axis=(int)r[1],method=(int)r[3],rate=r[0]==10?0:r[0]==20?1:2;
                high[rate,axis,method]=Math.Max(high[rate,axis,method],r[9]);
                physical&=r[4]>=320-1e-8&&r[4]<=450+1e-8&&r[5]>=320&&r[5]<=450&&
                    r[6]>0&&r[6]<2.8&&r[7]>0&&r[7]<2.8&&r[10]>=0&&r[10]<=r[9]+1e-12;
            }
            for(int axis=0;axis<3;axis++){
                for(int method=0;method<2;method++){
                    var r=new RoomTravel().SpeedSlice(20,axis,13,method,0);
                    controls&=Math.Abs(r[6]-r[7])<1e-11&&r[9]<1e-8;
                }
                // Compare evaluation at the exact same instant, t = 0.6 s.
                double? first=null;
                foreach(int hz in new[]{10,20,40}){
                    var r=new RoomTravel().SpeedSlice(hz,axis,3*hz/5,1,65);
                    identical&=!first.HasValue||Math.Abs(r[9]-first.Value)<1e-9;
                    first=r[9];
                }
                physical&=high[0,axis,0]>high[1,axis,0]&&high[1,axis,0]>high[2,axis,0]&&
                    high[2,axis,0]>0&&high[2,axis,1]>0;
            }
            Check(controls,"Sabit giriş hızında üç dal geometrisi ve iki hız ölçümü aynı sonucu veriyor");
            Check(identical,"25 ms hız ortalaması aynı anda üç örnekleme hızında aynı farkı veriyor");
            Check(rows.Length==1008&&physical,"Değişken hızda giriş katsayıları sınır içinde ve eski hızın etkisi ayrı ölçülüyor");
        }
    }
}
