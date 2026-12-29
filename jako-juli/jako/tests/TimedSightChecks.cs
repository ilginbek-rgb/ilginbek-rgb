using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // The class always occurs. Only its onset and the assignment of
        // identifiers change. A separate check omits the midpoint.
        static void TimedSight(SightForecast m,int word,double t,bool early,int hz){
            m.Start(word,t-1,t,t,t,new int[0]);
            var scene=OneClass();
            for(int i=1;i<=6*hz;i++){
                double dt=(double)i/hz;
                var frame=dt>=(early?2:4)&&dt<=5?scene:NoClass;
                m.Frame(t+dt,frame,false);
            }
        }
        static double?[][] TimedSightRows(){
            var rows=new List<double?[]>();
            // Every four-letter string occurs once across the cycle.
            const string cycle="XXXXYXXYYXYXYYYY";
            for(int series=0;series<3;series++){
                var m=new SightForecast();
                for(int i=0;i<128;i++){
                    bool early=cycle[i%16]=='X';
                    bool flip=series==1?(i/16)%2==1:series==2&&i>=64;
                    int key=(early^flip)?1:2;
                    long n=m.TimedCount;
                    double a=n*m.TimedWithKeyError,b=n*m.TimedWithoutKeyError;
                    TimedSight(m,-key,20+i*15,early,1);
                    if(m.Hits(41)!=i+1||m.Trials(41)!=i+1||m.EarlyCount+m.LateCount!=i+1||
                        m.UncertainCount!=0||m.TimedCount<n||m.TimedCount>n+1)
                        throw new Exception("Sight timing eligibility");
                    rows.Add(new double?[]{series,i+1,key,early?2:4,
                        n==m.TimedCount?(double?)null:m.TimedCount*m.TimedWithKeyError-a,
                        n==m.TimedCount?(double?)null:m.TimedCount*m.TimedWithoutKeyError-b});
                }
            }
            return rows.ToArray();
        }
        static void TimedSightChecks(){
            var rows=TimedSightRows();
            for(int series=0;series<3;series++){
                // Independent explicit lists. Cross-check every estimate
                // with four times as many frames per second as the export.
                var dense=new SightForecast();
                var past=new List<int>[4,2];
                for(int j=0;j<4;j++)for(int k=0;k<2;k++)past[j,k]=new List<int>();
                int previous=0,count=0;
                double keyLoss=0,poolLoss=0;
                for(int i=0;i<128;i++){
                    var row=rows[128*series+i];
                    int key=(int)row[2]-1,hit=row[3]==2?1:0;
                    var same=past[previous,key];var other=past[previous,1-key];
                    bool valid=same.Count>0&&other.Count>0;
                    if(row[4].HasValue!=valid||row[5].HasValue!=valid)throw new Exception("Timing subset "+i);
                    if(valid){
                        int n=1;foreach(int value in same)n+=value;
                        double a=n/(2.0+same.Count)-hit;
                        foreach(int value in other)n+=value;
                        double b=n/(2.0+same.Count+other.Count)-hit;
                        if(!Near(a*a,row[4].Value)||!Near(b*b,row[5].Value))throw new Exception("Timing score "+i);
                        count++;keyLoss+=a*a;poolLoss+=b*b;
                    }
                    if(i>=2){same.Add(hit);if(same.Count>4)same.RemoveAt(0);}
                    previous=(previous*2+hit)%4;
                    TimedSight(dense,-1-key,20+i*15,hit==1,4);
                    if(dense.TimedCount!=count||!Near(count*dense.TimedWithKeyError,keyLoss)||
                        !Near(count*dense.TimedWithoutKeyError,poolLoss))throw new Exception("Frame density "+i);
                }
                Check(count>100&&dense.EarlyCount==64&&dense.LateCount==64&&dense.Hits(41)==128,
                    "Aynı görünüm sayısında ilk görülme zamanının hatası 1 ve 4 Hz için eşit, dizi "+(series+1));
            }
            var m=new SightForecast();
            var scene=OneClass();
            m.Start(-1,19,20,20,20,new int[0]);
            m.Frame(23,scene,false);m.Frame(25,scene,false);m.Frame(26,NoClass,false);
            Check(m.EarlyCount==1&&m.LateCount==0,"Üçüncü saniyedeki ilk kare daha sonra doğrulansa da erken sayılıyor");
            m.Start(-2,39,40,40,40,new int[0]);
            m.Frame(43,NoClass,false);m.Frame(44,scene,false);m.Frame(46,scene,false);
            Check(m.LateCount==1,"Orta noktadaki yokluk geç görünümü destekliyor");
            m.Start(-2,59,60,60,60,new int[0]);
            m.Frame(62,NoClass,false);m.Frame(64,scene,false);m.Frame(66,scene,false);
            m.Start(-2,79,80,80,80,new int[0]);
            m.Frame(81,scene,false);m.Frame(83,NoClass,false);m.Frame(84,scene,false);m.Frame(86,scene,false);
            Check(m.Hits(41)==4&&m.UncertainCount==2&&m.EarlyCount==1&&m.LateCount==1,
                "Ortayı aşan boşluk ve tekil ilk görüntü zamanı belirsiz bırakıyor, sınıf doğrulaması korunuyor");
            m.Start(-1,99,100,100,100,new[]{41});
            m.Frame(101,scene,false);m.Frame(103,scene,false);m.Frame(106,NoClass,false);
            m.Start(-1,119,120,120,120,new int[0]);
            m.Frame(122,scene,false);m.Frame(122,scene,false);m.Frame(123,NoClass,false);m.Frame(126,NoClass,false);
            m.Start(-1,139,140,140,140,new int[0]);
            m.Frame(142,scene,false);m.Frame(144,scene,false);m.Frame(146,NoClass,true);
            Check(m.Hits(41)==4&&m.UncertainCount==2&&m.EarlyCount==1&&m.LateCount==1,
                "Başlangıçta görünen veya tek karede kalan sınıf ve kesilen deneme zaman verisi sağlamıyor");
            for(int i=0;i<48;i++){
                bool early="XXXXYXXYYXYXYYYY"[i%16]=='X';
                TimedSight(m,early?-1:-2,200+i*15,early,1);
            }
            foreach(int cause in new[]{0,1,2}){
                long n=m.TimedCount;
                double t=1000+cause*100;
                if(cause==0)m.Interrupt();
                if(cause==1)SightExample(m,-1,t,false);
                if(cause==2){
                    m.Start(-1,t-1,t,t,t,new int[0]);
                    m.Frame(t+2,NoClass,false);m.Frame(t+4,scene,false);m.Frame(t+6,scene,false);
                }
                TimedSight(m,-1,t+20,true,1);TimedSight(m,-1,t+40,true,1);
                if(m.TimedCount!=n)throw new Exception("Timing bridge "+cause);
                TimedSight(m,-2,t+60,false,1);
                Check(m.TimedCount==n+1,"Zaman karşılaştırmasında kesintiden sonra iki yeni sonuç bekleniyor, durum "+(cause+1));
            }
            m.Clear();
            TimedSight(m,-1,20,true,1);TimedSight(m,-1,40,true,1);TimedSight(m,-2,60,false,1);
            Check(m.EarlyCount==2&&m.LateCount==1&&m.UncertainCount==0&&m.TimedCount==0&&
                m.TimedWithKeyError==0&&m.TimedWithoutKeyError==0,"Oturumla birlikte zamanlama izleri ve puanlar da sıfırlanıyor");
        }
    }
}
