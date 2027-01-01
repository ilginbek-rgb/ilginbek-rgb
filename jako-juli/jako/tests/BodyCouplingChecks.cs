using System;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void BodyCouplingChecks(){
            BodyProductFitChecks(true);
            CouplingTraceChecks();
            BodyDirectionChecks();
            // Same signs, cues and outcome sizes across variants 0,3,4,5.
            // Only the starting information available to the model changes.
            for(int layout=0;layout<6;layout++){
                int shown=0,singles=0,count=0,probes=0;
                double joint=0,separate=0,body=0,direct=0;
                for(int run=0;run<16;run++){
                    var m=new AffectiveMemory();var rng=new Random(42061+run);
                    var a=new double[7];var b=new double[7];
                    for(int t=0;t<320;t++){
                        int sign=2*rng.Next(2)-1,one=2*rng.Next(2)-1,other=2*rng.Next(2)-1;
                        int cue=sign==1?SoundCue:FaceCue;
                        int match=layout==1?1:layout==2?other:sign;
                        int two=one*match;
                        a[1]=b[1]=Math.Sqrt(.5+.18*(layout==3?sign:layout==2?1:other));
                        a[2]=a[5]=Math.Sqrt(.5);
                        if(layout==4){
                            a[3]=b[3]=Math.Sqrt(.5+.18*one);
                            a[4]=b[4]=Math.Sqrt(.5+.18*two);
                        }
                        if(layout==5)a[3]=b[3]=Math.Sqrt(.5+.18*other*sign);
                        b[2]=Math.Sqrt(.5-.18*one);b[5]=Math.Sqrt(.5-.18*two);
                        var p=m.Body==null?null:m.Body.Predict(cue);
                        if(t>=100){
                            count++;
                            if(p.Trusted!=0)singles++;
                            var f=p.Coupling;
                            string line=CareReading.BodyCouplingLine(p);
                            if(line.Length!=0){
                                shown++;
                                if(f.First!=2||f.Second!=5||Math.Sign(f.Strongest)!=match||
                                    !line.Contains(match==1?"aynı yönde":"zıt yönlerde"))
                                    throw new Exception("Unmatched body pair");
                            }
                            double x=.18*.18*match;
                            joint+=Math.Pow(x-f.Joint[12],2);
                            separate+=Math.Pow(x-f.Separate[12],2);
                            body+=Math.Pow(x-p.Products.Change(a,2)*p.Products.Change(a,5),2);
                            direct+=Math.Pow(x-p.PairContext.JointChange(a,12),2);
                        }
                        m.Observe(cue,0,t,.7,1,default(OutcomeForecast),p,a,b);
                    }
                    if(!m.Valid()||m.Tone!=0||m.Activation!=0)throw new Exception("Unexpected affect");
                    if(layout!=0)continue;
                    // Four smaller changes, no model update between probes.
                    foreach(int first in new[]{-1,1})foreach(int second in new[]{-1,1}){
                        double desired=.09*first*.09*second;
                        var p=m.Body.Predict(first==second?SoundCue:FaceCue);
                        if(Math.Sign(p.Coupling.Strongest)==Math.Sign(desired)&&
                            Math.Abs(p.Coupling.Joint[12]/desired-4)<1e-10)probes++;
                    }
                    if(run==0)CouplingStoreChecks(m);
                }
                Console.WriteLine("    Coupled {0} · shown {1}/{2} · joint {3:G5} · separate {4:G5} · body {5:G5} · direct {6:G5}",
                    layout,shown,count,joint/count,separate/count,body/count,direct/count);
                if(layout>=3&&(direct/count>1e-12||layout!=4&&body/count<1e-4))
                    throw new Exception("Missing context explanation");
                if(layout==0)Check(probes==64&&joint/count<1e-20&&separate/count>1e-4,
                    "64 yeni örnekte ilişkinin yönü korunuyor ama tahmin edilen çarpım dört kat büyük");
                Check(singles==0&&shown==(layout==0?count:0),
                    new[]{"Yorgunluk ve stresin tek tek yönleri belirsizken birlikte değişimleri öğreniliyor",
                        "Her iki duyumu da izleyen ortak değişim birine mal edilmiyor",
                        "Bağımsız değişimler duyuma bağlı bir ilişki gibi gösterilmiyor",
                        "Başlangıçtaki susuzluk tek başına ilişkiyi açıklıyorsa duyum öne çıkarılmıyor",
                        "İki ayrı yönü açıklayan başlangıç düzeyleri de hesaba katılıyor",
                        "İki başlangıç düzeyinin çarpımı ilişkiyi açıklayabiliyor"}[layout]);
            }
            CouplingCreditChecks();
        }

        static void CouplingTraceChecks(){
            string history=null;
            foreach(int hz in new[]{10,80}){
                var c=new SensoryCircuit();var b=Fresh();
                int seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                int shown=0;
                for(int n=0;n<128;n++){
                    var trace=new SensoryTrace();
                    double start=n*5;
                    int cue=n%2==0?SoundCue:FaceCue;
                    b.Stress=b.Fatigue=Math.Sqrt(.5);
                    for(int i=0;i<=3*hz;i++){
                        double time=start+i/(double)hz;
                        for(int copy=0;copy<(hz==10?1:4);copy++)trace.Sample(c,time,i==hz?1<<cue:0,1);
                        if(i==2*hz){
                            string line=CareReading.BodyCouplingLine(trace.BodyExpectation(time));
                            string relation=cue==SoundCue?"aynı yönde":"zıt yönlerde";
                            if(n>=64&&line.Contains(relation)&&line.Contains("İkisi "+relation))shown++;
                            trace.Prepare(time,.7);trace.Selected(2,time,b);
                        }
                    }
                    int sign=n%4<2?1:-1;
                    b.Stress=Math.Sqrt(.5-.18*sign);b.Fatigue=Math.Sqrt(.5-.18*sign*(cue==SoundCue?1:-1));
                    trace.Outcome(c,2,start+3,0,1,0,b);
                    trace.Outcome(c,2,start+3,1,1,1,b);
                    if(trace.BodyExpectation(start+3)!=null)throw new Exception("Stale coupling");
                }
                string text=BodyXml(c.Affect.Body);
                if(history!=null&&history!=text)throw new Exception("Frame-dependent coupling");
                history=text;
                if(!c.Valid()||shown!=64||c.Affect.Episodes!=128||b.Seed!=seed||b.Mind.Intention!=decision||
                    b.Action!=action||b.Target!=goal||c.Consequences.Any(x=>x!=0))
                    throw new Exception("Lost coupling or changed decision");
            }
            Check(true,"10 ve 80 Hz’de beden ilişkileri aynı kalıyor, yinelenen kare ve sonuçlar belleği çoğaltmıyor");
        }

        static void CouplingStoreChecks(AffectiveMemory m){
            var doc=XDocument.Parse(BodyXml(m.Body));
            var old=new AffectiveMemory{Episodes=m.Episodes};
            doc.Descendants("Coupling").Remove();doc.Descendants("PairContext").Remove();
            using(var reader=doc.CreateReader())
                old.Body=(BodyOutcomes)new XmlSerializer(typeof(BodyOutcomes)).Deserialize(reader);
            var p=old.Body.Predict(SoundCue);
            if(!old.Valid()||p.Coupling!=null||CareReading.BodyCouplingLine(p)!="")
                throw new Exception("Inferred pairing from older marginals");
            old.Observe(SoundCue,0,320,.7,1,default(OutcomeForecast),p,new double[7],new double[7]);
            Check(old.Valid()&&old.Body.Paths.Single(x=>x.Cue==SoundCue).Coupling.Events==1&&
                old.Body.Predict(SoundCue).Coupling==null,"Eski kayıttan ortak değişim uydurulmuyor");
            var row=m.Body.Paths[0].Coupling;
            double saved=row.Second[12];row.Second[12]=0;
            if(m.Valid())throw new Exception("Missing pair dispersion");
            row.Second[12]=saved;
            var prior=m.Body.Predict(SoundCue);
            double value=prior.PairContext.JointChange(new double[7],12);
            var a=new double[7];var b=new double[7];a[2]=a[5]=Math.Sqrt(.5);
            for(int k=0;k<200;k++){
                int cue=k%2==0?SoundCue:FaceCue,one=k%4<2?1:-1;
                int two=cue==SoundCue?-one:one;
                b[2]=Math.Sqrt(.5-.18*one);b[5]=Math.Sqrt(.5-.18*two);
                var f=m.Body.Predict(cue);
                m.Observe(cue,0,320+k,.7,1,default(OutcomeForecast),f,a,b);
            }
            Check(m.Valid()&&prior.PairContext.JointChange(new double[7],12)==value&&prior.Coupling.Strongest>0&&
                m.Body.Predict(SoundCue).Coupling.Strongest<0,
                "İlişki tersine döndüğünde bellek uyum sağlıyor, eski tahmin değişmiyor");
            Check(prior.Coupling.Frequency.Majority(12)==1&&
                m.Body.Predict(SoundCue).Coupling.Frequency.Majority(12)==-1,
                "Sık görülen yön de deneyimle tersine dönüyor, önceki tahmin sabit kalıyor");
        }

        static void CouplingCreditChecks(){
            var m=new AffectiveMemory();var rng=new Random(57109);
            var a=new double[7];var b=new double[7];
            double mass=0,square=0,product=0,sum=0,weight=0;
            for(int t=0;t<160;t++){
                int cue=t%2==0?FaceCue:SoundCue;
                double credit=.1+.9*rng.NextDouble();
                for(int i=0;i<7;i++){a[i]=rng.NextDouble();b[i]=rng.NextDouble();}
                var p=m.Body==null?null:m.Body.Predict(cue);
                if(cue==SoundCue){
                    double x=(a[2]*a[2]-b[2]*b[2])*(a[5]*a[5]-b[5]*b[5]);
                    double rate=.19*credit;
                    mass=(1-rate)*mass+rate;square=(1-rate)*(1-rate)*square+rate*rate;
                    product=(1-rate)*product+rate*x;
                    if(p!=null&&p.Coupling!=null){
                        var f=p.Coupling;
                        double best=new[]{0,f.Other[12],f.Separate[12],p.PairContext.JointChange(a,12),
                            p.Products.Change(a,2)*p.Products.Change(a,5)}.Min(v=>Math.Pow(x-v,2));
                        sum=.95*sum+credit*(best-Math.Pow(x-f.Joint[12],2))/4;
                        weight=.95*weight+credit;
                    }
                }
                m.Observe(cue,0,t,credit,1,default(OutcomeForecast),p,a,b);
            }
            var row=m.Body.Paths.Single(x=>x.Cue==SoundCue).Coupling;
            Check(m.Valid()&&NearToe(row.Mass,mass)&&NearToe(row.Squares,square)&&NearToe(row.Together[12],product)&&
                NearToe(row.Scores[12].Advantage,sum)&&NearToe(row.Scores[12].Checks,weight),
                "Birlikte değişim hesabı ve beş karşılaştırmanın ağırlıklı hata farkı bağımsız toplamlarla uyuşuyor");
        }
    }
}
