using System;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // The projected silhouette depends on whichever wing reaches farther
    // on that side of the body. Estimate it from simultaneous free wings.
    public sealed class StrokeExtent
    {
        [XmlAttribute] public double Mass,Mean,Variance;
        [XmlAttribute] public double Checks,Squares,Advantage,Second,Loss;
        internal void Learn(double value,double weight,double? reference,double? conditioned=null,double retention=1){
            // Neither forecast has seen the current crossing.
            if(reference.HasValue&&Mass>=1){
                // Score the expected extent against the next measurement.
                // A safety margin is useful for clearance, but would bias
                // the predictor comparison towards a narrower stroke.
                double a=value-reference.Value,b=value-(conditioned??Mean);
                double scale=a*a+b*b+.02*.02;
                double gap=(a*a-b*b)/scale;
                double rate=weight/12,keep=1-rate;
                Checks=keep*Checks+rate;
                Squares=keep*keep*Squares+rate*rate;
                Advantage=keep*Advantage+rate*gap;
                Second=keep*Second+rate*gap*gap;
                Loss=keep*Loss+rate*b*b/scale;
            }
            // Only the phase estimate can shorten its averaging window.
            // Exposure and pre-update comparisons still get the original weight.
            double change=value-Mean,gain=weight/(Mass*retention+weight);
            Variance=(1-gain)*(Variance+gain*change*change);
            Mean+=gain*change;
            Mass=Math.Min(12,Mass+weight);
        }
        internal double Trust {
            get{
                double benefit=OutcomeCalibration.PairedAdvantage(Checks,Squares,Advantage,Second);
                return benefit<=0?0:Life.Unit(3*Checks)*benefit/(benefit+Loss+1e-8*Checks);
            }
        }
        internal bool Valid(){return Valid(0);}
        internal bool Valid(double minimum){
            return Mass>0&&Mass<=12&&Mean>=minimum&&Mean<=4&&Variance>=0&&Variance<=(Mean-minimum)*(4-Mean)+1e-10&&
                Checks>=0&&Checks<=Mass/12+1e-10&&Squares>=0&&Squares<=Checks*Checks+1e-10&&
                (Checks==0?Squares==0:Squares>0)&&Second>=0&&Second<=Checks+1e-10&&
                Advantage*Advantage<=Checks*Second+1e-10&&Loss>=0&&Loss<=Checks+1e-10&&
                Advantage+Loss>=-1e-10&&Advantage+2*Loss<=Checks+1e-10;
        }
    }

    // At a given beat phase the same feathers project to different sides
    // of the grip as the trunk pitches. Compare with the angle-blind mean
    // of the same observations. Old phase data cannot supply a missing angle.
    public sealed class WingPosture
    {
        [XmlAttribute] public double Pitch,Spread,FrontCross,BackCross;
        public StrokeExtent Front=new StrokeExtent(),Back=new StrokeExtent();

        internal static bool Measured(double pitch){return pitch>=-90&&pitch<=90;}
        double Centre(StrokeExtent edge,double slope,double pitch){
            double limit=2*Math.Sqrt(Spread);
            double change=slope*Math.Max(-limit,Math.Min(limit,pitch-Pitch));
            return Math.Max(0,Math.Min(4,edge.Mean+change));
        }
        internal void Estimate(StrokeExtent edge,double cross,double pitch,out double centre,out double variance){
            // A one-degree ridge bounds the slope on nearly level strokes.
            double slope=cross/(Spread+1);
            centre=Centre(edge,slope,pitch);
            // Allow for uncertainty in the two fitted coefficients. Use
            // exposure mass as a conservative sample size and stop extending
            // the uncertainty estimate beyond two standard deviations.
            double residual=Math.Max(0,edge.Variance-slope*(2*cross-slope*Spread));
            double leverage=Math.Min(4,(pitch-Pitch)*(pitch-Pitch)/(Spread+1));
            variance=residual*(edge.Mass+1+leverage)/Math.Max(1,edge.Mass-2);
        }
        double Update(StrokeExtent edge,double cross,double pitch,double value,double weight,double gain){
            double next=(1-gain)*(cross+gain*(pitch-Pitch)*(value-edge.Mean));
            double? baseline=null,forecast=null;
            if(edge.Mass>=3&&Spread>=1){
                baseline=edge.Mean;
                forecast=Centre(edge,cross/(Spread+1),pitch);
            }
            edge.Learn(value,weight,baseline,forecast);
            return next;
        }
        internal void Learn(double pitch,double front,double back,double weight){
            double gain=weight/(Front.Mass+weight),d=pitch-Pitch;
            FrontCross=Update(Front,FrontCross,pitch,front,weight,gain);
            BackCross=Update(Back,BackCross,pitch,back,weight,gain);
            Spread=(1-gain)*(Spread+gain*d*d);
            Pitch+=gain*d;
        }
        internal bool Valid(double mass){
            return Front!=null&&Back!=null&&Front.Valid()&&Back.Valid()&&Front.Mass==Back.Mass&&
                Front.Mass<=mass+1e-10&&Front.Checks==Back.Checks&&Front.Squares==Back.Squares&&
                Measured(Pitch)&&Spread>=0&&Spread<=8100-Pitch*Pitch+1e-9&&
                FrontCross*FrontCross<=Spread*Front.Variance+1e-9&&
                BackCross*BackCross<=Spread*Back.Variance+1e-9;
        }
    }

    // The phase-only margin can already cover the near-aligned poses.
    // Learn how its signed error changes with turn exposure. The two
    // edges see the same postures, but need not have the same residual.
    public sealed class WingTurnContrast
    {
        // A two percentage point ridge damps tiny changes in projection.
        const double Ridge=.02*.02;
        [XmlAttribute] public double Mean,Spread,Peak,FrontCross,BackCross;
        public StrokeExtent Front=new StrokeExtent(),Back=new StrokeExtent();

        double Candidate(bool front,double exposure,double baseline){
            var edge=front?Front:Back;
            double cross=front?FrontCross:BackCross;
            if(edge.Mass<2||cross<=0||Spread<=0||edge.Variance<=0)return baseline;
            double slope=cross/(Spread+Ridge);
            // Stop at observed support. A positive intercept alone must
            // not reserve space as the turn exposure goes to zero.
            double x=Math.Min(exposure,Math.Min(Peak,Mean+2*Math.Sqrt(Spread)));
            double bound=Math.Min(4,slope*x);
            double needed=Math.Min(bound,edge.Mean+slope*(x-Mean));
            return Math.Max(baseline,needed);
        }
        internal void Predict(ref WingTurn.Sample item,double front,double back){
            item.BaseFront=front;item.BaseBack=back;
            item.ProposalFront=Candidate(true,item.Exposure,front);
            item.ProposalBack=Candidate(false,item.Exposure,back);
        }
        internal double Allowance(bool front,double exposure,double baseline){
            var edge=front?Front:Back;
            double next=Candidate(front,exposure,baseline);
            if(next<=baseline)return baseline;
            double cross=front?FrontCross:BackCross;
            double support=Math.Min(1,2*cross*cross/((Spread+Ridge)*edge.Variance));
            return baseline+support*edge.Trust*(next-baseline);
        }
        static double Update(StrokeExtent edge,double cross,double dx,double value,double weight,double gain,
            double baseline,double proposal){
            double next=(1-gain)*(cross+gain*dx*(value-edge.Mean));
            // Only score proposals that differed at capture time. The
            // baseline here is the trusted contribution of the old fit.
            edge.Learn(value,weight,proposal>baseline?(double?)baseline:null,proposal);
            return next;
        }
        internal void Learn(WingTurn.Sample item){
            double w=item.Credit,dx=item.Exposure-Mean,gain=w/(Front.Mass+w);
            FrontCross=Update(Front,FrontCross,dx,item.ActualFront-item.ExpectedFront,w,gain,item.BaseFront,item.ProposalFront);
            BackCross=Update(Back,BackCross,dx,item.ActualBack-item.ExpectedBack,w,gain,item.BaseBack,item.ProposalBack);
            Spread=(1-gain)*(Spread+gain*dx*dx);
            Mean+=gain*dx;Peak=Math.Max(Peak,item.Exposure);
        }
        internal bool Valid(double mass,double peak){
            return Front!=null&&Back!=null&&Front.Valid(-4)&&Back.Valid(-4)&&
                Front.Mass==Back.Mass&&Front.Mass<=mass+1e-10&&
                (Front.Mass==12||Math.Max(Front.Checks,Back.Checks)<=Math.Max(0,Front.Mass-2)/12+1e-10)&&
                Mean>0&&Mean<=Peak+1e-10&&Peak>0&&Peak<=peak&&Spread>=0&&Spread<=Mean*(Peak-Mean)+1e-10&&
                FrontCross*FrontCross<=Spread*Front.Variance+1e-10&&
                BackCross*BackCross<=Spread*Back.Variance+1e-10;
        }
    }

    // Estimate both edges of an unimpeded wingbeat in the body frame.
    // x is the loss of lateral projection, the square root of the exposure
    // used for turn credit. Pitch is measured in degrees.
    public sealed class WingBearing
    {
        const double Ridge=.02*.02;
        [XmlAttribute] public double Mean,Spread,Low,High,FrontCross,BackCross;
        [XmlAttribute] public double Pitch,TiltVariance,TiltCross,FrontTilt,BackTilt;
        public StrokeExtent Front=new StrokeExtent(),Back=new StrokeExtent();

        double Estimate(bool front,double x,double pitch,double baseline,out double support){
            support=0;
            var edge=front?Front:Back;
            if(edge.Mass<3||x<=Low||x>=High||Spread<=0||edge.Variance<=0)return baseline;
            // Remove pitch first. If yaw and pitch always changed together,
            // no observation separates their effects on the projected width.
            double tilt=front?FrontTilt:BackTilt,dp=pitch-Pitch;
            double inverse=TiltVariance>1e-10?1/TiltVariance:0;
            double independent=Spread-TiltCross*TiltCross*inverse;
            double variance=edge.Variance-tilt*tilt*inverse;
            if(independent<1e-10||variance<1e-10)return baseline;
            double cross=(front?FrontCross:BackCross)-tilt*TiltCross*inverse;
            double slope=cross/(independent+Ridge);
            // Retain a margin for the unexplained width. Shrink the pitch
            // coefficient for nearly level postures, as in WingPosture.
            double residual=Math.Max(0,variance-slope*(2*cross-slope*independent));
            double dx=x-Mean-dp*TiltCross/(TiltVariance+1);
            double centre=edge.Mean+dp*tilt/(TiltVariance+1)+slope*dx;
            double bound=Math.Min(4,Math.Max(0,centre+Math.Sqrt(residual)));
            double fit=Math.Min(1,2*cross*slope/variance);
            double inside=AviaryGeometry.Smooth(0,.08,Math.Min(x-Low,High-x));
            // Stay inside the measured angles and fade out before a
            // new angle/pitch combination can extrapolate the fit.
            double distance=dp*dp/(TiltVariance+1)+dx*dx/(independent+Ridge);
            support=inside*fit*(1-AviaryGeometry.Smooth(4,9,distance));
            return baseline+support*(bound-baseline);
        }
        internal double Adjustment(bool front,double x,double pitch,double baseline,out double support){
            double trust=(front?Front:Back).Trust;
            if(trust<=0){support=0;return 0;}
            double fit=Estimate(front,x,pitch,baseline,out support);
            support*=trust;
            return trust*(fit-baseline);
        }
        internal void Predict(ref WingTurn.Sample item,double front,double back){
            double x=Math.Sqrt(item.Exposure);
            item.PriorFront=front;item.PriorBack=back;
            double support;
            item.FitFront=Estimate(true,x,item.Pitch,front,out support);
            item.FitBack=Estimate(false,x,item.Pitch,back,out support);
        }
        static double Update(StrokeExtent edge,double cross,double dx,double value,double weight,double gain,
            double baseline,double proposal){
            double next=(1-gain)*(cross+gain*dx*(value-edge.Mean));
            edge.Learn(value,weight,proposal!=baseline?(double?)baseline:null,proposal);
            return next;
        }
        internal void Learn(WingTurn.Sample item){
            double x=Math.Sqrt(item.Exposure),dx=x-Mean,w=item.Credit,gain=w/(Front.Mass+w);
            if(Front.Mass==0)Low=High=x;
            Low=Math.Min(Low,x);High=Math.Max(High,x);
            double dp=item.Pitch-Pitch;
            FrontTilt=(1-gain)*(FrontTilt+gain*dp*(item.ActualFront-Front.Mean));
            BackTilt=(1-gain)*(BackTilt+gain*dp*(item.ActualBack-Back.Mean));
            TiltCross=(1-gain)*(TiltCross+gain*dp*dx);
            TiltVariance=(1-gain)*(TiltVariance+gain*dp*dp);
            Pitch+=gain*dp;
            FrontCross=Update(Front,FrontCross,dx,item.ActualFront,w,gain,item.PriorFront,item.FitFront);
            BackCross=Update(Back,BackCross,dx,item.ActualBack,w,gain,item.PriorBack,item.FitBack);
            Spread=(1-gain)*(Spread+gain*dx*dx);
            Mean+=gain*dx;
        }
        bool ValidEdge(StrokeExtent edge,double cross,double tilt){
            // Pairwise covariance bounds do not guarantee that the three
            // quantities could have been measured together.
            double determinant=(Spread*TiltVariance-TiltCross*TiltCross)*edge.Variance
                +2*cross*tilt*TiltCross-cross*cross*TiltVariance-tilt*tilt*Spread;
            return cross*cross<=Spread*edge.Variance+1e-10&&
                tilt*tilt<=TiltVariance*edge.Variance+1e-9&&determinant>=-1e-8;
        }
        internal bool Valid(double mass,double peak){
            return Front!=null&&Back!=null&&Front.Valid()&&Back.Valid()&&
                Front.Mass==Back.Mass&&Front.Mass<=mass+1e-10&&
                (Front.Mass==12||Math.Max(Front.Checks,Back.Checks)<=Math.Max(0,Front.Mass-3)/12+1e-10)&&
                WingPosture.Measured(Pitch)&&TiltVariance>=0&&TiltVariance<=8100-Pitch*Pitch+1e-9&&
                TiltCross*TiltCross<=TiltVariance*Spread+1e-10&&
                Low>0&&Low<=High&&Low<=Mean+1e-10&&Mean<=High+1e-10&&High<=Math.Sqrt(peak)+1e-10&&
                Spread>=0&&Spread<=(High-Mean)*(Mean-Low)+1e-10&&
                ValidEdge(Front,FrontCross,FrontTilt)&&ValidEdge(Back,BackCross,BackTilt);
        }
    }

    // A turn presents more of the span to the projection plane. Learn the
    // remaining error of the phase and pitch estimate, separately for the
    // two edges. A yaw alone does not establish any extra clearance.
    public sealed class WingTurn
    {
        [XmlAttribute] public double Power,FrontSum,BackSum,Peak;
        public WingTurnContrast Contrast;
        public WingBearing Bearing;
        public StrokeExtent Front=new StrokeExtent(),Back=new StrokeExtent();
        internal static double Exposure(double yaw){
            if(!(Math.Abs(yaw)<BirdMotion.FlightYaw))return 0;
            double loss=1-Math.Sin(Math.Abs(yaw)*Math.PI/180)/Math.Sin(BirdMotion.FlightYaw*Math.PI/180);
            return loss>1e-5?loss*loss:0;
        }
        double Extra(double sum,double exposure){
            // Do not extrapolate into a more frontal pose than observed.
            return Math.Max(0,sum/(Power+.25))*Math.Min(exposure,Peak);
        }
        internal struct Sample {
            internal double Strength,Exposure,ExpectedFront,ExpectedBack,ActualFront,ActualBack,Credit;
            internal double? TurnFront,TurnBack;
            internal double BaseFront,BaseBack,ProposalFront,ProposalBack;
            internal double Pitch,PriorFront,PriorBack,FitFront,FitBack;
        }
        // A sample just before the wrap can wait while an earlier turn
        // is learned. Freeze both predictions and their eligibility now.
        internal void Predict(ref Sample item){
            if(Bearing!=null)Bearing.Predict(ref item,item.ExpectedFront+Allowance(true,item.Exposure),
                item.ExpectedBack+Allowance(false,item.Exposure));
            if(Front.Mass<1)return;
            item.TurnFront=item.ExpectedFront+Extra(FrontSum,item.Exposure);
            item.TurnBack=item.ExpectedBack+Extra(BackSum,item.Exposure);
            if(Contrast!=null)Contrast.Predict(ref item,Front.Trust*Extra(FrontSum,item.Exposure),
                Back.Trust*Extra(BackSum,item.Exposure));
        }
        internal void Learn(Sample item){
            double weight=item.Credit,exposure=item.Exposure;
            if(Bearing==null)Bearing=new WingBearing();
            Bearing.Learn(item);
            if(Contrast==null)Contrast=new WingTurnContrast();
            Contrast.Learn(item);
            Front.Learn(item.ActualFront,weight,item.TurnFront.HasValue?(double?)item.ExpectedFront:null,item.TurnFront);
            Back.Learn(item.ActualBack,weight,item.TurnBack.HasValue?(double?)item.ExpectedBack:null,item.TurnBack);
            double keep=1-weight/12;
            FrontSum=keep*FrontSum+weight*exposure*(item.ActualFront-item.ExpectedFront);
            BackSum=keep*BackSum+weight*exposure*(item.ActualBack-item.ExpectedBack);
            Power=keep*Power+weight*exposure*exposure;
            Peak=Math.Max(Peak,exposure);
        }
        internal double Allowance(bool front,double exposure){
            var edge=front?Front:Back;
            double baseline=edge.Trust*Extra(front?FrontSum:BackSum,exposure);
            return Contrast==null?baseline:Contrast.Allowance(front,exposure,baseline);
        }
        internal bool Valid(){
            return Front!=null&&Back!=null&&Front.Valid()&&Back.Valid()&&
                Front.Mass==Back.Mass&&Front.Checks==Back.Checks&&Front.Squares==Back.Squares&&
                Peak>0&&Peak<=1&&Power>0&&Power<=Front.Mass*Peak*Peak+1e-10&&
                FrontSum*FrontSum<=16*Power*Front.Mass+1e-9&&BackSum*BackSum<=16*Power*Back.Mass+1e-9&&
                (Bearing==null||Bearing.Valid(Front.Mass,Peak))&&
                (Contrast==null||Contrast.Valid(Front.Mass,Peak));
        }
    }

    // Short-term evidence of a change in the free stroke. Each edge and
    // phase has its own signed errors, separately for two measured flights.
    // Only the resulting profile is persistent, never an unfinished flight.
    internal sealed class StrokeBias
    {
        double[] previous=new double[32],current=new double[32];
        bool pending;
        internal void Clear(){
            Array.Clear(previous,0,previous.Length);
            Array.Clear(current,0,current.Length);
            pending=false;
        }
        internal void EndFlight(){
            if(!pending)return;
            var old=previous;previous=current;current=old;
            Array.Clear(current,0,current.Length);
            pending=false;
        }
        internal double Retention(int slot,StrokeExtent cell,double value,double weight){
            pending=true;
            if(cell.Mass<1)return 1;
            // Fix the gain before the new error enters the trace. One full
            // crossing can move an empty trace by at most a third. Neither
            // one crossing nor arbitrarily many in one flight can suffice.
            double agreement=Life.Unit(3*previous[slot]*current[slot]-1);
            double error=(value-cell.Mean)/Math.Sqrt(cell.Variance+.02*.02);
            current[slot]+=weight/3*(Math.Max(-1,Math.Min(1,error))-current[slot]);
            // Keep at least three observations of a mature profile.
            return cell.Mass<=3?1:Math.Max(3/cell.Mass,1/(1+3*agreement));
        }
    }

    // Receptive fields for the two wings over one periodic motor command.
    // Distances are expressed in standing body heights relative to the grip.
    public sealed class WingSpanMemory
    {
        public double[] Ahead=new double[8],Behind=new double[8],Evidence=new double[8];
        const double InitialMargin=.12;
        public double[] AheadVariance=new double[8],BehindVariance=new double[8];
        public StrokeExtent[] Profile,Midpoints;
        public WingPosture[] Postures;
        public WingTurn[] Turn;

        public WingSpanMemory(){
            // Older saves contain mean reach only. Until another free stroke is
            // sampled, keep the same uncertainty used by their clearance model.
            for(int i=0;i<AheadVariance.Length;i++){
                AheadVariance[i]=InitialMargin*InitialMargin;
                BehindVariance[i]=InitialMargin*InitialMargin;
            }
        }

        static void UpdateReach(double sample,double gain,ref double mean,ref double variance){
            double error=sample-mean;
            variance=(1-gain)*(variance+gain*error*error);
            mean+=gain*error;
        }

        internal const double MaximumReach=4;
        internal static bool ValidReach(double front,double back){
            return front>=0&&front<=MaximumReach&&back>=0&&back<=MaximumReach;
        }
        internal void Learn(int i,double front,double back,double rate){
            if(!ValidReach(front,back)||!(rate>0)||!SensoryTrace.Finite(rate))return;
            double input=Math.Min(1,rate),mass=Math.Min(12,Evidence[i])+input;
            double gain=input/mass;
            UpdateReach(front,gain,ref Ahead[i],ref AheadVariance[i]);
            UpdateReach(back,gain,ref Behind[i],ref BehindVariance[i]);
            Evidence[i]=Math.Min(12,mass);
        }
        // Freeze the coarser prediction before either bracketing pose
        // can train it. Keep the measured scatter for the clearance readout.
        internal void Snapshot(double?[] reference,bool midpoint=false){
            for(int k=0;k<8;k++){
                // The four original centres are half a coarse cell from
                // the origin. Wrap the first interval from cell 3 to 0.
                double cells=.5*k+(midpoint?-.25:-.5);
                int low=(int)Math.Floor(cells),lo=(low+4)%4,hi=(lo+1)%4;
                double mix=cells-low;
                for(int edge=0;edge<2;edge++){
                    int slot=k+8*edge;
                    var w=edge==0?Ahead:Behind;
                    double reach=0;
                    for(int i=0;i<=4;i+=4){
                        double a=Evidence[lo+i]*(1-mix),b=Evidence[hi+i]*mix;
                        if(a+b<=0){reach=-1;break;}
                        reach=Math.Max(reach,(a*w[lo+i]+b*w[hi+i])/(a+b));
                    }
                    reference[slot]=null;
                    if(reach<0)continue;
                    if(midpoint&&Profile!=null){
                        var first=Profile[slot];var second=Profile[8*edge+(k+1)%8];
                        reach+=.5*(CentreCorrection(first,reach)+CentreCorrection(second,reach));
                    }
                    reference[slot]=reach;
                }
            }
        }
        static double CentreCorrection(StrokeExtent cell,double prior){
            return cell==null?0:cell.Trust*(cell.Mean-prior);
        }
        internal void LearnProfile(int phase,double front,double back,double rate,double?[] reference,StrokeBias bias,
            bool midpoint,double pitch){
            if(!ValidReach(front,back)||!(rate>0)||!SensoryTrace.Finite(rate))return;
            if(midpoint&&Midpoints==null)Midpoints=new StrokeExtent[16];
            if(!midpoint&&Profile==null)Profile=new StrokeExtent[16];
            var cells=midpoint?Midpoints:Profile;
            double weight=Math.Min(1,rate);
            for(int edge=0;edge<2;edge++){
                int slot=phase+8*edge;
                if(cells[slot]==null)cells[slot]=new StrokeExtent();
                double value=edge==0?front:back;
                double retention=bias.Retention((midpoint?16:0)+slot,cells[slot],value,weight);
                cells[slot].Learn(value,weight,reference[slot],retention:retention);
            }
            if(WingPosture.Measured(pitch)){
                int slot=2*phase+(midpoint?1:0);
                if(Postures==null)Postures=new WingPosture[16];
                if(Postures[slot]==null)Postures[slot]=new WingPosture();
                Postures[slot].Learn(pitch,front,back,weight);
            }
        }
        double Estimate(double[] weights,double[] variance,int wing,double phase,double prior){
            double cells=4*(phase-Math.Floor(phase))-.5;
            int k=(int)Math.Floor(cells);double mix=cells-k;
            int lo=4*wing+((k+4)%4),hi=4*wing+((k+5)%4);
            double a=Evidence[lo]*(1-mix),b=Evidence[hi]*mix;
            double mass=1+a+b;
            double reach=a*weights[lo]+b*weights[hi],scatter=a*variance[lo]+b*variance[hi];
            return (prior+reach)/mass+Math.Sqrt((InitialMargin*InitialMargin+scatter)/mass);
        }
        static double Correction(StrokeExtent cell,double prior,double coarse){
            if(cell==null)return 0;
            double n=cell.Mass;
            double refined=(prior+n*cell.Mean)/(1+n)+Math.Sqrt((InitialMargin*InitialMargin+n*cell.Variance)/(1+n));
            return cell.Trust*(refined-coarse);
        }
        static double PostureCorrection(WingPosture cell,bool front,double pitch,double prior,double coarse){
            if(cell==null)return 0;
            var edge=front?cell.Front:cell.Back;
            double trust=edge.Trust;
            if(trust<=0)return 0;
            double centre,variance,n=edge.Mass,cross=front?cell.FrontCross:cell.BackCross;
            double scale=cell.Spread+1,delta=pitch-cell.Pitch;
            if(edge.Variance<=0)return 0;
            // Below half the explained variance, fade the calibration.
            // Outside the supported angle range revert to the phase estimate.
            trust*=Math.Min(1,2*cross*cross/(scale*edge.Variance));
            if(delta*delta>4*scale)trust*=4*scale/(delta*delta);
            cell.Estimate(edge,cross,pitch,out centre,out variance);
            double reach=(prior+n*centre)/(1+n)+Math.Sqrt((InitialMargin*InitialMargin+n*variance)/(1+n));
            return trust*(Math.Min(4,reach)-coarse);
        }
        double PhaseReach(double[] weights,double[] variance,double phase,double prior,double pitch){
            double cyclic=Math.Max(Estimate(weights,variance,0,phase,prior),Estimate(weights,variance,1,phase,prior));
            if(Profile!=null||Midpoints!=null){
                int offset=weights==Ahead?0:8;
                double x=8*(phase-Math.Floor(phase));int lo=(int)Math.Floor(x)%8;
                double t=x-Math.Floor(x);
                if(Profile!=null){
                    double first=Correction(Profile[offset+lo],prior,cyclic);
                    cyclic+=t==0?first:AviaryGeometry.Mix(first,Correction(Profile[offset+(lo+1)%8],prior,cyclic),t);
                }
                // Zero correction and zero slope at each old sample.
                // The blend also has no corner at the new centre.
                if(t>0&&Midpoints!=null)cyclic+=AviaryGeometry.Smooth(0,1,1-Math.Abs(2*t-1))*
                    Correction(Midpoints[offset+lo],prior,cyclic);
            }
            if(Postures!=null&&WingPosture.Measured(pitch)){
                double x=16*(phase-Math.Floor(phase));int lo=(int)Math.Floor(x)%16;
                double first=PostureCorrection(Postures[lo],weights==Ahead,pitch,prior,cyclic);
                cyclic+=x==Math.Floor(x)?first:AviaryGeometry.Mix(first,
                    PostureCorrection(Postures[(lo+1)%16],weights==Ahead,pitch,prior,cyclic),x-Math.Floor(x));
            }
            return cyclic;
        }
        // Uniform, periodic Hermite interpolation. The two arcs at a
        // measured phase share a slope, including at the end of the beat.
        // Stop at a reversal. Otherwise the harmonic mean limits the
        // slope to twice the smaller change, so no new peak is invented.
        static double Slope(double a,double b){
            return a*b<=0?0:2*a*b/(a+b);
        }
        static double Arc(double before,double a,double b,double after,double t){
            double change=b-a,exit=Slope(a-before,change),entry=Slope(change,after-b);
            return a+t*(exit+t*(3*change-2*exit-entry+t*(exit+entry-2*change)));
        }
        static double CurveSupport(double before,double a,double b,double after){
            // One isolated pass cannot establish a slope. Fade in as the
            // least observed of the four phases accumulates evidence.
            return AviaryGeometry.Smooth(1,4,Math.Min(Math.Min(before,a),Math.Min(b,after)));
        }
        double PhaseMass(int index){
            var cell=((index&1)==0?Profile:Midpoints)[(index&15)/2];
            return cell==null?0:cell.Mass;
        }
        double ProjectedReach(double[] weights,double[] variance,double phase,double prior,double pitch){
            double x=16*(phase-Math.Floor(phase));int k=(int)x;
            double t=x-k;
            // Only interpolate a well-sampled neighbourhood. The two edges
            // have equal exposure. An old or missing midpoint cannot turn a
            // coarse estimate into evidence for a new curvature.
            double support=t==0||Profile==null||Midpoints==null?0:
                CurveSupport(PhaseMass(k-1),PhaseMass(k),PhaseMass(k+1),PhaseMass(k+2));
            double cyclic;
            if(support>0){
                double curve=Arc(PhaseReach(weights,variance,(k-1)/16.0,prior,pitch),
                    PhaseReach(weights,variance,k/16.0,prior,pitch),
                    PhaseReach(weights,variance,(k+1)/16.0,prior,pitch),
                    PhaseReach(weights,variance,(k+2)/16.0,prior,pitch),t);
                cyclic=support>=1?curve:AviaryGeometry.Mix(PhaseReach(weights,variance,phase,prior,pitch),curve,support);
            }else cyclic=PhaseReach(weights,variance,phase,prior,pitch);
            return cyclic;
        }
        internal double Forecast(bool front,double phase,double prior,double pitch){
            return front?ProjectedReach(Ahead,AheadVariance,phase,prior,pitch):
                ProjectedReach(Behind,BehindVariance,phase,prior,pitch);
        }
        double Turning(bool front,double phase,double exposure){
            double x=8*(phase-Math.Floor(phase));int k=(int)Math.Floor(x);
            var a=Turn[k%8];var b=Turn[(k+1)%8];
            double left=a==null?0:a.Allowance(front,exposure),right=b==null?0:b.Allowance(front,exposure);
            double linear=AviaryGeometry.Mix(left,right,x-k);
            var before=Turn[(k+7)%8];var after=Turn[(k+2)%8];
            if(x==k||a==null||b==null||before==null||after==null)return linear;
            double support=CurveSupport(before.Front.Mass,a.Front.Mass,b.Front.Mass,after.Front.Mass);
            if(support<=0)return linear;
            return AviaryGeometry.Mix(linear,Arc(before.Allowance(front,exposure),left,right,
                after.Allowance(front,exposure),x-k),support);
        }
        double BearingAt(int slot,bool front,double loss,double pitch,double baseline,out double support){
            var cell=Turn[slot&7];
            if(cell==null||cell.Bearing==null){support=0;return 0;}
            return cell.Bearing.Adjustment(front,loss,pitch,baseline,out support);
        }
        double BearingAdjustment(bool front,double phase,double exposure,double pitch,double baseline){
            double x=8*(phase-Math.Floor(phase)),loss=Math.Sqrt(exposure);
            int k=(int)x;
            double t=x-k,left,right;
            double lo=BearingAt(k,front,loss,pitch,baseline,out left);
            if(t==0)return lo;
            double hi=BearingAt(k+1,front,loss,pitch,baseline,out right);
            double result=AviaryGeometry.Mix(lo,hi,AviaryGeometry.Smooth(0,1,t));
            double shared=Math.Min(left,right);
            if(shared<=0||lo==hi)return result;
            // Each knot has one slope on both sides, including the wrap.
            // Compare all three predictions at this same posture and baseline.
            // If one lacks evidence, keep the old zero slope at that knot.
            double previous,next;
            double before=BearingAt(k-1,front,loss,pitch,baseline,out previous);
            double after=BearingAt(k+2,front,loss,pitch,baseline,out next);
            if(previous<=0&&next<=0)return result;
            // A fragment with just three neighbouring observations may
            // end at an interrupted stroke. Only carry a slope if the knot
            // belongs to a fully bracketed interval on at least one side.
            double outerLeft,outerRight;
            BearingAt(k-2,front,loss,pitch,baseline,out outerLeft);
            BearingAt(k+3,front,loss,pitch,baseline,out outerRight);
            double startWeight=Math.Min(Math.Min(shared,previous),Math.Max(outerLeft,next));
            double endWeight=Math.Min(Math.Min(shared,next),Math.Max(previous,outerRight));
            double start=startWeight*Slope(lo-before,hi-lo);
            double end=endWeight*Slope(hi-lo,after-hi);
            return result+t*(1-t)*((1-t)*start-t*end);
        }
        // The current pose still sets the minimum clearance. At a flank,
        // a momentarily folded wrist cannot stand in for the whole beat.
        // Query the stored phases at the same attitude and landing blend.
        internal double StrokeReserve(Rect folded,Rect prior,bool left,double settling,double pitch,double yaw,Rect current){
            if(settling>=1)return 0;
            double reserve=0,most=0,least=double.PositiveInfinity;
            for(int i=0;i<16;i++){
                var samples=(i&1)==0?Profile:Midpoints;
                double mass=samples==null||samples[i/2]==null?0:samples[i/2].Mass;
                // The four coarse centres lie at 1/8, 3/8, 5/8 and 7/8.
                // Each fine observation already required two free wings.
                // Coarse and fine readings of one pass share one vote.
                if((i&3)==2){
                    mass=Math.Max(mass,Math.Min(Evidence[i/4],Evidence[4+i/4]));
                    most=Math.Max(most,mass);least=Math.Min(least,mass);
                }
                if(mass<=1)continue;
                var extent=Envelope(folded,prior,left,i/16.0,settling,pitch,yaw);
                double extra=left?current.Left-extent.Left:extent.Right-current.Right;
                reserve=Math.Max(reserve,AviaryGeometry.Smooth(1,2,mass)*extra);
            }
            // If part of the beat is missing, keep the original clearance
            // there until both wings have actually been sampled. A lone
            // measurement elsewhere cannot enable this allowance.
            double missing=AviaryGeometry.Smooth(1,2,most)*(1-AviaryGeometry.Smooth(0,1,least));
            if(missing>0){
                var held=Envelope(folded,prior,left,0,1);
                reserve=Math.Max(reserve,missing*(left?current.Left-held.Left:held.Right-current.Right));
            }
            return reserve;
        }
        internal Rect Envelope(Rect folded,Rect prior,bool left,double phase,double settling,double pitch=double.NaN,
            double yaw=double.NaN){
            double h=folded.Height;
            if(!(h>0))return prior;
            double a=(left?-prior.Left:prior.Right)/h,b=(left?prior.Right:-prior.Left)/h;
            // Only the free stroke is angle-conditioned. Fade its contribution
            // once, keeping the held landing silhouette and its margin intact.
            double freeFront=settling>=1?a+InitialMargin:Forecast(true,phase,a,pitch);
            double freeBack=settling>=1?b+InitialMargin:Forecast(false,phase,b,pitch);
            double front=h*AviaryGeometry.Mix(freeFront,a+InitialMargin,settling);
            double back=h*AviaryGeometry.Mix(freeBack,b+InitialMargin,settling);
            double exposure=WingTurn.Exposure(yaw);
            if(Turn!=null&&exposure>0&&settling<1){
                // The torso can still face away from the destination.
                // Exchange its two edges continuously at the frontal view.
                double forward=Turning(true,phase,exposure),aft=Turning(false,phase,exposure);
                double bearing=(left?-1:1)*Math.Sin(yaw*Math.PI/180);
                double align=AviaryGeometry.Smooth(-.125,.125,bearing);
                double f=AviaryGeometry.Mix(aft,forward,align),r=AviaryGeometry.Mix(forward,aft,align);
                // Learned front and back follow the body, not the route.
                // Keep the original margins across an unresolved reversal.
                if(bearing>0&&WingPosture.Measured(pitch)){
                    double factor=AviaryGeometry.Smooth(0,.125,bearing);
                    f+=factor*BearingAdjustment(true,phase,exposure,pitch,freeFront+forward);
                    r+=factor*BearingAdjustment(false,phase,exposure,pitch,freeBack+aft);
                }
                front+=Math.Min(Math.Max(0,4*h-front),h*(1-settling)*f);
                back+=Math.Min(Math.Max(0,4*h-back),h*(1-settling)*r);
            }
            double x=Math.Min(folded.Left,left?-front:-back),right=Math.Max(folded.Right,left?back:front);
            return new Rect(x,folded.Top,right-x,h);
        }
        static bool ValidProfile(StrokeExtent[] cells){
            if(cells==null)return true;
            if(cells.Length!=16)return false;
            for(int i=0;i<8;i++){
                var a=cells[i];var b=cells[i+8];
                if(a==null?b!=null:b==null||!a.Valid()||!b.Valid()||a.Mass!=b.Mass||
                    a.Checks!=b.Checks||a.Squares!=b.Squares)return false;
            }
            return true;
        }
        internal bool Valid(){
            if(!ValidProfile(Profile)||!ValidProfile(Midpoints))return false;
            if(Turn!=null){
                if(Turn.Length!=8)return false;
                foreach(var cell in Turn)if(cell!=null&&!cell.Valid())return false;
            }
            if(Postures!=null){
                if(Postures.Length!=16)return false;
                for(int i=0;i<16;i++){
                    if(Postures[i]==null)continue;
                    var cells=i%2==0?Profile:Midpoints;
                    if(cells==null||cells[i/2]==null||!Postures[i].Valid(cells[i/2].Mass))return false;
                }
            }
            if(Ahead==null||Behind==null||Evidence==null||Ahead.Length!=8||Behind.Length!=8||Evidence.Length!=8)return false;
            if(AheadVariance==null||BehindVariance==null||AheadVariance.Length!=8||BehindVariance.Length!=8)return false;
            for(int i=0;i<8;i++)if(!(Ahead[i]>=0&&Ahead[i]<=4&&Behind[i]>=0&&Behind[i]<=4&&
                AheadVariance[i]>=0&&AheadVariance[i]<=16&&BehindVariance[i]>=0&&BehindVariance[i]<=16&&
                Evidence[i]>=0&&Evidence[i]<=12&&(Evidence[i]>0||Ahead[i]==0&&Behind[i]==0)))return false;
            return true;
        }
    }

    // Sample at fixed phases of the stroke. Repainting the same pose or
    // restarting a render session cannot create another proprioceptive sample.
    internal sealed class WingSpanTrace
    {
        // Delivery order and the age of the last physical pose are separate.
        // Repainting a stationary wing must not renew an interpolation endpoint.
        const double EndpointGap=.18;
        const double MaximumSpan=.45;
        // A span subtracts two accumulated readings. Their absolute error
        // grows with the turn count, even for the same pair of wing poses.
        // Cap the allowance at a billionth of a turn even on long traces.
        static double SpanError(double turns){
            return Math.Min(1e-9,2*2.220446049250313e-16*Math.Max(1,turns));
        }
        double at=double.NegativeInfinity,poseAt=double.NegativeInfinity;
        double phase=double.NegativeInfinity,priorPitch=double.NaN;
        int free;
        bool facingLeft;
        readonly Wing[] wings={new Wing(),new Wing()};
        readonly double?[] reference=new double?[16],midpointReference=new double?[16];
        // Same phase in memory, different physical crossings in this beat.
        // Slot 8 competes with slot 0 of the next beat only.
        readonly WingTurn.Sample[] samples=new WingTurn.Sample[9];
        readonly StrokeBias bias=new StrokeBias();
        WingSpanMemory owner;
        double lastTurn=double.NegativeInfinity;
        internal void Clear(){
            at=poseAt=phase=lastTurn=double.NegativeInfinity;free=0;owner=null;bias.Clear();
            wings[0].Reset();wings[1].Reset();
            Array.Clear(samples,0,samples.Length);
        }
        void Commit(int index,WingTurn.Sample item){
            if(item.Strength<=0)return;
            if(owner.Turn==null)owner.Turn=new WingTurn[8];
            if(owner.Turn[index]==null)owner.Turn[index]=new WingTurn();
            owner.Turn[index].Learn(item);
        }
        void FinishTurn(bool adjacent){
            // Carry the entire sample, including the predictions made before
            // this update. A gap or a landing closes both ends of the beat.
            var next=samples[8];
            for(int i=0;i<8;i++)Commit(i,samples[i]);
            Array.Clear(samples,0,samples.Length);
            if(adjacent)samples[0]=next;
            else Commit(0,next);
        }
        // Only direct measurements of both free wings compete. Neither
        // a repeated pose nor a rewind starts another physical stroke.
        void TurnSample(WingSpanMemory memory,double turns,double pitch,double yaw,double weight,
            double frontPrior,double backPrior){
            if(turns<=lastTurn)return;
            double cycle=Math.Floor(turns),beat=Math.Floor(lastTurn);
            if(beat>=0&&cycle>beat)FinishTurn(cycle==beat+1);
            lastTurn=turns;
            double exposure=WingTurn.Exposure(yaw);
            if(exposure==0||!WingPosture.Measured(pitch)||!WingSpanMemory.ValidReach(frontPrior,backPrior))return;
            double a=memory.Forecast(true,turns,frontPrior,pitch),b=memory.Forecast(false,turns,backPrior,pitch);
            if(!WingSpanMemory.ValidReach(a,b))return;
            double x=(turns-cycle)*8;
            // Two rounded turn readings, each scaled to eight phase cells.
            // Keep the earlier capture when their supports tie numerically.
            double roundoff=2*8*2.220446049250313e-16*Math.Max(1,turns);
            for(int k=(int)Math.Floor(x);k<x+1;k++){
                double strength=(1-Math.Abs(x-k))*Math.Sqrt(exposure);
                if(strength*weight<1e-10)continue;
                double best=samples[k].Strength;
                if(best>0&&strength-best<=roundoff)continue;
                samples[k]=new WingTurn.Sample{Pitch=pitch,Strength=strength,Exposure=exposure,
                    ExpectedFront=a,ExpectedBack=b,
                    ActualFront=Math.Max(wings[0].Front,wings[1].Front),
                    ActualBack=Math.Max(wings[0].Back,wings[1].Back),
                    Credit=Math.Min(1,weight)*strength};
                var cell=memory.Turn==null?null:memory.Turn[k%8];
                if(cell!=null)cell.Predict(ref samples[k]);
            }
        }
        internal void Interrupt(double now,bool ended=false){
            // A measured interruption separates strokes even if old poses
            // arrive later. Clear() also resets the clock for a new session.
            if(!SensoryTrace.Finite(now)||now<at)return;
            // A blocked wing, dropped frame or pause interrupts interpolation
            // but cannot corroborate a change in a separate flight.
            if(ended){
                // No later pose can improve a measured final partial beat.
                if(lastTurn>=0)FinishTurn(false);
                phase=lastTurn=double.NegativeInfinity;
                wings[0].Reset();wings[1].Reset();
                bias.EndFlight();
            }
            at=now;free=0;
        }
        // A cell spans a quarter turn. Samples in its central half have full
        // weight; beyond its edges they carry no information about this phase.
        static double PhaseSupport(double distance){
            return Math.Max(0,Math.Min(1,2-16*distance));
        }
        // Track the signed position of the same feather band across poses.
        // Clipping at the body axis before interpolation creates early reach
        // when a band crosses from one side of the grip to the other.
        struct Band
        {
            internal double Next;
            double from,to,step,slope,bend,curve;
            internal void Observe(double span,double error){
                from=to;to=Next;curve=0;
                if(!(span>0&&span<.125-error)){step=bend=0;return;}
                double velocity=(to-from)/span;
                double next=0;
                // The interval ratio is inclusive. The comparison
                // subtracts one measured step from three times the other.
                if(step>0&&span<=3*step+4*error&&step<=3*span+4*error){
                    // The preceding three views predict the new endpoint.
                    // Compare their quadratic prediction with constant
                    // velocity. Both errors share the factor span*(step+span).
                    next=(velocity-slope)/(step+span);
                    double miss=Math.Abs(next-bend);
                    if(miss<.5*Math.Abs(next)){
                        double trust=1-AviaryGeometry.Smooth(0,.5,miss/Math.Abs(next));
                        curve=next*span*span*trust*PhaseSupport(Math.Max(span,step));
                        // The quadratic's middle control is (from+to-curve)/2.
                        // Bound the entire segment, not individual samples.
                        double sum=from+to;
                        curve=Math.Max(sum-2*WingSpanMemory.MaximumReach,Math.Min(sum+2*WingSpanMemory.MaximumReach,curve));
                    }
                }
                step=span;slope=velocity;bend=next;
            }
            internal double At(double t){
                if(t<=0)return from;
                if(t>=1)return to;
                double linear=AviaryGeometry.Mix(from,to,t);
                return linear-t*(1-t)*curve;
            }
        }
        // The wing's leading and trailing limits can move from one mesh
        // band to another. Evaluate the bands at one instant and give
        // the resulting outline a single vote, regardless of band count.
        sealed class Wing
        {
            readonly Band[] front=new Band[3],back=new Band[3];
            internal double Front,Back;
            int mask,nextMask;
            internal bool Read(Rect[] parts,int first,double axis,double height,bool left){
                nextMask=0;Front=Back=0;
                for(int i=0;i<front.Length;i++){
                    var box=parts[first+i];
                    if(box.IsEmpty)continue;
                    double l=(axis-box.Left)/height,r=(box.Right-axis)/height;
                    if(!WingSpanMemory.ValidReach(Math.Abs(l),Math.Abs(r)))return false;
                    front[i].Next=left?l:r;back[i].Next=left?r:l;
                    Front=Math.Max(Front,front[i].Next);Back=Math.Max(Back,back[i].Next);
                    nextMask|=1<<i;
                }
                // A missing band cannot establish that this wing got shorter.
                return nextMask!=0&&(nextMask&mask)==mask;
            }
            internal bool SameBands {get{return nextMask==mask;}}
            internal void Reset(){mask=0;}
            internal void Observe(double span,double error){
                mask=nextMask;
                for(int i=0;i<front.Length;i++){
                    if((mask&(1<<i))==0)continue;
                    front[i].Observe(span,error);back[i].Observe(span,error);
                }
            }
            internal double At(bool ahead,double t){
                var edge=ahead?front:back;
                double reach=0;
                for(int i=0;i<edge.Length;i++)
                    if((mask&(1<<i))!=0)reach=Math.Max(reach,edge[i].At(t));
                return Math.Min(WingSpanMemory.MaximumReach,reach);
            }
        }
        double Widest(bool ahead,double t){
            return Math.Max(wings[0].At(ahead,t),wings[1].At(ahead,t));
        }
        double Extent(bool ahead,double fraction,double nearest,double direct){
            // Compare simultaneous positions first. Keep the direct
            // reading separate if one endpoint has faded out.
            if(direct>=1)return Widest(ahead,nearest);
            double paired=Widest(ahead,fraction);
            return direct<=0?paired:AviaryGeometry.Mix(paired,Widest(ahead,nearest),direct);
        }
        void Crossings(WingSpanMemory memory,double start,double end,double rate,bool midpoint,double pitch){
            double offset=midpoint?.5:0,scale=midpoint?2:1;
            for(int k=(int)Math.Floor(8*start-offset)+1;k+offset<=8*end;k++){
                double centre=(k+offset)*.125;
                double early=scale*(centre-start),late=scale*(end-centre);
                // Fade the distant endpoint out over the outer half of a
                // phase cell. Both estimates describe one crossing, so pool
                // their credit before updating either edge or the posture.
                const double halfCell=1.0/16;
                double far=Math.Max(early,late),span=scale*(end-start);
                double fade=AviaryGeometry.Smooth(halfCell,2*halfCell,far);
                double single=fade*PhaseSupport(2*Math.Min(early,late))*far/span;
                double pair=0;
                if(fade<1){
                    // Interpolation error on a curved stroke scales with the
                    // product of distances. Keep full credit at the centre.
                    double gap=early*late,uncertainty=gap/(halfCell*halfCell);
                    pair=(1-fade)*(1-64*gap)/(1+uncertainty*uncertainty);
                }
                double weight=pair+single;
                if(weight<=0)continue;
                double nearest=early<late?0:1,fraction=early/span,direct=single/weight;
                double mix=(pair*fraction+single*nearest)/weight;
                // A missing angle at the unused end must not erase a direct
                // measurement. A true interpolation still needs both angles.
                double angle=pair==0||early==0||late==0
                    ?(early<late?priorPitch:pitch):AviaryGeometry.Mix(priorPitch,pitch,mix);
                double a=Extent(true,fraction,nearest,direct);
                double b=Extent(false,fraction,nearest,direct);
                memory.LearnProfile(k%8,a,b,weight*rate,midpoint?midpointReference:reference,bias,midpoint,angle);
            }
        }
        internal void Observe(WingSpanMemory memory,Rect[] parts,Point feet,double height,bool left,
            double now,double turns,int available,double rate,double pitch=double.NaN,
            double yaw=double.NaN,double frontPrior=.90,double backPrior=1.18){
            // Only a new acquisition can advance the two endpoints of a stroke.
            if(double.IsNaN(now)||double.IsInfinity(now)||now<=at)return;
            if(owner!=null&&memory!=owner)Clear();
            owner=memory;
            if(!WingPosture.Measured(pitch))pitch=double.NaN;
            bool recent=CameraTimeline.WithinGap(now,poseAt,EndpointGap);
            if(!(height>0)||!SensoryTrace.Finite(height)||!SensoryTrace.Finite(feet.X)||
                !SensoryTrace.Finite(turns)||turns<0||!(rate>0)||!SensoryTrace.Finite(rate)||
                parts==null||parts.Length!=BodyProjection.PartCount)available=0;
            for(int side=0;side<2;side++){
                if((available&(1<<side))==0)continue;
                int first=side==0?BodyProjection.LeftWing:BodyProjection.RightWing;
                if(!wings[side].Read(parts,first,feet.X,height,left))available&=~(1<<side);
            }
            if((available&3)==0){Interrupt(now);return;}
            // The sixteen phase centres and the ends of their support
            // lie on a 1/32 grid. Resolve only roundoff at these boundaries.
            // A centre belongs to the interval ending there, exactly once.
            double error=SpanError(turns),boundary=Math.Round(32*turns)/32;
            if(Math.Abs(turns-boundary)<=error)turns=boundary;
            // The stroke clock counts complete revolutions. A delayed segment
            // cannot be crossed twice, even if its delivery stamps are new.
            // After a prolonged loss of both anchors a lower phase may start
            // a new segment, never an interpolation across the interruption.
            if(turns==phase||turns<phase&&(free!=0||recent)){
                at=now;
                if(turns==phase)free=left==facingLeft?free&available:0;
                return;
            }
            bool continuous=free!=0&&left==facingLeft&&recent&&turns-phase<=MaximumSpan+error;
            double cycle=Math.Floor(phase);
            double start=continuous?phase-cycle:0,end=continuous?turns-cycle:0;
            for(int side=0;side<2;side++){
                if((available&(1<<side))==0)continue;
                // A newly visible band needs two poses, even if the other
                // wing has been continuously visible.
                if(!wings[side].SameBands)free&=~(1<<side);
                double span=continuous&&(free&(1<<side))!=0?turns-phase:0;
                wings[side].Observe(span,error);
            }
            // Each comparison uses the lower-resolution prediction
            // frozen before the *previous* endpoint entered that memory.
            if((available&3)==3){
                TurnSample(memory,turns,pitch,yaw,rate,frontPrior,backPrior);
                bool both=continuous&&(free&3)==3;
                if(both)Crossings(memory,start,end,rate,true,pitch);
                memory.Snapshot(midpointReference,midpoint:true);
                if(both)Crossings(memory,start,end,rate,false,pitch);
                memory.Snapshot(reference);
            }
            for(int side=0;side<2;side++){
                if((available&(1<<side))==0)continue;
                if(continuous&&(free&(1<<side))!=0){
                    // Attribute only measurements near this cell's centre. Two
                    // frames on either side of a missing peak cannot measure it.
                    int next=(int)Math.Floor(4*start-.5)+1;
                    for(;next+.5<=4*end;next++){
                        double centre=(next+.5)/4,before=centre-start,after=end-centre;
                        double fraction=before/(end-start);
                        double previous=(1-fraction)*PhaseSupport(before),current=fraction*PhaseSupport(after);
                        double measured=previous+current;
                        if(measured<=0)continue;
                        double mix=current/measured;
                        memory.Learn(4*side+(next%4),wings[side].At(true,mix),wings[side].At(false,mix),rate*measured);
                    }
                }
            }
            at=poseAt=now;phase=turns;free=available;facingLeft=left;priorPitch=pitch;
        }
    }
}
