using System;
using System.Collections.Generic;
using Limits=Tunek.HeatWaterBalance.Limits;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[][] FlightWorkRows(){
            var rows=new List<double?[]>();
            var zero=new Limits(0,0);
            var one=new Limits(1,1);
            var three=new Limits(3,3);
            // Equal units across all cases. These oxygen factors are
            // deliberately simple arithmetic choices for this fixture.
            for(int i=0;i<6;i++){
                var work=new FlightWork();
                work.Observe(one,zero);
                if(i==1)work.Observe(new Limits(1,3),zero);
                if(i==2)work.Observe(three,zero);
                double h=i==3?.5:i==4?-.5:0;
                work.Observe(i==0||i==2?one:three,new Limits(h,h));
                var water=work.Evaporation(new Limits(9,11),15,zero,4,1,2);
                rows.Add(new double?[]{i,work.MinimumJ,water.HasValue?1:0,
                    water.GetValueOrDefault().Low,water.GetValueOrDefault().High});
            }
            return rows.ToArray();
        }
        static void FlightWorkChecks(){
            FlightBudgetChecks();
            var rows=FlightWorkRows();
            Check(rows[0][1]==0&&rows[0][3]==9&&rows[0][4]==11&&
                rows[1][1]==4&&rows[1][3]==9.5&&rows[1][4]==11&&rows[5][1]==rows[1][1],
                "Ortak ara hız iki kez seçilmiyor, mekanik iş ısı ve su hesabını aynı oksijenle sınırlıyor");
            Check(rows[2][1]==4&&rows[2][3]==9.5&&rows[2][4]==11&&Near(rows[3][1].Value,8.905)&&
                rows[3][2]==0&&rows[3][3]==null&&rows[3][4]==null&&
                rows[4][1]==0&&rows[4][3]==9&&rows[4][4]==11,
                "Hızlanma ve yükseklik birlikte ele alınıyor, yavaşlama önceki işi geri ödemiyor");
            var work=new FlightWork();
            var zero=new Limits(0,0);var any=new Limits();
            work.Observe(new Limits(null,1),new Limits(null,-.5));
            work.Observe(any,any);
            work.Observe(new Limits(3,null),new Limits(0,null));
            double first=work.MinimumJ;
            work.Observe(new Limits(3,null),new Limits(0,null));
            var unknown=work.Evaporation(new Limits(9,11),null,zero,4,1,2);
            Check(Near(first,8.905)&&first==work.MinimumJ&&unknown.Value.Low==9&&unknown.Value.High==11,
                "Eksik ara ölçüm dış sınırları silmiyor, bilinmeyen ısı kaybına sıfır atanmıyor");
            int failed=0;
            try{work.Observe(new Limits(-1,2),zero);}catch(ArgumentOutOfRangeException){failed++;}
            try{work.Observe(new Limits(double.MaxValue,null),zero);}catch(OverflowException){failed++;}
            try{work.Observe(zero,new Limits(null,double.MaxValue));}catch(OverflowException){failed++;}
            Check(failed==3&&first==work.MinimumJ,"Geçersiz hız ve sayısal taşma önceki iş hesabını değiştirmiyor");

            // Exhaustive assignments on three speeds. Each interval endpoint
            // belongs to the grid, so every best clamped value is on it too.
            var bounds=new List<Limits>();
            for(int a=0;a<=4;a+=2)for(int b=a;b<=4;b+=2)bounds.Add(new Limits(a,b));
            var set=new Limits[4];
            int matched=0;
            for(int i=0;i<1296;i++){
                int mask=i;
                var trace=new FlightWork();
                for(int j=0;j<4;j++){
                    set[j]=bounds[mask%6];mask/=6;
                    trace.Observe(set[j],zero);
                }
                double best=double.PositiveInfinity;
                for(int path=0;path<81;path++){
                    double spent=0,previous=0;
                    bool feasible=true;mask=path;
                    for(int j=0;j<4;j++){
                        double v=2*(mask%3);mask/=3;
                        if(v<set[j].Low||v>set[j].High){feasible=false;break;}
                        if(j>0&&v>previous)spent+=(v-previous)*(v+previous)/2;
                        previous=v;
                    }
                    if(feasible)best=Math.Min(best,spent);
                }
                if(best==trace.MinimumJ)matched++;
            }
            Check(matched==1296,"1.296 hız aralığı dizisinde alt sınır bağımsız tam taramayla uyuşuyor");
        }
    }
}
