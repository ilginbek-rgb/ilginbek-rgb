using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void ContextExceptionChecks(){
            int tested=0,failed=0;
            foreach(int width in new[]{1,8,16,32,64}){
                double initial=0,one=0,returning=0,reversed=0,min=1,max=0;int n=0;
                foreach(double rate in new[]{.7,1.0,1.25})foreach(int length in new[]{384,512,768})
                foreach(int first in new[]{FaceCue,SoundCue})foreach(string kind in new[]{"site","quiet","event","timing"})
                foreach(bool changed in new[]{false,true}){
                    var net=new SensoryCircuit();int other=first==FaceCue?SoundCue:FaceCue;
                    var before=new SensoryPulse(kind=="quiet"?-1:HeadCue,.45);
                    var opposite=new SensoryPulse(kind=="event"?-1:kind=="timing"?HeadCue:BeakCue,
                        kind=="timing"?2.1:.45);
                    for(int i=0;i<length;i++){
                        bool focus=i/width%2==0;
                        net.Update(focus?first:other,NearCue,focus?before:opposite,rate);
                    }
                    var pair=net.Find(first,NearCue);var untouched=net.Find(other,NearCue);
                    var saved=(double[])untouched.Weights.Clone();double confidence=untouched.Influence;
                    double prior=0,after=0;
                    var forecast=new double[2*SensoryCircuit.Channels];
                    for(int i=0;i<=16;i++){
                        net.Predict(first,NearCue,forecast);
                        double p=kind=="quiet"?1-forecast.Sum():before.Match(forecast);
                        if(i==0){prior=p;initial+=p;}
                        if(i==1){after=p;one+=p;min=Math.Min(min,p);if(p>=prior||p<.50)failed++;}
                        if(i==2&&!changed){returning+=p;if(p<=after)failed++;}
                        if(i==8&&changed){reversed+=p;max=Math.Max(max,p);}
                        if(i==16){if(changed?p>.12:p<.85)failed++;break;}
                        double old=pair.Influence;
                        net.Update(first,NearCue,changed||i==0?opposite:before,rate);
                        if(pair.RetainedSupport>old||!net.Valid())throw new Exception("Önceki güven kendi kendini güçlendirdi");
                    }
                    if(!saved.SequenceEqual(untouched.Weights)||untouched.Influence!=confidence||untouched.Trials!=length/2)
                        throw new Exception("Gözlenmeyen bağlamın kendi bağlantısı değişti");
                    n++;tested++;
                }
                Console.WriteLine("    {0} tekrar · önce {1:F3}, tek aykırı {2:F3}, dönüş {3:F3}, sekiz karşı kanıt {4:F3}, en düşük {5:F3}, en yüksek {6:F3}, hata {7}",
                    width,initial/n,one/n,2*returning/n,2*reversed/n,min,max,failed);
            }
            Check(tested==720&&failed==0,
                "720 geçmişte tek aykırı duyum beklentiyi azaltıyor, tekrarlanan değişim yönünü çevirebiliyor");
            PulseDispersionChecks();
        }

        static void PulseDispersionChecks(){
            var consistent=new SensoryCircuit();var variable=new SensoryCircuit();
            for(int i=0;i<240;i++){
                consistent.Update(FaceCue,NearCue,new SensoryPulse(HeadCue,1.25),1);
                variable.Update(FaceCue,NearCue,new SensoryPulse(HeadCue,i%2==0?.45:2.1),1);
            }
            var fixedTime=consistent.Find(FaceCue,NearCue);var split=variable.Find(FaceCue,NearCue);
            Check(Near(fixedTime.Dispersion(),0)&&split.Dispersion()>.48&&
                Near(fixedTime.MeanPulsePower,.5)&&split.MeanPulsePower==1,
                "Orta gecikmeli tek iz, erken ve geç uyarıların dönüşümlü gelmesinden ayrılıyor");

            var net=CueHistory(20,false,false);
            net.Update(FaceCue,NearCue,new SensoryPulse(BeakCue,1.25),1);
            var row=net.Find(FaceCue,NearCue);
            var codec=new XmlSerializer(typeof(SensoryCircuit));
            var writer=new StringWriter();codec.Serialize(writer,net);
            var copy=(SensoryCircuit)codec.Deserialize(new StringReader(writer.ToString()));
            bool restored=copy.Valid()&&row.RetainedSupport>0&&row.MeanPulsePower<1&&
                SensoryWeights(copy).SequenceEqual(SensoryWeights(net));
            var doc=XDocument.Parse(writer.ToString());
            doc.Descendants("RetainedSupport").Remove();doc.Descendants("MeanPulsePower").Remove();
            var legacy=(SensoryCircuit)codec.Deserialize(new StringReader(doc.ToString()));
            var old=legacy.Find(FaceCue,NearCue);
            row.MeanPulsePower=double.NaN;bool bad=!net.Valid();
            row.MeanPulsePower=1;row.RetainedSupport=double.PositiveInfinity;
            Check(restored&&legacy.Valid()&&old.MeanPulsePower==1&&old.RetainedSupport==0&&
                old.Weights.SequenceEqual(row.Weights)&&bad&&!net.Valid(),
                "Yeni güven kayıtta korunuyor, eski belleğe ilave güven atanmıyor ve sayısal bozulma reddediliyor");
        }
    }
}
