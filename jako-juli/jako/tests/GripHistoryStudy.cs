using System;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class HistoryStats {
            double relay,hold,mean,trend,combined;
            double prior,reference;
            double filter,profile,profilePrior,weight,countOnly;
            int distinct,won,lost;
            double late,heldLate,skin,contrast,previousLate,previousContrast;
            int betterLate,worseLate;
            int samples,better,worse,beatsMean,beatsTrend,runs;
            double beforeMean,beforeTrend;

            internal void Note(GripForecast.Trial score){
                var r=score.Relays.Value;var h=score.History.Value;
                samples++;
                var q=score.Revision.Value;
                if(!NearToe(q.Elapsed,.05)||!NearToe(q.OriginalError,h.Profile.Error)||
                    !(q.Error>=0&&q.Error<=1+1e-10))throw new Exception("Mismatched load or forecast horizon");
                late+=q.Error;heldLate+=q.PressureError;skin+=q.StrainError;contrast+=q.ContrastError;
                filter+=h.Profile.FilterError;profile+=h.Profile.Error;weight+=h.Profile.Weight;
                if(h.Profile.Distinct)distinct++;
                countOnly+=h.Profile.CountError;
                if(!(h.Profile.Error>=0&&h.Profile.Error<=1+1e-10&&
                    h.Profile.CountError>=0&&h.Profile.CountError<=1+1e-10))
                    throw new Exception("Invalid profile forecast");
                relay+=r.OpposedTime.Error;hold+=r.HoldError;
                mean+=h.MeanError;trend+=h.TrendError;combined+=h.Error;
                if(!(h.Error>=0&&h.Error<=1+1e-10))throw new Exception("Invalid grip history estimate");
            }
            internal void End(){
                if(late-previousLate<contrast-previousContrast-1e-10)betterLate++;
                if(late-previousLate>contrast-previousContrast+1e-10)worseLate++;
                previousLate=late;previousContrast=contrast;
                double old=relay-reference,now=combined-prior;
                if(profile-profilePrior<now-1e-10)won++;
                if(profile-profilePrior>now+1e-10)lost++;
                profilePrior=profile;
                if(now<old-1e-10)better++;
                if(now>old+1e-10)worse++;
                if(now<mean-beforeMean-1e-10)beatsMean++;
                if(now<trend-beforeTrend-1e-10)beatsTrend++;
                prior=combined;reference=relay;beforeMean=mean;beforeTrend=trend;
                runs++;
            }
            internal void Report(string label,int length){
                double k=100.0/samples;
                Console.WriteLine("    Revision {0} won {1} lost {2} original {3:F6} pressure {4:F6} strain {5:F6} contrast {6:F6} rate {7:F6}",
                    label,betterLate,worseLate,k*profile,k*heldLate,k*skin,k*contrast,k*late);
                Console.WriteLine("    Profile {0} active {1}/{2} won {3} lost {4} history {5:F6} count {6:F6} "+
                    "filter {7:F6} mixed {8:F6} weight {9:F5}",
                    label,distinct,samples,won,lost,k*combined,k*countOnly,k*filter,k*profile,weight/samples);
                Console.WriteLine("    Load history {0} runs {1} n {2} better {3} worse {4} beats mean {5} beats changes {6} "+
                    "relay {7:F6} hold {8:F6} mean {9:F6} changes {10:F6} combined {11:F6}",
                    label,runs,samples,better,worse,beatsMean,beatsTrend,
                    k*relay,k*hold,k*mean,k*trend,k*combined);
                if(samples!=length*runs)throw new Exception("Missing forecast in "+label);
                if((label=="grid"||label=="wave")&&!(late<contrast&&late<heldLate&&betterLate>runs/2))
                    throw new Exception("The last tissue change did not transfer to "+label);
                if((label=="grid"||label=="switch")&&!(won>runs/2&&profile<countOnly&&profile<combined))
                    throw new Exception("No timing gain on "+label);
                if(label=="grid"&&!(better>=35&&combined<.5*relay&&combined<.5*mean))
                    throw new Exception("Loss on the original pressure grid");
                if(label=="wave"&&!(beatsMean>runs*.8&&combined<.5*relay))
                    throw new Exception("No transfer to new periods");
            }
        }

        // New amplitudes, phases and periods. Keep every forecast,
        // including the first after a sudden change, and the cold start.
        static void LoadHistoryStudy(){
            foreach(string mode in new[]{"wave","switch","two","independent","drift","stop","jitter","reset"}){
                var stats=new HistoryStats();var rng=new Random(mode=="jitter"||mode=="reset"?920041:731019);
                for(int n=0;n<32;n++){
                    var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;
                    b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
                    var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
                    foreach(var f in m.Feet){f.X=f.RightSide?.105:-.105;f.Grip=1;}
                    double amplitude=.08+.36*rng.NextDouble();
                    double period=4+15*rng.NextDouble(),next=4+15*rng.NextDouble();
                    double phase=rng.NextDouble()*Math.PI*2,share=.5;
                    long tick=0;
                    for(int i=0;i<=301;i++){
                        if(i==151&&mode=="switch")period=next;
                        if(i>0)phase+=2*Math.PI/period;
                        double z=2*rng.NextDouble()-1;
                        switch(mode){
                            case "jitter":share=.5+amplitude*(.7*Math.Sin(phase)+.3*z);break;
                            case "reset":
                                if(i>0&&i%37==0)phase=Math.PI*2*rng.NextDouble();
                                share=.5+amplitude*Math.Sin(phase);break;
                            case "independent":share=.5+amplitude*z;break;
                            case "drift":share=.5+.92*(share-.5)+.07*z;break;
                            case "two":share=.5+amplitude*(.55*Math.Sin(phase)+.45*Math.Sin(1.71*phase));break;
                            case "stop":share=i>150?.5:.5+amplitude*Math.Sin(phase);break;
                            default:share=.5+amplitude*Math.Sin(phase);break;
                        }
                        share=Math.Max(.035,Math.Min(.965,share));
                        At(b,100+i*.05);m.Feet[0].Load=share;m.Feet[1].Load=1-share;
                        soles.Observe(b,m,CameraEpoch);
                        var score=soles.Continuity.Forecast.Latest;
                        if(!score.HasValue||score.Value.Tick==tick)continue;
                        tick=score.Value.Tick;stats.Note(score.Value);
                    }
                    if(intent!=b.Mind.Intention||action!=b.Action||goal!=b.Target||seed!=b.Seed)
                        throw new Exception("Prediction affected a choice");
                    stats.End();
                }
                stats.Report(mode,59);
            }
            Check(true,"Sekiz farklı yük koşulunda 256 ayrı tutuşun ilk ve sonraki tüm tahminleri aynı sırayla karşılaştırıldı");
        }
    }
}
