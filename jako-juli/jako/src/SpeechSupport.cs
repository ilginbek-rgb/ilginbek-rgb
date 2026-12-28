using System;

namespace Tunek
{
    // Both changes span the same two camera exposures. Two independent
    // ramps can look perfectly aligned solely because some gaps are longer.
    // Accumulate centred products on exactly the edges scored at this lag.
    internal struct ExposureIntervals
    {
        int count;
        double meanT,meanX,meanY,tt,xx,yy,xt,yt,xy;

        internal void Add(double duration,double motion,double sound){
            double dt=duration-meanT,dx=motion-meanX,dy=sound-meanY;
            count++;
            meanT+=dt/count;meanX+=dx/count;meanY+=dy/count;
            tt+=dt*(duration-meanT);
            xx+=dx*(motion-meanX);yy+=dy*(sound-meanY);
            xt+=dx*(duration-meanT);yt+=dy*(duration-meanT);
            xy+=dx*(sound-meanY);
        }

        internal bool Consistent(bool exploratory){
            // Timing jitter below one audio sample cannot resolve a trend.
            if(count<6||!VariableSpacing)return true;
            return Supported(xx,yy,xy,tt,xt,yt,0,exploratory);
        }

        // A switch from small changes to large ones can dominate a whole
        // clip, even when the changes inside each stretch are unrelated.
        // Choose one split by visual variance alone. Never move it to
        // improve the audio match or let this check propose a new lag.
        internal bool WithinLevels(double[] mouth,double[] envelope,double[] spacing,int n,bool exploratory,
            int firstComplete=0,int afterComplete=int.MaxValue){
            if(count<6)return true;
            double dx=0,dy=0,between=0,shared=0;
            // Compare a constant step with a constant rate times the
            // actual gap. Both have two visual coefficients and are scored
            // in the original contrast units, never on a resampled clock.
            double wholeT2=tt+count*meanT*meanT,wholeTX=xt+count*meanT*meanX;
            double leftT2=0,leftTX=0,leftTY=0;
            int left=0,split=-1;bool rate=false;
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                double t=spacing[i];
                left++;dx+=mouth[i]-meanX;dy+=envelope[i]-meanY;
                leftT2+=t*t;leftTX+=t*mouth[i];leftTY+=t*(envelope[i]-meanY);
                if(left<3)continue;
                if(count-left<3)break;
                // With centred sums the right-hand sum equals -dx.
                double scale=(double)count/(left*(count-left));
                double explained=scale*dx*dx;
                if(explained>between){
                    split=i;rate=false;between=explained;shared=scale*dx*dy;
                }
                if(!VariableSpacing||leftT2<=0||leftT2>=wholeT2)continue;
                double firstRate=leftTX/leftT2,secondRate=(wholeTX-leftTX)/(wholeT2-leftT2);
                // Sum of squares saved over the whole-clip visual mean by
                // two least-squares rates, one on each side of the split.
                double byRate=firstRate*leftTX+secondRate*(wholeTX-leftTX)-count*meanX*meanX;
                if(byRate>between){
                    split=i;rate=true;between=byRate;shared=firstRate*leftTY+secondRate*(yt-leftTY);
                }
            }
            if(split<0||between<.5*xx||shared<.5*xy)return true;

