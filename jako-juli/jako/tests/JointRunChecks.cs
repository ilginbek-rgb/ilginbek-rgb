using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Arithmetic fixture, deliberately using exactly representable
        // factors. With oxygen at 1, heat changes at r and water at -r.
        static HeatWaterBalance JointStep(HeatWaterBalance x,int r,double dt){
            var f=new BodyFlux{DryOutW=2-r,WorkOutW=0,EvaporationMgPerSec=1,LatentJPerMg=2,
                OtherLossMgPerSec=1,DrinkingMgPerSec=1-r,FoodWaterMgPerSec=0};
            return x.AddOxygen(dt,f,1,4,1);
        }
        static double?[][] JointRunRows(){
            var rows=new List<double?[]>();
            foreach(string pattern in new[]{"+00-0+-","+0-0+0-"}){
                var x=new HeatWaterBalance();
                foreach(char c in pattern){
                    x=JointStep(x,c=='+'?1:c=='-'?-1:0,1);
                    rows.Add(new double?[]{x.Seconds,x.StoredJ,x.WaterChangeMg,x.JointSeconds,
                        x.JointHeatAreaJs,x.JointWaterAreaMgs,x.CurrentJointSeconds,x.LongestJointSeconds,
                        x.MetabolicJ,x.EvaporatedMg,x.GainMg,x.PeakStoredJ,x.LowWaterMg});
                }
            }
            return rows.ToArray();
        }
        static void JointRunChecks(){
            var rows=JointRunRows();
            var a=rows[6];var b=rows[13];
            Check(a[1]==0&&a[2]==0&&a[3]==6&&a[4]==4&&a[5]==4&&a[6]==0&&a[7]==4&&
                b[1]==0&&b[2]==0&&b[3]==6&&b[4]==4&&b[5]==4&&b[6]==0&&b[7]==3&&
                a[8]==28&&b[8]==28&&a[9]==7&&b[9]==7&&a[10]==14&&b[10]==14&&
                a[11]==1&&a[12]==-1&&b[11]==1&&b[12]==-1,
                "Aynı uç değerler, ortak alanlar ve altı saniye örtüşmede en uzun kesintisiz süre dört veya üç saniye");
            var x=new HeatWaterBalance();
            foreach(int r in new[]{1,-1,1,-1})x=JointStep(x,r,1);
            Check(x.JointSeconds==4&&x.LongestJointSeconds==2&&x.CurrentJointSeconds==0,
                "Başlangıç düzeyine bir anlık dönüş ortak süreyi kesiyor");
            var cold=new BodyFlux{MetabolicW=0,DryOutW=1,WorkOutW=0,GainMgPerSec=0,
                OtherLossMgPerSec=1,EvaporationMgPerSec=0};
            var warm=cold;warm.MetabolicW=2;warm.OtherLossMgPerSec=0;warm.GainMgPerSec=.5;
            var start=new HeatWaterBalance().Add(1,cold);
            var whole=start.Add(4,warm);var middle=start.Add(1.5,warm);var split=middle.Add(2.5,warm);
            Check(whole.JointSeconds==1&&whole.LongestJointSeconds==1&&whole.CurrentJointSeconds==0&&
                whole.JointHeatAreaJs==.5&&whole.JointWaterAreaMgs==.25&&middle.CurrentJointSeconds==.5&&
                split.LongestJointSeconds==1&&split.CurrentJointSeconds==0,
                "İki işaret değişimi aralığın içinde kalınca süre ara örnekle veya tek adımda aynı");
            var missing=warm;missing.GainMgPerSec=null;
            var lost=middle.Add(.25,missing).Add(.25,warm);
            var missingHeat=warm;missingHeat.WorkOutW=null;
            var lostHeat=middle.Add(.25,missingHeat).Add(.25,warm);
            Check(!lost.LongestJointSeconds.HasValue&&!lost.CurrentJointSeconds.HasValue&&
                !lostHeat.LongestJointSeconds.HasValue&&!lostHeat.CurrentJointSeconds.HasValue&&
                lost.HeatAreaJs.HasValue&&lostHeat.WaterAreaMgs.HasValue,
                "Isı veya su kaydı eksikse kesintisiz ortak süre bilinmiyor");
            // Unit steps with integral endpoint values. A segment belongs
            // to a run iff its midpoint is positive. Its left endpoint
            // determines whether to join it to the previous segment.
            int verified=0;
            for(int pattern=0;pattern<2187;pattern++){
                int code=pattern,level=0,current=0,longest=0,total=0;
                var fast=new HeatWaterBalance();var fine=new HeatWaterBalance();
                for(int i=0;i<7;i++){
                    int delta=code%3-1;code/=3;
                    if(level<=0)current=0;
                    if(2*level+delta>0){current++;total++;}
                    longest=Math.Max(longest,current);
                    level+=delta;
                    if(level<=0)current=0;
                    fast=JointStep(fast,delta,1);
                    for(int j=0;j<4;j++)fine=JointStep(fine,delta,.25);
                    if(fast.LongestJointSeconds!=longest||fine.LongestJointSeconds!=longest||
                        fast.CurrentJointSeconds!=current||fine.CurrentJointSeconds!=current||
                        fast.JointSeconds!=total||fine.JointSeconds!=total)
                        throw new Exception("Joint run "+pattern+" step "+i);
                }
                verified++;
            }
            Check(verified==2187,"2.187 yapay akışta kesintisiz ortak süre tam ve çeyrek adımlarda ayrı işaret hesabıyla uyuşuyor");
        }
    }
}
