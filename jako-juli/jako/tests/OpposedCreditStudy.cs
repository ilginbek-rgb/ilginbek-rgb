using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum OffsetRelation { Stable, Reversed, Unrelated }

        // Every episode starts and ends at squared load three. Vary
        // how much cancels, rotate the falling drives and revisit a
        // given cue every five observations. Never supply the mapping
        // to the observer. Issue the prediction before deriving the end.
        static bool OpposedCreditSeries(double credit,OffsetRelation relation){
            const int runs=32,warm=1000,tail=500,window=100;
            var pooledWindows=new double[tail/window];
            var cueWindows=new double[tail/window];
            double pooled=0,local=0;
            int scored=0,wins=0,firstReady=0;
            for(int run=0;run<runs;run++){
                var fit=new OpposedLoad();var rng=new Random(901221+run*109);
                var x=new double[6];var y=new double[6];
                double difference=0;
                bool ready=false;
                for(int n=0;n<warm+tail;n++){
                    int cue=(run+n)%5;
                    double high=.52+.42*rng.NextDouble();
                    int start=rng.Next(6);
                    for(int i=0;i<6;i++)x[(start+i)%6]=Math.Sqrt(i<3?high:1-high);
                    fit.Open(cue,x);
                    var before=fit.Pending;
                    int random=rng.Next(5);
                    int level=relation==OffsetRelation.Unrelated?random:
                        relation==OffsetRelation.Reversed&&n>=warm?4-cue:cue;
                    double part=.15+.10*level+.12*(rng.NextDouble()-.5);
                    for(int i=0;i<6;i++)y[(start+i)%6]=Math.Sqrt(i<3?high*(1-part):1-high*(1-part));
                    var change=OpposedLoad.Measure(x,y).Value;
                    if(!NearToe(change.Down,change.Up)||!NearToe(change.Offset,3*high*part))
                        throw new Exception("Unbalanced observation");
                    if(before.HasValue&&before.Value.Comparable){
                        if(!ready){firstReady+=n+1;ready=true;}
                        if(n>=warm){
                            var f=before.Value;
                            double a=Math.Pow(change.Offset-f.Baseline,2),b=Math.Pow(change.Offset-f.Adaptive,2);
                            pooled+=a;local+=b;scored++;difference+=b-a;
                            int bin=(n-warm)/window;
                            pooledWindows[bin]+=a;cueWindows[bin]+=b;
                        }
                    }
                    fit.Observe(cue,3*n+2,0,credit,change);
                }
                if(difference<0)wins++;
            }
            if(scored!=runs*tail){
                Console.WriteLine("    Opposed credit {0} {1} scored {2} of {3}",credit,relation,scored,runs*tail);
                return false;
            }
            Console.WriteLine("    Opposed credit {0} {1} scored {2} first available {3:F2} pooled {4:F8} with cue {5:F8} wins {6}",
                credit,relation,scored,firstReady/(double)runs,pooled/scored,local/scored,wins);
            if(relation==OffsetRelation.Reversed){
                for(int k=0;k<cueWindows.Length;k++)
                    Console.WriteLine("      After reversal {0}..{1} pooled {2:F8} with cue {3:F8}",
                        k*window+1,(k+1)*window,pooledWindows[k]/(runs*window),cueWindows[k]/(runs*window));
            }
            double first=cueWindows[0]/(runs*window),last=cueWindows[cueWindows.Length-1]/(runs*window);
            return relation==OffsetRelation.Stable?wins==runs&&local<.15*pooled:
                relation==OffsetRelation.Reversed?last<first&&last<pooled/scored:
                Math.Abs(local-pooled)<.1*pooled;
        }
        static void OpposedCreditStudy(){
            foreach(double credit in new[]{.1,.2,1.0})
                foreach(OffsetRelation test in Enum.GetValues(typeof(OffsetRelation)))
                    Check(OpposedCreditSeries(credit,test),
                        "Karşıt değişim tahmini, beş dönüşümlü ipucu ve 32 geçmiş. Ağırlık "+credit+", koşul "+test);
        }
    }
}
