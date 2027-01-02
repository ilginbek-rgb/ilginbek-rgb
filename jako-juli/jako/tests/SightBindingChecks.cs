using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Recreate both predictions directly from the weighted design
        // matrix. Do not use the running cell counts or their closed form.
        static double BindingFit(double[,] sums,bool previous,int columns){
            var v=(double[,])sums.Clone();
            if(columns==4)v[3,3]+=1;
            for(int i=0;i<columns;i++){
                double pivot=v[i,i];
                if(!(pivot>1e-10))throw new Exception("Missing contrast");
                for(int k=0;k<=4;k++)v[i,k]/=pivot;
                for(int j=0;j<columns;j++)if(i!=j){
                    double amount=v[j,i];
                    for(int k=0;k<=4;k++)v[j,k]-=amount*v[i,k];
                }
            }
            return v[0,4]+v[1,4]+(previous?v[2,4]+(columns==4?v[3,4]:0):0);
        }
        static void BindingClock(){
            var rng=new Random(480105);
            SightContinuity[] streams=null;
            var links=Enumerable.Range(0,6).Select(i=>new SoloContrast{Cue=TrendCue}).ToArray();
            var history=new List<double[]>();int compared=0,skipped=0;
            for(int camera=1;camera<=3;camera++){
                bool? previous=null;history.Clear();
                for(int t=1;t<=180;t++){
                    int id=t<=10?0:rng.Next(t<80?3:6);
                    var link=links[id];
                    var p=SightContinuity.Freeze(ref streams,TrendCue,camera,t,rng.NextDouble(),link.Binding).Value;
                    if(p.Previous!=previous)throw new Exception("Old camera, missing result or duplicate");
                    if(previous.HasValue){
                        double cross=0,power=1;
                        var sums=new double[4,5];int mask=0;
                        for(int i=0;i<history.Count;i++){
                            double[] row=history[i];double weight=Math.Pow(.5,(history.Count-1-i)/32.0);
                            double local=row[0]==id?1:0;
                            var design=new[]{1,local,row[1],local*row[1],row[2]};
                            for(int j=0;j<4;j++)for(int k=0;k<=4;k++)sums[j,k]+=weight*design[j]*design[k];
                            mask|=1<<(int)(2*local+row[1]);
                            cross+=weight*row[3]*row[4];power+=weight*row[3]*row[3];
                        }
                        double d=0;
                        if(mask==15){
                            d=BindingFit(sums,previous.Value,4)-BindingFit(sums,previous.Value,3);
                            if(!p.Difference.HasValue||!NearToe(d,p.Difference.Value))
                                throw new Exception("Interaction disagrees with batch regression");
                            compared++;
                        }else{
                            if(p.Difference.HasValue)throw new Exception("Absent cell scored");
                            skipped++;
                        }
                        double gain=Math.Max(0,Math.Min(1,cross/power));
                        double fitted=Math.Max(0,Math.Min(1,p.Adjusted+gain*d));
                        if(!NearToe(fitted,p.Related))throw new Exception("Reused an outcome or old weight");
                    }
                    if(t%13==0){previous=null;continue;}
                    bool hit=rng.Next(2)==0;
                    if(previous.HasValue)history.Add(new[]{(double)id,previous.Value?1.0:0,hit?1.0:0,
                        p.Difference.GetValueOrDefault(),(hit?1.0:0)-p.Adjusted});
                    SightContinuity.Complete(streams,TrendCue,camera,t,p,hit,link);
                    SightContinuity.Complete(streams,TrendCue,camera,t,p,!hit,link);
                    previous=hit;
                }
            }
            Check(compared>375&&skipped>24,
                "Sözcük ile son algının ortak katkısı üç kamera dizisinde geçmişin tamamından ayrı ayrı hesaplanan iki regresyonla uyuşuyor");
        }
        static void BindingDelivery(){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool.Solo;
            Func<int,string,ReceptiveWindow> next=(i,code)=>DecodeSoloTest(b,800+20*i,code+(char)(0x400+i));
            bool[] order={true,true,false,true,false,false,false,true};
            // Each familiar word follows both hits and misses.
            for(int i=0;i<32;i++)SettleSolo(b,next(i,i%2==0?"x":"y"),order[i%8]);
            var row=SoloFor(b,'y').BeforeHit.Single();
            var binding=row.Binding;
            var late=next(32,"y");var pending=next(33,"x");
            if(binding==null||!late.SoloTrials.Single().Stream.Value.Difference.HasValue||
                pending.SoloTrials.Single().Stream.Value.Difference.HasValue)
                throw new Exception("Unknown predecessor");
            SettleSolo(b,pending,false);
            var ready=next(34,"x");var expected=ready.SoloTrials.Single().Stream.Value;
            int windows=(int)pool.Continuity.Windows;
            SettleSolo(b,late,true);
            if(pool.Continuity.Windows!=windows+1||!expected.Difference.HasValue||
                !CareReading.PairedSightLine(pool).Contains("Dört karşılaştırma"))
                throw new Exception("Frozen result or readout");
            SettleSolo(b,ready,true);
            var uncertain=next(35,"x");
            if(uncertain.SoloTrials.Single().Stream.Value.Previous!=true)throw new Exception("No clear predecessor");
            SettleSolo(b,uncertain,false,true);
            if(next(36,"y").SoloTrials.Single().Stream.Value.Previous.HasValue)
                throw new Exception("Uncertain visual input used as a miss");
            CompanyEpisode(b,800+20*37,"y",true);
            if(SoloFor(b,'y').Find(TrendCue).Binding!=binding)
                throw new Exception("Binding discarded on first isolated detection");
            b.Attention.Language.NewCameraSeries(800+20*38);
            SettleSolo(b,next(39,"x"),true);
            var fresh=next(40,"y").SoloTrials.Single().Stream.Value;
            Check(fresh.Previous==true&&!fresh.Difference.HasValue&&fresh.Related==fresh.Adjusted&&
                b.Mind.Language.Valid(b.Time),
                "Geç ve belirsiz sonuçlar sırayı doldurmuyor. İlk tekil görüşte geçmiş korunuyor, yeni kamerada eski ilişki kullanılmıyor");
        }
        enum BindMode { ByWord,ByLast,Independent,Additive,Interaction,Reversed,Lost }
        static double[] BindingRun(bool[] x,bool[] hits){
            var b=IsolatedWords();var language=b.Mind.Language;var pool=language.ReceptivePool.Solo;
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            var companions=new HashSet<int>();
            int half=x.Length/2,covered=0;double sum=0;
            double[] score=new double[7];
            for(int i=0;i<x.Length;i++){
                string word=x[i]?"x":"y",other=((char)(0x400+i)).ToString();
                var w=DecodeSoloTest(b,800+20*i,i<half?word+other:other+word);
                var pair=w.SoloTrials.Single();var trial=pair.Stream.Value;
                if(!companions.Add(w.Sequence[i<half?1:0]))throw new Exception("Repeated companion");
                if(trial.Previous!=(i==0?(bool?)null:hits[i-1])||pair.First!=(i<half))
                    throw new Exception("Misaligned word or detector");
                if(i==half&&pair.Pair.Sequence.HasValue)
                    throw new Exception("The new position was already used");
                if(i>0){
                    double a=PairedSight.Loss(trial.Adjusted,hits[i]),c=PairedSight.Loss(trial.Related,hits[i]);
                    if(!trial.Difference.HasValue&&a!=c)throw new Exception("Correction without four cells");
                    if(trial.Difference.HasValue)covered++;
                    sum+=c;
                    if(i>=half){
                        score[0]+=a;score[1]+=c;
                        if(i==half)score[2]=a-c;
                        if(i<half+16)score[3]+=a-c;
                        if(i>=half+half/2)score[4]+=a-c;
                        score[5]+=PairedSight.Loss(trial.Conditional,hits[i]);
                        score[6]+=PairedSight.Loss(trial.Context,hits[i]);
                    }
                }
                SettleSolo(b,w,hits[i]);
            }
            var panel=pool.Continuity;
            if(panel.Matched!=covered||panel.Windows!=x.Length-1||!NearToe(panel.Related,sum/(x.Length-1))||
               !language.Valid(b.Time)||b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=action||b.Target!=goal)
                throw new Exception("Binding summary, stored language or motor state");
            return score;
        }

        // Permute the two word labels within each outcome and position.
        // Hold the entire detector sequence and the word-by-hit table
        // fixed. Every companion is new, even across the position swap.
        static void BindingReplay(BindMode mode,int runs,int half,int seed){
            double[,] sum=new double[2,7];var wins=new int[2];
            for(int k=0;k<runs;k++){
                var rng=new Random(seed+k);var mix=new Random(seed+7919+k);
                bool last=rng.Next(2)==0;
                var x=new bool[2*half];var hit=new bool[x.Length];
                for(int i=0;i<x.Length;i++){
                    bool label=x[i]=rng.Next(2)==0;
                    bool likely=label==last;
                    if(mode==BindMode.Reversed&&i>=half)likely=!likely;
                    double p=likely ? .8 : .2;
                    if(mode==BindMode.ByWord||(mode==BindMode.Lost&&i>=half))p=label ? .8 : .2;
                    if(mode==BindMode.ByLast)p=last ? .8 : .2;
                    if(mode==BindMode.Independent)p=.5;
                    if(mode==BindMode.Additive)p=.2+(label ? .3 : 0)+(last ? .3 : 0);
                    hit[i]=last=rng.NextDouble()<p;
                }
                for(int pass=0;pass<2;pass++){
                    if(pass==1)for(int start=0;start<x.Length;start+=half)foreach(bool y in new[]{true,false}){
                        var ix=Enumerable.Range(start,half).Where(i=>hit[i]==y).ToArray();
                        int count=ix.Count(i=>x[i]);
                        for(int j=ix.Length-1;j>0;j--){
                            int a=ix[j],b=ix[mix.Next(j+1)];
                            bool temp=x[a];x[a]=x[b];x[b]=temp;
                        }
                        if(count!=ix.Count(i=>x[i]))throw new Exception("Altered word frequencies");
                    }
                    var result=BindingRun(x,hit);
                    for(int j=0;j<7;j++){
                        int n=j==2?1:j==3?16:j==4?half/2:half;
                        sum[pass,j]+=result[j]/(n*runs);
                    }
                    if(result[1]<result[0])wins[pass]++;
                }
            }
            for(int i=0;i<2;i++)
                Console.WriteLine("    Bind {0} {1} · prior {2:F8} revised {3:F8} first {4:F8} early {5:F8} late {6:F8} prev {7:F8} word {8:F8} wins {9}",
                    mode,i,sum[i,0],sum[i,1],sum[i,2],sum[i,3],sum[i,4],sum[i,5],sum[i,6],wins[i]);
            if(!NearToe(sum[0,5],sum[1,5]))throw new Exception("Changed detector sequence");
            if(mode==BindMode.Interaction)
                Check(wins[0]==runs&&sum[0,2]>0&&sum[0,1]<Math.Min(sum[0,5],sum[0,6])&&
                    sum[0,0]-sum[0,1]>sum[1,0]-sum[1,1],
                    "Yeni konumda ilk tahminde ortalama hata azalıyor. 32 dizide de kazanç var, etiketler karışınca ortalama katkı düşüyor");
            else if(mode==BindMode.Reversed)
                Check(sum[0,2]<0&&sum[0,3]<0&&sum[0,4]>0,
                    "Bağ tersine döndüğünde ilk 16 karşılaşmada hatayı artıran geçmiş son 80 karşılaşmada yeni yönü destekliyor");
            else if(mode==BindMode.Lost)
                Check(sum[0,3]<0&&sum[0,1]>sum[0,0]&&Math.Abs(sum[0,4])<Math.Abs(sum[0,3]),
                    "Bağ kaybolduğunda ek hata zamanla azalsa da ikinci yarının tamamında kayıp var");
            else Check(Math.Abs(sum[0,0]-sum[0,1])<.001&&Math.Abs(sum[1,0]-sum[1,1])<.001,
                mode+" · ayrı ipuçlarıyla veya bağımsız sonuçlarla ortalama hata değişimi 0,001 altında");
        }
        static void SightBindingChecks(){
            BindingClock();BindingDelivery();
            foreach(BindMode mode in Enum.GetValues(typeof(BindMode)))BindingReplay(mode,32,160,511309);
        }
    }
}
