using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Tunek
{
    internal static class DroppingDrawing
    {
        internal const double Fall=.38;
        static int Seed(Trace mark){return unchecked((int)((long)mark.At*1103515245L+(long)Math.Round(mark.X*441)*1337L));}
        public static Point Landing(Trace mark){
            var random=new Random(Seed(mark));
            return new Point(31+441*mark.X+(random.NextDouble()-.5)*8,249+(random.NextDouble()-.5)*10);
        }
        static Path Closed(Point[] points,Brush fill){
            var shape=new StreamGeometry();
            using(var g=shape.Open()){
                int n=points.Length;g.BeginFigure(points[0],true,true);
                for(int i=0;i<n;i++){
                    var a=points[(i+n-1)%n];var b=points[i];var c=points[(i+1)%n];var d=points[(i+2)%n];
                    g.BezierTo(b+(c-a)/6,c-(d-b)/6,c,true,true);
                }
            }
            shape.Freeze();return new Path{Data=shape,Fill=fill};
        }
        static Path Patch(Random random,double x,double y,double rx,double ry,Brush fill){
            var points=new Point[15];double phase=random.NextDouble()*6;
            for(int i=0;i<points.Length;i++){
                double a=2*Math.PI*i/points.Length;
                double r=.94+.15*Math.Sin(3*a+phase)+.12*(random.NextDouble()-.5);
                points[i]=new Point(x+rx*r*Math.Cos(a),y+ry*r*Math.Sin(a));
            }
            return Closed(points,fill);
        }
        static readonly BitmapSource[] examples=LoadExamples();
        static BitmapSource[] LoadExamples(){
            using(var file=AviaryGeometry.Resource("Droppings")){
                var atlas=AviaryGeometry.Decode(file);
                var regions=new[]{new Int32Rect(121,174,561,247),new Int32Rect(829,150,589,302),
                    new Int32Rect(151,606,452,277),new Int32Rect(853,594,560,297)};
                var result=new BitmapSource[regions.Length];
                for(int i=0;i<result.Length;i++){
                    var crop=new CroppedBitmap(atlas,regions[i]);
                    result[i]=new TransformedBitmap(crop,new ScaleTransform(.32,.32));result[i].Freeze();
                }
                return result;
            }
        }
        public static Canvas Mark(Trace trace,double age,bool simple)
        {
            var random=new Random(Seed(trace));var mark=new Canvas();var at=Landing(trace);
            Canvas.SetLeft(mark,at.X);Canvas.SetTop(mark,at.Y);
            double solids=Math.Max(.006,trace.Feces),size=Math.Min(11,4.0+4.0*Math.Sqrt(solids));
            double liquid=Math.Min(4,Math.Sqrt(Math.Max(0,trace.Liquid))),dry=1-Math.Exp(-Math.Max(0,age)/1100);
            if(!simple&&trace.Liquid>.0001){
                var edge=new RadialGradientBrush();
                edge.GradientStops.Add(new GradientStop(Color.FromArgb(22,94,98,85),0));
                edge.GradientStops.Add(new GradientStop(Color.FromArgb(40,108,115,102),.74));
                edge.GradientStops.Add(new GradientStop(Color.FromArgb(75,117,127,116),.92));
                edge.GradientStops.Add(new GradientStop(Color.FromArgb(6,159,165,155),1));
                var wet=Patch(random,0,0,size*.55+3.1*liquid,size*.30+1.6*liquid,edge);
                wet.Opacity=.90-.69*dry;mark.Children.Add(wet);
            }
            double fraction=trace.Urate/Math.Max(.001,trace.Feces+trace.Urate);
            int pick=random.Next(4);if(fraction>.30&&pick==1)pick=3;
            var bitmap=examples[pick];double width=(size+1.6)*(1.12+.30*random.NextDouble());
            double height=width*bitmap.PixelHeight/bitmap.PixelWidth*(.74+.28*random.NextDouble())/(1+.08*liquid);
            var body=new Image{Source=bitmap,Width=width,Height=height,Stretch=Stretch.Fill,
                RenderTransformOrigin=new Point(.5,.5),Opacity=.99-.11*dry};
            var pose=new TransformGroup();pose.Children.Add(new ScaleTransform(random.Next(2)==0?1:-1,1));
            pose.Children.Add(new RotateTransform(-28+56*random.NextDouble()));body.RenderTransform=pose;
            RenderOptions.SetBitmapScalingMode(body,BitmapScalingMode.HighQuality);
            Canvas.SetLeft(body,-width*.50);Canvas.SetTop(body,-height*.56);mark.Children.Add(body);
            return mark;
        }
        public static Path Falling(){
            var shape=new Path{Fill=Ink.Brush("#877F61"),Data=Geometry.Parse("M 0,0 Q 1.8,-1.7 2.8,0.2 C 3.2,1.8 1.2,3.8 0.3,4.8 Q -1,2.1 0,0 Z"),
                IsHitTestVisible=false,Visibility=Visibility.Hidden};
            return shape;
        }
    }
}
