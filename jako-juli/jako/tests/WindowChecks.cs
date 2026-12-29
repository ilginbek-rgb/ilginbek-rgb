using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Prescribed revised approach. The upper and lower strips have the
        // same horizontal span. The direct flight clears the upper one.
        internal static double[] WindowCase(int axis,int side,int dv,double at,double depth,double air,bool closed=false,bool swap=false,
            List<double[]> outline=null){
            const double time=1.1,width=44;
            double seconds=SweepSeconds-time;
            var span=ToSupport(axis,time);span.X=side*(span.X-.05*dv);
            var arrival=(Point)span;
            var velocity=new Vector(side*(SweepSpeed+dv),0);
            var trial=new RoomTravel();trial.ApproachSetup(arrival,time,side);
            trial.entryRate=trial.ReferenceRate(arrival,velocity,seconds);
            double x=arrival.X*at;
            double baseY=trial.StripEdge(arrival,x,width,PathSegments);
            double topY=trial.StripEdge(arrival,x,width,PathSegments,true);
            var floor=new Rect(x-width/2,baseY-depth,width,BoxSide);
            var cover=new Rect(x-width/2,topY-air-12,width,12);
            // In the negative control the physical slot itself is four
            // pixels narrower than the 176 px silhouette.
            if(closed)floor.Y=cover.Bottom+BoxSide-4;
            trial.plannedSolids=new[]{cover};
            if(!trial.ClearSweep(arrival,trial.routeStart))throw new Exception("Ceiling already blocked");
            trial.Peer=new NeighbourHabitat{Body=Rect.Empty,Fixtures=swap?new[]{cover,floor}:new[]{floor,cover}};
            trial.entryRate=0;trial.ReplanClearance(arrival,velocity,seconds);
            if(outline!=null){
                for(int i=0;i<=PathSegments;i++){
                    double t=i/(double)PathSegments;
                    var box=trial.ForecastBody(arrival,trial.routeStart+(FlightPath.Contact-trial.routeStart)*t);
                    outline.Add(new[]{seconds*t,box.X,box.Y,box.Width,box.Height,cover.X,cover.Y,
                        cover.Width,cover.Height,floor.Y,floor.Height});
                }
            }
            double peak=trial.pathRise.Max();
            double lower=trial.StripEdge(arrival,x,width,PathSegments);
            double upper=trial.StripEdge(arrival,x,width,PathSegments,true);
            // Independent, denser phase grid. Include half a pixel of
            // padding on each side before clipping at the two edges.
            double low=trial.StripEdge(arrival,x,width+1,4*PathSegments)+.5;
            double high=trial.StripEdge(arrival,x,width+1,4*PathSegments,true)-.5;
            if(trial.incoming.HasValue||Math.Abs(trial.entryRate-trial.ReferenceRate(arrival,velocity,seconds))>1e-8||
                (trial.OnPath(arrival,0)-trial.departure).Length>1e-8||(trial.OnPath(arrival,1)-arrival).Length>1e-8)
                throw new Exception("Revision clock or endpoints");
            return new[]{(double)axis,side,dv,at,depth,air,baseY,topY,peak,trial.pathLength.Last(),
                trial.entryRate,trial.ClearSweep(arrival,trial.routeStart)?1.0:0,trial.ClearSweep(arrival,trial.routeStart,.5)?1.0:0,
                floor.Top-lower,upper-cover.Bottom,cover.Top-lower,floor.Top-low,high-cover.Bottom,cover.Top-low};
        }
    }

    public static partial class Checks
    {
        static double[][] WindowProfile(){
            var rows=new List<double[]>();
            RoomTravel.WindowCase(1,1,65,.25,8,48,false,false,rows);
            return rows.ToArray();
        }
        static void WindowChecks(){
            var rows=WindowRows();
            int padded=0,under=0,shortEnough=0;
            double peak=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[11]==1&&r[12]==1)padded++;
                if(r[13]>0&&r[14]>0&&r[16]>0&&r[17]>0)under++;
                if(r[9]<=2.1*540)shortEnough++;
                peak=Math.Max(peak,r[8]);
                // Direction changes after 3 speeds x 3 positions x 2 depths x 6 margins.
                if(i%216>=108){
                    var mirror=rows[i-108];
                    for(int j=6;j<r.Length;j++)if(!Near(r[j],mirror[j]))
                        throw new Exception("Window mirror "+i);
                }
            }
            Check(rows.Length==648&&under==648&&padded==648,
                "Hareketli dal düzeltmesinde 648 geçişte alt ve üst yüzey arasındaki boşluk iki ayrı taramayla doğrulanıyor");
            Check(peak<60&&shortEnough==648,
                "Dar geçişe sığan rota kalan süreye uyuyor, tavanın üzerinden gereksiz bir tırmanış oluşmuyor");
            int swapped=0,closed=0;
            foreach(int axis in new[]{0,1,2})foreach(int side in new[]{-1,1})
            foreach(int speed in new[]{-65,0,65}){
                var pass=RoomTravel.WindowCase(axis,side,speed,.25,8,12);
                var other=RoomTravel.WindowCase(axis,side,speed,.25,8,12,false,true);
                if(pass.SequenceEqual(other))swapped++;
                var blocked=RoomTravel.WindowCase(axis,side,speed,.5,8,12,true);
                if(blocked[15]>0&&blocked[18]>0&&blocked[11]==1&&blocked[12]==1)closed++;
            }
            Check(swapped==18&&closed==18,
                "İki engelin sırası sonucu değiştirmiyor, gövdeden dar olan aralık açık kabul edilmiyor");
            int shifted=0;
            foreach(int side in new[]{-1,1})foreach(bool vertical in new[]{false,true})
            foreach(int step in new[]{-8,8})foreach(double gap in new[]{-1.0,1.0}){
                var b=Fresh();
                if(b.Room.ShiftedGrip(b,side,vertical,step,gap,true))shifted++;
            }
            Check(shifted==16,
                "Tavan altındaki 16 yapay dal kaymasında seçili hedef, ayak uzanımı ve kanat evresi kesintisiz kalıyor");
        }
        static double[][] WindowRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)foreach(int side in new[]{-1,1})
            foreach(int dv in new[]{-65,0,65})foreach(double at in new[]{.25,.5,.75})
            foreach(double depth in new[]{1.0,8})foreach(double air in new[]{12.0,24,36,48,55,80})
                rows.Add(RoomTravel.WindowCase(axis,side,dv,at,depth,air));
            return rows.ToArray();
        }
    }
}
