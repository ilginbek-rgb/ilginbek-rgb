using System;
using System.Linq;

namespace Tunek
{
    // The part under the foot can be outside the visual field. Use the
    // visible part of that support nearest fixation as context only.
    // Neither the source tag nor a location enters the association.
    internal struct GripTone
    {
        internal const double Window=.25;
        // Shared regularisation for the two colour contrast channels.
        internal const double Ridge=.0004;
        internal double RedGreen,BlueYellow;
        static readonly int[] Cross={0,-1,1,-SpatialFrame.W,SpatialFrame.W};
        internal static bool ValidPatch(SpatialFrame frame,int k,byte tag){
            return k>=SpatialFrame.W&&k<frame.Source.Length-SpatialFrame.W&&
                k%SpatialFrame.W!=0&&k%SpatialFrame.W!=SpatialFrame.W-1&&
                frame.Source[k]==tag&&SupportRecall.ValidCentre(frame,k,frame.HasMesh);
        }
        // The closest visible edge can be a single pixel. Rank the actual
        // five-cell patches by their retinal centres, also across split runs.
        internal static void Consider(SpatialFrame frame,int k,byte tag,ref int patch,ref double best){
            if(k<0||k==patch)return;
            double x=k%SpatialFrame.W+.5-SpatialFrame.W*.5;
            double y=k/SpatialFrame.W+.5-SpatialFrame.H*.5;
            double distance=x*x+y*y;
            if(distance>best||distance==best&&k>patch||!ValidPatch(frame,k,tag))return;
            patch=k;best=distance;
        }
        internal static bool Read(SpatialFrame frame,DateTime utc,RoomTravel room,FootPose foot,int index,out GripTone tone){
            DateTime meshAt;
            return Read(frame,utc,room,foot,index,out tone,out meshAt);
        }
        internal static bool Read(SpatialFrame frame,DateTime utc,RoomTravel room,FootPose foot,int index,out GripTone tone,out DateTime meshAt){
            tone=default(GripTone);
            meshAt=DateTime.MinValue;
            if(frame==null||!frame.Current(utc)||!CareReading.Recent(utc,frame.At,Window))return false;
            var eyes=frame.Eyes;
            if(eyes==null||!(eyes.PixelsPerUnit>0&&eyes.Closure>=0&&eyes.Closure<=.55))return false;
            var palm=index==0?eyes.LeftPalm:eyes.RightPalm;
            if(!palm.HasValue||!((palm.Value-foot.Palm).Length<=FootPose.DigitRadius))return false;
            byte tag=2;int patch=frame.ResidentPatch;
            if(foot.RemoteWeight>0){
                if(!room.Abroad||room.Travelling||foot.RemoteWeight<.99)return false;
                bool hollow=room.InHollow;
                var support=hollow?room.Nest:room.Peer;
                // The nest is rendered locally. Its revision dates the model,
                // whereas a peer's mesh dates the actual visual measurement.
                DateTime captured=frame.At;
                if(hollow)tag=SpatialRetina.NestBough;
                else{
                    if(room.Peer==null||!frame.HasMesh||String.IsNullOrEmpty(frame.MeshSession)||
                        frame.MeshSession!=room.Peer.Session||frame.MeshAt>frame.At||
                        !CareReading.Recent(utc,frame.MeshAt,Window))return false;
                    captured=frame.MeshAt;
                    tag=9;
                }
                patch=-1;
                double best=double.PositiveInfinity;
                foreach(var run in frame.Supports)
                    if(run.ColourPatch>=0&&run.Captured==captured&&run.Surface!=null&&
                        run.Surface.Hollow==hollow&&run.Matches(support,utc))
                        Consider(frame,run.ColourPatch,tag,ref patch,ref best);
            }
            if(!ValidPatch(frame,patch,tag))return false;
            // Test illumination on the light received. For colour ratios, undo
            // the lid gain per pixel before pooling. Without the fractional
            // samples the common gain cancels in the ratios, so avoid rounding twice.
            double open=frame.LidFractions==null?1:1-eyes.Closure;
            int light=0;
            double red=0,green=0,blue=0;
            foreach(int offset in Cross){
                int k=patch+offset,p=4*k;
                light+=frame.Bgr[p]+frame.Bgr[p+1]+frame.Bgr[p+2];
                red+=frame.SurfaceChannel(k,2,open);
                green+=frame.SurfaceChannel(k,1,open);
                blue+=frame.SurfaceChannel(k,0,open);
            }
            if(light<12*Cross.Length)return false;
            double sum=red+green+blue;
            tone.RedGreen=(red-green)/sum;
            tone.BlueYellow=(blue-.5*(red+green))/sum;
            if(tag==9)meshAt=frame.MeshAt;
            return true;
        }
    }

