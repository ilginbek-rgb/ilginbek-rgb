using System;

namespace Tunek
{
    public static partial class Checks
    {
        static HeatWaterBalance.SkinSeries SkinAccount(PadOnset pads,HockAfferents left=null,
            HockAfferents right=null,double capacity=2,double scaled=0){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return new HeatWaterBalance.SkinSeries(pads,flux,.5,4,.5,.001,.002-scaled,.0005,
                new HeatWaterBalance.SensoryReserve(capacity,2,.75),
                new HeatWaterBalance.RespiratoryLag(.1875,40),left,right,scaled);
        }

        static void SameSkinAccount(HeatWaterBalance.FootBalance a,HeatWaterBalance.FootBalance b){
            if(a==null||b==null||a.Signals.Emissions!=b.Signals.Emissions||
                a.Signals.Arrivals!=b.Signals.Arrivals||a.Signals.Relays!=b.Signals.Relays||
                a.Signals.ReleaseWeight!=b.Signals.ReleaseWeight||
                a.LastDrawMs!=b.LastDrawMs||a.FullAgainMs!=b.FullAgainMs||
                a.LeftMinimumJ!=b.LeftMinimumJ||a.RightMinimumJ!=b.RightMinimumJ||
                a.LeftDebtJ!=b.LeftDebtJ||a.RightDebtJ!=b.RightDebtJ||
                a.LeftDebtAreaJs!=b.LeftDebtAreaJs||a.RightDebtAreaJs!=b.RightDebtAreaJs||
                a.PendingBreathMg!=b.PendingBreathMg||a.Body.Seconds!=b.Body.Seconds||
                a.Body.MetabolicJ!=b.Body.MetabolicJ||a.Body.StoredJ!=b.Body.StoredJ||
                a.Body.WaterChangeMg!=b.Body.WaterChangeMg||a.Body.LowWaterAt!=b.Body.LowWaterAt||
                a.Body.PeakStoredAt!=b.Body.PeakStoredAt||a.Body.JointSeconds!=b.Body.JointSeconds)
                throw new Exception("Skin balance changed with read schedule");
        }

        static void SkinOverlapChecks(){
            // Three different starting times, aligned at each millisecond.
            var pads=new PadOnset();var left=new HockAfferents();var right=new HockAfferents();
            var sparse=SkinAccount(pads,left,right);var dense=SkinAccount(pads,left,right);
            var missed=SkinAccount(pads);var levels=new double[24];
            long sent=0,arrived=0,relayed=0;
            HeatWaterBalance.FootBalance current=null;
            for(int t=0;t<=817;t++){
                double now=t*.001;
                levels[1]=(t%80)/80.0;levels[23]=1-levels[1];
                pads.Observe(now,levels,0);
                if(t>=20)left.Observe(now,1+levels[1]);
                if(t>=37)right.Observe(now,1+levels[23]);
                if(t==67||t==817){
                    // Totals from the four joint populations and two active
                    // pads, independently of the circular traffic buffers.
                    foreach(var c in new[]{left.Opening,left.Closing,right.Opening,right.Closing,
                        pads.Read(1),pads.Read(23)}){
                        int sign=t==67?-1:1;
                        sent+=sign*c.Sent;arrived+=sign*c.Received;relayed+=sign*c.Relayed;
                    }
                }
                if(t==270&&dense.Read(now)!=null)throw new Exception("Incomplete joint signal");
                if(t<317)continue;
                if(t==317&&missed.Read(now)==null)throw new Exception("Missing first window");
                if(t==568&&missed.Read(now)!=null)throw new Exception("Skipped one tick");
                current=dense.Read(now);
                if(current==null||current!=dense.Read(now))throw new Exception("Duplicate read");
                if((t-317)%250==0)SameSkinAccount(current,sparse.Read(now));
            }
            if(!NearToe(current.Body.Seconds,.75)||sent!=current.Signals.Emissions||
                arrived!=current.Signals.Arrivals||relayed!=current.Signals.Relays)
                throw new Exception("Displaced interval or double counting");
            SkinClosure(current);
            Check(true,"Üç ayrı başlangıçtan sonra örtüşen 501 okuma ve bitişik üç pencere aynı 750 ms hesabını veriyor");

            var skin=SkinAccount(pads);double end=817*.001;
            if(skin.Read(end)==null)throw new Exception("Missing aligned tick");
            left.Clear();
            for(int t=20;t<=817;t++)left.Observe(t*.001,1);
            if(dense.Read(end)!=null||SkinBill(pads,end,40,left,right)==null)
                throw new Exception("Unnoticed joint reset");
            pads.Clear();
            for(int t=0;t<=817;t++)pads.Observe(t*.001,levels,0);
            if(skin.Read(end)!=null||SkinBill(pads,end)==null)
                throw new Exception("Unnoticed skin reset");
            Check(true,"Aynı zaman ve sayaçlara dönen eklem veya deri kaydı eski enerji hesabına bağlanmıyor");
        }

