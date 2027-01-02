using System;

namespace Tunek
{
    // One room flight, including an interrupted approach and its recovery.
    // The projected centre of the trunk bounds excludes free wing tips.
    // No position or surface identity survives the end of the observation.
    internal sealed class FlightBend
    {
        internal struct Sample {
            internal double At,Path,Carry,Solve,Pose,Pixel,Screen,Goal,Continuous;
            internal bool Blocked,Recovery;
            internal Sample(double at,double path,double carry,double foot,double offset,double centre,
                double goal,bool blocked,bool recovery){
                At=at;Path=path;Carry=carry;Goal=goal;
                // Keep the offset from before Supported and Resolve together
                // with the final placement. The overlay rounds only the offset.
                Solve=offset-((path-foot)+carry);
                Pose=centre-foot;
                double drawn=Math.Round(offset);
                Pixel=drawn-offset;Screen=centre+drawn;Continuous=centre+offset;
                Blocked=blocked;Recovery=recovery;
            }
            internal bool Valid {
                get{
                    return SensoryTrace.Finite(At)&&SensoryTrace.Finite(Path)&&SensoryTrace.Finite(Carry)&&
                        SensoryTrace.Finite(Solve)&&SensoryTrace.Finite(Pose)&&SensoryTrace.Finite(Pixel)&&
                        SensoryTrace.Finite(Screen)&&SensoryTrace.Finite(Goal)&&SensoryTrace.Finite(Continuous);
                }
            }
        }

        // Middle height minus the chord through its two neighbours at
        // the actual timestamps. A negative value points up. Independent
        // rounding of the offset can contribute at most one pixel.
        internal struct Reading {
            internal double SinceStart,First,Second,In,Out,Screen,Path,Carry,Solve,Pose,Pixel;
            internal double Turn,BeforeRounding;
            internal double? Goal;
            internal bool Blocked,Recovery;
            static double Difference(double a,double b,double c,double u){
                return (b-a)-u*(c-a);
            }
            // Strict local extremum. Count only the distance retraced in
            // the next sample, not the longer of the two displacements.
            static double Reversal(double first,double second){
                if(first<0&&second>0)return Math.Min(-first,second);
                if(first>0&&second<0)return Math.Min(first,-second);
                return 0;
            }
            internal Reading(Sample a,Sample b,Sample c,double start){
                First=b.At-a.At;Second=c.At-b.At;SinceStart=b.At-start;
                double u=First/(c.At-a.At);
                In=b.Screen-a.Screen;Out=c.Screen-b.Screen;
                Turn=Reversal(In,Out);
                BeforeRounding=Reversal(b.Continuous-a.Continuous,c.Continuous-b.Continuous);
                Screen=Difference(a.Screen,b.Screen,c.Screen,u);
                Path=Difference(a.Path,b.Path,c.Path,u);
                Carry=Difference(a.Carry,b.Carry,c.Carry,u);
                Solve=Difference(a.Solve,b.Solve,c.Solve,u);
                Pose=Difference(a.Pose,b.Pose,c.Pose,u);
                Pixel=Difference(a.Pixel,b.Pixel,c.Pixel,u);
                Blocked=a.Blocked||b.Blocked||c.Blocked;
                Recovery=a.Recovery||b.Recovery||c.Recovery;
                // Do not compare two different destinations across the
                // start of a recovery. Never add goal motion to body motion.
                Goal=a.Recovery==b.Recovery&&b.Recovery==c.Recovery?
                    (double?)Difference(a.Goal,b.Goal,c.Goal,u):null;
            }
        }

        internal struct Report {
            internal int Triples;
            internal Reading Largest;
            internal double LargestPlacement,LargestTurn,LargestUnroundedTurn;
            internal void Add(Reading r){
                if(!SensoryTrace.Finite(r.Screen+r.Path+r.Carry+r.Solve+r.Pose+r.Pixel+
                    r.In+r.Out+r.SinceStart+r.Goal.GetValueOrDefault()))return;
                if(Triples==0||Math.Abs(r.Screen)>Math.Abs(Largest.Screen))Largest=r;
                LargestPlacement=Math.Max(LargestPlacement,Math.Abs(r.Carry+r.Solve));
                LargestTurn=Math.Max(LargestTurn,r.Turn);
                LargestUnroundedTurn=Math.Max(LargestUnroundedTurn,r.BeforeRounding);
                Triples++;
            }
        }

        double start;
        Sample a,b,c;
        int count;
        Report completed;
        internal void Begin(double at){
            ClearSamples();completed=default(Report);start=at;
        }
        void ClearSamples(){
            a=b=c=default(Sample);count=0;
        }
        internal Report Read(){
            var result=completed;
            if(count==3)result.Add(new Reading(a,b,c,start));
            return result;
        }
        internal void Finish(){
            completed=Read();ClearSamples();
        }
        internal void Observe(Sample next){
            if(!next.Valid||!SensoryTrace.Finite(start)||next.At<start){
                Finish();return;
            }
            // The placement pass can repaint a frame at the same time.
            // Keep the most recent triple provisional until the next time.
            if(count>0&&next.At==c.At){
                // A re-render can already see the correction made on the
                // first pass as an offset in the load model. No time has
                // passed. Keep the original carry for the same free path.
                if(next.Path==c.Path&&next.Recovery==c.Recovery){
                    next.Solve+=next.Carry-c.Carry;
                    next.Carry=c.Carry;
                }
                c=next;return;
            }
            if(count>0&&(next.At-c.At<=SensoryTrace.TimeTolerance||
                !CameraTimeline.WithinGap(next.At,c.At,FlightTimingTrace.FineSampleGap)))Finish();
            if(count==3)completed=Read();
            a=b;b=c;c=next;
            if(count<3)count++;
        }
    }
}
