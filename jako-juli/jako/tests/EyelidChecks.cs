using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static byte[] EyePixels(Viewport3D view){
            var image=new RenderTargetBitmap(200,200,96,96,PixelFormats.Pbgra32);
            image.Render(view);
            var pixels=new byte[200*200*4];image.CopyPixels(pixels,800,0);
            return pixels;
        }
        static double EyeLight(byte[] pixels,int top,int bottom,int span){
            double sum=0;
            for(int y=100+top;y<=100+bottom;y++)for(int x=100-span;x<=100+span;x++){
                int p=4*(y*200+x);
                sum+=(pixels[p]+2*pixels[p+1]+pixels[p+2])*.25;
            }
            return sum/((bottom-top+1)*(2*span+1));
        }
        static void EyelidChecks(){
            int views=0,uncovered=0;double worst=1;
            foreach(int side in new[]{-1,1}){
                var eye=new EyeRig(side);
                var globe=(GeometryModel3D)eye.Root.Children[0];
                var material=globe.Material;
                var world=new Model3DGroup();AviaryGeometry.Light(world);world.Children.Add(eye.Root);
                var view=new Viewport3D{Width=200,Height=200};
                view.Children.Add(new ModelVisual3D{Content=world});
                view.Measure(new Size(200,200));view.Arrange(new Rect(0,0,200,200));view.UpdateLayout();
                foreach(double az in new[]{-.70,0,.70})foreach(double el in new[]{0.0,.38}){
                    var from=new Vector3D(side*Math.Cos(az)*Math.Cos(el),Math.Sin(el),Math.Sin(az)*Math.Cos(el));
                    view.Camera=new OrthographicCamera(eye.PupilCentre+from*3,-from,new Vector3D(0,1,0),.16);
                    eye.Pose(0,0,0,1);var open=EyePixels(view);
                    eye.Pose(0,0,1,1);var closed=EyePixels(view);
                    double lower=EyeLight(closed,0,16,12),upper=EyeLight(closed,-28,-22,8);
                    worst=Math.Min(worst,lower/upper);
                    if(EyeLight(closed,-4,5,5)<EyeLight(open,-4,5,5)+75)
                        throw new Exception("Kapalı gözün ortası göz bebeği kadar koyu");
                    if(az==0&&el==0&&EyeLight(closed,-18,-16,5)>lower-18)
                        throw new Exception("İki kapağın birleşim kıvrımı seçilmiyor");
                    // A change to the material behind the lids must not
                    // reach the pupil area, including at a grazing angle.
                    // WPF's 8-bit compositing can round by one code value.
                    globe.Material=globe.BackMaterial=new DiffuseMaterial(Brushes.Magenta);
                    var marked=EyePixels(view);
                    globe.Material=globe.BackMaterial=material;
                    for(int y=88;y<=112;y++)for(int x=88;x<=112;x++){
                        int p=4*(y*200+x);
                        for(int c=0;c<3;c++)if(Math.Abs(marked[p+c]-closed[p+c])>1){uncovered++;break;}
                    }
                    views++;
                }
                eye.Pose(0,0,0,1);
                if(eye.Closure!=0||eye.Root.Children.Count!=1)throw new Exception("Kapak göz açılınca geri çekilmedi");
            }
            Console.WriteLine("    Kapaklar · {0} açı, en düşük alt/üst aydınlık oranı {1:F3}, sızıntı {2} piksel",views,worst,uncovered);
            Check(views==12&&worst>.70&&uncovered==0,
                "İki gözde kapaklar göz bebeğini örtüyor, alt kapak karanlık bir açıklık gibi görünmüyor");
        }
    }
}
