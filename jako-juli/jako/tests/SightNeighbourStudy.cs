using System;

namespace Tunek
{
    public static partial class Checks
    {
        // A middle pause has the opposite effect to BOTH extremes. A
        // linear function of log time cannot represent this contrast.
        static void NearbyReplay(GapPattern pattern,int runs,int half,int seed){
            double old=0,timing=0,local=0,blend=0;
            int contrasts=0,nearby=0,wins=0;
            for(int j=0;j<runs;j++){
                var rng=new Random(seed+j);
                var word=new bool[half*2];var outcome=new bool[half*2];var gaps=new int[half*2];
                bool prior=rng.Next(2)==0;
                for(int i=0;i<word.Length;i++){
                    int band=rng.Next(4);
                    bool middle=band==1||band==2;
                    gaps[i]=(12+rng.Next(-1,2))*(middle?2:band==0?1:4);
                    bool x=rng.Next(2)==0;
                    if(pattern==GapPattern.Coupled||i<half&&(pattern==GapPattern.ThenTime||pattern==GapPattern.ThenWord))
                        x=middle;
                    word[i]=x;
                    double byGap=middle==prior ? .8 : .2,byLabel=x==prior ? .8 : .2;
                    double p=pattern==GapPattern.Noise ? .5 : pattern==GapPattern.Both ? .5*(byGap+byLabel) :
                        pattern==GapPattern.Time||pattern==GapPattern.ThenTime?byGap:byLabel;
                    outcome[i]=prior=rng.NextDouble()<p;
                }
                var s=IntervalSequence(word,null,outcome,gaps);
                old+=s.Blend;timing+=s.NearTime;local+=s.Near;blend+=s.Adaptive;
                contrasts+=s.Full;nearby+=s.Matches;
                if(s.Adaptive<s.Blend)wins++;
            }
            double n=runs*half;
            Console.WriteLine("    Nearby {0} n {1} old {2:F7} time {3:F7} local {4:F7} blend {5:F7} contrasts {6}/{7} wins {8}",
                pattern,n,old/n,timing/n,local/n,blend/n,contrasts,nearby,wins);
            if(pattern==GapPattern.Coupled)
                Check(contrasts==n&&nearby==0&&local==timing,
                    "Üç ayrı süre kümesinde sözcüğü yalnız zaman belirliyorsa yakın süreler ek sözcük kanıtı sağlamıyor");
            if(pattern==GapPattern.ThenTime||pattern==GapPattern.Time)
                Check(wins==runs&&blend<old-.06*n&&Math.Abs(local-timing)<.001*n,
                    pattern+" · Orta uzunluktaki aralığın etkisi iki uçtan farklıysa yakın süreler tahmin hatasını azaltıyor");
            if(pattern==GapPattern.ThenWord||pattern==GapPattern.Word)
                Check(wins==0&&old<blend&&blend<local&&local<timing-.02*n&&nearby>.8*n,
                    pattern+" · Sözcük geçerliyse aralıklara bölmenin maliyeti var, eski tahmin korunuyor");
            if(pattern==GapPattern.Both)
                Check(wins>runs/2&&blend<old-.005*n&&local<timing-.003*n,
                    "Sözcük ile bekleme süresinin birlikte etkili olduğu karşılaştırmada iki katkı da ölçülebiliyor");
            if(pattern==GapPattern.Noise)
                Check(Math.Abs(blend-old)<.001*n&&Math.Abs(local-timing)<.001*n,
                    "Bağımsız sonuçlarda yakın süreleri kullanmanın ortalama katkısı küçük");
        }
        static void NearbyStudy(){
            foreach(GapPattern p in Enum.GetValues(typeof(GapPattern)))NearbyReplay(p,32,160,658491);
        }
    }
}
