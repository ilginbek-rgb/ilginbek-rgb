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
                    rows.Add(new[]{(double)spacing,gap,w[9],w[10]});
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
            var trace=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            // Drive the same single pad at a constant load. Independently
            // accumulate the last 250 actual arrivals and comparison spikes.
            var source=new PlantarAfferents.Cell();
            var terminal=new PlantarAfferents.Synapse();
            var relay=new PlantarAfferents.Cell();
            var weights=new double[1001];var spikes=new int[1001];
            load[0]=.8;
            trace.Observe(0,load);
            bool exact=true,silent=true;
            for(int t=1;t<=1000;t++){
                weights[t]=terminal.Advance(source.StepCurrent(4.8));
                spikes[t]=relay.StepCurrent(terminal.WeightedConductance)?1:0;
                if(t%25!=0)continue;
                trace.Observe(t*.001,load);
                var result=trace.ReleaseAt(t*.001,0,0);
                if(t<250){exact&=!result.HasValue;continue;}
                var p=result.Value;int n=0,fired=0;double sum=0;
                for(int i=t-249;i<=t;i++){
                    sum+=weights[i];if(weights[i]>0)n++;fired+=spikes[i];
                }
                var blank=trace.ReleaseAt(t*.001,1,0).Value;
                exact&=n>0&&p.Arrivals==n&&Near(p.Mean.Value,sum/n)&&p.RelayPulses==fired;
                silent&=blank.Arrivals==0&&blank.Mean==null&&blank.RelayPulses==0;
            }
            Check(exact&&silent&&trace.ReleaseAt(1,0,0).Value.RelayPulses!=trace.Pulses(0,0),
                "250 ms halka penceresi her atımı bir kez sayıyor, sessiz ayağın ortalaması yok");
            var twin=new PlantarAfferents();var pair=(double[])load.Clone();pair[1]=.8;
            for(int i=0;i<=40;i++)twin.Observe(i*.025,pair);
            var pairWindow=twin.ReleaseAt(1,0,0).Value;
            var steady=trace.ReleaseAt(1,0,0).Value;
            Check(pairWindow.Arrivals==2*steady.Arrivals&&Near(pairWindow.Mean.Value,steady.Mean.Value),
                "Aynı parmağın iki ayrı yüzeyi eşzamanlı atım gönderdiğinde biri diğerinin iletimini azaltmıyor");
            for(int i=0;i<5;i++)trace.Observe(1,load);
            var repeat=trace.ReleaseAt(1,0,0).Value;
            Check(repeat.Arrivals==steady.Arrivals&&repeat.Sum==steady.Sum&&repeat.RelayPulses==steady.RelayPulses&&
                !trace.ReleaseAt(1.126,0,0).HasValue,"Tekrarlanan ölçüm sinapsı tüketmiyor, süresi geçen ölçüm görünmüyor");
            trace.Observe(2,load);
            trace.Observe(2.125,load);trace.Observe(2.25,load);
            var first=trace.ReleaseAt(2.25,0,0).Value;
            var other=new PlantarAfferents();
            for(int i=0;i<=10;i++)other.Observe(i*.025,load);
            var rebuilt=other.ReleaseAt(.25,0,0).Value;
            Check(first.Sum==rebuilt.Sum&&first.Arrivals==rebuilt.Arrivals&&first.RelayPulses==rebuilt.RelayPulses,
                "Ölçüm arası açılınca durum temizleniyor ve eşit yükte örnek sıklığı sonucu değiştirmiyor");
        }
    }
}
