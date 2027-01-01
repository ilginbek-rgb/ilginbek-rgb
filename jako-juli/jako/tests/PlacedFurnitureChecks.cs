using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static Model3DGroup ResidentFurniture(AviaryScene scene){
            var world=(Model3DGroup)((ModelVisual3D)scene.Children[0]).Content;
            return world.Children.OfType<Model3DGroup>().First();
        }
        static GeometryModel3D[] FootShadows(AviaryScene scene){
            var shadows=ResidentFurniture(scene).Children.OfType<GeometryModel3D>()
                .Where(g=>g.Material is DiffuseMaterial&&((DiffuseMaterial)g.Material).Brush is RadialGradientBrush).ToArray();
            if(shadows.Length!=2)throw new Exception("Temas gölgesi çifti bulunamadı");
            return shadows;
        }
        static int VisibleFootShadows(AviaryScene scene){
            return FootShadows(scene).Count(g=>((DiffuseMaterial)g.Material).Brush.Opacity>0);
        }
        static void PlacedFurnitureChecks(){
            var size=new Size(632,400);
            var scenes=new[]{new AviaryScene(),new AviaryScene(),new AviaryScene()};
            foreach(var scene in scenes){
                scene.Measure(size);scene.Arrange(new Rect(size));scene.UpdateLayout();
            }
            // The unclipped control supplies the first immersion frame. One
            // rig leaves the bowl on that frame, the other returns to it.
            scenes[2].MobileView();
            var water=scenes.Select(scene=>ResidentFurniture(scene).Children.OfType<Model3DGroup>()
                .SelectMany(g=>g.Children.OfType<GeometryModel3D>()).Select(g=>g.Geometry as MeshGeometry3D)
                .Single(m=>m!=null&&m.Positions.Count==15*57)).ToArray();
            var calm=water[0].Positions.ToArray();
            Func<int,bool> wave=k=>water[k].Positions.Where((p,i)=>Math.Abs(p.Y-calm[i].Y)>1e-8).Any();
            var birds=new[]{Fresh(),Fresh(),Fresh()};
            foreach(var b in birds){b.Action=Act.Iciyor;b.Station=b.Target=Place.Suluk;b.Duration=10;b.WaterBowl=20;}
            var seed=birds[0].Seed;var intention=birds[0].Mind.Intention;
            bool dipped=false;var outside=new Vector(100,0);
            for(int i=1;i<200&&!dipped;i++){
                double age=i/40.0;
                foreach(var b in birds){b.Elapsed=(int)age;At(b,200+age);}
                scenes[0].Pose(birds[0]);dipped=wave(0);
                scenes[1].Pose(birds[1],b=>scenes[1].ComposeLocal(dipped?outside:new Vector()));
                scenes[2].Pose(birds[2],b=>scenes[2].ComposeMobile(dipped?new Vector():outside,new Rect(100,0,632,400)));
                if(wave(1)||wave(2)!=dipped)throw new Exception("Dalga son gaga konumuyla aynı karede oluşmadı");
            }
            Check(dipped&&birds.All(b=>b.Seed==seed&&b.Mind.Intention==intention&&b.WaterBowl==20&&
                b.Action==Act.Iciyor&&b.Target==Place.Suluk),"Suya giriş karesinde, iki çizim katmanında da yalnız son gaga konumu dalga üretiyor");
            var reader=new SurfaceReader();double error=0;
            for(int k=0;k<scenes.Length;k++){
                var scene=scenes[k];
                var frame=scene.SampleSurfaces(reader,scene.ReadEyes(),CameraEpoch);
                var surface=frame.Parts.Single(p=>p.Kind==6&&p.Points.Length==calm.Length);
                double height=PerchFurniture.Contents(birds[k],true).Y;
                for(int i=0;i<surface.Points.Length;i++)
                    error=Math.Max(error,Math.Abs(surface.Points[i].Y-height-water[k].Positions[i].Y));
            }
            Check(error<=1e-10,"Üç ayrı sahnede görsel ağa aktarılan suyun 855 köşesi de çizimdeki son yüksekliğinde");
            // Reuse one pose at the two small offsets allowed by the home support.
            var perched=Fresh();perched.Action=Act.Dinleniyor;perched.Station=perched.Target=Place.Tunek;
            At(perched,301);
            var home=scenes[0];
            Func<double[]> centres=()=>FootShadows(home).Select(g=>((MeshGeometry3D)g.Geometry).Positions.Average(p=>p.X)).ToArray();
            home.Pose(perched);var start=centres();
            foreach(int x in new[]{1,-1,0}){
                home.Pose(perched,b=>home.ComposeLocal(new Vector(x,0)));
                var placed=centres();
                Check(VisibleFootShadows(home)==2&&placed.Select((p,i)=>Near(p-start[i],x*.01)).All(ok=>ok),
                    "Küçük düzeltmede iki gölge aynı karede ayakla birlikte ilerliyor · "+x);
            }
        }
    }
}
