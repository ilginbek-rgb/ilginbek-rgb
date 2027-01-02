using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ContinuityClock(){
            SightContinuity[] models=null;
            var log=new List<double[]>();var rng=new Random(840315);
            bool? previous=null;
            for(int i=1;i<=240;i++){
                double p=rng.NextDouble();
                var trial=SightContinuity.Freeze(ref models,TrendCue,3,i,p).Value;
                if(trial.Previous!=previous||trial.Context!=p||
                   SightContinuity.Freeze(ref models,TrendCue,3,i,.9).HasValue||
                   SightContinuity.Freeze(ref models,TrendCue,2,i+1,p).HasValue||
                   SightContinuity.Freeze(ref models,TrendCue,3,double.NaN,p).HasValue)
                    throw new Exception("Detector predecessor clock");
                // Rebuild both counts and the regression independently
                // from the complete history of eligible outcomes.
                double rate=0,local=0;
                if(previous.HasValue){
                    double all=0,hits=0,mass=0,same=0,cross=0,energy=1;
                    for(int j=0;j<log.Count;j++){
                        var row=log[j];double w=Math.Pow(2,(j+1-log.Count)/32.0);
                        all+=w;hits+=w*row[1];
                        if(previous.Value==(row[0]>0)){mass+=w;same+=w*row[1];}
                        cross+=w*row[2]*row[3];energy+=w*row[2]*row[2];
                    }
                    rate=(hits+.5)/(all+1);
                    local=mass>0&&mass<all?(same+.5)/(mass+1):rate;
                    double gain=Math.Max(0,Math.Min(1,cross/energy));
                    double expected=Math.Max(0,Math.Min(1,p+gain*(local-rate)));
                    if(!NearToe(rate,trial.Rate)||!NearToe(local,trial.Conditional)||!NearToe(expected,trial.Adjusted))
                        throw new Exception("History does not reproduce detector correction");
                }
                bool hit=rng.NextDouble()<(previous==true ? .89 : .14);
                if(i%13==0){previous=null;continue;}
                if(previous.HasValue)log.Add(new[]{previous.Value?1.0:0,hit?1.0:0,local-rate,(hit?1:0)-p});
                SightContinuity.Complete(models,TrendCue,3,i,trial,hit);
                SightContinuity.Complete(models,TrendCue,3,i,trial,!hit);
                previous=hit;
            }
            var restart=SightContinuity.Freeze(ref models,TrendCue,4,1,.1).Value;
            SightContinuity.Complete(models,TrendCue,3,1,restart,true);
            var second=SightContinuity.Freeze(ref models,TrendCue,4,2,.8).Value;
            SightContinuity.Complete(models,TrendCue,4,2,second,true);
            var third=SightContinuity.Freeze(ref models,TrendCue,4,3,.4).Value;
            Check(!restart.Previous.HasValue&&!second.Previous.HasValue&&third.Previous==true&&third.Rate==.5&&
                third.Conditional==.5&&third.Adjusted==.4,
                "Sözcükten bağımsız geçişler 240 adımda açık geçmiş hesabıyla uyuşuyor. Kamera yenilenince önceki sonuç ve ağırlıklar sıfırlanıyor");
        }

        static void ContinuityDelivery(){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool;
            var frame=new double[LanguageMemory.Dimensions];
            int a=TrendCue,z=a+1;
            var hidden=new HashSet<int>{a};
            frame[z]=1;
            pool.Observe(DecodeSoloTest(b,780,"x"),frame,ReceptiveMemory.Camera);
            Func<int,ReceptiveWindow> next=i=>DecodeSoloTest(b,800+20*i,(i%2==0?"x":"y")+(char)(0x400+i));
            Func<ReceptiveWindow,int,SightContinuity.Trial> get=(w,c)=>w.SoloTrials.Single(t=>t.Cue==c).Stream.Value;
            var one=next(0);pool.Observe(one,frame,ReceptiveMemory.Camera);
            var two=next(1);
            var ta=get(two,a);var tz=get(two,z);
            if(ta.Previous!=false||tz.Previous!=true)throw new Exception("Detector rows mixed");
            frame[a]=1;frame[z]=0;
            pool.Observe(two,frame,ReceptiveMemory.Camera);
            var three=next(2);var zb=get(three,z);
            frame[a]=0;
            pool.Observe(three,frame,ReceptiveMemory.Camera,hidden);
            var report=pool.Solo.Continuity;
            if(report.Windows!=2||report.Classes!=3||report.Matched!=0||report.Distinct!=0||
                !NearToe(report.Timed,(PairedSight.Loss(ta.Timed,true)+PairedSight.Loss(tz.Timed,false))*.25+
                    PairedSight.Loss(zb.Timed,false)*.5)||
                !NearToe(report.Separated,(PairedSight.Loss(ta.Separated,true)+PairedSight.Loss(tz.Separated,false))*.25+
                    PairedSight.Loss(zb.Separated,false)*.5)||
                !NearToe(report.Combined,(PairedSight.Loss(ta.Combined,true)+PairedSight.Loss(tz.Combined,false))*.25+
                    PairedSight.Loss(zb.Combined,false)*.5)||
                !NearToe(report.Related,(PairedSight.Loss(ta.Related,true)+PairedSight.Loss(tz.Related,false))*.25+
                    PairedSight.Loss(zb.Related,false)*.5)||
                !NearToe(report.Context,(PairedSight.Loss(ta.Context,true)+PairedSight.Loss(tz.Context,false))*.25+
                    PairedSight.Loss(zb.Context,false)*.5))
                throw new Exception("Unequal weight for a two-class window");
            var late=next(3);
            if(get(late,a).Previous.HasValue||get(late,z).Previous!=false)
                throw new Exception("Obscured class inherited result");
            var current=next(4);
            if(get(current,z).Previous.HasValue)throw new Exception("Pending class inherited result");
            frame[z]=1;pool.Observe(current,frame,ReceptiveMemory.Camera);
            frame[z]=0;pool.Observe(late,frame,ReceptiveMemory.Camera);
            var fresh=next(5);var r=get(fresh,z);
            double keep=Math.Pow(.5,1.0/32);
            if(r.Previous!=true||!NearToe(r.Rate,.5/(keep+2))||!NearToe(r.Conditional,.5/(keep+1)))
                throw new Exception("Late delivery rewrote scene order");
            pool.Observe(fresh,frame,ReceptiveMemory.Camera);
            b.Attention.Language.NewCameraSeries(910);
            var blank=next(6);
            Check(!get(blank,z).Previous.HasValue&&!get(blank,a).Previous.HasValue&&pool.Solo.Continuity.Windows==4&&
                pool.Solo.Continuity.Classes==6&&CareReading.PairedSightLine(pool.Solo).Contains("Önceki algı sonucu bilinen 4")&&
                b.Mind.Language.Valid(b.Time),"Geciken sonuç kendi tahminini puanlıyor, son görüntüyü değiştirmiyor. Birden çok sınıf tek gözlem sayılıyor");
        }

        enum StreamMode { Repeat,Alternate,Word,Independent,RepeatThenWord,WordThenRepeat,Both }

        static double[] ContinuityRun(int[] ids,bool[] hits){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool.Solo;
            var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;int seed=b.Seed;
            double[] score=new double[6],all=new double[4];
            for(int i=0;i<ids.Length;i++){
                int id=ids[i];string word=id<2?"x":"y",other=((char)(0x400+i)).ToString();
                var w=DecodeSoloTest(b,800+20*i,id%2==0?word+other:other+word);
                var pair=w.SoloTrials.Single();var trial=pair.Stream.Value;
                var seq=pair.Pair.Sequence;
                double prior=!seq.HasValue?pair.Pair.Adaptive:seq.Value.Context.HasValue?pair.Scoped:seq.Value.Mixed;
                if(trial.Context!=prior||trial.Previous!=(i==0?(bool?)null:hits[i-1]))
                    throw new Exception("Wrong word history or detector order");
                if(i>0){
                    var values=new[]{prior,trial.Rate,trial.Conditional,trial.Adjusted};
                    for(int j=0;j<values.Length;j++){
                        double error=Math.Pow((hits[i]?1:0)-values[j],2);
                        all[j]+=error;
                        if(i>=ids.Length/2)score[j]+=error;
                        if(j==3||j==0){
                            double change=j==3?error:-error;
                            if(i>=ids.Length/2&&i<ids.Length/2+16)score[4]+=change;
                            if(i>=ids.Length*3/4)score[5]+=change;
                        }
                    }
                }
                SettleSolo(b,w,hits[i]);
            }
            var panel=pool.Continuity;int n=ids.Length-1;
            if(panel.Windows!=n||panel.Classes!=n||!NearToe(panel.Context,all[0]/n)||!NearToe(panel.Rate,all[1]/n)||
               !NearToe(panel.Conditional,all[2]/n)||!NearToe(panel.Adjusted,all[3]/n)||!b.Mind.Language.Valid(b.Time)||
               b.Action!=action||b.Mind.Intention!=intent||b.Target!=goal||b.Seed!=seed)
                throw new Exception("Detector summary, memory or decision changed");
            return score;
        }

        // Permute within each word and position in each half separately.
        // Keep the entire sequence of spoken pairs and all four hit totals.
        static void ContinuityReplay(StreamMode mode){
            const int runs=32,half=160;
            double[,] sums=new double[2,6];int[] better=new int[2];
            for(int k=0;k<runs;k++){
                var rng=new Random(701832+k);var perm=new Random(591703+k);
                var ids=new int[2*half];var hits=new bool[ids.Length];
                bool last=rng.Next(2)==0;
                for(int i=0;i<ids.Length;i++){
                    int id=ids[i]=rng.Next(4);double draw=rng.NextDouble();
                    bool word=mode==StreamMode.Word||mode==StreamMode.RepeatThenWord&&i>=half||
                        mode==StreamMode.WordThenRepeat&&i<half;
                    bool cue=id==0||id==3;
                    bool likely=word?cue:mode==StreamMode.Alternate?!last:last;
                    // When the two predictors disagree, their equal
                    // mixture assigns equal odds to either outcome.
                    bool fair=mode==StreamMode.Independent||mode==StreamMode.Both&&last!=cue;
                    hits[i]=last=draw<(fair ? .5 : likely ? .8 : .2);
                }
                for(int pass=0;pass<2;pass++){
                    if(pass==1)for(int start=0;start<ids.Length;start+=half)for(int id=0;id<4;id++){
                        var ix=Enumerable.Range(start,half).Where(i=>ids[i]==id).ToArray();
                        int count=ix.Count(i=>hits[i]);
                        for(int j=ix.Length-1;j>0;j--){
                            int a=ix[j],b=ix[perm.Next(j+1)];
                            bool temp=hits[a];hits[a]=hits[b];hits[b]=temp;
                        }
                        if(count!=ix.Count(i=>hits[i]))throw new Exception("Changed detector rate");
                    }
                    double[] score=ContinuityRun(ids,hits);
                    for(int j=0;j<4;j++)sums[pass,j]+=score[j]/(half*runs);
                    sums[pass,4]+=score[4]/(16*runs);
                    sums[pass,5]+=score[5]/(half/2*runs);
                    if(score[3]<score[0])better[pass]++;
                }
            }
            for(int i=0;i<2;i++)
                Console.WriteLine("    Visual stream {0} {1} · context {2:F6} rate {3:F6} last {4:F6} learned {5:F6} lower {6} first16 {7:F6} last80 {8:F6}",
                    mode,i==0?"ordered":"shuffled",sums[i,0],sums[i,1],sums[i,2],sums[i,3],better[i],sums[i,4],sums[i,5]);
            if(mode==StreamMode.Repeat||mode==StreamMode.Alternate)
                Check(sums[0,2]<sums[0,1]&&sums[0,3]<sums[0,0]&&better[0]>runs/2&&
                    sums[0,0]-sums[0,3]>sums[1,0]-sums[1,3],
                    mode+" · Sözcük ve konum başına görülme sayısı korunurken sıra karıştırıldığında katkı azalıyor");
            if(mode==StreamMode.Both)
                Check(sums[0,3]<Math.Min(sums[0,0],sums[0,2])&&better[0]==runs&&
                    sums[0,0]-sums[0,3]>sums[1,0]-sums[1,3],
                    "İki ipucu birlikte bilgi verdiğinde öğrenilen katkı 32 dizinin her birinde bağlam hatasını düşürüyor");
            if(mode==StreamMode.RepeatThenWord)
                Check(sums[0,4]>sums[0,5]&&sums[0,3]>sums[0,0],
                    "Tekrar bilgisi geçerliliğini yitirince ilk 16 karşılaşmadaki ek hata son 80 karşılaşmadakinden büyük");
        }

        static void SightContinuityChecks(){
            ContinuityClock();
            ContinuityDelivery();
            foreach(StreamMode mode in Enum.GetValues(typeof(StreamMode)))ContinuityReplay(mode);
        }
    }
}
