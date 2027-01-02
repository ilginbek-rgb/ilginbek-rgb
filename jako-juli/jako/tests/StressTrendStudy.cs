using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        const double TrendUnit=.0001;
        enum TrendPattern { Common,Opposite,Reverse,Lost,Unrelated }

        // Every trajectory has zero deviation in both older windows.
        // Given d and y, the final two levels make the last change y.
        // Only x and x+d have arrived when the new forecast is frozen.
        static void TrendEpisode(StressCourse m,int cue,int t,double x,double d,double y,double strength){
            m.Open(cue,t+.25,strength);
            m.Sample(t+1,x);m.Sample(t+2,x+d);
            var prior=m.PendingTrend;
            m.Sample(t+3,x+2*d);m.Sample(t+4,x+6*d-3*y);m.Sample(t+5,x+6*d-2*y);
            if(!prior.Equals(m.PendingTrend))throw new Exception("Late change leaked into prediction");
            m.Close(cue,t+5.25);
            var result=m.Trend.Value;
            if(!NearToe(m.Early.Value.Deviation,0)||!NearToe(m.Latest.Value.Deviation,0)||
               !NearToe(result.FirstChange,d)||!NearToe(result.LastChange,y)||!prior.Equals(result.Before))
                throw new Exception("Unmatched stress trajectories");
        }
        static void TrendSeries(TrendPattern pattern,int runs,int seed){
            const int train=256,test=128;
            double level=0,common=0,local=0,blend=0,shuffled=0,early=0,late=0,share=0;
            int better=0,beatsCommon=0;
            for(int run=0;run<runs;run++){
                var rng=new Random(seed+run);var shuffle=new Random(seed+5179+run);
                var group=new int[train+test];var change=new double[group.Length];var result=new double[group.Length];
                for(int i=0;i<group.Length;i++){
                    int g=group[i]=rng.Next(4);
                    double sign=g<2?1:-1;
                    double start=(g%2==0?1:-1)*(i<train?.08:.18);
                    double d=change[i]=rng.Next(2)==0?TrendUnit:-TrendUnit;
                    double k=pattern==TrendPattern.Common?1:sign;
                    if(pattern==TrendPattern.Unrelated||pattern==TrendPattern.Lost&&i>=train)k=0;
                    if(pattern==TrendPattern.Reverse&&i>=train)k=-k;
                    result[i]=k*d+TrendUnit*(.2*sign+.8*start+.4*(rng.NextDouble()-.5));
                }
                // Permute the early change only within the same phase,
                // cue and starting level. Keep all later targets fixed.
                var perm=(double[])change.Clone();
                for(int g=0;g<4;g++)foreach(int begin in new[]{0,train}){
                    var ix=Enumerable.Range(begin,begin==0?train:test).Where(i=>group[i]==g).ToArray();
                    for(int i=ix.Length-1;i>0;i--){
                        int a=ix[i],b=ix[shuffle.Next(i+1)];
                        double temp=perm[a];perm[a]=perm[b];perm[b]=temp;
                    }
                }
                var observed=new StressCourse();var control=new StressCourse();
                double gain=0,overCommon=0;
                for(int i=0;i<group.Length;i++){
                    int cue=group[i]<2?0:1;
                    double x=.5+(group[i]%2==0?1:-1)*(i<train?.08:.18);
                    TrendEpisode(observed,cue,8*i,x,change[i],result[i],.8);
                    TrendEpisode(control,cue,8*i,x,perm[i],result[i],.8);
                    if(i<train)continue;
                    var p=observed.Trend.Value.Before.Value;
                    var q=control.Trend.Value.Before.Value;
                    if(!p.Comparable||!q.Comparable||!NearToe(p.Level,q.Level))
                        throw new Exception("Unequal scoring sets");
                    double a=Math.Pow((p.Level-result[i])/TrendUnit,2);
                    double b=Math.Pow((p.Common-result[i])/TrendUnit,2);
                    double c=Math.Pow((p.Local-result[i])/TrendUnit,2);
                    double e=Math.Pow((p.Combined-result[i])/TrendUnit,2);
                    level+=a;common+=b;local+=c;blend+=e;share+=p.LocalWeight;
                    shuffled+=Math.Pow((q.Combined-result[i])/TrendUnit,2);
                    gain+=a-e;overCommon+=b-e;
                    if(i<train+16)early+=e-a;
                    if(i>=train+test/2)late+=e-a;
                }
                if(gain>0)better++;if(overCommon>0)beatsCommon++;
            }
            double n=runs*test;
            Console.WriteLine("    Stress trend {0} n {1} level {2:F7} common {3:F7} local {4:F7} blend {5:F7} perm {6:F7} wins {7}/{8} early {9:F7} late {10:F7} share {11:F7}",
                pattern,n,level/n,common/n,local/n,blend/n,shuffled/n,better,beatsCommon,early/(16*runs),late/(n/2),share/n);
            if(pattern==TrendPattern.Common||pattern==TrendPattern.Opposite)
                Check(blend<.1*level&&blend<.1*shuffled&&better>runs*.9&&
                    (pattern==TrendPattern.Common?common<.1*level:beatsCommon>runs*.9&&share>.8*n),
                    pattern+" · İlk ve son farkın ilişkisi yeni başlangıç düzeylerine taşınıyor, ilk fark karıştırılınca kazanç kayboluyor");
            if(pattern==TrendPattern.Reverse)
                Check(early>0&&late<0&&blend<level,
                    "Duyuma bağlı değişim tersine dönünce önceki tahmin ilk karşılaşmalarda hatayı artırıyor, yeni örneklerle düzeliyor");
            if(pattern==TrendPattern.Lost)
                Check(early>0&&Math.Abs(late)/(test/2)<.1*early/16&&level<blend&&blend<local,
                    "Bağ kaybolduğunda geçmişin ek maliyeti azalıyor, ilk düzeyle tahmin yine daha iyi");
            if(pattern==TrendPattern.Unrelated)
                Check(Math.Abs(blend-level)<.06*level&&Math.Abs(blend-shuffled)<.06*shuffled,
                    "Bağımsız örneklerde ilk değişim düzenli kazanç sağlamıyor");
        }
    }
}
