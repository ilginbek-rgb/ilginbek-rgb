using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Binary-exact rates chosen to cancel. The oxygen, evaporation
        // and heat coefficients serve only as arithmetic controls.
        static BodyFlux BalancedFlux(){
            return new BodyFlux{WorkOutW=.5,DryOutW=1.5,EvaporationMgPerSec=1,LatentJPerMg=2,
                DrinkingMgPerSec=.25,FoodWaterMgPerSec=0,OtherLossMgPerSec=.25};
        }
        static double?[][] BalancedExposureRows(){
            var rows=new List<double?[]>();
            foreach(int hz in new[]{1,4,10,20,25,30,50,60,100,120}){
                var x=new HeatWaterBalance();
                var f=BalancedFlux();
                double peakHeat=0,peakWater=0;
                for(int i=0;i<60*hz;i++){
                    x=x.AddOxygen(1.0/hz,f,1,4,1);
                    peakHeat=Math.Max(peakHeat,Math.Abs(x.StoredJ.Value));
                    peakWater=Math.Max(peakWater,Math.Abs(x.WaterChangeMg.Value));
                }
                rows.Add(new double?[]{hz,60*hz,peakHeat,peakWater,x.JointSeconds,
                    x.LongestJointSeconds,x.HeatAreaJs,x.WaterAreaMgs});
            }
            return rows.ToArray();
        }
        static void BalancedExposureChecks(){
            var rows=BalancedExposureRows();
            foreach(var row in rows)for(int i=2;i<row.Length;i++)
                if(row[i]!=0)throw new Exception("Drift in balanced trace at "+row[0]+" Hz");
            Check(rows.Length==10,"Dengeli akışlar on farklı örnekleme hızında ortak süre üretmiyor");
            double tiny=Math.Pow(2,-35);
            var f=BalancedFlux();f.DryOutW-=tiny;f.OtherLossMgPerSec+=tiny;
            var x=new HeatWaterBalance();
            for(int i=0;i<600;i++)x=x.AddOxygen(.1,f,1,4,1);
            Check(x.StoredJ==60*tiny&&x.WaterChangeMg==-60*tiny&&Near(x.JointSeconds.Value,60)&&
                Near(x.LongestJointSeconds.Value,60),"Küçük gerçek akış farkları altmış saniye boyunca korunuyor");
            var outflow=new BodyFlux{MetabolicW=0,DryOutW=1e16,WorkOutW=0,
                GainMgPerSec=1e16,OtherLossMgPerSec=0,EvaporationMgPerSec=0};
            var inflow=new BodyFlux{MetabolicW=1e16,DryOutW=0,WorkOutW=0,
                GainMgPerSec=0,OtherLossMgPerSec=1e16,EvaporationMgPerSec=0};
            x=new HeatWaterBalance().Add(1,inflow);
            x=JointStep(x,1,1).Add(1,outflow);
            Check(x.StoredJ==1&&x.WaterChangeMg==-1,"Büyük zıt akışların arasındaki küçük katkı kaybolmuyor");
            f=BalancedFlux();f.EvaporationMgPerSec=null;f.SkinMgPerSec=.25;f.RespiratoryMgPerSec=.75;
            x=new HeatWaterBalance();
            for(int i=0;i<600;i++)x=x.AddOxygen(.1,f,1,4,1);
            f.FoodWaterMgPerSec=null;
            var missing=x.AddOxygen(.1,f,1,4,1).AddOxygen(.1,BalancedFlux(),1,4,1);
            Check(x.StoredJ==0&&x.WaterChangeMg==0&&x.JointSeconds==0&&x.PeakStoredAt==0&&x.LowWaterAt==0&&
                missing.StoredJ==0&&missing.WaterChangeMg==null&&missing.JointSeconds==null,
                "Ayrı buharlaşma yolları dengeyi koruyor, eksik su kaydı daha sonra sıfıra dönmüyor");
        }
    }
}
