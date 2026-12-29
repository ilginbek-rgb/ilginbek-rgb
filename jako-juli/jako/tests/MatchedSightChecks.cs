using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Hold the detector outcomes fixed across the last three series.
        // Only the pairing with two artificial sound identifiers changes.
        static double?[][] MatchedSightRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<5;series++){
                var m=new SightForecast();
                string cycle=series==0?"XY":series==1?"XYYX":"XXXYXYYY";
                for(int i=0;i<80;i++){
                    bool hit=cycle[i%cycle.Length]=='X';
                    bool inverted=series==3&&i%16>=8||series==4&&i>=40;
                    int key=(hit^inverted)?1:2;
                    long n=m.MatchedCount;
                    double with=n*m.WithKeyError,without=n*m.WithoutKeyError;
                    SightExample(m,-key,20+i*15,hit);
                    if(m.MatchedCount<n||m.MatchedCount>n+1||m.MatchedCount>m.PairCompared)
                        throw new Exception("Unmatched sight history");
                    rows.Add(new double?[]{series,i+1,key,hit?1:0,
                        n==m.MatchedCount?(double?)null:m.MatchedCount*m.WithKeyError-with,
                        n==m.MatchedCount?(double?)null:m.MatchedCount*m.WithoutKeyError-without});
                }
            }
            return rows.ToArray();
        }
        static void MatchedSightChecks(){
            var rows=MatchedSightRows();
            int[] counts={0,0,70,68,70};
            for(int series=0;series<5;series++){
                // Independent explicit queues, keyed by the previous two
                // labels and the observed key. The pooled queue is rebuilt.
                var past=new Queue<int>[4,2];
                for(int j=0;j<4;j++)for(int k=0;k<2;k++)past[j,k]=new Queue<int>();
                int context=0,scored=0;
                for(int i=0;i<80;i++){
                    var row=rows[80*series+i];
                    int key=(int)row[2]-1,hit=(int)row[3];
                    var mine=past[context,key];var other=past[context,1-key];
                    bool valid=mine.Count!=0&&other.Count!=0;
                    if(row[4].HasValue!=valid||row[5].HasValue!=valid)
                        throw new Exception("Sight eligibility "+series+"/"+i);
                    if(valid){
                        int a=1;foreach(int sample in mine)a+=sample;
                        int b=a;foreach(int sample in other)b+=sample;
                        double first=a/(2.0+mine.Count)-hit;
                        double second=b/(2.0+mine.Count+other.Count)-hit;
                        if(!Near(first*first,row[4].Value)||!Near(second*second,row[5].Value))
                            throw new Exception("Sight history "+series+"/"+i);
                        scored++;
                    }
                    if(i>=2){mine.Enqueue(hit);if(mine.Count>4)mine.Dequeue();}
                    context=(2*context+hit)%4;
                }
                Check(scored==counts[series],"Aynı iki sonuçtan sonraki ses karşılaştırması ayrı kuyruk hesabıyla eşleşiyor, dizi "+(series+1));
            }
            Func<int,int,int,int,double> mean=(series,start,n,method)=>{
                double sum=0;
                for(int i=0;i<n;i++)sum+=rows[series*80+start+i][method].Value;
                return sum/n;
            };
            Check(Near(mean(2,64,16,4),1.0/36)&&Near(mean(2,64,16,5),.25)&&
                Near(mean(3,64,16,4),.25)&&Near(mean(3,64,16,5),.25),
                "Sabit ve dengelenmiş ses eşleşmelerinin aynı görsel geçmişteki hataları ayrılıyor");
            Check(Near(mean(4,40,16,4),41.0/72)&&Near(mean(4,40,16,5),.305)&&
                Near(mean(4,64,16,4),5.0/72)&&Near(mean(4,64,16,5),111.0/400),
                "Bağ tersine döndüğünde eski bağlantı önce zarar veriyor, yeni örnekler eski ağırlığı azaltıyor");
            var model=new SightForecast();
            for(int i=0;i<40;i++){
                bool hit="XXXYXYYY"[i%8]=='X';
                SightExample(model,hit?-1:-2,20+i*15,hit);
            }
            long before=model.MatchedCount;
            model.Interrupt();
            SightExample(model,-1,700,true);SightExample(model,-1,720,true);
            bool gap=model.MatchedCount==before;
            SightExample(model,-1,740,true);
            Check(gap&&model.MatchedCount==before+1,
                "Kesintinin ötesinden iki sonuç taşınmıyor, aynı bağlam yeniden oluşunca geçmiş korunuyor");
            model.Start(-1,759,760,760,760,new[]{41});
            model.Frame(762,OneClass(),false);model.Frame(764,OneClass(),false);model.Frame(766,NoClass,false);
            SightExample(model,-1,780,true);SightExample(model,-2,800,false);
            Check(model.MatchedCount==before+1,"Başlangıçta görünen nesne sonraki iki sonuçlu karşılaştırmaya sızmıyor");
            model.Clear();
            for(int i=0;i<8;i++){
                bool hit="XXXYXYYY"[i]=='X';
                SightExample(model,hit?-1:-2,20+i*15,hit);
            }
            Check(model.MatchedCount==0&&model.WithKeyError==0&&model.WithoutKeyError==0,
                "Oturum sıfırlandığında her iki sesin bağlama göre tuttuğu sonuçlar siliniyor");
        }
    }
}
