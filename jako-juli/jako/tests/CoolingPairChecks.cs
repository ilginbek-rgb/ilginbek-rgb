using System;
using System.Collections.Generic;
using Limits=Tunek.HeatWaterBalance.Limits;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[] CoolingPair(Limits first,Limits second){
            var level=new Limits(0,0);
            var samples=new[]{
                FlightWork.MechanicalRange(new Limits(1,1),level),
                FlightWork.MechanicalRange(new Limits(1,3),level),
                FlightWork.MechanicalRange(new Limits(3,3),level)};
            var oxygen=new Limits(1,2);
            var a=HeatWaterBalance.WorkCeiling(oxygen,6,new Limits(-2,1),4,1,2,first);
            var b=HeatWaterBalance.WorkCeiling(oxygen,1,level,4,1,2,second);
            var middle=FlightWork.Reconcile(samples,new[]{a,b});
            var path=FlightWork.LeastWorkPath(samples,new[]{a,b});
            return new double?[]{first.Low,first.High,second.Low,second.High,a,b,
                middle==null?null:middle[1].Low,middle==null?null:middle[1].High,
                path==null?(double?)null:Math.Max(0,path[1]-path[0]),
                path==null?(double?)null:Math.Max(0,path[2]-path[1])};
        }
        static double?[][] CoolingPairRows(){
            var rows=new List<double?[]>();
            for(int i=0;i<=10;i++)for(int j=0;j<=10;j++){
                double x=i*.05,y=1.5+j*.05;
                rows.Add(CoolingPair(new Limits(x,x),new Limits(y,y)));
            }
            rows.Add(CoolingPair(new Limits(.25,.5),new Limits(1.5,1.75)));
            return rows.ToArray();
        }
        static void CoolingPairChecks(){
            var rows=CoolingPairRows();
            int possible=0;
            for(int i=0;i<121;i++){
                var r=rows[i];
                bool ok=i%11>=i/11;
                if(!Near(r[4].Value,2-2*r[0].Value)||!Near(r[5].Value,2*r[2].Value-1)||
                    ok!=r[6].HasValue||ok!=r[7].HasValue||
                    ok&&(!Near(r[6].Value,5.5-2*r[2].Value)||!Near(r[7].Value,2.5-2*r[0].Value)))
                    throw new Exception("Cooling pair "+i);
                if(ok!=r[8].HasValue||ok!=r[9].HasValue||
                    ok&&(!Near(r[8].Value+r[9].Value,4)||!Near(r[8].Value,5-2*r[2].Value)))
                    throw new Exception("Coupled work "+i);
                if(ok)possible++;
            }
            Check(possible==66,"121 buharlaşma çiftinden 66 tanesi iki aralığın ortak hızına izin veriyor");
            var both=CoolingPair(new Limits(0,.5),new Limits(1.5,2));
            Check(both[8]==1&&both[9]==3,"Ayrı iş sınırları bir ve iki iken tek yol önce bir sonra üç birim iş gerektiriyor");
            var corner=rows[121];
            Check(corner[6]==2&&corner[7]==2&&corner[4]==1.5&&corner[5]==2.5,
                "İki buharlaşma aralığı daralınca tek ortak ara enerji kalıyor");

            // Exhaust the polygon independently. All corners lie on a
            // half-unit grid because slopes are 0, 1 or 2 and endpoints integral.
            var bounds=new List<Limits>();var nets=new List<Limits>();
            for(int i=0;i<=3;i++)for(int j=i;j<=3;j++)bounds.Add(new Limits(i,j));
            for(int i=-3;i<=2;i++)for(int j=i;j<=2;j++)nets.Add(new Limits(i,j));
            int total=0,found=0;
            foreach(var oxygen in bounds)foreach(var loss in bounds)foreach(var net in nets)
            foreach(int energy in new[]{1,2,4,6})for(int w=0;w<=2;w++)
            for(int latent=1;latent<=3;latent++)foreach(int dry in new[]{-1,0,3}){
                double? best=null;
                for(double v=oxygen.Low.Value;v<=oxygen.High;v+=.5)
                for(double e=loss.Low.Value;e<=loss.High;e+=.5){
                    double water=e-w*v,work=energy*v-latent*e-dry;
                    if(water>=net.Low&&water<=net.High&&work>=0)best=Math.Max(best??0,work);
                }
                var answer=HeatWaterBalance.WorkCeiling(oxygen,dry,net,energy,w,latent,loss);
                if(answer!=best)throw new Exception("Cooling bound "+total);
                if(best.HasValue)found++;
                total++;
            }
            Check(total==226800&&found==99476,
                "226.800 aralıkta su üretimi, soğuma ve oksijen birlikte taranınca aynı iş tavanı çıkıyor");
            var free=new Limits();var air=new Limits(null,2);
            Check(HeatWaterBalance.WorkCeiling(air,0,free,4,1,2,new Limits(1,null))==6&&
                HeatWaterBalance.WorkCeiling(air,0,new Limits(0,null),4,1,2,new Limits(null,1))==2&&
                HeatWaterBalance.WorkCeiling(air,0,new Limits(null,-1),4,0,2,free)==null&&
                HeatWaterBalance.WorkCeiling(air,0,new Limits(null,0),4,1,2,new Limits(2.1,null))==null,
                "Açık aralıklar, sıfır su üretimi ve erişilemeyen buharlaşma ayrılıyor");
            var fixedAir=new Limits(.3,.3);var exact=new Limits(.1,.1);var waterNet=new Limits(.2,.2);
            var tie=HeatWaterBalance.WorkCeiling(fixedAir,0,exact,4,1,1,new Limits(.4,.4));
            var miss=HeatWaterBalance.WorkCeiling(fixedAir,0,waterNet,4,1,1,new Limits(null,.4999999));
            bool rejected=false;
            try{HeatWaterBalance.WorkCeiling(air,0,free,4,1,2,new Limits(-1,0));}
            catch(ArgumentOutOfRangeException){rejected=true;}
            Check(rejected&&tie.HasValue&&Near(tie.Value,.8)&&!miss.HasValue,
                "Negatif kayıp reddediliyor, ondalık yuvarlama payı ölçülebilir açığı gizlemiyor");
        }
    }
}
