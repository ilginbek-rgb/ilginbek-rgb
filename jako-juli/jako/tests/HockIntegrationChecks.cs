using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent midpoint quadrature in milliseconds. Use elapsed
        // time from the actual change, with no analytic crossing test.
        struct JointGrid {
            internal double Reference,Up,Down;
            internal void Append(double angle,double start,double end){
                const int parts=2048;
                double dt=(end-start)/parts;
                for(int i=0;i<parts;i++){
                    double t=(i+.5)*dt;
                    double r=angle+(Reference-angle)*Math.Exp(-t/60);
                    double w=dt*Math.Exp((start+t-1)/10)/(10*(1-Math.Exp(-.1)));
                    Up+=w*Math.Max(0,2*angle+32*(angle-r));
                    Down+=w*Math.Max(0,2*(1-angle)-32*(angle-r));
                }
                Reference=angle+(Reference-angle)*Math.Exp((start-end)/60);
            }
            internal double Error(double r,double up,double down){
                if(!(Math.Abs(r-Reference)<1e-12&&up>=0&&down>=0))
                    throw new Exception("Joint reference or rectification");
                return Math.Max(Math.Abs(Up-up),Math.Abs(Down-down));
            }
        }

        static void HockIntegralChecks(){
            // Stationary threshold inputs should neither gain nor lose
            // a pulse just because the two filters are now coupled.
            foreach(double x in new[]{0,.25,.5,.75,1}){
                var old=new HockAfferents();var timed=HockAfferents.Integrated();
                for(int i=0;i<=8;i++){
                    double now=2.1e9+.125*i;
                    old.Observe(now,Math.PI*x);timed.Observe(now,Math.PI*x);
                    SameJointSignal(old.Opening,timed.Opening);
                    SameJointSignal(old.Closing,timed.Closing);
                }
            }
            double worst=0;
            foreach(bool reverse in new[]{false,true})for(int i=0;i<=100;i++){
                double x=.375,r=x+x*Math.Exp(i*.01/60)/16;
                if(reverse){x=1-x;r=1-r;}
                var grid=new JointGrid{Reference=r};
                var sample=new HockAfferents.ContinuousExposure();
                grid.Append(x,0,1);sample.Hold(x,0,ref r);
                double up,down;sample.Complete(ref r,out up,out down);
                worst=Math.Max(worst,grid.Error(r,up,down));
                double tail=reverse?down:up;
                if(i==100?tail>1e-14:tail<=0)throw new Exception("Wrong active tail");
            }
            foreach(bool activity in new[]{false,true}){
                var random=new Random(9707);
                var a=HockAfferents.Integrated(activity);var b=HockAfferents.Integrated(activity);
                var plus=new StretchChannel(activity);var minus=new StretchChannel(activity);
                var sample=new HockAfferents.ContinuousExposure();
                double r=.5;
                var grid=new JointGrid{Reference=r};
                for(int t=0;t<500;t++){
                    grid.Up=grid.Down=0;
                    int count=1+random.Next(7);
                    for(int i=0;i<count;i++){
                        double x=t==0&&i==0?.5:random.NextDouble();
                        double start=(double)i/count,end=(i+1.0)/count;
                        grid.Append(x,start,end);
                        sample.Hold(x,start*.001,ref r);
                        double now=.001*(t+start);
                        a.Observe(now,Math.PI*x);
                        b.Observe(now,Math.PI);b.Observe(now,Math.PI*x);
                        b.Observe(.001*(t+.5*(start+end)),Math.PI*x);
                    }
                    double up,down;sample.Complete(ref r,out up,out down);
                    worst=Math.Max(worst,grid.Error(r,up,down));
                    double release=plus.Advance(grid.Up,t+1)+minus.Advance(grid.Down,t+1);
                    double at=.001*(t+1);
                    a.Observe(at,0);b.Observe(at,0);
                    SameJointSignal(plus,a.Opening);SameJointSignal(plus,b.Opening);
                    SameJointSignal(minus,a.Closing);SameJointSignal(minus,b.Closing);
                    if(a.LatestTick().Sum!=release||!a.LatestTick().Equals(b.LatestTick())||
                        a.ElapsedMs!=t+1||b.ElapsedMs!=t+1)
                        throw new Exception("Repeated or missing joint pulses");
                }
                a.Observe(.5002,Math.PI);a.Observe(.5008,0);
                b.Clear();
                foreach(var leg in new[]{a,b}){
                    leg.Observe(.7,1);leg.Observe(.825,2);leg.Observe(.95,1);
                }
                for(int t=0;t<250;t++)if(!a.Transmission(t).Equals(b.Transmission(t)))
                    throw new Exception("Stale joint reference after gap");
            }
            Console.WriteLine("    Continuous joint max error {0:E10}",worst);
            Check(worst<1e-8,"202 sıfır geçişi ve iki sinaps modelinde 1.000 ms boyunca eklem girdileri bağımsız sayısal hesapla uyuşuyor");
        }

        // Copy only the angles and pressure samples. Keep the historical
        // skin and terminal studies on their original set of joint spikes.
        sealed class HockIntegrationStudy {
            internal readonly HockAfferents[] Control={new HockAfferents(),new HockAfferents()};
            internal readonly HockReturn Prior=new HockReturn();
            HeatWaterBalance.SkinSeries control,continuous;
            int paths,shifted,counts,contrasts,forecasts,higher,lower;
            long oldRelays,newRelays,oldEmitted,newEmitted;
            double change,absolute,stored,water;
            bool different;
            internal void Start(Bird b){
                foreach(var joint in Control)joint.Clear();
                Prior.Interrupt();different=false;
                var pads=b.Attention.PadTouch;var legs=b.Attention.Hocks;
                control=SkinAccount(pads,Control[0],Control[1],8,.001);
                continuous=SkinAccount(pads,legs[0],legs[1],8,.001);
            }
            internal void Measure(Bird b,int frame){
                double now=b.ObservationTime;
                var legs=b.Attention.Hocks;
                for(int side=0;side<2;side++)Control[side].Observe(now,legs[side].Radians);
                Prior.Observe(now,Control,b.Attention.Soles);
                if(frame==0||frame%10!=0)return;
                for(int side=0;side<2;side++)for(int t=0;t<250;t++){
                    var a=Control[side].Tick(t);var z=legs[side].Tick(t);
                    oldEmitted+=a.Emitted;newEmitted+=z.Emitted;
                    oldRelays+=a.Relayed;newRelays+=z.Relayed;
                    if(a.Relayed!=z.Relayed)different=true;
                }
                var x=control.Read(now);var y=continuous.Read(now);
                if(x==null||y==null)throw new Exception("Missing integrated leg interval");
                if(frame!=80)return;
                var p=Prior.Latest.Value;var q=b.Attention.ReturningLoad.Latest.Value;
                if(p.Issued!=q.Issued||p.At!=q.At||p.Boundary!=q.Boundary||p.At<=p.Issued||
                    p.Observed!=q.Observed||p.Prior!=paths||q.Prior!=paths)
                    throw new Exception("Joint timing changed pressure or prediction opportunity");
                if(p.Contrast!=q.Contrast)contrasts++;
                if(!NearToe(p.Prediction,q.Prediction))forecasts++;
                if(different)shifted++;
                if(x.Signals.Relays!=y.Signals.Relays)counts++;
                double delta=SkinClosure(y,8,.001)-SkinClosure(x,8,.001);
                if(!NearToe(delta,0)){if(delta>0)higher++;else lower++;}
                change+=delta;absolute+=Math.Abs(delta);
                stored+=y.Body.StoredJ.Value-x.Body.StoredJ.Value;
                water+=y.Body.WaterChangeMg.Value-x.Body.WaterChangeMg.Value;
                paths++;
            }
            internal void Report(){
                Console.WriteLine("    Continuous joint {0} emission {1}/{2} relay {3}/{4} changed {5} totals {6} contrast {7} forecasts {8}",
                    paths,oldEmitted,newEmitted,oldRelays,newRelays,shifted,counts,contrasts,forecasts);
                Console.WriteLine("    Continuous balance {0}/{1} energy {2:E11} absolute {3:E11} heat {4:E11} water {5:E11}",
                    higher,lower,change/paths,absolute/paths,stored/paths,water/paths);
                Check(paths==20&&shifted==20&&counts==14&&oldEmitted==20504&&newEmitted==20537&&
                    oldRelays==2515&&newRelays==2532&&contrasts==4&&forecasts==0,
                    "Eklem uyumu 20 uçuşta da aktarım dizisini ve 4 uçuşta iki bacak arasındaki farkı değiştiriyor. Yük tahmini aynı kalıyor");
                Check(higher==16&&lower==4&&NearToe(change/paths,.00552681476377)&&
                    NearToe(absolute/paths,.00593123250611)&&NearToe(stored/paths,.00366161346138)&&
                    NearToe(water/paths,-.000241748805725),
                    "Aynı taban verisiyle 16 uçuşta yenileme maliyeti artıyor, 4 uçuşta azalıyor. İki hesapta da enerji, ısı ve su dengesi kapanıyor");
            }
        }
    }
}
