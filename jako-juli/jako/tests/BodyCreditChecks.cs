using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void BodyCreditChecks(){
            string history=null;
            foreach(int hz in new[]{10,20,40,80}){
                var c=new SensoryCircuit();var b=Fresh();
                var errors=new List<double>();var weights=new List<double>();
                int seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                for(int n=0;n<64;n++){
                    var trace=new SensoryTrace();
                    int cue=n%2==0?SoundCue:FaceCue;
                    int lag=1+n%5,delay=1+n%4;
                    double start=n*12,salience=(n%7)/6.0;
                    b.Stress=Math.Sqrt(.5);
                    BodyPrediction issued=null;
                    for(int i=0;i<=(1+lag+delay)*hz;i++){
                        double now=start+i/(double)hz;
                        for(int k=0;k<(hz==10?1:4);k++)trace.Sample(c,now,i==hz?1<<cue:0,1);
                        if(i==(1+lag)*hz){
                            issued=trace.BodyExpectation(now);
                            trace.Prepare(now,salience);trace.Selected(2,now,b);
                        }
                    }
                    double change=n%9==0?0:cue==SoundCue?.15:-.15;
                    b.Stress=Math.Sqrt(.5-change);
                    double at=start+1+lag+delay;
                    trace.Outcome(c,2,at,double.NaN,.6+n%3*.4,0,b);
                    trace.Outcome(c,2,at,1,1,1,b);
                    if(issued==null||cue!=SoundCue)continue;
                    double a=change-issued.Specific[5],z=change-issued.Other[5];
                    errors.Add((Math.Min(change*change,z*z)-a*a)/4);
                    weights.Add((.35+.65*salience)*Math.Exp(-lag/3.0-delay/30.0));
                    // Batch recomputation from the original observations.
                    double total=0,squares=0,gap=0,second=0;
                    for(int i=0;i<errors.Count;i++){
                        double w=weights[i]*Math.Pow(.95,errors.Count-1-i);
                        total+=w;squares+=w*w;gap+=w*errors[i];second+=w*errors[i]*errors[i];
                    }
                    var score=c.Affect.Body.Paths.Single(p=>p.Cue==cue).ByCredit[5];
                    if(Math.Abs(score.Checks-total)>1e-10||Math.Abs(score.WeightSquares-squares)>1e-10||
                        Math.Abs(score.Advantage-gap)>1e-10||Math.Abs(score.GapSecond-second)>1e-10)
                        throw new Exception("Temporal credit or squared weight mismatch");
                }
                string text=BodyXml(c.Affect.Body);
                if(history!=null&&history!=text)throw new Exception("Learning changed on replay");
                history=text;
                if(errors.Count<20||!c.Valid()||c.Affect.Episodes!=64||c.Affect.Tone!=0||c.Affect.Activation!=0||
                    b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=action||b.Target!=goal||c.Consequences.Any(x=>x!=0))
                    throw new Exception("Unexpected action or repeated credit");
            }
            Check(true,"Duyusal başlangıç ve sonuç süreleri bağımsız ağırlık hesabını veriyor, 10–80 Hz ve yinelenen karelerde kayıt aynı");
            var example=new BodyPrediction{Trusted=1|2|32,CreditTested=1|2|32,CreditSupported=2|32};
            example.Specific[0]=.02;example.Specific[1]=.15;example.Specific[5]=-.1;
            string display=CareReading.BodyExpectationLine(example);
            example.CreditSupported=2;
            Check(!display.Contains("belirsiz")&&!display.Contains("açlık")&&
                CareReading.BodyExpectationLine(example).EndsWith("belirsiz · stres."),
                "Belirsizlik yalnız gösterilen ve süre ağırlığıyla desteklenmeyen ihtiyaca ekleniyor");
            CreditContrastChecks();
        }

        static void CreditContrastChecks(){
            // Same cues, initial levels and changes in both arrangements.
            // Each block has one unchanged outcome and one high-credit event.
            foreach(double low in new[]{.08,.12,.25,1})foreach(int shift in new[]{0,1}){
                int shown=0,supported=0,moved=0,matched=0;
                for(int run=0;run<16;run++){
                    var rng=new Random(93482+run);int offset=0;
                    var m=new AffectiveMemory();var before=new double[7];var after=new double[7];before[5]=Math.Sqrt(.5);
                    for(int i=0;i<640;i++){
                        int k=i/2;bool face=i%2==0;int cue=face?FaceCue:SoundCue;
                        if(i%16==0)offset=rng.Next(8);
                        var p=m.Body==null?null:m.Body.Predict(cue);
                        double credit=k%8==(offset+shift)%8?1:low;
                        double value=(face?1:-1)*(k%8==offset?0:.15);
                        if(p!=null&&k>=100&&(p.Trusted&32)!=0){
                            bool stronger=(p.CreditSupported&32)!=0;
                            string line=CareReading.BodyExpectationLine(p);
                            if((p.CreditTested&32)==0||!line.Contains(face?"stres azalabilir":"stres artabilir")||
                                line.Contains("katkısı belirsiz")==stronger)throw new Exception("Missing forecast qualification");
                            shown++;
                            bool hit=Math.Sign(p.Specific[5])==Math.Sign(value);
                            if(hit)moved++;
                            if(stronger){supported++;if(hit)matched++;}
                        }
                        after[5]=Math.Sqrt(.5-value);
                        m.Observe(cue,0,i,credit,1,default(OutcomeForecast),p,before,after);
                    }
                    if(!m.Valid()||m.Tone!=0||m.Activation!=0)throw new Exception("Body credit state");
                    if(run==0&&low==1&&shift==0)LegacyCreditChecks(m);
                }
                Console.WriteLine("    Credit {0} · shift {1} · shown {2} · supported {3} · all hits {4} · supported hits {5}",
                    low,shift,shown,supported,moved,matched);
                // A sensitivity result is a poor selector here. Turning it into a
                // gate would discard most correct ordinary forecasts.
                if(shift==0&&low==.08)Check(moved*5>4*shown&&supported>0&&matched*2<supported,
                    "En yüksek ağırlık değişimsiz olayla çakıştığında ek ölçü doğru yönleri de dışarıda bırakabiliyor");
                Check(shown>0&&supported<=shown&&(shift==1||low==1?supported==shown:supported<shown),
                    "Süre ve dikkat ağırlığının yön tahminine katkısı ayrı kalıyor · "+low+" / "+shift);
            }
        }

        static void LegacyCreditChecks(AffectiveMemory source){
            var doc=XDocument.Parse(BodyXml(source.Body));
            doc.Descendants("ByCredit").Remove();
            var m=new AffectiveMemory{Episodes=source.Episodes};
            using(var reader=doc.CreateReader())m.Body=(BodyOutcomes)new XmlSerializer(typeof(BodyOutcomes)).Deserialize(reader);
            var prior=m.Body.Predict(FaceCue);
            if(!m.Valid()||prior.Trusted!=32||prior.CreditTested!=0||prior.CreditSupported!=0)
                throw new Exception("Unobserved credit history");
            var a=new double[7];var b=new double[7];a[5]=Math.Sqrt(.5);b[5]=Math.Sqrt(.35);
            for(int i=0;i<4;i++){
                var p=m.Body.Predict(FaceCue);
                if((p.CreditTested!=0)!=(i>=3))throw new Exception("Premature weighted evidence");
                m.Observe(FaceCue,0,i,.7,1,default(OutcomeForecast),p,a,b);
            }
            Check(m.Valid()&&prior.CreditTested==0&&m.Body.Predict(FaceCue).CreditSupported==32,
                "Eski tahmin korunuyor, süre ağırlığı yalnız sonraki olaylardan öğreniliyor");
            var row=m.Body.Paths.Single(p=>p.Cue==FaceCue);
            var score=row.ByCredit[5];double keep=score.Checks;
            score.Checks=row.Scores[5].Checks+1;
            if(m.Valid())throw new Exception("Excess credit");
            score.Checks=keep;score.WeightSquares=double.NaN;
            Check(!m.Valid(),"Fazla veya sayısal olmayan kanıt kayıt doğrulamasından geçmiyor");
        }
    }
}
