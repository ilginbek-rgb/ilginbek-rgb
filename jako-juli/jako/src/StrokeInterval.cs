using System;
using System.Windows;

namespace Tunek
{
    // A sample beside a pause may cover both motion and rest. Fit the
    // uninterrupted interior before estimating the moving fraction of
    // either edge. Only relative displacements and time bounds survive
    // between frames, and only for this part of the current contact.
    internal struct StrokeInterval
    {
        Vector chord,first,last;
        double firstSpan,lastSpan,firstAt,lastAt,pixel,speedFloor;
        double lowX,lowY,highX,highY;
        int count;
        bool split,invalid;
        internal bool Inconsistent {get{return invalid;}}

        internal static bool Follows(Vector chord,Vector step,double tolerance){
            // Endpoints may each round by half a pixel per axis. Reject a
            // reversal or a bend outside that uncertainty, even at a pause.
            double limit=tolerance*(Math.Abs(chord.X)+Math.Abs(chord.Y)+
                Math.Abs(step.X)+Math.Abs(step.Y)+2*tolerance);
            return chord.X*step.X>=0&&chord.Y*step.Y>=0&&Math.Abs(Vector.CrossProduct(chord,step))<=limit;
        }

        internal void Add(TouchSense point,double now,double dt,bool newPass){
            if(invalid)return;
            if(!(dt>0)||count>0&&now<=lastAt){invalid=true;return;}
            Vector step=point.Step;
            pixel=Math.Max(pixel,point.Pixel);
            double tolerance=pixel+1e-10;
            if(!Follows(chord,step,tolerance)){invalid=true;return;}
            double x=Math.Max(0,Math.Abs(step.X)-tolerance)/dt;
            double y=Math.Max(0,Math.Abs(step.Y)-tolerance)/dt;
            speedFloor=Math.Max(speedFloor,Math.Sqrt(x*x+y*y));
            if(count==0){
                firstAt=now;first=step;firstSpan=dt;
                highX=highY=double.PositiveInfinity;
            }else if(count>1){
                // The latest step may still be truncated. Constrain the
                // interior only up to the preceding nonzero crossing.
                Vector inner=chord-first;
                double elapsed=lastAt-firstAt;
                lowX=Math.Max(lowX,(Math.Abs(inner.X)-tolerance)/elapsed);
                highX=Math.Min(highX,(Math.Abs(inner.X)+tolerance)/elapsed);
                lowY=Math.Max(lowY,(Math.Abs(inner.Y)-tolerance)/elapsed);
                highY=Math.Min(highY,(Math.Abs(inner.Y)+tolerance)/elapsed);
                if(lowX>highX||lowY>highY){invalid=true;return;}
            }
            if(count>0&&newPass)split=true;
            chord+=step;last=step;lastSpan=dt;lastAt=now;count++;
        }

        internal static bool Paused(Vector chord,double pixel,double span,double still){
            // A final one-pixel step alone can absorb an arbitrarily long
            // dwell. Require a resolved chord (twice the rounding bound)
            // and observed stillness long enough to miss two pixels of it.
            return chord.LengthSquared>8*pixel*pixel&&still>=.5*span&&still*chord.Length>2*pixel*span;
        }

        internal bool Rest(double still){
            return !invalid&&count>=2&&still>0&&Paused(chord,pixel,lastAt-firstAt+firstSpan,still);
        }

        internal double Refine(double prior,double length,bool afterPause,bool beforePause){
            if(invalid||count<2||(!afterPause&&!beforePause))return prior;
            double span=lastAt-firstAt+firstSpan;
            double centerSpan=span-(afterPause?firstSpan:0)-(beforePause?lastSpan:0);
            Vector center=chord;
            if(afterPause)center-=first;
            if(beforePause)center-=last;
            double speed,resolution;
            if(centerSpan>SensoryTrace.TimeTolerance){
                speed=center.Length/centerSpan;
                if(speed+Math.Sqrt(2)*pixel/centerSpan<speedFloor-1e-8)return prior;
                resolution=center.LengthSquared;
            }else{
                // With just two adjacent intervals there is no interior
                // sample. Do not extrapolate beyond the faster measurement.
                speed=Math.Max(first.Length/firstSpan,last.Length/lastSpan);
                resolution=Math.Max(first.LengthSquared,last.LengthSquared);
            }
            if(!(speed>0&&resolution>0))return prior;
            speed=Math.Max(speed,speedFloor);
            double rest=0;
            if(afterPause)rest+=Math.Max(0,firstSpan-first.Length/speed);
            if(beforePause)rest+=Math.Max(0,lastSpan-last.Length/speed);
            if(!(rest>0&&rest<span))return prior;
            double inferred=chord.Length/(span-rest);
            // Reduce the correction if the interior is poorly resolved.
            // If one straight pass already fits, also discount missing
            // travel that could be explained by pixel rounding alone.
            double noise=2*pixel*pixel;
            double share=resolution/(resolution+noise);
            if(!split&&noise>0){
                double missing=rest*speed;
                share*=missing*missing/(missing*missing+noise);
            }
            return prior+share*Math.Max(0,length*Life.Unit(inferred/CursorPass.FullSpeed)-prior);
        }
    }
}
