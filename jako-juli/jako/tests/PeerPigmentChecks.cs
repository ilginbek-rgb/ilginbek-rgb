using System;
using System.Drawing;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Four flat strips with edges on the body grid. Only the optics vary.
        static SpatialFrame StripeSight(DateTime at,double closure,int[] colours,PeerCrop crop=null){
            var eye=EyeSample(0,0,closure);eye.EyeDepth=-1;
            var body=new Rectangle((int)eye.Desktop.X-36,(int)eye.Desktop.Y-45,72,90);
            var mesh=new WireScene{Session="sample",At=at,PerchY=eye.Desktop.Y,
                Vertices=new Point3D[16],Colours=new int[16],
                Group=Enumerable.Repeat((byte)1,16).ToArray(),Indices=new int[24]};
            for(int i=0;i<4;i++){
                for(int j=0;j<4;j++){
                    int x=body.Left+18*i+(j==1||j==2?18:0);
                    mesh.Vertices[4*i+j]=new Point3D(x,j<2?body.Top:body.Bottom,0);
                    mesh.Colours[4*i+j]=colours[i];
                }
                int a=4*i;
                new[]{a,a+1,a+2,a,a+2,a+3}.CopyTo(mesh.Indices,6*i);
            }
            var frame=new SpatialRetina(eye,at).Observe(new RetinalField(32,18,RetinalAim.Centre,at),
                null,mesh,crop==null?null:new[]{crop});
            frame.Body=body;frame.Evidence=EyeEvidence.Read(frame);
            return frame;
        }

        static void PeerPigmentChecks(){
            var at=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            var grey=new[]{0x3F3F3F,0x7F7F7F,0xBFBFBF,0xE1E1E1};
            var clear=StripeSight(at,0,grey);
            var half=StripeSight(at,.5,grey);
            var a=clear.Evidence.Birds.Single();var b=half.Evidence.Birds.Single();
            var x=a.Surface.Pigments;var y=b.Surface.Pigments;
            int shifted=Enumerable.Range(0,x.Length).Count(i=>x[i]!=y[i]);
            Check(a.Surface.Broad&&x.All(v=>v>0)&&x.Distinct().Count()==4&&
                clear.LidFractions==null&&clear.Source.SequenceEqual(half.Source)&&
                clear.Bgr.Sum(v=>(long)v)>half.Bgr.Sum(v=>(long)v),
                "Aynı 3B şeritlerin dört gri tonu seçiliyor, kısık gözde yalnızca ışık azalıyor");
            Check(shifted==0&&RetinalMotion.SharedDifference(x,y)==0&&a.Colors.SequenceEqual(b.Colors),
                "Yarı kapalı gözde aynı tüy örüntüsünün renk sınıfı değişen hücre sayısı "+shifted+"/"+x.Length);
            var change=a.Surface.Compare(b.Surface,null);
            Check(change.Head==0&&change.Body==0&&change.Colour==0,
                "Sabit desenin aydınlık farkı hareket veya renk değişimi üretmiyor");
            var warm=new[]{0x3F3F3F,0x7F7F7F,0xBFBFBF,0xBD271D};
            var c=StripeSight(at,.5,warm).Evidence.Birds.Single();
            var d=StripeSight(at,0,warm).Evidence.Birds.Single();
            var delta=b.Surface.Compare(c.Surface,null);
            Check(c.Colors.SequenceEqual(d.Colors)&&c.Surface.Pigments.SequenceEqual(d.Surface.Pigments)&&
                !b.Colors.SequenceEqual(c.Colors)&&delta.Colour>0&&delta.Head>0&&delta.Body>0,
                "Tek bir şeridin rengi ve parlaklığı değiştiğinde iki göz açıklığı da farkı taşıyor");

            var boundary=new[]{0x3F3F3F,0x404040,0x8516CB,0xA58989};
            var reference=StripeSight(at,0,boundary).Evidence.Birds.Single();
            foreach(double closure in new[]{.02,.37,.55}){
                var dim=StripeSight(at,closure,boundary).Evidence.Birds.Single();
                Check(reference.Colors.SequenceEqual(dim.Colors)&&
                    reference.Surface.Pigments.SequenceEqual(dim.Surface.Pigments),
                    "Bitişik gri ve renk eşikleri korunuyor, göz kapağı kapanma oranı "+closure);
            }

            var track=new EyeFlock();
            for(int i=0;i<8;i++){
                var t=at.AddMilliseconds(300*i);
                track.Observe(StripeSight(t,i%2==0?0:.5,grey));
                track.Observe(StripeSight(t,.41,grey));
            }
            Check(track.Visible.Length==1&&track.Visible[0].Hits==8&&
                track.Visible[0].PigmentSamples==8&&track.Visible[0].ConsistentColour,
                "Sekiz bağımsız bakış aynı tüy rengini destekliyor, tekrar çizim ölçüm sayılmıyor");
            var faint=new[]{0x5F5F5F,0x696969,0x5F5F5F,0x696969};
            Check(StripeSight(at,0,faint).Evidence.Birds.Count==1&&
                StripeSight(at,.5,faint).Evidence.Birds.Count==0&&StripeSight(at,.56,grey).Evidence.Birds.Count==0,
                "Yetersiz kontrast veya fazla kapanan göz tüy belleğine kanıt eklemiyor");

            var crop=new PeerCrop{At=at,Width=2,Height=1,Bounds=new Rectangle(-910,-40,20,40),
                Bytes=new byte[]{63,63,63,255,191,191,191,255}};
            var mixed=StripeSight(at,.5,grey,crop);
            var patch=mixed.Evidence.Birds.Single(s=>!s.MeshSample);
            var exposed=mixed.Evidence.Birds.Single(s=>s.MeshSample).Surface.Pigments;
            var plain=new SpatialRetina(EyeSample(0,0,.5),at).Observe(
                new RetinalField(32,18,RetinalAim.Centre,at),null,null,new[]{crop});
            var alone=EyeEvidence.Read(plain).Birds.Single();
            Check(exposed.Contains((byte)0)&&RetinalMotion.SharedDifference(x,exposed)==0&&
                Enumerable.Range(0,x.Length).All(i=>exposed[i]==0||exposed[i]==x[i]),
                "Öndeki yama sadece görünür 3B hücreleri karşılaştırmaya bırakıyor");
            Check(mixed.LidFractions!=null&&plain.LidFractions==null&&
                Enumerable.Range(0,mixed.Source.Length).All(k=>mixed.Source[k]==8||mixed.LidFractions[k]==0)&&
                patch.Colors.SequenceEqual(alone.Colors)&&patch.Surface.Pigments.SequenceEqual(alone.Surface.Pigments),
                "Aynı karedeki 2B yama ve kamera 3B tüy renklerinin kesirli bilgisini almıyor");
        }
    }
}
