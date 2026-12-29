using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // The entire synthetic camera/word input path. All four delivery
        // orders have the same sound, decode time and image timestamps.
        static double[][] OpeningSightRows(){
            var rows=new List<double[]>();
            for(int result=0;result<3;result++)
            for(int pattern=0;pattern<8;pattern++)
            for(int early=0;early<=3;early++){
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);
                At(b,99.2);CameraView(b,NoClass);
                for(int j=0;j<=3;j++){
                    if(j==early){
                        At(b,100);
                        var episode=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                        s.Recognized(b,episode,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                        if(!m.Active)throw new Exception("Missing forecast");
                    }
                    if(j==3)break;
                    double capture=99.4+.2*j;
                    double delivery=j<early?capture:100.1+.1*j;
                    At(b,delivery);
                    CameraView(b,(pattern&(1<<j))!=0?OneClass():NoClass,delivery-capture);
                }
                // First possible confirmation is either early, late or absent.
                for(int j=1;j<=6;j++){
                    At(b,100+j);
                    bool on=result==0?j<=2:result==1&&(j==4||j==5);
                    CameraView(b,on?OneClass():NoClass);
                }
                if(m.Active||m.Completed!=1)throw new Exception("Incomplete window");
                rows.Add(new[]{(double)result,pattern,early,m.Trials(41),m.Hits(41),
                    m.EarlyCount,m.LateCount,m.UncertainCount,m.Trials(42)});
            }
            return rows.ToArray();
        }
        static void OpeningSightChecks(){
            var rows=OpeningSightRows();
            int included=0;
            foreach(var r in rows){
                int expected=((int)r[1]&4)==0?1:0;
                if(r[3]!=expected||r[4]!=(r[0]==2?0:expected)||r[5]!=(r[0]==0?expected:0)||
                    r[6]!=(r[0]==1?expected:0)||r[7]!=0||r[8]!=1)
                    throw new Exception("Opening state "+r[0]+"/"+r[1]+"/"+r[2]);
                included+=expected;
            }
            Check(rows.Length==96&&included==48,
                "96 teslim düzeninde tahmin aynı açılış görüntüsünü kullanıyor, erken ve geç sonuçlar karışmıyor");

            var direct=new SightForecast();var delayed=new SightForecast();
            for(int i=0;i<32;i++){
                double t=40+i*15;int key=-1-(i/2)%2;
                direct.Start(key,t-1,t-.3,t,t,new[]{42});
                delayed.Start(key,t-1,t-.3,t,t-.7,new[]{41});
                delayed.Frame(t-.5,OneClass(41),false);
                delayed.Frame(t,new[]{OneClass(42)[0],OneClass(42)[0]},false);
                delayed.Frame(t,OneClass(),false);
                delayed.Frame(t-.1,OneClass(),false);
                for(int j=1;j<=6;j++){
                    var items=(i%2==0?j<=2:j==4||j==5)?OneClass():NoClass;
                    direct.Frame(t+j,items,false);delayed.Frame(t+j,items,false);
                }
                if(direct.Hits(41)!=delayed.Hits(41)||delayed.Trials(42)!=0||
                    direct.Scored!=delayed.Scored||direct.WordError!=delayed.WordError||
                    direct.Compared!=delayed.Compared||direct.PairCompared!=delayed.PairCompared||
                    direct.MatchedCount!=delayed.MatchedCount||direct.TimedCount!=delayed.TimedCount||
                    direct.TimedWithKeyError!=delayed.TimedWithKeyError)
                    throw new Exception("History changed with delivery "+i);
            }
            // The first key repeats twice before the second key arrives.
            // Both alternatives have evidence starting at the fourth cue.
            Check(delayed.Trials(41)==32&&delayed.Scored==29&&delayed.MatchedCount>0&&delayed.TimedCount>0&&
                delayed.EarlyCount==16&&delayed.LateCount==16,
                "Açılıştan önce sınıf değişince yalnız son kare belirleyici, aynı veya eski damga geçmişi bozmuyor");
            delayed.Start(-1,599,599.7,600,599,new[]{41});
            delayed.Frame(599.2,NoClass,true);
            Check(!delayed.Active&&delayed.Completed==32,"Belirsiz alan açılışta boş görüntü olarak yorumlanmıyor");
        }
    }
}
