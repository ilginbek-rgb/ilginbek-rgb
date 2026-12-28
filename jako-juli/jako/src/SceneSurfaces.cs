using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Detached arrays only. No worker reads a live WPF model or dispatcher.
    internal sealed class MeshPart
    {
        internal Point3D[] Points;
        internal int[] Indices,Colours;
        internal int Kind;
        internal bool Inside;
    }
    internal sealed class MeshFrame
    {
        internal readonly DateTime At;
        internal readonly List<MeshPart> Parts=new List<MeshPart>();
        internal MeshFrame(DateTime at){At=at;}
    }
    internal sealed class SurfaceReader
    {
        sealed class Texture
        {
            internal int Width,Height;
            internal int[] Pixels;
            internal int Colour;
            internal void Read(Material mat){
                var many=mat as MaterialGroup;
                if(many!=null){
                    foreach(var layer in many.Children)if(layer is DiffuseMaterial){Read(layer);return;}
                }
                var diffuse=mat as DiffuseMaterial;
                var brush=diffuse==null?null:diffuse.Brush;
                var solid=brush as SolidColorBrush;
                if(solid!=null){var c=solid.Color;Colour=c.R<<16|c.G<<8|c.B;return;}
                var picture=brush as ImageBrush;
                var src=picture==null?null:picture.ImageSource as BitmapSource;
                if(src==null){Colour=0x777777;return;}
                double scale=Math.Min(1,512.0/Math.Max(src.PixelWidth,src.PixelHeight));
                if(scale<1)src=new TransformedBitmap(src,new ScaleTransform(scale,scale));
                Width=src.PixelWidth;Height=src.PixelHeight;Pixels=new int[Width*Height];
                new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0).CopyPixels(Pixels,4*Width,0);
            }
            internal int At(Point uv){
                if(Pixels==null)return Colour;
                int x=(int)((uv.X-Math.Floor(uv.X))*(Width-1));
                int y=(int)((uv.Y-Math.Floor(uv.Y))*(Height-1));
                return Pixels[y*Width+x]&0xffffff;
            }
        }
        sealed class Cached
        {
            internal int[] Colours,Indices;
            internal Point3D[] Fixed;
            internal PointCollection UV;
            internal Material Material;
            internal MeshGeometry3D Mesh;
        }
        readonly ConditionalWeakTable<Material,Texture> materials=new ConditionalWeakTable<Material,Texture>();
        readonly ConditionalWeakTable<GeometryModel3D,Cached> parts=new ConditionalWeakTable<GeometryModel3D,Cached>();
        static Texture Load(Material m){var t=new Texture();t.Read(m);return t;}
        internal void Add(MeshFrame frame,Model3D model,Matrix3D parent,int kind,bool inside,Plumage bird,PerchFurniture furniture){
            var tr=model.Transform.Value;tr.Append(parent);
            if(bird!=null&&bird.InsideHead(model))inside=true;
            var group=model as Model3DGroup;
            if(group!=null){
                foreach(var part in group.Children)Add(frame,part,tr,kind,inside,bird,furniture);
                return;
            }
            var shape=model as GeometryModel3D;
            if(shape==null||shape.Material==null)return;
            var mesh=shape.Geometry as MeshGeometry3D;
            if(mesh==null||mesh.Positions.Count<3||mesh.TriangleIndices.Count<3)return;
            if(furniture!=null){
                // This translucent shading lies on the wood. Exporting it as
                // another solid makes a grey patch occlude the true surface.
                if(furniture.IsContactShadow(shape))return;
                var bowl=furniture.BowlFor(shape);
                if(bowl.HasValue)kind=(bowl.Value==Place.Suluk?4:3)+(furniture.IsContents(shape)?2:0);
            }
            var cache=parts.GetValue(shape,k=>new Cached());
            var points=mesh.Positions;var uv=mesh.TextureCoordinates;
            if(cache.Mesh!=mesh||cache.Indices.Length!=mesh.TriangleIndices.Count){
                cache.Mesh=mesh;cache.Indices=new int[mesh.TriangleIndices.Count];mesh.TriangleIndices.CopyTo(cache.Indices,0);
                cache.Fixed=null;cache.Colours=null;
            }
            if(cache.Colours==null||cache.Colours.Length!=points.Count||cache.UV!=uv||cache.Material!=shape.Material){
                var colour=materials.GetValue(shape.Material,Load);
                cache.UV=uv;cache.Material=shape.Material;cache.Colours=new int[points.Count];
                for(int i=0;i<points.Count;i++)cache.Colours[i]=colour.At(uv.Count==points.Count?uv[i]:new Point());
            }
            if(cache.Fixed==null&&mesh.IsFrozen){cache.Fixed=new Point3D[points.Count];points.CopyTo(cache.Fixed,0);}
            var world=new Point3D[points.Count];
            if(cache.Fixed==null)points.CopyTo(world,0);else Array.Copy(cache.Fixed,world,points.Count);
            tr.Transform(world);
            frame.Parts.Add(new MeshPart{Points=world,Indices=cache.Indices,Colours=cache.Colours,Kind=kind,Inside=inside});
        }
    }
}