    // Only summary statistics and links survive the session. A colour
    // adjustment earns influence by outperforming the pressure-only forecast
    // on subsequent contacts with this same tactile receptive field.
    public sealed class GripColour
    {
        public long Sightings,Compared;
        public double RedGreen,BlueYellow,Variation,PressureLoss,ColourLoss;
        public double RedVariance,BlueVariance,Cross;
        public double[] Links=new double[2*GripMemory.Pads];
        // A narrow range of surface colours can have large total variance.
        // Keep the original radial bound, but also check the direction of
        // the new contrast against the scatter of this pressure field.
        double Familiarity(double u,double v){
            double radial=Math.Min(1,4*Variation/(u*u+v*v+.0001));
            if(RedVariance+BlueVariance==0)return radial;
            // Legacy contacts have only a total variance. Their missing
            // covariance in any direction is at most the unassigned trace.
            // Use this upper bound only here. It decays with those contacts
            // and is never written back as a measured direction.
            double allowance=Math.Max(0,Variation-(RedVariance+BlueVariance))+GripTone.Ridge;
            double a=RedVariance+allowance,b=BlueVariance+allowance;
            double distance=(b*u*u+a*v*v-2*Cross*u*v)/(a*b-Cross*Cross);
            return distance>4?Math.Min(radial,4/distance):radial;
        }
        internal double Predict(GripTone tone,double[] baseline,double[] alternative){
            double u=tone.RedGreen-RedGreen,v=tone.BlueYellow-BlueYellow;
            for(int k=0;k<GripMemory.Pads;k++)
                alternative[k]=Life.Unit(baseline[k]+Links[k]*u+Links[k+GripMemory.Pads]*v);
            double improvement=Life.Unit((PressureLoss-ColourLoss)/(PressureLoss+.000025));
            return improvement*Familiarity(u,v)*Math.Min(1,Compared/8.0);
        }
        internal void Learn(GripTone tone,double[] baseline,double[] alternative,double[] actual){
            double u=tone.RedGreen-RedGreen,v=tone.BlueYellow-BlueYellow,power=u*u+v*v;
            // A replacement trace cannot inherit a pending comparison.
            if(alternative!=null&&Sightings>0&&power>1e-6){
                double first=0,second=0;
                for(int k=0;k<GripMemory.Pads;k++){
                    double a=actual[k]-baseline[k],b=actual[k]-alternative[k];
                    first+=a*a;second+=b*b;
                    double step=.30*b/(.01+power);
                    Links[k]=Math.Max(-2,Math.Min(2,Links[k]+step*u));
                    int j=k+GripMemory.Pads;
                    Links[j]=Math.Max(-2,Math.Min(2,Links[j]+step*v));
                }
                double gain=1.0/(1+Math.Min(15,Compared));
                PressureLoss+=gain*(first/GripMemory.Pads-PressureLoss);
                ColourLoss+=gain*(second/GripMemory.Pads-ColourLoss);
                Compared++;
            }
            double rate=1.0/(1+Math.Min(31,Sightings));
            Variation=(1-rate)*(Variation+rate*power);
            RedVariance=(1-rate)*(RedVariance+rate*u*u);
            BlueVariance=(1-rate)*(BlueVariance+rate*v*v);
            Cross=(1-rate)*(Cross+rate*u*v);
            RedGreen+=rate*u;BlueYellow+=rate*v;
            Sightings++;
        }
        internal bool Valid(long samples){
            return Sightings>0&&Sightings<=samples&&Compared>=0&&Compared<Sightings&&
                Math.Abs(RedGreen)<=1&&Math.Abs(BlueYellow)<=1&&Variation>=0&&Variation<=2&&
                RedVariance>=0&&BlueVariance>=0&&RedVariance+BlueVariance<=Variation+1e-10&&
                RedVariance+RedGreen*RedGreen<=1+1e-10&&BlueVariance+BlueYellow*BlueYellow<=1+1e-10&&
                Math.Abs(Cross)<=Math.Sqrt(RedVariance*BlueVariance)+1e-12&&
                (Sightings>1||RedVariance==0&&BlueVariance==0&&Cross==0)&&
                PressureLoss>=0&&PressureLoss<=1&&ColourLoss>=0&&ColourLoss<=1&&
                Links!=null&&Links.Length==2*GripMemory.Pads&&Links.All(x=>Math.Abs(x)<=2);
        }
    }
}
