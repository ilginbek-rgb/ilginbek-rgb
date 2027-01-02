using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        // Only the test geometry knows the order in which the material
        // is moving. Both sites cover 0.25 mm, centres 0.25 mm apart.
        static Shear SiteRecord(Impact m,double start,double cycles,double pitch,double[] input=null,
            double spread=0,double relayGain=1,Shear.FibreDelays? delays=null){
            var band=new Shear.Bands(m,40,pitch,.00025,cycles-Math.Floor(cycles),.6);
            var trace=new Shear(true,24,true,spread,relayGain,delays);
            for(int t=0;t<250;t++){
                double signed=trace.ObserveBands(band,(t-start)*.001);
                if(input!=null)input[t]=signed;
            }
            return trace;
        }
        static int OrderSign(double x){return Math.Abs(x)<1e-10?0:Math.Sign(x);}

        sealed class OrderCounts {
            internal int Total,Agree,Oppose,PlainAgree,PlainOppose,Early,EarlyOppose,End,EndOppose;
            internal int Flips,BeforePlus,BeforeMinus;
            // Continuous drive is a reference. It never enters RelayOrder.
            internal void Before(double[] a,double[] b,double tau){
                double k=Math.Exp(-.001/tau),left=0,right=0,value=0;
                for(int t=0;t<a.Length;t++){
                    left*=k;right*=k;
                    value+=right*a[t]-left*b[t];
                    left+=a[t];right+=b[t];
                }
                int sign=OrderSign(value);
                if(sign==1)BeforePlus++;if(sign==-1)BeforeMinus++;
            }
            internal void Add(Shear a,Shear b,Impact contact,double start,double tau){
                var path=new Shear.RelayOrder(a,b,tau);
                // Only complete ticks strictly before each boundary.
                path.Advance((int)Math.Ceiling(start+1000*(contact.Stop??contact.Normal.Duration))-1);
                int early=OrderSign(path.Contrast);
                path.Advance((int)Math.Ceiling(start+1000*contact.Normal.Duration)-1);
                int end=OrderSign(path.Contrast);
                path.Advance(a.Ticks);
                int final=OrderSign(path.Contrast),plain=OrderSign(path.Unsigned);
                if(early==1)Early++;if(early==-1)EarlyOppose++;
                if(end==1)End++;if(end==-1)EndOppose++;
                if(final==1)Agree++;if(final==-1)Oppose++;
                if(plain==1)PlainAgree++;if(plain==-1)PlainOppose++;
                if(end*final<0)Flips++;
                Total++;
            }
            internal void Show(double pitch,double tau,bool still){
                Console.WriteLine("    Order {0} {1} {2} n {3} early {4}/{5} end {6}/{7} complete {8}/{9} plain {10}/{11} flip {12} drive {13}/{14}",
                    pitch*1000,tau*1000,still,Total,Early,EarlyOppose,End,EndOppose,Agree,Oppose,PlainAgree,PlainOppose,
                    Flips,BeforePlus,BeforeMinus);
            }
        }

        static double PairCost(Shear a,Shear b,HeatWaterBalance.FootBalance quiet){
            HeatWaterBalance.FootBalance bill;
            return PairCost(a,b,quiet,out bill);
        }
        static double PairCost(Shear a,Shear b,HeatWaterBalance.FootBalance quiet,out HeatWaterBalance.FootBalance bill){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            bill=a.Balance(0,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                shearSupply,shearLag,ReserveUnit,b);
            var tail=HeatWaterBalance.OutstandingCost.From(bill.LeftDebtJ,bill.PendingBreathMg,
                shearSupply,shearLag,4,.5,2).Value;
            var sum=new HeatWaterBalance.SignalTotals();
            for(int t=1;t<=a.Ticks;t++){
                sum.Add(a.Read(t,true));sum.Add(a.Read(t,false));
                sum.Add(b.Read(t,true));sum.Add(b.Read(t,false));
            }
            double input=(sum.Emissions+sum.Arrivals+sum.ReleaseWeight+.5*sum.Relays)*ReserveUnit/.75;
            if(sum.Emissions!=bill.Signals.Emissions||sum.Arrivals!=bill.Signals.Arrivals||
                sum.Relays!=bill.Signals.Relays||!NearToe(sum.ReleaseWeight,bill.Signals.ReleaseWeight)||
                bill.RightMinimumJ!=0||!NearToe(bill.Body.MetabolicJ.Value+tail.InputJ-quiet.Body.MetabolicJ.Value,input)||
                !NearToe(bill.Body.StoredJ.Value+tail.HeatJ-quiet.Body.StoredJ.Value,.625*input)||
                !NearToe(bill.Body.WaterChangeMg.Value+tail.WaterMg-quiet.Body.WaterChangeMg.Value,-.0625*input))
                throw new Exception("Paired pressure costs do not balance");
            return input;
        }

        static int OrderAt(Impact contact,double start,double centre){
            var pair=new Shear.RelayOrder(SiteRecord(contact,start,centre-.125,.001),
                SiteRecord(contact,start,centre+.125,.001),.003);
            pair.Advance(250);
            return OrderSign(pair.Contrast);
        }

        // Four independent copies start with empty queues. Hold only the
        // contact clock or only the incoming speed at its forecast value.
        static void OrderEntry(){
            int n=0,changed=0,speedOnly=0,clockOnly=0,both=0,neither=0,masked=0;
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6}){
                var baseEntry=SwitchedEntry(speed*nominal*.001,speed,0,0,.003);
                var forecast=new Impact(baseEntry[1]*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                for(int phase=0;phase<8;phase++){
                    double centre=(phase+.5)/8;
                    int initial=OrderAt(forecast,32+baseEntry[0],centre);
                    foreach(int change in new[]{-400,400}){
                        var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                        var actual=new Impact(entry[1]*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                        bool updated=OrderAt(actual,32+entry[0],centre)!=initial;
                        bool bySpeed=OrderAt(actual,32+baseEntry[0],centre)!=initial;
                        bool byClock=OrderAt(forecast,32+entry[0],centre)!=initial;
                        if(updated){
                            changed++;
                            if(bySpeed&&byClock)both++;
                            else if(bySpeed)speedOnly++;
                            else if(byClock)clockOnly++;
                            else neither++;
                        }else if(bySpeed||byClock)masked++;
                        n++;
                    }
                }
            }
            Console.WriteLine("    Order entry {0} changes {1} speed {2} clock {3} both {4} neither {5} masked {6}",
                n,changed,speedOnly,clockOnly,both,neither,masked);
            Check(n==4896&&changed==24&&speedOnly==12&&clockOnly==4&&both==4&&neither==4&&masked==4,
                "Hareketli dalda tahmin sonrası hız ve temas zamanı ayrı ayrı ve birlikte karşılaştırılıyor");
        }

        static void OrderSeries(double pitch,bool still){
            double cost=0;
            var x=new double[250];var y=new double[250];
            var times=new[]{.001,.003,.009};
            var scores=new[]{new OrderCounts(),new OrderCounts(),new OrderCounts()};
            var idle=new Shear(true,24);
            for(int i=0;i<250;i++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6})
            foreach(int change in new[]{0,-400,400}){
                var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                double start=32+entry[0],offset=.000125/pitch;
                var m=new Impact(entry[1]*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2,still?2:0,still ? .13 : 0);
                if(still!=(m.At(.03).SlipM==0))throw new Exception("Invalid control");
                for(int phase=0;phase<8;phase++){
                    double centre=(phase+.5)/8;
                    var a=SiteRecord(m,start,centre-offset,pitch,x);
                    var b=SiteRecord(m,start,centre+offset,pitch,y);
                    for(int i=0;i<scores.Length;i++){
                        scores[i].Add(a,b,m,start,times[i]);
                        scores[i].Before(x,y,times[i]);
                    }
                    if(pitch==.001)cost+=PairCost(a,b,quiet);
                }
            }
            foreach(var p in scores){
                if(p.Total!=7344||still&&(p.BeforePlus!=0||p.BeforeMinus!=0))
                    throw new Exception("A fixed pressure pattern produced an input lag");
                if(pitch==.0005&&(p.BeforePlus+p.BeforeMinus+p.Agree+p.Oppose+p.PlainAgree+p.PlainOppose!=0))
                    throw new Exception("Complementary pressure records gave a direction");
            }
            for(int i=0;i<scores.Length;i++)scores[i].Show(pitch,times[i],still);
            var main=scores[1];
            if(pitch==.001){
                Console.WriteLine("    Order cost no slip {0} mJ/kg {1:F8}",still,1000*cost/main.Total);
                if(still)Check(cost>0&&main.Agree==2856&&main.Oppose==2856,
                    "Kaymasız yüzeyde eşik öncesi sıra sıfır, aktarım darbeleri iki yönde de yanıltıcı fark verebiliyor");
                else Check(cost>0&&main.Agree==7216&&main.Oppose==124&&main.Early==1080&&main.EarlyOppose==0&&
                    main.End==3108&&main.EndOppose==0&&main.Flips==40&&main.PlainAgree==3526&&main.PlainOppose==3526,
                    "Basınç farkının işareti korununca iki bölgedeki aktarım sırası kaymanın yönüyle daha sık uyuşuyor");
            }
            if(!still&&pitch!=.0005)
                Check(main.BeforePlus==main.Total&&main.Agree>main.Oppose&&main.Oppose>0,
                    "Eşik öncesindeki yön bilgisi aktarımda kaybolabiliyor · "+pitch*1000+" mm");
        }

        static void RelayOrderChecks(){
            OrderReference();OrderLimits();OrderReserve();OrderMirror();OrderEntry();
            foreach(double pitch in new[]{.0005,.00075,.001,.002}){
                OrderSeries(pitch,false);OrderSeries(pitch,true);
            }
        }
    }
}
