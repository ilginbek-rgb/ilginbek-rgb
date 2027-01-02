using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum StrengthPattern { Linked, Shifted, Strength, Source, ByLevel, BySource, Both, Noise, Close, Alternating, Fading }
        static void StrengthSeries(StrengthPattern pattern){
            const int train=240,test=120,runs=32;
            int n=0,local=0,broad=0,matched=0,mixed=0,wins=0,absent=0,fastMatches=0;
            double prior=0,detail=0,combined=0,fast=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var shorter=new StressCourse(.97);
                var rng=new Random(491320+run);
                double gain=0;
                for(int i=0;i<train+test;i++){
                    bool four=pattern==StrengthPattern.Alternating,decay=pattern==StrengthPattern.Fading;
                    int count=four?4:3,k=i%count;
                    bool mid=four?k%2==1:k==1,coin=rng.Next(2)==0,after=i>=train;
                    // For Fading, evaluate both paths' decay law at a
                    // random age after a unit alert.
                    double peak=four||pattern==StrengthPattern.Close ? .821+.001*k : .810+.012*k;
                    if(after&&pattern==StrengthPattern.Shifted)peak+=.007;
                    if(decay){
                        peak=Math.Exp(-.45*rng.NextDouble()/1.15);
                        mid=peak>.78&&peak<.88;
                    }
                    bool coupled=four||pattern==StrengthPattern.Linked||pattern==StrengthPattern.Shifted||
                        pattern==StrengthPattern.Close||!after&&(pattern==StrengthPattern.Strength||pattern==StrengthPattern.Source);
                    bool word=coupled?mid:coin;
                    double strength=mid ? .8 : .2,source=word ? .8 : .2;
                    double chance=pattern==StrengthPattern.Noise ? .5 : pattern==StrengthPattern.Both ?
                        .5*(strength+source) : pattern==StrengthPattern.Source||pattern==StrengthPattern.BySource ? source : strength;
                    double x=.31+.23*((i/count)%2)+(after ? .03 : 0);
                    bool later=rng.NextDouble()<chance;
                    SignalSequence(m,8*i,x,peak,word,later,.8);
                    SignalSequence(shorter,8*i,x,peak,word,later,.8);
                    if(!after)continue;
                    var row=m.Trend.Value;
                    if(!row.Peak.HasValue||!row.Peak.Value.Blend.HasValue||!row.Peak.Value.Blend.Value.Comparable){
                        absent++;continue;
                    }
                    var q=row.Peak.Value;
                    double old=q.Blend.Value.Adaptive,current=old,next=old;
                    var alt=shorter.Trend.Value.Peak.Value;
                    double quick=alt.Blend.Value.Adaptive;
                    if(quick!=old)throw new Exception("Detail clock changed the previous forecast");
                    var check=alt.Detail.GetValueOrDefault().Blend;
                    if(check.HasValue&&check.Value.Comparable){fastMatches++;quick=check.Value.Adaptive;}
                    if(q.Source.HasValue)broad++;
                    if(q.Detail.HasValue){
                        var d=q.Detail.Value;
                        local++;current=d.Local;
                        if(d.Source.HasValue)mixed++;
                        if(i==train+test-1){
                            string report=CareReading.CourseReport(m,8*i+5.25);
                            if(four&&!report.Contains("en yakın düzeylerde")||
                                pattern==StrengthPattern.BySource&&!report.Contains("etkin gözlem sayısı"))
                                throw new Exception("Displayed comparison does not match local support");
                        }
                        if(d.Blend.HasValue&&d.Blend.Value.Comparable){
                            matched++;next=d.Blend.Value.Adaptive;
                            if(d.Blend.Value.Start!=old)throw new Exception("Unpaired strength baseline");
                        }
                    }
                    double y=row.LastChange;
                    double a=Math.Pow((old-y)/TrendUnit,2),b=Math.Pow((next-y)/TrendUnit,2);
                    fast+=Math.Pow((quick-y)/TrendUnit,2);
                    prior+=a;detail+=Math.Pow((current-y)/TrendUnit,2);combined+=b;gain+=a-b;n++;
                }
                if(gain>1e-10)wins++;
            }
            Console.WriteLine("    Strength {0} n {1} broad {2} supported {3} fine {4} matched {5} earlier {6:F7} detail {7:F7} mix {8:F7} wins {9} not paired {10} short {11}/{12:F7}",
                pattern,n,broad,local,mixed,matched,prior/n,detail/n,combined/n,wins,absent,fastMatches,fast/n);
            if(n+absent!=test*runs||mixed>local||matched>local||n==0||!(combined>=0))
                throw new Exception("Invalid strength coverage");
            if(pattern==StrengthPattern.Linked||pattern==StrengthPattern.Close||pattern==StrengthPattern.Shifted)
                Check(broad==n&&mixed==0&&matched>.8*n&&combined<prior,
                    pattern+" · Ses kaynağı yalnız düzeyden kestirilebiliyorsa dar karşılaştırma bağımsız kaynak katkısı üretmiyor");
            else if(pattern==StrengthPattern.Strength||pattern==StrengthPattern.ByLevel||pattern==StrengthPattern.Both)
                Check(mixed>.5*n&&combined<fast&&combined<prior&&wins>25,
                    pattern+" · Düzey bilgi taşıyorsa dar aralıklarda daha uzun geçmiş yeni tahmin hatasını azaltıyor");
            else if(pattern==StrengthPattern.Source)
                Check(mixed>.5*n&&mixed<n&&combined<detail&&prior<combined,
                    "Önceki birliktelik çözülünce yalnız kaynak geçerliyse ek düzey bilgisinin maliyeti ölçülüyor");
            else if(pattern==StrengthPattern.Fading)
                Check(matched>n/2&&fastMatches<n/10&&mixed<matched/10&&combined<prior,
                    "Farklı sürelerde sönen uyarılmada düzeyi öğrenebilmek ses kaynaklarını ayırmaya yetmiyor");
            else if(pattern==StrengthPattern.Alternating)
                Check(broad==n&&matched==n&&mixed==0&&combined<prior,
                    "Dört yakın düzey sırayla değiştiğinde kaynakları ayırmadan da tahmin iyileşebiliyor");
            else if(pattern==StrengthPattern.Noise)
                Check(Math.Abs(combined-prior)<.05*prior,"Bağımsız sonuçlarda ortalama hatadaki fark küçük kalıyor");
            else Check(mixed>.9*n&&combined<prior&&wins>24,
                "Kaynak baştan beri bilgi taşıdığında farklı düzeylerde biriken geçmiş tahmin hatasını azaltabiliyor");
        }
        static void StrengthStudy(){
            foreach(StrengthPattern p in Enum.GetValues(typeof(StrengthPattern)))StrengthSeries(p);
        }
    }
}
