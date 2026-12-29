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
        static void VariableSpeedChecks(){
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
