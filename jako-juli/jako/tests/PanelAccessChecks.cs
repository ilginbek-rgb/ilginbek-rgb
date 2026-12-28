using System;
using System.Linq;
using System.Windows;
using Forms=System.Windows.Forms;

namespace Tunek
{
    public static partial class Checks
    {
        static void PanelAccessChecks(){
            foreach(int size in new[]{16,20,24,32,40,48,64}){
                using(var glyph=JakoIcon.Load(size))
                using(var pixels=glyph.ToBitmap()){
                    if(glyph.Width!=size||glyph.Height!=size||pixels.GetPixel(0,0).A>0||
                       pixels.GetPixel(size/2,size/2).A!=255)throw new Exception("Tepsi simgesi "+size);
                }
            }
            Check(true,"Jako simgesi farklı ekran ölçekleri için saydam kenarlı yedi boyutta okunuyor");
            Check(PanelAccess.Opens(Forms.MouseButtons.Left)&&!PanelAccess.Opens(Forms.MouseButtons.Right)&&
                !PanelAccess.Opens(Forms.MouseButtons.Middle),"Tepsi simgesindeki tek sol tık izlemeyi açar, sağ tık menüye ayrılır");
            string id=@"Local\Tunek.Test."+Guid.NewGuid().ToString("N");
            using(var host=new PanelRequest(id))using(var second=new PanelRequest(id)){
                Check(!host.Take(),"Açılışta bekleyen panel isteği yok");
                second.Request();second.Request();
                Check(host.Take()&&!host.Take(),"İkinci açılışın tekrarlı isteği çalışan tek oturuma ulaşır");
            }
            var b=Fresh();b.Feeding.HandOver();
            int created=0,calls=0;double now=5;var utc=DateTime.UtcNow;
            PanelAccess panel=null;
            panel=new PanelAccess(delegate{
                created++;
                return new CareWindow(()=>CareReading.Read(b,utc,panel.Signals,true,true,utc,1,true,false,utc,1),
                    task=>{calls++;return "";}){ShowActivated=false,ShowInTaskbar=false,Opacity=0};
            },()=>now);
            try{
                panel.Open();var first=panel.Current;
                panel.Open();
                Check(first.IsVisible&&ReferenceEquals(first,panel.Current)&&created==1&&first.Icon!=null,
                    "İki açma isteği aynı simgeli pencereyi gösterir");
                panel.Signals.Decode(6,6,new[]{"geçici"},false);
                first.WindowState=WindowState.Minimized;
                now=9;panel.Open();
                Check(first.WindowState==WindowState.Normal&&first==panel.Current&&panel.Signals.Opened==now&&
                    panel.Signals.Last(9)=="","Küçültülmüş panel geri gelir, eski sözcükler geri gelmez");
                first.Close();Check(panel.Current==null&&Double.IsInfinity(panel.Signals.Opened),
                    "Pencerenin çarpısı eski panel ve duyu bağlantılarını bırakır");
                now=15;panel.Open();
                Check(panel.Current!=null&&panel.Current.IsVisible&&first!=panel.Current&&created==2&&panel.Signals.Opened==15,
                    "Çarpıdan sonra tek tıklamanın açma yolu yeni ve güncel bir panel oluşturur");
                panel.Current.Hide();panel.Open();
                Check(panel.Current.IsVisible&&created==2,"Gizlenmiş panel tekrar gösterilir");
                for(int i=0;i<5;i++){panel.Close();panel.Open();}
                Check(created==7&&calls==0&&b.Seed==77&&b.Time==0&&b.WaterBowl==28&&b.Bowl.Sum()==20,
                    "Kapatıp açma döngüsü bakım işlemi, uyaran veya kuş kararı üretmez");
            }finally{panel.Close();}
            var s=new CareSignals();s.Begin(2);
            s.Sound(utc,true,false,0);double minimum=s.Level(utc);
            s.Sound(utc,true,true,16384);double loud=s.Level(utc);
            s.Sound(utc.AddMilliseconds(50),true,false);
            Check(minimum==0&&loud>.91&&loud<.92&&s.Level(utc.AddMilliseconds(70))==loud&&s.Level(utc.AddSeconds(1))<0,
                "Ses ölçeri son geçerli örneği kullanır, bayat veya eksik veriyi sessizlik saymaz");
            s.Sound(utc,true,true,4096);s.Sound(utc,false,false);
            Check(!s.Active(utc)&&s.Level(utc)<0,"Dinleme durduğunda ses ölçeri ve etkinlik işareti sıfırlanır");
        }
    }
}
