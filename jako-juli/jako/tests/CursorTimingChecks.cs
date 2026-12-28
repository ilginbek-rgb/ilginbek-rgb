using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        // The only source of measurement noise is quantizing the position
        // to screen pixels, optionally sampled with uneven frame intervals.
        static Bird CursorTrial(int hz,double size,double dx,double dy,bool rounded,string path,double phase=0,bool jitter=false,bool repeat=false){
            var b=Fresh();var s=b.Attention;int seed=b.Seed;var action=b.Action;
            for(int i=0;i<=hz*5;i++){
                double t=(i+(jitter&&i%hz!=0?.27*Math.Sin(i*2.73):0))/hz;
                SetAuditoryTime(b,400+t);
                double u=Math.Max(0,Math.Min(t-1,1));
                bool on=t>1&&t<=2;
                var site=ContactSite.Head;
                switch(path){
                    case "original":on=t>=1&&t<=2;u=t;break;
                    case "turn":u=Math.Min(u,1-u);break;
                    case "faster":u=u<=.5?u*.25:.125+1.75*(u-.5);break;
                    case "slower":u=u<=.5?u*1.75:.875+.25*(u-.5);break;
                    case "rest":u=Math.Min(u,.25)+Math.Max(0,u-.75);break;
                    case "tap":u=t<1.5?0:1;break;
                    case "separate":
                        on=(t>1&&t<=1.25)||(t>2.75&&t<=3);
                        u=Math.Min(.25,u)+Math.Max(0,Math.Min(.25,t-2.75));break;
                    case "still":u=0;break;
                    case "cross":if(t>1.75)site=ContactSite.Beak;break;
                    case "outside":on=false;break;
                }
                double x=phase+u*dx*size,y=.27*phase+u*dy*size;
                var at=new Point(rounded?Math.Round(x):x,rounded?Math.Round(y):y);
                if(t>=2.5)b.Stress=.35;
                for(int j=0;j<(repeat?3:1);j++){
                    s.Touch.Sample(at,size,on?0:1,on?site:ContactSite.None,b.ObservationTime);
                    s.ObserveSenses(b,path!="break"||t<1.75||t>2.1,false);
                }
            }
            if(b.Action!=action||b.Seed!=seed||!b.Mind.Senses.Contact.Valid())
                throw new Exception("Dokunma deneyi seçim veya kayıt yapısını değiştirdi");
            return b;
        }
        static double CursorFraction(Bird b){
            var m=b.Mind.Senses.Contact;int k=2*HeadCue;
            if(m.Episodes[HeadCue]!=1||m.Episodes.Sum()!=1)throw new Exception("Beklenen tek baş teması");
            return m.Support[k+1]/(m.Support[k]+m.Support[k+1]);
        }
        static void CursorRegionChecks(){
            int wrong=0,shorter=0,longer=0,total=0;
            foreach(int hz in new[]{20,40,60,80,120,160})
            foreach(int size in new[]{100,150,200})
            foreach(bool diagonalFirst in new[]{false,true})
            foreach(bool diagonalLonger in new[]{false,true})
            foreach(bool switchSites in new[]{false,true})
            foreach(bool reverse in new[]{false,true}){
                var b=Fresh();var s=b.Attention;
                for(int i=0;i<=hz*4;i++){
                    double t=i/(double)hz;SetAuditoryTime(b,400+t);
                    double early=Life.Unit(2*(t-1)),late=Life.Unit(2*(t-1.5));
                    double straight=diagonalFirst?late:early,oblique=diagonalFirst?early:late;
                    double line=diagonalLonger?.21:.29;
                    double x=straight*line+(reverse?-.15:.15)*oblique,y=.2*oblique;
                    var p=new Point(Math.Round(x*size),Math.Round(y*size));
                    bool on=t>1&&t<=2;
                    var site=(diagonalFirst==(t<=1.5))!=switchSites?ContactSite.Beak:ContactSite.Head;
                    s.Touch.Sample(p,size,on?0:1,on?site:ContactSite.None,b.ObservationTime);
                    if(t>=2.5)b.Stress=.35;
                    s.ObserveSenses(b,true,false);
                }
                int target=diagonalLonger!=switchSites?BeakCue:HeadCue;
                var m=b.Mind.Senses.Contact;
                if(m.Episodes.Sum()!=1||!m.Valid())throw new Exception("Birden fazla bölgeye yazılan geçiş");
                if(m.Episodes[target]!=1){wrong++;if(diagonalLonger)longer++;else shorter++;}
                total++;
            }
            Console.WriteLine("    Bölge · yanlış {0}/{1}, kısa çapraz {2}, uzun çapraz {3}",wrong,total,shorter,longer);
            Check(total==288&&wrong==0,"Çapraz piksel basamakları daha kısa yüzeye fazladan deneyim taşımıyor");
        }
        static void CursorScaleChange(){
            int paths=0;
            foreach(double scale in new[]{.5,1.25,2.0})foreach(int direction in new[]{-1,1})
            foreach(bool brush in new[]{false,true})foreach(bool approach in new[]{false,true}){
                var b=Fresh();var s=b.Attention;
                var next=approach?ContactSite.None:ContactSite.Head;
                Action<int,double,double,ContactSite,double> sample=(frame,x,size,site,gap)=>{
                    SetAuditoryTime(b,400+frame*.1);
                    s.Touch.Sample(new Point(x,0),size,gap,site,b.ObservationTime);
                    s.ObserveSenses(b,true,false);
                };
                sample(0,0,100,ContactSite.None,1);
                sample(1,brush?5*direction:0,100,brush?ContactSite.Head:ContactSite.None,brush?0:1);
                double retained=s.Touch.Pressure(b.ObservationTime+.1);
                sample(2,300*direction,100*scale,next,approach?.2:0);
                if(s.Touch.Site!=next||s.Touch.Activity!=0||s.Touch.Travel!=0||
                    !Near(s.Touch.Pressure(b.ObservationTime),retained)||s.Touch.Salience(b.ObservationTime)>retained+1e-9)
                    throw new Exception("Ölçek değişiminde ölçülmemiş hareket dokunma sinyali üretti");
                double finish=(300+5*scale)*direction;
                sample(3,finish,100*scale,ContactSite.Head,0);
                if(!Near(s.Touch.Travel,.05)||s.Touch.Activity==0)throw new Exception("Yeni ölçekte izlenen hareket kayboldu");
                for(int i=4;i<=25;i++)sample(i,finish,100*scale,ContactSite.None,1);
                if(!Near(CursorFraction(b),.5/2.4))throw new Exception("Ölçekleri birleştiren hız beden belleğine yazıldı");
                paths++;
            }
            Check(paths==24,"24 ölçek geçişinde belirsiz aralık dokunma üretmiyor, önceki basınç sönüyor ve yeni hareket kendi ölçeğiyle öğreniliyor");
            foreach(double scale in new[]{.5,1.25,2.0}){
                var b=Fresh();
                for(int i=0;i<30;i++){
                    SetAuditoryTime(b,400+.1*i);
                    b.Attention.Touch.Sample(new Point(i<8?100:300,50),i<8?100:100*scale,
                        i<8?1:0,i<8?ContactSite.None:ContactSite.Head,b.ObservationTime);
                    b.Attention.ObserveSenses(b,true,false);
                }
                Check(b.Mind.Senses.Contact.Episodes.Sum()==0&&b.Attention.Touch.Pressure(b.ObservationTime)==0,
                    "Ölçek geçişinin ardından başta sabit duran imleç tek başına temas deneyimi oluşturmuyor · "+scale);
            }
        }
        static void CursorTimingChecks(){
            StrokeMotionChecks();
            CursorScaleChange();
            BrushPressureChecks();
            CursorRegionChecks();
            double worstPlain=0,worstPixel=0,error=0,worstExact=0;
            int cases=0;
            foreach(string path in new[]{"original","straight","turn","rest","faster","slower","cross"})
            foreach(int hz in new[]{20,40,80,160})
            foreach(double size in new[]{100.0,200.0})
            foreach(double v in new[]{.125,.25,.5,1.0,2.0})
            foreach(int direction in new[]{0,1,2})
            foreach(bool jitter in new[]{false,true}){
                double dx=v*(direction==0?1:(direction==1?-.6:.8)),dy=v*(direction==0?0:(direction==1?.8:-.6));
                // Equal durations at 1/4 and 7/4 of nominal speed contribute
                // 1/8 and 7/8 of the total distance, in either order.
                double target=path=="slower"||path=="faster"?
                    .125*Life.Unit(.25*v/2.4)+.875*Life.Unit(1.75*v/2.4):Life.Unit(v/2.4);
                double diff=Math.Abs(CursorFraction(CursorTrial(hz,size,dx,dy,true,path,.37,jitter))-target);
                worstPixel=Math.Max(worstPixel,diff);error+=diff;cases++;
                if(path=="original"||path=="straight"||path=="cross")worstPlain=Math.Max(worstPlain,diff);
                if(!jitter)worstExact=Math.Max(worstExact,Math.Abs(CursorFraction(CursorTrial(hz,size,dx,dy,false,path))-target));
            }
            Console.WriteLine("    İmleç · {0} dizi, ortalama {1:F6}, en büyük {2:F6}, düz {3:F6}, kesirli {4:E2}",
                cases,error/cases,worstPixel,worstPlain,worstExact);
            Check(cases==1680&&worstPlain<.006&&worstPixel<.04&&error/cases<.004,
                "Piksele yuvarlanan düz, çapraz, dönen, duraklayan ve hız değiştiren geçişlerde öğrenilen hız korunuyor");
            Check(worstExact<1e-7,"Kesirli konumlu 840 düzenli geçişin hız payı kuramsal değerle uyuşuyor");
            double original=0;int duplicates=0,ignored=0,fast=0,split=0;
            foreach(int hz in new[]{20,40,80,160})foreach(int scale in new[]{1,2}){
                int size=100*scale;
                var one=CursorTrial(hz,size,.25,0,true,"original");
                original=Math.Max(original,Math.Abs(CursorFraction(one)-.25/2.4));
                var repeated=CursorTrial(hz,size,.25,0,true,"original",repeat:true);
                if(one.Mind.Senses.Contact.Support.SequenceEqual(repeated.Mind.Senses.Contact.Support)&&
                    one.Mind.Senses.Contact.Weights.SequenceEqual(repeated.Mind.Senses.Contact.Weights)&&
                    repeated.Mind.Senses.Contact.Episodes.Sum()==1)duplicates++;
                foreach(string p in new[]{"still","break","outside"})
                    if(CursorTrial(hz,size,.25,0,true,p).Mind.Senses.Contact.Episodes.Sum()==0)ignored++;
                if(Near(CursorFraction(CursorTrial(hz,size,.25,0,true,"tap")),1))fast++;
                var two=CursorTrial(hz,size,.8,0,true,"separate").Mind.Senses.Contact;
                if(two.Episodes[HeadCue]==2&&two.Episodes.Sum()==2)split++;
            }
            Check(original<.005&&duplicates==8,
                "Saniyede çeyrek gövdelik temas ekran hızıyla hızlanmıyor, üçlü okuma aynı ağırlıkları bırakıyor");
            Check(fast==8&&split==8&&ignored==24,
                "Tek hızlı geçiş korunuyor, uzun ara iki deneyim bırakıyor, sabit, kopuk ve uzak izler öğrenilmiyor");
            double sparse=CursorFraction(CursorTrial(144,77,.08,0,true,"rest",.89));
            Check(Math.Abs(sparse-.08/2.4)<.03,
                "Duraklamanın iki yanındaki birkaç piksellik hareket hızlı bir okşama sayılmıyor");
        }
    }
}
