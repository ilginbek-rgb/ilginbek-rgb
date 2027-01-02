using System;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        struct ToeTimeResult {
            internal int Quadratic;
            internal double Shift,Paired,Full,Input,Fixed,Activity;
            internal GripRelay.Trial Score;
        }
        // Two separate 30 ms deflections. The second is timed so that
        // rising-minus-falling counts, halves and linear sums all match.
        // Train across feet. Transfer once to different toes within each
        // foot and new separations. The branch moves only after issue.
        static ToeTimeResult ToeTimeTransfer(bool wide,bool slow,bool reverse){
            var g=new ForecastGrip();var b=g.Rig.State;
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            var paths=new[]{FootTransmission.Raw,FootTransmission.FixedRecovery,FootTransmission.ActivityRecovery};
            var traffic=new Window[paths.Length][][];
            for(int p=0;p<paths.Length;p++)traffic[p]=new[]{new Window[500],new Window[500]};
            var answer=new ToeTimeResult();
            for(int n=0;n<=32;n++){
                bool novel=n==32,far=novel?wide:n%4==0||n%4==3;
                int half=far?(novel?70:73):(novel?40:43);
                int centre=far?(novel?104:105):(novel?93:94);
                int first=centre-half,second=centre+half;
                int offset=n*650,sign=(far?1:-1)*(novel&&reverse?-1:1);
                g.Units.Clear();
                for(int t=0;t<=500;t++){
                    double change=(t>first&&t<=first+30||t>second&&t<=second+30) ? .3 : 0;
                    if(t>250)change=sign*(novel ? .1*BranchDepth(Life.Unit((t-350)/200.0),1,slow):
                        .08*Life.Unit((t-250)/50.0));
                    g.Read(offset+t,.5+change,1,novel);
                    if(t==250){
                        var x=g.Memory.Input;
                        if(x.Tick!=250||g.Memory.Latest.HasValue)throw new Exception("Stale pulse window");
                        for(int toe=0;toe<8;toe++){
                            int polarity=(novel?toe%4<2:toe<4)?1:-1;
                            if(x.Balance[toe]!=6*polarity||x.Phase[toe]!=-2*polarity||
                                x.Moment[toe]!=-178*polarity||x.Quadratic[toe]!=x.Quadratic[0]*polarity)
                                throw new Exception("Unmatched input at "+n+" toe "+toe+" "+x.Balance[toe]+" "+x.Phase[toe]+" "+x.Moment[toe]);
                        }
                        if(novel)answer.Quadratic=x.Quadratic[0];
                    }
                    if(novel&&t>0)for(int foot=0;foot<2;foot++)for(int channel=0;channel<3;channel++)
                        for(int p=0;p<paths.Length;p++)
                            traffic[p][foot][t-1].Include(g.Units.FootTick(t,foot,channel,paths[p]));
                    if(novel&&t==500)answer.Shift=change;
                }
                if(g.Memory.Latest.HasValue||g.Memory.QuadraticExamples!=n)
                    throw new Exception("Learning before the next valid observation");
                g.Read(offset+501,.5+sign*(novel ? .1*BranchDepth(.755,1,slow) : .08),1,novel);
                var r=g.Memory.Latest.Value.Relays.Value;
                if(r.QuadraticPrior!=n||r.MomentPrior!=n||!NearToe(r.MomentError,r.MatchedError))
                    throw new Exception("Unequal forecast histories");
                if(novel){
                    double m=-178*Math.Sqrt(3.0/62499);
                    answer.Score=r;
                    answer.Paired=4*(6*r.MatchedLevel+m*r.MatchedTime);
                    answer.Full=4*(6*r.FullLevel+m*r.FullTime+answer.Quadratic*GripRelay.QuadraticScale*r.QuadraticGain);
                    if(!NearToe(r.MatchedError,Math.Abs(answer.Shift-answer.Paired))||
                       !NearToe(r.QuadraticError,Math.Abs(answer.Shift-answer.Full))||
                       !NearToe(r.HoldError,Math.Abs(answer.Shift)))
                        throw new Exception("Wrong toe pressure forecast");
                }
                g.Trace.Observe(b,g.Rig.Pose,null,10+(offset+550)*.001,null);
            }
            if(seed!=b.Seed||action!=b.Action||goal!=b.Target||intent!=b.Mind.Intention)
                throw new Exception("Observer changed a decision");
            // Three mutually exclusive budgets. The raw forecast uses
            // a fixed arrival cost. Only the two recovery comparisons
            // have a release amount and their own downstream relays.
            for(int p=0;p<paths.Length;p++){
                double scaled=paths[p]==FootTransmission.Raw?0:.001;
                var bill=HeatWaterBalance.TransitBill(traffic[p][0],SensoryFlux(),traffic[p][1],8,scaled);
                double input=SkinClosure(bill,8,scaled);
                if(p==0)answer.Input=input;
                else if(p==1)answer.Fixed=input;
                else answer.Activity=input;
            }
            return answer;
        }

        static void ToeTimeBranchChecks(){
            var issued=new double[2];
            foreach(bool reverse in new[]{false,true})foreach(bool slow in new[]{true,false}){
                double pair=0,full=0,energy=0,held=0,recovered=0,activity=0;
                for(int i=0;i<2;i++){
                    var r=ToeTimeTransfer(i==1,slow,reverse);
                    if(slow&&!reverse)issued[i]=r.Full;
                    if(!NearToe(r.Full,issued[i]))throw new Exception("Future branch motion used in prediction");
                    pair+=.5*r.Score.MatchedError;full+=.5*r.Score.QuadraticError;
                    energy+=.5*r.Input;held+=.5*r.Score.HoldError;
                    recovered+=.5*r.Fixed;activity+=.5*r.Activity;
                    Console.WriteLine("    Toe time {0} q {1} predicted {2:F9}/{3:F9} actual {4:F9} input {5:F9}",
                        i,r.Quadratic,r.Paired,r.Full,r.Shift,r.Input);
                }
                Console.WriteLine("    Toe time slow {0} reversed {1} held {2:F9} pair {3:F9} full {4:F9} input {5:F9}",
                    slow,reverse,held,pair,full,energy);
                Console.WriteLine("    Toe time fixed {0:F9} activity {1:F9}",recovered,activity);
                if(!NearToe(held,slow ? .04765625 : .079296875)||!NearToe(pair,held)||
                    !(energy>recovered&&recovered>0&&energy>activity&&activity>0)||
                    (reverse?full<=pair:full>=pair))throw new Exception("Transfer or reversal missing");
            }
            Check(issued[0]<-.09&&issued[1]>.05,
                "32 tutuş sonrası yeni parmaklarda ve aralıklarda öngörü sınandı. İlişki tersine döndüğünde eski bağın maliyeti artıyor");
        }
    }
}
