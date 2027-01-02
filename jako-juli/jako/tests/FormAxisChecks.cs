using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static EyeEvidence.Sample OlderAxis(EyeEvidence.Sample view){
            var s=WithoutHypothesis(view);s.Axis=null;return s;
        }

        // Independent integration over the squares of the measured
        // pixels, with two Gauss nodes per dimension. Translation,
        // relabelling and quarter turns do not change elongation.
        static void AxisMoments(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);var rng=new Random(54307);
            double worst=0,delta=1/Math.Sqrt(12);
            for(int n=0;n<128;n++){
                int w=rng.Next(12,46),h=rng.Next(12,46);
                Array.Clear(f.Source,0,f.Source.Length);
                var other=new FormAxis();var reflected=new FormAxis();
                double count=0,x=0,y=0;
                for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                    if(i*j>0&&rng.NextDouble()<.55)continue;
                    f.Source[(j+19)*SpatialFrame.W+i+26]=3;
                    other.Add(51-j,i+3);reflected.Add(119-i,j+12);
                    count++;x+=i;y+=j;
                }
                x/=count;y/=count;
                double xx=0,yy=0,xy=0;
                for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                    if(f.Source[(j+19)*SpatialFrame.W+i+26]!=3)continue;
                    for(int t=0;t<4;t++){
                        double a=i-x+((t&1)==0?delta:-delta),b=j-y+((t&2)==0?delta:-delta);
                        xx+=a*a;xy+=a*b;yy+=b*b;
                    }
                }
                var v=EyeEvidence.Read(f).Forms.Single().Axis;var r=other.Read();var m=reflected.Read();
                if(!FormAxis.Valid(v))throw new Exception("Invalid axis");
                foreach(double d in new[]{v[0]-xx/(xx+yy),v[1]-.5-xy/(xx+yy),
                    v[0]+r[0]-1,v[1]+r[1]-1,v[0]-m[0],v[1]+m[1]-1})
                    worst=Math.Max(worst,Math.Abs(d));
            }
            var empty=new FormAxis();var round=new[]{.5,.5};var wide=new[]{1.0,.5};
            Console.WriteLine("    Axis integral n=128 max {0:E4}",worst);
            Check(worst<1e-12&&empty.Read()==null&&FormAxis.Squared(round,wide)==0&&
                FormAxis.Squared(wide,null)==0&&FormAxis.Squared(wide,new[]{0.0,.5})==4,
                "Görünen alanın ekseni, 128 ayrı piksel integralinde, 90 derece dönüşte ve yansımada doğrulanıyor");
        }

        static void AxisStorage(DateTime at,string dir){
            var f=new SpatialFrame(EyeSample(0),at);
            var a=SlantedStrip(f,2,1,0,false);var b=SlantedStrip(f,4,1,0,false);
            var old=OlderAxis(a);var legacy=GapView(old);var second=GapView(b);
            if(legacy.Distance(second)>.255||GapView(a).Distance(second)<=.255||
                legacy.Same(GapView(a))||FormSignal.Average(new[]{legacy,second}).Axis!=null)
                throw new Exception("Missing ambiguous pre-axis pair");
            foreach(bool reversed in new[]{false,true}){
                var bird=Fresh();bird.Time=350;var m=bird.Mind.Vision.Forms;
                var store=new Store(Path.Combine(dir,"axis-"+reversed));
                foreach(int ms in new[]{0,600})ShowColour(m,at,ms,ms,true,old);
                store.Save(bird);
                if(File.ReadAllText(store.FileName).Contains("ShapeAxis"))throw new Exception("Axis before evidence");
                bird=Store.Read(store.FileName);m=bird.Mind.Vision.Forms;
                ShowColour(m,at,26000,26000,true,reversed?a:b,reversed?b:a);
                ShowColour(m,at,26600,26600,true,reversed?b:a,reversed?a:b);
                var learned=m.Patterns.Single();
                if(learned.ShapeDetail.Visits!=2||learned.ShapeAxis!=null)
                    throw new Exception("Averaged conflicting orientations");
                ShowColour(m,at,52000,52000,true,a);ShowColour(m,at,52600,52000,true,a);
                if(learned.ShapeAxis!=null)throw new Exception("Redraw taught an orientation");
                ShowColour(m,at,53200,53200,true,a);
                if(learned.ShapeAxis.Visits!=1||learned.ShapeAxis.Centre==a.Axis||
                    !learned.ShapeAxis.Centre.SequenceEqual(a.Axis))throw new Exception("Unsupported visits");
                foreach(int ms in new[]{80000,80600,106000,106600})ShowColour(m,at,ms,ms,true,b);
                store.Save(bird);var read=Store.Read(store.FileName).Mind.Vision.Forms;
                if(!read.Valid(350)||read.Patterns.Count!=2||read.Patterns[0].ShapeAxis.Visits!=1||
                    !read.Patterns[1].ShapeAxis.Centre.SequenceEqual(b.Axis)||read.Patterns[1].ShapeAxis.Visits!=2)
                    throw new Exception("Lost orientation after reload");
                var form=read.Patterns[0];var unit=form.ShapeAxis;var saved=unit.Centre;
                foreach(var bad in new[]{null,new double[1],new double[3],new[]{.5,double.NaN},new[]{.95,.95},
                    new[]{double.PositiveInfinity,.5},new[]{.5,-1e-14}}){
                    unit.Centre=bad;
                    if(read.Valid(350))throw new Exception("Invalid axis in storage");
                }
                unit.Centre=saved;
                foreach(int count in new[]{0,form.ShapeDetail.Visits+1}){
                    unit.Visits=count;
                    if(read.Valid(350))throw new Exception("Invalid axis support");
                }
                unit.Visits=1;form.ShapeDetail=null;
                if(read.Valid(350))throw new Exception("Invented ancestry");
            }
            Check(true,"Eski kayda yön eklenmiyor. Çelişen eksenler ve yinelenen kareler yeni kanıt sayılmıyor");
        }

        // Illustration in the research notes. Both views have the
        // same colour and extent along the horizontal axis. A single
        // previously learned shape B accepted the covered A.
        static void AxisExample(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);var trials=new ColourTrials(at);
            var a=SlantedStrip(f,2,2,0,false);var b=SlantedStrip(f,4,2,0,false);
            var x=SlantedStrip(f,2,2,10,false,.4f,-3);var y=SlantedStrip(f,4,2,10,false,.4f,-3);
            var old=new DetailChoice(at);var now=new DetailChoice(at);
            old.Run(OlderAxis(a),OlderAxis(b),OlderAxis(x),OlderAxis(y));now.Run(a,b,x,y);
            double before=GapView(OlderAxis(b)).Distance(GapView(x)),after=GapView(b).Distance(GapView(x));
            Console.WriteLine("    Axis example B vs X {0:F6}/{1:F6}",before,after);
            Check(before<.255&&after>.255&&trials.Test(OlderAxis(b),x,true)==1&&trials.Test(b,x,true)==0&&
                trials.PossibleBehind==0&&trials.Test(a,x,true)==1&&old.Separate==0&&now.Recovered==1,
                "Örtülü A, daha dik olan B ile karışmıyor. Birlikte öğrenilen iki görüntü de ayrı tanınıyor");
        }

        // Rotate the sampling grid relative to an ellipse. Its major
        // and minor radii scale together. Subpixel phase changes too.
        static EyeEvidence.Sample AxisOval(SpatialFrame f,double angle,double radius,double aspect,double u,double v,
            int offsetX=0,int offsetY=0){
            Array.Clear(f.Source,0,f.Source.Length);
            double c=Math.Cos(angle),s=Math.Sin(angle);
            for(int i=-18;i<=18;i++)for(int j=-18;j<=18;j++){
                double x=(i-u)*c+(j-v)*s,y=((j-v)*c-(i-u)*s)/aspect;
                if(x*x+y*y>radius*radius)continue;
                int k=(j+36+offsetY)*SpatialFrame.W+i+56+offsetX;
                f.Source[k]=3;f.Distance[k]=.6f;
                f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
            }
            return EyeEvidence.Read(f).Forms.SingleOrDefault();
        }
        static void AxisOvals(DateTime at){
            var rng=new Random(55027);var f=new SpatialFrame(EyeSample(0),at);
            var trials=new ColourTrials(at);
            foreach(double aspect in new[]{.16,.22,.33,.85}){
                var old=new DetailChoice(at);var now=new DetailChoice(at);
                int total=0,before=0,after=0,turnedBefore=0,turnedAfter=0;
                for(int n=0;n<256;n++){
                    double angle=Math.PI*rng.NextDouble();
                    double change=(n%2==0?1:-1)*Math.PI*(7+n%9)/180;
                    var a=AxisOval(f,angle,16,aspect,rng.NextDouble(),rng.NextDouble());
                    var b=AxisOval(f,angle+change,16,aspect,rng.NextDouble(),rng.NextDouble());
                    var x=AxisOval(f,angle,12,aspect,rng.NextDouble(),rng.NextDouble());
                    var y=AxisOval(f,angle+change,12,aspect,rng.NextDouble(),rng.NextDouble());
                    if(a==null||b==null||x==null||y==null)continue;
                    var first=OlderAxis(a);var second=OlderAxis(b);
                    before+=trials.Test(first,x,true);after+=trials.Test(a,x,true);
                    // The same rotated image can be a distractor if
                    // orientation matters, or the same object turning.
                    turnedBefore+=trials.Test(first,y,true);turnedAfter+=trials.Test(a,y,true);
                    old.Run(first,second,OlderAxis(x),OlderAxis(y));
                    now.Run(a,b,x,y);total++;
                }
                Console.WriteLine("    Axis oval {0} n={1} same {2}/{3} turned {4}/{5} separate {6}/{7} recovered {8}/{9} switched {10}/{11}",
                    aspect,total,before,after,turnedBefore,turnedAfter,old.Separate,now.Separate,
                    old.Recovered,now.Recovered,old.Switched,now.Switched);
                Check((aspect<.2?total>128&&total<256:total==256)&&after==before&&now.Recovered>=old.Recovered&&
                    (aspect>.5?turnedAfter==turnedBefore:now.Recovered>old.Recovered&&turnedAfter<turnedBefore),
                    aspect+" · Boyutu ve piksel hizası değişen elipslerde aynı ve dönmüş görünüm ayrı ölçülüyor");
            }
        }
    }
}
