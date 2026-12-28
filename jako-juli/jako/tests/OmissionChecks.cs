using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Control and observation share everything through the exact
        // deadline. Between the last two samples, some changes may be
        // before it, others after it, including changes on a different cue.
        static double MissedLink(int cue,double start,int prior,int later,double gap,bool changeRate,
            bool atDeadline,bool earlier,bool interrupt,out int trials){
            int next=(cue+1)%SensoryCircuit.Channels,other=(cue+2)%SensoryCircuit.Channels;
            var c=new SensoryCircuit();var s=new SensoryTrace();
            int context=earlier?other:-1;
            c.Update(context,cue,new SensoryPulse(next,.5),1);
            for(int i=0;i<9;i++)c.Affect.Observe(cue,.75,start-10+i,1,.8);
            s.Sample(c,start-.6,0,1);
            s.Sample(c,start-.45,earlier?1<<other:0,1);
            s.Sample(c,start-.2,0,1);
            s.Sample(c,start,1<<cue,1);
            for(int i=1;i<=24;i++)s.Sample(c,start+i*.2,0,1);
            double deadline=start+5;
            for(int i=0;i<prior;i++)
                c.Affect.Observe(i%2==0?cue:other,-1.1,deadline-.12+i*.04,.8,.95);
            if(atDeadline){
                c.Affect.Observe(cue,-.65,deadline,.7,.8);
                s.Sample(c,deadline,0,1);
            }
            for(int i=0;i<later;i++){
                int k=i%2==0?other:cue;
                c.Affect.Observe(k,i%3==0?-1.25:1.4,deadline+gap*(i+1)/(later+1),.93,1);
            }
            if(interrupt)s.OwnVoice(deadline+gap*.8);
            s.Sample(c,deadline+gap,0,changeRate?.45:1);
            s.Sample(c,deadline+gap,0,1.8);
            s.Sample(c,deadline+gap+.15,0,1);
            var row=c.Find(context,cue);trials=row.Trials;
            if(c.Affect.Episodes!=9+prior+later+(atDeadline?1:0)||!c.Valid())throw new Exception("Sonuç kaydı değişti");
            return row.Weights[next];
        }
        // Compare every backward query with a separate forward-only history.
        // Equal timestamps include all updates accepted at that instant.
        static void GainHistoryChecks(){
            double error=0;int cases=0;
            foreach(double start in new[]{10.0,320004.25,2209032000}){
                var m=new AffectiveMemory();
                var reference=new double[16,10];
                for(int j=0;j<16;j++){
                    double at=start+.025*j;
                    for(int i=0;i<3;i++){
                        int channel=(j*7+i*5)%10;
                        m.Observe(channel,Math.Sin(3*j+.5*i),at,.4+i*.25,.9);
                    }
                    for(int k=0;k<10;k++)reference[j,k]=m.Gain(k,at);
                }
                var state=m.Mean.Concat(m.Second).Concat(m.Evidence).ToArray();
                for(int j=15;j>=0;j--)for(int k=0;k<10;k++){
                    error=Math.Max(error,Math.Abs(reference[j,k]-m.Gain(k,start+.025*j)));cases++;
                }
                if(m.Episodes!=48||!state.SequenceEqual(m.Mean.Concat(m.Second).Concat(m.Evidence)))
                    throw new Exception("Geçmişe bakış öğrenilmiş değerleri değiştirdi");
                m.Observe(1,-.25,start+.9,.8,1);
                if(m.Gain(1,start+.375)!=1)throw new Exception("Kopuk kayıttan geriye tahmin yapıldı");
            }
            Console.WriteLine("    Geçmiş · {0} okuma, en büyük fark {1:E3}",cases,error);
            Check(cases==480&&error<1e-12,"On duyuda zaman sırası ve aynı anı paylaşan sonuçlar ileri hesapla uyuşuyor");
        }
        static void OmissionPersistence(){
            var m=new AffectiveMemory();
            m.Observe(HeadCue,.9,200,.8,1);m.Observe(SoundCue,-.9,200.1,.7,1);
            var xml=new System.Xml.Serialization.XmlSerializer(typeof(AffectiveMemory));
            AffectiveMemory copy;
            using(var stream=new System.IO.MemoryStream()){
                xml.Serialize(stream,m);stream.Position=0;
                copy=(AffectiveMemory)xml.Deserialize(stream);
            }
            Check(copy.Valid()&&copy.Episodes==2&&Near(copy.Gain(HeadCue,200.2),m.Gain(HeadCue,200.2))&&
                !Near(m.Gain(HeadCue,200),1)&&copy.Gain(HeadCue,200)==1,
                "Kayıt yalnız öğrenilmiş durumu koruyor, bitmemiş kısa zaman aralığını taşımıyor");
        }
        static void OmissionEdges(){
            int skipped=0,retained=0,expired=0;
            foreach(int channel in Enumerable.Range(0,10))foreach(double origin in new[]{12.1,86400.05,2209032000.0})
            foreach(double offset in new[]{-.000001,0,.000001}){
                var c=new SensoryCircuit();var s=new SensoryTrace();
                int target=(channel+1)%10;
                s.Sample(c,origin-.2,0,1);s.Sample(c,origin,1<<channel,1);
                for(int i=1;i<=24;i++)s.Sample(c,origin+.2*i,0,1);
                c.Affect.Observe(channel,.95,origin+4.98,.7,1);
                s.Sample(c,origin+5+offset,1<<target,1);
                c.Affect.Observe(channel,-1,origin+5.02,.8,1);
                s.Sample(c,origin+5.15,0,1);
                var path=c.Find(-1,channel);
                if(path!=null&&path.Trials==1){
                    if(offset<=0&&path.Weights[target+10]>0)retained++;
                    if(offset>0&&path.Weights.Sum()==0)expired++;
                }
                var gap=new SensoryTrace();var empty=new SensoryCircuit();
                gap.Sample(empty,origin-.2,0,1);gap.Sample(empty,origin,1<<channel,1);
                for(int i=1;i<=24;i++)gap.Sample(empty,origin+.2*i,0,1);
                gap.Sample(empty,origin+5.21,0,1);
                if(empty.Paths.Count==0)skipped++;
            }
            Check(retained==60&&expired==30&&skipped==90,
                "Sınırdaki gerçek başlangıç sessizlik sayılmıyor, geç başlangıç tek sönme ve uzun ara sıfır kanıt bırakıyor");
        }
        static void OmissionChecks(){
            GainHistoryChecks();
            OmissionPersistence();
            OmissionEdges();
            int count=0,lost=0,rate=0,missed=0,extra=0,priorLost=0;
            double largest=0;
            for(int cue=0;cue<SensoryCircuit.Channels;cue++)
            foreach(double start in new[]{20.0,88001.15,2209032000})
            foreach(int prior in new[]{0,1,3})foreach(int later in new[]{1,4})
            foreach(bool exact in new[]{false,true})foreach(bool pair in new[]{false,true})
            foreach(double gap in new[]{.02,.1,.2}){
                int n;
                double reference=MissedLink(cue,start,prior,0,gap,false,exact,pair,false,out n);
                if(n!=2)extra++;
                double after=MissedLink(cue,start,prior,later,gap,false,exact,pair,false,out n);
                if(n!=2)extra++;
                double varied=MissedLink(cue,start,prior,later,gap,true,exact,pair,false,out n);
                if(n!=2)extra++;
                double delta=Math.Abs(after-reference);
                if(delta>1e-10)lost++;
                largest=Math.Max(largest,delta);
                if(!Near(after,varied))rate++;
                double old=MissedLink(cue,start,0,0,gap,false,false,pair,false,out n);
                if((prior>0||exact)&&Near(old,reference))priorLost++;
                double ended=MissedLink(cue,start,prior,later,gap,false,exact,pair,true,out n);
                if(n!=1||!Near(ended,.17))missed++;
                count++;
            }
            Console.WriteLine("    Sessizlik · {0} dizi, geç etki {1}, hız {2}, önceki kayıp {3}, kopuk {4}, ek {5}, en büyük fark {6:F8}",
                count,lost,rate,priorLost,missed,extra,largest);
            Check(count==2160&&lost==0&&rate==0&&priorLost==0&&missed==0&&extra==0,
                "Beş saniyede tamamlanan gözlemin öğrenme gücü sonraki beden verisi veya ölçüm hızından etkilenmiyor");
        }
    }
}
