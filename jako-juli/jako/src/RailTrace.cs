using System;
using System.Windows;

namespace Tunek
{
    // Compare paths after a correction. The head shape, neck displacement
    // and screen obstacles stay fixed. No intermediate pose is installed.
    internal struct RailTrace
    {
        [Flags]
        internal enum Region { None=0,Crown=1,Bill=2 }
        internal Region Shorter,Direct,Curved;
        internal double DirectBound,CurvedBound,Limit;

        internal static Region Pass(HeadContour head,Rect box,Vector a,Vector b){
            var start=a+head.Yield;var end=b+head.Yield;
            var mask=Region.None;
            if(head.Beak.Sweeps(box,start,end))mask|=Region.Bill;
            if(head.Crown.Sweeps(box,start,end))mask|=Region.Crown;
            return mask;
        }

        // Walk the same interpolation knots as OnRail. Distribute only
        // the two rounding residuals linearly so both paths begin and end
        // on exactly the same displayed pixels.
        internal static RailTrace? Compare(HeadContour head,Rect[] solids,Point[] line,double x0,double x1,
            Vector start,Vector shorter,Vector end){
            if(head.Crown.Bounds.IsEmpty||head.Beak.Bounds.IsEmpty||line.Length<2||x0==x1)return null;
            int last=line.Length-1,step=x1>x0?1:-1;
            double width=line[last].X-line[0].X;
            if(!(width>0)||Math.Min(x0,x1)<line[0].X||Math.Max(x0,x1)>line[last].X)return null;
            var first=RoomTravel.OnRail(line,x0);var final=RoomTravel.OnRail(line,x1);
            var result=new RailTrace{Limit=NeckContact.YieldLimit(head.Crown.Bounds)};
            var clearance=new HeadContour.Clearance();bool measured=false;
            foreach(var solid in solids){
                if(!head.Peer.WingEnvelope(solid)||head.Intersects(solid,start)||head.Intersects(solid,end))continue;
                measured=true;
                result.Shorter|=Pass(head,solid,start,shorter);
                result.Direct|=Pass(head,solid,start,end);
                result.DirectBound=Math.Max(result.DirectBound,clearance.Required(head,solid,start,end));
                var previous=start;
                for(int i=step>0?1:last-1;i>0&&i<last;i+=step){
                    double t=(line[0].X+width*i/last-x0)/(x1-x0);
                    if(t<=0||t>=1)continue;
                    var position=start+t*(end-start)+(line[i]-(first+t*(final-first)));
                    result.Curved|=Pass(head,solid,previous,position);
                    result.CurvedBound=Math.Max(result.CurvedBound,clearance.Required(head,solid,previous,position));
                    previous=position;
                }
                result.Curved|=Pass(head,solid,previous,end);
                result.CurvedBound=Math.Max(result.CurvedBound,clearance.Required(head,solid,previous,end));
            }
            return measured?result:(RailTrace?)null;
        }
    }
}
