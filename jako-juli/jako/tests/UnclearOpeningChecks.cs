using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // 0 empty, 1 present, 2 ambiguous. Camera timestamps and the
        // recognized word are unchanged when moving the delivery boundary.
        static double[][] UnclearOpeningRows(){
            var rows=new List<double[]>();
            var fields=new[]{NoClass,OneClass(),new[]{OneClass()[0].WithUnresolvedField()}};
            foreach(bool seed in new[]{true,false})
            for(int result=0;result<3;result++)
            for(int pattern=0;pattern<27;pattern++)
            for(int early=0;early<=3;early++){
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);
                if(seed){At(b,99.2);CameraView(b,NoClass);}
                var code=new[]{pattern%3,pattern/3%3,pattern/9};
                for(int j=0;j<=3;j++){
                    if(j==early){
                        At(b,100);
                        var episode=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                        s.Recognized(b,episode,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                    }
                    if(j==3)break;
                    double capture=99.4+.2*j;
                    double delivery=j<early?capture:100.1+.1*j;
                    At(b,delivery);CameraView(b,fields[code[j]],delivery-capture);
                }
                for(int j=1;j<=6;j++){
                    At(b,100+j);
                    bool on=result==0?j<=2:result==1&&(j==4||j==5);
                    CameraView(b,on?OneClass():NoClass);
                }
                if(m.Active||m.AwaitingOpening)throw new Exception("Stale opening");
                rows.Add(new[]{seed?1.0:0,result,code[0],code[1],code[2],early,m.Completed,
                    m.Trials(41),m.Hits(41),m.EarlyCount,m.LateCount,m.UncertainCount,m.Trials(42)});
            }
            return rows.ToArray();
        }

        static void UnclearOpeningChecks(){
            var rows=UnclearOpeningRows();
            int counted=0,hits=0,done=0;
            foreach(var r in rows){
                int complete=r[4]==2?0:1,eligible=r[4]==0?1:0;
                if(r[6]!=complete||r[7]!=eligible||r[8]!=(r[1]==2?0:eligible)||
                    r[9]!=(r[1]==0?eligible:0)||r[10]!=(r[1]==1?eligible:0)||r[11]!=0||r[12]!=complete)
                    throw new Exception("Opening field "+string.Join(",",r));
                done+=complete;counted+=eligible;hits+=(int)r[8];
            }
            Check(rows.Length==648&&done==432&&counted==216&&hits==144,
                "648 dizide son açılış görüntüsü belirleyici, belirsizlik ve boşluk ayrılıyor");
            var m=new SightForecast();
            m.Start(-1,99,99.7,100,99.2,new int[0]);
            m.Frame(99.4,NoClass,true);m.Frame(99.3,NoClass,false);
            bool pending=m.AwaitingOpening&&!m.Active;
            m.Frame(100.01,NoClass,false);m.Frame(102,OneClass(),false);
            m.Frame(104,OneClass(),false);m.Frame(106,NoClass,false);
            Check(pending&&!m.Active&&!m.AwaitingOpening&&m.Completed==0,
                "Eski kare veya tanıma sonrasındaki ilk açık görüntü eksik açılışın yerini tutmuyor");
            m.Start(-1,119,119.7,120,double.NegativeInfinity,null);
            m.Expire(122.499);pending=m.AwaitingOpening;
            m.Expire(122.5);m.Frame(120,NoClass,false);
            Check(pending&&!m.Active&&!m.AwaitingOpening,"İlk görüntünün bekleme süresi teslim sınırında bitiyor");
            m.Start(-1,139,139.7,140,130,new int[0]);
            bool stale=m.AwaitingOpening;
            m.Frame(139.9,NoClass,false);m.Frame(141,OneClass(),false);
            m.Frame(142,OneClass(),false);m.Frame(144,NoClass,false);m.Frame(146,NoClass,false);
            m.Start(-2,146.5,146.9,147,146,new int[0]);
            bool blocked=m.AwaitingOpening&&!m.Active;
            m.Frame(146.9,NoClass,false);m.Frame(148,NoClass,false);m.Frame(150,NoClass,false);m.Frame(153,NoClass,false);
            Check(stale&&blocked&&m.Completed==2&&m.Hits(41)==1&&m.Trials(41)==2,
                "Önceki pencereden kalan veya eski görüntü yalnız yeni ve zamanında çekilen kareyle yenileniyor");
            var b=Fresh();var s=b.Attention.Language;
            TrendWord(b,'x',true,20);At(b,100);
            var episode=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
            s.Recognized(b,episode,new List<HeardWord>{TimedSymbol('x',.1,.7)});
            var later=s.LaterObjects;pending=later.AwaitingOpening;
            s.NewCameraSeries(100);At(b,100.1);CameraView(b,NoClass,.2);
            Check(pending&&!later.AwaitingOpening&&!later.Active&&later.Completed==0,
                "Kamera dizisi değişince gecikmiş kare için ayrılan tahmin de kapanıyor");
            m.Clear();
            for(int i=0;i<32;i++){
                double t=200+i*15;int key=i%2==0?-1:-2;
                m.Start(key,t-1,t-.3,t,t-.7,null);
                m.Start(-3,t-.9,t-.1,t+.1,t-.5,new int[0]);
                m.Frame(t,NoClass,false);
                for(int j=1;j<=6;j++)m.Frame(t+j,i%2==0&&j<=2?OneClass():NoClass,false);
            }
            Check(m.Completed==32&&m.Scored==30&&m.Hits(41)==16&&m.Trials(41)==32&&m.WordError<m.PooledError,
                "Bekleyen sözcüğü ikinci ses değiştirmiyor ve puanlama eski kanıt üzerinden yapılıyor");
        }
    }
}
