using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Prescribed incoming track. Its derivative and its displacement
        // are consistent, including at the first 25 ms observation.
        const double Frequency=2*Math.PI/.8;
        static double IncomingX(double t,double amplitude){
            return SweepSpeed*t+amplitude*Math.Sin(Frequency*t)/Frequency;
        }
        // Until issue time both tracks have exactly the same position and
        // speed. Only after issue does the speed change, over a 100 ms ramp.
        internal double[] AfterForecast(int axis,int startTick,int waitTicks,int change){
            double start=startTick/40.0,elapsed=waitTicks/40.0,t=start+elapsed;
            const double ramp=.1;
            double active=Math.Min(elapsed,ramp);
            double dv=change*active/ramp;
            double extra=dv*(elapsed-active/2);
            var span=ToSupport(axis,t);span.X-=extra;
            // Keep the new path shared. Reproject both speeds at the new
            // endpoint so target motion cannot masquerade as a speed error.
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var r=CompareEntry(40,axis,t,(Point)span,SweepSpeed*projection,(SweepSpeed+dv)*projection);
            return new[]{(double)axis,start,elapsed,change,SweepSpeed+dv,extra,span.X,span.Y,r[5],r[6],r[8],r[9]};
        }
        // Displacement in the approach frame, with zero acceleration until
        // the forecast has been issued. No future samples in the estimate.
        static double RampPosition(int tick,int change){
            double t=tick/40.0;
            return SweepSpeed*t+(t<=0?0:change*(t<.1?5*t*t:t-.05));
        }
        internal double[] ArrivalSlice(int axis,int startTick,int waitTicks,int change,int lag){
            double elapsed=waitTicks/40.0,t=(startTick+waitTicks)/40.0;
            int k=waitTicks-lag;
            double observed=40*(RampPosition(k,change)-RampPosition(k-1,change));
            double current=SweepSpeed+change*Math.Min(1,elapsed/.1);
            var span=ToSupport(axis,t);
            span.X+=SweepSpeed*elapsed-RampPosition(waitTicks,change);
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var r=CompareEntry(40,axis,t,(Point)span,observed*projection,current*projection);
            return new[]{(double)axis,startTick/40.0,elapsed,change,lag*25,observed,current,r[8],r[9]};
        }
        // Compare a backward secant with a constant-acceleration projection
        // through the three most recent arrivals. The projection is unaware
        // of ramp onset, duration, direction and the later true speed.
        internal double[] TangentSlice(int axis,int startTick,int waitTicks,int change,int lag){
            var row=ArrivalSlice(axis,startTick,waitTicks,change,lag);
            int k=waitTicks-lag;
            double prior=40*(RampPosition(k-1,change)-RampPosition(k-2,change));
            double estimate=row[5]+(lag+.5)*(row[5]-prior);
            double elapsed=waitTicks/40.0,t=(startTick+waitTicks)/40.0;
            var span=ToSupport(axis,t);
            span.X+=SweepSpeed*elapsed-RampPosition(waitTicks,change);
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var revised=CompareEntry(40,axis,t,(Point)span,estimate*projection,row[6]*projection);
            return new[]{row[0],row[1],row[2],row[3],row[4],row[5],estimate,row[6],row[7],revised[8]};
        }
        // Both approaches share the entire earlier history and the current
        // position. Only an intermediate observation could distinguish them.
        // Over 0..T the acceleration is sign * 325 * (3t/T - 1) px/s².
        static double HiddenPosition(double t,double duration,int sign){
            if(t<=0)return SweepSpeed*t;
            return SweepSpeed*t+sign*162.5*t*t*(t/duration-1);
        }
        internal double[] HiddenSlice(int axis,int startTick,int waitTicks){
            double duration=waitTicks/40.0,t=(startTick+waitTicks)/40.0;
            var span=ToSupport(axis,t);
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            double[] speed=new double[2],held=new double[2],extra=new double[2];
            double midpointGap=0;
            for(int j=0;j<2;j++){
                int sign=2*j-1;
                double x=HiddenPosition(duration,duration,sign);
                if(x!=SweepSpeed*duration||HiddenPosition(-.025,duration,sign)!=-SweepSpeed*.025)
                    throw new Exception("Different visible positions");
                speed[j]=SweepSpeed+sign*162.5*duration;
                double middle=HiddenPosition(duration*.5,duration,sign);
                midpointGap-=sign*middle;
                double measured=duration==0?SweepSpeed:2*(x-middle)/duration;
                held[j]=CompareEntry(40,axis,t,(Point)span,SweepSpeed*projection,speed[j]*projection)[8];
                extra[j]=CompareEntry(40,axis,t,(Point)span,measured*projection,speed[j]*projection)[8];
            }
            double separation=CompareEntry(40,axis,t,(Point)span,speed[0]*projection,speed[1]*projection)[8];
            return new[]{(double)axis,startTick/40.0,duration*1000,speed[0],speed[1],midpointGap,
                separation,Math.Max(held[0],held[1]),Math.Max(extra[0],extra[1])};
        }
        internal double[] SpeedSlice(int hz,int axis,int tick,int estimator,double amplitude){
            double t=tick/(double)hz,x=IncomingX(t,amplitude);
            var span=ToSupport(axis,t);
            span.X+=SweepSpeed*t-x;
            double current=SweepSpeed+amplitude*Math.Cos(Frequency*t);
            double measured=estimator==0?SweepSpeed+amplitude*Math.Cos(Frequency*(t-1.0/hz)):
                (x-IncomingX(t-.025,amplitude))/.025;
            // Keep the new tangent, remaining time and endpoint fixed.
            double projection=(SweepSeconds-t)*span.X/span.LengthSquared;
            var r=CompareEntry(hz,axis,t,(Point)span,measured*projection,current*projection);
            return new[]{r[0],r[1],r[2],(double)estimator,measured,current,r[5],r[6],r[7],r[8],r[9]};
        }
    }

    public static partial class Checks
    {
        static double[][] VariableSpeedRows(){
            var rows=new List<double[]>();
            foreach(int hz in new[]{10,20,40})
            for(int axis=0;axis<3;axis++)
            for(int tick=1;tick<=hz*12/5;tick++)
            for(int estimator=0;estimator<2;estimator++)
                rows.Add(new RoomTravel().SpeedSlice(hz,axis,tick,estimator,65));
            return rows.ToArray();
        }
        static double[][] PostForecastRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            foreach(int start in new[]{24,32,40,48})
            foreach(int change in new[]{-65,0,65})
            foreach(int ticks in new[]{0,1,2,3,4,6,8})
                rows.Add(new RoomTravel().AfterForecast(axis,start,ticks,change));
            return rows.ToArray();
        }
        static double[][] ArrivalSpeedRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            foreach(int start in new[]{24,32,40,48})
            foreach(int change in new[]{-65,0,65})
            for(int lag=0;lag<=2;lag++)
            for(int ticks=0;ticks<=8;ticks++)
                rows.Add(new RoomTravel().ArrivalSlice(axis,start,ticks,change,lag));
            return rows.ToArray();
        }
        static double[][] TangentRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            foreach(int start in new[]{24,32,40,48})
            foreach(int change in new[]{-65,0,65})
            for(int lag=0;lag<=2;lag++)
            for(int ticks=0;ticks<=8;ticks++)
                rows.Add(new RoomTravel().TangentSlice(axis,start,ticks,change,lag));
            return rows.ToArray();
        }
        static double[][] HiddenSpeedRows(){
            var rows=new List<double[]>();
            for(int axis=0;axis<3;axis++)
            foreach(int start in new[]{24,32,40,48})
            for(int n=0;n<=4;n++)rows.Add(new RoomTravel().HiddenSlice(axis,start,n));
            return rows.ToArray();
        }
        static void HiddenSpeedChecks(){
            var rows=HiddenSpeedRows();
            int same=0,distinct=0,improved=0;
            double peak=0;
            foreach(var r in rows){
                double t=r[2]/1000;
                if(!Near(r[3]+r[4],770)||!Near(r[4]-r[3],325*t)||!Near(r[5],650*t*t/16))
                    throw new Exception("Hidden interval displacement");
                if(t==0){
                    if(r[6]>1e-8||r[7]>1e-8||r[8]>1e-8)throw new Exception("Zero delay");
                    same++;continue;
                }
                if(r[6]>1e-8&&r[7]+1e-8>=r[6]/2)distinct++;
                if(r[8]<r[7]-1e-8)improved++;
                peak=Math.Max(peak,r[6]);
            }
            Check(rows.Length==60&&same==12&&distinct==48,
                "Aynı uç konumları gizli aralıkta farklı hızlara ve gövde izdüşümlerine izin veriyor");
            Console.WriteLine("    Ara konumla azalan {0}, en büyük ayrım {1:F6} px",improved,peak);
            Check(improved==48,"Bu eğrilerde ek ara konum iki olası girişin en büyük hatasını azaltıyor");
        }
        static void TangentChecks(){
            HiddenSpeedChecks();
            var rows=TangentRows();
            int same=0,better=0,worse=0,unseen=0;
            foreach(var r in rows){
                int n=(int)Math.Round(r[2]*40),lag=(int)r[4]/25,k=n-lag;
                // Secant averages on the two preceding intervals, in ramp units.
                double last=Math.Max(0,Math.Min(4,k-.5)),prior=Math.Max(0,Math.Min(4,k-1.5));
                double predicted=385+r[3]*(last+(last-prior)*(lag+.5))/4;
                if(!Near(predicted,r[6])||!Near(385+r[3]*Math.Min(n,4)/4,r[7]))throw new Exception("Tangent timing");
                if(k<=0&&r[3]!=0&&n>0){
                    if(!Near(r[6],385))throw new Exception("Future information");
                    unseen++;
                }
                if(Math.Abs(r[8]-r[9])<1e-8)same++;
                else if(r[8]>r[9])better++;
                else worse++;
            }
            Console.WriteLine("    Üç konum · azalan {0}, artan {1}, aynı {2}",better,worse,same);
            Check(rows.Length==972&&unseen==72&&same==612&&better==240&&worse==120,
                "Hız değişimi henüz ulaşmadan öngörü yok, sabit ivme varsayımı geçişin sonunda hatayı artırabiliyor");
        }
        static void ArrivalSpeedChecks(){
            TangentChecks();
            var rows=ArrivalSpeedRows();
            int exact=0,stale=0;
            bool matched=true;
            foreach(var r in rows){
                int ms=(int)Math.Round(r[2]*1000);
                double change=r[3],lag=r[4];
                double expected=385+change*Math.Max(0,Math.Min(1,(ms-lag-12.5)/100));
                matched&=Near(r[5],expected)&&Near(r[6],385+change*Math.Min(1,ms/100.0));
                if(change==0||ms==0||ms>=125+lag){
                    if(Near(r[5],r[6])&&r[7]<1e-8)exact++;
                }else if(!Near(r[5],r[6])&&r[7]>1e-8&&r[8]>0)stale++;
            }
            Check(matched&&rows.Length==972,"Giriş hızı yalnızca ulaşmış iki konumdan hesaplanıyor");
            Check(exact==612&&stale==360,
                "Hız değişimi bitince son 25 ms aralığı da yeni hızda geçtiğinde izdüşüm farkı kapanıyor");
        }
        static void PostForecastChecks(){
            ArrivalSpeedChecks();
            var rows=PostForecastRows();
            int same=0,changed=0;
            bool valid=true;
            foreach(var r in rows){
                double dt=r[2],speed=r[4],delta=r[5],end=r[6],vertical=r[7];
                double expected=dt<=.1?r[3]*dt*dt*5:r[3]*(dt-.05);
                valid&=Near(delta,expected)&&Near(speed,385+r[3]*Math.Min(dt*10,1))&&
                    r[8]>0&&r[8]<2.8&&r[9]>0&&r[9]<2.8&&r[11]>=0&&r[11]<=r[10]+1e-12;
                double t=r[1]+dt;
                double offset=8*Math.Sin(t*Math.PI*2/.8);
                valid&=Near(end+delta+385*t,1232+(r[0]==1?offset:0))&&Near(vertical,r[0]==2?offset:0);
                if(dt==0||r[3]==0){
                    if(Near(r[8],r[9])&&Near(r[10],0))same++;
                }else if(r[10]>0&&r[11]>0&&Math.Sign(r[9]-r[8])==Math.Sign(r[3]))changed++;
            }
            Check(rows.Length==252&&valid,"Tahminden sonra hızın değişmesi yeni konuma ve aynı dal geometrisine yansıyor");
            Check(same==108&&changed==144,"Başlangıç ve sabit hız kontrolleri örtüşüyor, 144 gecikmede yalnız hız farkı ölçülüyor");
        }
        static void VariableSpeedChecks(){
            SupportEdgeChecks();
            PostForecastChecks();
            var rows=VariableSpeedRows();
            var high=new double[3,3,2];
            bool physical=true,controls=true,identical=true;
            foreach(var r in rows){
                int axis=(int)r[1],method=(int)r[3],rate=r[0]==10?0:r[0]==20?1:2;
                high[rate,axis,method]=Math.Max(high[rate,axis,method],r[9]);
                physical&=r[4]>=320-1e-8&&r[4]<=450+1e-8&&r[5]>=320&&r[5]<=450&&
                    r[6]>0&&r[6]<2.8&&r[7]>0&&r[7]<2.8&&r[10]>=0&&r[10]<=r[9]+1e-12;
            }
            for(int axis=0;axis<3;axis++){
                for(int method=0;method<2;method++){
                    var r=new RoomTravel().SpeedSlice(20,axis,13,method,0);
                    controls&=Math.Abs(r[6]-r[7])<1e-11&&r[9]<1e-8;
                }
                // Compare evaluation at the exact same instant, t = 0.6 s.
                double? first=null;
                foreach(int hz in new[]{10,20,40}){
                    var r=new RoomTravel().SpeedSlice(hz,axis,3*hz/5,1,65);
                    identical&=!first.HasValue||Math.Abs(r[9]-first.Value)<1e-9;
                    first=r[9];
                }
                physical&=high[0,axis,0]>high[1,axis,0]&&high[1,axis,0]>high[2,axis,0]&&
                    high[2,axis,0]>0&&high[2,axis,1]>0;
            }
            Check(controls,"Sabit giriş hızında üç dal geometrisi ve iki hız ölçümü aynı sonucu veriyor");
            Check(identical,"25 ms hız ortalaması aynı anda üç örnekleme hızında aynı farkı veriyor");
            Check(rows.Length==1008&&physical,"Değişken hızda giriş katsayıları sınır içinde ve eski hızın etkisi ayrı ölçülüyor");
        }
    }
}