        static void SkinSeriesChecks(){
            SkinOverlapChecks();
            int debt=0,pending=0,more=0,active=0,lower=0;
            double maxReserve=0,maxInput=0,maxHeat=0,maxWater=0;
            for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++)
            for(int j=0;j<2;j++){
                double depth=.05*scale;
                var pads=MovingSkin(duration,depth,j==0,0);
                var sparse=SkinAccount(pads);var overlapping=SkinAccount(pads);
                var first=sparse.Read(.25);SameSkinAccount(first,overlapping.Read(.25));
                var tight=SkinAccount(pads,capacity:.1);
                var initial=tight.Read(.25);
                var depleted=SkinAccount(pads,capacity:.07);
                var small=depleted.Read(.25);
                if(first.Body.UnreplenishedJ>1e-10)debt++;
                if(first.PendingBreathMg>1e-10)pending++;
                var levels=new double[24];
                levels[0]=PadOnset.Depth(PerchSurface.Surface(.31,.3,.024*(1-depth)),0);
                // Keep the exact same contact geometry for another 250 ms.
                // Nerve activity and replenishment both continue.
                foreach(int t in new[]{251,286,369,407,493,500}){
                    pads.Observe(t*.001,levels,0);
                    if(overlapping.Read(t*.001)==null)throw new Exception("Incomplete overlap");
                }
                var full=sparse.Read(.5);SameSkinAccount(full,overlapping.Read(.5));
                var second=SkinBill(pads,.5);
                if(full.Signals.Emissions>first.Signals.Emissions)active++;
                if(full.Signals.Emissions!=pads.Read(0).Sent||full.Signals.Arrivals!=pads.Read(0).Received||
                    full.Signals.Relays!=pads.Read(0).Relayed||!NearToe(full.Body.Seconds,.5)||
                    !NearToe(SkinClosure(full),SkinClosure(first)+SkinClosure(second)))
                    throw new Exception("Changing the boundary changed the total cost");
                double extra=full.LeftMinimumJ-Math.Max(first.LeftMinimumJ,second.LeftMinimumJ);
                if(extra>1e-10)more++;
                maxReserve=Math.Max(maxReserve,extra);
                double input=full.Body.MetabolicJ.Value-first.Body.MetabolicJ.Value-second.Body.MetabolicJ.Value;
                double heat=full.Body.StoredJ.Value-first.Body.StoredJ.Value-second.Body.StoredJ.Value;
                double water=full.Body.WaterChangeMg.Value-first.Body.WaterChangeMg.Value-second.Body.WaterChangeMg.Value;
                // Independent balance identities. Baseline cancels and the
                // first deficit is fully repaid by the end on this grid.
                double lost=full.Body.EvaporatedMg.Value-first.Body.EvaporatedMg.Value-second.Body.EvaporatedMg.Value;
                if(!NearToe(input*.75,first.LeftDebtJ)||!NearToe(heat,.25*input-2*lost)||
                    !NearToe(water,.125*input-lost)||heat>1e-10||water>1e-10)
                    throw new Exception("Energy, heat or water carry mismatch");
                if(heat<-1e-10&&water<-1e-10)lower++;
                maxHeat=Math.Max(maxHeat,-heat);maxWater=Math.Max(maxWater,-water);
                maxInput=Math.Max(maxInput,input);
                if(duration==10&&scale==20&&j==1){
                    if(small!=null||depleted.Read(.5)!=null||SkinBill(pads,.5,capacity:.07)==null||
                        !NearToe(first.LeftMinimumJ,.03975)||!NearToe(second.LeftMinimumJ,.02875)||
                        !NearToe(full.LeftMinimumJ,.067)||initial==null||SkinBill(pads,.5,capacity:.1)==null||
                        tight.Read(.5)!=null)throw new Exception("Artificial refill between windows");
                    pads.Observe(.625,levels,0);pads.Observe(.75,levels,0);
                    if(tight.Read(.75)!=null||SkinBill(pads,.75,capacity:.1)==null)
                        throw new Exception("Unreported inventory failure");
                }
            }
            Console.WriteLine("    Continued skin · debt {0} pending {1} more {2} active {3} lower {4} · max reserve {5:G10} input {6:G10} heat {7:G10} water {8:G10}",
                debt,pending,more,active,lower,maxReserve,maxInput,maxHeat,maxWater);
            Check(debt==327&&pending==380&&active==355&&more==229&&NearToe(maxReserve,.02725),
                "400 temasta ikinci çeyrek saniyede 355 kez yeni atım oluşuyor, 229 kez daha büyük başlangıç rezervi gerekiyor");
            Check(lower==380&&NearToe(maxInput,.07433333333333)&&NearToe(maxHeat,.02120337546049)&&
                NearToe(maxWater,.01060168773025),
                "Kesintisiz hesapta 380 izde hem depolanan ısı hem su dengesi iki ayrı başlangıca göre daha düşük");
        }
    }
}
