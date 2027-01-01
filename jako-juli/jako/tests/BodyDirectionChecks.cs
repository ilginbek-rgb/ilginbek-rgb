using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void BodyDirectionChecks(){
            DirectionSumChecks();
            // Same initial states and random draws across conditions.
            // The common small changes and occasional large ones can
            // disagree on the relationship between fatigue and stress.
            foreach(double large in new[]{.125,.25,.5,.75,.875,0}){
                bool flat=large==0;
                int all=0,shown=0,both=0,oldHit=0,newHit=0,opposed=0;
                double specific=0,pooled=0;
                for(int run=0;run<16;run++){
                    var m=new AffectiveMemory();var rng=new Random(543607+run);
                    var a=new double[7];var b=new double[7];
                    a[2]=a[5]=Math.Sqrt(.5);
                    for(int i=0;i<320;i++){
                        int sign=rng.Next(2)==0?1:-1,cue=sign==1?SoundCue:FaceCue;
                        bool big=rng.NextDouble()<(flat?.25:large);
                        int first=2*rng.Next(2)-1;
                        double d=big?.18:.02;
                        int next=big?sign:flat&&sign==1?0:-sign;
                        b[2]=Math.Sqrt(.5-d*first);b[5]=Math.Sqrt(.5-d*first*next);
                        var p=m.Body==null?null:m.Body.Predict(cue);
                        if(i>=100&&(!flat||sign==1)){
                            var pair=p.Coupling;var f=pair.Frequency;
                            all++;specific+=f.Cue[12].Loss(next);pooled+=f.Pooled[12].Loss(next);
                            if(pair.First>=0){
                                shown++;
                                if(pair.First!=2||pair.Second!=5||Math.Sign(pair.Strongest)!=sign)
                                    throw new Exception("Different magnitude pattern");
                                var guess=f.Majority(12);
                                string line=CareReading.BodyCouplingLine(p);
                                if(guess.HasValue){
                                    both++;
                                    if(sign==next)oldHit++;
                                    if(guess.Value==next)newHit++;
                                    if(guess.Value!=sign)opposed++;
                                    string expected=guess==0?"En az biri değişmedi":guess>0?"İkisi aynı yönde":"İkisi zıt yönlerde";
                                    if(!line.Contains(expected))throw new Exception("Misleading frequency");
                                }else if(!line.Contains("Sıklık açısından"))
                                    throw new Exception("Unsupported majority");
                            }
                        }
                        m.Observe(cue,0,i,big?1:.08,1,default(OutcomeForecast),p,a,b);
                    }
                    if(!m.Valid()||m.Tone!=0||m.Activation!=0)throw new Exception("Changed affect");
                }
                Console.WriteLine("    Direction {0} · n={1} weighted={2} both={3} disagree={4} correct={5}/{6} · cue={7:F6} pool={8:F6}",
                    flat?"unchanged":large.ToString(),all,shown,both,opposed,oldHit,newHit,specific/all,pooled/all);
                if(large==.5){
                    if(both>all/20||Math.Abs(specific-pooled)>.01*all)throw new Exception("Weak control");
                }else if(both==0||specific>=pooled||large<.5&&(newHit<=oldHit||opposed==0))
                    throw new Exception("Lost distinction between frequency and magnitude");
            }
            Check(true,"Stres ve yorgunlukta sık rastlanan küçük değişimler, seyrek büyük değişimler ve sabit kalan ölçümler ayrılıyor");
        }

        static void DirectionSumChecks(){
            var m=new AffectiveMemory();var rng=new Random(78021);
            var a=new double[7];var b=new double[7];
            var history=new[]{new List<int>(),new List<int>()};
            var gaps=new List<double>();
            for(int t=0;t<150;t++){
                int id=t%2,cue=id==0?SoundCue:FaceCue;
                for(int i=0;i<7;i++){a[i]=rng.Next(3)*.5;b[i]=rng.Next(3)*.5;}
                int observed=Math.Sign(a[5]-b[5])*Math.Sign(a[2]-b[2]);
                var p=m.Body==null?null:m.Body.Predict(cue);
                if(id==0&&p!=null&&p.Coupling!=null){
                    // Sum each cue's raw votes independently in reverse.
                    var counts=new[]{.5,.5,.5};
                    double[] loss=new double[2];
                    var f=p.Coupling.Frequency;
                    for(int j=0;j<2;j++){
                        var h=history[j];
                        for(int i=0;i<h.Count;i++)counts[1+h[i]]+=Math.Pow(.95,h.Count-i-1);
                        var dist=j==0?f.Cue[12]:f.Pooled[12];
                        double[] values={dist.Opposite,dist.Still,dist.Same};
                        for(int k=0;k<3;k++){
                            double q=counts[k]/counts.Sum();
                            if(!NearToe(q,values[k]))throw new Exception("Inconsistent vote");
                            loss[j]+=.5*Math.Pow(q-(k==observed+1?1:0),2);
                        }
                    }
                    gaps.Add(Math.Min(1.0/3,loss[1])-loss[0]);
                }
                m.Observe(cue,0,t,.1+.9*rng.NextDouble(),1,default(OutcomeForecast),p,a,b);
                history[id].Add(observed);
            }
            var r=m.Body.Paths[0].Coupling.Directions;
            double total=0,square=0;
            for(int i=0;i<gaps.Count;i++){
                double w=Math.Pow(.95,gaps.Count-i-1);
                total+=w*gaps[i];square+=w*gaps[i]*gaps[i];
            }
            Check(m.Valid()&&r.Forecasts==gaps.Count&&r.Events==75&&
                NearToe(total,r.Advantage[12])&&NearToe(square,r.Second[12]),
                "Üç sonuç olasılığı, iki karşılaştırma ve hata farkları geçmişten doğrudan hesapla uyuşuyor");

            var doc=XDocument.Parse(BodyXml(m.Body));
            var serializer=new XmlSerializer(typeof(BodyOutcomes));
            BodyOutcomes copy;
            using(var reader=doc.CreateReader())copy=(BodyOutcomes)serializer.Deserialize(reader);
            if(!copy.Valid(m.Episodes)||BodyXml(copy)!=BodyXml(m.Body))throw new Exception("Direction recovery");
            doc.Descendants("Coupling").Elements("Directions").Remove();
            using(var reader=doc.CreateReader())copy=(BodyOutcomes)serializer.Deserialize(reader);
            var old=new AffectiveMemory{Body=copy,Episodes=m.Episodes};
            var onset=copy.Predict(SoundCue);
            if(!old.Valid()||onset.Coupling.Frequency!=null)throw new Exception("Invented votes");
            old.Observe(SoundCue,0,151,1,1,default(OutcomeForecast),onset,a,b);
            if(!old.Valid()||copy.Paths[0].Coupling.Directions.Events!=1||
                copy.Predict(SoundCue).Coupling.Frequency!=null)throw new Exception("Missing reference history");
            var impossible=new BodyDirections{Events=1};
            impossible.Same[0]=impossible.Same[1]=impossible.Opposite[2]=1;
            if(impossible.Valid(1))throw new Exception("Impossible three-way relationship");
            var tiny=new BodyDirections();var level=new double[7];
            level[2]=level[5]=1e-200;
            tiny.Learn(null,level,new double[7]);
            if(!tiny.Valid(1)||tiny.Same[12]!=1||tiny.Opposite[12]!=0)
                throw new Exception("Two tiny changes treated as still");
            r.Opposite[0]=double.NaN;
            Check(!m.Valid(),"Kayıt geri okunuyor, eski ölçümlerden sıklık türetilmiyor ve çelişkili üçlüler reddediliyor");
        }
    }
}