            var early=new ExposureIntervals();var late=new ExposureIntervals();
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                if(i<=split)early.Add(spacing[i],mouth[i],envelope[i]);
                else late.Add(spacing[i],mouth[i],envelope[i]);
            }
            // Short clips can look like two levels purely by chance.
            // At the fixed split predict each visual change without that
            // sample. Require the held-out errors to stay below half of
            // the observed visual variation before discounting a match.
            double error=0;
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                double d=(i<=split?early:late).HeldOutError(mouth[i],spacing[i],rate);
                error+=d*d;
            }
            if(error>.5*xx)return true;
            if(!SideDetail(mouth,envelope,spacing,n,split,firstComplete,afterComplete))return false;

            // Pool within-level deviations only. A longer frame gap also
            // creates a larger change in the faster portion. Use the visual
            // rate of each portion to put its time deviations on one scale.
            double a=early.VisualRate,b=late.VisualRate;
            double time=a*a*early.tt+b*b*late.tt;
            double xTime=a*early.xt+b*late.xt,yTime=a*early.yt+b*late.yt;
            if(!Supported(early.xx+late.xx,early.yy+late.yy,early.xy+late.xy,
                time,xTime,yTime,1,exploratory))return false;
            // The best two-level fit need not describe the transition itself.
            // Test the same split in both units without selecting another
            // lag. Neither comparison can award a match.
            double limit=xx-between;
            var blocks=new RampBlock[count];
            return BeyondRamp(mouth,envelope,spacing,n,rate,early,late,exploratory,limit,blocks)&&
                (!VariableSpacing||BeyondRamp(mouth,envelope,spacing,n,!rate,early,late,exploratory,limit,blocks));
        }

        // Hold out the last visible change before the selected boundary
        // and the first visible one after it. Compare each side relative
        // to its own fitted level so the larger changes cannot drown out
        // disagreement on the quieter side. No new split or lag is tried.
        bool SideDetail(double[] mouth,double[] envelope,double[] spacing,int n,int split,
            int firstComplete,int afterComplete){
            if(count<8)return true;
            var early=new ExposureIntervals();var late=new ExposureIntervals();
            int skip=split+1;
            while(skip<n&&double.IsNaN(mouth[skip]))skip++;
            // A truncated audio window can include the preceding utterance.
            // Keep it in the original alignment, never in the local ratios.
            for(int i=firstComplete;i<n&&i<afterComplete;i++){
                if(i==split||i==skip||double.IsNaN(mouth[i]))continue;
                if(i<split)early.Add(spacing[i],mouth[i],envelope[i]);
                else late.Add(spacing[i],mouth[i],envelope[i]);
            }
            if(early.count+late.count<6||early.count<2||late.count<2)return true;
            if(!early.Resolved||!late.Resolved)
                return !early.Opposed()&&!late.Opposed();
            return Agrees(early,late,false)&&(!VariableSpacing||Agrees(early,late,true));
        }
        // Same per-edge floor as the independent timing samples.
        const double MotionFloor=.01,SoundFloor=.10;
        bool Resolved {get{return meanX>=MotionFloor&&meanY>=SoundFloor;}}

        // Below the single-change floor, use a stretch only to veto
        // strongly opposed fluctuations. Adjacent changes share a frame,
        // so credit at most every other change toward the signal floor.
        bool Opposed(){
            if(Resolved||count<4)return false;
            double factor=Math.Sqrt((count+1)/2);
            if(factor*meanX<MotionFloor||factor*meanY<SoundFloor)return false;
            return Reversed(false)||(VariableSpacing&&Reversed(true));
        }
        bool Reversed(bool rate){
            double x,y,c;
            Residual(rate,out x,out y,out c);
            return x>1e-8&&y>1e-8&&c<=-.60*Math.Sqrt(x*y);
        }

        static bool Agrees(ExposureIntervals early,ExposureIntervals late,bool rate){
            double x1,y1,xy1,x2,y2,xy2;
            early.Residual(rate,out x1,out y1,out xy1);
            late.Residual(rate,out x2,out y2,out xy2);
            double x=x1+x2,y=y1+y2;
            if(!(x>1e-8&&y>1e-8))return false;
            if(xy1+xy2>=.60*Math.Sqrt(x*y))return true;

            // Relative mouth and sound amplitudes need not change by the
            // same factor. A pooled correlation can fall even when both
            // stretches agree internally. Each must independently pass
            // the stricter short-sample test at this very same lag.
            return early.LocalAgreement(x1,y1,xy1)&&late.LocalAgreement(x2,y2,xy2);
        }
        bool LocalAgreement(double x,double y,double covariance){
            // One fitted level per side. With fewer than five changes
            // the existing exploratory threshold would exceed one.
            return count>=5&&x>1e-8&&y>1e-8&&
                covariance>=MinimumAgreement(1,true)*Math.Sqrt(x*y);
        }
        void Residual(bool rate,out double x,out double y,out double c){
            x=y=c=0;
            var fit=Level(rate);
            if(!(fit.X>0&&fit.Y>0))return;
            // Relative residuals in each channel. Scale by the RMS fitted
            // value whether the predictor is a constant or the actual gap.
            double normal=fit.Weight*count;
            x=normal*(xx+count*meanX*meanX)/(fit.X*fit.X)-count;
            y=normal*(yy+count*meanY*meanY)/(fit.Y*fit.Y)-count;
            c=normal*(xy+count*meanX*meanY)/(fit.X*fit.Y)-count;
        }

        // A gradual rise or fall can survive the subtraction of two means.
        // Fit a monotone sequence in the direction of the visual change.
        // Pool neighbours only by their visual ordering. The sound channel
        // is scored on those same blocks and cannot select a partition.
        struct RampBlock {
            internal double Weight,X,Y;
            internal RampBlock(double unit,double x,double y){
                Weight=unit*unit;X=x*unit;Y=y*unit;
            }
            internal void Join(RampBlock other){
                Weight+=other.Weight;X+=other.X;Y+=other.Y;
            }
            internal double Mean {get{return X/Weight;}}
        }

        bool BeyondRamp(double[] mouth,double[] envelope,double[] spacing,int n,bool rate,
            ExposureIntervals early,ExposureIntervals late,bool exploratory,double limit,RampBlock[] blocks){
            var first=early.Level(rate);var last=late.Level(rate);
            bool rising=first.Mean<last.Mean;
            int top=-1;
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                double unit=rate?spacing[i]:1;
                if(!(unit>0))return true;
                // Weighted isotonic regression by pooling adjacent violations.
                // Squared interval weights preserve original contrast units.
                blocks[++top]=new RampBlock(unit,mouth[i],envelope[i]);
                while(top>0){
                    double gap=blocks[top].Mean-blocks[top-1].Mean;
                    if(rising?gap>0:gap<0)break;
                    blocks[top-1].Join(blocks[top]);top--;
                }
            }
            // Subtract the projection on each block. Singletons supply
            // zero residual energy, never a new independent observation.
            double sx=xx+count*meanX*meanX,sy=yy+count*meanY*meanY,sxy=xy+count*meanX*meanY;
            double priorX=sx-first.Mean*first.X-last.Mean*last.X;
            double priorXY=sxy-first.Mean*first.Y-last.Mean*last.Y;
            double strongest=0,total=0;
            for(int i=0;i<=top;i++){
                var fit=blocks[i];
                if(i>0){
                    double gap=fit.Mean-blocks[i-1].Mean;
                    strongest=Math.Max(strongest,gap*gap);
                    total+=gap*gap;
                }
                sx-=fit.X*fit.Mean;sy-=fit.Y*fit.Y/fit.Weight;sxy-=fit.Y*fit.Mean;
            }
            // A single abrupt jump is already covered by the two-level
            // comparison. The ramp must remove at least three quarters
            // of the remaining visual variance and half the covariance.
            if(strongest>=.8*total||sx>.25*Math.Min(priorX,limit)||sxy>.5*priorXY)return true;
            if(!(sx>0&&sy>0&&count*count*sx*sy>1e-8))return false;
            // This is a veto after the stricter whole-clip and split
            // tests. Keep the existing floors for the remaining detail.
            double minimum=exploratory?.89:.60;
            return sxy>=minimum*Math.Sqrt(sx*sy);
        }

        RampBlock Level(bool rate){
            if(!rate)return new RampBlock{Weight=count,X=count*meanX,Y=count*meanY};
            return new RampBlock{Weight=tt+count*meanT*meanT,X=xt+count*meanT*meanX,Y=yt+count*meanT*meanY};
        }

        double HeldOutError(double change,double duration,bool rate){
            if(!rate)return (change-meanX)*count/(count-1);
            double power=tt+count*meanT*meanT-duration*duration;
            double cross=xt+count*meanT*meanX-duration*change;
            return power>0?change-duration*cross/power:double.PositiveInfinity;
        }

        bool VariableSpacing {get{return tt*Acoustics.Rate*Acoustics.Rate>count;}}
        double VisualRate {get{return meanT>0&&VariableSpacing?meanX/meanT:0;}}

        bool Supported(double x,double y,double covariance,double time,double xTime,double yTime,
            int fitted,bool exploratory){
            // Project out a dominant shared sampling interval. One extra
            // predictor costs one degree of freedom in the correlation test.
            if(time>0&&xTime>0&&yTime>0&&xTime*yTime/time>=.5*covariance){
                x-=xTime*xTime/time;y-=yTime*yTime/time;
                covariance-=xTime*yTime/time;
                fitted++;
            }
            // With no nuisance term the existing whole-clip comparison
            // already tested these samples at this lag.
            if(fitted==0)return true;
            if(!(x>0&&y>0&&count*count*x*y>1e-8))return false;
            return covariance>=MinimumAgreement(fitted,exploratory)*Math.Sqrt(x*y);
        }

        double MinimumAgreement(int fitted,bool exploratory){
            return Math.Max(.60+1.4/(count-fitted),exploratory?.89:0);
        }
    }

    // Both sides use the same proposed lag. No observation here can make
    // an unsuccessful alignment pass or create a separate learning event.
    internal struct SpeechSupport
    {

        struct Portion
        {
            double x,y,xx,yy,xy,coverage;
            int count;
            internal void Add(double duration,double motion,double sound){
                count++;
                coverage+=duration;
                x+=motion;y+=sound;
                xx+=motion*motion;yy+=sound*sound;xy+=motion*sound;
            }
            // Three edges may come from just one large, rounded movement.
            // A sparse or quiet portion supplies no separate timing check.
            internal bool Measured {
                get{return count>=5&&coverage>=.4-SensoryTrace.TimeTolerance&&x>=.045&&y>=.45;}
            }

            internal bool Contradicts(Portion other){
                // Learn the relative contrast and energy scales on the
                // opposite side only. Score the unchanged ratio here.
                double gain=Math.Sqrt(other.xx/other.yy);
                double energy=xx+gain*gain*yy;
                double residual=energy-2*gain*xy;
                double spread=energy-(x*x+gain*gain*y*y)/count;
                // The independent lag check needs .05 contrast over five
                // changes. Do not treat a mismatch below that per-edge
                // scale as a reliable contradiction in a quiet portion.
                const double minimum=.05/5;
                if(residual<=minimum*minimum*count||residual<=Math.Max(.08*energy,.60*spread))return false;
                // A gain change alone is not evidence against the timing.
                // Retain clear local co-variation at the original lag.
                double product=(count*xx-x*x)*(count*yy-y*y);
                return product<=1e-8||count*xy-x*y<(.60+1.4/count)*Math.Sqrt(product);
            }
        }

        Portion early,late;
        internal void Add(double start,double end,double middle,double guard,double motion,double sound){
            // Endpoints and the audio surrounding them must be disjoint.
            if(end<=middle-guard)early.Add(end-start,motion,sound);
            else if(start>=middle+guard)late.Add(end-start,motion,sound);
        }
        internal bool Consistent {
            get{return !early.Measured||!late.Measured||!early.Contradicts(late)&&!late.Contradicts(early);}
        }
    }
}
