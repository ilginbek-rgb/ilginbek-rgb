using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static void SetDigitLoad(double[] loads,int foot,int digit,double load){
            int start=(4*foot+digit)*3;
            for(int i=start;i<start+3;i++)loads[i]=load;
        }
        // Two linear ramps with identical shapes and a 100 ms offset.
        static PlantarAfferents RampPair(int foot,int early,int late,int step){
            var a=new PlantarAfferents();
            var loads=new double[PlantarAfferents.Pads];
            for(int t=0;t<=500;t+=step){
                SetDigitLoad(loads,foot,early,.72*Math.Min(1,Math.Max(0,(t-250)/50.0)));
                SetDigitLoad(loads,foot,late,.72*Math.Min(1,Math.Max(0,(t-350)/50.0)));
                a.Observe(t/1000.0,loads);
                a.Observe(t/1000.0,loads);
            }
            return a;
        }
        static int?[][] DigitWindowRows(){
            var rows=new List<int?[]>();
            for(int swap=0;swap<=1;swap++){
                var a=RampPair(0,swap,1-swap,50);
                for(int d=0;d<4;d++)for(int c=0;c<PlantarAfferents.Channels;c++){
                    var w=a.DigitAt(.5,0,d,c).Value;
                    rows.Add(new int?[]{swap,d+1,c,w.Pulses,w.FirstMs,a.Pulses(0,c)});
                }
            }
            return rows.ToArray();
        }
        static void DigitWindowChecks(){
            int[] first={38,30,0,24,60},early={31,19,0,38,20},late={17,17,0,21,9};
            bool counts=true,times=true,pooled=true,quiet=true;
            foreach(int step in new[]{1,10,50})
            for(int foot=0;foot<2;foot++)for(int i=0;i<4;i++)for(int j=0;j<4;j++){
                if(i==j)continue;
                var a=RampPair(foot,i,j,step);
                for(int c=0;c<PlantarAfferents.Channels;c++){
                    pooled&=a.Pulses(foot,c)==early[c]+late[c]&&a.Pulses(1-foot,c)==0;
                    for(int d=0;d<4;d++){
                        var w=a.DigitAt(.5,foot,d,c).Value;
                        var other=a.DigitAt(.5,1-foot,d,c).Value;
                        int expected=d==i?early[c]:d==j?late[c]:0;
                        counts&=w.Pulses==expected;
                        times&=expected==0?!w.FirstMs.HasValue:w.FirstMs==first[c]+(d==i?0:100);
                        quiet&=other.Pulses==0&&!other.FirstMs.HasValue;
                    }
                }
            }
            Check(pooled,"İki farklı yük sırası her beş kanalda aynı ayak toplamını veriyor");
            Check(counts&&times,"İki ayakta 24 yerleşim ve üç örnekleme aralığında parmak sayıları ve ilk atım süreleri korunuyor");
            Check(quiet,"Yüksüz karşı ayakta ölçülen sıfır ile eksik ilk atım ayrılıyor");
            var b=RampPair(1,3,2,50);
            var held=new double[PlantarAfferents.Pads];
            for(int d=2;d<=3;d++)SetDigitLoad(held,1,d,.72);
            b.Observe(.523,held);
            bool edge=b.DigitAt(.523,1,3,PlantarAfferents.Sensitive).Value.FirstMs==1;
            b.Observe(.524,held);
            Check(edge&&b.DigitAt(.524,1,3,PlantarAfferents.Sensitive).Value.FirstMs>1,
                "Sınırdaki eski atım tam bir milisaniye sonra pencereden çıkıyor");
            Check(!b.DigitAt(.523,1,3,0).HasValue&&b.DigitAt(.649,1,3,0).HasValue&&
                !b.DigitAt(.650,1,3,0).HasValue,"Geriye veya ölçüm aralığının ilerisine atım taşınmıyor");
            b.Observe(.650,held);
            bool blank=!b.DigitAt(.650,1,3,0).HasValue&&b.Pulses(1,0)==0;
            b.Observe(.775,held);
            b.Observe(.9,held);
            held[0]=double.NaN;
            b.Observe(.901,held);
            Check(blank&&!b.DigitAt(.901,1,3,0).HasValue&&b.Pulses(1,0)==0,
                "Boşluk ve bozuk giriş parmak atım izlerini temizliyor");
            var all=new PlantarAfferents();
            var input=new double[PlantarAfferents.Pads];
            bool together=true,release=false;
            for(int ms=0;ms<=1500;ms+=10){
                for(int k=0;k<input.Length;k++)input[k]=ms<750?.72:0;
                all.Observe(ms/1000.0,input);
                if(ms<250)continue;
                for(int c=0;c<PlantarAfferents.Channels;c++){
                    var w=all.DigitAt(ms/1000.0,0,0,c).Value;
                    if(c==2&&w.Pulses>0)release=true;
                    for(int f=0;f<2;f++)for(int d=0;d<4;d++){
                        var x=all.DigitAt(ms/1000.0,f,d,c).Value;
                        together&=x.Pulses==w.Pulses&&x.FirstMs==w.FirstMs&&
                            all.Pulses(f,c)==4*w.Pulses&&(ms<1500||x.Pulses==0);
                    }
                }
            }
            Check(together&&release,"Sekiz parmak aynı anda yüklenip boşalırken her atım ayrı girip ayrı çıkıyor");
            var pulse=new PlantarAfferents();
            for(int t=0;t<=500;t+=10){
                SetDigitLoad(input,0,0,t==260?.72:0);
                SetDigitLoad(input,0,1,t==310?.72:0);
                pulse.Observe(t/1000.0,input);
            }
            var p=pulse.DigitAt(.5,0,0,1).Value;
            var q=pulse.DigitAt(.5,0,1,1).Value;
            Check(p.Pulses>0&&p.Pulses==q.Pulses&&q.FirstMs==p.FirstMs+50,
                "Atım sayıları eşitken bile kısa yükler arasındaki 50 ms fark okunabiliyor");
        }
    }
}
