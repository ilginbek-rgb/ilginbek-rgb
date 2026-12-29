using System;
using System.Collections.Generic;
using Limits=Tunek.HeatWaterBalance.Limits;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[][] FlightBudgetRows(){
            var rows=new List<double?[]>();
            var level=new Limits(0,0);
            var start=FlightWork.MechanicalRange(new Limits(1,1),level);
            var middle=FlightWork.MechanicalRange(new Limits(1,3),level);
            var end=FlightWork.MechanicalRange(new Limits(3,3),level);
            // Same totals, same dry exchange and storage in each column.
            // Move one mg of net water from the second interval to the first.
            for(int i=0;i<2;i++){
                var oxygen=new Limits(1,2);
                var a=HeatWaterBalance.WorkCeiling(oxygen,6,new Limits(-3+i,i),4,1,2);
                var b=HeatWaterBalance.WorkCeiling(oxygen,1,new Limits(1-i,1-i),4,1,2);
                var budget=HeatWaterBalance.WorkCeiling(new Limits(2,4),7,new Limits(-2,1),4,1,2);
                var reached=FlightWork.Reachable(start,middle,a);
                var last=FlightWork.Reachable(reached,end,b);
                rows.Add(new double?[]{i,a,b,budget,reached.GetValueOrDefault().High,
                    end.Low-b,last.HasValue?1:0});
            }
            return rows.ToArray();
        }
        static void FlightBudgetChecks(){
            FlightEnvelopeChecks();
            CoolingPairChecks();
            var rows=FlightBudgetRows();
            Check(rows[0][1]==2&&rows[0][2]==1&&rows[0][3]==5&&rows[0][4]==2.5&&rows[0][5]==3.5&&
                rows[0][6]==0&&rows[1][1]==2&&rows[1][2]==3&&rows[1][3]==5&&rows[1][6]==1,
                "Aynı oksijen, ısı ve su toplamıyla yalnız bir dağılım ortak ara hıza izin veriyor");
            // Integer oxygen and water. With w=0 or 1 every endpoint and
            // interior change of slope is on the independent enumeration grid.
            int matched=0;
            for(int left=0;left<=3;left++)for(int right=left;right<=3;right++)
            for(int c=-3;c<=2;c++)for(int d=c;d<=2;d++)
            for(int e=1;e<=3;e++)for(int w=0;w<=1;w++)for(int dry=-1;dry<=2;dry++){
                double? best=null;
                for(int v=left;v<=right;v++)for(int n=c;n<=d;n++){
                    int loss=w*v+n;
                    int work=e*v-2*loss-dry;
                    if(loss>=0&&work>=0)best=Math.Max(best??0,work);
                }
                var actual=HeatWaterBalance.WorkCeiling(new Limits(left,right),dry,new Limits(c,d),e,w,2);
                if(best!=actual)throw new Exception("Work bound "+matched);
                matched++;
            }
            Check(matched==5040,"5.040 aralıkta en yüksek iş bağımsız su ve oksijen taramasıyla aynı");
            var free=new Limits(null,null);var vRange=new Limits(1,3);
            var negative=HeatWaterBalance.WorkCeiling(vRange,8,free,2,1,2);
            var kink=HeatWaterBalance.WorkCeiling(vRange,0,new Limits(-4,-2),1,2,2);
            var noWater=HeatWaterBalance.WorkCeiling(vRange,0,new Limits(null,-1),2,0,2);
            Check(negative==null&&kink==2&&noWater==null&&
                HeatWaterBalance.WorkCeiling(vRange,-1,free,1,2,2)==4&&
                HeatWaterBalance.WorkCeiling(vRange,0,new Limits(1,null),2,0,2)==4,
                "Negatif iş bütçesi, sıfır su verimi, iç köşe ve açık sınırlar ayrılıyor");
            var exact=new Limits(1,1);
            var tie=HeatWaterBalance.WorkCeiling(exact,.1,new Limits(0,0),.3,.2,1);
            var shortfall=HeatWaterBalance.WorkCeiling(exact,.10000001,new Limits(0,0),.3,.2,1);
            var equal=FlightWork.Reachable(new Limits(.7,.7),new Limits(.9,.9),.2);
            var over=FlightWork.Reachable(new Limits(.7,.7),new Limits(.9,.9),.19999999);
            Check(tie==0&&!shortfall.HasValue&&equal.HasValue&&!over.HasValue,
                "Ondalık sınırda sıfır iş korunuyor, daha büyük açık reddediliyor");
            int errors=0;
            try{HeatWaterBalance.WorkCeiling(free,0,free,2,1,2);}catch(ArgumentException){errors++;}
            try{HeatWaterBalance.WorkCeiling(vRange,0,free,2,-1,2);}catch(ArgumentOutOfRangeException){errors++;}
            try{FlightWork.Reachable(vRange,free,-1);}catch(ArgumentOutOfRangeException){errors++;}
            try{FlightWork.Reachable(vRange,free,double.NaN);}catch(OverflowException){errors++;}
            Check(errors==4&&FlightWork.Reachable(null,vRange,3)==null&&FlightWork.Reachable(free,vRange,null)==null&&
                FlightWork.Reachable(free,vRange,0).Value.High==3,
                "Eksik oksijen tavanı reddediliyor, önceki aralık olanaksızsa sonraki adım onu kapatmıyor");
            int paths=0;
            var bounds=new List<Limits>();
            for(int a=0;a<=2;a++)for(int b=a;b<=2;b++)bounds.Add(new Limits(a,b));
            foreach(var first in bounds)foreach(var mid in bounds)foreach(var final in bounds)
            for(int a=0;a<=2;a++)for(int b=0;b<=2;b++){
                double? highest=null;
                for(int x=(int)first.Low;x<=first.High;x++)
                for(int y=(int)mid.Low;y<=mid.High;y++)
                for(int z=(int)final.Low;z<=final.High;z++){
                    if(y-x<=a&&z-y<=b)highest=Math.Max(highest??0,z);
                }
                var result=FlightWork.Reachable(FlightWork.Reachable(first,mid,a),final,b);
                if(result.GetValueOrDefault().High!=highest)throw new Exception("Unreachable energy "+paths);
                paths++;
            }
            Check(paths==1944,"1.944 üç noktalı enerji dizisinde paylaşılan ara değer bağımsız taramayla uyuşuyor");
        }
    }
}
