using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static FormSignal GapView(EyeEvidence.Sample sample){
            return new FormSignal(sample.Values,sample.Graded,sample.Spread,sample.Contrast,sample.Outline,sample.CrossBands,sample.Detail,sample.Axis);
        }
        // Project rectangles by their slopes. Swapping the depth of the
        // narrow bar changes neither its footprint nor its colour.
        static MeshPart GapPlate(int group,double left,double right,double depth,int rgb){
            var v=new[]{new Point3D(left*depth,-.2*depth,depth),new Point3D(right*depth,-.2*depth,depth),
                new Point3D(right*depth,.2*depth,depth),new Point3D(left*depth,.2*depth,depth)};
            return new MeshPart{Kind=group,Points=v,Indices=new[]{0,1,2,0,2,3},Colours=new[]{rgb,rgb,rgb,rgb}};
        }
        static SpatialFrame GapRender(DateTime at,int variant){
            var m=new MeshFrame(at);
            const int pigment=0x6078a8;
            bool separate=variant==2||variant==3;
            if(separate){
                m.Parts.Add(GapPlate(3,-.2,-.068,.6,pigment));
                m.Parts.Add(GapPlate(3,.068,.2,.6,pigment));
            }else m.Parts.Add(GapPlate(3,-.2,.2,.6,pigment));
            if(variant>0)m.Parts.Add(GapPlate(1,-.068,.068,variant==2?.8:.4,0x444444));
            if(variant==4)m.Parts.Reverse();
            var camera=new RetinalField(144,80,RetinalAim.Centre,at);
            return new SpatialRetina(EyeSample(0),at).Observe(camera,m,null,null);
        }

        static void GapPlanes(DateTime at){
            var views=Enumerable.Range(0,5).Select(i=>GapRender(at,i)).ToArray();
            foreach(int i in new[]{2,3,4}){
                if(!views[i].Bgr.SequenceEqual(views[1].Bgr)||!views[i].Source.SequenceEqual(views[1].Source)||
                    views[i].Distance.SequenceEqual(views[1].Distance)!=(i!=2))
                    throw new Exception("Different projected evidence in the depth control");
            }
            var forms=views.Select(v=>EyeEvidence.Read(v).Forms.Single()).ToArray();
            var full=forms[0];var front=forms[1];var back=forms[2];var notch=forms[3];var reordered=forms[4];
            var trials=new ColourTrials(at);
            if(!GapView(front).Same(GapView(back))||!GapView(front).Same(GapView(notch))||
                !GapView(front).Same(GapView(reordered))||!front.AcrossGap.HasValue||back.AcrossGap.HasValue||
                !front.AcrossGap.Value.Same(notch.AcrossGap.Value)||!front.AcrossGap.Value.Same(reordered.AcrossGap.Value))
                throw new Exception("Visible evidence depends on hidden geometry or mesh order");
            if(trials.Test(full,front,true)!=0||trials.PossibleBehind!=1||
                trials.Test(full,back,true)!=0||trials.PossibleBehind!=0||
                trials.Test(full,notch,true)!=0||trials.PossibleBehind!=1)
                throw new Exception("Incorrect depth comparison");
            Check(true,"Aynı görünümde yalnız öndeki engel olası eşleşme veriyor. Arkadaki yüzeyin kesintisiz olduğu bilinmiyor");

            var m=new FormMemory();var control=new FormMemory();
            var plain=WithoutHypothesis(front);
            foreach(int ms in new[]{0,600,3000,26000,26600,28000,28100,52000,52600,78000,78600,80000}){
                bool hidden=ms==3000||ms>=28000;
                int original=ms==28100?28000:ms;
                ShowColour(m,at,ms,original,true,hidden?front:full);
                ShowColour(control,at,ms,original,true,hidden?plain:full);
                if(m.Patterns.Count!=control.Patterns.Count||m.Familiar!=control.Familiar||
                    m.PossibleBehind!=(ms>=28000&&ms<=52600?1:0)||control.PossibleBehind!=0)
                    throw new Exception("Tentative visibility changed the learning clock");
                for(int i=0;i<m.Patterns.Count;i++){
                    var a=m.Patterns[i];var b=control.Patterns[i];
                    if(a.Last!=b.Last||a.Pattern.Visits!=b.Pattern.Visits||
                        a.VisibleShape.Visits!=b.VisibleShape.Visits||!a.Signal.Same(b.Signal))
                        throw new Exception("Hypothesis entered a saved appearance");
                }
            }
            Check(m.Patterns.Count==2&&m.Patterns.All(x=>x.Pattern.Visits==2)&&m.Familiar==1,
                "Olası eşleşme öğretmiyor. Yalnız görülen iki biçim ayrı ziyaretlerde kendi izlerini oluşturuyor");
            var competing=new FormMemory();
            var known=m.Patterns[0];
            competing.Patterns.Add(known);
            competing.Patterns.Add(new LearnedForm{Pattern=known.Pattern,GradedPigment=known.GradedPigment,
                PigmentSpread=known.PigmentSpread,LocalContrast=known.LocalContrast,
                VisibleShape=new VisualUnit{Visits=1,Centre=known.VisibleShape.Centre},Last=known.Last});
            ShowColour(competing,at,81000,81000,true,front);
            if(competing.PossibleBehind!=0)throw new Exception("Ignored an immature alternative");
            competing.Patterns.RemoveAt(1);
            ShowColour(competing,at,81600,81600,true,front);
            if(competing.PossibleBehind!=1)throw new Exception("Unexpected suppression");
            competing.Break();
            Check(competing.PossibleBehind==0,"Rakip görünüm ve gözlem kesintisi örtüye bağlı eşleşmeyi durduruyor");
        }

        static void GapBounds(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            var rng=new Random(416407);
            int supported=0,ignored=0;double worst=0;
            // Rectangular hole, including cases where every covered
            // pixel is seen in both a horizontal and a vertical scan.
            for(int run=0;run<192;run++){
                Array.Clear(f.Source,0,f.Source.Length);
                int w=rng.Next(13,25),h=rng.Next(13,25),dx=rng.Next(1,w-2),dy=rng.Next(1,h-2);
                for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                    int k=SpatialFrame.W*(10+j)+16+i;
                    bool hidden=i>=1&&i<=dx&&j>=1&&j<=dy;
                    f.Source[k]=(byte)(hidden?1:15+rng.Next(2));
                    f.Distance[k]=hidden?.3f:.6f;
                    for(int p=0;p<3;p++)f.Bgr[4*k+p]=(byte)rng.Next(256);
                }
                var sample=EyeEvidence.Read(f).Forms.Single();
                if(dx*dy*2>w*h){
                    if(sample.AcrossGap.HasValue)throw new Exception("Most of the object missing");
                    ignored++;continue;
                }
                var profile=sample.AcrossGap.Value;
                if(profile.Graded!=sample.Graded||profile.Spread!=sample.Spread||profile.Contrast!=sample.Contrast||
                    !sample.Values.Take(13).SequenceEqual(profile.Raw.Take(13)))
                    throw new Exception("A hidden colour was invented");
                double x=0,y=0;
                for(int i=0;i<w;i++)x+=Math.Abs((2*i+1.0)/w-1)/w;
                for(int j=0;j<h;j++)y+=Math.Abs((2*j+1.0)/h-1)/h;
                worst=Math.Max(worst,profile.Outline.Concat(profile.CrossBands).Max(z=>Math.Abs(z-.5)));
                // A filled rectangle has diagonal covariance with
                // variances width squared / 12 and height squared / 12.
                worst=Math.Max(worst,Math.Abs(profile.Axis[0]-w*w/(double)(w*w+h*h)));
                worst=Math.Max(worst,Math.Abs(profile.Axis[1]-.5));
                foreach(double error in new[]{profile.Raw[13]-x,profile.Raw[14]-y,profile.Raw[15]-.5,
                    profile.Raw[16]-1,profile.Raw[17]-w/(double)(w+h)})
                    worst=Math.Max(worst,Math.Abs(error));
                supported++;
            }
            Console.WriteLine("    Gap reference {0} rejected {1} worst {2:E5}",supported,ignored,worst);
            Check(supported>0&&ignored>0&&worst<1e-12,
                "Kesişen boşluklar bir kez sayılıyor. Yarıdan fazlası eksikse tahmin yapılmıyor");
        }
        static void GapLimits(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            int start=9*SpatialFrame.W+7,accepted=0,rejected=0;
            foreach(int stride in new[]{1,SpatialFrame.W}){
                Action<bool,int> verify=(expected,extent)=>{
                    System.Collections.Generic.HashSet<int> gaps=null;
                    FormGap.Span(f,15,start,stride,extent,ref gaps);
                    if(expected!=(gaps!=null)||expected&&!gaps.SetEquals(new[]{start+stride,start+2*stride}))
                        throw new Exception("Invalid depth support");
                    if(expected)accepted++;else rejected++;
                };
                int a=start+stride,b=start+2*stride,end=start+3*stride;
                f.Source[start]=16;f.Source[end]=15;
                f.Distance[start]=1;f.Distance[end]=.9f;
                f.Source[a]=f.Source[b]=8;f.Distance[a]=.8f;f.Distance[b]=.89f;
                verify(true,3);verify(false,2);verify(false,1);
                f.Distance[b]=.895f;verify(false,3);
                f.Distance[b]=.9f;verify(false,3);
                f.Distance[b]=1;verify(false,3);
                f.Distance[b]=.3f;
                f.Source[b]=9;verify(false,3);
                foreach(byte tag in new byte[]{0,7,14}){
                    f.Source[a]=f.Source[b]=tag;verify(false,3);
                }
                f.Source[a]=f.Source[b]=1;
                foreach(int k in new[]{start,a,b,end}){
                    float original=f.Distance[k];
                    foreach(float z in new[]{0f,-1f,float.NaN,float.PositiveInfinity}){
                        f.Distance[k]=z;verify(false,3);
                    }
                    f.Distance[k]=original;
                }
                verify(true,3);
            }
            Check(accepted==4&&rejected==50,
                "İki uçta derinlik gerekiyor. Düz kamera, ekran kesiti, farklı engeller ve geçersiz ölçümler örtü kanıtı vermiyor");
        }
        static void FormGapChecks(DateTime at){
            GapPlanes(at);GapBounds(at);GapLimits(at);
            FormDiagonalChecks(at);FlankChecks(at);
        }
    }
}
