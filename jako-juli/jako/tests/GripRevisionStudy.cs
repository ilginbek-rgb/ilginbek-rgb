using System;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class RevisionStats {
            internal double Initial,Held,Tissue,Contrast,Revised;
            internal int Count,Wins,Losses;
            internal void Note(GripRevision.Trial r){
                Initial+=r.OriginalError;Held+=r.PressureError;Tissue+=r.StrainError;
                Contrast+=r.ContrastError;Revised+=r.Error;Count++;
                if(r.Error<r.OriginalError-1e-10)Wins++;
                if(r.Error>r.OriginalError+1e-10)Losses++;
            }
            internal void Report(string label){
                double k=100.0/Count;
                Console.WriteLine("    Revision {0} n {1} won {2} lost {3} initial {4:F6} pressure {5:F6} "+
                    "strain {6:F6} contrast {7:F6} rate {8:F6}",label,Count,Wins,Losses,
                    k*Initial,k*Held,k*Tissue,k*Contrast,k*Revised);
            }
        }

        // All deliveries through 3200 and the measured target at 3250
        // are identical. In one replay only, omit the 3225 observation.
        // Leave the predicted outcome, without that reading, on record.
        static GripRevision.Trial RevisionPath(int lead,int duration,int period,double amplitude,
            bool slow,bool reverse,bool omit){
            var g=new ForecastGrip();
            double finalShare=0;
            for(int t=0;t<=3250;t+=25){
                if(t==3225&&omit)continue;
                double shift=t<=3000?.10*Math.Sin(2*Math.PI*(t-3000)/period):
                    (reverse?-1:1)*amplitude*BranchDepth(Life.Unit(.5+(t-3250+lead)/(double)duration),1,slow);
                finalShare=.5+shift;
                g.Read(t,finalShare);
            }
            if(g.Memory.Latest.Value.Tick!=3000)throw new Exception("Premature outcome");
            g.Read(3251,finalShare);
            var score=g.Memory.Latest.Value;
            var r=score.Revision.Value;
            if(r.Prior!=11||!NearToe(r.Elapsed,omit?.05:.025)||!NearToe(r.Elapsed,r.Lead)||
                !NearToe(r.Error,Math.Abs(r.FirstFoot-finalShare))||
                !NearToe(r.OriginalError,score.History.Value.Profile.Error))
                throw new Exception("Late change in a load forecast");
            return r;
        }

        static void RevisionStudy(){
            int closer=0,further=0;
            foreach(int lead in new[]{18,34,58,77}){
                var early=new RevisionStats();var late=new RevisionStats();
                int prior=closer,loss=further;
                foreach(int period in new[]{825,1175})foreach(int duration in new[]{160,240})
                foreach(double amplitude in new[]{.07,.15})foreach(bool slow in new[]{true,false}){
                    double first=0,second=0;
                    foreach(bool reverse in new[]{false,true}){
                        var e=RevisionPath(lead,duration,period,amplitude,slow,reverse,true);
                        var l=RevisionPath(lead,duration,period,amplitude,slow,reverse,false);
                        if(e.FastGain!=l.FastGain||e.RateGain!=l.RateGain||e.OriginalError!=l.OriginalError)
                            throw new Exception("Unmatched prior or target");
                        if(!reverse){first=e.FirstFoot;second=l.FirstFoot;}
                        if(lead<=50&&first!=e.FirstFoot||lead<=25&&second!=l.FirstFoot)
                            throw new Exception("The direction was absent at issue");
                        if(l.Error<e.Error-1e-10)closer++;
                        if(l.Error>e.Error+1e-10)further++;
                        early.Note(e);late.Note(l);
                    }
                }
                early.Report("contact "+lead+" / 50 ms");late.Report("contact "+lead+" / 25 ms");
                Console.WriteLine("    Revision lead {0} closer {1} further {2}",lead,closer-prior,further-loss);
                if(lead<=25&&!NearToe(early.Revised,late.Revised))
                    throw new Exception("Gained direction before contact");
                if(lead>25&&!(late.Revised<early.Revised&&late.Revised<late.Contrast))
                    throw new Exception("Lost measured trend after load changed");
            }
            Console.WriteLine("    Revision last reading closer {0} further {1}",closer,further);
            Check(closer>0&&further>0,"Aynı 128 dal yolunda son ölçümün gelmesi tahmini iki yönde de değiştirebiliyor");
        }
    }
}
