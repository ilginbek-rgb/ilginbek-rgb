using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    // Test assembly only. A prescribed position and velocity at each sample,
    // never feedback from either forecast. Both use the current endpoint.
    internal sealed partial class RoomTravel
    {
        const double SweepSeconds=3.2,SweepSpeed=385;
        static Vector ToSupport(int axis,double time){
            double offset=8*Math.Sin(2*Math.PI*time/.8);
            return new Vector(SweepSpeed*(SweepSeconds-time)+(axis==1?offset:0),axis==2?offset:0);
        }
        static double ProjectedEntry(Vector span,double time){
            return SweepSpeed*(SweepSeconds-time)*span.X/span.LengthSquared;
        }
        internal double[] SupportSlice(int hz,int axis,int tick){
            double t=tick/(double)hz;
            var span=ToSupport(axis,t);
            // The previous rate comes from the same analytic track one tick
            // earlier. No sampling delay is applied to the endpoint itself.
            double oldTime=(tick-1)/(double)hz;
            double prior=ProjectedEntry(ToSupport(axis,oldTime),oldTime);
            double updated=ProjectedEntry(span,t);
            return CompareEntry(hz,axis,t,(Point)span,prior,updated);
        }
        double[] CompareEntry(int hz,int axis,double t,Point end,double prior,double updated){
            const double scale=176;
            ProjectionCase(0,3,1,scale);
            projectedRise=scale;
            localFlight=new FlightPath(new FlightPlan{From=Place.Tunek,To=Place.Suluk,Mass=380},7);
            routeStart=.31+(FlightPath.Contact-.31)*(t/SweepSeconds);
            IntegratePath(end,0);
            var box=new Rect(-scale/2,-scale,scale,scale);
            double peak=0,where=0,total=0;
            for(int i=0;i<=80;i++){
                double u=i/80.0;
                entryRate=prior;
                double before=UnraisedBody(end,box,0,routeStart,u).Top;
                entryRate=updated;
                double delta=Math.Abs(UnraisedBody(end,box,0,routeStart,u).Top-before);
                if(!SensoryTrace.Finite(delta)||((i==0||i==80)&&delta>1e-8))
                    throw new Exception("Invalid control or endpoint");
                if(delta>peak){peak=delta;where=u;}
                total+=delta;
            }
            return new[]{(double)hz,axis,t,end.X,end.Y,prior,updated,where,peak,total/81};
        }
    }

    public static partial class Checks
    {
        static double[][] MovingSupportRows(){
            var rows=new List<double[]>();
            foreach(int hz in new[]{10,20,40})
            for(int axis=0;axis<3;axis++)
            for(int tick=1;tick<=hz*12/5;tick++)
                rows.Add(new RoomTravel().SupportSlice(hz,axis,tick));
            return rows.ToArray();
        }
        static void MovingSupportChecks(){
            var rows=MovingSupportRows();
            double[] peaks=new double[3];
            double[] lateral=new double[3];
            foreach(var r in rows){
                int axis=(int)r[1];
                peaks[axis]=Math.Max(peaks[axis],r[8]);
                if(axis==1){
                    int k=r[0]==10?0:r[0]==20?1:2;
                    lateral[k]=Math.Max(lateral[k],r[8]);
                }
                if(!(r[9]>=0&&r[9]<=r[8]+1e-12))throw new Exception("Invalid profile");
            }
            Check(rows.Length==504&&peaks[0]<1e-8,"Hareketsiz dalda eski ve yeni giriş oranları aynı gövde sınırını veriyor");
            Check(peaks[1]>0&&peaks[2]>0,"İki eksendeki salınımda giriş oranının etkisi ayrı ölçülüyor");
            Check(lateral[0]>lateral[1]&&lateral[1]>lateral[2]&&lateral[2]>0,
                "Bu yatay örnekte örnek aralığı kısaldıkça tek adım gecikmesinin en büyük etkisi küçülüyor");
        }
    }
}
