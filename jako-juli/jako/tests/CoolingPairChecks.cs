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
            var row=new double?[26];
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
                if(i==0){
                    // Keep the original path and change just the first
                    // combined heat interval, from [6,+infinity) to [6,6.25].
                    var bounded=HeatWaterBalance.AllocateWork(p,oxygen,floor,net,4,1,2,loss,6.25);
                    if(!bounded.HasValue)throw new Exception("Missing bounded allocation");
                    var r=bounded.Value;
                    row[22]=r.PossibleOxygenMl.Low;row[23]=r.PossibleOxygenMl.High;
                    row[24]=r.OxygenMl;row[25]=r.DryAndStorageJ;
                }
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
        static double?[][] HeatWorkRows(){
            var rows=new List<double?[]>();
            var air=new Limits(2,2);
            // Fixed oxygen, evaporation and endpoint energies. The middle
            // energy lies between .5 and 4.5, so both increments are positive
            // or zero. Only for this example do we equate them to work.
            for(int i=0;i<=8;i++)for(int j=0;j<=8;j++){
                double first=6+i/16.0,second=1+j/16.0;
                var a=HeatWaterBalance.WorkRange(air,6,new Limits(-1.75,-1.75),4,1,2,new Limits(.25,.25),first).Value;
                var b=HeatWaterBalance.WorkRange(air,1,new Limits(0,0),4,1,2,new Limits(2,2),second).Value;
                var samples=new[]{new Limits(.5,.5),new Limits(.5,4.5),new Limits(4.5,4.5)};
                var bands=new Limits?[]{a,b};
                var range=FlightWork.ReconcileWork(samples,bands);
                var path=FlightWork.LeastWorkInRanges(samples,bands);
                if(path!=null&&(!HeatWaterBalance.AllocateWork(path[1]-path[0],air,6,new Limits(-1.75,-1.75),4,1,2,new Limits(.25,.25),first).HasValue||
                    !HeatWaterBalance.AllocateWork(path[2]-path[1],air,1,new Limits(0,0),4,1,2,new Limits(2,2),second).HasValue))
                    throw new Exception("Incompatible heat on reconstructed path");
                rows.Add(new double?[]{first,second,a.Low,a.High,b.Low,b.High,
                    range==null?null:range[1].Low,range==null?null:range[1].High,path==null?(double?)null:path[1]});
            }
            return rows.ToArray();
        }
        // Enumerate all paths in an independent integer grid. With
        // integral endpoints the extrema and a minimum-work witness
        // can be reached at integers (only sums and clamps are needed).
        static void BandPathChecks(){
            var sets=new List<Limits>();
            for(int i=0;i<4;i++)for(int j=i;j<4;j++)sets.Add(new Limits(i,j));
            int total=0,fit=0,middle=0,declines=0,unique=0,narrow=0,both=0;
            foreach(var a in sets)foreach(var b in sets)foreach(var c in sets)
            foreach(var first in sets)foreach(var second in sets){
                total++;
                var samples=new[]{a,b,c};
                var bands=new Limits?[]{first,second};
                var low=new[]{4,4,4};var high=new[]{-1,-1,-1};
                int best=7,paths=0,pMin=4,pMax=-1,qMin=4,qMax=-1;
                bool requiresDrop=true;
                for(int i=(int)a.Low.Value;i<=a.High;i++)
                for(int j=(int)b.Low.Value;j<=b.High;j++){
                    int p=Math.Max(0,j-i);
                    if(p<first.Low||p>first.High)continue;
                    for(int k=(int)c.Low.Value;k<=c.High;k++){
                        int q=Math.Max(0,k-j);
                        if(q<second.Low||q>second.High)continue;
                        paths++;best=Math.Min(best,p+q);
                        pMin=Math.Min(pMin,p);pMax=Math.Max(pMax,p);
                        qMin=Math.Min(qMin,q);qMax=Math.Max(qMax,q);
                        if(i<=j&&j<=k)requiresDrop=false;
                        low[0]=Math.Min(low[0],i);low[1]=Math.Min(low[1],j);low[2]=Math.Min(low[2],k);
                        high[0]=Math.Max(high[0],i);high[1]=Math.Max(high[1],j);high[2]=Math.Max(high[2],k);
                    }
                }
                var answer=FlightWork.ReconcileWork(samples,bands);
                var path=FlightWork.LeastWorkInRanges(samples,bands);
                if((answer==null)!=(paths==0)||(path==null)!=(paths==0))throw new Exception("Path existence "+total);
                var projection=FlightWork.WorkAlongPath(samples,bands);
                if((projection==null)!=(paths==0))throw new Exception("Projected path "+total);
                if(paths==0)continue;
                if(projection[0].Low!=pMin||projection[0].High!=pMax||
                    projection[1].Low!=qMin||projection[1].High!=qMax)throw new Exception("Step work "+total);
                bool left=pMin>first.Low||pMax<first.High,right=qMin>second.Low||qMax<second.High;
                if(left||right)narrow++;
                if(left&&right)both++;
                double cost=0;
                for(int i=0;i<3;i++){
                    if(answer[i].Low!=low[i]||answer[i].High!=high[i]||path[i]<low[i]||path[i]>high[i])
                        throw new Exception("Energy range "+total);
                    if(i==0)continue;
                    double paid=Math.Max(0,path[i]-path[i-1]);
                    if(paid<bands[i-1].Value.Low||paid>bands[i-1].Value.High)throw new Exception("Work band "+total);
                    cost+=paid;
                }
                if(cost!=best)throw new Exception("Path work "+total);
                fit++;if(paths==1)unique++;if(requiresDrop)declines++;
                if(low[1]>b.Low||high[1]<b.High)middle++;
            }
            Check(narrow==31577&&both==11283,
                "31.577 dizide ortak enerji en az bir iş aralığını, 11.283 dizide ikisini de daraltıyor");
            Check(total==100000&&fit==40096&&unique==9836&&middle==17839&&declines==12456,
                "100.000 dizide iki yönlü iş hesabı ve en az maliyetli yol tam taramayla aynı, 12.456 yol enerji düşüşü gerektiriyor");
            var free=new Limits();var zero=new Limits(0,0);var one=new Limits(1,1);
            var open=FlightWork.ReconcileWork(new[]{new Limits(null,2),free,new Limits(3,null)},
                new Limits?[]{new Limits(1,2),new Limits(0,1)});
            var fall=FlightWork.LeastWorkInRanges(new[]{free,new Limits(null,1),new Limits(4,null)},
                new Limits?[]{zero,new Limits(3,3)});
            var drop=new[]{new Limits(2,2),one};
            int invalid=0;
            try{FlightWork.ReconcileWork(drop,new Limits?[]{new Limits(-1,1)});}catch(ArgumentOutOfRangeException){invalid++;}
            Check(open[0].Low==0&&open[0].High==2&&open[1].Low==2&&open[1].High==4&&
                open[2].Low==3&&open[2].High==5&&fall[0]>=1&&fall[1]==1&&fall[2]==4&&invalid==1&&
                FlightWork.ReconcileWork(drop,new Limits?[]{zero})!=null&&
                FlightWork.ReconcileWork(drop,new Limits?[]{new Limits(1e-14,null)})==null&&
                FlightWork.ReconcileWork(drop,new Limits?[]{null})==null&&
                FlightWork.ReconcileWork(new[]{zero,new Limits(0,1),new Limits(0,1)},new Limits?[]{one,one})==null&&
                FlightWork.ReconcileWork(new[]{new Limits(.1,.1),new Limits(.3,.3)},new Limits?[]{new Limits(.2,.2)})!=null,
                "Açık ölçüm, olanaksız aralık, sıfır iş ve zorunlu küçük artış birbirinden ayrılıyor");
        }
        // Two adjacent steps share the same intermediate mechanical
        // energy. The oxygen ranges are projections, not a rectangle of
        // possible pairs. Show compatible pairs on a 1/16 J/kg grid.
        static double[][] LinkedAirRows(){
            var air=new Limits(1,2);var net1=new Limits(-2,1);var net2=new Limits(0,1);
            var loss1=new Limits(.25,.25);var loss2=new Limits(2,2);
            var a=HeatWaterBalance.WorkRange(air,6,net1,4,1,2,loss1,6);
            var b=HeatWaterBalance.WorkRange(air,1,net2,4,1,2,loss2,1);
            var levels=new[]{new Limits(.5,.5),new Limits(.5,4.5),new Limits(4.5,4.5)};
            var work=FlightWork.WorkAlongPath(levels,new[]{a,b});
            if(a.Value.Low!=0||a.Value.High!=1.5||b.Value.Low!=0||b.Value.High!=3||
                work[0].Low!=1||work[0].High!=1.5||work[1].Low!=2.5||work[1].High!=3)
                throw new Exception("Path work projections");
            var u=HeatWaterBalance.OxygenForWorkRange(work[0],air,new Limits(6,6),net1,4,1,2,loss1).Value;
            var v=HeatWaterBalance.OxygenForWorkRange(work[1],air,new Limits(1,1),net2,4,1,2,loss2).Value;
            var rows=new List<double[]>();
            for(int k=24;k<=32;k++){
                double m=k/16.0,p=m-.5,q=4.5-m;
                double x=HeatWaterBalance.AllocateWork(p,air,6,net1,4,1,2,loss1,6).Value.OxygenMl;
                double y=HeatWaterBalance.AllocateWork(q,air,1,net2,4,1,2,loss2,1).Value.OxygenMl;
                if(4*x!=p+6.5||4*y!=q+5||x+y!=3.875||x<u.Low||x>u.High||y<v.Low||y>v.High)
                    throw new Exception("Linked oxygen "+k);
                rows.Add(new[]{m,p,q,x,y,u.Low.Value,u.High.Value,v.Low.Value,v.High.Value});
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.FixedCooling FixedStep(double yield,Limits air,Limits net){
            return new HeatWaterBalance.FixedCooling(air,net,1,.5,yield,1,2);
        }
        static double[][] TotalAirRows(){
            var rows=new List<double[]>();
            var first=FixedStep(4,new Limits(.5,1),new Limits(-.5,0));
            var second=FixedStep(2,new Limits(1,2),new Limits(-1.5,-.5));
            foreach(int start in new[]{1,2}){
                int end=3-start;
                var total=FlightWork.TotalOxygen(start,new Limits(0,3),end,first,second).Value;
                for(int m=0;m<=3;m++){
                    double x=first.Volume(Math.Max(0,m-start)),y=second.Volume(Math.Max(0,end-m));
                    rows.Add(new[]{(double)start,m,end,x,y,x+y,total.Low.Value,total.High.Value});
                }
            }
            return rows.ToArray();
        }
        static double[][] WaterGapRows(){
            var rows=new List<double[]>();
            var air=new Limits(0,2);var free=new Limits();
            var first=new HeatWaterBalance.FixedCooling(air,free,1,.5,4,.5,2);
            foreach(double yield in new[]{1.0,.5}){
                var second=new HeatWaterBalance.FixedCooling(air,free,1,.5,2,yield,2);
                foreach(var oxygen in new[]{new Limits(1.75,2),new Limits(1.875,2),new Limits(2,2)}){
                    var parts=FlightWork.TotalWater(1,new Limits(0,3),2,first,second,oxygen);
                    for(int i=0;i<parts.Length;i++)
                        rows.Add(new[]{yield,oxygen.Low.Value,oxygen.High.Value,(double)i+1,
                            parts[i].Low.Value,parts[i].High.Value});
                }
            }
            return rows.ToArray();
        }
        static double[][] InferredEnergyRows(){
            var rows=new List<double[]>();
            var air=new Limits(0,2);var free=new Limits();
            var first=new HeatWaterBalance.FixedCooling(air,free,1,.5,4,1,2);
            var second=new HeatWaterBalance.FixedCooling(air,free,1,.5,2,.25,2);
            for(int mask=0;mask<=3;mask++){
                var oxygen=(mask&1)==0?free:new Limits(1.8125,2.5);
                var water=(mask&2)==0?free:new Limits(-.25,.0625);
                var possible=FlightWork.EnergyFromTotals(1,new Limits(0,3),2,first,second,oxygen,water);
                for(int i=0;i<possible.Length;i++)
                    rows.Add(new[]{(double)mask,i+1,possible[i].Low.Value,possible[i].High.Value});
            }
            return rows.ToArray();
        }
        static void RoundedEnergyChecks(){
            // Construct a witness first, then recover it from both
            // singleton totals, computed in a different arithmetic order.
            var random=new Random(14542);
            Func<double> u=()=>random.NextDouble();
            var air=new Limits(0,12);var net=new Limits(-25,25);
            int found=0;
            for(int n=0;n<6000;n++){
                double a=6*u()-3,b=5*u()-2,m=8*u()-3,d=4*u(),f=4*u(),w=.4*u()+.2,v=.4*u()+.1;
                double y=u()*5+2,z=u()*4+2,c=1.8+u(),e=1.6+u(),k=u()*1.7,j=n%5==0?k:u()*1.7;
                double x=(d+c*w+Math.Max(0,m-a))/y,t=(f+e*v+Math.Max(0,b-m))/z;
                double p=x+t,expected=w+v-k*x-j*t;
                var first=new HeatWaterBalance.FixedCooling(air,net,d,w,y,k,c);
                var second=new HeatWaterBalance.FixedCooling(air,net,f,v,z,j,e);
                var parts=FlightWork.EnergyFromTotals(a,new Limits(-3,5),b,first,second,
                    new Limits(p,p),new Limits(expected,expected));
                double last=double.NegativeInfinity;
                bool contains=false;
                foreach(var part in parts){
                    if(!(part.Low>last&&part.High>=part.Low))throw new Exception("Energy interval order");
                    if(m>=part.Low-1e-10&&m<=part.High+1e-10)contains=true;
                    last=part.High.Value;
                }
                if(contains)found++;
            }
            var step=FixedStep(4,air,net);
            var zero=new Limits(0,0);
            Check(found==6000&&FlightWork.EnergyFromTotals(0,zero,0,step,step,new Limits(1,1),
                new Limits(1e-8,1e-8)).Length==0,
                "6.000 ondalık örnekte bilinen ara enerji korunuyor, ölçülebilir su farkı yuvarlamayla kapanmıyor");
        }
        static Limits[] MiddleSpeed(Limits height,double shift=0){
            var air=new Limits(0,2);
            var first=new HeatWaterBalance.FixedCooling(air,new Limits(-.375,-.125),1,.5,4,1,2);
            var second=new HeatWaterBalance.FixedCooling(air,new Limits(),1,.5,2,.25,2);
            return FlightWork.SpeedsFromTotals(1+shift,height,2+shift,first,second,
                new Limits(1.8125,2.5),new Limits(-.25,.0625));
        }
        static double?[][] MiddleSpeedRows(){
            var rows=new List<double?[]>();
            for(int a=5;a<=11;a++)for(int b=a;b<=11;b++){
                double p=a/4.0,q=b/4.0;
                var bands=MiddleSpeed(new Limits(p/9.81,q/9.81));
                if(bands.Length==0)rows.Add(new double?[]{p,q,0,null,null});
                for(int i=0;i<bands.Length;i++)
                    rows.Add(new double?[]{p,q,i+1,bands[i].Low,bands[i].High});
            }
            return rows.ToArray();
        }
        // Independent grid in eighths of a joule per kilogram. All endpoints
        // are quarters here, so even the narrowest gap has a sample.
        static bool PossibleSpeed(int a,int b,int kinetic){
            for(int g=2*a;g<=2*b;g++){
                int m=g+kinetic;
                int x=2*(16+Math.Max(0,m-8)),y=4*(16+Math.Max(0,16-m));
                int first=32-x,net=first+32-y/4;
                if(x<=128&&y<=128&&first>=-24&&first<=-8&&x+y>=116&&x+y<=160&&net>=-16&&net<=4)
                    return true;
            }
            return false;
        }
        static void MiddleSpeedChecks(){
            int valid=0,split=0,rest=0;
            for(int a=5;a<=11;a++)for(int b=a;b<=11;b++){
                var bands=MiddleSpeed(new Limits(a/39.24,b/39.24));
                var lower=MiddleSpeed(new Limits((a-16)/39.24,(b-16)/39.24),-4);
                int run=0,begin=-1;
                for(int k=0;k<=11;k++){
                    if(PossibleSpeed(a,b,k)){if(begin<0)begin=k;continue;}
                    if(begin<0)continue;
                    foreach(var trial in new[]{bands,lower}){
                        if(run>=trial.Length||!Near(trial[run].Low.Value,Math.Sqrt(begin*.25))||
                            !Near(trial[run].High.Value,Math.Sqrt((k-1)*.25)))
                            throw new Exception("Speed range "+a+"/"+b+"/"+k);
                    }
                    run++;begin=-1;
                }
                if(run!=bands.Length||run!=lower.Length)throw new Exception("Extra speed band");
                if(run>0)valid++;
                if(run>1)split++;
                if(run==1&&bands[0].High==0)rest++;
            }
            Check(valid==27&&split==6&&rest==2,
                "28 yükseklik aralığında hız bir kez olanaksız, iki kez yalnız sıfır, altı kez ayrık ve referans kotundan bağımsız");
            var below=MiddleSpeed(new Limits(null,1.25/9.81));
            var above=MiddleSpeed(new Limits(1.25/9.81,null));
            var gap=MiddleSpeed(new Limits(1.25/9.81,(1.75-1e-8)/9.81));
            Check(below.Length==1&&Near(below[0].Low.Value,Math.Sqrt(.5))&&!below[0].High.HasValue&&
                above.Length==1&&above[0].Low==0&&Near(above[0].High.Value,Math.Sqrt(2.5))&&
                gap.Length==2&&gap[0].High<gap[1].Low&&MiddleSpeed(new Limits(2.500001/9.81,null)).Length==0,
                "Açık yükseklik sınırı, küçük hız boşluğu ve erişilemeyen kot sıfır hızdan ayrılıyor");
        }
        static double[][] PeakRows(){
            var rows=new List<double[]>();
            var air=new Limits(0,2);var free=new Limits();
            var first=new HeatWaterBalance.FixedCooling(air,free,1,.5,4,.5,2);
            var second=new HeatWaterBalance.FixedCooling(air,free,.5,.75,4,1,2);
            for(int i=0;i<=4;i++)for(int j=i;j<=4;j++){
                double lo=i/16.0,hi=j/16.0;
                var bands=FlightWork.PeakDeficit(0,new Limits(0,2),2,first,second,
                    new Limits(1.5,1.5),new Limits(lo,hi));
                if(bands.Length!=1)throw new Exception("Continuous deficit expected");
                rows.Add(new[]{lo,hi,bands[0].Low.Value,bands[0].High.Value});
            }
            return rows.ToArray();
        }
        static void PeakChecks(){
            var rows=PeakRows();
            int interior=0;
            foreach(var r in rows){
                double lo=.25,hi=0;
                for(int k=(int)(16*r[0]);k<=16*r[1];k++){
                    double value=Math.Max(k,4-k)/16.0;
                    lo=Math.Min(lo,value);hi=Math.Max(hi,value);
                }
                if(!Near(lo,r[2])||!Near(hi,r[3]))throw new Exception("Prefix maximum");
                if(lo<Math.Min(.25-r[0],r[1]))interior++;
            }
            Check(rows.Length==15&&interior==4&&rows[0][3]==.25&&rows[4][2]==.125,
                "15 su aralığında dört en düşük tepe içeride, son denge sıfırken ilk adımda açık kalabiliyor");
        }
        // On this grid cumulative losses are multiples of 1/96. Mark the
        // intervening half steps too, so adjacent but separated ranges
        // cannot be mistaken for one continuous solution.
        static void VerifyPeaks(bool[] marks,Limits[] peaks){
            int index=0;
            for(int i=0;i<marks.Length;i++){
                if(!marks[i])continue;
                int last=i;
                while(last+1<marks.Length&&marks[last+1])last++;
                if(index>=peaks.Length||!Near(peaks[index].Low.Value,i/192.0)||
                    !Near(peaks[index].High.Value,last/192.0))throw new Exception("Deficit gap "+i+"/"+last);
                index++;i=last;
            }
            if(index!=peaks.Length)throw new Exception("Extra deficit band");
        }
        static void InferredEnergyChecks(){
            PeakChecks();
            MiddleSpeedChecks();
            RoundedEnergyChecks();
            var rows=InferredEnergyRows();
            Check(rows.Length==8&&rows[5][2]==0&&rows[5][3]==.5&&rows[6][2]==1.5&&
                rows[6][3]==1.75&&rows[7][2]==2.25&&rows[7][3]==3,
                "Oksijen ve su ayrı boşluklar bırakınca ara enerji üç ayrık aralıkta kalabiliyor");
            // Work increases in integer units. Oxygen and water slopes
            // are multiples of 1/8 of magnitude at most 4/8 here. With
            // quarter-unit cuts all breakpoints lie on a 1/12 grid.
            // Compare every run using integers in units of 1/96.
            var free=new Limits();var air=new Limits(0,2);
            int total=0,fit=0,split=0,separate=0,peakGaps=0,early=0;
            foreach(double one in new[]{0.0,.5,1})foreach(double two in new[]{0.0,.5,1})
            foreach(var oxygen in new[]{new Limits(2,2.25),new Limits(1.75,2.25),new Limits(2,2)})
            foreach(var water in new[]{new Limits(-.5,.5),new Limits(-1,-.5),new Limits(-.75,-.75)})
            foreach(int e in new[]{2,4})foreach(int f in new[]{2,4})
            for(int start=0;start<=3;start++)for(int end=0;end<=3;end++)
            for(int a=0;a<=3;a++)for(int b=a;b<=3;b++){
                var first=new HeatWaterBalance.FixedCooling(air,free,1,.5,e,one,2);
                var second=new HeatWaterBalance.FixedCooling(air,free,1,.5,f,two,2);
                var parts=FlightWork.EnergyFromTotals(start,new Limits(a,b),end,first,second,oxygen,water);
                int run=0,begin=-1;
                bool anyAir=false,anyWater=false,hidden=false;
                int previous=-1;
                var marks=new bool[97];
                for(int k=12*a;k<=12*b+1;k++){
                    int x=8*(24+Math.Max(0,k-12*start))/e,y=8*(24+Math.Max(0,12*end-k))/f;
                    int w=96-(int)(one*x+two*y);
                    bool local=x<=192&&y<=192&&k<=12*b;
                    bool gas=local&&x+y>=96*oxygen.Low&&x+y<=96*oxygen.High;
                    bool wet=local&&w>=96*water.Low&&w<=96*water.High;
                    anyAir|=gas;anyWater|=wet;
                    if(gas&&wet){
                        if(begin<0)begin=k;
                        int peak=Math.Max(0,Math.Max(w,48-(int)(one*x)));
                        if(peak>0&&w<=0)hidden=true;
                        if(previous<0)previous=peak;
                        for(int j=2*Math.Min(peak,previous);j<=2*Math.Max(peak,previous);j++)marks[j]=true;
                        previous=peak;
                        continue;
                    }
                    previous=-1;
                    if(begin<0)continue;
                    if(run>=parts.Length||!Near(parts[run].Low.Value,begin/12.0)||
                        !Near(parts[run].High.Value,(k-1)/12.0))throw new Exception("Joint energy "+total);
                    run++;begin=-1;
                }
                if(run!=parts.Length)throw new Exception("Extra energy range "+total);
                var peaks=FlightWork.PeakDeficit(start,new Limits(a,b),end,first,second,oxygen,water);
                VerifyPeaks(marks,peaks);
                if(hidden)early++;
                if(peaks.Length>1)peakGaps++;
                if(run>0)fit++;if(run>1)split++;if(anyAir&&anyWater)separate++;
                total++;
            }
            Check(peakGaps==65&&early==1381,
                "65 durumda tepe açıkları iki aralığa ayrılıyor, 1.381 durumda son toplam önceki açığı gizleyebiliyor");
            Check(total==51840&&fit==7784&&split==230&&separate==8808,
                "51.840 örnekte iki toplam aynı yola bağlanınca ayrı hesapların kabul ettiği 1.024 tutarsız eşleşme eleniyor");
            var p=new HeatWaterBalance.FixedCooling(air,free,1,.5,2,1,2);
            var q=new HeatWaterBalance.FixedCooling(air,free,1,.5,4,.5,2);
            var point=FlightWork.EnergyFromTotals(0,new Limits(0,1),2,p,q,new Limits(2,2.25),new Limits(-.75,-.75));
            Check(point.Length==1&&Near(point[0].Low.Value,2.0/3)&&point[0].Low==point[0].High,
                "Tek ortak ara değer üçte iki olunca tam sayı veya yarım adımla tarama gerekmiyor");
        }
        static void WaterGapChecks(){
            InferredEnergyChecks();
            var example=WaterGapRows();
            Check(example.Length==8&&example[1][4]==-.75&&example[1][5]==-.5625&&
                example[2][4]==-.5&&example[2][5]==-.4375&&example[3][4]==-.75&&example[4][4]==-.5,
                "Aynı oksijen aralığında iki ayrı net su aralığı kalabiliyor, aradaki boşluk korunuyor");
            // Integer local endpoints. Slopes of total oxygen are
            // multiples of 1/4 with magnitude at most 1/2. Every cut by
            // the following bands lies on a half step. Water endpoints
            // are multiples of 1/16. Mark every 1/32 to test gaps too.
            var free=new Limits();var air=new Limits(0,2);
            int total=0,fit=0,split=0;
            foreach(double one in new[]{0.0,.5,1})foreach(double two in new[]{0.0,.5,1})
            foreach(var oxygen in new[]{new Limits(2,2.25),new Limits(1.75,2.25),new Limits(2,2)})
            foreach(int e in new[]{2,4})foreach(int f in new[]{2,4})
            for(int start=0;start<=3;start++)for(int end=0;end<=3;end++)
            for(int a=0;a<=3;a++)for(int b=a;b<=3;b++){
                var marked=new bool[129];
                int prior=-1;
                for(int k=2*a;k<=2*b;k++){
                    double x=(2.0+Math.Max(0,k*.5-start))/e,y=(2.0+Math.Max(0,end-k*.5))/f;
                    if(x>2||y>2||x+y<oxygen.Low||x+y>oxygen.High){prior=-1;continue;}
                    int index=(int)(32*(4-one*x-two*y));
                    if(prior<0)prior=index;
                    for(int j=Math.Min(index,prior);j<=Math.Max(index,prior);j++)marked[j]=true;
                    prior=index;
                }
                var first=new HeatWaterBalance.FixedCooling(air,free,1,.5,e,one,2);
                var second=new HeatWaterBalance.FixedCooling(air,free,1,.5,f,two,2);
                var parts=FlightWork.TotalWater(start,new Limits(a,b),end,first,second,oxygen);
                int run=0;
                for(int i=0;i<marked.Length;i++){
                    if(!marked[i])continue;
                    int last=i;
                    while(last+1<marked.Length&&marked[last+1])last++;
                    if(run>=parts.Length||!Near(parts[run].Low.Value,i/32.0-3)||
                        !Near(parts[run].High.Value,last/32.0-3))throw new Exception("Net water endpoint "+total);
                    run++;i=last;
                }
                if(run!=parts.Length)throw new Exception("Extra water range "+total);
                if(run>0)fit++;if(run>1)split++;total++;
            }
            Check(total==17280&&fit==7020&&split==168,
                "17.280 örnekte iki adımın ısı, su ve oksijen hesabı bağımsız taramayla aynı, 168 ayrık sonuç var");
            var fixedStep=FixedStep(4,new Limits(.5,1),new Limits(-.5,0));
            var open=FlightWork.TotalWater(1,free,2,fixedStep,fixedStep,free);
            var zero=new Limits(0,0);
            Check(open.Length==1&&open[0].Low==-.5&&open[0].High==-.25&&
                FlightWork.TotalWater(1,free,2,fixedStep,fixedStep,zero).Length==0&&
                FlightWork.TotalWater(1,new Limits(4,5),2,fixedStep,fixedStep,free).Length==0,
                "Açık oksijen sınırı, sıfır tüketim ve ulaşılamayan ara enerji ayrılıyor");
        }
        static void TotalAirChecks(){
            WaterGapChecks();
            var example=TotalAirRows();
            Check(example[0][6]==1.75&&example[0][7]==2.5&&example[2][5]==1.75&&example[4][6]==1.5&&
                example[4][7]==2&&example[5][5]==example[6][5],
                "Oksijen toplamı ara enerjiye bağlı, en düşük değer uçta veya içeride olabiliyor");
            // Half-unit oxygen limits and yields 2 or 4 put all energy
            // corners on integer readings. Scan every reading directly.
            var bounds=new List<Limits>();
            for(int i=0;i<=4;i++)for(int j=i;j<=4;j++)bounds.Add(new Limits(i*.5,j*.5));
            int checkedPairs=0,fit=0;
            foreach(var air in bounds)foreach(var other in bounds)
            foreach(int e in new[]{2,4})foreach(int f in new[]{2,4})
            for(int start=0;start<=3;start++)for(int end=0;end<=3;end++)
            for(int a=0;a<=3;a++)for(int b=a;b<=3;b++){
                double min=10,max=-1;
                for(int m=a;m<=b;m++){
                    double x=(2.0+Math.Max(0,m-start))/e,y=(2.0+Math.Max(0,end-m))/f;
                    if(x<air.Low||x>air.High||y<other.Low||y>other.High||.5-x< -1||.5-x>0||.5-y< -1.5||.5-y>-.5)continue;
                    min=Math.Min(min,x+y);max=Math.Max(max,x+y);
                }
                var answer=FlightWork.TotalOxygen(start,new Limits(a,b),end,
                    FixedStep(e,air,new Limits(-1,0)),FixedStep(f,other,new Limits(-1.5,-.5)));
                if(answer.HasValue!=(max>=0)||answer.HasValue&&(answer.Value.Low!=min||answer.Value.High!=max))
                    throw new Exception("Total oxygen "+checkedPairs);
                checkedPairs++;if(answer.HasValue)fit++;
            }
            var one=FixedStep(4,new Limits(.5,1),new Limits(-.5,0));
            var two=FixedStep(2,new Limits(1,2),new Limits(-1.5,-.5));
            var open=FlightWork.TotalOxygen(1,new Limits(),2,one,two).Value;
            Check(checkedPairs==144000&&fit>0&&open.Low==1.75&&open.High==2.5,
                "144.000 ikilide ortak oksijen sınırları tam taramayla aynı, uyumlu örnek sayısı "+fit);
        }
        static void LinkedAirChecks(){
            TotalAirChecks();
            var r=LinkedAirRows();
            Check(r.Length==9&&r[0][3]==r[0][5]&&r[0][4]==r[0][8]&&r[8][3]==r[8][6]&&r[8][4]==r[8][7]&&
                r[4][3]==1.9375&&r[4][4]==1.9375&&r[0][5]+r[0][7]<3.875&&r[0][6]+r[0][8]>3.875,
                "Ortak ara enerji iki oksijen aralığını da daraltıyor, karşılıklı uçlar aynı yolda eşleşiyor");
            var free=new Limits();var zero=new Limits(0,0);
            var open=FlightWork.WorkAlongPath(new[]{zero,free},new Limits?[]{free});
            var air=HeatWaterBalance.OxygenForWorkRange(open[0],new Limits(0,3),new Limits(2,null),free,4,0,2,zero);
            Check(open[0].Low==0&&!open[0].High.HasValue&&air.Value.Low==.5&&air.Value.High==3,
                "Açık iş ve ısı üst sınırları oksijenin olası üst değerini gereksiz yere sınırlamıyor");
        }
        static void HeatWorkChecks(){
            BandPathChecks();
            LinkedAirChecks();
            var rows=HeatWorkRows();
            int fit=0,single=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                double? first=null,last=null;
                for(int k=8;k<=72;k++){
                    double m=k/16.0;
                    double d1=8-.5-(m-.5),d2=8-4-(4.5-m);
                    if(d1<6||d2<1||d1>r[0]||d2>r[1])continue;
                    if(!first.HasValue)first=m;
                    last=m;
                }
                if(r[6]!=first||r[7]!=last)throw new Exception("Middle energy "+i);
                if(first.HasValue){fit++;if(first==last)single++;}
            }
            var example=rows[40];
            Check(rows.Length==81&&fit==45&&single==9&&example[2]==1.25&&example[3]==1.5&&
                example[4]==2.75&&example[5]==3&&example[6]==1.75&&example[7]==1.75,
                "Sabit oksijende 81 ısı çiftinin 45'inde ortak ara enerji var, dokuzunda tek değer kalıyor");
            var air=new Limits(0,2);var loss=new Limits(0,1);var free=new Limits();
            var kink=HeatWaterBalance.WorkRange(air,-1,new Limits(-3,-2),1,2,1,loss,0).Value;
            var fixedAir=new Limits(1,1);
            Check(kink.Low==.5&&kink.High==2.5&&
                HeatWaterBalance.WorkRange(fixedAir,0,free,4,0,2,free,1).Value.Low==0&&
                HeatWaterBalance.WorkRange(fixedAir,0,free,4,0,2,loss,1).Value.Low==1&&
                HeatWaterBalance.WorkRange(fixedAir,0,loss,4,0,2,free,1).Value.Low==1&&
                HeatWaterBalance.WorkRange(fixedAir,0,loss,4,0,2,loss,null).Value.Low==0,
                "En küçük iş iç noktada oluşabiliyor, açık su veya ısı üst sınırları doğru ayrılıyor");
        }
        static void CoolingPairChecks(){
            HeatWorkChecks();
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
                    if(!Near(r[22].Value,r[18].Value)||!Near(r[23].Value,Math.Min(2,r[18].Value+.0625))||
                        !Near(r[24].Value,r[23].Value)||r[25]>6.25+1e-12)
                        throw new Exception("Bounded oxygen "+i);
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
            var deficit=new Limits(-1.5,-1);
            var falling=HeatWaterBalance.AllocateWork(.5,room,0,deficit,1,1,2,room,.25).Value;
            var equal=HeatWaterBalance.AllocateWork(.5,room,0,deficit,2,1,2,room,1.5).Value;
            var rising=HeatWaterBalance.AllocateWork(1,room,0,signed,4,1,2,room,1).Value;
            Check(falling.PossibleOxygenMl.Low==1.25&&falling.PossibleOxygenMl.High==2.5&&
                equal.PossibleOxygenMl.Low==1&&equal.PossibleOxygenMl.High==3&&
                !HeatWaterBalance.AllocateWork(.5,room,0,deficit,2,1,2,room,.25).HasValue&&
                rising.PossibleOxygenMl.Low==.25&&rising.PossibleOxygenMl.High==1&&rising.EvaporationMg==1&&
                slack[22]==1.875&&slack[23]==1.9375&&slack[24]==1.9375&&slack[25]==6.25,
                "Sabit işte ısı üst sınırı oksijenin alt veya üst ucunu değiştiriyor, eş eğimde de uyumsuzluk yakalanıyor");
            int invalid=0;
            foreach(double end in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-.1}){
                try{HeatWaterBalance.AllocateWork(0,room,0,signed,4,1,2,room,end);}
                catch(ArgumentOutOfRangeException){invalid++;}
            }
            var one=new Limits(1,1);var none=new Limits(0,0);
            Check(invalid==4&&!HeatWaterBalance.AllocateWork(0,one,0,none,4,0,2,none,1).HasValue&&
                HeatWaterBalance.AllocateWork(3,one,0,none,4,0,2,none,1).HasValue&&
                HeatWaterBalance.AllocateWork(1,none,-2,new Limits(),4,0,2,new Limits(),-1).HasValue,
                "Isı aralığı işaretli olabiliyor, sabit oksijen ve kayıpta sıfır iş her zaman mümkün değil");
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
            int total=0,found=0,positive=0,capped=0,unique=0,raised=0,lowered=0;
            foreach(var oxygen in bounds)foreach(var loss in bounds)foreach(var net in nets)
            foreach(int energy in new[]{1,2,4,6})for(int w=0;w<=2;w++)
            for(int latent=1;latent<=3;latent++)foreach(int dry in new[]{-1,0,3}){
                double? best=null,least=null;
                for(double v=oxygen.Low.Value;v<=oxygen.High;v+=.5)
                for(double e=loss.Low.Value;e<=loss.High;e+=.5){
                    double water=e-w*v,work=energy*v-latent*e-dry;
                    if(water<net.Low||water>net.High)continue;
                    // Scan all water-compatible corners, including negative
                    // work, before clipping the projected range to zero.
                    least=Math.Min(least??double.PositiveInfinity,work-1);
                    if(work>=0)best=Math.Max(best??0,work);
                }
                var answer=HeatWaterBalance.WorkCeiling(oxygen,dry,net,energy,w,latent,loss);
                if(answer!=best)throw new Exception("Cooling bound "+total);
                var range=HeatWaterBalance.WorkRange(oxygen,dry,net,energy,w,latent,loss,dry+1);
                if(range.HasValue!=best.HasValue)throw new Exception("Work existence "+total);
                if(best.HasValue){
                    double begin=Math.Max(0,least.Value);
                    if(!Near(range.Value.Low.Value,begin)||!Near(range.Value.High.Value,best.Value)||
                        !HeatWaterBalance.AllocateWork(begin,oxygen,dry,net,energy,w,latent,loss,dry+1).HasValue||
                        !HeatWaterBalance.AllocateWork(best.Value,oxygen,dry,net,energy,w,latent,loss,dry+1).HasValue||
                        begin>0&&HeatWaterBalance.AllocateWork(begin-1e-7,oxygen,dry,net,energy,w,latent,loss,dry+1).HasValue)
                        throw new Exception("Work endpoints "+total);
                    if(begin>0)positive++;
                    double request=.5*best.Value;
                    var match=HeatWaterBalance.AllocateWork(request,oxygen,dry,net,energy,w,latent,loss);
                    if(!match.HasValue)throw new Exception("Missing feasible work "+total);
                    var a=match.Value;
                    // Independent integer oracle. Here request is a multiple
                    // of 1/4, and nonzero constraint slopes have magnitude
                    // 1..6. Every endpoint lies on the 1/(4*60) grid.
                    int first=-1,last=-1,start=-1,stop=-1,airStart=-1,airEnd=-1;
                    int floorMg=(int)(240*loss.Low.Value),topMg=(int)(240*loss.High.Value);
                    int lowWater=(int)(240*net.Low.Value),highWater=(int)(240*net.High.Value);
                    int required=(int)(240*(request+dry));
                    for(int k=(int)(240*oxygen.Low.Value);k<=240*oxygen.High.Value;k++){
                        int evaporation=Math.Max(floorMg,w*k+lowWater);
                        // Work in [.5,1.25] and heat in [dry,dry+1].
                        // Test the overlap in latent energy units directly.
                        if(Math.Max(latent*evaporation,energy*k-240*dry-540)<=
                            Math.Min(latent*Math.Min(topMg,w*k+highWater),energy*k-240*dry-120)){
                            if(airStart<0)airStart=k;
                            airEnd=k;
                        }
                        if(evaporation>topMg||evaporation>w*k+highWater||energy*k<required+latent*evaporation)continue;
                        if(first<0)first=k;
                        last=k;
                        // Also constrain dry exchange + storage to [dry,dry+1].
                        // Compare heat directly in integers, even when the
                        // additional evaporation bound is fractional.
                        int heat=energy*k-required-240;
                        if(heat>latent*Math.Min(topMg,w*k+highWater))continue;
                        if(start<0)start=k;
                        stop=k;
                    }
                    var projected=HeatWaterBalance.OxygenForWorkRange(new Limits(.5,1.25),oxygen,
                        new Limits(dry,dry+1),net,energy,w,latent,loss);
                    if(projected.HasValue!=(airStart>=0)||projected.HasValue&&
                        (!Near(airStart/240.0,projected.Value.Low.Value)||!Near(airEnd/240.0,projected.Value.High.Value)))
                        throw new Exception("Projected oxygen "+total);
                    var bounded=HeatWaterBalance.AllocateWork(request,oxygen,dry,net,energy,w,latent,loss,dry+1);
                    if(bounded.HasValue!=(start>=0))throw new Exception("Capped feasibility "+total);
                    if(bounded.HasValue){
                        var r=bounded.Value;
                        if(!Near(start/240.0,r.PossibleOxygenMl.Low.Value)||!Near(stop/240.0,r.PossibleOxygenMl.High.Value)||
                            r.OxygenMl<start/240.0-1e-12||r.OxygenMl>stop/240.0+1e-12||
                            r.EvaporationMg<loss.Low-1e-12||r.EvaporationMg>loss.High+1e-12||
                            r.NetWaterMg<net.Low-1e-12||r.NetWaterMg>net.High+1e-12||
                            r.DryAndStorageJ<dry-1e-12||r.DryAndStorageJ>dry+1+1e-12||
                            !Near(r.EvaporationMg,w*r.OxygenMl+r.NetWaterMg)||
                            !Near(energy*r.OxygenMl,request+r.DryAndStorageJ+latent*r.EvaporationMg))
                            throw new Exception("Capped allocation "+total);
                        capped++;
                        if(start==stop)unique++;
                        if(start>first)raised++;
                        if(stop<last)lowered++;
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
            Check(positive==41041,"99.476 uyumlu aralığın 41.041 tanesinde pozitif bir iş alt sınırı gerekiyor");
            Check(capped==76584&&unique==27183&&raised==255&&lowered==28108,
                "Isı üst sınırıyla 76.584 çözüm kalıyor, 27.183 çözümde tek oksijen değeri var");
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
