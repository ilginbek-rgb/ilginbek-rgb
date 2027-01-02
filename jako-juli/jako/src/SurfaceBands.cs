using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // Detached pressure contrast across two complementary lanes.
            // Their normal loads are N*(1+c)/2 and N*(1-c)/2. Total force
            // and friction are unchanged. Only the difference reaches this
            // pair of endings. A polarity reversal can reflect relaxation
            // of the tissue even when sliding direction is unchanged.
            internal sealed class Bands {
                struct Edge {internal double Distance;internal int Change;}
                struct Span {internal double Start,End,Peak;}
                readonly double rise,end;
                readonly List<Span> spans=new List<Span>();
                internal const int DefaultSamples=8;

                // Phase in cycles at the footprint centre. Both lanes
                // use the same midpoint rule, including on refinement.
                internal Bands(ObliqueContact m,double scale,double period,double width,
                    double phase,double contrast,int samples=DefaultSamples,ObliqueContact.DrivenSlip driven=null){
                    if(m==null)throw new ArgumentNullException("m");
                    if(driven!=null&&driven.Contact!=m)throw new ArgumentException("Different impact","driven");
                    if(samples<1||samples>512)throw new ArgumentOutOfRangeException("samples");
                    Validate(scale,"scale");Validate(period,"period");Validate(width,"width");
                    Validate(phase,"phase");Validate(contrast,"contrast");
                    if(scale==0||m.Normal.Peak>scale)throw new ArgumentOutOfRangeException("scale");
                    if(period==0)throw new ArgumentOutOfRangeException("period");
                    if(width>period)throw new ArgumentOutOfRangeException("width");
                    if(phase>=1)throw new ArgumentOutOfRangeException("phase");
                    if(contrast>1)throw new ArgumentOutOfRangeException("contrast");
                    rise=m.Normal.Compression;end=m.Normal.Duration;
                    if(contrast==0||m.Normal.Peak==0||width==period)return;

                    double amplitude=(m.Normal.Peak/scale)*contrast/samples;
                    if(driven==null){
                        double last=m.RollingPad?end:m.Stop??end;
                        double travel=m.FootprintAt(last);
                        double? reversal=m.FootprintTurn();
                        double peak=reversal.HasValue?m.FootprintAt(reversal.Value):0;
                        CheckTravel(Math.Abs(peak)+Math.Abs(travel-peak),period,samples);
                        double startTime=reversal??0;
                        if(reversal.HasValue){
                            Run(0,startTime,startTime,0,peak,m.FootprintAt,phase,period,width,samples,amplitude);
                            phase+=peak/period;phase-=Math.Floor(phase);
                        }
                        Run(startTime,last,end,peak,travel-peak,m.FootprintAt,phase,period,width,samples,amplitude);
                        return;
                    }
                    // A reversal can cross a band twice even at zero net
                    // travel. Keep every monotone interval and its phase.
                    var rolling=m.RollingPad?new ObliqueContact.DrivenSlip.FootprintPath(driven):null;
                    CheckTravel(rolling!=null?rolling.Distance:driven.Distance,period,samples);
                    double from=0,x=0;
                    int count=rolling!=null?rolling.Count:driven.Count;
                    Func<double,double> position=driven.SlipAt;
                    if(rolling!=null)position=rolling.At;
                    for(int i=0;i<count;i++){
                        double to=rolling!=null?rolling.End(i):driven.End(i),next=position(to);
                        double start=phase+x/period;
                        // Keep the approached side of an exact edge during
                        // a hold, just as in the unforced impact.
                        double through=to;
                        while(rolling==null&&i+1<count&&driven.Direction(i+1)==0)through=driven.End(++i);
                        Run(from,to,through,x,next-x,position,start-Math.Floor(start),
                            period,width,samples,amplitude);
                        from=through;x=next;
                    }
                }
                static void CheckTravel(double distance,double period,int samples){
                    // Bound explicit edge enumeration using total travel.
                    // Net displacement may miss a complete excursion.
                    double cycles=distance/period;
                    if(cycles>4096||cycles*samples>4096*DefaultSamples)
                        throw new ArgumentOutOfRangeException("period");
                }
                void Run(double from,double last,double through,double origin,double travel,
                    Func<double,double> position,double phase,double period,double width,int samples,double amplitude){
                    int direction=travel<0?-1:1;
                    double distance=Math.Abs(travel);
                    var edges=new List<Edge>();
                    int level=0;
                    for(int i=0;i<samples;i++){
                        double offset=((i+.5)/samples-.5)*(width/period);
                        double start=direction*2*(phase+offset);
                        int band=(int)Math.Floor(start);
                        int value=(band%2==0?1:-1)*direction;
                        level+=value;
                        // No crossing if travel ends exactly on an edge.
                        for(int k=band+1;;k++){
                            double crossing=(k-start)*.5*period;
                            if(crossing>=distance)break;
                            edges.Add(new Edge{Distance=crossing,Change=-2*value});
                            value=-value;
                        }
                    }
                    edges.Sort((a,b)=>a.Distance.CompareTo(b.Distance));
                    double previous=from;
                    for(int i=0;i<edges.Count;){
                        // Each piece follows a monotone path over the bark.
                        double x=edges[i].Distance,lo=previous,hi=last;
                        for(int j=0;j<52;j++){
                            double mid=lo+(hi-lo)*.5;
                            if(mid==lo||mid==hi)break;
                            if(Math.Abs(position(mid)-origin)<x)lo=mid;else hi=mid;
                        }
                        double crossing=lo+(hi-lo)*.5;
                        Append(previous,crossing,level*amplitude);
                        do{level+=edges[i++].Change;}while(i<edges.Count&&edges[i].Distance==x);
                        previous=crossing;
                    }
                    // When the patch stops the last contrast persists while
                    // loaded. The material does not return to its first band.
                    Append(previous,through,level*amplitude);
                }
                void Append(double from,double to,double peak){
                    if(to>from)spans.Add(new Span{Start=from,End=to,Peak=peak});
                }

                // Preserve both signs within a millisecond. Threshold,
                // refractory period, synaptic delay and costs stay on the
                // same clock as the original shear comparison.
                internal double Drive(double x,double start,bool rate,out double positive,out double negative){
                    Validate(start,"start",true);
                    if(!(x>=-1&&x<=1))throw new ArgumentOutOfRangeException("x");
                    if(spans.Count==0||start>=end||start<=-Dt)
                        return Integrate(x,0,rate,out positive,out negative);
                    double first=Math.Max(0,start),last=Math.Min(end,start+Dt);
                    var q=new Charge{Strain=x};
                    var quiet=new Segment();
                    q.Add(quiet,first-start,rate);
                    foreach(var part in spans){
                        if(part.End<=first)continue;
                        if(part.Start>=last)break;
                        double a=Math.Max(first,part.Start),b=Math.Min(last,part.End);
                        double mid=Math.Min(b,Math.Max(a,rise));
                        if(mid>a)q.Add(new Segment(part.Peak,a,rise),mid-a,rate);
                        if(b>mid)q.Add(new Segment(part.Peak,end-mid,rise-end),b-mid,rate);
                    }
                    q.Add(quiet,start+Dt-last,rate);
                    positive=q.Positive/(1-Leak);negative=q.Negative/(1-Leak);
                    return SignedUnit(q.Strain);
                }
            }

            // Return the signed drive for a separate, pre-threshold
            // reference calculation. The relay observer sees only spikes.
            internal double ObserveBands(Bands bands,double start){
                if(bands==null)throw new ArgumentNullException("bands");
                if(Ticks==Window)throw new InvalidOperationException("Shear window full");
                double a,b;
                strain=bands.Drive(strain,start,rate,out a,out b);
                Record(a,b);
                return a-b;
            }
        }
    }
}
