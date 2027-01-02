using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum PrefixPattern { Stable, Hidden, Spurious, Independent }
        struct PrefixExample {
            internal int Cue;
            internal bool Long;
            internal double Start,Delta;
        }

        // Durations are used only to decide which past outcomes a fit may
        // learn from. Predictions for a new example are frozen on sample one.
        static void EarlyCourseSeries(PrefixPattern pattern){
            const int train=256,total=384;
            long tests=0,retained=0,matched=0;
            var losses=new double[5];var wins=new int[3];
            for(int run=0;run<32;run++){
                var rng=new Random(175019+run*239);
                var rows=new PrefixExample[total];var shuffled=new bool[total];
                for(int i=0;i<total;i++){
                    int cue=rng.Next(2);
                    bool signal=pattern==PrefixPattern.Stable||pattern==PrefixPattern.Hidden;
                    bool agrees=rng.NextDouble()<(signal?.8:.5);
                    double probability=pattern==PrefixPattern.Hidden?(agrees?.2:.8):
                        pattern==PrefixPattern.Spurious?(agrees?.9:.1):.5;
                    bool longer=rng.NextDouble()<probability;
                    double x=.5+(rng.Next(2)==0?-1:1)*(i<train?.08:.17);
                    double delta=.09*(x-.5)+.04*((cue==1)==agrees?1:-1)+.016*(rng.NextDouble()-.5);
                    rows[i]=new PrefixExample{Cue=cue,Long=longer,Start=x,Delta=delta};
                    shuffled[i]=longer;
                    if(longer)retained++;
                }
                // Same amount of feedback in each phase, with the timing
                // labels permuted independently of cue and direction.
                for(int i=0;i<total;i++){
                    int j=rng.Next(i,i<train?train:total);
                    bool q=shuffled[i];shuffled[i]=shuffled[j];shuffled[j]=q;
                }
                var all=new StressCourse();var selected=new StressCourse();
                var control=new StressCourse();var delayed=new StressCourse();
                var series=new[]{all,selected,control,delayed};
                var errors=new double[5];
                for(int i=0;i<total;i++){
                    int t=48*i;
                    var row=rows[i];
                    int duration=row.Long?35:3;
                    for(int j=0;j<series.Length;j++){
                        var m=series[j];
                        m.Open(row.Cue,t+.25,j==3?.8*Math.Exp(-duration/30.0):.8);
                        m.Sample(t+1,row.Start);
                    }
                    if(i>=train){
                        var first=all.PendingEarly.Value;
                        if(!first.Comparable)throw new Exception("Missing forecast");
                        double residual=first.Start-row.Delta;
                        errors[0]+=residual*residual;
                        for(int j=0;j<series.Length;j++){
                            var frozen=series[j].PendingEarly.Value;
                            if(!frozen.Comparable)throw new Exception("Unequal scoring windows");
                            residual=frozen.Adaptive-row.Delta;
                            errors[j+1]+=residual*residual;
                        }
                        tests++;
                    }
                    if(shuffled[i])matched++;
                    for(int j=0;j<series.Length;j++){
                        var m=series[j];
                        if(j==1&&!row.Long||j==2&&!shuffled[i]){m.Cancel();continue;}
                        m.Sample(t+2,row.Start+row.Delta);m.Sample(t+3,row.Start);
                        if(row.Long){
                            m.Sample(t+4,row.Start-row.Delta);
                            m.Sample(t+5,row.Start);
                        }
                        m.Close(row.Cue,t+duration+.25);
                        if(!NearToe(m.Early.Value.Deviation,row.Delta)||
                            row.Long&&!NearToe(m.Latest.Value.Deviation,0))
                            throw new Exception("Mixed short and long deviations");
                    }
                }
                for(int j=0;j<5;j++)losses[j]+=errors[j];
                for(int j=0;j<3;j++)if(errors[1]<errors[j+2])wins[j]++;
            }
            Console.WriteLine("    Early {0} longer {1} n {2} base {3:F9} all {4:F9} selected {5:F9} shuffled {6:F9} delayed {7:F9} wins {8}",
                pattern,retained,tests,losses[0]/tests,losses[1]/tests,losses[2]/tests,losses[3]/tests,losses[4]/tests,string.Join(",",wins));
            if(matched!=retained||tests!=4096)throw new Exception("Selection control");
            if(pattern==PrefixPattern.Hidden||pattern==PrefixPattern.Spurious)
                Check(wins[0]>=28&&losses[1]<.85*losses[2]&&losses[3]<.9*losses[2],
                    "Kısa ölçümleri dışlamak duyumun katkısını çarpıtıyor · "+pattern);
            else Check(Math.Abs(losses[1]-losses[2])<.08*losses[2]&&Math.Abs(losses[1]-losses[3])<.08*losses[3],
                    "Süre bağımsız olduğunda aynı ölçümlerde seçilim etkisi sınırlı · "+pattern);
        }
    }
}
