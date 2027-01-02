using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Move pressure between two pads of one toe, keeping its total
        // fixed. Opposite pulses then vanish from all signed moments.
        // Train across feet and transfer to new toes within each foot.
        static void OpposingPads(ForecastGrip g,int at,bool within,bool other,int repeats){
            for(int t=0;t<=250;t++){
                for(int d=0;d<8;d++){
                    bool moved=(within?d%4<2:d<4)^other;
                    double swing=moved&&t>40&&t<=100?.34:0;
                    g.Pads[3*d]=.5+swing;g.Pads[3*d+1]=.5-swing;g.Pads[3*d+2]=.5;
                }
                double now=10+(at+t)*.001;
                for(int i=0;i<repeats;i++){
                    g.Units.Observe(now,g.Pads,g.Memory.Input);
                    g.Trace.Observe(g.Rig.State,g.Rig.Pose,g.Pads,now,null,g.Units);
                    // A second read at the same instant clears the delivery
                    // marker without producing another boundary observation.
                    if(t==250&&g.Memory.Input.Tick!=(i==0?250:0))
                        throw new Exception("Repeated or missing delivery");
                }
            }
            var x=g.Memory.Input;
            for(int d=0;d<8;d++){
                bool moved=(within?d%4<2:d<4)^other;
                if(x.Opposed[d]!=(moved?2:0)||x.Balance[d]!=0||x.Phase[d]!=0||
                    x.Moment[d]!=0||x.Quadratic[d]!=0)throw new Exception("Unmatched bidirectional input");
            }
        }

        static double OpposingTransfer(bool slow,bool reverse,int repeats){
            var g=new ForecastGrip();var b=g.Rig.State;
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            double first=0,forecast=0;
            int blended=-1,slowOnly=-1;
            for(int n=0;n<65;n++){
                bool novel=n>=32,other=(n%4==1||n%4==2);
                int at=n*650;
                g.Units.Clear();
                OpposingPads(g,at,novel,other,repeats);
                // The input ends at 250 ms. Only the subsequent pressure
                // depends on the new speed or the sign of the association.
                int sign=(other?-1:1)*(novel&&reverse?-1:1);
                for(int t=251;t<=500;t++){
                    double change=novel?.1*BranchDepth(Life.Unit((t-350)/200.0),1,slow):
                        .08*Life.Unit((t-250)/50.0);
                    g.Read(at+t,.5+sign*change,repeats,novel);
                }
                if(g.Memory.Latest.HasValue||g.Memory.OpposedExamples!=n)
                    throw new Exception("Premature toe learning");
                double shift=novel?.1*BranchDepth(.75,1,slow):.08;
                g.Read(at+501,.5+sign*shift,repeats,novel);
                var r=g.Memory.Latest.Value.Relays.Value;var p=r.Opposition;
                if(r.HasCount||r.HasMoment||r.HasPhase||r.HasQuadratic||!p.Distinct||p.Prior!=n||
                    g.Memory.OpposedExamples!=n+1||!NearToe(r.QuadraticError,shift))
                    throw new Exception("Hidden toe cue");
                if(novel){
                    int j=n-32;
                    if(j==0){
                        first=p.Error;
                        forecast=4*(p.SlowShare*p.SlowGain+p.RecentShare*p.RecentGain);
                        if(!NearToe(p.Error,Math.Abs((reverse?-shift:shift)-forecast)))
                            throw new Exception("Moving section changed the earlier forecast");
                        string line=CareReading.GripForecastLine(g.Memory.Latest.Value);
                        if(!line.Contains("Aynı parmakta")||line.Contains("ayırt etmiyor"))
                            throw new Exception("Missing opposed toe readout");
                    }
                    if(blended<0&&p.Error<shift)blended=j;
                    if(slowOnly<0&&p.SlowError<shift)slowOnly=j;
                    if(j==0||j==1||j==4||j==8||j==16||j==32)
                        Console.WriteLine("    Opposing slow {0} reversed {1} update {2} signed {3:F8} long {4:F8} recent {5:F8} blend {6:F8} share {7:F6}",
                            slow,reverse,j,shift,p.SlowError,p.RecentError,p.Error,p.RecentShare);
                }
                g.Trace.Observe(b,g.Rig.Pose,null,10+(at+550)*.001,null);
            }
            Console.WriteLine("    Opposing slow {0} reversed {1} forecast {2:F9} crossed {3}/{4}",
                slow,reverse,forecast,blended,slowOnly);
            if(intent!=b.Mind.Intention||action!=b.Action||goal!=b.Target||seed!=b.Seed)
                throw new Exception("Toe readout changed the bird");
            Check((reverse?first>(slow?.04765625:.079296875)&&blended>0&&blended<slowOnly:blended==0)&&
                g.Memory.OpposedExamples==65&&g.Memory.QuadraticExamples==0,
                "Ters bağ "+reverse+" · Yavaş giriş "+slow+" · Önceki kavramada iki yönlü atımların bilgisi yeni parmaklarda ölçüldü");
            return forecast;
        }

        static void GripOppositionStudy(){
            double predicted=OpposingTransfer(false,false,1);
            foreach(bool slow in new[]{true,false})foreach(bool reverse in new[]{false,true}){
                if(!slow&&!reverse)continue;
                double next=OpposingTransfer(slow,reverse,slow&&reverse?3:1);
                if(!NearToe(next,predicted))throw new Exception("Post-forecast motion leaked");
            }
            Check(predicted>0,"İlk yeni tahmin, ondan sonra değişen giriş hızını ve bağlantı yönünü önceden görmüyor");
        }
    }
}
