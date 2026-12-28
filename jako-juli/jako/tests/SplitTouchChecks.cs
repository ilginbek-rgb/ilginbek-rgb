using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        // Every receptor sees the same cursor path. The two controls only
        // differ in which surface intersects it. No new input is generated
        // when measuring the learned response.
        static void SplitTouchSample(TouchSense[] traces,double at,double x,ContactSite site,int part,double gap=0){
            for(int k=0;k<traces.Length;k++){
                bool include=k==0||k==part;
                traces[k].Sample(new Point(x,0),100,include?gap:1,include?site:ContactSite.None,at);
            }
        }
        static TouchSense[] SplitReceptors(){
            return new[]{new TouchSense(),new TouchSense(),new TouchSense()};
        }
        static double MissingResponse(SensoryTrace seq,TouchSense[] traces,double now){
            double raw=Math.Max(traces[1].Salience(now),traces[2].Salience(now));
            if(!Near(traces[0].Salience(now),raw))throw new Exception("Fiziksel girişler farklı");
            double expected=Math.Max(seq.Salience(0,traces[1],now),seq.Salience(0,traces[2],now));
            double measured=seq.Salience(0,traces[0],now);
            if(measured>expected+1e-9)
                throw new Exception("Duyumlar birleştirilince fazladan güç kazanıldı");
            return expected-measured;
        }
        static void SplitBodyChecks(){
            int tested=0,missing=0,beakMissing=0,beakReduced=0,same=0,control=0;
            double loss=0,peak=0;
            for(int source=0;source<NearCue;source++){
                var net=new SensoryCircuit();
                for(int i=0;i<60;i++)CueTrial(net,-1,source,40);
                foreach(double gap in new[]{.025,.05,.075})
                foreach(double speed in new[]{.45,.8,1.2,1.6,2.4,3.0})
                for(int site=0;site<NearCue;site++){
                    var seq=CueTrial(net,-1,source,40);var sensors=SplitReceptors();
                    var local=(ContactSite)(source+1);
                    SplitTouchSample(sensors,1.95,0,ContactSite.None,0,1);
                    SplitTouchSample(sensors,2,30,local,1);
                    SplitTouchSample(sensors,2.25,30,local,1);
                    double now=2.25+gap;
                    SplitTouchSample(sensors,now,30+speed*gap*100,(ContactSite)(site+1),2);
                    var touch=sensors[0];
                    seq.Sample(net,now,touch.Activity,1);
                    double value=seq.Salience(0,touch,now);
                    if(site==source){
                        // Both peaks are from the predicted receptor.
                        double ratio=seq.Salience(0,sensors[1],now)/sensors[1].Pressure(now);
                        if(ratio<.65&&Near(value,ratio*touch.Pressure(now)))same++;
                        continue;
                    }
                    double delta=MissingResponse(seq,sensors,now);
                    if(delta>1e-8){
                        missing++;loss+=delta;peak=Math.Max(peak,delta);
                        if(source==BeakCue)beakMissing++;
                    }
                    if(source==BeakCue&&value<touch.Salience(now))beakReduced++;
                    if(Near(seq.Salience(.91,touch,now),Math.Max(.91,value))&&
                        Near(new SensoryTrace().Salience(0,touch,now),touch.Salience(now)))control++;
                    tested++;
                }
            }
            Console.WriteLine("    Temas · kayıp {0}/{1}, gaga {2}/108, korunan azalma {3}, aynı {4}, ayrı ses {5}, en büyük {6:F6}, ortalama {7:F6}",
                missing,tested,beakMissing,beakReduced,same,control,peak,loss/tested);
            Check(tested==756&&missing==0&&control==tested&&beakReduced==102,
                "Yedi bölgenin sıralı çiftlerinde yalnız beklenen duyum zayıflıyor, ayrı temas ve ses korunuyor");
            Check(same==126,"Aynı bölgedeki ikinci tepe alışmayı atlamıyor veya iki kez zayıflamıyor");
        }
        static SensoryTrace LearnedApproach(){
            var net=new SensoryCircuit();SensoryTrace seq=null;
            for(int i=0;i<60;i++){
                seq=new SensoryTrace();
                for(int j=0;j<=90;j++)
                    seq.Sample(net,j/40.0,j==60?1<<SoundCue:j==80?1<<NearCue:0,1);
            }
            return seq;
        }
        static void SplitApproachChecks(){
            var near=LearnedApproach();
            int total=0,missed=0,less=0;
            foreach(int site in Enumerable.Range(0,NearCue)){
                var net=new SensoryCircuit();SensoryTrace contact=null;
                for(int i=0;i<60;i++)contact=CueTrial(net,-1,site,40);
                foreach(double lag in new[]{.2,.4,.6,.8,1,1.2,1.4,1.6,1.8,2})
                foreach(double speed in new[]{.4,1.2,2.4}){
                    var traces=SplitReceptors();double at=2.25-lag,x=speed*5;
                    SplitTouchSample(traces,at-.05,0,ContactSite.None,0,1);
                    SplitTouchSample(traces,at,x,(ContactSite)(site+1),1);
                    for(double t=at+.2;t<2.19;t+=.2)SplitTouchSample(traces,t,x,ContactSite.None,0,1);
                    SplitTouchSample(traces,2.2,x,ContactSite.None,0,1);
                    SplitTouchSample(traces,2.25,x+25,ContactSite.None,2,.05);
                    foreach(var seq in new[]{near,contact}){
                        if(MissingResponse(seq,traces,2.25)>1e-8)missed++;
                        if(seq.Salience(0,traces[0],2.25)<traces[0].Salience(2.25))less++;
                        total++;
                    }
                }
            }
            Console.WriteLine("    Yaklaşma · kayıp {0}/{1}, beklenen azalma {2}",missed,total,less);
            Check(total==420&&missed==0&&less==210,
                "Yaklaşma ve temas farklı sürelerde sönerken baskın olan değişse de biri diğerini zayıflatmıyor");
        }
        // Compare a changing sequence with seven independent receptors.
        // Omit approach cues here so there is a closed-form reference for
        // every expected channel at each timestamp.
        static void SplitTraceChecks(){
            var random=new Random(18349);
            var regions=Enumerable.Range(0,NearCue).Select(i=>new TouchSense()).ToArray();
            var combined=new TouchSense();
            int checkedPeaks=0;double error=0,t=100;
            for(int i=0;i<2048;i++){
                t+=.008+random.NextDouble()*.08;
                int selected=random.Next(-1,NearCue);
                var p=new Point(random.Next(100),random.Next(100));
                combined.Sample(p,100,selected<0?1:0,(ContactSite)(selected+1),t);
                for(int k=0;k<regions.Length;k++)
                    regions[k].Sample(p,100,k==selected?0:1,k==selected?(ContactSite)(k+1):ContactSite.None,t);
                double raw=combined.Pressure(t);
                int site=combined.Strongest,mask=combined.Activity;
                double read=t+random.NextDouble()*.2,familiarity=random.NextDouble();
                for(int predicted=0;predicted<SensoryCircuit.Channels;predicted++){
                    double expected=0;
                    for(int k=0;k<regions.Length;k++)
                        expected=Math.Max(expected,regions[k].Pressure(read)*(k==predicted?1-.55*familiarity:1));
                    double measured=combined.Salience(read,predicted,familiarity);
                    error=Math.Max(error,Math.Abs(measured-expected));checkedPeaks++;
                }
                combined.Sample(new Point(),100,0,ContactSite.Head,t);
                if(raw!=combined.Pressure(t)||site!=combined.Strongest||mask!=combined.Activity||
                    combined.Salience(t-.001,site,1)!=0)
                    throw new Exception("Ön okuma, yinelenen zaman veya geri tarih ham duyuyu bozdu");
            }
            Check(checkedPeaks==20480&&error<1e-10,
                "20.480 ara okuma bağımsız bölgelerle uyuşuyor ve ham basınca dokunmuyor");
            int cleared=0;
            foreach(int mode in new[]{0,1,2,3}){
                var s=new TouchSense();s.Sample(new Point(),100,1,ContactSite.None,1);
                for(int i=1;i<=7;i++)s.Sample(new Point(30*i,0),100,0,(ContactSite)i,1+.02*i);
                if(s.Pressure(1.15)<.5)throw new Exception("Deneyde temas yok");
                if(mode==0)s.Clear();
                else s.Sample(new Point(),mode==1?0:100,0,ContactSite.Beak,mode==2?.95:2);
                if(s.Pressure(2)==0&&s.Activity==0&&s.Strongest<0&&
                    Enumerable.Range(0,10).All(k=>s.Salience(2,k,1)==0))cleared++;
            }
            Check(cleared==4,"Temizleme, geçersiz boyut, geri giden saat ve kesinti bütün bölge izlerini kapatıyor");
        }
        static void SplitSoundChecks(){
            var net=new SensoryCircuit();SensoryTrace seq=null;
            for(int i=0;i<60;i++)seq=CueTrial(net,-1,SoundCue,40);
            var before=SensoryWeights(net);
            var quiet=new TouchSense();double attenuated=seq.Salience(1,quiet,2.25);
            int valid=0;
            for(int i=0;i<NearCue;i++){
                var touch=new TouchSense();
                touch.Sample(new Point(),100,1,ContactSite.None,2.2);
                touch.Sample(new Point(30,0),100,0,(ContactSite)(i+1),2.25);
                double expected=Math.Max(attenuated,touch.Pressure(2.25));
                if(Near(seq.Salience(1,touch,2.25),expected))valid++;
            }
            Check(attenuated<.6&&valid==7&&before.SequenceEqual(SensoryWeights(net)),
                "Beklenen ses kendi gücünü kaybederken hiçbir temas zayıflamıyor ve ölçüm bağlantı yazmıyor");
        }
        static void SplitTouchChecks(){
            SplitBodyChecks();
            SplitApproachChecks();
            SplitTraceChecks();
            SplitSoundChecks();
        }
    }
}
