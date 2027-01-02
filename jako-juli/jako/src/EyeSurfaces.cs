using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Compare the same areas of two sightings. A cover changes the bounds of
    // the visible fragment, so stretching each fragment to fill a new grid
    // would move the markings on an otherwise stationary bird.
    internal sealed class RetinalMotion
    {
        const int Columns=12,Rows=18,Head=Columns*Rows/3;
        internal const int Cells=Columns*Rows;
        struct Channel {
            internal double Mean,Variance;
            internal void Add(double value){Mean+=value;Variance+=value*value;}
            internal void Finish(double gain,double open){
                Mean*=gain;Variance=Math.Max(0,Variance*gain/open-Mean*Mean);
            }
            internal double Change(Channel other,int m,int n,double error){
                // If n of m rays remain, the variance of all m bounds the
                // shift of the surviving mean by sqrt(variance * (m-n)/n).
                // For a gaze shift use the two sampling errors if larger.
                double subset=m>=n?Variance*(m-n)/n:other.Variance*(n-m)/m;
                double noise=Math.Sqrt(Math.Max(subset,Variance/m+other.Variance/n));
                return Math.Max(0,Math.Abs(Mean-other.Mean)-error-noise);
            }
        }
        struct Cell {
            internal int Count;
            internal Channel Light,RedGreen,BlueYellow;
        }
        readonly Cell[] cells=new Cell[Cells];
        readonly double rounding;
        // Zero means no measured ray. Keep this small, transient code separate
        // from the motion channels so a track need not retain an old surface.
        internal readonly byte[] Pigments=new byte[Cells];
        internal bool Broad{get;private set;}
        static int ByteValue(double value){return Math.Max(0,Math.Min(255,(int)(value+.5)));}
        internal static double? SharedDifference(byte[] a,byte[] b){
            if(a==null||b==null)return null;
            // Compare distributions in the intersection. A moving marking
            // may exchange places with another within the visible region.
            int na=0,nb=0,common=0;
            var before=new int[11];var after=new int[11];
            for(int i=0;i<Cells;i++){
                if(a[i]!=0)na++;
                if(b[i]!=0)nb++;
                if(a[i]==0||b[i]==0)continue;
                before[a[i]]++;after[b[i]]++;common++;
            }
            if(common<12||2*common<Math.Min(na,nb))return null;
            int distance=0,supported=0;
            for(int i=1;i<before.Length;i++){
                distance+=Math.Abs(before[i]-after[i]);
                if(Math.Min(before[i],after[i])>=2)supported++;
            }
            if(supported<2)return null;
            return distance/(2.0*common);
        }
        internal RetinalMotion(SpatialFrame frame,Rectangle body,List<int> visible){
            var eye=frame.Eyes;
            double scale=eye.PixelsPerUnit,aperture=1-eye.Closure;
            if(!(scale>0&&aperture>0))return;
            // Split gives each silhouette a single source. Correct 3D
            // samples before pooling. Crops keep the original gain and
            // rounding allowance on the pooled measurements.
            bool precise=frame.HasSublevels(visible[0]);
            double open=precise?1:aperture;
            rounding=.5/open;
            double x=body.Left+.5*body.Width,y=body.Top+.5*body.Height;
            Vector3D centre,right,down;
            // Invert the projection that wrote these depth samples. The box
            // locates cells, but supplies no light, colour or visibility.
            if(frame.Source[visible[0]]==14){
                centre=new Vector3D((x-eye.Desktop.X)/scale,(eye.Desktop.Y-y)/scale,.80);
                right=new Vector3D(-centre.Z,0,centre.X);right.Normalize();
                down=new Vector3D(0,-1,0);
            }else if(frame.MeshPerchY.HasValue){
                if(!(Math.Abs(eye.ScreenRight.X)>1e-6))return;
                centre=eye.FromJuli(new Point3D(x,y,0),frame.MeshPerchY.Value,frame.MeshBodyDepth);
                right=new Vector3D(1/eye.ScreenRight.X,0,0);
                down=new Vector3D((eye.ScreenRight.Y-.30*eye.ScreenRight.Z)/eye.ScreenRight.X,-1,.30);
            }else{
                centre=eye.FromDesktop(new Point3D(x,y,0));
                right=eye.ScreenRight;down=-eye.ScreenUp;
            }
            right*=scale*Columns/body.Width;down*=scale*Rows/body.Height;
            foreach(int k in visible){
                double depth=frame.Distance[k];
                if(!(depth>0&&SensoryTrace.Finite(depth)))continue;
                double u=(k%SpatialFrame.W+.5-SpatialFrame.W*.5)/SpatialRetina.Focal;
                double v=(SpatialFrame.H*.5-k/SpatialFrame.W-.5)/SpatialRetina.Focal;
                var offset=(eye.Forward+u*eye.Right+v*eye.Up)*depth-centre;
                double col=.5*Columns+Vector3D.DotProduct(offset,right);
                double row=.5*Rows+Vector3D.DotProduct(offset,down);
                if(!(col>=0&&col<Columns&&row>=0&&row<Rows))continue;
                int i=(int)row*Columns+(int)col,p=4*k;
                double r=precise?frame.SurfaceChannel(k,2,aperture):frame.Bgr[p+2];
                double g=precise?frame.SurfaceChannel(k,1,aperture):frame.Bgr[p+1];
                double b=precise?frame.SurfaceChannel(k,0,aperture):frame.Bgr[p];
                cells[i].Count++;
                cells[i].Light.Add(.299*r+.587*g+.114*b);
                cells[i].RedGreen.Add(r-g);
                cells[i].BlueYellow.Add(b-.5*(r+g));
            }
            int left=Columns,top=Rows,lastX=-1,lastY=-1,count=0;
            for(int i=0;i<cells.Length;i++)if(cells[i].Count>0){
                double gain=1/(open*cells[i].Count);
                cells[i].Light.Finish(gain,open);
                cells[i].RedGreen.Finish(gain,open);
                cells[i].BlueYellow.Finish(gain,open);
                double rg=cells[i].RedGreen.Mean,by=cells[i].BlueYellow.Mean;
                double mid=cells[i].Light.Mean+.144*rg-.114*by;
                var colour=Color.FromArgb(ByteValue(mid+.5*rg),ByteValue(mid-.5*rg),ByteValue(mid+by));
                Pigments[i]=(byte)(1+ParrotSight.PigmentBin(colour));
                left=Math.Min(left,i%Columns);lastX=Math.Max(lastX,i%Columns);
                top=Math.Min(top,i/Columns);lastY=Math.Max(lastY,i/Columns);count++;
            }
            // Coverage in registered body coordinates, never the apparent
            // fraction of the (possibly very small) visible bounding box.
            // Require a span of two thirds on both axes. With just half
            // visible the head can dominate the whole-body histogram.
            Broad=count>=12&&lastX-left+1>=2*Columns/3&&lastY-top+1>=2*Rows/3;
        }
        internal void ExcludeMissing(bool[] excluded){
            for(int i=0;i<cells.Length;i++)if(cells[i].Count==0)excluded[i]=true;
        }
        // The reference posture uses a contrast scale of 48 with a floor
        // of 20. Estimate it separately for each region over shared cells,
        // pooling the two observations so a cover cannot change just one gain.
        struct Contrast {
            int n;
            double sum,squares,change;
            internal void Add(double a,double b,double delta){
                sum+=a+b;squares+=a*a+b*b;n+=2;
                change+=delta;
            }
            internal double? Read(int size){
                if(n==0)return null;
                double mean=sum/n;
                double scale=Math.Sqrt(Math.Max(20*20,squares/n-mean*mean));
                return 48*change/(scale*size*90);
            }
        }
        internal PlumageChange Compare(RetinalMotion other,bool[] excluded){
            // Only jointly measured cells vote. Normalize by the whole region
            // so that a tiny visible patch cannot speak for the entire head.
            double error=rounding+other.rounding,colour=0;
            var upper=new Contrast();var lower=new Contrast();
            for(int i=0;i<cells.Length;i++){
                var a=cells[i];var b=other.cells[i];
                if(a.Count==0||b.Count==0||excluded!=null&&excluded[i])continue;
                double delta=a.Light.Change(b.Light,a.Count,b.Count,error);
                if(i<Head)upper.Add(a.Light.Mean,b.Light.Mean,delta);
                else lower.Add(a.Light.Mean,b.Light.Mean,delta);
                colour+=a.RedGreen.Change(b.RedGreen,a.Count,b.Count,2*error)+
                    a.BlueYellow.Change(b.BlueYellow,a.Count,b.Count,2*error);
            }
            var change=new PlumageChange{Head=upper.Read(Head),Body=lower.Read(cells.Length-Head)};
            if(change.Head.HasValue||change.Body.HasValue)change.Colour=colour/(2*255*cells.Length);
            return change;
        }
    }

    // Segmentation is supplied by the renderer. Only the depth winners,
    // never the mesh, a window name or a session id, supply appearance.
    internal sealed class EyeSurface
    {
        int x0=SpatialFrame.W,y0=SpatialFrame.H,x1,y1;
        readonly List<int> points=new List<int>();
        void Include(int k){
            points.Add(k);int x=k%SpatialFrame.W,y=k/SpatialFrame.W;
            x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x+1);y1=Math.Max(y1,y+1);
        }
        internal static EyeSurface[] Split(SpatialFrame f){
            var parts=new EyeSurface[16+f.Regions.Count];
            if(f.Eyes.Closure>.55)return parts;
            for(int k=0;k<f.Source.Length;k++){
                int slot=SpatialRetina.SurfaceGroup(f.Source[k]);
                if(slot<2||slot==7)continue;
                if(slot==14)slot=15+f.CropIndex[k];
                if(parts[slot]==null)parts[slot]=new EyeSurface();
                parts[slot].Include(k);
            }
            return parts;
        }
        internal static bool IsForm(int tag){
            return tag>=2&&tag<=6||tag>=9&&tag<=13||tag==15;
        }
        // Normalized colour distribution, silhouette density, elongation and
        // spatial moments. It is never necessary to store the raster or the mask.
        internal double[] Features(SpatialFrame f,out double[] graded,out FormOffsets offsets,
            EyeEvidence.Sample sample=null){
            HashSet<int> gaps=null,diagonal=null;
            graded=null;offsets=null;
            int w=x1-x0,h=y1-y0;
            if(points.Count<42||w<5||h<4||x0==0||y0==0||x1==SpatialFrame.W||y1==SpatialFrame.H)return null;
            double open=1-f.Eyes.Closure;
            if(!(open>0&&open<=1))return null;
            var code=new double[18];
            graded=new double[FormSignal.Width];double xSum=0;
            offsets=new FormOffsets();
            var local=new FormContrast(w,h);
            int group=SpatialRetina.SurfaceGroup(f.Source[points[0]]);
            foreach(int k in points){
                int r=f.SurfaceChannel(k,2,open),g=f.SurfaceChannel(k,1,open),b=f.SurfaceChannel(k,0,open);
                var colour=Color.FromArgb(r,g,b);
                code[ParrotSight.PigmentBin(colour)]++;
                code[10]+=r/255.0;code[11]+=g/255.0;code[12]+=b/255.0;
                double u=(k%SpatialFrame.W+.5-x0)/w,v=(k/SpatialFrame.W+.5-y0)/h;
                xSum+=u;
                offsets.Observe(colour,graded,u,v);
                // Clipped surfaces have already been excluded. Use only
                // the membership of a neighbour, never its hidden colour.
                bool left=SpatialRetina.SurfaceGroup(f.Source[k-1])==group;
                bool right=SpatialRetina.SurfaceGroup(f.Source[k+1])==group;
                bool up=SpatialRetina.SurfaceGroup(f.Source[k-SpatialFrame.W])==group;
                bool down=SpatialRetina.SurfaceGroup(f.Source[k+SpatialFrame.W])==group;
                if(!right)FormGap.Span(f,group,k,1,x1-1-k%SpatialFrame.W,ref gaps);
                if(!down)FormGap.Span(f,group,k,SpatialFrame.W,y1-1-k/SpatialFrame.W,ref gaps);
                FormGap.Diagonals(f,group,k,k%SpatialFrame.W-x0,k/SpatialFrame.W-y0,w,h,ref diagonal);
                if(!left)offsets.Boundary(0,colour,u,v);
                if(!right)offsets.Boundary(1,colour,u,v);
                if(!up)offsets.Boundary(2,colour,u,v);
                if(!down)offsets.Boundary(3,colour,u,v);
                local.Add(k%SpatialFrame.W-x0,k/SpatialFrame.W-y0,colour,left,right,up,down);
                code[13]+=Math.Abs(u-.5)*2;code[14]+=Math.Abs(v-.5)*2;code[15]+=v;
            }
            for(int i=0;i<16;i++)code[i]/=points.Count;
            FormSignal.Finish(graded,code,points.Count,xSum/points.Count);
            code[16]=(double)points.Count/(w*h);code[17]=(double)w/(w+h);
            offsets.Finish(new FormSignal(code,graded),points.Count,w,h,xSum/points.Count,local);
            if(sample!=null){
                int first=y0*SpatialFrame.W+x0;
                var columns=FormGap.Between(f,group,first,1,SpatialFrame.W,w,h,points.Count);
                var rows=FormGap.Between(f,group,first,SpatialFrame.W,1,h,w,points.Count);
                sample.Axis=local.Axis.Read();
                sample.Area=new FormFootprint{X=x0+w*xSum/points.Count,Y=y0+h*code[15],Pixels=points.Count};
                var seen=new FormSignal(code,graded,offsets.Spread,offsets.Contrast,
                    offsets.Outline,offsets.CrossBands,offsets.Detail,sample.Axis);
                sample.ExtendedGap=null;
                sample.AcrossGap=FormGap.Estimate(gaps,x0,y0,w,h,points.Count,seen,local);
                sample.AcrossColumns=FormGap.Estimate(columns,x0,y0,w,h,points.Count,seen,local);
                sample.AcrossRows=FormGap.Estimate(rows,x0,y0,w,h,points.Count,seen,local);
                if(diagonal!=null){
                    if(gaps!=null)diagonal.UnionWith(gaps);
                    if(gaps==null||diagonal.Count>gaps.Count)
                        sample.ExtendedGap=FormGap.Estimate(diagonal,x0,y0,w,h,points.Count,seen,local);
                }
            }
            return code;
        }
        internal ParrotSight Silhouette(SpatialFrame f,Rectangle body,DateTime stamp){
            int w=x1-x0,h=y1-y0;
            if(points.Count<56||w<6||h<7||body.Width<=0||body.Height<=0)return null;
            var colours=new double[10];var occupied=new bool[54];int patches=0;
            double total=0,sum=0,squared=0,open=1-f.Eyes.Closure;
            if(!(open>0&&open<=1))return null;
            foreach(int k in points){
                int p=4*k;
                // Undo only the known eyelid attenuation for pigment. Keep
                // the contrast test on the light that reached the retina.
                int r=f.Bgr[p+2],g=f.Bgr[p+1],b=f.Bgr[p];
                var c=Color.FromArgb(f.SurfaceChannel(k,2,open),f.SurfaceChannel(k,1,open),
                    f.SurfaceChannel(k,0,open));
                double u=(k%SpatialFrame.W+.5-x0)/w,v=(k/SpatialFrame.W+.5-y0)/h;
                double weight=1/(1+9*((u-.5)*(u-.5)+(v-.5)*(v-.5)));
                colours[ParrotSight.PigmentBin(c)]+=weight;total+=weight;
                double l=.299*r+.587*g+.114*b;
                sum+=l;squared+=l*l;
                int cell=(int)(v*9)*6+(int)(u*6);
                if(!occupied[cell]){occupied[cell]=true;patches++;}
            }
            double mean=sum/points.Count,sd=Math.Sqrt(Math.Max(0,squared/points.Count-mean*mean));
            if(sd<4||patches<12)return null;
            for(int i=0;i<colours.Length;i++)colours[i]/=total;
            return new ParrotSight{Colors=colours,Bounds=body,CapturedUtc=stamp,
                Surface=new RetinalMotion(f,body,points)};
        }
    }

    internal sealed class EyeEvidence
    {
        internal readonly List<ParrotSight> Birds=new List<ParrotSight>();
        internal sealed class Sample
        {
            internal double[] Values,Graded,Spread,Contrast,Outline,CrossBands,Detail,Axis;
            internal FormSignal? AcrossGap,ExtendedGap,AcrossColumns,AcrossRows;
            internal FormOffsets Offsets;
            internal FormFootprint Area;
            internal bool External;
        }
        internal readonly List<Sample> Forms=new List<Sample>();
        internal static EyeEvidence Read(SpatialFrame f){
            var input=new EyeEvidence();
            var parts=EyeSurface.Split(f);
            for(int i=2;i<parts.Length;i++){
                if(parts[i]==null)continue;
                if(i==8||i>=16){
                    var proposal=i==8?null:f.Regions[i-16];
                    var sight=parts[i].Silhouette(f,i==8?f.Body:proposal.Bounds,i==8?f.MeshAt:proposal.CapturedUtc);
                    if(sight!=null){sight.MeshSample=i==8;input.Birds.Add(sight);}
                }else if(EyeSurface.IsForm(i)){
                    var sample=new Sample{External=i>=9&&i<=13};
                    var code=parts[i].Features(f,out sample.Graded,out sample.Offsets,sample);
                    if(code==null)continue;
                    var offsets=sample.Offsets;
                    sample.Values=code;sample.Spread=offsets.Spread;sample.Contrast=offsets.Contrast;
                    sample.Outline=offsets.Outline;sample.CrossBands=offsets.CrossBands;sample.Detail=offsets.Detail;
                    input.Forms.Add(sample);
                }
            }
            return input;
        }
    }

    // This tracker sees only accepted retinal regions. A repeated rendering
    // can remove a sighting, but cannot add hits or movement samples.
    internal sealed class EyeFlock
    {
        internal const double ContinuitySeconds=3;
        readonly FlockTracker tracker=new FlockTracker();
        DateTime lastMesh,lastCrop,delivered;
        internal DateTime At {get;private set;}
        internal int Count {get;private set;}
        internal PeerTrack[] Visible=new PeerTrack[0];
        internal void Reset(){
            tracker.Clear();Visible=new PeerTrack[0];Count=0;At=lastMesh=lastCrop=delivered=DateTime.MinValue;
        }
        internal void Observe(SpatialFrame frame){
            if(frame==null){Reset();return;}
            var items=frame.Evidence.Birds;
            if(items.Count==0){
                if(Count!=0)tracker.Update(items,frame.At.Ticks/(double)TimeSpan.TicksPerSecond);
                Visible=new PeerTrack[0];Count=0;At=frame.At;return;
            }
            // A fresh crop and a repeated mesh may coexist, or vice versa.
            // Their independent acquisition clocks must not gate one another.
            Predicate<ParrotSight> repeated=s=>s.CapturedUtc<=(s.MeshSample?lastMesh:lastCrop);
            bool fresh=items.Any(s=>!repeated(s));
            if(!fresh){
                tracker.Retain(items);
                var remaining=tracker.Visible;
                if(remaining.Length!=Visible.Length||Count!=items.Count)At=frame.At;
                Visible=remaining;Count=items.Count;return;
            }
            if((frame.At-At).TotalSeconds>ContinuitySeconds)tracker.Clear();
            tracker.Update(items,frame.At.Ticks/(double)TimeSpan.TicksPerSecond,repeated,ContinuitySeconds);
            foreach(var s in items){
                if(s.MeshSample){if(s.CapturedUtc>lastMesh)lastMesh=s.CapturedUtc;}
                else if(s.CapturedUtc>lastCrop)lastCrop=s.CapturedUtc;
            }
            Count=items.Count;At=frame.At;Visible=tracker.Visible;
        }
        internal bool Take(DateTime now){
            if(At<=delivered||!CareReading.Recent(now,At,ContinuitySeconds))return false;
            delivered=At;return true;
        }
    }
}
