using System;
using System.Windows;

namespace Tunek
{
    // Two directional inputs share what the body learns across leftward and rightward flights.
    // The readout is the horizontal reach of the extended bird in units of its standing height.
    public sealed class LandingReach
    {
        const double Minimum=.15,Maximum=3;
        public double Ahead=.90,Behind=1.18;
        public int Landings;
        internal static bool Measurable(double ahead,double behind){
            return ahead>=0&&ahead<=Maximum&&behind>=0&&behind<=Maximum&&ahead+behind>0;
        }
        internal bool Valid(){return Measurable(Ahead,Behind)&&Ahead>=Minimum&&Behind>=Minimum&&Landings>=0;}
        internal void Learn(double ahead,double behind,double rate){
            if(!Measurable(ahead,behind)||!(rate>0)||!SensoryTrace.Finite(rate))return;
            double gain=Math.Min(.35,rate*.20);
            Ahead+=gain*(Math.Max(Minimum,ahead)-Ahead);
            Behind+=gain*(Math.Max(Minimum,behind)-Behind);
            if(Landings<int.MaxValue)Landings++;
        }
    }

    internal sealed class LandingReachTrace
    {
        readonly double heightInBranchUnits;
        int phases;
        const double Start=.74,End=.94;
        const int Release=16;
        bool constrained,awaitingRelease;
        double ahead,behind;
        double latest=Double.NegativeInfinity,pendingAhead,pendingBehind;
        int pendingPhase; // zero for no measurement, negative for a conflicting pose
        internal LandingReachTrace(double height,double branchScale=1){
            heightInBranchUnits=height>0&&branchScale>0&&SensoryTrace.Finite(branchScale)?height/branchScale:double.NaN;
        }
        internal void WingLimited(double progress){
            if(progress>=Start&&progress<End)constrained=true;
            else if(awaitingRelease&&progress<Start&&progress>=latest){
                Advance(progress);
                pendingPhase=-1;
            }
        }
        void Advance(double progress){
            if(progress>latest){CollectPose();latest=progress;}
        }
        void CollectPose(){
            // A free pose proves unloading. Its dimensions never enter
            // the four landing bins, even if the wing is much wider.
            if(pendingPhase==Release)awaitingRelease=false;
            else if(pendingPhase>0){
                phases|=pendingPhase;
                ahead=Math.Max(ahead,pendingAhead);behind=Math.Max(behind,pendingBehind);
            }
            pendingPhase=0;
        }
        internal void Observe(double progress,Rect body,Point feet,Rect[] parts,double branchScale=1,bool loaded=false){
            if(constrained||!SensoryTrace.Finite(progress)||progress<latest)return;
            Advance(progress);
            if(loaded){
                if(progress>=Start)constrained=true;
                else awaitingRelease=true;
                pendingPhase=-1;
                return;
            }
            // Require a separate measurable, unloaded airborne pose before
            // the landing window. A gap or a redraw cannot clear a load.
            if(progress<Start){
                if(!awaitingRelease||progress<=FlightPath.Push)return;
            }else if(awaitingRelease||progress>=End)return;
            // Express the standing height at takeoff in this projection's pixels.
            double height=heightInBranchUnits*branchScale;
            if(pendingPhase<0||!(height>0)||!SensoryTrace.Finite(height)||body.IsEmpty)return;
            var left=BodyProjection.FacingLeft(parts,.125*height);
            if(!left.HasValue)return;
            double a=(feet.X-body.Left)/height,b=(body.Right-feet.X)/height;
            // Reject an unmeasurable projection before conflict detection or
            // taking maxima. It cannot fill a phase or veto a usable redraw.
            if(!LandingReach.Measurable(a,b))return;
            double front=left.Value?a:b,back=left.Value?b:a;
            if(pendingPhase>0){
                if(Math.Abs(front-pendingAhead)>1e-9||Math.Abs(back-pendingBehind)>1e-9)pendingPhase=-1;
                return;
            }
            // Compare the actual boundaries. Subtracting .74 and dividing
            // by .05 rounds the exact .84 boundary into the preceding bin.
            pendingPhase=progress<Start?Release:progress<.79?1:progress<.84?2:progress<.89?4:8;
            pendingAhead=front;pendingBehind=back;
        }
        internal void Finish(LandingReach memory,double rate){
            CollectPose();
            if(!constrained&&!awaitingRelease&&phases==15)memory.Learn(ahead,behind,rate);
            phases=0;constrained=awaitingRelease=false;ahead=behind=0;latest=Double.NegativeInfinity;
        }
    }
}
