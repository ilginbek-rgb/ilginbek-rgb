using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Constant loading of one digit. Keep the four reporting windows
        // distinct: a count at one phase can alias a different load later.
        static double[][] PlantarRange(){
            var rows=new List<double[]>();
            for(int i=0;i<=20;i++){
                var a=new PlantarAfferents();
                var input=new double[PlantarAfferents.Pads];
                for(int j=0;j<3;j++)input[j]=i/20.0;
                for(int t=0;t<=40;t++){
                    a.Observe(t/20.0,input);
                    if(t<25||t%5!=0)continue;
                    rows.Add(new double[]{input[0],50*t,a.Pulses(0,PlantarAfferents.Sensitive),
                        a.Pulses(0,0),a.Pulses(0,PlantarAfferents.Resistant)});
                    for(int c=0;c<PlantarAfferents.Channels;c++)
                        if(a.Pulses(1,c)!=0)throw new Exception("Opposite foot");
                    if(a.Pulses(0,1)!=0||a.Pulses(0,2)!=0)throw new Exception("False change");
                }
            }
            return rows.ToArray();
        }
        static void PlantarRangeChecks(){
            var rows=PlantarRange();
            var windows=rows.GroupBy(x=>x[1]).ToArray();
            Check(rows.Length==84&&windows.Length==4&&windows.All(w=>w.Count()==21&&
                w.Select(r=>Tuple.Create(r[2],r[3],r[4])).Distinct().Count()>=18&&
                w.Select(r=>r[3]).Distinct().Count()<=11),
                "Üç ayrı eşik, dört zaman penceresinin her birinde daha fazla sabit yükü ayırıyor");
            Check(rows.Where(r=>r[0]==0).All(r=>r[2]+r[3]+r[4]==0)&&
                rows.Where(r=>r[0]==.05).All(r=>r[2]>0&&r[3]+r[4]==0)&&
                rows.Where(r=>r[0]==.4).All(r=>r[2]>0&&r[3]>0&&r[4]==0),
                "Hafif yük düşük eşiği aşıyor, sıfırda üç sürekli iletim de sessiz");
            Check(windows.All(w=>w.Single(r=>r[0]==.7)[4]<w.Single(r=>r[0]==.9)[4])&&
                rows.Single(r=>r[0]==1&&r[1]==1250)[3]==42,
                "Yüksek eşik, eski yanıtın düzleştiği aralıkta farklı bir sinyal taşıyor");
            // Four successive windows of the same load may differ by phase.
            var example=windows[0].Where(r=>r[0]==.10||r[0]==.15).ToArray();
            Check(example.Length==2&&example[0].Skip(2).SequenceEqual(example[1].Skip(2)),
                "İki ayrı yük aynı üçlü izi bırakabilir, bu değerler kuvvet ölçümü değildir");

            var a=new PlantarAfferents();
            var input=new double[PlantarAfferents.Pads];
            foreach(int k in new[]{PlantarAfferents.Sensitive,PlantarAfferents.Resistant}){
                for(int p=0;p<input.Length;p++){
                    a.Clear();
                    input[p]=1;
                    a.Observe(0,input);a.Observe(.125,input);a.Observe(.25,input);
                    int foot=p/GripMemory.Pads;
                    if(a.Pulses(foot,k)<=0||a.Pulses(1-foot,k)!=0||a.Transmission(p,k)<=0)
                        throw new Exception("Missing or crossed channel");
                    for(int other=0;other<input.Length;other++)
                        if(other!=p&&a.Transmission(other,k)!=0)throw new Exception("Pad crossover");
                    int previous=a.Pulses(foot,k);
                    input[p]=0;
                    a.Observe(.25,input);
                    if(a.ElapsedMs!=250||a.Pulses(foot,k)!=previous)throw new Exception("Duplicate sample");
                    a.Observe(.376,input);
                    if(a.Ready(.376)||a.Transmission(p,k)!=0||a.Pulses(foot,k)!=0)
                        throw new Exception("History escaped reset");
                }
            }
            Check(a.ElapsedMs==0&&a.Pulses(1,PlantarAfferents.Resistant)==0,"24 yastığın iki ek kanalında zaman tekrarı, yalıtım ve kesinti sınandı");
            for(int i=0;i<3;i++)input[i]=.8;
            a.Clear();a.Observe(0,input);
            for(int i=1;i<=5;i++)a.Observe(i/20.0,input);
            bool before=a.Pulses(0,PlantarAfferents.Resistant)>0;
            Array.Clear(input,0,input.Length);
            for(int i=6;i<=17;i++)a.Observe(i/20.0,input);
            Check(before&&a.Ready(.85)&&a.Pulses(0,PlantarAfferents.Sensitive)==0&&
                a.Pulses(0,PlantarAfferents.Resistant)==0,"Yük kalkınca iki yeni eşik grubunun eski atımları da pencereden çıkıyor");
        }
    }
}
