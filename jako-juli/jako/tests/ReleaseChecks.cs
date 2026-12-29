using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] PulseStrengths(int[] sent){
            var cell=new PlantarAfferents.Synapse();
            int emitted=0,arrived=0;
            var weights=new double[sent.Length];
            for(int t=0;t<=sent[sent.Length-1]+PlantarAfferents.DelayMs;t++){
                bool pulse=emitted<sent.Length&&sent[emitted]==t;
                if(pulse)emitted++;
                double w=cell.Advance(pulse);
                if(cell.WeightedConductance<0||cell.WeightedConductance>cell.Conductance+1e-12)
                    throw new Exception("Invalid weighted conductance");
                if(w==0)continue;
                if(t!=sent[arrived]+PlantarAfferents.DelayMs||!(w>0&&w<=1))
                    throw new Exception("Delivery time or weight");
                weights[arrived++]=w;
            }
            if(arrived!=sent.Length)throw new Exception("Lost arrival");
            return weights;
        }
        static double[][] ReleaseRows(){
            var rows=new List<double[]>();
            int group=0;
            foreach(var train in new[]{new[]{0,10,20,30,40,50},new[]{0,40,80,120,160,200},new[]{0,10,20,180,190,200}}){
                int[] sent=new int[7];train.CopyTo(sent,0);
                sent[6]=train[5]+250;
                var weights=PulseStrengths(sent);
                for(int i=0;i<sent.Length;i++)
                    rows.Add(new[]{(double)group,i+1,sent[i]+PlantarAfferents.DelayMs,weights[i]});
                group++;
            }
            return rows.ToArray();
        }
        static double[][] RecoveryRows(){
            var rows=new List<double[]>();
            foreach(int spacing in new[]{5,20}){
                int[] sent=new int[11];
                for(int i=0;i<10;i++)sent[i]=i*spacing;
                foreach(int gap in new[]{10,25,50,75,100,150,250,500}){
                    // Every delay gets a fresh copy. Probes cannot alter later probes.
                    sent[10]=sent[9]+gap;
                    var w=PulseStrengths(sent);
                    var alt=new PlantarAfferents.ActivityRecovery();
                    var control=new PlantarAfferents.ActivityRecovery();
                    double tenth=0,next=0;
                    for(int i=0;i<sent.Length;i++){
                        long at=sent[i]+PlantarAfferents.DelayMs;
                        if(Math.Abs(control.Receive(at,0)-w[i])>1e-12)throw new Exception("Zero gain");
                        next=alt.Receive(at,PlantarAfferents.ActivityRecovery.ExampleGain);
                        if(i==9)tenth=next;
                    }
                    rows.Add(new[]{(double)spacing,gap,w[9],w[10],tenth,next});
                }
            }
            return rows.ToArray();
        }
        static void ReleaseChecks(){
            var train=ReleaseRows();
            var sums=new double[]{3.852548044,4.836753720,4.676253027};
            var expected=new double[]{.970245596,.980027772,.975908029};
            for(int group=0;group<3;group++){
                double total=0,r=1;int start=group*7;
                for(int i=0;i<=6;i++){
                    var row=train[start+i];
                    if(i>0)r=1-(1-r*.75)*Math.Exp((train[start+i-1][2]-row[2])/80.0);
                    if(!Near(row[3],r))throw new Exception("Tick error");
                    if(i<6)total+=row[3];
                }
                Check(Math.Abs(total-sums[group])<1e-8&&Math.Abs(train[start+6][3]-expected[group])<1e-8,
                    "Altı atım ve 250 ms sonra bağımsız toparlanma hesabı, dizi "+(group+1));
            }
            var curve=RecoveryRows();bool ordered=true;
            for(int i=0;i<8;i++){
                var a=curve[i];var b=curve[i+8];
                ordered&=a[1]==b[1]&&a[2]<b[2]&&a[3]<b[3]&&
                    Near(b[3]-a[3],.75*(b[2]-a[2])*Math.Exp(-a[1]/80));
            }
            Check(ordered,"Tek zaman sabitli hesabın iki toparlanma eğrisi kesişmiyor");
            // Independent reference sums each past arrival, without maintaining an activity state.
            foreach(var row in curve){
                double predicted=1;int spacing=(int)row[0];
                for(int i=1;i<=10;i++){
                    int last=(i-1)*spacing;
                    double interval=i==10?row[1]:spacing,area=0;
                    for(int k=0;k<i;k++){
                        int age=last-k*spacing;
                        area+=40*(Math.Exp(-age/40.0)-Math.Exp(-(age+interval)/40.0));
                    }
                    predicted=1-(1-.75*predicted)*Math.Exp(-(interval+.25*area)/80);
                    if(i>=9&&Math.Abs(predicted-row[i-5])>1e-12)throw new Exception("Integrated history");
                }
            }
            Check(curve[2][5]<curve[10][5]&&curve[3][5]>curve[11][5]&&
                Math.Abs(curve[2][5]-.778211695121)<1e-10&&Math.Abs(curve[3][5]-.853333646655)<1e-10,
                "Örnek kazançta iki sıra 50 ve 75 ms arasında yer değiştiriyor, sıfırda sabit model korunuyor");
            var trace=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            // Drive the same single pad at a constant load. Independently
            // accumulate the last 250 actual arrivals and comparison spikes.
            var source=new PlantarAfferents.Cell();
            var terminal=new PlantarAfferents.Synapse();
            var relay=new PlantarAfferents.Cell();
            var weights=new double[1001];var spikes=new int[1001];
            var altWeights=new double[1001];var recent=new PlantarAfferents.ActivityRecovery();
            var altSpikes=new int[1001];double voltage=0;int ready=0;
            double twinVoltage=0;int twinReady=0,twinCount=0;
            // Direct convolution of all past arrivals, followed by a separate
            // membrane calculation. This does not read the running conductance.
            load[0]=.8;
            trace.Observe(0,load);
            bool exact=true,silent=true;
            for(int t=1;t<=1000;t++){
                weights[t]=terminal.Advance(source.StepCurrent(4.8));
                spikes[t]=relay.StepCurrent(terminal.WeightedConductance)?1:0;
                if(weights[t]>0)altWeights[t]=recent.Receive(t,PlantarAfferents.ActivityRecovery.ExampleGain);
                double drive=0;
                for(int j=1;j<=t;j++)if(altWeights[j]!=0)drive+=altWeights[j]*Math.Exp((j-t)/12.0);
                if(t>=ready){
                    voltage=drive+(voltage-drive)*Math.Exp(-.1);
                    if(voltage>=1){altSpikes[t]=1;voltage=0;ready=t+5;}
                }
                if(t>=twinReady){
                    twinVoltage=2*drive+(twinVoltage-2*drive)*Math.Exp(-.1);
                    if(twinVoltage>=1){if(t>750)twinCount++;twinVoltage=0;twinReady=t+5;}
                }
                if(t%25!=0)continue;
                trace.Observe(t*.001,load);
                var result=trace.ReleaseAt(t*.001,0,0);
                if(t<250){exact&=!result.HasValue;continue;}
                var p=result.Value;int n=0,fired=0,altFired=0;double sum=0,altSum=0;
                for(int i=t-249;i<=t;i++){
                    sum+=weights[i];altSum+=altWeights[i];if(weights[i]>0)n++;fired+=spikes[i];altFired+=altSpikes[i];
                }
                var blank=trace.ReleaseAt(t*.001,1,0).Value;
                exact&=n>0&&Near(p.ActivityMean.Value,altSum/n)&&p.Arrivals==n&&Near(p.Mean.Value,sum/n)&&p.RelayPulses==fired&&p.ActivityPulses==altFired;
                silent&=blank.ActivityMean==null&&blank.Arrivals==0&&blank.Mean==null&&blank.RelayPulses==0&&blank.ActivityPulses==0;
            }
            Check(exact&&silent&&trace.ReleaseAt(1,0,0).Value.RelayPulses!=trace.Pulses(0,0),
                "250 ms halka penceresi her atımı bir kez sayıyor, sessiz ayağın ortalaması yok");
            var twin=new PlantarAfferents();var pair=(double[])load.Clone();pair[1]=.8;
            for(int i=0;i<=40;i++)twin.Observe(i*.025,pair);
            var pairWindow=twin.ReleaseAt(1,0,0).Value;
            var steady=trace.ReleaseAt(1,0,0).Value;
            Console.WriteLine("    Tek yüzey {0} varış, {1} / {2} çıkış. İki yüzey {3} varış, {4} / {5} çıkış.",
                steady.Arrivals,steady.RelayPulses,steady.ActivityPulses,
                pairWindow.Arrivals,pairWindow.RelayPulses,pairWindow.ActivityPulses);
            Check(pairWindow.ActivityPulses==twinCount&&twinCount==18&&pairWindow.RelayPulses==0&&
                steady.RelayPulses==0&&steady.ActivityPulses==0,
                "Aynı parmağın iki girişini alan hücrede etkinliğe bağlı çıkış doğrudan toplamla eşleşiyor");
            var slower=new PlantarAfferents();
            for(int i=0;i<=10;i++)slower.Observe(i*.1,pair);
            var delayed=slower.ReleaseAt(1,0,0).Value;
            Check(delayed.ActivityPulses==pairWindow.ActivityPulses&&delayed.ActivitySum==pairWindow.ActivitySum&&
                delayed.RelayPulses==pairWindow.RelayPulses&&delayed.Arrivals==pairWindow.Arrivals,
                "Sabit yükte iki ayrı toparlanma modeli 10 ve 40 Hz örneklemede aynı sayıları veriyor");
            var separate=new PlantarAfferents();pair[1]=0;pair[3]=.8;
            for(int i=0;i<=10;i++)separate.Observe(i*.1,pair);
            var across=separate.ReleaseAt(1,0,0).Value;
            Check(across.Arrivals==pairWindow.Arrivals&&Near(across.ActivityMean.Value,pairWindow.ActivityMean.Value)&&
                across.ActivityPulses==2*steady.ActivityPulses&&across.RelayPulses==2*steady.RelayPulses,
                "İki parmağa dağılan aynı girişler birbirinin eşiğine eklenmiyor");
            Check(Near(pairWindow.ActivityMean.Value,steady.ActivityMean.Value)&&pairWindow.Arrivals==2*steady.Arrivals&&Near(pairWindow.Mean.Value,steady.Mean.Value),
                "Aynı parmağın iki ayrı yüzeyi eşzamanlı atım gönderdiğinde biri diğerinin iletimini azaltmıyor");
            for(int i=0;i<5;i++)trace.Observe(1,load);
            var repeat=trace.ReleaseAt(1,0,0).Value;
            Check(repeat.Arrivals==steady.Arrivals&&repeat.ActivitySum==steady.ActivitySum&&repeat.ActivityPulses==steady.ActivityPulses&&repeat.Sum==steady.Sum&&repeat.RelayPulses==steady.RelayPulses&&
                !trace.ReleaseAt(1.126,0,0).HasValue,"Tekrarlanan ölçüm sinapsı tüketmiyor, süresi geçen ölçüm görünmüyor");
            trace.Observe(2,load);
            trace.Observe(2.125,load);trace.Observe(2.25,load);
            var first=trace.ReleaseAt(2.25,0,0).Value;
            var other=new PlantarAfferents();
            for(int i=0;i<=10;i++)other.Observe(i*.025,load);
            var rebuilt=other.ReleaseAt(.25,0,0).Value;
            Check(first.ActivitySum==rebuilt.ActivitySum&&first.ActivityPulses==rebuilt.ActivityPulses&&first.Sum==rebuilt.Sum&&first.Arrivals==rebuilt.Arrivals&&first.RelayPulses==rebuilt.RelayPulses,
                "Ölçüm arası açılınca durum temizleniyor ve eşit yükte örnek sıklığı sonucu değiştirmiyor");
        }
    }
}
