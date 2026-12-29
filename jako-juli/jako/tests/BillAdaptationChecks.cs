using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void BillRateChecks(double[][] rows){
            int common=0,distinct=0,split=0;
            int[] gaps=new int[5];
            for(int i=0;i<rows.Length;i+=2){
                var first=rows[i];var r=rows[i+1];
                if(first[14]!=1||r[14]!=1||r[17]!=1||r[24]<0||r[25]<0)
                    throw new Exception("Missing overlap transition");
                bool together=first[17]==1;
                if(together)common++;
                int gap=(int)(r[25]-r[24]);
                gaps[gap]++;
                // Under continuous overlap the largest possible contrast
                // follows from the first positive sample alone.
                for(int part=0;part<2;part++){
                    int coarse=15+part*3,fine=20+part*2;
                    double latest=r[24+part]*.01;
                    double coarseTime=part==0||together?first[5]:first[5]+.04;
                    if(Math.Abs(r[fine+1]-Math.Exp((latest-r[5])/.04))>1e-10||
                       Math.Abs(r[coarse+1]-Math.Exp((coarseTime-r[5])/.04))>1e-10||
                       r[fine]<r[coarse]-1e-10||r[fine+1]>r[coarse+1]+1e-10)
                        throw new Exception("Unexpected range in dip "+i);
                }
                if(r[16]<r[18]||r[19]<r[15])throw new Exception("Unexpected separation at 25 Hz");
                if(r[21]<r[22]){
                    distinct++;
                    if(together)split++;
                }
            }
            Check(common==110&&gaps[0]==18&&gaps[1]==83&&gaps[2]==58&&gaps[3]==18&&gaps[4]==5,
                "Aynı 182 geometride daha sık ölçümle iki gaga bölgesinin ilk kesişme aralıkları ayrışıyor");
            Check(distinct==81&&split==29,
                "En derin örnekte iki sinyal aralığı 25 Hz’de hep örtüşüyor, 100 Hz’de 81 kez ayrılıyor");
        }

        // Independent reference. Evolve A directly for both initial
        // endpoints and every placement of a switch on a sample edge.
        static void BillEnvelopeChecks(){
            var gaps=new[]{.006,.082,.011,.1,.036,.012,.057};
            int cases=0;
            for(int code=0;code<256;code++){
                int start=code&1,changes=0;
                var signal=new BillContrast(start==1);
                for(int i=0;i<gaps.Length;i++){
                    int pair=(code>>i)&3;
                    if(pair==1||pair==2)changes++;
                    signal=new BillContrast(signal,pair>=2,Math.Exp(-gaps[i]/.040));
                }
                double low=1,high=-1;
                for(int choice=0;choice<(2<<changes);choice++){
                    int pick=choice>>1;
                    double a=choice&1;
                    for(int i=0;i<gaps.Length;i++){
                        int before=(code>>i)&1,after=(code>>(i+1))&1;
                        int held=(pick&1)==0?before:after;
                        if(before!=after)pick>>=1;
                        a=held+(a-held)*Math.Exp(-gaps[i]*25);
                    }
                    double value=(code>>7)-a;
                    low=Math.Min(low,value);high=Math.Max(high,value);cases++;
                }
                if(Math.Abs(signal.Low-low)>1e-12||Math.Abs(signal.High-high)>1e-12||
                   signal.Low>signal.High||signal.Changed!=(changes!=0))
                    throw new Exception("Contrast envelope "+code);
            }
            Check(cases==8748,"256 temas dizisinde 8.748 uç durum bağımsız uyum hesabıyla uyuşuyor");
        }

        static void BillAdaptationChecks(){
            BillEnvelopeChecks();
            BillChangeChecks();
            var bird=Fresh();var scene=new PerchFurniture();var motion=new BirdMotion();
            bird.Bowl=new double[]{20,0,0,0};scene.Update(bird,motion);
            var sense=bird.Attention.Bill;
            Action<double,BillContact> sample=(t,c)=>sense.Observe(t,new Point3D(),scene,0,c.Any,null,c);
            var empty=new BillContact();var bed=new BillContact();bed.Include(0,BillParts.Fixed);
            var loose=new BillContact();loose.Include(2,BillParts.Flexible);
            var both=Slots(2,3,4);
            var stamp=DateTime.UtcNow;
            Func<bool,string> read=fresh=>CareReading.Read(bird,stamp,new CareSignals(),fresh,false,stamp,0,
                false,false,stamp,0).BillDetail;
            foreach(int step in new[]{40,10}){
                sense.Clear();
                for(int ms=0;ms<=440;ms+=step){
                    // Only the reference knows the change times between frames.
                    sample(ms*.001,ms>=155&&ms<315?bed:empty);
                    var a=sense.Adaptation.Value;
                    double expected=ms<155?0:ms<315?Math.Exp((155-ms)/40.0):
                        (Math.Exp(-4)-1)*Math.Exp((315-ms)/40.0);
                    if(a.Flexible.Changed||a.Fixed.High<expected-1e-12||a.Fixed.Low>expected+1e-12)
                        throw new Exception("Contact history "+ms);
                    if(ms==160||ms==320){
                        // Both sampled states last 160 ms to the next edge.
                        double limit=Math.Exp(-step/40.0)-Math.Exp(-4);
                        if(ms==160)Check(Near(a.Fixed.Low,limit)&&a.Fixed.High==1,
                            "Gaga sinyali ilk kesişme zamanının belirsizliğini taşıyor, adım "+step+" ms");
                        else Check(Near(a.Fixed.High,-limit)&&a.Fixed.Low<0,
                            "İlk ayrılma sinyali önceki kesişme süresini koruyor, adım "+step+" ms");
                    }
                }
            }
            // An unobserved short contact is a limit of the reconstruction.
            sense.Clear();sample(0,empty);sample(.04,empty);
            bool silent=!sense.Adaptation.Value.Fixed.Changed;
            sense.Clear();sample(0,empty);sample(.01,bed);sample(.02,bed);sample(.03,empty);sample(.04,empty);
            Check(silent&&sense.Adaptation.Value.Fixed.Changed&&sense.Adaptation.Value.Fixed.High<0,
                "İki kare arasında kalabilen kısa temas yalnız daha sık gözlemde kayda giriyor");
            sense.Clear();
            sample(1,empty);sample(1.06,empty);sample(1.12,empty);
            sample(1.16,both);sample(1.16,empty);
            var corrected=sense.Adaptation.Value;
            Check(!corrected.Fixed.Changed&&!corrected.Flexible.Changed&&
                Near(corrected.Fixed.Low,-Math.Exp(-4))&&corrected.Fixed.High==0,
                "Aynı andaki düzeltme sahte bir ayrılma üretmiyor");
            sample(1.16,bed);sample(1.20,both);
            var held=sense.Adaptation.Value;
            Check(Near(held.Fixed.High,Math.Exp(-1))&&held.Flexible.High==1&&held.Flexible.Low>0,
                "Temas tabakadan tanelere geçerken sabit bölgenin sinyali yenilenmiyor");
            sample(1.24,loose);At(bird,1.24);
            var state=sense.Adaptation.Value;
            var seed=bird.Seed;var action=bird.Action;var goal=bird.Target;
            string line=read(true);
            Check(state.Fixed.High<0&&state.Flexible.Low>0&&line.Contains("Gaga değişim sinyali")&&
                line==read(true)&&read(false)==null&&bird.Seed==seed&&bird.Action==action&&
                bird.Target==goal&&bird.Eaten==0&&bird.Bowl[0]==20,
                "İki bölge aynı anda karşıt işaret verebiliyor, gösterge kararı ve yemi değiştirmiyor");
            sample(1.24,loose);
            var repeat=sense.Adaptation.Value;
            Check(repeat.Fixed.Low==state.Fixed.Low&&repeat.Fixed.High==state.Fixed.High&&
                repeat.Flexible.Low==state.Flexible.Low&&repeat.Flexible.High==state.Flexible.High,
                "Aynı örneği yeniden okumak sinyali güçlendirmiyor ve söndürmüyor");
            sense.Observe(1.28,new Point3D(),scene,0,true);
            bool lost=!sense.Adaptation.HasValue;sample(1.32,both);
            var restart=sense.Adaptation.Value;
            sense.Observe(1.36,new Point3D(),scene,0,null);
            Check(lost&&restart.Fixed.Low==0&&restart.Fixed.High==1&&!restart.Fixed.Changed&&
                !sense.Adaptation.HasValue,"Eksik örnek veya bilinmeyen temas bölgesi ayrılma sayılmıyor");
            sample(1.40,empty);sample(1.44,both);
            bird.Bowl[0]=18;scene.Update(bird,motion);
            sample(1.48,empty);var fill=sense.Adaptation.Value;
            sample(1.52,bed);sample(1.65,loose);var gap=sense.Adaptation.Value;
            sample(1.64,both);var rewind=sense.Adaptation.Value;
            sense.Clear();
            Check(fill.Fixed.Changed&&fill.Fixed.Low==-1&&fill.Fixed.High==0&&!gap.Fixed.Changed&&!gap.Flexible.Changed&&
                !rewind.Fixed.Changed&&!sense.Adaptation.HasValue,
                "Yem yüzeyi yenilenirken ayrılma gözlenebiliyor, kesinti ve saat dönüşünde uyum sıfırlanıyor");
        }
    }
}
