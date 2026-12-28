using System;
using System.Drawing;
using System.Linq;

namespace Tunek
{
    // A transient population code. Only aggregate activity is saved.
    // Six overlapping hue responses and three coarse aspect responses.
    internal static class Appearance
    {
        internal const int Hues=6,Width=Hues+3;
        internal const double MinimumChroma=.48;
        internal static bool Measured(double[] activity,int channel){
            if(activity==null||activity.Length!=Width)return false;
            bool colour=channel<Hues;
            int begin=colour?0:Hues,end=colour?Hues:Width;
            double total=0;
            for(int i=begin;i<end;i++)total+=activity[i];
            // Same chroma floor as the fine colour encoder. Cropped or
            // unstable proportions have insufficient joint aspect activity.
            return total>=(colour?MinimumChroma:.45);
        }
        internal static double[] Measure(Bitmap image,Rectangle bounds,bool fullExtent=true){
            var r=Rectangle.Intersect(bounds,new Rectangle(0,0,image.Width,image.Height));
            if(r.Width<16||r.Height<16)return null;
            var channels=new double[Width];
            for(int row=0;row<5;row++)for(int col=0;col<5;col++){
                int x=ColourOffset(r.Width,col,row),y=ColourOffset(r.Height,row,col);
                // Reflect integer pixel indices, including for even extents.
                // Quarter turns and reflections then have the same support.
                AddHue(channels,image.GetPixel(r.Left+x,r.Top+y));
                AddHue(channels,image.GetPixel(r.Right-1-x,r.Top+y));
                AddHue(channels,image.GetPixel(r.Left+x,r.Bottom-1-y));
                AddHue(channels,image.GetPixel(r.Right-1-x,r.Bottom-1-y));
            }
            for(int i=0;i<Hues;i++)channels[i]/=100;
            // A projection is not a count of corners. Ignore cropped silhouettes.
            if(fullExtent&&r.Left>0&&r.Top>0&&r.Right<image.Width&&r.Bottom<image.Height){
                double z=Math.Max(-1,Math.Min(1,Math.Log(r.Width/(double)r.Height,2)));
                channels[Hues]=Math.Max(0,-z);channels[Hues+1]=1-Math.Abs(z);channels[Hues+2]=Math.Max(0,z);
            }
            return channels;
        }
        static int ColourOffset(int extent,int along,int across){
            // Stagger the samples within five tiles of a quadrant so narrow
            // alternating stripes do not all present the same phase.
            double within=((across+2*along)%5+.5)/5;
            return (int)(extent*(.5-(along+within)/5*(9.0/32)));
        }
        static void AddHue(double[] channels,Color pixel){
            int high=Math.Max(pixel.R,Math.Max(pixel.G,pixel.B)),low=Math.Min(pixel.R,Math.Min(pixel.G,pixel.B));
            double contrast=Life.Unit((high-low-12)/55.0);
            if(contrast<=0)return;
            double hue=pixel.GetHue()*Hues/360.0;
            int i=(int)hue;double part=hue-i;
            channels[i%Hues]+=contrast*(1-part);
            channels[(i+1)%Hues]+=contrast*part;
        }
        internal static double[] Joint(double[] a,double[] b){
            if(a==null||b==null)return null;
            var result=new double[Width];
            for(int i=0;i<Width;i++)result[i]=Math.Min(a[i],b[i]);
            // Evidence for a hue between two channel centres is shared by
            // its neighbours. Assess each measured attribute as a whole.
            bool colour=Measured(result,0),aspect=Measured(result,Hues);
            if(!colour&&!aspect)return null;
            if(!colour)Array.Clear(result,0,Hues);
            if(!aspect)Array.Clear(result,Hues,Width-Hues);
            return result;
        }
        // Call after both views meet the colour measurement floor.
        internal static bool SameHue(double[] a,double[] b){
            double totalA=0,totalB=0;
            for(int i=0;i<Hues;i++){totalA+=a[i];totalB+=b[i];}
            double difference=0;
            for(int i=0;i<Hues;i++)difference+=Math.Abs(a[i]/totalA-b[i]/totalB);
            return difference<=.5; // At most a quarter of the hue mass moved.
        }
        internal static bool Consistent(double[] a,double[] b){
            if(a==null||b==null||a.Length!=Width||b.Length!=Width)return false;
            bool colours=Measured(a,0)&&Measured(b,0);
            if(colours&&!SameHue(a,b))return false;
            for(int i=colours?Hues:0;i<Width;i++)if(Math.Abs(a[i]-b[i])>.25)return false;
            return true;
        }
    }
    internal sealed class VisualExample
    {
        internal int Kind;
        internal double[] Activity,Code;
        VisualExample original;
        bool consumed;
        internal bool Consumed {get{return (original??this).consumed;}set{(original??this).consumed=value;}}
        internal bool Refines(VisualExample earlier){
            return earlier!=null&&this!=earlier&&original!=null&&original==(earlier.original??earlier);
        }
        internal VisualExample WithFeatures(double[] activity,double[] code){
            // Pending speech keeps its original feature vector. Both readings
            // of the same view spend the same encounter.
            return new VisualExample{Kind=Kind,Activity=activity,Code=code,original=original??this};
        }
    }
    public sealed class AttributeCarriers
    {
        [System.Xml.Serialization.XmlAttribute] public byte[] Owner=new byte[Appearance.Width];
        [System.Xml.Serialization.XmlAttribute] public double[] Balance=new double[Appearance.Width],Located=new double[Appearance.Width];
        internal bool Valid(double[] strength){
            if(Owner==null||Balance==null||Located==null||Owner.Length!=strength.Length||
                Balance.Length!=strength.Length||Located.Length!=strength.Length)return false;
            for(int i=0;i<strength.Length;i++)
                if(Owner[i]>=80||Balance[i]>0&&Owner[i]==0||
                    !(Balance[i]>=0&&Balance[i]<=Located[i]+.000001&&Located[i]<=strength[i]+.000001))return false;
            return true;
        }
    }
    public sealed class AttributeLinks
    {
        public VisualLinks Concepts=new VisualLinks();
        // Untouched words restore with an empty bank from the field initializer.
        // Avoid writing hundreds of zeroes per word at every autosave.
        public bool ShouldSerializeConcepts(){return Concepts.Mass>0;}
        public double Mass;
        public AttributeCarriers Carriers;
        public double UnknownHue,UnknownAspect;
        public bool ShouldSerializeUnknownHue(){return UnknownHue>0;}
        public bool ShouldSerializeUnknownAspect(){return UnknownAspect>0;}
        public double[] Strength=new double[Appearance.Width],Kinds=new double[80];
        internal void Observe(VisualExample example,bool trackCarriers=true){
            Mass=.94*Mass+1;
            bool hue=Appearance.Measured(example.Activity,0),aspect=Appearance.Measured(example.Activity,Appearance.Hues);
            UnknownHue=.94*UnknownHue+(hue?0:1);
            UnknownAspect=.94*UnknownAspect+(aspect?0:1);
            for(int i=0;i<Kinds.Length;i++)Kinds[i]=.94*Kinds[i]+(i==example.Kind?1:0);
            if(trackCarriers&&Carriers==null)Carriers=new AttributeCarriers();
            for(int i=0;i<Strength.Length;i++){
                bool measured=i<Appearance.Hues?hue:aspect;
                double credit=measured?example.Activity[i]:0;
                Strength[i]=.94*Strength[i]+credit;
                if(Carriers!=null){
                    Carriers.Located[i]=.94*Carriers.Located[i]+credit;
                    VisualLinks.UpdateCarrier(ref Carriers.Owner[i],ref Carriers.Balance[i],example.Kind,credit,.94);
                }
            }
        }
        internal double Fit(double[] input,AttributeLinks baseline,bool disputedHue=false){
            if(input==null)return 0;
            int channel;double gain=Tuning(baseline,out channel);
            if(disputedHue&&channel<Appearance.Hues)return 0;
            return channel<0||!Appearance.Measured(input,channel)?0:input[channel]*gain;
        }
        internal double Tuning(AttributeLinks baseline,out int channel){
            channel=-1;
            if(Mass<3.5||baseline.Mass<5)return 0;
            // The word must recur across different objects. A view repeated
            // under the same name cannot distinguish the item from its colour.
            double diversity=1-Kinds.Max()/Mass;
            if(diversity<.22)return 0;
            double best=0,rival=0;
            for(int i=0;i<Strength.Length;i++){
                double support=Strength[i]/Mass;
                // A missing background attribute could have matched the word.
                // Credit only the contrast left even under that completion.
                double unknown=i<Appearance.Hues?baseline.UnknownHue:baseline.UnknownAspect;
                double selectivity=Math.Max(0,support-(baseline.Strength[i]+unknown)/baseline.Mass);
                double score=support*selectivity;
                if(score>best){rival=best;best=score;channel=i;}
                else rival=Math.Max(rival,score);
            }
            if(channel<0)return 0;
            if(Carriers!=null){
                // Opposing carrier votes prove that at least this much of the
                // measured feature was present on another class. Historical
                // support without carrier data keeps its previous estimator.
                double located=Carriers.Located[channel],total=Strength[channel];
                double varied=.5*(located-Carriers.Balance[channel]);
                diversity=Math.Min(diversity,(varied+Math.Max(0,total-located)*diversity)/total);
                if(diversity<.22)return 0;
            }
            // If two attributes are equally plausible, keep the ambiguity.
            return best*Life.Unit((best-rival-.035)/.18)*Life.Unit(2*diversity)*Mass/(Mass+3);
        }
        internal bool Valid(){
            return Mass>=0&&Mass<=17&&Strength!=null&&Strength.Length==Appearance.Width&&
                (Carriers==null||Carriers.Valid(Strength))&&
                Kinds!=null&&Kinds.Length==80&&Kinds[0]==0&&Kinds.All(x=>x>=0&&x<=Mass+.000001)&&
                Math.Abs(Kinds.Sum()-Mass)<.000001&&Strength.All(x=>x>=0&&x<=Mass+.000001)&&
                UnknownHue>=0&&UnknownAspect>=0&&
                Strength.Take(Appearance.Hues).Sum()+UnknownHue<=Mass+.000001&&
                Strength.Skip(Appearance.Hues).Sum()+UnknownAspect<=Mass+.000001;
        }
    }
}
