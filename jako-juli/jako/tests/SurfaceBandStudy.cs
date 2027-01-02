using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static Shear ReadBands(Impact impact,double start,double phase,double size=1){
            var texture=new Shear.Bands(impact,40,.001*size,.00025*size,phase,.6);
            var trace=new Shear(true,24,true);
            for(int t=0;t<250;t++)trace.ObserveBands(texture,(t-start)*.001);
            return trace;
        }
        // The relay receives local pressure contrast only. Compare the
        // physical labels after both traces have finished. A difference
        // in a pair of pulse trains is not a distance estimate.
        static void BandStudy(){
            int n=0,any=0,all=0,separate=0,matched=0,early=0,counts=0,scaled=0,pre=0;
            double first=0,second=0;
            var idle=new Shear(true,24);
            for(int i=0;i<250;i++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6})
            foreach(int change in new[]{0,-400,400}){
                var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                double start=32+entry[0],closing=entry[1]*.001;
                var m=new Impact(closing,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                var r=new Impact(closing,-.15,1,e,.01025,.13,-.05,mu,.25,2,2,-.13);
                if(m.Stop!=r.Stop||!NearToe(2*m.At(.03).SlipM,r.At(.03).SlipM))
                    throw new Exception("Different loading or travel ratio");
                double cut=m.Stop??m.Normal.Duration;
                var left=new Shear[8];var right=new Shear[8];
                int distinct=0;
                for(int i=0;i<8;i++){
                    double phase=(i+.5)/8;
                    var a=left[i]=ReadBands(m,start,phase);
                    var b=right[i]=ReadBands(r,start,phase);
                    double unused;
                    first+=WaveCost(a,quiet,out unused);second+=WaveCost(b,quiet,out unused);
                    int plus=0,minus=0,when=0;
                    for(int t=1;t<=a.Ticks;t++){
                        int p=a.Read(t,true).RelayPulses-b.Read(t,true).RelayPulses;
                        int q=a.Read(t,false).RelayPulses-b.Read(t,false).RelayPulses;
                        if(when==0&&(p!=0||q!=0))when=t;
                        plus+=p;minus+=q;
                    }
                    if(when==0)continue;
                    distinct++;
                    if(plus!=0||minus!=0)counts++;
                    if((when-start)*.001<cut)early++;
                    if((when-start)*.001<m.Normal.Duration)pre++;
                }
                matched+=distinct;
                if(distinct>0)any++;
                if(distinct==8){
                    all++;
                    bool unique=true;
                    for(int i=0;i<8&&unique;i++)for(int j=0;j<8;j++)
                        if(!WaveRelayDiff(left[i],right[j])){unique=false;break;}
                    if(unique)separate++;
                }
                // Scale the footprint and pitch with travel. The physical
                // distance changes again but the sampled bands match.
                int pick=n%8;
                var doubled=ReadBands(r,start,(pick+.5)/8,2);
                for(int t=1;t<=doubled.Ticks;t++){
                    SameShear(left[pick].Read(t,true),doubled.Read(t,true));
                    SameShear(left[pick].Read(t,false),doubled.Read(t,false));
                }
                n++;scaled++;
            }
            Console.WriteLine("    Bands n {0} distinguishable in any {1} all {2} disjoint {3} scaled equal {4}",n,any,all,separate,scaled);
            Console.WriteLine("    Bands phase pairs {0} changed {1} counts {2} early {3} before separation {4} cost {5:F9}/{6:F9}",
                n*8,matched,counts,early,pre,1000*first/(n*8),1000*second/(n*8));
            Check(n==918&&scaled==n&&any==918&&matched==7212&&counts==3546&&early==1346&&pre==3906,
                "Kayma mesafesi tek başına sinir sinyalini belirlemiyor. Aynı toplam kuvvette yerel basınç farkı bazı temasları ayırıyor");
            Check(separate==520&&all==862&&first>0&&second>first,
                "Başlangıç konumu, aktarım zamanlaması, rezerv yenilenmesi, ısı ve su birlikte hesaplanıyor");
        }
    }
}
