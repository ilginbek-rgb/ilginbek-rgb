using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void StretchReleaseChecks(){
            // Three endings fire together. Sum the remaining deficits
            // from all earlier releases independently of the recurrence.
            int[] fired={1,6,12,32,115,123,246,251,259,380};
            var weights=new double[fired.Length];
            var channel=new StretchChannel();
            for(int t=1;t<=400;t++){
                int k=Array.IndexOf(fired,t-3);
                double expected=0;
                if(k>=0){
                    expected=3;
                    for(int i=0;i<k;i++)expected-=.25*weights[i]*Math.Exp((fired[i]-fired[k])/80.0);
                    weights[k]=expected;
                }
                double actual=channel.Advance(Array.IndexOf(fired,t)>=0?100:0,t);
                if(!NearToe(actual,expected))throw new Exception("Fresh terminal release");
            }
            Check(channel.Received==30&&weights[1]<weights[0]&&weights[9]>weights[8],
                "Üç sinapsın salımı önceki her varıştan kalan açıkla hesaplanıyor, iletim gecikmesi korunuyor");

            var pads=new PadOnset();
            var legs=new[]{new HockAfferents(),new HockAfferents()};
            var drive=new double[4];var expectedRelease=new double[4,250];
            var levels=new double[24];
            for(int t=0;t<=819;t++){
                double now=t*.001;
                for(int p=0;p<24;p++)levels[p]=((p*7+t)%93)/93.0;
                pads.Observe(now,levels,null);
                for(int side=0;side<2;side++){
                    var h=legs[side];
                    h.Observe(now,1.3+.5*Math.Sin(t*.07+side));
                    for(int offset=0;offset<2;offset++){
                        int k=2*side+offset;
                        double g=0;
                        if(offset==0)for(int j=0;j<12;j++)g+=pads.Read(12*side+j).Conductance;
                        else g=h.Opening.Conductance+h.Closing.Conductance;
                        // Recover the impulse from independent membrane
                        // inputs, including decay from outside the window.
                        if(t>569)expectedRelease[k,t-570]=g-drive[k]*Math.Exp(-1.0/12);
                        drive[k]=g;
                    }
                }
            }
            double total=0;
            for(int k=0;k<4;k++)for(int t=0;t<250;t++){
                var w=k%2==0?pads.Tick(t,k/2):legs[k/2].Transmission(t);
                if(!(w.Sum>=0&&w.Sum<=w.Arrivals)||!NearToe(w.Sum,expectedRelease[k,t]))
                    throw new Exception("Release timing or later residual");
                total+=w.Sum;
            }
            var window=SkinBill(pads,819*.001,40,legs[0],legs[1],8,.001);
            Check(window!=null&&total>0&&NearToe(window.Signals.ReleaseWeight,total),
                "İki ayakta deri ve eklem için 1.000 salım ölçümü iletkenlik değişimiyle uyuşuyor");
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-.001}){
                try{SkinAccount(pads,scaled:bad);throw new Exception("Invalid release price");}
                catch(ArgumentOutOfRangeException){}
            }
        }

        static void SkinReleaseChecks(){
            StretchReleaseChecks();
            int pairs=0,early=0,late=0,turn=0;
            for(int ms=10;ms<=100;ms+=10)for(int scale=1;scale<=20;scale++){
                double depth=.05*scale;
                var slow=MovingSkin(ms,depth,true,0);var fast=MovingSkin(ms,depth,false,0);
                var a=SkinAccount(slow,scaled:.001);var b=SkinAccount(fast,scaled:.001);
                var s=a.Read(.25);var f=b.Read(.25);
                if(s.Signals.Emissions!=f.Signals.Emissions||s.Signals.Arrivals!=f.Signals.Arrivals||
                    s.Signals.Relays!=f.Signals.Relays)continue;
                pairs++;
                SameSkinAccount(s,SkinBill(slow,.25,scaled:.001));
                SameSkinAccount(f,SkinBill(fast,.25,scaled:.001));
                double first=SkinClosure(f,2,.001)-SkinClosure(s,2,.001);
                if(Math.Abs(first)>1e-10)early++;
                var levels=new double[24];
                levels[0]=PadOnset.Depth(PerchSurface.Surface(.31,.3,.024*(1-depth)),0);
                for(int t=375;t<=750;t+=125){
                    slow.Observe(.001*t,levels,0);fast.Observe(.001*t,levels,0);
                    s=a.Read(.001*t);f=b.Read(.001*t);
                }
                if(s.Signals.Emissions!=f.Signals.Emissions||s.Signals.Arrivals!=f.Signals.Arrivals||
                    s.Signals.Relays!=f.Signals.Relays)throw new Exception("Different final counts");
                double last=SkinClosure(f,2,.001)-SkinClosure(s,2,.001);
                if(Math.Abs(last)>1e-10)late++;
                if(Math.Abs(first)>1e-10&&Math.Abs(last)>1e-10&&first*last<0){
                    turn++;
                    if(ms!=10||scale!=8||!NearToe(first,-.0004778825732)||!NearToe(last,.00002570474))
                        throw new Exception("Unexpected sign reversal");
                    Console.WriteLine("    Equal counts · fast minus slow {0:G9} then {1:G9} J/kg",first,last);
                }
            }
            Check(pairs==38&&early==10&&late==17&&turn==1,
                "Atım sayıları eşit 38 çiftin 10 tanesinde salım maliyeti farklı, yarım saniye sonra 17 çiftte farklı ve birinde sıralama ters");
        }
    }
}
