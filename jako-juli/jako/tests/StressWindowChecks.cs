using System;
using System.IO;

namespace Tunek
{
    public static partial class Checks
    {
        static void StressWindowChecks(string dir){
            StressHabituationStudy();
            var b=Fresh();b.Time=1000;b.Action=Act.Bakiniyor;b.Stress=.4;
            double initial=b.Stress;var cue=new Motif();
            for(int i=0;i<60;i++){
                if(i==10||i==30)b.Attention.Hear(b,cue);
                double sound=b.Attention.Alert(b.Time),before=b.Stress;
                double expected=Life.Unit(before+(.17+.16*(1-b.Trust)+.20*b.Vitals.Illness-before)*.00008+
                    .003*Math.Max(0,sound-.65)*(1-before));
                Life.Advance(b,1);
                if(expected!=b.Stress)throw new Exception("Stres denkleminin sonucu değişti");
                if(i==40)Life.Care(b,"deney");
            }
            var sum=b.RecentStress.Read(b.Time);
            Check(sum.Seconds==60&&sum.Sound>0&&sum.Word==0&&sum.Both==0&&sum.Baseline<0&&Near(sum.Care,-.016)&&
                Near(sum.Total,b.Stress-initial),"Canlı stresin bir dakikalık değişimi beden, ses ve bakım katkılarıyla birebir uzlaşıyor");
            var seed=b.Seed;var intention=b.Mind.Intention;
            for(int i=0;i<100;i++)b.RecentStress.Describe(b.ObservationTime);
            Check(b.Seed==seed&&b.Mind.Intention==intention&&b.RecentStress.Read(b.Time).Total==sum.Total,
                "Stres geçmişini okumak seçimi ve ölçümü değiştirmiyor");
            var window=new StressWindow();window.Step(10,-.01,.03,.5,.9);window.Step(10,-.02,.04,.5,.9);
            window.Step(11,-.01,.02,.9,.9);window.Care(11,-.003);
            var different=window.Read(11);
            Check(different.Seconds==2&&Near(different.Word,.03)&&Near(different.Both,.02)&&Near(different.Total,.027)&&
                window.Read(70).Seconds==1&&window.Read(71).Seconds==0,
                "Sözcük ve ortak işitsel etki bir kez ölçülüyor, eski saniye pencereden çıkıyor");
            window.Clear();
            window.Step(20,.00004,.00004,.8,.2);window.Step(21,0,.00004,.3,.9);
            Check(window.Describe(21).Contains("net +0,01 puan"),"Ayrı ayrı yuvarlanan küçük etkilerin toplamı panelde korunuyor");
            var st=new Store(dir);st.Save(b);var restored=Store.Read(st.FileName);
            Check(restored.RecentStress.Read(b.Time).Seconds==0&&!File.ReadAllText(st.FileName).Contains("RecentStress"),
                "Stres penceresi eski oturumdan duyusal olay türetmiyor");
            Life.AdvanceAway(b,61);
            Check(b.RecentStress.Read(b.Time).Seconds==0,"Kapalı oturum süresi gözlenmiş stres olarak gösterilmiyor");
        }
        static void StressHabituationStudy(){
            var random=new Random(41231);var corpus=new byte[60][];
            for(int i=0;i<corpus.Length;i++){
                corpus[i]=new byte[24*Acoustics.Stride];random.NextBytes(corpus[i]);
            }
            var end=new double[3];
            for(int group=0;group<end.Length;group++){
                var b=Fresh();b.Time=1000;b.Stress=.3949;b.Trust=.313;b.LastBond=b.Time;
                for(int second=0;second<600;second++){
                    if(group>0&&second%10==0)Acoustics.Hear(b,corpus[group==1?0:second/10],"study");
                    Life.Advance(b,1);
                }
                end[group]=b.Stress;
            }
            Console.WriteLine("    On dakika · sessiz {0:F2}, tekrar {1:F2}, değişen örüntüler {2:F2}",100*end[0],100*end[1],100*end[2]);
            Check(end[1]>=end[0]&&end[1]-end[0]<.005&&end[2]>end[1]+.015,
                "Aynı sıklıkta sunulan tanıdık ve değişen sesler on dakikalık stres eğrisinde ayrılıyor");
        }
    }
}
