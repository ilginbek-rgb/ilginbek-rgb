using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        sealed partial class AlertOrder {
            sealed partial class Fit {
                // A failed projection at a well represented gap must
                // not be rescued by a different interval. Also withhold
                // transfer if this gap already identifies a single order.
                internal bool CanBorrow(double age){
                    if(Ready(yes*age,yy*age*age)&&Ready(no*age,nn*age*age))return false;
                    return !Ready(Mass*age,(yy+nn)*age*age)||2*Mass*Math.Min(yes,no)>=yy+nn;
                }

                // Both inputs must occur at this exact earlier interval.
                // Project separately before pooling. In particular a high
                // peak may imply repetition at one gap and a switch at
                // another, with no independent order information at either.
                internal void Contribute(double[] row,double[] delta,double[,] work,double distance,
                    double age,ref Evidence broad,ref Evidence narrow){
                    if(age<=0||yes==0||no==0||!Project(row,delta,work))return;
                    double p=work[Repeat,Repeat],c=work[Repeat,Error],z=delta[Repeat];
                    // Binary residual variance is at most 1/4. Reduce
                    // the weight of nearly determined orders smoothly.
                    double w=age*Life.Unit(4*p/Mass);
                    broad.Include(yes,no,yy,nn,p,c,z,w*(1-distance));
                    narrow.Include(yes,no,yy,nn,p,c,z,w*(1-2*distance));
                }
            }

            struct Evidence {
                double yes,no,yy,nn,power,cross,input;
                internal void Include(double a,double b,double aa,double bb,
                    double p,double c,double z,double w){
                    if(w<=0)return;
                    yes+=w*a;no+=w*b;yy+=w*w*aa;nn+=w*w*bb;
                    power+=w*p;cross+=w*c;input+=w*p*z;
                }
                // The departure survives even if opposite effects at
                // neighbouring gaps cancel the pooled slope.
                internal double Departure {get{return input/power;}}
                // A slope shared across gaps times the mean departure
                // of this query from their fitted repeat probabilities.
                internal double? Value(){
                    if(!Ready(yes,yy)||!Ready(no,nn)||power<=0)return null;
                    return Departure*(cross/(1+power));
                }
            }

            TrendScores transferScores;
            internal TrendForecast? Transfer(double gap,double x,double y,bool same,double start){
                Interval here;
                if(times.TryGetValue(gap,out here)&&
                    !here.Long.CanBorrow(Math.Pow(retention,confirmed-here.At)))return null;
                var broad=new Evidence();var narrow=new Evidence();
                Input(x,y,same,0);
                foreach(var pair in times){
                    if(pair.Key==gap)continue;
                    double distance=Math.Abs(Math.Log(pair.Key/gap,2));
                    if(distance>=1)continue;
                    var t=pair.Value;
                    double age=Math.Pow(retention,confirmed-t.At);
                    t.Long.Contribute(row,delta,work,distance,age,ref broad,ref narrow);
                }
                var wide=broad.Value();
                if(!wide.HasValue)return null;
                var result=new TrendForecast{Level=start,OrderDeparture=broad.Departure,
                    Common=BoundChange(start+wide.Value),
                    Local=BoundChange(start+(narrow.Value()??wide.Value))};
                transferScores.Apply(ref result);
                return result;
            }
        }
    }
}
