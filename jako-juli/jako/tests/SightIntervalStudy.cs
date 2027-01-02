using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum GapPattern { Coupled, ThenTime, ThenWord, Time, Word, Both, Noise }
        sealed class IntervalScores {
            internal double Baseline,Related,Timed,Separated,Early,Later,Blend;
            internal int Full,Old;
            internal double NearTime,Near,Adaptive;
            internal int Matches;
            internal int Transfers,Open;
            internal double EarlyTime,EarlyBlend,EarlyTransfer,EarlyRevised,Revised;
            internal SightContinuity.Trial First;
        }
        static IntervalScores IntervalSequence(bool[] labels,bool[] shortWait,bool[] hit,int[] pauses=null,
            Action<int,SightContinuity.Trial> control=null,Action<int,SightContinuity.Trial> earlier=null){
            var b=IsolatedWords();var language=b.Mind.Language;var pool=language.ReceptivePool.Solo;
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            var companions=new HashSet<int>();var s=new IntervalScores();
            int half=labels.Length/2,distinct=0;
            double at=800,all=0,time=0,combined=0;
            int matches=0;double localTime=0,local=0,adaptive=0;
            int transfers=0,open=0;double transfer=0,revised=0;
            int eligible=0;double before=0,calibrated=0;
            for(int i=0;i<labels.Length;i++){
                double gap=pauses==null?(shortWait[i]?12:48):pauses[i];at+=gap;
                string word=labels[i]?"x":"y",other=((char)(0x400+i)).ToString();
                var w=DecodeSoloTest(b,at,i<half?word+other:other+word);
                var pair=w.SoloTrials.Single();var trial=pair.Stream.Value;
                if(!companions.Add(w.Sequence[i<half?1:0])||pair.First!=(i<half))
                    throw new Exception("Repeated or misplaced word");
                if(i>0){
                    if(trial.Previous!=hit[i-1]||!NearToe(trial.LogGap,Math.Log(gap)))
                        throw new Exception("Unexpected pause or previous result");
                    double a=PairedSight.Loss(trial.Adjusted,hit[i]),old=PairedSight.Loss(trial.Related,hit[i]);
                    double dt=PairedSight.Loss(trial.Timed,hit[i]),now=PairedSight.Loss(trial.Separated,hit[i]);
                    double blend=PairedSight.Loss(trial.Combined,hit[i]);
                    if(trial.SeparateWord.HasValue)distinct++;
                    else if(now!=dt)throw new Exception("Word adjustment without independent contrast");
                    time+=dt;all+=now;combined+=blend;
                    double nt=PairedSight.Loss(trial.NearTime,hit[i]),nw=PairedSight.Loss(trial.Near,hit[i]);
                    double mixture=PairedSight.Loss(trial.Blend,hit[i]);
                    if(trial.NearWord.HasValue)matches++;
                    else if(trial.NearTime!=trial.Near)throw new Exception("No nearby word comparison");
                    localTime+=nt;local+=nw;adaptive+=mixture;
                    double distant=PairedSight.Loss(trial.Transfer,hit[i]),both=PairedSight.Loss(trial.Revised,hit[i]);
                    if(trial.DistantWord.HasValue)transfers++;
                    else if(trial.Revised!=trial.Blend||trial.Transfer!=trial.NearTime)
                        throw new Exception("Transfer without an independent comparison");
                    if(trial.DistantWord.HasValue&&!trial.NearWord.HasValue)open++;
                    if(trial.NearWord.HasValue&&trial.Revised!=trial.Blend)
                        throw new Exception("Transfer displaced a local comparison");
                    transfer+=distant;revised+=both;
                    if(trial.LocalError.HasValue){
                        eligible++;before+=both;
                        calibrated+=PairedSight.Loss(trial.Calibrated,hit[i]);
                    }
                    else if(trial.Calibrated!=trial.Revised)throw new Exception("Calibration without evidence");
                    if(i<half&&earlier!=null)earlier(i,trial);
                    if(i>=half){
                        if(control!=null)control(i,trial);
                        if(i==half)s.First=trial;
                        if(i<half+16){
                            s.EarlyTime+=nt;s.EarlyBlend+=mixture;s.EarlyTransfer+=distant;s.EarlyRevised+=both;
                        }
                        if(trial.DistantWord.HasValue)s.Transfers++;
                        if(trial.DistantWord.HasValue&&!trial.NearWord.HasValue)s.Open++;
                        s.Revised+=both;
                        s.NearTime+=nt;s.Near+=nw;s.Adaptive+=mixture;
                        if(trial.NearWord.HasValue)s.Matches++;
                        s.Baseline+=a;s.Related+=old;s.Timed+=dt;s.Separated+=now;s.Blend+=blend;
                        if(i<half+16)s.Early+=blend-old;
                        if(i>=half+half/2)s.Later+=blend-old;
                        if(trial.Difference.HasValue)s.Old++;
                        if(trial.SeparateWord.HasValue)s.Full++;
                    }
                }
                SettleSolo(b,w,hit[i]);
            }
            var panel=pool.Continuity;
            if(panel.Windows!=labels.Length-1||panel.Distinct!=distinct||
                panel.LocalMatches!=matches||!NearToe(panel.NearTime,localTime/panel.Windows)||
                !NearToe(panel.Near,local/panel.Windows)||!NearToe(panel.Blend,adaptive/panel.Windows)||
                panel.DistantMatches!=transfers||panel.TransferWindows!=open||!NearToe(panel.Transfer,transfer/panel.Windows)||
                !NearToe(panel.Revised,revised/panel.Windows)||
                panel.ErrorMatches!=eligible||!NearToe(panel.AfterCorrection,calibrated/Math.Max(1,eligible))||
                !NearToe(panel.BeforeCorrection,before/Math.Max(1,eligible))||
                CareReading.PairedSightLine(pool).Contains("Benzer sürelerdeki hatalardan")!=(eligible>0)||
                CareReading.PairedSightLine(pool).Contains("Başka sürelerden")!=(transfers>0)||
                !CareReading.PairedSightLine(pool).Contains("Benzer sürelerde")||
                !NearToe(panel.Timed,time/panel.Windows)||!NearToe(panel.Separated,all/panel.Windows)||
                !NearToe(panel.Combined,combined/panel.Windows)||
                !CareReading.PairedSightLine(pool).Contains("Zamanlamadan")||!language.Valid(b.Time)||
                b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=action||b.Target!=goal)
                throw new Exception("Interval summary, language or decision changed");
            return s;
        }

        // Every trial gets a new companion. Change the familiar word's
        // position halfway through. In the first three conditions, the
        // same timing and word hypotheses explain every training trial.
        static void IntervalReplay(GapPattern pattern,int runs,int half,int seed){
            double baseline=0,old=0,timed=0,final=0,early=0,late=0,shuffled=0,blend=0;
            int wins=0,full=0,matched=0;
            for(int k=0;k<runs;k++){
                var rng=new Random(seed+k);
                bool prior=rng.Next(2)==0;
                var x=new bool[2*half];var hit=new bool[2*half];var quick=new bool[2*half];
                for(int i=0;i<x.Length;i++){
                    bool label=x[i]=rng.Next(2)==0,shorter=rng.Next(2)==0;
                    if(pattern==GapPattern.Coupled||i<half&&(pattern==GapPattern.ThenTime||pattern==GapPattern.ThenWord))
                        shorter=label;
                    quick[i]=shorter;
                    double byWord=label==prior?.8:.2,byTime=shorter==prior?.8:.2;
                    double p=pattern==GapPattern.Time||pattern==GapPattern.ThenTime?byTime:
                        pattern==GapPattern.Noise?.5:pattern==GapPattern.Both?.5*(byTime+byWord):byWord;
                    hit[i]=prior=rng.NextDouble()<p;
                }
                var result=IntervalSequence(x,quick,hit);
                double n=half*runs;
                baseline+=result.Baseline/n;old+=result.Related/n;timed+=result.Timed/n;final+=result.Separated/n;
                blend+=result.Blend/n;
                full+=result.Full;matched+=result.Old;early+=result.Early/(16*runs);late+=2*result.Later/n;
                if(result.Blend<result.Related)wins++;
                // Shuffle labels only within a position, gap and current
                // detector outcome. Preserve the full time and hit series.
                var mix=new Random(seed+7919+k);
                for(int start=0;start<x.Length;start+=half)for(int group=0;group<4;group++){
                    var ix=Enumerable.Range(start,half).Where(i=>(quick[i]?2:0)+(hit[i]?1:0)==group).ToArray();
                    for(int j=ix.Length-1;j>0;j--){
                        int a=ix[j],b=ix[mix.Next(j+1)];
                        bool temp=x[a];x[a]=x[b];x[b]=temp;
                    }
                }
                var control=IntervalSequence(x,quick,hit);
                shuffled+=(control.Separated-control.Timed)/n;
            }
            Console.WriteLine("    Interval {0} baseline {1:F8} old {2:F8} time {3:F8} final {4:F8} wins {5} contrasts {6}/{7} early {8:F8} late {9:F8} shuffle {10:F8} blend {11:F8}",
                pattern,baseline,old,timed,final,wins,full,matched,early,late,shuffled,blend);
            if(pattern==GapPattern.Coupled)
                Check(matched>0&&full==0&&NearToe(timed,final),
                    "Dört grup dolu olsa bile sözcük ve süre sürekli çakıştığında ek sözcük etkisi ölçülmüyor");
            if(pattern==GapPattern.ThenTime||pattern==GapPattern.Time)
                Check(wins>=runs*3/4&&blend<old-.02&&early<0&&Math.Abs(final-timed)<.005,
                    pattern+" · Geçişi süre açıklıyorsa zaman bilgisini kullanan birleşim hatayı azaltıyor");
            if(pattern==GapPattern.ThenWord)
                Check(early>0&&final<timed&&Math.Abs(late)<Math.Abs(early)&&blend<final,
                    "Süre ve sözcük ayrışıp sözcük geçerli kalınca ilk hatanın etkisi sonraki karşılaşmalarda azalıyor");
            if(pattern==GapPattern.Word||pattern==GapPattern.Both)
                Check(final<timed-.005&&Math.Abs(shuffled)<.005&&(pattern!=GapPattern.Both||blend<old),
                    pattern+" · Süreyi ve algı sırasını koruyarak sözcükleri karıştırmak ek katkıyı azaltıyor");
            if(pattern==GapPattern.Noise)
                Check(Math.Abs(blend-old)<.002,"Bağımsız sonuçlarda birleşik tahmin ve eski modelin hatası birbirine yakın");
        }
    }
}
