using System;
using System.Collections.Generic;
using Limits=Tunek.HeatWaterBalance.Limits;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[][] FlightEnvelopeRows(){
            var level=new Limits(0,0);
            var samples=new[]{
                FlightWork.MechanicalRange(new Limits(1,1),level),
                FlightWork.MechanicalRange(new Limits(1,3),level),
                FlightWork.MechanicalRange(new Limits(3,3),level)};
            var oxygen=new Limits(1,2);
            var water=new[]{new Limits(-2,1),level};
            var dry=new[]{6,1};
            var caps=new double?[2];
            for(int i=0;i<2;i++)
                caps[i]=HeatWaterBalance.WorkCeiling(oxygen,dry[i],water[i],4,1,2);
            var possible=FlightWork.Reconcile(samples,caps);
            var rows=new List<double?[]>();
            for(int i=0;i<2;i++){
                double min=FlightWork.StepMinimum(possible[i],possible[i+1]);
                var loss=HeatWaterBalance.SharedEvaporation(oxygen,new Limits(dry[i]+min,null),water[i],4,1,2);
                rows.Add(new double?[]{i+1,possible[i].Low,possible[i].High,possible[i+1].Low,
                    possible[i+1].High,caps[i],min,loss.Value.Low,loss.Value.High});
            }
            return rows.ToArray();
        }
        // Independent grid with integral endpoints and integral capacities.
        // Every attainable extremum in this family has an integer witness.
        static void FlightEnvelopeChecks(){
            var rows=FlightEnvelopeRows();
            Check(rows[0][3]==1.5&&rows[0][4]==2.5&&rows[0][6]==1&&rows[1][6]==2&&
                rows[0][7]==0&&rows[0][8]==.5&&rows[1][7]==1.5&&rows[1][8]==2,
                "Önceki ve sonraki aralık birlikte ara enerjiyi ve iki buharlaşma aralığını sınırlıyor");

            var all=new List<Limits>();
            for(int x=0;x<=2;x++)for(int y=x;y<=2;y++)all.Add(new Limits(x,y));
            var samples=new Limits[4];var work=new double?[3];
            int passed=0,impossible=0;
            for(int n=0;n<34992;n++){
                int k=n;
                for(int i=0;i<4;i++){samples[i]=all[k%6];k/=6;}
                for(int i=0;i<3;i++){work[i]=k%3;k/=3;}
                var min=new[]{3,3,3,3};var max=new[]{-1,-1,-1,-1};var floors=new[]{3,3,3};
                var e=new int[4];var prefix=new[]{0,99,99,99};
                for(int code=0;code<81;code++){
                    int bits=code;bool ok=true;
                    for(int i=0;i<4;i++){
                        e[i]=bits%3;bits/=3;
                        if(e[i]<samples[i].Low||e[i]>samples[i].High||
                            i>0&&e[i]-e[i-1]>work[i-1]){ok=false;break;}
                    }
                    if(!ok)continue;
                    int sum=0;
                    for(int i=0;i<4;i++){
                        if(i>0)sum+=Math.Max(0,e[i]-e[i-1]);
                        prefix[i]=Math.Min(prefix[i],sum);
                        min[i]=Math.Min(min[i],e[i]);max[i]=Math.Max(max[i],e[i]);
                        if(i>0)floors[i-1]=Math.Min(floors[i-1],Math.Max(0,e[i]-e[i-1]));
                    }
                }
                var answer=FlightWork.Reconcile(samples,work);
                if((answer==null)!=(max[0]<0))throw new Exception("Sequence feasibility "+n);
                var path=FlightWork.LeastWorkPath(samples,work);
                if((path==null)!=(answer==null))throw new Exception("Path feasibility "+n);
                if(answer==null){impossible++;continue;}
                double cumulative=0;
                for(int i=0;i<4;i++){
                    if(i>0)cumulative+=Math.Max(0,path[i]-path[i-1]);
                    if(path[i]<samples[i].Low||path[i]>samples[i].High||i>0&&path[i]-path[i-1]>work[i-1]||
                        cumulative!=prefix[i])throw new Exception("Least prefix work "+n);
                    if(answer[i].Low!=min[i]||answer[i].High!=max[i]||
                        i>0&&FlightWork.StepMinimum(answer[i-1],answer[i])!=floors[i-1])
                        throw new Exception("Energy envelope "+n);
                }
                passed++;
            }
            Check(impossible>0&&passed>0&&passed+impossible==34992,
                "34.992 dizide tüm enerji uçları, olanaksız yollar ve her aralığın iş alt sınırı tam taramayla aynı");
            Check(passed>0&&impossible>0,"Aynı yolun her noktasına kadar harcanan en az iş, tamamlanabilen dizilerin taramasıyla aynı");
            var uncertain=new[]{new Limits(null,2),new Limits(),new Limits(3,null)};
            var choice=FlightWork.LeastWorkPath(new[]{new Limits(),new Limits(null,1),new Limits(4,null)},new double?[]{0,3});
            Check(choice[0]==4&&choice[1]==1&&choice[2]==4,"İlk enerji sınırsızken sonlu bir tanık seçiliyor, kaybedilen enerji geri kullanılmıyor");
            var narrowed=FlightWork.Reconcile(uncertain,new double?[]{1,1});
            Check(narrowed[0].Low==1&&narrowed[1].Low==2&&narrowed[1].High==3&&
                narrowed[2].High==4&&!uncertain[0].Low.HasValue&&!uncertain[1].High.HasValue&&
                FlightWork.Reconcile(uncertain,new double?[]{0,0})==null&&
                FlightWork.Reconcile(uncertain,new double?[]{1,null})==null,
                "Eksik ölçümler iki yandan sınırlanıyor, özgün veri korunuyor, olanaksız hesap ayrı kalıyor");
            int errors=0;
            try{FlightWork.Reconcile(new Limits[0],new double?[0]);}catch(ArgumentException){errors++;}
            try{FlightWork.Reconcile(uncertain,new double?[1]);}catch(ArgumentException){errors++;}
            try{FlightWork.Reconcile(uncertain,new double?[]{1,-1});}catch(ArgumentOutOfRangeException){errors++;}
            Check(errors==3,"Enerji örnekleri ile aralık bütçelerinin sayısı ve işareti doğrulanıyor");
        }
    }
}
