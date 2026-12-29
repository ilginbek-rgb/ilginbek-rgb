using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    // Test assembly only. Vary precision in the stream used to estimate
    // speed. The endpoint and position seen by the geometry stay exact.
    internal sealed partial class RoomTravel
    {
        internal static double EstimateEntrySpeed(double x,double prev,double older,bool quadratic){
            return quadratic?(3*x-4*prev+older)/.050:(x-prev)/.025;
        }
        static double SampleX(int tick,bool quantize,double offset=0){
            double x=IncomingX(tick/40.0,65);
            return quantize?Math.Round(x+offset)-offset:x;
        }
        internal double[] EstimateSlice(int axis,int tick,bool quantize,bool quadratic,double offset=0){
            double t=tick/40.0;
            var span=ToSupport(axis,t);
            span.X+=SweepSpeed*t-SampleX(tick,false);
            double actual=SweepSpeed+65*Math.Cos(Frequency*t);
            double measured=EstimateEntrySpeed(SampleX(tick,quantize,offset),SampleX(tick-1,quantize,offset),
                SampleX(tick-2,quantize,offset),quadratic);
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var row=CompareEntry(40,axis,t,(Point)span,measured*projection,actual*projection);
            return new[]{(double)axis,t,quantize?1.0:0,quadratic?1.0:0,
                measured,actual,row[5],row[6],row[7],row[8],row[9]};
        }
    }

    public static partial class Checks
    {
        static double[][] SpeedEstimateRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            for(int tick=2;tick<=96;tick++)
            foreach(bool rounded in new[]{false,true})
            foreach(bool quadratic in new[]{false,true})
                rows.Add(new RoomTravel().EstimateSlice(axis,tick,rounded,quadratic));
            return rows.ToArray();
        }
        // Move only the rounding grid. Use the same offset for all three
        // samples and keep the unrounded geometry and velocity unchanged.
        static double[][] SpeedPhaseRows(){
            var rows=new List<double[]>();
            for(int i=0;i<16;i++){
                double offset=(i+.5)/16;
                foreach(bool quadratic in new[]{false,true}){
                    double peak=0,sum=0,square=0;
                    for(int t=2;t<=96;t++){
                        var r=new RoomTravel().EstimateSlice(1,t,true,quadratic,offset);
                        double error=r[4]-r[5];
                        square+=error*error;
                        peak=Math.Max(peak,r[9]);sum+=r[10];
                    }
                    rows.Add(new[]{offset,quadratic?1.0:0,Math.Sqrt(square/95),peak,sum/95});
                }
            }
            return rows.ToArray();
        }
        static void SpeedEstimateChecks(){
            // x(t) = 400 t + 200 t^2, sampled at 0, 25 and 50 ms.
            Check(RoomTravel.EstimateEntrySpeed(20.5,10.125,0,true)==420&&
                RoomTravel.EstimateEntrySpeed(20.5,10.125,0,false)==415&&
                RoomTravel.EstimateEntrySpeed(120,110,100,true)==400,
                "Sabit ivmede üç konum anlık hızı, iki konum son 25 ms ortalamasını veriyor");
            var phase=SpeedPhaseRows();
            bool ordered=phase.Length==32;
            for(int i=0;i<phase.Length;i+=2){
                var a=phase[i];var b=phase[i+1];
                ordered&=a[0]==b[0]&&a[2]<b[2]&&a[4]<b[4]&&a[3]>=a[4]&&b[3]>=b[4];
            }
            Check(ordered,"Yatay dalda 16 farklı piksel kaymasında iki örnekli hızın ortalama izdüşüm hatası daha düşük");
            var rows=SpeedEstimateRows();
            var max=new double[3,2,2];
            bool valid=true;
            foreach(var r in rows){
                int axis=(int)r[0],precision=(int)r[2],method=(int)r[3];
                valid&=r[1]>=.05&&r[1]<=2.4&&r[6]>0&&r[6]<2.8&&r[7]>0&&r[7]<2.8&&
                    r[10]>=0&&r[10]<=r[9]+1e-12;
                max[axis,precision,method]=Math.Max(max[axis,precision,method],r[9]);
            }
            Check(rows.Length==1140&&valid,"Üç ayrı dal geometrisinde hız dışında aynı koşullar korunuyor");
            bool ordering=true;
            for(int axis=0;axis<3;axis++)
                ordering&=max[axis,0,1]<max[axis,0,0]&&max[axis,1,1]>max[axis,1,0];
            Check(ordering,"Bu izde konumlar piksele yuvarlanınca iki hız tahmininin en büyük hata sıralaması tersine dönüyor");
        }
    }
}
