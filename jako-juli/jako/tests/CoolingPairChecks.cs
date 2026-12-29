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
            var row=new double?[22];
            row[0]=first.Low;row[1]=first.High;row[2]=second.Low;row[3]=second.High;
            row[4]=a;row[5]=b;
            if(path==null){
                if(middle!=null)throw new Exception("Path missing");
                return row;
            }
            row[6]=middle[1].Low;row[7]=middle[1].High;
            for(int i=0;i<2;i++){
                double p=Math.Max(0,path[i+1]-path[i]);
                var net=i==0?new Limits(-2,1):level;
                var loss=i==0?first:second;
                double floor=i==0?6:1;
                var allocation=HeatWaterBalance.AllocateWork(p,oxygen,floor,net,4,1,2,loss);
                if(!allocation.HasValue)throw new Exception("Missing allocation");
                var w=allocation.Value;
                if(!Near(4*w.OxygenMl,2*w.EvaporationMg+p+w.DryAndStorageJ)||
                    !Near(w.OxygenMl+w.NetWaterMg,w.EvaporationMg)||w.DryAndStorageJ<floor||
                    w.EvaporationMg<loss.Low-1e-12||w.EvaporationMg>loss.High+1e-12||
                    w.NetWaterMg<net.Low-1e-12||w.NetWaterMg>net.High+1e-12)
                    throw new Exception("Allocation failed");
                row[8+i]=p;
                row[18+i*2]=w.PossibleOxygenMl.Low;row[19+i*2]=w.PossibleOxygenMl.High;
                int k=10+i*4;
                row[k]=w.OxygenMl;row[k+1]=w.EvaporationMg;row[k+2]=w.NetWaterMg;row[k+3]=w.DryAndStorageJ;
            }
            return row;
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
                if(ok){
                    if(!Near(r[18].Value,2-(i%11-i/11)/40.0)||!Near(r[19].Value,2)||
                        !Near(r[20].Value,r[2].Value)||!Near(r[21].Value,r[2].Value))
                        throw new Exception("Oxygen range "+i);
                    possible++;
                }else if(r[18].HasValue||r[19].HasValue||r[20].HasValue||r[21].HasValue)
                    throw new Exception("Impossible oxygen "+i);
            }
            Check(possible==66,"121 buharlaşma çiftinden 66 tanesi iki aralığın ortak hızına izin veriyor");
            int spare=0;
            for(int i=0;i<121;i++)if(rows[i][13]>6+1e-12)spare++;
            var slack=rows[5*11+10];
            Check(spare==55&&slack[10]==2&&slack[11]==.25&&slack[12]==-1.75&&slack[13]==6.5&&
                slack[14]==2&&slack[15]==2&&slack[16]==0&&slack[17]==1,
                "55 çiftte kullanılmayan iş payı birleşik ısı teriminde kalıyor, iki aralığın su ve enerji hesapları tutuyor");
            var room=new Limits(0,3);var signed=new Limits(-1,0);
            var declining=HeatWaterBalance.AllocateWork(.5,room,0,signed,1,1,2,room).Value.PossibleOxygenMl;
            var flat=HeatWaterBalance.AllocateWork(2,room,0,signed,2,1,2,room).Value.PossibleOxygenMl;
            var zero=HeatWaterBalance.AllocateWork(.5,room,0,new Limits(.5,null),1,0,2,new Limits()).Value.PossibleOxygenMl;
            Check(declining.Low==.5&&declining.High==1.5&&flat.Low==1&&flat.High==3&&
                !HeatWaterBalance.AllocateWork(2+1e-7,room,0,signed,2,1,2,room).HasValue&&zero.Low==1.5&&zero.High==3,
                "Buharlaşma maliyeti artarken oksijenin alt ve üst sınırları, sıfır eğim ve sıfır su üretimi ayrılıyor");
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
                if(best.HasValue){
                    double request=.5*best.Value;
                    var match=HeatWaterBalance.AllocateWork(request,oxygen,dry,net,energy,w,latent,loss);
                    if(!match.HasValue)throw new Exception("Missing feasible work "+total);
                    var a=match.Value;
                    // Independent integer oracle. Here request is a multiple
                    // of 1/4, and nonzero constraint slopes have magnitude
                    // 1..6. Every endpoint lies on the 1/(4*60) grid.
                    int first=-1,last=-1;
                    int floorMg=(int)(240*loss.Low.Value),topMg=(int)(240*loss.High.Value);
                    int lowWater=(int)(240*net.Low.Value),highWater=(int)(240*net.High.Value);
                    int required=(int)(240*(request+dry));
                    for(int k=(int)(240*oxygen.Low.Value);k<=240*oxygen.High.Value;k++){
                        int evaporation=Math.Max(floorMg,w*k+lowWater);
                        if(evaporation>topMg||evaporation>w*k+highWater||energy*k<required+latent*evaporation)continue;
                        if(first<0)first=k;
                        last=k;
                    }
                    if(first<0||!Near(first/240.0,a.PossibleOxygenMl.Low.Value)||
                        !Near(last/240.0,a.PossibleOxygenMl.High.Value))
                        throw new Exception("Work projection "+total);
                    if(a.OxygenMl<oxygen.Low||a.OxygenMl>oxygen.High||a.EvaporationMg<loss.Low||
                        a.EvaporationMg>loss.High||a.NetWaterMg<net.Low||a.NetWaterMg>net.High||
                        a.DryAndStorageJ<dry||a.EvaporationMg!=w*a.OxygenMl+a.NetWaterMg||
                        energy*a.OxygenMl!=request+a.DryAndStorageJ+latent*a.EvaporationMg||
                        HeatWaterBalance.AllocateWork(best.Value+1e-7,oxygen,dry,net,energy,w,latent,loss).HasValue)
                        throw new Exception("Work allocation "+total);
                    found++;
                }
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
