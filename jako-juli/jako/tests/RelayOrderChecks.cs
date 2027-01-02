using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void OrderReference(int after=0){
            // Sum all ordered pairs directly. A coincident pair has
            // zero weight. Use irregular updates and duplicate polls.
            double err=0;
            int n=0,distinct=0;
            var random=new Random(763921);
            for(int trial=0;trial<48;trial++){
                var pathType=after==0?FootTransmission.FixedRecovery:FootTransmission.ActivityRecovery;
                var a=new Shear(true,24,pathType);var b=new Shear(true,24,pathType);
                double tau=.0005+.0095*random.NextDouble();
                for(int t=0;t<after;t++){
                    a.Observe(2*random.NextDouble()-1);
                    b.Observe(2*random.NextDouble()-1);
                }
                var path=new Shear.RelayOrder(a,b,tau,after);
                var swap=new Shear.RelayOrder(b,a,tau,after);
                double direct=0,plain=0;
                for(int t=after+1;t<=250;t++){
                    a.Observe(2*random.NextDouble()-1);
                    b.Observe(2*random.NextDouble()-1);
                    for(int i=after+1;i<t;i++){
                        double w=Math.Exp((i-t)*.001/tau);
                        for(int x=0;x<2;x++)for(int y=0;y<2;y++){
                            double v=w*(b.Read(i,x==0).RelayPulses*a.Read(t,y==0).RelayPulses-
                                a.Read(i,x==0).RelayPulses*b.Read(t,y==0).RelayPulses);
                            direct+=x==y?v:-v;plain+=v;
                        }
                    }
                    if(t%13!=0&&t!=250)continue;
                    path.Advance(t);path.Advance(t);swap.Advance(t);
                    err=Math.Max(err,Math.Max(Math.Abs(path.Contrast-direct),Math.Abs(path.Unsigned-plain)));
                    if(path.Through!=t||path.Contrast!=-swap.Contrast||path.Unsigned!=-swap.Unsigned)
                        throw new Exception("Site order depends on polling or labels");
                    if(OrderSign(path.Contrast)*OrderSign(path.Unsigned)<0)distinct++;
                    n++;
                }
            }
            Console.WriteLine("    Order reference n {0} opposite {1} max {2:E6}",n,distinct,err);
            Check(n==48*(20-after/13)&&distinct>0&&err<1e-10,after>0?
                "Yeni okuma aralığı daha önceki darbe çiftlerini dışarıda tutuyor ve devam eden sinir sinyalini koruyor":
                "İki bölgedeki aktarım sırası bütün darbe çiftlerinden yeniden hesaplanıyor. Yerleri değişince işaret tersine dönüyor");
        }

        static void OrderLimits(){
            var a=new Shear(true,24,true);var b=new Shear(true,24,true);
            var pair=new Shear.RelayOrder(a,b,.003);
            int bad=0;
            foreach(double tau in new[]{double.NaN,double.PositiveInfinity,-.001,0})
                try{new Shear.RelayOrder(a,b,tau);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.RelayOrder(a,a,.001);}catch(ArgumentException){bad++;}
            try{new Shear.RelayOrder(null,b,.001);}catch(ArgumentNullException){bad++;}
            try{new Shear.RelayOrder(a,null,.001);}catch(ArgumentNullException){bad++;}
            for(int t=0;t<250;t++)a.Observe(Math.Sin(t*.31));
            try{pair.Advance(10);}catch(ArgumentOutOfRangeException){bad++;}
            if(pair.Through!=0)throw new Exception("Unobserved pressure was read");
            try{a.Balance(0,SensoryFlux(),.5,4,.5,1,1,1,shearSupply,shearLag,0,b);}catch(ArgumentException){bad++;}
            try{a.Balance(0,SensoryFlux(),.5,4,.5,1,1,1,shearSupply,shearLag,0,a);}catch(ArgumentException){bad++;}
            for(int t=0;t<250;t++){
                b.Observe(Math.Sin(t*.31));
                pair.Advance(t+1);
                if(pair.Contrast!=0||pair.Unsigned!=0)throw new Exception("Simultaneous pulses ordered");
            }
            try{pair.Advance(249);}catch(ArgumentOutOfRangeException){bad++;}
            Check(bad==11&&pair.Through==250,"Aynı bölge iki kez ücretlendirilmiyor. Eşzamanlı sinyallerin sırası yok");
        }

        // Stop at the first emissions, before their synaptic arrivals.
        static void OrderReserve(){
            var a=new Shear(true,24,true);var b=new Shear(true,24,true);
            int t=0,n=0;
            do{
                a.Observe(.6);b.Observe(.6);t++;
                n=a.Read(t,true).Emitted;
            }while(n==0&&t<250);
            if(n!=3)throw new Exception("Missing synchronized input");
            var flux=SensoryFlux();
            var small=new HeatWaterBalance.SensoryReserve(2*n*ReserveUnit,0);
            var full=new HeatWaterBalance.SensoryReserve(4*n*ReserveUnit,0);
            var one=a.Balance(1,flux,.5,4,.5,ReserveUnit,ReserveUnit,ReserveUnit,small,null);
            var both=a.Balance(1,flux,.5,4,.5,ReserveUnit,ReserveUnit,ReserveUnit,small,null,0,b);
            var fit=a.Balance(1,flux,.5,4,.5,ReserveUnit,ReserveUnit,ReserveUnit,full,null,0,b);
            Check(one!=null&&both==null&&fit!=null&&fit.LeftDebtJ==0&&fit.RightDebtJ==2*one.RightDebtJ&&
                fit.RightDebtJ==2*n*ReserveUnit&&fit.Signals.Arrivals==0&&fit.Signals.Emissions==2*n,
                "İki bölgenin ilk atımları aynı ayak rezervinden birlikte düşüyor. Henüz ulaşmayan sinyale varış bedeli eklenmiyor");
        }

        static void OrderMirror(){
            int count=0,signed=0;
            foreach(double phase in new[]{.031,.118,.24,.52,.618,.713,.816,.98})
            foreach(double pitch in new[]{.00061,.00092,.00147,.0026})
            foreach(double speed in new[]{.195,.272,.31}){
                const double start=32.23;
                var m=new Impact(speed,-.15,1,.5,.01025,.13,-.05,.4,.25,2);
                var r=new Impact(speed,-.15,1,.5,.01025,-.13,-.05,.4,.25,2);
                var p=new Shear.RelayOrder(SiteRecord(m,start,phase-.000125/pitch,pitch),
                    SiteRecord(m,start,phase+.000125/pitch,pitch),.003);
                var q=new Shear.RelayOrder(SiteRecord(r,start,-phase-.000125/pitch,pitch),
                    SiteRecord(r,start,-phase+.000125/pitch,pitch),.003);
                for(int i=1;i<=250;i++){
                    p.Advance(i);q.Advance(i);
                    if(p.Contrast!=-q.Contrast||p.Unsigned!=-q.Unsigned)
                        throw new Exception("Reversing slip and the surface changed the lag magnitude");
                }
                if(OrderSign(p.Contrast)!=0)signed++;
                count++;
            }
            Check(count==96&&signed>0,"Ayrı aralıklarda doku ve kayma aynalanınca her milisaniyedeki sıra ölçüsünün yönü tersine dönüyor");
        }
    }
}
