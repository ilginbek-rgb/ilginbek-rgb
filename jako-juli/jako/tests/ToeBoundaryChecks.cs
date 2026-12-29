using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // The masks are prescribed relay spikes. Vary sample phase alone.
        static int[][] ToeBoundaryRows(){
            var rows=new List<int[]>();
            foreach(int period in new[]{1,10,25,50,100,125})
            foreach(int lag in new[]{1,25,50,100,125,126,150,200,250}){
                int grouped=0,ahead=0,outside=0;
                for(int phase=0;phase<period;phase++){
                    int first=251+phase;
                    var m=new ToeSequence();
                    for(int t=1;t<=first+250;t++)
                        m.Tick(t==first?1:t==first+lag?2:0,t%period==0);
                    if(m.Completed!=1||m.Scored!=0)throw new Exception("Observation count");
                    if(m.LastLead==3&&m.LastFollowers==0)grouped++;
                    else if(m.LastLead==1&&m.LastFollowers==2)ahead++;
                    else if(m.LastLead==1&&m.LastFollowers==0)outside++;
                    else throw new Exception("Unknown leading group");
                }
                rows.Add(new[]{period,lag,grouped,ahead,outside});
            }
            return rows.ToArray();
        }
        // End-to-end test. Two different slopes ending at the same sample.
        static int[] ToeBoundaryRamps(int repeat,double start){
            var a=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            a.Observe(start,load);
            a.Observe(start+.125,load);
            a.Observe(start+.250,load);
            SetDigitLoad(load,0,0,.72);
            SetDigitLoad(load,0,1,.50);
            for(int i=0;i<repeat;i++)a.Observe(start+.350,load);
            int t1=a.DigitAt(start+.350,0,0,1).Value.FirstMs.Value+100;
            int t2=a.DigitAt(start+.350,0,1,1).Value.FirstMs.Value+100;
            SetDigitLoad(load,0,2,.72);
            a.Observe(start+.474,load);
            var sequence=a.Sequence(0);
            if(sequence.Completed!=0)throw new Exception("Scored before the sample plus 125 ms");
            a.Observe(start+.475,load);
            if(sequence.Completed!=1||a.Sequence(1).Completed!=0)throw new Exception("Wrong foot");
            return new[]{t1,t2,sequence.LastLead,sequence.LastFollowers};
        }
        static void ToeBoundaryChecks(){
            var rows=ToeBoundaryRows();
            int joined=0,ahead=0,outside=0;
            bool counts=true;
            foreach(var r in rows){
                int expectedJoined=Math.Max(0,r[0]-r[1]);
                int expectedLate=Math.Min(r[0],Math.Max(0,r[1]-125));
                counts&=r[2]==expectedJoined&&r[3]==r[0]-expectedJoined-expectedLate&&r[4]==expectedLate;
                joined+=r[2];ahead+=r[3];outside+=r[4];
            }
            Check(counts&&rows.Length==54&&joined==655&&ahead==1480&&outside==664,
                "2799 zamanlamada aynı ölçümün atımları gelecek örneğine sızmıyor");
            int[] pair=ToeBoundaryRamps(1,0);
            bool ramps=pair[0]<pair[1]&&pair[1]<=350&&pair[2]==3&&pair[3]==4;
            foreach(double start in new[]{0.0,13.00025,14400.123}){
                int[] next=ToeBoundaryRamps(7,start);
                for(int j=0;j<4;j++)ramps&=pair[j]==next[j];
            }
            Check(ramps,"Farklı ilk atım sürelerine rağmen iki parmak aynı basınç ölçümünde, üçüncüsü sonra");
            var q=new ToeSequence();
            QuietTicks(q,250);
            q.Tick(1,false);q.Tick(2,false);q.Interrupt();
            q.Tick(4);QuietTicks(q,250);
            Check(q.Completed==0&&q.LastLead==0,"Ölçüm kaybı açık kalan ilk grubu iptal ediyor");
            q.Tick(1,false);q.Tick(2,false);q.Tick(4,false);q.Tick(8,true);QuietTicks(q,250);
            Check(q.Completed==0,"Tek ölçümde dört farklı zamanda başlayan parmaklar birbirini tahmin etmiyor");
            q.Tick(1,false);q.Tick(2,true);q.Tick(4);QuietTicks(q,124);
            q.Interrupt();
            QuietTicks(q,250);q.Tick(3);QuietTicks(q,124);q.Tick(4);
            Check(q.Scored==1&&q.LastLead==3&&q.LastFollowers==4&&NearToe(q.Last.Value.ByLead,1.0/9),
                "Aynı örnekte iki atım ile eşzamanlı iki atım aynı grupta değerlendiriliyor");
            // With a fractional timestamp the next grid tick is already
            // beyond the sample. Exactly 125 grid ticks are still required.
            var a=new PlantarAfferents();
            var loads=new double[PlantarAfferents.Pads];
            a.Observe(0,loads);a.Observe(.125,loads);a.Observe(.25,loads);
            SetDigitLoad(loads,0,0,.72);
            a.Observe(.30075,loads);a.Observe(.4249,loads);
            bool pending=a.Sequence(0).Completed==0;
            a.Observe(.425,loads);
            Check(pending&&a.Sequence(0).Completed==1&&a.Sequence(0).LastLead==1,
                "Kesirli saatlerde ölçümün ardından gelen 125 tam ızgara adımı kullanılıyor");
        }
    }
}
