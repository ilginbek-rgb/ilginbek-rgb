using System;

namespace Tunek
{
    public static partial class Checks
    {
        static HockReturn.Trial ReturnExample(HockReturn m,int left,int right,double share,params double[] cadence){
            var a=new HockAfferents();var b=new HockAfferents();
            double now=0;int index=0;
            long prior=m.Examples;
            m.Interrupt();
            foreach(double end in new[]{0,.25,.5,.55,.575}){
                do{
                    if(now<end)now=Math.Min(end,now+cadence[index++%cadence.Length]);
                    a.Observe(now,Math.PI*(90+(now<.25?0:left))/180);
                    b.Observe(now,Math.PI*(90+(now<.25?0:right))/180);
                    double weight=now>=.25&&now<.55?0:1;
                    // A provisional observation can be replaced. Only the
                    // final snapshot at a given timestamp survives.
                    m.Observe(now,a,b,1,1,0);
                    for(int copy=0;copy<3;copy++)m.Observe(now,a,b,1,weight*share,weight*(1-share));
                    if(now<=.55&&m.Examples!=prior)throw new Exception("Premature credit");
                }while(now<end);
            }
            var t=m.Latest.Value;
            if(m.Examples!=prior+1||t.Prior!=prior||t.Issued!=.5||t.At!=.55||Math.Abs(t.Observed-share)>1e-10)
                throw new Exception("Episode timing");
            return t;
        }
        static void HockReturnChecks(){
            // Recompute the weighted regression directly from the history
            // before each outcome, independently of the online update.
            foreach(int mapping in new[]{1,-1})foreach(int sign in new[]{1,-1}){
                var m=new HockReturn();
                for(int n=0;n<=64;n++){
                    int side=n==64?sign:n%2==0?1:-1;
                    double answer=.5+mapping*side*(n==64?.24:.16);
                    var t=ReturnExample(m,side*(n==64?8:10),n==64?-8*side:0,answer,.025);
                    double mass=0,x=0,y=0,xx=0,xy=0;
                    for(int i=0;i<n;i++){
                        double w=Math.Pow(.95,n-1-i),cue=i%2==0?4:-4,observed=.5+mapping*.04*cue;
                        mass+=w;x+=w*cue;y+=w*observed;xx+=w*cue*cue;xy+=w*cue*observed;
                    }
                    double mean=mass==0?.5:y/mass;
                    double slope=mass==0?0:(xy-x*mean)/(1+xx-x*x/mass);
                    double expected=mass==0?.5:mean+slope*(t.Contrast-x/mass);
                    if(t.Contrast!=side*(n==64?6:4)||Math.Abs(t.Average-mean)>1e-10||
                        Math.Abs(t.Prediction-expected)>1e-10||t.Varied!=(n>=2))
                        throw new Exception("Return forecast changed with outcome or fit");
                    if(n==64){
                        double error=Math.Abs(t.Prediction-answer);
                        double reversed=Math.Abs(t.Prediction-(1-answer));
                        if(!(error<.001&&reversed>.479&&Math.Abs(t.Average-answer)>.23)||
                            !CareReading.ReturnLine(m,.6).Contains("64 önceki")||CareReading.ReturnLine(m,31)!="")
                            throw new Exception("Transfer or reversed association");
                        Console.WriteLine("    Joint transfer {0} x{1} · average {2:F6} · fit {3:F6} · reversed {4:F6}",
                            mapping,sign,Math.Abs(t.Average-answer),error,reversed);
                        break;
                    }
                }
                m.Clear();
                if(m.Examples!=0||m.Latest.HasValue)throw new Exception("Session reset");
            }
            Check(true,"64 örnekten sonra ilk çift bacak örüntüsü geçmiş ilişkiyi kullanıyor. İlişki tersine dönünce hata büyüyor");
            foreach(int mapping in new[]{1,-1}){
                var m=new HockReturn();
                for(int n=0;n<100;n++){
                    int side=n%2==0?1:-1;
                    double answer=.5+mapping*side*(n<64?.16:-.16);
                    var t=ReturnExample(m,side*10,0,answer,.025);
                    if(n<64)continue;
                    bool closer=Math.Abs(t.Prediction-answer)<Math.Abs(t.Average-answer);
                    if(closer!=(n>=78))throw new Exception("Recovery after a reversed relationship");
                }
            }
            Check(true,"İki yönde de ilişki değişince ilk 14 dönüşte geçmiş ortalama, sonraki 22 dönüşte eklem sinyalli tahmin daha yakın");
            ReturnClockChecks();
            PadOnsetChecks();
            ReturnFlightChecks();
        }
        static void ReturnClockChecks(){
            var m=new HockReturn();
            foreach(var cadence in new[]{new[]{.001},new[]{.125},new[]{.0047,.023,.0326,.0715}}){
                var t=ReturnExample(m,10,0,.7,cadence);
                if(t.Contrast!=4||t.Varied||t.Prior>0&&(Math.Abs(t.Prediction-.7)>1e-10||
                    !CareReading.ReturnLine(m,.6).Contains("çeşitlilik yok")))
                    throw new Exception("Frame count or constant cue");
            }
            for(int fail=0;fail<7;fail++){
                m.Interrupt();
                var a=new HockAfferents();var b=new HockAfferents();
                for(int i=0;i<=24;i++){
                    double now=i*.025;
                    if(fail==0&&i>=16&&i<=21)continue;
                    if(fail==1&&i==21)a.Clear();
                    if(fail==2&&i==21)b.Clear();
                    if(fail==3&&i==23)m.Interrupt();
                    a.Observe(now,Math.PI*.5);b.Observe(now,Math.PI*.5);
                    double weight=(fail!=4&&i<10||i>=22)?1:0;
                    if(fail==5&&i==22)weight=double.NaN;
                    m.Observe(now,a,b,fail==6&&i>=22?2:1,weight,0);
                }
                if(m.Examples!=3||m.Latest.HasValue)throw new Exception("Interrupted return learned");
            }
            var l=new HockAfferents();var r=new HockAfferents();
            m.Interrupt();
            foreach(double t in new[]{0,.125,.25,.35,.45,.499,.525,.55,.6}){
                l.Observe(t,t<.499?Math.PI*.5:Math.PI*110/180);r.Observe(t,Math.PI*.5);
                m.Observe(t,l,r,2,t<.25||t>=.55?1:0,0);
                if(t==.525&&(l.Opening.Relayed-l.Closing.Relayed!=2||m.Forecast.Value.Contrast!=0))
                    throw new Exception("Included two relay pulses after the boundary");
            }
            var late=m.Latest.Value;
            Check(late.Boundary==.5&&late.Issued==.525&&late.Contrast==0&&m.Examples==4,
                "Tek basınç dönüşü bir örnek. Geç gelen ölçüm, tekrar ve boşluk yeni örnek üretmiyor");
        }
        // Check the observer against the first positive raw sample after
        // unloading. The motor is free to land on either foot or both.
        static void VerifyReturn(HockReturn.Trial t,double[] shares,int stride,double start){
            int empty=0;
            for(int i=0;i<shares.Length;i+=stride){
                if(shares[i]<0){empty++;continue;}
                if((empty-1)*stride>=10){
                    if(Math.Abs(t.At-start-i*.025)>1e-8||Math.Abs(t.At-t.LastUnloaded-stride*.025)>1e-8||
                        Math.Abs(t.Observed-shares[i])>1e-10||t.Issued>t.LastUnloaded)
                        throw new Exception("Wrong pressure sample or late forecast");
                    return;
                }
                empty=0;
            }
            throw new Exception("No measured return");
        }
        static void ReturnFlightChecks(){
            var scene=new AviaryScene();var b=Fresh();var full=b.Attention.ReturningLoad;
            var sparse=new HockReturn();var joints=new[]{new HockAfferents(),new HockAfferents()};
            int n=0,leftOnly=0;double minimum=1,maximum=0;
            var totals=new[]{new PadTotals(),new PadTotals(),new PadTotals()};
            long fewest=long.MaxValue,most=0;
            int shortfall=0;
            double highestBlock=0,highestRoute=0;
            double minWaterGap=double.PositiveInfinity,maxWaterGap=0;
            int weightedShortfall=0,higherReserve=0,lowerReserve=0,lowerBoth=0;
            double weightedMax=0;
            var tails=new SkinTailStudy();
            var membrane=new PadDoseStudy();
            var integration=new HockIntegrationStudy();
            var regularReturns=new AngularReturns();var sparseReturns=new AngularReturns();
            var sites=(Place[])Enum.GetValues(typeof(Place));
            foreach(var from in sites)foreach(var to in sites)if(from!=to){
                double start=200+3*n;
                b.Station=from;b.Target=to;b.Duration=2;b.Elapsed=0;b.Time=start;b.Fraction=0;
                b.Action=Act.Ucuyor;b.Mind.Travel.Motor.Launch(b);
                var seed=b.Seed;var decision=b.Mind.Intention;
                // Keep the older terminal, delay and energy studies on
                // their common endpoint input. Compare it with the installed
                // membrane on exactly the same geometry and joint readings.
                integration.Start(b);
                membrane.Start(b.Attention.PadTouch,integration.Control);
                var route=new SkinRoute(membrane.Endpoint,integration.Control);
                var shares=new double[81];
                for(int i=0;i<=80;i++){
                    PoseAt(b,i/80.0);b.Time+=3*n;
                    scene.Pose(b);scene.SenseFeathers(b);
                    integration.Measure(b,i);
                    membrane.Measure(i,b.ObservationTime,b.Attention.Soles);
                    route.Measure(i,b.ObservationTime,tails);
                    if(i==72){
                        long count=SkinFlightBill(b);
                        fewest=Math.Min(fewest,count);most=Math.Max(most,count);
                    }
                    var soles=b.Attention.Soles;double a=0,z=0;
                    if(!soles.Current(b.ObservationTime))throw new Exception("No sole observation");
                    if(soles.Continuity.Forecast.MomentExamples!=0||soles.Continuity.Forecast.Latest.HasValue)
                        throw new Exception("In-flight motion counted as a supported grip");
                    for(int pad=0;pad<3;pad++)for(int digit=0;digit<4;digit++){
                        a+=soles.Signal(0,digit,pad);z+=soles.Signal(1,digit,pad);
                    }
                    shares[i]=soles.BearingDigits(0)+soles.BearingDigits(1)>0?a/(a+z):-1;
                    regularReturns.Sample(i,b.Attention.Hocks,shares[i]);
                    if(i%4!=0)continue;
                    sparseReturns.Sample(i,b.Attention.Hocks,shares[i]);
                    // Decimate the same observations. Never rerun or alter
                    // the motion with a different integration interval.
                    for(int j=0;j<2;j++)joints[j].Observe(b.ObservationTime,b.Attention.Hocks[j].Radians);
                    sparse.Observe(b.ObservationTime,joints,b.Attention.Soles);
                }
                var t=full.Latest.Value;var u=sparse.Latest.Value;
                regularReturns.Compare(integration.Prior.Latest.Value);sparseReturns.Compare(u);
                if(route.RouteMinimum>1)shortfall++;
                if(route.WeightedMinimum>1)weightedShortfall++;
                weightedMax=Math.Max(weightedMax,route.WeightedMinimum);
                if(route.WeightedMinimum>route.UniformMinimum+1e-10)higherReserve++;
                if(route.WeightedMinimum<route.UniformMinimum-1e-10)lowerReserve++;
                if(route.TimingHeat< -1e-10&&route.TimingWater< -1e-10)lowerBoth++;
                highestBlock=Math.Max(highestBlock,route.BlockMinimum);
                highestRoute=Math.Max(highestRoute,route.RouteMinimum);
                minWaterGap=Math.Min(minWaterGap,route.WaterGap);
                maxWaterGap=Math.Max(maxWaterGap,route.WaterGap);
                VerifyReturn(t,shares,1,start);VerifyReturn(u,shares,4,start);
                if(t.Observed==1)leftOnly++;
                if(t.Prior!=n||u.Prior!=n||
                    b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||b.Target!=to)
                    throw new Exception("Motor or sampling effect");
                minimum=Math.Min(minimum,u.Observed);maximum=Math.Max(maximum,u.Observed);n++;
                var replay=Fresh();replay.Station=from;replay.Target=to;replay.Duration=2;replay.Action=Act.Ucuyor;
                replay.Mind.Travel.Motor.Launch(replay);
                PadRoute(replay,b.Attention.PadTouch.Latest.Value,totals);
            }
            tails.Report();
            membrane.Report();integration.Report();
            regularReturns.Report(25);sparseReturns.Report(100);
            for(int i=0;i<totals.Length;i++)totals[i].Landing.Report(PadStrides[i]);
            Console.WriteLine("    Skin emissions across routes · {0} to {1}",fewest,most);
            Console.WriteLine("    Terminal shortfall {0} max {1:G9}",weightedShortfall,weightedMax);
            Check(shortfall==10&&weightedShortfall==0&&Math.Abs(weightedMax-.811758365)<1e-8,
                "Aynı 20 uçuşta gereken en yüksek ayak rezervi sinaptik salımın maliyet payıyla değişiyor");
            Check(higherReserve==3&&lowerReserve==17&&lowerBoth==20,
                "Eşit toplam maliyette salım miktarını varış başına ayrı hesaplamak 3 rotada daha yüksek ve 17 rotada daha düşük rezerv gerektiriyor");
            Console.WriteLine("    Skin route · shortfall {0} · max block {1:G9} route {2:G9} · water gap {3:G9} to {4:G9}",
                shortfall,highestBlock,highestRoute,minWaterGap,maxWaterGap);
            Check(shortfall>0&&shortfall<n&&highestBlock<1&&highestRoute>1&&minWaterGap>0,
                "20 yapay uçuşun her birinde bağımsız pencereler gerekli rezervi ve net su kaybını eksik hesaplıyor");
            Check(fewest>0&&most>fewest,"20 inişte deri ve eklem sinyallerinin enerji hesabı aynı 250 ms içinde kapanıyor");
            Check(n==20,"20 uçuşta aynı sinir atımlarıyla yenilenme sırasında ödeme daha düşük tepe rezervi gerektiriyor ve sessizlikte sürüyor");
            foreach(var p in totals)Console.WriteLine("    Pad separation {0:F2} to {1:F2} ms · ordered {2} early {3} arrivals {4} relays {5} residual {6}",
                p.Min,p.Max,p.ClearOrder,p.BothEarly,p.BothArrived,p.BothRelayed,p.Residual);
            Check(totals[0].BothEarly==20&&totals[1].BothEarly==20&&totals[2].BothEarly==0&&
                totals[0].Residual==0&&totals[1].Residual==0&&totals[0].BothArrived>0&&
                totals[0].ClearOrder>totals[2].ClearOrder,
                "20 yapay rotada çizilen yastıklar ile ayrı hesap uyuşuyor. Seyrek gözlemde sıra bilgisi kaybolabiliyor");
            Console.WriteLine("    Same flight frames · 40 Hz left only {0}/20 · 10 Hz left {1:F7} to {2:F7}",leftOnly,minimum,maximum);
            Check(n==20&&full.Examples==n&&sparse.Examples==n,
                "20 yapay uçuşta iki ölçüm sıklığında da ilk basınç payı ham okumayla eşleşiyor ve bir kez öğreniliyor");
            b.Attention.Clear();
            if(b.Attention.PadTouch.Latest.HasValue)throw new Exception("Stale pad record");
        }
    }
}
