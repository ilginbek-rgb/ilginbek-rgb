using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;

namespace Tunek
{
    // The neck skin twists with the vertebrae, but the visible tips of overlapping
    // feathers can slide across the row below. Give the tips a separate UV frame.
    sealed class NapeTract:AviaryGeometry
    {
        readonly MeshGeometry3D mesh=new MeshGeometry3D();
        readonly MeshGeometry3D skin;
        readonly List<int> roots=new List<int>();
        readonly List<double> arc=new List<double>(),weight=new List<double>();
        internal readonly GeometryModel3D Model;
        static readonly Material surface=MakeSurface();
        static Material MakeSurface(){
            BitmapSource source;
            using(var file=Resource("Nape"))source=Decode(file);
            var group=new DrawingGroup();
            var opacity=new LinearGradientBrush(Colors.Transparent,Colors.Transparent,90);
            opacity.GradientStops.Add(new GradientStop(Color.FromArgb(185,0,0,0),.23));
            opacity.GradientStops.Add(new GradientStop(Color.FromArgb(229,0,0,0),.49));
            opacity.GradientStops.Add(new GradientStop(Color.FromArgb(168,0,0,0),.77));
            group.OpacityMask=opacity;
            group.Children.Add(new ImageDrawing(source,new Rect(0,0,1,1)));
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){
                dc.PushTransform(new ScaleTransform(384,384));dc.DrawDrawing(group);dc.Pop();
            }
            var tile=new RenderTargetBitmap(384,384,96,96,PixelFormats.Pbgra32);
            tile.Render(visual);tile.Freeze();
            var brush=new ImageBrush(tile){TileMode=TileMode.FlipX,ViewportUnits=BrushMappingMode.Absolute,
                Viewport=new Rect(0,0,1,1)};
            RenderOptions.SetBitmapScalingMode(brush,BitmapScalingMode.HighQuality);
            var material=new DiffuseMaterial(brush);material.Freeze();return material;
        }
        internal NapeTract(MeshGeometry3D skin){
            this.skin=skin;
            var indices=new Dictionary<int,int>();
            for(int i=0;i<skin.TriangleIndices.Count;i+=3){
                double low=1,high=0,min=4,max=-4;
                for(int j=0;j<3;j++){
                    var p=skin.Positions[skin.TriangleIndices[i+j]];
                    double w=SkinPatch.HeadWeight(p),a=Math.Atan2(p.X,FeedingPose.Neck.Z-p.Z);
                    low=Math.Min(low,w);high=Math.Max(high,w);min=Math.Min(min,a);max=Math.Max(max,a);
                }
                if(low>=1||high<=0)continue;
                for(int j=0;j<3;j++){
                    int index=skin.TriangleIndices[i+j],v;
                    var p=skin.Positions[index];
                    double angle=Math.Atan2(p.X,FeedingPose.Neck.Z-p.Z);
                    bool wrap=max-min>Math.PI&&angle<0;
                    int key=wrap?~index:index;
                    if(!indices.TryGetValue(key,out v)){
                        indices[key]=v=roots.Count;roots.Add(index);
                        arc.Add(angle+(wrap?2*Math.PI:0));weight.Add(SkinPatch.HeadWeight(p));
                    }
                    mesh.TriangleIndices.Add(v);
                }
            }
            mesh.TriangleIndices.Freeze();
            Model=new GeometryModel3D(mesh,surface){BackMaterial=surface};
        }
        internal static double TipU(double angle,double w,double turn){
            return .5+(angle-.88*(w-.5)*turn)*(6/(2*Math.PI));
        }
        internal void Pose(double degrees){
            var positions=new Point3DCollection(roots.Count);var normals=new Vector3DCollection(roots.Count);
            var uv=new PointCollection(roots.Count);var ps=skin.Positions;var ns=skin.Normals;
            double turn=degrees*Math.PI/180;
            for(int i=0;i<roots.Count;i++){
                int j=roots[i];double w=weight[i];var n=ns[j];
                positions.Add(ps[j]+(.016*w*(1-w))*n);normals.Add(n);
                uv.Add(new Point(TipU(arc[i],w,turn),1-w));
            }
            mesh.Positions=positions;mesh.Normals=normals;mesh.TextureCoordinates=uv;
        }
    }
}
