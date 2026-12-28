using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Synthetic diagnostics only. The second score is a counterfactual,
        // never the input to recall, a new observation or a motor decision.
        static double ConsistencyScore(SpeakerTrace trace,SpeechPrint probe,double raw){
            double width=Math.Max(.045,(1-trace.Coherence)/2);
            double gap=Math.Max(0,trace.Coherence-FaceModel.Similarity(trace.Mean,probe.Cells));
            double trust=trace.Encounters/(trace.Encounters+3.0);
            return raw*Math.Exp(-.5*trust*gap*gap/(width*width));
        }
        sealed class ProbeScores {
            internal readonly List<double> A=new List<double>(),B=new List<double>();
            internal int Wins,Ties;
            internal void Add(double a,double b){
                if(!(a>=0&&a<=1&&b>=0&&b<=1))throw new Exception("Geçersiz ses kanıtı");
                A.Add(a);B.Add(b);
                if(a>b)Wins++;else if(a==b)Ties++;
            }
            // Compare all cross-profile pairs with half credit for ties.
            // Report within-profile ranks separately: pooled AUC can conceal
            // different scales for different templates.
            internal double Area(){
                var a=A.OrderBy(x=>x).ToArray();var b=B.OrderBy(x=>x).ToArray();
                int lower=0,upper=0;double total=0;
                foreach(double x in a){
                    while(lower<b.Length&&b[lower]<x)lower++;
                    while(upper<b.Length&&b[upper]<=x)upper++;
                    total+=(lower+upper)*.5;
                }
                return total/(a.Length*b.Length);
            }
            internal string Columns(){
                int n=A.Count;
                if(n==0)return "0,0,0,0,0,,,,,,,,0,0,0";
                double ma=A.Average(),mb=B.Average();
                double va=A.Average(v=>(v-ma)*(v-ma)),vb=B.Average(v=>(v-mb)*(v-mb));
                string d=va+vb>0?((ma-mb)/Math.Sqrt((va+vb)/2)).ToString("F7",CultureInfo.InvariantCulture):"";
                // A diagnostic operating point only. Calibrate on alternating
                // templates and evaluate strictly above it on the other half.
                var calibration=B.Where((x,i)=>i%2==0).OrderBy(x=>x).ToArray();
                double cut=calibration[(int)Math.Ceiling(.99*calibration.Length)-1];
                return String.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4},{5:F7},{6:F7},{7:F7},{8:F7},{9:F7},{10},{11:F7},{12},{13},{14}",
                    n,A.Count(x=>x>=.12),B.Count(x=>x>=.12),Wins,Ties,ma,mb,va,vb,Area(),d,cut,n/2,
                    A.Where((x,i)=>i%2==1&&x>cut).Count(),B.Where((x,i)=>i%2==1&&x>cut).Count());
            }
        }
        // Paired scores deliberately ignore who spoke first. The last speaker
        // is the target, so pooling can fail when the source changes.
        static SpeechPrint PoolProbes(SpeechPrint previous,SpeechPrint current){
            var v=new float[SpeechPrint.Size];
            for(int i=0;i<v.Length;i++)v[i]=previous.Cells[i]+current.Cells[i];
            return SpeechPrint.From(v,current.Frames);
        }
        static void ProbeFrozenVoice(Bird b,SpeakerTrace trace,int key,int axes,double noise,double aCos,double bCos,
            int frames,ProbeScores raw,ProbeScores adjusted,ProbeScores same,ProbeScores swapped){
            // Identical nuisance draws across conditions, independent draws
            // for A, B, and training. No source label enters the scoring rule.
            var a=StudyVoice(new Random(key^0x4195b23),aCos,noise,axes,frames);
            var c=StudyVoice(new Random(key^0x27835ab),bCos,noise,axes,frames);
            double x=trace.Evidence(a,b.Time+1,b.Traits.Retention),y=trace.Evidence(c,b.Time+1,b.Traits.Retention);
            raw.Add(x,y);adjusted.Add(ConsistencyScore(trace,a,x),ConsistencyScore(trace,c,y));
            var previousA=StudyVoice(new Random(key^0x1b4198ed),aCos,noise,axes,frames);
            var previousB=StudyVoice(new Random(key^0x30976fc7),bCos,noise,axes,frames);
            same.Add(trace.Evidence(PoolProbes(previousA,a),b.Time+1,b.Traits.Retention),
                trace.Evidence(PoolProbes(previousB,c),b.Time+1,b.Traits.Retention));
            swapped.Add(trace.Evidence(PoolProbes(previousB,a),b.Time+1,b.Traits.Retention),
                trace.Evidence(PoolProbes(previousA,c),b.Time+1,b.Traits.Retention));
        }
        internal static void StudySpeakerScores(int count,int seed,int axes,int opportunities){
            var levels=new[]{.10,.28,.45,.60};
            Console.WriteLine("rule,train_noise,test_noise,a_cos,b_cos,frames,axes,seed,steps,attempts,mature,accept_a,accept_b,"+
                "wins,ties,mean_a,mean_b,var_a,var_b,auc,dprime,cut_99,held_n,held_a,held_b");
            foreach(double train in levels){
                var rows=new Dictionary<string,ProbeScores[]>();
                for(int i=0;i<count;i++){
                    int key=seed+3469*i;var rng=new Random(key);
                    var b=Fresh();var p=SpeakerOwner(b);var trace=p.Speaker;
                    for(int j=0;j<opportunities;j++)StudyWindow(b,p,StudyVoice(rng,1,train,axes),j,rng);
                    int size=trace.Encounters,state=b.Seed;
                    var old=trace.Mean==null?null:(float[])trace.Mean.Clone();
                    foreach(double test in levels)foreach(double ac in new[]{1,.97,.90})
                    foreach(double bc in new[]{.60,.72,.80,.90})foreach(int frames in new[]{90,180}){
                        string label=String.Format(CultureInfo.InvariantCulture,"{0:F2},{1:F2},{2:F2},{3:F2},{4},{5},{6},{7},{8}",
                            train,test,ac,bc,frames,axes,seed,opportunities,count);
                        ProbeScores[] scores;
                        if(!rows.TryGetValue(label,out scores))rows.Add(label,scores=new[]{new ProbeScores(),new ProbeScores(),
                            new ProbeScores(),new ProbeScores()});
                        if(size>=3)ProbeFrozenVoice(b,trace,key,axes,test,ac,bc,frames,scores[0],scores[1],scores[2],scores[3]);
                    }
                    if(trace.Encounters!=size||trace.Recalls!=0||trace.Checks!=0||state!=b.Seed||
                        old!=null&&!old.SequenceEqual(trace.Mean))throw new Exception("Puanlama eğitim durumunu değiştirdi");
                }
                foreach(var pair in rows){
                    Console.WriteLine("base,"+pair.Key+","+pair.Value[0].Columns());
                    Console.WriteLine("history,"+pair.Key+","+pair.Value[1].Columns());
                    Console.WriteLine("same,"+pair.Key+","+pair.Value[2].Columns());
                    Console.WriteLine("swapped,"+pair.Key+","+pair.Value[3].Columns());
                }
            }
        }
        static void SpeakerScoreChecks(){
            var a=new ProbeScores();var scaled=new ProbeScores();
            a.Add(.4,.4);a.Add(.8,.2);scaled.Add(.04,.04);scaled.Add(.08,.02);
            Check(Near(a.Area(),.875)&&Near(a.Area(),scaled.Area())&&a.Wins==1&&a.Ties==1&&
                a.A.Count(x=>x>=.12)==2&&scaled.A.Count(x=>x>=.12)==0,
                "Puanları küçültmek eşiği geçenleri azaltabilir, tek başına seslerin sırasını iyileştirmez");
            var b=Fresh();var p=SpeakerOwner(b);var trace=p.Speaker;
            var rng=new Random(788769);
            for(int j=0;j<12;j++)StudyWindow(b,p,StudyVoice(rng,1,.10,16),j,rng);
            var before=trace.ProtectedMean.ToArray();var mean=trace.Mean.ToArray();int learned=trace.Encounters,seed=b.Seed;
            var initial=b.Action;var raw=new ProbeScores();var trial=new ProbeScores();
            var same=new ProbeScores();var swapped=new ProbeScores();
            for(int i=0;i<128;i++)ProbeFrozenVoice(b,trace,1591861+i*137,16,.28,1,.9,180,raw,trial,same,swapped);
            Check(raw.Wins==trial.Wins&&trial.A.Zip(raw.A,(x,y)=>x<=y).All(x=>x)&&
                trial.B.Zip(raw.B,(x,y)=>x<=y).All(x=>x)&&raw.Wins>100,
                "Tek şablonda geçmişe göre azaltma, iki bağımsız sesin sırasını değiştirmiyor");
            Check(same.Area()>.95&&Math.Abs(swapped.Area()-.5)<.15&&
                PoolProbes(SpeechAxis(0),SpeechAxis(1)).Cells.SequenceEqual(PoolProbes(SpeechAxis(1),SpeechAxis(0)).Cells),
                "İki sesi simetrik birleştirme, konuşmacı değiştiğinde son kaynağın sırasını koruyamıyor");
            Check(learned>=3&&trace.Encounters==learned&&trace.Recalls==0&&trace.Checks==0&&b.Seed==seed&&b.Action==initial&&
                before.SequenceEqual(trace.ProtectedMean)&&mean.SequenceEqual(trace.Mean),
                "Bağımsız ses puanları şablonu, hatırlama sayısını, rastgele diziyi ve eylemi değiştirmiyor");
        }
    }
}
