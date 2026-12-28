using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void VisualReturnChecks(){
            var cup=new[]{Cutout(41,0,0)};var empty=new RoomItem[0];
            int n=0,lost=0,extra=0,wrong=0;
            // Independent delivery lags can put either end of the interval
            // on the adjacent floating point value. Only the captures count.
            foreach(double origin in new[]{9.0,11,50,110,1000,65519,1073741807,2147483631})
            foreach(double first in new[]{.01,.1,.3,1.1,1.8,2.499})
            foreach(double second in new[]{.03,.08,.2,.9,1.8,2.499})
            for(int p=0;p<12;p++)foreach(int side in new[]{-1,0,1}){
                var b=Fresh();var s=b.Attention.Language;var m=b.Mind.Vision;
                double t=origin+.05*p,end=t+25+side*.000001;
                At(b,t-1+first);CameraView(b,cup,first);
                At(b,t+first);CameraView(b,cup,first);
                At(b,t+4);CameraView(b,empty);
                At(b,end-1+second);CameraView(b,cup,second);
                At(b,end+second);CameraView(b,cup,second);CameraView(b,cup,second);
                var item=s.Begin(b,"t");bool accepted=m.Encounters[41]==2;
                if(!accepted&&side>=0)lost++;
                if(accepted&&side<0)extra++;
                bool consumed=item.Field!=null&&item.Field.Consume();
                if((item.Example!=null)!=accepted||consumed!=accepted||item.Field!=null&&item.Field.Consume()||
                    !Near(m.Last[41],accepted?end:t)||!m.Valid(b.ObservationTime))wrong++;
                n++;
            }
            Console.WriteLine("    Yeniden görüş · {0} dizi, eksik {1}, fazla {2}, örnek veya zaman hatası {3}",n,lost,extra,wrong);
            Check(n==10368&&lost+extra+wrong==0,"25 saniyede yeniden doğrulanan nesne bir örnek veriyor, bir mikrosaniye önceki tekrar vermiyor");
            VisualReturnControls(cup);
        }
        static void VisualReturnControls(RoomItem[] cup){
            int good=0;
            foreach(int fps in new[]{1,2,5,10,20})foreach(double origin in new[]{11.05,1000.1,2147483631.2}){
                var b=Fresh();var s=b.Attention.Language;var m=b.Mind.Vision;
                for(int i=0;i<=55*fps;i++){
                    At(b,origin+(double)i/fps);CameraView(b,cup);CameraView(b,cup);
                }
                if(m.Encounters[41]!=1||!Near(m.Last[41],origin+1.0/fps)||s.Begin(b,"t").Example!=null)continue;
                At(b,origin+56);CameraView(b,new RoomItem[0]);
                At(b,origin+57);CameraView(b,cup);CameraView(b,cup);
                if(m.Encounters[41]!=1)continue;
                At(b,origin+58);CameraView(b,cup);
                if(m.Encounters[41]==2&&s.Begin(b,"t").Example!=null)good++;
            }
            Check(good==15,"55 saniye kesintisiz görünüm tek karşılaşma, ayrılma ve iki yeni kare ikinci karşılaşma");
            var memory=new VisualLearning();bool valid=memory.Appear(41,100.125);
            foreach(double bad in new[]{0,100.125,125.125-1e-7,double.NaN,double.PositiveInfinity,double.NegativeInfinity})
                valid&=!memory.Appear(41,bad)&&memory.Last[41]==100.125&&memory.Encounters[41]==1;
            Check(valid&&memory.Appear(42,100.125)&&memory.Appear(41,125.125)&&memory.Valid(125.125),
                "Eski, geçersiz ve erken kayıtlar bekleyişi uzatmıyor, farklı nesnelerin saatleri ayrı");
        }
    }
}
