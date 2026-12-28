using System;

namespace Tunek
{
    public static partial class Checks
    {
        // A, B and C have equal ideal similarity to the starting voice.
        // A and C point in opposite residual directions, B in a third one.
        // Gaussian perturbations include both residual axes, even for A.
        static SpeechPrint FactorVoice(int seed,int axes,double z,double noise,int direction){
            var v=StudyVoice(new Random(seed),1,noise,axes).Cells;
            float scale=v[0];
            v[0]*=(float)z;
            v[direction==1?3:2]+=(float)(scale*Math.Sqrt(1-z*z)*(direction==2?-1:1));
            return SpeechPrint.From(v,180);
        }
        // All copies are synthetic. No test vector, speaker or alternative
        // score is passed to the live recognition or decision path.
        static SpeakerTrace FactorCopy(SpeakerTrace t){
            return new SpeakerTrace{Mean=(float[])t.Mean.Clone(),Encounters=t.Encounters,
                Coherence=t.Coherence,Last=t.Last};
        }
        enum Factor { Before,Age,Mean,Coherence,Count,Frozen,Directional,Full }
        sealed class FactorRow {
            internal int Total,A,B,C,UpA,UpB,DownA,DownB,Rank2,ChangeRank2;
            internal void Add(double a,double b,double c,double oldA,double oldB){
                if(!(a>=0&&a<=1&&b>=0&&b<=1&&c>=0&&c<=1))
                    throw new Exception("Geçersiz yapay ses puanı");
                Total++;if(a>=.12)A++;if(b>=.12)B++;if(c>=.12)C++;
                if(a>=.12&&oldA<.12)UpA++;if(b>=.12&&oldB<.12)UpB++;
                if(a<.12&&oldA>=.12)DownA++;if(b<.12&&oldB>=.12)DownB++;
                Rank2+=1+a.CompareTo(b);ChangeRank2+=1+(a-oldA).CompareTo(b-oldB);
            }
        }
        static SpeakerTrace[] FactorArms(SpeakerTrace old,SpeakerTrace current){
            var arms=new SpeakerTrace[8];
            for(int i=0;i<arms.Length;i++)arms[i]=FactorCopy(old);
            arms[(int)Factor.Age].Last=current.Last;
            arms[(int)Factor.Mean].Mean=current.Mean;
            arms[(int)Factor.Coherence].Coherence=current.Coherence;
            arms[(int)Factor.Count].Encounters=current.Encounters;
            arms[(int)Factor.Frozen]=FactorCopy(current);
            arms[(int)Factor.Frozen].Encounters=old.Encounters;
            arms[(int)Factor.Full]=FactorCopy(current);
            return arms;
        }
        static double[] FactorScores(SpeakerTrace[] arms,SpeechPrint probe,double when,double retention){
            var scores=new double[arms.Length];
            for(int i=0;i<scores.Length;i++)scores[i]=arms[i].Evidence(probe,when,retention);
            // This alternative only tests alignment of the change, without
            // access to the speaker label or the original training excerpt.
            bool closer=FaceModel.Similarity(arms[(int)Factor.Full].Mean,probe.Cells)>
                        FaceModel.Similarity(arms[(int)Factor.Before].Mean,probe.Cells);
            scores[(int)Factor.Directional]=scores[(int)(closer?Factor.Full:Factor.Frozen)];
            return scores;
        }
        static FactorRow[,] RunVoiceFactors(int n,int count,int seed,int axes,out int[] accepted){
            var rows=new FactorRow[5,8];accepted=new int[5];
            for(int i=0;i<5;i++)for(int j=0;j<8;j++)rows[i,j]=new FactorRow();
            // Paired perturbations across the two noise levels and all
            // arms, independent random streams for training and probes.
            var seeds=new int[count];var stream=new Random(seed);
            for(int i=0;i<count;i++)seeds[i]=stream.Next();
            foreach(int key in seeds)foreach(double noise in new[]{.10,.26}){
                var history=new Random(key);
                var start=new SpeakerTrace();
                for(int i=0;i<n;i++)start.Learn(FactorVoice(history.Next(),axes,1,noise,0),80+35*i,1);
                if(start.Encounters!=n)throw new Exception("Başlangıç ses deneyimi oluşmadı");
                for(int update=0;update<5;update++){
                    var b=Fresh();var p=SpeakerOwner(b);p.Speaker=FactorCopy(start);
                    int state=b.Seed;var action=b.Action;
                    double z=update==3?1:update==4?.55:.90;
                    var train=FactorVoice(key^0x13577,axes,z,noise,update);
                    StudyWindow(b,p,train,n+27,new Random(key^0x72911));
                    var t=p.Speaker;
                    if(t.Encounters==n+1)accepted[update]++;
                    else if(t.Encounters!=n||b.Attention.Speaker.Flow[VoiceResult.Mismatch]!=1)
                        throw new Exception("Beklenmeyen eşleşme sonucu");
                    var arms=FactorArms(start,t);var rng=new Random(key^0x24a379);
                    foreach(double angle in new[]{.70,.80,.85,.90,.95,.99})
                    foreach(double spread in new[]{.10,.30,.50}){
                        var a=FactorVoice(rng.Next(),axes,angle,spread,0);
                        var other=FactorVoice(rng.Next(),axes,angle,spread,1);
                        var opposite=FactorVoice(rng.Next(),axes,angle,spread,2);
                        foreach(double error in new[]{0,.4,.8}){
                            foreach(var arm in arms){arm.Error=error;arm.Checks=arm.Recalls=12;}
                            double now=b.Time+300,retention=b.Traits.Retention;
                            var x=FactorScores(arms,a,now,retention);
                            var y=FactorScores(arms,other,now,retention);
                            var w=FactorScores(arms,opposite,now,retention);
                            for(int j=0;j<x.Length;j++)rows[update,j].Add(x[j],y[j],w[j],x[0],y[0]);
                        }
                    }
                    if(b.Seed!=state||b.Action!=action||t.Recalls!=0||t.Checks!=0||t.Error!=0||
                        b.Attention.Speaker.Flow.Started!=1||b.Attention.Speaker.Flow.Waiting!=0)
                        throw new Exception("Puanlama öğrenmeye karıştı");
                }
            }
            return rows;
        }
        internal static void StudyVoiceFactors(int count,int seed,int axes){
            Console.WriteLine("n,update,arm,profiles,learned,trials,a,b,c,up_a,up_b,down_a,down_b,paired_rank2,delta_rank2");
            foreach(int n in new[]{3,6,12}){
                int[] learned;var rows=RunVoiceFactors(n,count,seed,axes,out learned);
                var labels=new[]{"along","across","opposite","center","far"};
                for(int i=0;i<labels.Length;i++)for(int j=0;j<8;j++){
                    var r=rows[i,j];
                    Console.WriteLine(String.Join(",",n,labels[i],(Factor)j,2*count,learned[i],r.Total,r.A,r.B,r.C,
                        r.UpA,r.UpB,r.DownA,r.DownB,r.Rank2,r.ChangeRank2));
                }
            }
        }
        static void VoiceFactorChecks(){
            int[] learned;var rows=RunVoiceFactors(3,4,319813,16,out learned);
            for(int i=0;i<5;i++){
                var before=rows[i,(int)Factor.Before];var all=rows[i,(int)Factor.Full];
                var count=rows[i,(int)Factor.Count];var fixedN=rows[i,(int)Factor.Frozen];
                var local=rows[i,(int)Factor.Directional];
                if(before.Total!=432||before.A!=rows[0,0].A||before.B!=rows[0,0].B||before.C!=rows[0,0].C||
                    count.DownA+count.DownB!=0||fixedN.A>local.A||local.A>all.A||fixedN.B>local.B||local.B>all.B||
                    fixedN.C>local.C||local.C>all.C||count.Rank2!=before.Rank2||fixedN.Rank2!=all.Rank2||
                    all.A-before.A!=all.UpA-all.DownA||all.B-before.B!=all.UpB-all.DownB)
                    throw new Exception("Eşlenmiş ses karşı deneyi "+i);
            }
            var rejected=rows[4,(int)Factor.Full];
            Check(learned[4]==0&&rejected.UpA+rejected.UpB+rejected.DownA+rejected.DownB==0&&
                rejected.ChangeRank2==rejected.Total,"Reddedilen uzak ses eşik geçişi veya güven değişimi üretmiyor");
            Check(learned[0]>0&&rows[0,(int)Factor.Full].A>rows[0,(int)Factor.Full].B&&
                rows[1,(int)Factor.Full].B>rows[1,(int)Factor.Full].A,
                "Aynı başlangıç ve gürültüyle farklı yönlerin etkisi bağımsız seslerde yer değiştiriyor");
            Check(rows[0,(int)Factor.Count].UpA>0&&rows[0,(int)Factor.Count].UpB>0,
                "Örnek sayısı tek başına iki yönde de eşiği geçirebiliyor, aynı profilde sıralamayı değiştirmiyor");
        }
    }
}
