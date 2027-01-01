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
            BodyOrderChecks();
            BodyProductFitChecks(directions:true);
            DirectionTransferChecks();
            DirectionContextChecks();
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
                                    bool qualified=f.Initial!=null&&(f.BeyondStart&(1<<12))!=0;
                                    if(!line.Contains(qualified?expected:"başlangıçtaki beden durumuna"))throw new Exception("Misleading frequency");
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

        static void DirectionTransferChecks(){
            // Hunger and thirst vary independently. Only the product of
            // their deviations from the centre predicts the relationship.
            var x=new double[7];var y=new double[7];
            var fit=new BodyDirectionContext();
            for(int i=0;i<160;i++){
                int left=(i&1)==0?1:-1,right=(i&2)==0?1:-1;
                x[0]=y[0]=Math.Sqrt(.5+.18*left);
                x[1]=y[1]=Math.Sqrt(.5+.18*right);
                x[5]=x[2]=.5;y[5]=.5+.1*left;y[2]=.5+.1*right;
                fit.Learn(x,y,.05);
            }
            var frozen=fit.Freeze();
            double correct=0,reversed=0;
            foreach(int left in new[]{-1,1})foreach(int right in new[]{-1,1}){
                x[0]=Math.Sqrt(.5+.1*left);x[1]=Math.Sqrt(.5+.1*right);
                var p=frozen.Direction(x,12);
                double expected=.5+.5*left*right*.1*.1/(.18*.18);
                if(Math.Abs(p.Same-expected)>1e-6||Math.Abs(p.Opposite-(1-expected))>1e-6||
                    p.Still>1e-6||frozen.Direction(x,0).Still<.999999)
                    throw new Exception("Unseen starting levels");
                correct+=p.Loss(left*right);reversed+=p.Loss(-left*right);
            }
            var original=frozen.Direction(x,12);fit.Learn(x,x,.5);
            Check(fit.Valid()&&original.Same==frozen.Direction(x,12).Same&&
                fit.Freeze().Direction(x,12).Still>.5&&correct/4<.12&&reversed/4>.42,
                "Dört yeni başlangıçta değişim yönü korununca ve tersine dönünce aynı tahmin farklı hata veriyor");
            Console.WriteLine("    Direction transfer · same {0:F6} reversed {1:F6}",correct/4,reversed/4);
        }

        static void DirectionContextChecks(){
            // The rare large change tracks the cue in every layout.
            // The common small change tracks the cue, a single starting
            // level, or an interaction of two starting levels.
            for(int layout=0;layout<3;layout++){
                int n=0,shown=0,retained=0,correct=0;
                double own=0,other=0;
                for(int run=0;run<16;run++){
                    var m=new AffectiveMemory();var rng=new Random(811861+run);
                    var a=new double[7];var b=new double[7];
                    for(int t=0;t<320;t++){
                        int sign=2*rng.Next(2)-1,cue=sign==1?SoundCue:FaceCue;
                        int state=2*rng.Next(2)-1,one=2*rng.Next(2)-1,u=2*rng.Next(2)-1;
                        bool large=rng.NextDouble()<.2;
                        int relation=large?sign:layout==0?-sign:-state;
                        double d=large?.18:.02;
                        a[2]=a[5]=Math.Sqrt(.5);
                        a[0]=b[0]=Math.Sqrt(.5+.18*(layout==2?u:0));
                        a[1]=b[1]=Math.Sqrt(.5+.18*(layout==2?u*state:state));
                        b[2]=Math.Sqrt(.5-d*one);b[5]=Math.Sqrt(.5-d*one*relation);
                        var p=m.Body==null?null:m.Body.Predict(cue);
                        if(t>=100){
                            n++;
                            var f=p.Coupling.Frequency;
                            own+=f.Cue[12].Loss(relation);other+=f.Initial.Direction(a,12).Loss(relation);
                            var guess=f.Majority(12);
                            if(p.Coupling.First==2&&p.Coupling.Second==5&&guess.HasValue){
                                shown++;
                                bool supported=(f.BeyondStart&(1<<12))!=0;
                                if(CareReading.BodyCouplingLine(p).Contains("Yakın geçmişte")!=supported)
                                    throw new Exception("Direction qualifier missing");
                                if(supported){retained++;if(guess.Value==relation)correct++;}
                            }
                        }
                        m.Observe(cue,0,t,large?1:.08,1,default(OutcomeForecast),p,a,b);
                    }
                    if(!m.Valid()||m.Tone!=0||m.Activation!=0)throw new Exception("Changed emotional state");
                }
                Console.WriteLine("    Initial {0} · n {1} shown {2} retained {3} hits {4} cue {5:F6} state {6:F6}",
                    layout,n,shown,retained,correct,own/n,other/n);
                Check(shown>0&&(layout==0?own<other&&retained>.7*shown&&correct>.6*retained:
                    own>other&&retained<.05*shown),"Yön sıklığı beden durumundan ayrı sınanıyor · "+layout);
            }
        }

        static void DirectionSumChecks(){
            var m=new AffectiveMemory();var rng=new Random(78021);
            var a=new double[7];var b=new double[7];
            var history=new[]{new List<int>(),new List<int>()};
            var gaps=new List<double>();var state=new List<double>();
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
                    if(f.Initial!=null)state.Add(f.Initial.Direction(a,12).Loss(observed)-loss[0]);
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
            double sum=0,squares=0;
            for(int i=0;i<state.Count;i++){
                double w=Math.Pow(.95,state.Count-i-1);
                sum+=w*state[i];squares+=w*state[i]*state[i];
            }
            Check(r.ContextChecks==state.Count&&state.Count>50&&NearToe(sum,r.ContextAdvantage[12])&&
                NearToe(squares,r.ContextSecond[12]),"Başlangıç düzeyi karşılaştırması yalnız önceden dondurulan tahminleri kullanıyor");

            var doc=XDocument.Parse(BodyXml(m.Body));
            var serializer=new XmlSerializer(typeof(BodyOutcomes));
            BodyOutcomes copy;
            using(var reader=doc.CreateReader())copy=(BodyOutcomes)serializer.Deserialize(reader);
            if(!copy.Valid(m.Episodes)||BodyXml(copy)!=BodyXml(m.Body))throw new Exception("Direction recovery");
            var missing=copy.PairContext.Frequency;copy.PairContext.Frequency=null;
            if(copy.Valid(m.Episodes))throw new Exception("Context score without its model");
            copy.PairContext.Frequency=missing;
            missing.Mean[28]=.123;
            if(copy.Valid(m.Episodes))throw new Exception("Invalid indicator moment");
            doc.Descendants("PairContext").Elements("Frequency").Remove();
            var rows=doc.Descendants("Coupling").Elements("Directions");
            rows.Attributes("ContextChecks").Remove();rows.Elements("ContextAdvantage").Remove();rows.Elements("ContextSecond").Remove();
            using(var reader=doc.CreateReader())copy=(BodyOutcomes)serializer.Deserialize(reader);
            var previous=new AffectiveMemory{Body=copy,Episodes=m.Episodes};
            var first=copy.Predict(SoundCue);
            var retained=copy.Paths[0].Coupling.Directions;
            if(!previous.Valid()||retained.Events!=75||first.Coupling.Frequency.Initial!=null||
                first.Coupling.Frequency.BeyondStart!=0)throw new Exception("Invented starting states");
            previous.Observe(SoundCue,0,151,1,1,default(OutcomeForecast),first,a,b);
            Check(previous.Valid()&&retained.Events==76&&retained.ContextChecks==0&&NearToe(copy.PairContext.Frequency.Mass,.05),
                "Önceki yön belleği korunuyor. Başlangıç durumu karşılaştırması yeni örneklerle başlıyor");
            retained.ContextAdvantage[0]=.01;
            if(previous.Valid())throw new Exception("Fabricated comparison");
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
