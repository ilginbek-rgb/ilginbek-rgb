using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly RoomItem[] NoClass=new RoomItem[0];
        static RoomItem[] OneClass(int kind=41){return new[]{new RoomItem{Class=kind,X=.15}};}
        static void SightExample(SightForecast model,int word,double time,bool present){
            model.Start(word,time-1,time,time,time,new int[0]);
            var scene=present?OneClass():NoClass;
            model.Frame(time+2,scene,false);
            model.Frame(time+4,scene,false);
            model.Frame(time+6,NoClass,false);
        }
        // Three prescribed sequences. The learner never sees a series name.
        static double?[][] SightForecastRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<3;series++){
                var m=new SightForecast();
                for(int i=0;i<40;i++){
                    int word=-1-i%2;
                    bool swap=series==1?i>=20:series==2&&(i/2)%2==1;
                    bool hit=(word==-1)^swap;
                    long before=m.Scored;
                    double pool=before*m.PooledError,own=before*m.WordError;
                    SightExample(m,word,20+15*i,hit);
                    if(m.Completed!=i+1||m.Trials(41)!=i+1||m.Scored!=Math.Max(0,i-1))
                        throw new Exception("Unexpected evidence count");
                    rows.Add(new double?[]{series,i+1,-word,hit?1:0,
                        m.Scored==before?(double?)null:m.Scored*m.PooledError-pool,
                        m.Scored==before?(double?)null:m.Scored*m.WordError-own});
                }
            }
            return rows.ToArray();
        }
        // Keep the original three paths reproducible. Change only the
        // order in the fourth. The fifth uses unequal counts and a third key.
        static double?[][] SightControlRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<5;series++){
                var m=new SightForecast();
                string cycle=series==4?"XXYXZXZYXX":series==3?"XYYX":"XY";
                for(int i=0;i<40;i++){
                    int key=1+cycle[i%cycle.Length]-'X';
                    bool hit=(key==1)^(series==1?i>=20:series==2&&(i/2)%2==1);
                    long n=m.Compared;
                    double pool=n*m.ShortPoolError,own=n*m.ShortWordError,sequence=n*m.SequenceError;
                    SightExample(m,-key,20+i*15,hit);
                    if(m.Compared!=m.Scored||m.Compared<n||m.Compared>n+1)
                        throw new Exception("Unmatched score");
                    rows.Add(new double?[]{series,i+1,key,hit?1:0,
                        n==m.Compared?(double?)null:m.Compared*m.ShortPoolError-pool,
                        n==m.Compared?(double?)null:m.Compared*m.ShortWordError-own,
                        n==m.Compared?(double?)null:m.Compared*m.SequenceError-sequence});
                }
            }
            return rows.ToArray();
        }
        static void SightControlChecks(){
            var rows=SightControlRows();
            double[,] late={{.25,1.0/36,1.0/36},{.272,1.0/6,7.0/90},
                {.25,.25,.25},{.25,1.0/36,.25},{.298979591836735,1.0/36,11.0/36}};
            for(int series=0;series<5;series++){
                bool valid=true;
                for(int method=0;method<3;method++){
                    double sum=0;int count=0;
                    for(int i=0;i<40;i++){
                        double? score=rows[40*series+i][4+method];
                        if(score.HasValue)count++;
                        if(i>=20)sum+=score.Value;
                    }
                    valid&=count==(series==4?36:38)&&Near(sum/20,late[series,method]);
                }
                Check(valid,"Aynı son 20 olayda sözcük, genel ve önceki sonuç hataları ayrı ölçülüyor, dizi "+(series+1));
            }
            var m=new SightForecast();
            SightExample(m,-1,20,true);SightExample(m,-2,40,false);
            m.Start(-1,59,60,60,60,new[]{41});
            m.Frame(62,OneClass(),false);m.Frame(64,OneClass(),false);m.Frame(66,OneClass(),false);
            SightExample(m,-1,80,true);
            Check(m.Compared==0&&m.Scored==1&&m.Trials(41)==3,
                "Başlangıçta görünür olan sınıf önceki sonucu yeni gözleme bağlamıyor");
            SightExample(m,-2,100,false);
            Check(m.Compared==1&&Near(m.SequenceError,1.0/9)&&Near(m.ShortWordError,1.0/9)&&
                Near(m.ShortPoolError,.36),"İlk karşılaştırmada yalnız geçerli geçmiş kullanılıyor");
            m.Start(-1,119,120,120,120,new int[0]);m.Frame(124,OneClass(),false);
            SightExample(m,-1,140,true);
            Check(m.Compared==1&&m.Scored==3,"Kesilen görüntü dizisinde önceki sınıf sonucuyla karşılaştırma yapılmıyor");
            m.Clear();
            SightExample(m,-1,20,true);SightExample(m,-2,40,false);SightExample(m,-1,60,true);
            Check(m.Compared==1&&Near(m.SequenceError,.25)&&Near(m.ShortWordError,1.0/9)&&
                Near(m.ShortPoolError,.25),"Yeni oturumda önceki dizi ve kısa geçmiş yeniden başlıyor");
            m.Interrupt();
            SightExample(m,-2,80,false);
            Check(m.Compared==1&&m.Scored==2&&m.Trials(41)==4,
                "Gözlem yokken değişen kamera da ardışıklığı kesiyor, önceki sayımları koruyor");
            SightExample(m,-1,100,true);
            Check(m.Compared==2&&Near(m.SequenceError,(.25+1.0/9)/2)&&Near(m.ShortPoolError,.25),
                "Kesintiden sonraki ilk geçerli sonuç sonraki gözleme bağlanıyor");
            m.Clear();
            for(int i=0;i<32;i++)SightExample(m,-1,20+i*15,true);
            SightExample(m,-2,500,false);SightExample(m,-1,520,true);
            Check(m.Trials(41)==34&&m.Hits(41)==33&&m.Compared==1&&Near(m.ShortPoolError,4.0/49)&&
                Near(m.ShortWordError,1.0/36)&&Near(m.WordError,1.0/(34*34)),
                "Kısa karşılaştırmada sözcük başına son dört örnek kullanılırken tam geçmiş korunuyor");
        }
        // Separate export so the original symbol-only exchange stays stable.
        static double?[][] SightPairRows(){
            var rows=new List<double?[]>();
            int series=0;
            foreach(string cycle in new[]{"XY","XYYX","XXXYXYYY","XXYXZXZYXX"}){
                var m=new SightForecast();
                for(int i=0;i<40;i++){
                    int key=1+cycle[i%cycle.Length]-'X';
                    long n=m.PairCompared;
                    double word=n*m.PairWordError,single=n*m.PairSingleError,pair=n*m.PairSequenceError;
                    SightExample(m,-key,20+i*15,key==1);
                    if(m.PairCompared!=m.Compared||m.PairCompared<n||m.PairCompared>n+1)
                        throw new Exception("Unmatched order controls");
                    rows.Add(new double?[]{series,i+1,key,key==1?1:0,
                        n==m.PairCompared?(double?)null:m.PairCompared*m.PairWordError-word,
                        n==m.PairCompared?(double?)null:m.PairCompared*m.PairSingleError-single,
                        n==m.PairCompared?(double?)null:m.PairCompared*m.PairSequenceError-pair});
                }
                series++;
            }
            return rows.ToArray();
        }
        static void SightPairChecks(){
            var rows=SightPairRows();
            double[] one={1.0/36,.25,.25,11.0/36};
            double[] two={1.0/36,1.0/36,.25,5923.0/24000};
            for(int j=0;j<4;j++){
                double word=0,single=0,pair=0;
                for(int i=0;i<40;i++){
                    var row=rows[40*j+i];
                    // Repeated X can score on event four of XXYXZXZYXX.
                    // Z appears for the first time on event five.
                    bool eligible=j<2?i>=2:j==2?i>=4:i==3||i>=5;
                    for(int k=4;k<=6;k++)
                        if(row[k].HasValue!=eligible)throw new Exception("Pair score eligibility");
                    if(i<20)continue;
                    word+=row[4].Value;single+=row[5].Value;pair+=row[6].Value;
                }
                Check(Near(word/20,1.0/36)&&Near(single/20,one[j])&&Near(pair/20,two[j]),
                    "Sözcük ile son bir ve iki sonuç aynı 20 olayda karşılaştırılıyor, dizi "+(j+1));
            }
            var m=new SightForecast();
            SightExample(m,-1,20,true);SightExample(m,-2,40,false);SightExample(m,-1,60,true);
            Check(m.PairCompared==1&&Near(m.PairSequenceError,.25)&&Near(m.PairWordError,1.0/9),
                "İlk ikilinin ardından tahmin yalnız geçmişten puan alıyor");
            m.Interrupt();
            SightExample(m,-1,80,true);SightExample(m,-2,100,false);
            Check(m.Compared==2&&m.PairCompared==1,"Kesintiden sonraki ilk iki örnek geçmiş ikiliye eklenmiyor");
            SightExample(m,-1,120,true);
            Check(m.PairCompared==2&&Near(m.PairSequenceError,(.25+1.0/9)/2)&&
                Near(m.PairSingleError,(.25+1.0/9)/2)&&Near(m.PairWordError,(1.0/9+1.0/25)/2),
                "Kesintiden önceki geçerli geçişler saklanıyor, üç hata aynı örneklerden hesaplanıyor");
            m.Start(-2,139,140,140,140,new int[0]);
            m.Frame(142,NoClass,false);m.Frame(144,OneClass(),false);m.Frame(146,NoClass,false);
            SightExample(m,-1,160,true);SightExample(m,-2,180,false);
            Check(m.PairCompared==2&&m.Compared==4,"Tek karelik görünüm iki sonuçlu geçmişi kesiyor");
            m.Start(-1,199,200,200,200,new[]{41});
            m.Frame(202,NoClass,false);m.Frame(204,NoClass,false);m.Frame(206,NoClass,false);
            SightExample(m,-2,220,false);SightExample(m,-1,240,true);
            Check(m.PairCompared==2&&m.Compared==5,"Başta görünen sınıfa ait geçmiş boşluğun ötesine bağlanmıyor");
            m.Clear();
            SightExample(m,-1,20,true);SightExample(m,-2,40,false);SightExample(m,-1,60,true);
            Check(m.PairCompared==1&&Near(m.PairSequenceError,.25),"Oturum sıfırlanınca eski ikili geçiş saklanmıyor");
        }
        // A slow unrelated clip can hold recognised episodes in the
        // commit queue. It must not create another independent exposure.
        static double[][] QueuedWordRows(){
            var rows=new List<double[]>();
            foreach(bool held in new[]{false,true})
            for(int mode=0;mode<6;mode++)
            for(int gap=8;gap<=11;gap++)
            foreach(int offset in new[]{-1,0,1}){
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);TrendWord(b,'y',false,40);
                var word=b.Mind.Language.Lookup(Symbol('x').Key);
                if(held){At(b,98);s.Begin(b,"t");}
                At(b,99.8);CameraView(b,NoClass);
                At(b,100);
                var first=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                var tokens=new List<HeardWord>{TimedSymbol(mode==1?'y':'x',.5,.7)};
                if(mode==2)tokens.Add(TimedSymbol('y',.75,.95));
                if(mode==3)tokens[0].Start=double.NaN;
                if(mode==5)tokens.Add(TimedSymbol('x',.1,.2,.6));
                if(mode==4)s.Discard(first);else s.Recognized(b,first,tokens);
                for(int j=1;j<gap;j++){
                    At(b,100+j);CameraView(b,j<=2?OneClass():NoClass);s.Tick(b);
                }
                double t=100+gap;
                At(b,t);
                var next=s.Begin(b,"t",clock:new WordClock(t,0,0,1));
                double last=word.LastEvidence;
                s.Recognized(b,next,new List<HeardWord>{TimedSymbol('x',.5,.7+offset/(double)Acoustics.Rate)});
                bool opened=m.Active;
                if(last!=word.LastEvidence)throw new Exception("Premature word commit");
                for(int j=1;j<=6;j++){
                    At(b,t+j);CameraView(b,j<=2?OneClass():NoClass);s.Tick(b);
                }
                At(b,122);s.Tick(b);
                rows.Add(new[]{(double)mode,gap,offset,held?1:0,opened?1:0,m.Completed,
                    m.Trials(41),m.Hits(41),word.Voice.Heard,word.LastEvidence});
            }
            return rows.ToArray();
        }
        static void QueuedWordChecks(){
            var rows=QueuedWordRows();
            int opened=0;
            foreach(var r in rows){
                int mode=(int)r[0];
                bool prior=mode!=1&&mode!=4;
                bool fresh=!prior||r[1]>10||r[1]==10&&(r[2]>=0||mode==5);
                int done=(mode<=1?1:0)+(fresh?1:0);
                if(r[4]!=(fresh?1:0)||r[5]!=done||r[6]!=done||r[7]!=done||
                    r[8]!=1+(prior?1:0)+(fresh?1:0))
                    throw new Exception("Queued word "+String.Join(",",r));
                if(fresh)opened++;
            }
            // A first projection can end before the lexical window
            // closes. The intermediate repeat must not reset its clock.
            var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
            TrendWord(b,'x',true,20);
            At(b,98);s.Begin(b,"t");
            foreach(int t in new[]{100,103,110}){
                At(b,t-.2);CameraView(b,NoClass);
                At(b,t);
                var item=s.Begin(b,"t",clock:new WordClock(t,0,0,1));
                s.Recognized(b,item,new List<HeardWord>{TimedSymbol('x',.5,.7)});
                if(m.Active!=(t!=103))throw new Exception("Repeated acoustic cue "+t);
                if(t==100)m.Frame(101,null,true);
            }
            for(int j=111;j<=116;j++){At(b,j);CameraView(b,OneClass());}
            At(b,122);s.Tick(b);
            Check(m.Completed==1&&m.Hits(41)==1&&b.Mind.Language.Lookup(Symbol('x').Key).Voice.Heard==3,
                "Görüntü kesilince üçüncü saniyedeki tekrar ikinci tahmini açmıyor, onuncu saniye geçerli kalıyor");
            Check(rows.Length==144&&opened==90,
                "144 dizide önceki sesin çözüm gecikmesi, sözcük tekrarını bağımsız tahmine dönüştürmüyor");
        }
        // Use the last clear pre-decode frame only to identify the
        // opening class. No object at the opening is a target hit.
        static void OpeningRunExample(SightForecast m,int word,double at,int[] kinds,int hits,int late=0){
            m.Start(word,at-1,at,at,at-.5,kinds);
            if(late>0)m.Frame(at,OneClass(late),false);
            m.Frame(at+2,hits>0?OneClass():NoClass,false);
            m.Frame(at+4,hits>1?OneClass():NoClass,false);
            m.Frame(at+6,NoClass,false);
        }
        static SightForecast TrainedOpening(int n,int anchor,bool reverse,bool order){
            var m=new SightForecast();
            for(int j=0;j<2*n;j++){
                bool first=(j%2==0)^order;
                OpeningRunExample(m,first?-1:-2,20+15*j,new[]{anchor},first^reverse?2:0);
            }
            if(m.Changes!=0)throw new Exception("Unchanged opening");
            return m;
        }
        static double[][] ChangedOpeningRows(){
            var rows=new List<double[]>();
            foreach(int n in new[]{1,2,4,8})foreach(int anchor in new[]{8,75})
            foreach(bool reverse in new[]{false,true})foreach(bool order in new[]{false,true})
            foreach(int key in new[]{-1,-2})foreach(bool change in new[]{false,true})
            foreach(bool late in new[]{false,true}){
                var m=TrainedOpening(n,anchor,reverse,order);
                int other=83-anchor;
                bool hit=(key==-1)^reverse^change;
                OpeningRunExample(m,key,500,new[]{late?anchor:other},hit?2:0,late?other:0);
                if(m.Changes!=1)throw new Exception("First new context");
                rows.Add(new[]{(double)n,anchor,order?1:0,reverse?1:0,-key,change?1:0,late?1:0,hit?1:0,
                    m.ChangeWordError,m.ChangePoolError});
            }
            return rows.ToArray();
        }
        static void ChangedOpeningDisplay(){
            var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
            TrendWord(b,'x',true,20);TrendWord(b,'y',false,40);
            for(int i=0;i<3;i++){
                double t=100+i*20;
                At(b,t);CameraView(b,OneClass(i<2?8:75));
                var e=s.Begin(b,"t",clock:new WordClock(t,0,0,1));
                s.Recognized(b,e,new List<HeardWord>{TimedSymbol(i==1?'y':'x',.1,.7)});
                for(int j=1;j<=6;j++){
                    At(b,t+j);CameraView(b,i==1?NoClass:OneClass());
                }
            }
            var stamp=s.LastObjectFrame;var input=new CareSignals();
            var action=b.Action;var seed=b.Seed;var target=b.Target;
            Func<bool,string> read=fresh=>CareReading.Read(b,stamp,input,fresh,false,stamp,0,false,false,stamp,0).ObjectDetail;
            string detail=read(true);
            Check(detail!=null&&detail.Contains("ilk tahmin · 1 karşılaştırma")&&detail==read(true)&&read(false)==null&&
                b.Seed==seed&&b.Action==action&&b.Target==target&&m.Changes==1&&
                Near(m.ChangeWordError,1.0/9)&&Near(m.ChangePoolError,.25),
                "İlk yeni sahneye ait sözcük ve genel hata aynı gözlemi kullanıyor, panel yeni kanıt eklemiyor");
            for(int i=3;i<5;i++){
                double t=100+i*20;
                At(b,t);CameraView(b,OneClass(i==3?75:8));
                var e=s.Begin(b,"t",clock:new WordClock(t,0,0,1));
                s.Recognized(b,e,new List<HeardWord>{TimedSymbol(i==3?'y':'x',.1,.7)});
                for(int j=1;j<=6;j++){At(b,t+j);CameraView(b,NoClass);}
            }
            stamp=s.LastObjectFrame;
            detail=read(true);
            Check(detail!=null&&detail.Contains("geri geldiğinde · 1 karşılaştırma")&&detail==read(true)&&
                read(false)==null&&m.Returns==1&&Near(m.ReturningError,4.0/9)&&Near(m.RecentError,4.0/9)&&
                detail.Contains("Aynı sınıftaki hata · Sözcükle")&&detail.Contains("Son dizideki hata · Sözcükle")&&
                detail.Contains("Tek ara sahne · 1 gözlem")&&m.DirectBlend.Windows==1&&m.DistantBlend.Windows==0&&
                Near(m.ReturningPoolError,.25)&&Near(m.RecentPoolError,.25)&&
                b.Seed==seed&&b.Action==action&&b.Target==target,
                "Geri gelen sınıfın iki hatası yalnız güncel panelde gösteriliyor, tekrar okuma etkisiz");
            m.Clear();
            double at=5;
            BlendHistory(m,ref at,true,3);
            Glimpses(m,ref at,1,2,true,-1);
            detail=read(true);
            Check(detail!=null&&detail.Contains("Birden fazla ara sahne · 1 eksik dönüş")&&
                detail.Contains("Olası ağırlık 0,500–0,700")&&detail==read(true)&&read(false)==null&&
                m.DistantBlend.Windows==0&&m.DistantBlend.NextWeight==.5&&
                b.Seed==seed&&b.Action==action&&b.Target==target,
                "Eksik dönüşün olası ağırlıkları panelde görünüyor, tekrar okuma kanıt üretmiyor");
        }
        static double[][] ReturnedOpeningRows(){
            var rows=new List<double[]>();
            foreach(int n in new[]{1,2,4,8})foreach(int count in new[]{1,2,4,8})
            foreach(bool reverse in new[]{false,true})foreach(bool order in new[]{false,true})
            foreach(int key in new[]{-1,-2})foreach(bool hit in new[]{false,true})
            foreach(bool late in new[]{false,true}){
                var m=TrainedOpening(n,8,reverse,order);
                for(int j=0;j<2*count;j++){
                    bool first=(j%2==0)^order;
                    OpeningRunExample(m,first?-1:-2,300+15*j,new[]{75},first^reverse?0:2);
                }
                bool previous=(key==-1)^reverse;
                if(m.Returns!=0)throw new Exception("Premature return");
                OpeningRunExample(m,key,600,new[]{late?75:8},hit?2:0,late?8:0);
                if(m.Returns!=1||m.Changes!=2)throw new Exception("First return");
                rows.Add(new[]{(double)n,count,reverse?1:0,order?1:0,-key,hit?1:0,late?1:0,
                    previous==hit?1:0,m.ReturningError,m.RecentError});
                OpeningRunExample(m,key,620,new[]{8},hit?0:2);
                if(m.Returns!=1)throw new Exception("Duplicate return");
            }
            return rows.ToArray();
        }
        static double[][] ReturnControlRows(){
            var rows=new List<double[]>();
            // X is always followed by the target in A and never in B.
            // Vary only the outcomes after Y. Both runs have six examples.
            for(int a=0;a<4;a++)for(int b=1;b<=4;b++)
            foreach(bool hit in new[]{true,false})foreach(bool reverse in new[]{true,false})
            foreach(bool late in new[]{true,false})foreach(int key in new[]{-1,-2}){
                var m=new SightForecast();
                for(int scene=0;scene<2;scene++)for(int j=0;j<6;j++){
                    int i=reverse?5-j:j;
                    bool x=i<2;
                    bool seen=x?scene==0:i-2<(scene==0?a:b);
                    OpeningRunExample(m,x?key:-3-key,20+15*(6*scene+j),new[]{scene==0?8:75},seen?2:0);
                }
                if(m.Returns!=0||m.Changes!=1)throw new Exception("Return control warmup");
                OpeningRunExample(m,key,220,new[]{late?75:8},hit?2:0,late?8:0);
                if(m.Returns!=1||m.Changes!=2)throw new Exception("Missing matched forecast");
                rows.Add(new[]{(double)a,b,hit?1:0,reverse?1:0,late?1:0,key,
                    m.ReturningError,m.RecentError,m.ReturningPoolError,m.RecentPoolError});
            }
            return rows.ToArray();
        }
        static void ReturnControlChecks(){
            var rows=ReturnControlRows();
            int steady=0,shift=0;
            foreach(var r in rows){
                double y=r[2],a=(3+r[0])/8,b=(1+r[1])/8;
                if(!Near(r[6],(.75-y)*(.75-y))||!Near(r[7],(.25-y)*(.25-y))||
                    !Near(r[8],(a-y)*(a-y))||!Near(r[9],(b-y)*(b-y)))
                    throw new Exception("Unmatched return baseline");
                double contrast=(r[8]-r[6])-(r[9]-r[7]);
                if(r[0]==1&&r[1]==3&&Near(contrast,y-.5))steady++;
                if(r[0]==3&&r[1]==1&&Near(contrast,0))shift++;
            }
            Check(rows.Length==256&&steady==16&&shift==16,
                "256 dönüşte aynı sözcük tahmini, nesnenin genel sıklığındaki değişimden ayrı değerlendiriliyor");
            // Consecutive returns have distinct base rates. For A, B and
            // A again the smoothed probabilities are 3/5, 1/2 and 2/5.
            var m=new SightForecast();
            int[] opening={8,8,8,75,75,8,8,8,75};
            int[] words={-1,-1,-2,-1,-2,-1,-2,-2,-1};
            int[] outcome={2,2,0,0,2,2,0,0,0};
            for(int i=0;i<opening.Length;i++)
                OpeningRunExample(m,words[i],20+i*15,new[]{opening[i]},outcome[i]);
            m.Interrupt();
            Check(m.Returns==2&&Near(m.ReturningPoolError,(.16+.25)/2)&&
                Near(m.RecentPoolError,(.25+.16)/2)&&!Near(m.ChangePoolError,m.RecentPoolError),
                "İki dönüşün ortalaması üç değişimin ortalamasından ayrı kalıyor, kesinti tamamlanan gözlemleri silmiyor");
            m.Clear();
            Check(m.Returns==0&&m.ReturningPoolError==0&&m.RecentPoolError==0,
                "Oturum sonunda dönüşe özgü her iki genel hata da temizleniyor");
        }
        static double[][] DistantSceneRows(){
            var rows=new List<double[]>();
            foreach(int n in new[]{1,2,5,12})foreach(bool skipped in new[]{true,false})
            foreach(bool reversed in new[]{true,false})foreach(bool hit in new[]{true,false})
            foreach(bool flip in new[]{true,false})foreach(bool late in new[]{true,false})
            foreach(bool drift in new[]{true,false}){
                var m=new SightForecast();
                double t=5;int x=flip?-2:-1,y=-3-x;
                Action<int,int,bool> sample=(scene,key,seen)=>
                    OpeningRunExample(m,key,t+=15,new[]{scene},seen?2:0);
                // Both old and recent word probabilities stay fixed when
                // the other word changes the overall frequency of the object.
                for(int scene=0;scene<2;scene++){
                    if(scene==1)for(int j=0;j<n;j++){
                        sample(10+j,skipped?-3:x,true);
                        sample(10+j,y,false);
                    }
                    int xs=scene==0?2:1,ys=drift?xs+2:xs;
                    for(int i=0;i<xs+ys;i++){
                        int k=reversed?xs+ys-1-i:i;
                        bool first=k<xs;
                        bool other=drift?k-xs<(scene==0?3:1):scene==1;
                        sample(scene==0?8:75,first?x:y,first?scene==0:other);
                    }
                }
                if(m.DistantReturns!=0||m.Returns!=0)throw new Exception("Premature distant return");
                OpeningRunExample(m,x,t+=15,new[]{late?75:8},hit?2:0,late?8:0);
                if(m.DistantReturns!=1||m.Returns!=0)throw new Exception("Recall eligibility");
                rows.Add(new[]{(double)(n+1),skipped?1:0,reversed?1:0,hit?1:0,x,late?1:0,drift?1:0,
                    m.RecallError,m.InterveningError,m.RecallPoolError,m.InterveningPoolError});
                sample(8,x,!hit);
                m.Interrupt();
                if(m.DistantReturns!=1)throw new Exception("Duplicate return or lost scores");
                m.Clear();
                if(m.DistantReturns!=0||m.RecallError!=0||m.InterveningError!=0||
                    m.RecallPoolError!=0||m.InterveningPoolError!=0)throw new Exception("Session reset");
            }
            return rows.ToArray();
        }
        // Construct a complete visual observation for one or two targets.
        // Bit zero denotes class 41, bit one denotes class 42.
        static void BlendExample(SightForecast m,int word,double t,int scene,int mask,bool delayed=false){
            var visible=new List<RoomItem>();
            if((mask&1)!=0)visible.Add(new RoomItem{Class=41,X=.15});
            if((mask&2)!=0)visible.Add(new RoomItem{Class=42,X=.65});
            m.Start(word,t-1,t,t,t-.5,new[]{delayed?75:scene});
            if(delayed)m.Frame(t,OneClass(scene),false);
            var view=visible.ToArray();
            m.Frame(t+2,view,false);m.Frame(t+2,view,false);
            m.Frame(t+4,view,false);m.Frame(t+6,NoClass,false);
        }
        static void BlendHistory(SightForecast m,ref double t,bool distant,int mask){
            // Begin a new uninterrupted stretch. Keep completed scores,
            // never bridge the missing visual observations with a label.
            m.Interrupt();
            for(int scene=0;scene<2;scene++){
                if(scene==1&&distant)BlendExample(m,-3,t+=15,20,0);
                for(int i=0;i<4;i++){
                    bool first=i%2==0;
                    BlendExample(m,first?-1:-2,t+=15,scene==0?8:75,first==(scene==0)?mask:0);
                }
            }
        }
        static void BlendReturn(SightForecast m,ref double t,bool distant,int mask,int outcome,bool late){
            BlendHistory(m,ref t,distant,mask);
            BlendExample(m,-1,t+=15,8,outcome,late);
        }
        static double[][] BlendRows(){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool late in new[]{false,true})foreach(int mask in new[]{1,2,3})
            foreach(int turn in new[]{2,6}){
                var m=new SightForecast();
                double t=5;
                for(int i=0;i<6;i++){
                    bool hit=(i<turn)^reverse;
                    BlendReturn(m,ref t,distant,mask,hit?mask:0,late);
                    var fit=distant?m.DistantBlend:m.DirectBlend;
                    var other=distant?m.DirectBlend:m.DistantBlend;
                    if(fit.Windows!=i+1||other.Windows!=0||other.NextWeight!=.5||
                        m.Returns+m.DistantReturns!=(mask==3?2:1)*(i+1))
                        throw new Exception("Return weighting");
                    rows.Add(new[]{distant?1.0:0,reverse?1:0,late?1:0,mask,turn,i+1,hit?1:0,
                        fit.LastWeight,fit.LastLoss,fit.NextWeight,fit.BlendError,fit.EqualError,fit.PoolError,
                        fit.OldError,fit.LatestError});
                }
            }
            return rows.ToArray();
        }
        static void FirstPairHistory(SightForecast m,ref double t,int mask,int sceneHits,int soundHits,bool distant,int key=-1){
            // Opening A has z and y. In B, x and y together predict exactly
            // two appearances. Vary only the split between those two sounds.
            for(int i=0;i<4;i++)BlendExample(m,i==0?-3:-2,t+=15,8,i<sceneHits?mask:0);
            if(distant)BlendExample(m,-4,t+=15,20,0);
            for(int i=0;i<4;i++)BlendExample(m,i<2?key:-2,t+=15,75,
                (i<2?i<soundHits:i-2<2-soundHits)?mask:0);
        }
        static double[][] FirstPairRows(){
            var rows=new List<double[]>();
            foreach(int a in new[]{1,2,3})for(int b=0;b<=2;b++)
            foreach(bool delayed in new[]{false,true})foreach(bool distant in new[]{false,true})
            foreach(int mask in new[]{1,2,3})for(int outcome=0;outcome<=mask;outcome++){
                if((outcome&mask)!=outcome)continue;
                double t=5;
                var m=new SightForecast();
                FirstPairHistory(m,ref t,mask,a,b,distant);
                if(m.Transfer.Windows!=0)throw new Exception("Premature transfer");
                BlendExample(m,-1,t+=15,8,outcome,delayed);
                var p=m.Transfer;
                if(p.Windows!=1||m.DirectBlend.Windows+m.DistantBlend.Windows!=0)
                    throw new Exception("Wrong return cohort");
                rows.Add(new[]{(double)a,b,delayed?1:0,distant?1:0,mask,outcome,
                    p.TransferError,p.SceneError,p.SoundError,p.RecentError});
            }
            return rows.ToArray();
        }
        static double[][] TrustRows(){
            var rows=new List<double[]>();
            // Fresh sounds in B keep every A pairing new. The visual runs
            // are independent, but the accumulated scores share a session.
            foreach(bool delayed in new[]{false,true})foreach(bool distant in new[]{false,true})
            foreach(int mask in new[]{1,2,3})foreach(int hits in new[]{0,1,2})
            foreach(string pattern in new[]{"100100","111000","000111","101010"}){
                double t=5;
                var m=new SightForecast();
                for(int i=0;i<pattern.Length;i++){
                    m.Interrupt();
                    int key=-100-i;
                    FirstPairHistory(m,ref t,mask,2,hits,distant,key);
                    bool appeared=pattern[i]=='1';
                    BlendExample(m,key,t+=15,8,appeared?mask:0,delayed);
                    var p=m.Transfer;
                    if(p.Windows!=i+1)throw new Exception("Stale pairing");
                    rows.Add(new[]{(double)hits,delayed?1:0,distant?1:0,mask,int.Parse(pattern),i+1,
                        appeared?1:0,p.LastWeight,p.LastLoss,p.NextWeight,p.AdaptiveError,p.EqualError,
                        p.SceneError,p.TransferError});
                }
            }
            return rows.ToArray();
        }
        // Score all 64 orderings, preserving the previous transfer and
        // scene probabilities. Change the sound identity at every window.
        static double[][] OrderRows(){
            var rows=new List<double[]>();
            for(int code=0;code<64;code++)foreach(int mask in new[]{1,3}){
                double t=5;
                var m=new SightForecast();
                for(int i=0;i<6;i++){
                    m.Interrupt();
                    int key=-100-i;
                    bool seen=(code&(32>>i))!=0;
                    FirstPairHistory(m,ref t,mask,2,2,i%2==0,key);
                    BlendExample(m,key,t+=15,8,seen?mask:0,i%3==0);
                    var p=m.Transfer;
                    if(p.Windows!=i+1)throw new Exception("Sequence length");
                    rows.Add(new[]{(double)code,mask,i+1,seen?1:0,p.LastWeight,p.LastChangingWeight,
                        p.LastLoss,p.LastChangingLoss,p.NextChangingWeight,p.AdaptiveError,p.ChangingError});
                }
            }
            return rows.ToArray();
        }
        // Sum all possible switch points and collapse the remaining tail
        // into one path per starting model. No recursive state or log odds.
        static double EnumerateOrder(int code,int count){
            double sound=0,total=0;
            for(int start=0;start<=1;start++)for(int k=1;k<=count+1;k++){
                double mass=k>count?.5+.5/(count+1):.5/k/(k+1);
                for(int i=0;i<count;i++){
                    bool hit=(code&(32>>i))!=0;
                    bool usesSound=(start==1)^(i>=k);
                    mass*=usesSound?(hit?.75:.25):.5;
                }
                if((start==1)^(count>=k))sound+=mass;
                total+=mass;
            }
            return sound/total;
        }
        static void OrderChecks(){
            var rows=OrderRows();
            double loss=0;
            foreach(var r in rows){
                int code=(int)r[0],n=(int)r[2];
                if(n==1)loss=0;
                double before=EnumerateOrder(code,n-1),after=EnumerateOrder(code,n);
                double score=Math.Pow(.5+.25*before-r[3],2);
                loss+=score;
                if(!Near(before,r[5])||!Near(after,r[8])||!Near(r[7],score)||!Near(r[10],loss/n))
                    throw new Exception("Switch enumeration");
            }
            Check(rows.Length==768&&Near(rows[32*12+2][5],34.0/87)&&Near(rows[16*12+2][5],46.0/87)&&
                Near(rows[32*12+2][4],rows[16*12+2][4])&&rows[63*12+2][6]<rows[63*12+2][7],
                "64 sonuç sıralamasında tek değişim hesabı olası tüm geçişlerin toplamıyla uyuşuyor, sabit koşulda hata artabiliyor");
            var p=new SightForecast.FirstPair();
            p.Observe(.75,.5,.75,.5,true);p.Observe(.75,.5,.75,.5,false);
            p.Complete();p.Complete();
            double ratio=Math.Sqrt(.75),prior=(.75*ratio+.25)/(1+ratio);
            if(p.Windows!=1||!Near(p.NextChangingWeight,prior))throw new Exception("Shared change");
            for(int i=0;i<4000;i++){
                p.Observe(.75,.25,.5,.5,i<2000);p.Complete();
            }
            Check(p.NextChangingWeight<.001&&p.ChangingError>0&&p.ChangingError<1,
                "Aynı andaki hedefler tek kanıt sayılıyor, uzun bir diziden sonra tersine dönen ilişki izlenebiliyor");
        }
        static void TrustChecks(){
            OrderChecks();
            var rows=TrustRows();
            double odds=1,total=0,equal=0;
            foreach(var r in rows){
                if(r[5]==1){odds=1;total=equal=0;}
                // Product of earlier likelihood ratios, independent of logs.
                double w=odds/(1+odds),x=(r[0]+1)/4;
                double loss=Math.Pow(.5+(x-.5)*w-r[6],2);
                total+=loss;equal+=Math.Pow((.5+x)/2-r[6],2);
                odds*=2*(r[6]==1?x:1-x);
                if(!Near(r[7],w)||!Near(r[8],loss)||!Near(r[9],odds/(1+odds))||
                    !Near(r[10],total/r[5])||!Near(r[11],equal/r[5])||!Near(r[12],.25))
                    throw new Exception("Prior evidence for a new combination");
            }
            Check(rows.Length==864,"864 ilk birleşimde yalnız geçmiş kanıtların ağırlığı kullanılıyor, çelişkili sonuçlar güveni azaltabiliyor");
            foreach(int outcome in new[]{1,2,3}){
                double t=5;
                var m=new SightForecast();
                FirstPairHistory(m,ref t,3,2,2,false);
                BlendExample(m,-1,t+=15,8,outcome);
                var p=m.Transfer;
                if(!Near(p.LastLoss,(outcome==3?9:17)/64.0)||
                    !Near(p.NextWeight,outcome==3?.6:2*Math.Sqrt(3)-3))
                    throw new Exception("Paired evidence");
                m.Interrupt();
                FirstPairHistory(m,ref t,3,2,2,false);
                BlendExample(m,-1,t+=15,8,0);
                if(m.Transfer.Windows!=1||m.Transfer.NextWeight!=p.NextWeight)
                    throw new Exception("Repeat counted as a first meeting");
                m.Clear();
                if(m.Transfer.Windows!=0||m.Transfer.NextWeight!=.5)throw new Exception("Session trust");
            }
            var control=new SightForecast.FirstPair();
            for(int i=0;i<4000;i++){
                control.Observe(.75,.25,.5,.5,i<2000);control.Complete();
            }
            Check(Math.Abs(control.NextWeight-.5)<1e-10,
                "Aynı andaki hedefler ek kanıt üretmiyor, doygunluk ters yöndeki öğrenmeyi kilitlemiyor");
        }
        // 0 = absent on a clear view, 1 = one glimpse, 2 = confirmed.
        static void Glimpses(SightForecast m,ref double t,int a,int b,bool late,int key){
            t+=15;
            m.Start(key,t-1,t,t,t-.5,new[]{late?75:8});
            if(late)m.Frame(t,OneClass(8),false);
            for(int i=1;i<=2;i++){
                var view=new List<RoomItem>();
                if(a>=i)view.Add(new RoomItem{Class=41,X=.15});
                if(b>=i)view.Add(new RoomItem{Class=42,X=.65});
                // A lone sighting unrelated to either forecast must not veto it.
                if(i==1)view.Add(new RoomItem{Class=43,X=.4});
                m.Frame(t+2*i,view.ToArray(),false);
                m.Frame(t+2*i,view.ToArray(),false);
            }
            m.Frame(t+6,NoClass,false);
        }
        static double[][] GlimpseRows(){
            var rows=new List<double[]>();
            for(int hits=0;hits<=2;hits++)foreach(bool late in new[]{false,true})
            foreach(bool distant in new[]{false,true})for(int a=0;a<3;a++)for(int b=0;b<3;b++){
                double t=5;
                var m=new SightForecast();
                FirstPairHistory(m,ref t,3,2,hits,distant);
                long x=m.Trials(41),y=m.Trials(42);
                Glimpses(m,ref t,a,b,late,-1);
                var p=m.Transfer;
                rows.Add(new[]{(double)hits,late?1:0,distant?1:0,a,b,p.Windows,p.IncompleteWindows,
                    p.UnresolvedTargets,p.MinDifference,p.MaxDifference,p.NextWeight,p.NextChangingWeight,
                    m.Trials(41)-x,m.Trials(42)-y});
            }
            return rows.ToArray();
        }
        static void GlimpseChecks(){
            var rows=GlimpseRows();
            foreach(var r in rows){
                double min=1,max=-1,guess=(1+r[0])/4;
                int missing=(r[3]==1?1:0)+(r[4]==1?1:0);
                double odds=1;
                // Enumerate all consistent binary completions independently.
                for(int a=0;a<=1;a++)for(int b=0;b<=1;b++){
                    if((r[3]!=1&&r[3]!=2*a)||(r[4]!=1&&r[4]!=2*b))continue;
                    double diff=(Math.Pow(guess-a,2)+Math.Pow(guess-b,2))/2-.25;
                    min=Math.Min(min,diff);max=Math.Max(max,diff);
                    if(missing==0)odds=2*Math.Sqrt((a==1?guess:1-guess)*(b==1?guess:1-guess));
                }
                double weight=odds/(1+odds);
                if(r[5]!=(missing==0?1:0)||r[5]+r[6]!=1||r[7]!=missing||
                    !Near(r[8],min)||!Near(r[9],max)||!Near(r[10],weight)||!Near(r[11],.25+.5*weight)||
                    r[12]!=(r[3]==1?0:1)||r[13]!=(r[4]==1?0:1))throw new Exception("Incomplete target");
            }
            Check(rows.Length==108,"108 ilk karşılaşmada belirsiz hedef başka bir hedefin ağırlığını büyütmüyor");
            var m=new SightForecast();
            double t=5;
            for(int i=0;i<3;i++){
                m.Interrupt();
                int key=i==0?-1:-10;
                FirstPairHistory(m,ref t,3,2,2,false,key);
                Glimpses(m,ref t,2,i==1?1:2,false,key);
                if(m.Transfer.Windows!=1||!Near(m.Transfer.NextWeight,.6)||
                    !Near(m.Transfer.NextChangingWeight,.55))throw new Exception("Learning across a gap");
            }
            var p=m.Transfer;
            Check(p.IncompleteWindows==1&&p.MinDifference==-3.0/16&&p.MaxDifference==-1.0/16,
                "Eksik ilk birleşimin yerini tekrar alamıyor, hata aralığı tüm ilk gözlemleri içeriyor");
            m.Clear();
            if(m.Transfer.IncompleteWindows!=0||m.Transfer.UnresolvedTargets!=0||
                m.Transfer.MaxDifference!=0)throw new Exception("Coverage reset");
        }
        static void FirstPairChecks(){
            GlimpseChecks();
            TrustChecks();
            var rows=FirstPairRows();
            foreach(var r in rows){
                double a=r[0]+1,b=r[1]+1;
                // Independent direct calculation from integer cell counts.
                double yes=a*b,no=(6-a)*(4-b);
                var estimates=new[]{yes/(yes+no),a/6,b/4,.5};
                double fraction=r[5]==0?0:r[5]==r[4]?1:.5;
                for(int i=0;i<4;i++){
                    double p=estimates[i];
                    if(!Near(r[6+i],p*p+fraction*(1-2*p)))throw new Exception("Transfer score");
                }
            }
            Check(rows.Length==288,"288 yeni ses ve sahne birleşiminde tahmin sonucu görmeden kuruluyor, aynı andaki hedefler eşit sayılıyor");
            double t=5;
            var m=new SightForecast();
            BlendExample(m,-1,t+=15,8,0);
            m.Interrupt();
            FirstPairHistory(m,ref t,1,1,2,false);
            BlendExample(m,-1,t+=15,8,1,true);
            if(m.Transfer.Windows!=0)throw new Exception("Older pairing forgotten");
            m.Clear();
            FirstPairHistory(m,ref t,1,1,2,false);
            m.Start(-1,t+14,t+15,t+15,t+14.5,new[]{8});
            m.Frame(t+15,OneClass(75),false);
            m.Frame(t+17,NoClass,false);m.Frame(t+19,NoClass,false);m.Frame(t+21,NoClass,false);t+=15;
            if(m.Transfer.Windows!=0)throw new Exception("Superseded opening");
            m.Interrupt();
            FirstPairHistory(m,ref t,1,1,2,false);
            BlendExample(m,-1,t+=15,8,1,true);
            if(m.Transfer.Windows!=1||!Near(m.Transfer.TransferError,.16))throw new Exception("Session reset");
            m.Clear();
            FirstPairHistory(m,ref t,1,1,2,false);
            m.Interrupt();
            BlendExample(m,-1,t+=15,8,1);
            Check(m.Transfer.Windows==0,"Önceki birleşimler unutulmuyor, değişen ilk görüntü düzeltiliyor, kopuk sahneler birleştirilmiyor");
        }
        static double[][] PartialReturnRows(){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(int prior in new[]{-1,0,1})for(int a=0;a<3;a++)for(int b=0;b<3;b++){
                var m=new SightForecast();
                double t=5;
                if(prior>=0)BlendReturn(m,ref t,distant,3,prior*3,false);
                BlendHistory(m,ref t,distant,3);
                var fit=distant?m.DistantBlend:m.DirectBlend;
                double before=fit.NextWeight;
                long x=m.Trials(41),y=m.Trials(42),n=m.Returns+m.DistantReturns;
                Glimpses(m,ref t,a,b,delayed,-1);
                var other=distant?m.DirectBlend:m.DistantBlend;
                if(other.Windows+other.IncompleteWindows!=0||m.Transfer.Windows!=0)
                    throw new Exception("Mixed return groups");
                rows.Add(new[]{distant?1.0:0,delayed?1:0,prior,a,b,before,fit.NextWeight,
                    fit.Windows,fit.IncompleteWindows,fit.UnresolvedTargets,
                    fit.LastIncompleteMin,fit.LastIncompleteMax,m.Trials(41)-x,m.Trials(42)-y,
                    m.Returns+m.DistantReturns-n});
            }
            return rows.ToArray();
        }
        static void PartialReturnChecks(){
            var rows=PartialReturnRows();
            foreach(var r in rows){
                double n=r[2]<0?0:1,hits=r[2]==1?1:0;
                double low=1,high=0,prior=(4+4*hits-n)/(8+2*n);
                int missing=(r[3]==1?1:0)+(r[4]==1?1:0);
                for(int a=0;a<=1;a++)for(int b=0;b<=1;b++){
                    if((r[3]!=1&&r[3]!=2*a)||(r[4]!=1&&r[4]!=2*b))continue;
                    double w=(4+4*hits+2*(a+b)-n-1)/(10+2*n);
                    low=Math.Min(low,w);high=Math.Max(high,w);
                }
                if(!Near(r[5],prior)||!Near(r[6],missing>0?prior:low)||r[7]+r[8]!=n+1||
                    r[8]!=(missing>0?1:0)||r[9]!=missing||r[12]!=(r[3]==1?0:1)||
                    r[13]!=(r[4]==1?0:1)||r[14]!=2-missing||
                    missing>0&&(!Near(low,r[10])||!Near(high,r[11])))throw new Exception("Partial return");
            }
            Check(rows.Length==108,"108 dönüşte belirsiz nesnenin payı diğerine aktarılmıyor, olası ağırlık aralığı korunuyor");
            var session=new SightForecast();
            double t=5;
            BlendHistory(session,ref t,false,3);
            Glimpses(session,ref t,2,1,false,-1);
            BlendReturn(session,ref t,true,3,3,false);
            session.Interrupt();
            if(session.DirectBlend.IncompleteWindows!=1||session.DistantBlend.Windows!=1||
                !Near(session.DistantBlend.NextWeight,.7))throw new Exception("Leaked return group");
            session.Clear();
            if(session.DirectBlend.IncompleteWindows!=0||session.DistantBlend.Windows!=0)
                throw new Exception("Leftover coverage");
            var fit=new SightForecast.ReturnBlend();
            fit.Begin();fit.Observe(.25,.75,.9,.1,null);fit.Observe(.75,.25,.9,.1,true);
            fit.Complete();fit.Complete();
            if(!Near(fit.LastIncompleteMin,.5)||!Near(fit.LastIncompleteMax,.7)||fit.Windows!=0||
                fit.IncompleteWindows!=1||fit.NextWeight!=.5)throw new Exception("Reversed contrast");
            fit.Begin();fit.Observe(.75,.25,.9,.1,true);fit.Complete();
            Check(fit.Windows==1&&Near(fit.NextWeight,.7)&&Near(fit.PoolError,.25)&&Near(fit.BlendError,.25),
                "Eksik dönüş ne sözcüklü ne de sözcüksüz karşılaştırmayı eğitiyor, sonraki tam gözlem öğrenilebiliyor");
        }
        // A word is paired with the target in BOTH preceding scenes.
        // On return the two scene forecasts agree, so the influence of
        // the word can be measured independently of return distance.
        static double[][] ReturnSoundRows(){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(int mask in new[]{1,3})for(int schedule=0;schedule<4;schedule++){
                var m=new SightForecast();double t=5;
                var fit=distant?m.DistantBlend:m.DirectBlend;
                var other=distant?m.DirectBlend:m.DistantBlend;
                for(int i=0;i<64;i++){
                    m.Interrupt();
                    for(int scene=0;scene<2;scene++){
                        if(scene==1&&distant)BlendExample(m,-3,t+=15,20,0);
                        for(int k=0;k<4;k++){
                            bool linked=k%2==0;
                            BlendExample(m,linked?-1:-2,t+=15,scene==0?8:75,linked?mask:0);
                        }
                    }
                    bool hit=schedule==0||schedule==1&&i<32||schedule==2&&i>=32||schedule==3&&i%2==0;
                    BlendExample(m,-1,t+=15,8,hit?mask:0,delayed);
                    if(fit.Windows!=i+1||other.Windows!=0||other.NextRecentWeight!=.5||
                        fit.LastWeight!=.5||!Near(fit.LastLoss,hit ? .0625 : .5625)||!Near(fit.PoolError,.25))
                        throw new Exception("Unmatched return forecasts");
                    rows.Add(new[]{distant?1.0:0,delayed?1:0,mask,schedule,i+1,hit?1:0,
                        fit.LastSoundWeight,fit.LastRecentWeight,fit.LastSoundLoss,fit.LastRecentLoss,
                        fit.NextSoundWeight,fit.NextRecentWeight,fit.SoundError,fit.RecentSoundError});
                }
                m.Clear();
                if(m.DirectBlend.NextSoundWeight!=.5||m.DistantBlend.NextRecentWeight!=.5)
                    throw new Exception("Carry across cleared session");
            }
            return rows.ToArray();
        }
        static double[][] CueReturnRows(){return ReturnTransferSeries(false);}
        static double[][] SplitCueRows(){return ReturnTransferSeries(true);}
        static double[][] TransferClockRows(){return ReturnTransferSeries(true,true);}
        static double[][] ReturnTransferSeries(bool compare,bool clocks=false){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(int mask in new[]{1,3})for(int schedule=0;schedule<(compare?7:5);schedule++){
                var m=new SightForecast();double t=1;
                var fit=distant?m.DistantBlend:m.DirectBlend;
                var other=distant?m.DirectBlend:m.DistantBlend;
                for(int i=0;i<(clocks?320:128);i++){
                    bool second=clocks?i%2==1:schedule==4?i%4==3:schedule==5?false:schedule==6?i%8>=4:i%2==1;
                    int cue=second?-4:-1;
                    bool hit=schedule==0||(schedule==3?i<64:(cue==-1)^(schedule==2&&i>=64));
                    if(clocks)hit=!second||schedule==0||schedule==2&&i<64||schedule==3&&i>=64||
                        schedule==4&&(i<64||i>=128)||schedule==5&&i>=64&&i<128||
                        schedule==6&&i/16%2==0;
                    m.Interrupt();
                    for(int scene=0;scene<2;scene++){
                        if(scene==1&&distant)BlendExample(m,-3,t+=15,20,0);
                        for(int k=0;k<4;k++){
                            bool link=k%2==0;
                            BlendExample(m,link?cue:-2,t+=15,scene==0?8:75,link?mask:0);
                        }
                    }
                    double before=fit.CueWeight(cue);
                    BlendExample(m,cue,t+=15,8,hit?mask:0,delayed);
                    if(fit.Windows!=i+1||other.Windows!=0||other.CueWeight(cue)!=.5||
                        fit.LastCueWeight!=before||!Near(fit.LastLoss,hit ? .0625 : .5625)||
                        !Near(fit.PoolError,.25))throw new Exception("Cue return forecast");
                    if(clocks){
                        rows.Add(new[]{distant?1.0:0,delayed?1:0,mask,schedule,i+1,second?1:0,hit?1:0,
                            fit.LastOwn,fit.LastSplit,fit.LastTransfer,fit.LastRecentTransfer,
                            fit.LastTransferLoss,fit.LastRecentTransferLoss,fit.TransferError,
                            fit.RecentTransferError,fit.Contrasts});
                        continue;
                    }
                    if(compare){
                        rows.Add(new[]{distant?1.0:0,delayed?1:0,mask,schedule,i+1,second?1:0,hit?1:0,
                            fit.LastOwn,fit.LastOthers,fit.LastSplit,fit.LastTransfer,fit.LastTransferLoss,
                            fit.OwnError,fit.SplitError,fit.TransferError,fit.LastCueLoss});
                        continue;
                    }
                    rows.Add(new[]{distant?1.0:0,delayed?1:0,mask,schedule,i+1,cue==-1?0:1,hit?1:0,
                        fit.LastRecentWeight,fit.LastCueWeight,fit.LastRecentLoss,fit.LastCueLoss,
                        fit.CueWeight(-1),fit.CueWeight(-4),fit.CueError});
                }
                m.Clear();
                foreach(var cleared in new[]{m.DirectBlend,m.DistantBlend})
                    if(cleared.CueWeight(-1)!=.5||cleared.CueWeight(-4)!=.5||cleared.CueError!=0)
                        throw new Exception("Cue survived cleared session");
            }
            return rows.ToArray();
        }
        // Use the ordinary observation path. A single glimpse means
        // unresolved. Keep its forecast but withhold the whole fit update.
        static double[][] ClockBoundsRows(){return ReturnBounds(false);}
        static double[][] CueBoundsRows(){return ReturnBounds(true);}
        static double[][] ReturnBounds(bool perCue){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(bool two in new[]{false,true})for(int mode=0;mode<5;mode++){
                var m=new SightForecast();double t=1;
                var fit=distant?m.DistantBlend:m.DirectBlend;
                for(int i=1;i<=320;i++){
                    int cue=i%2==0?-4:-1;
                    m.Interrupt();
                    for(int scene=0;scene<2;scene++){
                        if(scene==1&&distant)BlendExample(m,-3,t+=15,20,0);
                        for(int k=0;k<4;k++)BlendExample(m,k%2==0?cue:-2,t+=15,scene==0?8:75,
                            k%2==0?(two?3:1):0);
                    }
                    int hit=cue==-1||i>64?2:0;
                    bool hidden=i>64&&i<=128&&(mode==1&&i%4==0||mode==2&&cue==-4||mode==3||mode==4&&i%4==0);
                    int a=hidden?1:hit,b=two?(mode==4?hit:a):0;
                    Glimpses(m,ref t,a,b,delayed,cue);
                    if(fit.Windows+fit.IncompleteWindows!=i)throw new Exception("Return accounting");
                    if(perCue){
                        var first=fit.Comparison(-1);var other=fit.Comparison(-4);
                        rows.Add(new[]{distant?1.0:0,delayed?1:0,two?2:1,mode,i,a,b,fit.Windows,fit.UnresolvedTargets,
                            first.Returns,first.Unresolved,first.Lower,first.Upper,
                            other.Returns,other.Unresolved,other.Lower,other.Upper,
                            fit.LowerWithCue,fit.LowerWithoutCue,fit.CueCount});
                        continue;
                    }
                    rows.Add(new[]{distant?1.0:0,delayed?1:0,two?2:1,mode,i,a,b,fit.Windows,
                        fit.UnresolvedTargets,fit.RecentTransferError-fit.TransferError,fit.MinClockGap,fit.MaxClockGap});
                }
                m.Clear();
                if(m.DirectBlend.CueCount!=0||m.DistantBlend.CueCount!=0||m.DirectBlend.MinClockGap!=0||m.DistantBlend.MaxClockGap!=0)throw new Exception("Clock reset");
            }
            return rows.ToArray();
        }
        static double[][] TargetGainRows(){return TargetSeries(false);}
        static double[][] AdaptiveTargetRows(){return TargetSeries(true);}
        static double[][] SignedTargetRows(){return TargetSeries(true,true);}
        static double[][] CoherentTargetRows(){return TargetSeries(true,true,true);}
        static double[][] TargetSeries(bool adaptive,bool signed=false,bool coherent=false){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(bool mirror in new[]{false,true})for(int mode=0;mode<(adaptive?8:5);mode++){
                var m=new SightForecast();double t=1;
                var fit=distant?m.DistantBlend:m.DirectBlend;
                for(int i=1;i<=128;i++){
                    int cue=i%(mode==7?4:2)==0?-4:-1;
                    m.Interrupt();
                    for(int scene=0;scene<2;scene++){
                        if(scene==1&&distant)BlendExample(m,-3,t+=15,20,0);
                        for(int k=0;k<4;k++)BlendExample(m,k%2==0?cue:-2,t+=15,scene==0?8:75,k%2==0?3:0);
                    }
                    bool first=(cue==-1)^mirror^(mode==2&&i>64||mode==3&&(i-1)/8%2==1);
                    if(mode>=5&&cue==(mode==6?-1:-4)&&(i-1)/8%2==1)first=!first;
                    int a=first||mode==1?2:0,b=!first||mode==1?2:0;
                    bool hidden=mode==4&&i%4==0;
                    if(hidden){if(mirror)b=1;else a=1;}
                    double before=fit.TargetShare(cue),other=fit.TargetShare(cue==-1?-4:-1);
                    Glimpses(m,ref t,a,b,delayed,cue);
                    if(adaptive){
                        if(other!=fit.TargetShare(cue==-1?-4:-1)||(hidden?fit.TargetShare(cue):fit.LastShare)!=before)
                            throw new Exception("Target share changed early or crossed cues");
                        var line=new[]{distant?1.0:0,delayed?1:0,mirror?1:0,mode,i,cue==-1?0:1,a,b,
                            fit.TargetWindows,fit.AdaptiveContrasts,before,fit.TargetShare(-1),fit.TargetShare(-4),
                            fit.TargetError,fit.SharedError,fit.AdaptiveError,
                            hidden?-1:fit.LastTargetLoss,hidden?-1:fit.LastRecentTransferLoss,
                            hidden?-1:fit.LastAdaptiveLoss};
                        if(signed){
                            Array.Resize(ref line,22);
                            line[19]=fit.SignedError;line[20]=hidden?-1:fit.LastSignedLoss;
                            line[21]=fit.OpposingWindows;
                            if(coherent){
                                Array.Resize(ref line,24);
                                line[22]=fit.CoherentError;line[23]=hidden?-1:fit.LastCoherentLoss;
                            }
                        }
                        rows.Add(line);
                        continue;
                    }
                    rows.Add(new[]{distant?1.0:0,delayed?1:0,mirror?1:0,mode,i,cue==-1?0:1,a,b,
                        fit.TargetWindows,fit.TargetLinks,fit.TargetError,fit.SharedError,
                        hidden?-1:fit.LastTargetLoss,hidden?-1:fit.LastRecentTransferLoss});
                }
                m.Clear();
                if(m.DirectBlend.TargetShare(-1)!=.5||m.DistantBlend.TargetShare(-4)!=.5||m.DirectBlend.TargetLinks+m.DistantBlend.TargetLinks!=0)throw new Exception("Stale target");
            }
            return rows.ToArray();
        }
        static double[][] ResolvedTargetRows(){return PartialSeries(false);}
        static double[][] ReliableTargetRows(){return PartialSeries(true);}
        static double[][] PartialSeries(bool detail){
            var rows=new List<double[]>();
            foreach(bool distant in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(bool mirror in new[]{false,true})for(int mode=0;mode<4;mode++){
                var m=new SightForecast();double t=1;
                var fit=distant?m.DistantBlend:m.DirectBlend;
                for(int i=1;i<=128;i++){
                    int cue=i%2==0?-4:-1;
                    m.Interrupt();
                    for(int scene=0;scene<2;scene++){
                        if(scene==1&&distant)BlendExample(m,-3,t+=15,20,0);
                        for(int k=0;k<4;k++)BlendExample(m,k%2==0?cue:-2,t+=15,scene==0?8:75,k%2==0?3:0);
                    }
                    bool first=(cue==-1)^mirror^(mode==2&&i>64||mode==3&&(i-1)/8%2==1);
                    int a=first?2:0,b=!first?2:0;
                    bool hidden=mode!=0&&i%4<2;
                    if(hidden){if(mirror)b=1;else a=1;}
                    long before=fit.Rechecked;
                    int kind=mirror?41:42;
                    double prior=fit.EvidenceShare(cue,kind);
                    Glimpses(m,ref t,a,b,delayed,cue);
                    var line=new[]{distant?1.0:0,delayed?1:0,mirror?1:0,mode,i,cue==-1?0:1,a,b,
                        fit.TargetWindows,fit.PartialUpdates,fit.PartialLinks,fit.Rechecked,
                        fit.FullOnlyError,fit.WithPartialError,before==fit.Rechecked?-1:fit.LastCoherentLoss,
                        before==fit.Rechecked?-1:fit.LastWithPartialLoss};
                    if(detail){
                        Array.Resize(ref line,23);
                        line[16]=fit.HalfError;line[17]=fit.CheckedError;
                        line[18]=before==fit.Rechecked?-1:fit.LastHalfLoss;
                        line[19]=before==fit.Rechecked?-1:fit.LastCheckedLoss;
                        line[20]=fit.PartialContrasts;
                        line[21]=prior;line[22]=fit.EvidenceShare(cue,kind);
                    }
                    rows.Add(line);
                }
                m.Clear();
                if(m.DirectBlend.PartialLinks+m.DistantBlend.PartialLinks!=0)throw new Exception("Stale partial link");
            }
            return rows.ToArray();
        }
        static void ReliableTargetChecks(){
            var m=new SightForecast.ReturnBlend();
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,true);
            m.ObserveTarget(42,1,1,.5,.5,null);m.Complete();
            Check(m.EvidenceShare(-1,41)==.5&&m.PartialContrasts==0,
                "Kısmi gözlem kendine güven kazandıramıyor");
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,false);
            if(m.EvidenceShare(-1,41)!=.5)throw new Exception("Premature reliability");
            m.Complete();
            double a=.75,b=.8,d=b-a,w=(.5-a*d)/(1+d*d);
            Check(Near(m.CheckedError,.775*.775)&&m.CheckedError==m.HalfError&&
                Near(m.EvidenceShare(-1,41),w)&&m.PartialContrasts==1,
                "İlk tam karşılaşmada iki geçmiş eşit katkı yapıyor, hata ancak sonraki ağırlığı değiştiriyor");
            Check(Near(m.ContrastShare(-1,41),w)&&Near(m.LastContrastLoss,.775*.775),
                "İlk ayrım iki zaman ölçüsünde de aynı ön tahminle puanlanıyor");
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,false);
            m.ObserveTarget(42,1,1,.5,.5,null);m.Complete();
            m.Begin(-1);m.ObserveTarget(41,.5,.5,.5,.5,true);m.Complete();
            m.Begin(-2);m.ObserveTarget(41,1,1,.5,.5,true);m.Complete();
            Check(m.PartialContrasts==1&&Near(m.EvidenceShare(-1,41),w)&&
                m.EvidenceShare(-2,41)==.5&&m.EvidenceShare(-1,42)==.5,
                "Eşit tahmin, başka ses ve eksik görüş güven ağırlığını yaşlandırmıyor");
            Check(Near(m.ContrastShare(-1,41),w)&&m.ContrastShare(-1,42)==.5&&m.ContrastShare(-2,41)==.5,
                "Tahmin farkına bağlı zaman başka sese, eksik gözleme veya eşit tahmine geçmiyor");
            var scaled=new SightForecast.ReturnBlend();
            Check(CareReading.PartialEffectLine(scaled)=="","Daha sonraki tam gözlem olmadan geçmişin etkisi bildirilmiyor");
            double cross=0,square=0,baseTotal=0,alternativeTotal=0,score=0;
            double sumX=0,sumY=0,calibrated=0;
            int better=0,worse=0;
            for(int j=0;j<64;j++){
                scaled.Begin(-1);scaled.ObserveTarget(41,1,1,.5,.5,j%3==0);
                scaled.ObserveTarget(42,1,1,.5,.5,null);scaled.Complete();
                double prior=scaled.ContrastShare(-1,41);
                double fraction=1/(1+Math.Exp(.5*(alternativeTotal-baseTotal)));
                double combined=scaled.CombinedShare(-1,41);
                if(!Near(scaled.ContrastFraction(-1,41),fraction)||
                    !Near(combined,(1-fraction)*scaled.EvidenceShare(-1,41)+fraction*prior))
                    throw new Exception("Premature blend");
                bool hit=j%5>=2;
                scaled.Begin(-1);scaled.ObserveTarget(41,1,1,.5,.5,hit);
                if(prior!=scaled.ContrastShare(-1,41))throw new Exception("Leaked return");
                scaled.Complete();
                // Recover the two pre-update forecasts from their losses.
                double sign=hit?-1:1;
                double old=sign*Math.Sqrt(scaled.LastCoherentLoss);
                double delta=sign*Math.Sqrt(scaled.LastWithPartialLoss)-old;
                if(!Near(scaled.LastContrastLoss,Math.Pow(old+prior*delta,2)))throw new Exception("Forecast clock");
                if(!Near(scaled.LastCombinedLoss,Math.Pow(old+combined*delta,2)))
                    throw new Exception("Scored after update");
                double extra=combined*delta;
                double priorTrust=Math.Max(0,Math.Min(1,(.5+sumX)/(1+sumY)));
                double updated=Math.Pow(old+priorTrust*extra,2);
                if(!Near(scaled.LastCalibratedLoss,updated))throw new Exception("Late calibration");
                calibrated+=updated;
                sumX-=old*extra;sumY+=extra*extra;
                double prediction=Math.Pow(old+combined*delta,2);
                score+=prediction;
                if(prediction<old*old-1e-12)better++;
                if(prediction>old*old+1e-12)worse++;
                baseTotal+=scaled.LastCheckedLoss;
                alternativeTotal+=scaled.LastContrastLoss;
                double keep=Math.Exp(-Math.Log(2)*delta*delta/4);
                cross=keep*cross-old*delta;square=keep*square+delta*delta;
                double expected=Math.Max(0,Math.Min(1,(.5+cross)/(1+square)));
                if(!Near(scaled.ContrastShare(-1,41),expected))throw new Exception("Contrast time");
            }
            Check(scaled.Rechecked==64&&Math.Abs(scaled.ContrastShare(-1,41)-scaled.EvidenceShare(-1,41))>1e-6,
                "Altmış dört karşılaşmada iki tahminin ayrılığı kadar ilerleyen saat ayrıca doğrulanıyor");
            double learned=scaled.PartialShare(-1,41);
            Check(Near(calibrated/64,scaled.CalibratedError)&&
                Near(learned,Math.Max(0,Math.Min(1,(.5+sumX)/(1+sumY))))&&Math.Abs(learned-.5)>1e-8&&
                scaled.PartialShare(-2,41)==.5&&scaled.PartialShare(-1,42)==.5,
                "Sonraki tam görüntüde öğrenilen katkı yalnız ilgili ses ve algılayıcıya ait");
            double before=scaled.ContrastFraction(-1,41);
            string summary=CareReading.PartialEffectLine(scaled);
            Check(scaled.LowerCombined==better&&scaled.HigherCombined==worse&&scaled.TiedCombined==64-better-worse&&
                Near(scaled.CombinedError,score/64)&&better>0&&worse>0&&summary.Length>0,
                "Önceki hatalardan öğrenilen kısmi görüş payı aynı 64 tam dönüşte iki yönde de karşılaştırılıyor");
            Check(Math.Abs(before-.5)>1e-8&&Near(before,1/(1+Math.Exp(.5*(alternativeTotal-baseTotal))))&&
                scaled.ContrastFraction(-2,41)==.5&&scaled.ContrastFraction(-1,42)==.5,
                "İki unutma hızının önceki hataları yalnız ilgili ses ve algılayıcının sonraki payını değiştiriyor");
            scaled.Begin(-1);scaled.ObserveTarget(41,1,1,.5,.5,true);
            scaled.ObserveTarget(42,1,1,.5,.5,null);scaled.Complete();
            scaled.Begin(-1);scaled.ObserveTarget(41,.5,.5,.5,.5,true);scaled.Complete();
            Check(summary==CareReading.PartialEffectLine(scaled)&&scaled.Rechecked==64,
                "Eksik veya karşılaştırma içermeyen dönüşler ile panel okumaları ortak paydayı değiştirmiyor");
            Check(learned==scaled.PartialShare(-1,41)&&Near(calibrated/64,scaled.CalibratedError),
                "Belirsiz sonuç ve panel okuması katkı hesabını değiştirmiyor");
            Check(before==scaled.ContrastFraction(-1,41),
                "Yarım gözlem veya ayırt edilemeyen tahmin iki öğrenme hesabı arasındaki payı değiştirmiyor");
            var rows=ReliableTargetRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=16;j<23;j++)if(!Near(r[j],rows[i%512][j]))throw new Exception("Weight symmetry");
                if(r[18]<0&&(r[19]>=0||r[21]!=r[22]))throw new Exception("Unscored weight change");
                if(r[21]<0||r[21]>1||r[22]<0||r[22]>1)throw new Exception("Share");
                if(i%128>=2&&r[21]!=rows[i-2][22])throw new Exception("Crossed sounds");
            }
            Check(rows.Length==4096&&rows[127][20]==0&&rows[255][20]>0&&rows[255][16]!=rows[255][17],
                "Ses ve hedefe özgü katkı, tam görüş kontrolünde değişmiyor ve aynalanınca korunuyor");
        }
        static void ResolvedTargetChecks(){
            ReliableTargetChecks();
            var m=new SightForecast.ReturnBlend();
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,true);m.Complete();
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,true);
            m.ObserveTarget(42,1,1,.5,.5,null);m.Complete();
            Check(m.TargetWindows==1&&m.PartialLinks==1&&m.PartialUpdates==1&&m.Rechecked==0,
                "Eksik sahnede yalnız sonucu bilinen hedefin karşılaştırma kopyası öğreniyor");
            m.Begin(-1);m.ObserveTarget(41,.5,.5,.5,.5,false);
            m.ObserveTarget(42,1,1,.5,.5,null);m.Complete();
            m.Begin(-1);m.ObserveTarget(42,1,1,.5,.5,false);m.Complete();
            m.Begin(-2);m.ObserveTarget(41,1,1,.5,.5,false);m.Complete();
            Check(m.PartialUpdates==1&&m.Rechecked==0,
                "Eşit öngörüler, diğer sözcük ve belirsiz kalan hedef ek izi kullanmıyor");
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,false);
            m.ObserveTarget(42,.5,.5,.5,.5,true);m.Complete();
            double prior=m.LastOwn+m.LastRecentTransfer*(m.LastSplit-m.LastOwn);
            double z=.25*(1+Math.Pow(.5,.25)),p=.5+.5*(prior+z)/(1+z),q=.5+.5*(prior+.25)/1.25;
            Check(m.Rechecked==1&&Near(m.WithPartialError,(p*p+.25)/2)&&Near(m.FullOnlyError,(q*q+.25)/2)
                &&m.WithPartialError>m.FullOnlyError,
                "Aynı tam sahne önce iki geçmişle puanlanıyor, ek kanıt tersine dönüşte yanıltabiliyor");
            var rows=ResolvedTargetRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=8;j<16;j++)if(!Near(r[j],rows[i%512][j]))throw new Exception("Partial symmetry");
                if((r[6]==1||r[7]==1)&&(r[14]>=0||r[15]>=0))throw new Exception("Partial self-score");
            }
            Check(rows.Length==4096&&rows[127][8]==128&&rows[127][9]+rows[127][11]==0,
                "Tam görüş serisi yeni bağ ya da karşılaştırma üretmiyor");
            Check(rows[255][8]==64&&rows[255][9]==64&&rows[255][10]==2&&rows[255][11]==63,
                "İlk ek gözlemlerden sonra iki sözcük ayrı ayrı aynı tam sahnelerde sınanıyor");
        }
        static void CoherentTargetChecks(){
            ResolvedTargetChecks();
            var rows=CoherentTargetRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(!Near(r[22],rows[i%1024][22])||!Near(r[23],rows[i%1024][23])||
                    (r[20]<0&&(r[23]>=0||r[22]!=rows[i-1][22])))throw new Exception("Coherence clock");
            }
            Check(rows.Length==8192&&rows[127][19]<rows[127][22]&&rows[127][22]<rows[127][13]&&
                Near(rows[255][22],rows[255][19]),"Ayrı hedeflerde tutarlılık ölçütü ters bağı zayıflatıyor, aynı yöndeki bağı değiştirmiyor");
            var m=new SightForecast.ReturnBlend();double v;
            m.Begin(-1);m.ObserveTarget(41,1,1,.5,.5,false);m.Complete();
            m.Begin(-1);
            double raw=m.TargetWeights(41,out v);
            Check(raw<0&&v==0,"Bir olay kendi kendisini doğrulayarak ters bağ kuramıyor");
            m.ObserveTarget(41,1,1,.5,.5,false);m.ObserveTarget(42,1,1,.25,.25,null);m.Complete();
            m.Begin(-1);
            if(m.TargetWeights(41,out v)!=raw||v!=0)throw new Exception("Partial evidence");
            m.ObserveTarget(41,1,1,.5,.5,false);m.Complete();
            m.Begin(-1);raw=m.TargetWeights(41,out v);
            double retain=Math.Pow(.5,.25),factor=2*retain/((1+retain)*(1+retain));
            Check(raw<v&&v<0&&Near(v,raw*factor),"İki ayrı dönüş arasındaki katkı, her birinin kendi karesini dışarıda bırakıyor");
        }
        static void SignedTargetChecks(){
            CoherentTargetChecks();
            var rows=SignedTargetRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=19;j<22;j++)if(!Near(r[j],rows[i%1024][j]))throw new Exception("Sign order");
                if(r[20]<0&&(r[19]!=rows[i-1][19]||r[21]!=rows[i-1][21]))throw new Exception("Unknown sign");
                if(r[21]>r[8]||r[19]<0||r[19]>1||r[20]>1)throw new Exception("Signed score");
            }
            Check(rows.Length==8192&&rows[127][19]<rows[127][13]&&rows[255][21]==0&&
                Near(rows[255][19],rows[255][13]),"Ayrı hedeflerde ters ilişki öğrenilebiliyor, birlikte dönenlerde iki tahmin aynı kalıyor");
            foreach(bool present in new[]{false,true}){
                var m=new SightForecast.ReturnBlend();double high=present?0:1;
                for(int i=0;i<24;i++){
                    m.Begin(-1);m.ObserveTarget(41,high,high,.5,.5,present);m.Complete();
                }
                m.Begin(-1);
                if(m.SignedTargetWeight(41)>=0||m.TargetWeight(41)!=0||m.SignedTargetWeight(42)<0)
                    throw new Exception("Local sign");
                double prior=m.SignedTargetWeight(41),scene=present?.95:.05;
                m.ObserveTarget(41,high,high,scene,scene,present);
                m.ObserveTarget(42,high,high,.5,.5,null);m.Complete();
                m.Begin(-1);
                if(m.SignedTargetWeight(41)!=prior)throw new Exception("Partial sign");
                m.ObserveTarget(41,high,high,scene,scene,present);m.Complete();
                Check(m.LastSignedLoss==0&&m.LastTargetLoss>0&&m.OpposingWindows>0,
                    present?"Ters ilişki olasılığı birin üstüne çıkarmıyor":"Ters ilişki olasılığı sıfırın altına indirmiyor");
                m.Begin(-4);
                if(m.SignedTargetWeight(41)<0)throw new Exception("Sign crossed cues");
            }
        }
        static void AdaptiveTargetChecks(){
            SignedTargetChecks();
            var rows=AdaptiveTargetRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=8;j<19;j++)if(!Near(r[j],rows[i%1024][j]))throw new Exception("Share order");
                if(r[18]<0){
                    for(int j=8;j<=15;j++)if(j!=10&&r[j]!=rows[i-1][j])throw new Exception("Missing return");
                }else if(r[18]>r[10]*r[16]+(1-r[10])*r[17]+1e-12)
                    throw new Exception("Squared loss exceeds convex bound");
                bool first=r[4]==1||r[4]==(r[3]==7?4:2);
                if(first&&(r[10]!=.5||r[9]!=(r[4]==1?0:rows[i-1][9])||!Near(r[16],r[17])))
                    throw new Exception("No contrast yet");
            }
            Check(rows.Length==8192&&rows[767][11]>rows[767][12]&&rows[895][11]<rows[895][12],
                "Hedefe özgü bilginin yararı aynı sahnede iki sözcük için ayrı öğreniliyor");
            var one=new SightForecast.ReturnBlend();var two=new SightForecast.ReturnBlend();
            for(int i=0;i<48;i++){
                foreach(var m in new[]{one,two}){
                    m.Begin(-1);m.ObserveTarget(41,.75,.75,.5,.5,i<24);
                    if(m==two)m.ObserveTarget(42,.75,.75,.5,.5,i<24);
                    m.Complete();
                }
                if(!Near(one.TargetShare(-1),two.TargetShare(-1)))throw new Exception("Duplicated evidence");
            }
            Check(one.AdaptiveContrasts>0&&one.AdaptiveContrasts==two.AdaptiveContrasts&&
                Near(one.AdaptiveError,two.AdaptiveError),"İki eş hedef aynı gözlem süresini iki katına çıkarmıyor");
            double saved=one.TargetShare(-1);long steps=one.AdaptiveContrasts;
            one.Begin(-1);one.ObserveTarget(41,.5,.5,.5,.5,true);one.Complete();
            one.Begin(-1);one.ObserveTarget(41,.75,.75,.5,.5,false);
            one.ObserveTarget(42,.75,.75,.5,.5,null);one.Complete();one.Complete();
            Check(one.TargetShare(-1)==saved&&one.AdaptiveContrasts==steps&&one.TargetWindows==49,
                "Özdeş tahminler ve yarım kalan dönüş aynı sözcüğün önceki karşılaştırmasını yaşlandırmıyor");
        }
        static void TargetGainChecks(){
            AdaptiveTargetChecks();
            var rows=TargetGainRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[8]!=r[4]-(r[3]==4?Math.Floor(r[4]/4):0)||r[9]!=Math.Min(4,2*r[4]))
                    throw new Exception("Target counts");
                for(int j=8;j<14;j++)if(!Near(r[j],rows[i%640][j]))throw new Exception("Target order");
                if(r[4]<=2&&!Near(r[12],r[13]))throw new Exception("New cue used future evidence");
                if(r[12]<0&&(r[10]!=rows[i-1][10]||r[11]!=rows[i-1][11]))throw new Exception("Partial fit");
            }
            Check(rows.Length==5120&&rows[127][10]<rows[127][11]&&rows[2][12]<rows[2][13],
                "Aynı sözcük iki ayrı hedefi farklı doğrulukla öngörünce ilk tam dönüş sonraki tahmine katkı veriyor");
            var m=new SightForecast.ReturnBlend();
            m.Begin(-1);m.ObserveTarget(41,.75,.75,.5,.5,true);m.ObserveTarget(42,.75,.75,.5,.5,null);
            m.Complete();m.Complete();
            Check(m.TargetWindows==0&&m.TargetLinks==0,"Eksik hedef varken öteki hedefin ağırlığı da güncellenmiyor");
            m.Begin(-1);m.ObserveTarget(41,.75,.75,.5,.5,true);m.ObserveTarget(42,.75,.75,.5,.5,false);
            m.Complete();m.Begin(-1);
            double diff=m.TargetWeight(41)-m.TargetWeight(42);
            m.ObserveTarget(41,.5,.5,.5,.5,false);m.Complete();m.Begin(-1);
            Check(Near(diff,4.0/17)&&Near(diff,m.TargetWeight(41)-m.TargetWeight(42))&&m.TargetLinks==2,
                "Sözcük ile görüntü aynı olasılığı verince hedefin eski kanıtı yaşlanmıyor");
        }
        static void CueBoundsChecks(){
            TargetGainChecks();
            var rows=CueBoundsRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int yes=0,no=0;
                for(int j=9;j<=13;j+=4){
                    if(r[j+2]>r[j+3]||r[j+1]==0&&!Near(r[j+2],r[j+3]))throw new Exception("Cue interval");
                    if(r[j+2]>1e-12)no++;if(r[j+3]< -1e-12)yes++;
                }
                if(r[9]+r[13]!=r[4]||r[10]+r[14]!=r[8]||r[17]!=yes||r[18]!=no||
                    r[19]!=Math.Min(2,r[4]))throw new Exception("Cue grouping");
                for(int j=9;j<20;j++)if(!Near(r[j],rows[i%3200][j]))throw new Exception("Cue path");
            }
            var m=new SightForecast.ReturnBlend();
            m.Begin(-1);m.Observe(.75,.75,.5,.5,true);m.Observe(.75,.75,.5,.5,null);
            m.Complete();m.Complete();
            var a=m.Comparison(-1);
            Check(rows.Length==12800&&a.Returns==1&&a.Unresolved==1&&Near(a.Lower,-7.0/64)&&Near(a.Upper,1.0/64)&&
                m.CueCount==1&&m.Windows==0&&m.IncompleteWindows==1&&m.CueWeight(-1)==.5,
                "Eksik hedefle doğrulanan hedef aynı dönüşte değerlendiriliyor, belirsizlik öğrenme sayılmıyor");
            m.Begin(-4);m.Observe(.75,.75,.5,.5,false);m.Complete();
            Check(m.CueCount==2&&m.LowerWithoutCue==1&&m.LowerWithCue==0&&m.Comparison(-1).Upper==a.Upper,
                "Sözcük ile yalnız sahne arasındaki hata farkı başka sözcüğün geçmişine eklenmiyor");
            m.Begin();m.Observe(.75,.75,.5,.5,false);m.Complete();
            Check(m.CueCount==2&&m.Comparison(0).Returns==0,
                "Sözcük tanımlanmayan karşılaştırma için yeni bir sözcük kaydı açılmıyor");
        }
        static void ClockBoundsChecks(){
            CueBoundsChecks();
            var rows=ClockBoundsRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[10]>r[11]||r[3]==0&&!Near(r[9],r[10]))throw new Exception("Clock bounds");
                for(int j=9;j<=11;j++)if(!Near(r[j],rows[i%3200][j]))throw new Exception("Opening clocks");
            }
            var early=rows[320+127];var later=rows[320+319];
            Check(rows.Length==12800&&early[7]==112&&early[8]==16&&Near(early[9],-.002847499580)&&
                Near(early[10],-.004024764567)&&Near(early[11],.001401494747)&&Near(later[11],-.003632281620),
                "İlk 128 dönüşte eksik görüşler hata sırasını belirsiz kılıyor, 320. dönüşte iki sınır da sıfırın altında");
            var partial=rows[1600+4*320+127];var tied=rows[2*320+127];
            Check(partial[8]==16&&Near(partial[9],early[9])&&Near(partial[10],early[10])&&
                Near(partial[11],(early[10]+early[11])/2)&&tied[8]==32&&Near(tied[10],tied[11]),
                "Bilinen hedef hata aralığını daraltıyor, eşit tahminler belirsizlik eklemiyor");
        }
        static void TransferClockChecks(){
            ClockBoundsChecks();
            var rows=TransferClockRows();var score=new double[7,2,2];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=7;j<16;j++)if(!Near(r[j],rows[i%2240][j]))throw new Exception("Transfer clock replicas");
                if(r[4]>64&&r[4]<=192)for(int j=0;j<2;j++)
                    score[(int)r[3],r[4]<=128?0:1,j]+=r[11+j]/512;
            }
            int a=2*320,b=3*320;
            Check(rows.Length==17920&&rows[a+71][10]>=.5&&rows[a+72][10]<.5&&
                rows[b+90][10]<=.5&&rows[b+91][10]>.5&&rows[b+242][9]<=.5&&rows[b+243][9]>.5,
                "Sözcükler yeniden uyuştuğunda yakın geçmişten öğrenilen aktarım 92. dönüşte yarıyı geçiyor");
            Check(Math.Abs(score[2,0,1]-.181905782)<1e-8&&Math.Abs(score[3,0,1]-.083379282)<1e-8&&
                score[5,1,1]>score[5,1,0]&&score[6,0,1]>score[6,0,0],
                "Kısa geçmiş ilk değişimde yardımcı olabiliyor, sık değişimde hata artabiliyor");
            var m=new SightForecast.ReturnBlend();
            for(int k=1;k<=2;k++){
                m.Begin(-k);m.Observe(.75,.75,.5,.5,true);m.Observe(.75,.75,.5,.5,true);m.Complete();
            }
            for(int k=0;k<80;k++){
                m.Begin(-2);m.Observe(.5,.5,.5,.5,false);m.Complete();
                m.Begin(-1);m.Observe(.75,.75,.5,.5,true);m.Observe(.75,.75,.5,.5,null);m.Complete();
            }
            Check(m.Contrasts==1&&m.Windows==82&&m.IncompleteWindows==80&&Near(m.LastRecentTransfer,731.0/1165),
                "Aynı tahmini veren dönüşler, eksik hedefler ve ikinci hedef aktarım kanıtını yaşlandırmıyor");
        }
        static void SplitCueChecks(){
            TransferClockChecks();
            var rows=SplitCueRows();double[] score=new double[7];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=7;j<16;j++)if(!Near(r[j],rows[i%896][j]))throw new Exception("Transfer clock");
                if(r[3]==5&&(!Near(r[8],.5)||!Near(r[7],r[9])||!Near(r[10],.5)))
                    throw new Exception("Cue influenced its own external prior");
                if(r[4]>64)score[(int)r[3]]+=r[11]/512;
            }
            Check(rows.Length==7168&&Math.Abs(score[0]-.0625)<1e-8&&Math.Abs(score[1]-.161259871)<1e-8&&
                Math.Abs(score[2]-.196298675)<1e-8&&Math.Abs(score[3]-.274608672)<1e-8&&
                Math.Abs(score[4]-.116867329)<1e-8&&Math.Abs(score[5]-.072488526)<1e-8&&
                Math.Abs(score[6]-.161259871)<1e-8,
                "Sözcük kendi kanıtını diğer sözcüklerden gelen aktarımda yeniden kullanmıyor");
            Check(Near(rows[2][10],731.0/1165)&&Near(rows[130][10],323.0/1165)&&
                Near(rows[130][8],6.0/17)&&Near(rows[130][9],130.0/289),
                "İlk iki sonuç üçüncü tahminde aktarımın payını farklı yönlere çekiyor");
            var a=new SightForecast.ReturnBlend();
            for(int i=0;i<2;i++){
                a.Begin(-2);a.Observe(.75,.75,.5,.5,false);a.Complete();
                a.Begin(-1);a.Observe(.75,.75,.5,.5,true);a.Complete();
                a.Begin(-2);a.Observe(.25,.25,.5,.5,null);a.Complete();
                a.Begin(-1);a.Observe(.75,.75,.5,.5,true);a.Complete();
                if(i==0){
                    double x=Math.Pow(.5,.25);
                    if(!Near(a.LastOthers,(.5-x/8)/(1+x/16)))throw new Exception("Other clock");
                }
            }
            Check(a.Windows==6&&a.IncompleteWindows==2&&a.TransferError>=0,
                "Yarım gözlem iki geçmişin saatini de ilerletmiyor");
        }
        static void CueReturnChecks(){
            SplitCueChecks();
            var rows=CueReturnRows();var score=new double[5,2];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int k=7;k<14;k++)if(!Near(r[k],rows[i%640][k]))throw new Exception("Replicated cue score");
                if(r[4]>64)for(int j=0;j<2;j++)score[(int)r[3],j]+=r[j+9]/512;
            }
            Check(rows.Length==5120&&Math.Abs(score[1,1]-.171014859)<1e-8&&
                Math.Abs(score[2,1]-.202925213)<1e-8&&Math.Abs(score[4,1]-.110357414)<1e-8&&
                score[3,1]>score[3,0]&&score[0,1]<score[0,0],
                "Sözcük geçmişi zıt ilişkileri ayırıyor, iki sözcük birlikte değişince uyumu yavaşlatabiliyor");
            var a=new SightForecast.ReturnBlend();
            a.Begin(-1);a.Observe(.75,.75,.5,.5,true);a.Complete();
            double first=a.CueWeight(-1);
            a.Begin(-1);a.Observe(.25,.25,.5,.5,true);a.Observe(.75,.75,.5,.5,null);
            a.Complete();a.Complete();
            Check(a.Windows==1&&a.IncompleteWindows==1&&a.CueWeight(-1)==first&&
                a.CueWeight(-2)==a.NextRecentWeight&&a.CueWeight(-2)<first,
                "Eksik dönüş özel geçmişe dokunmuyor ve ilk kez duyulan sözcük ortak ağırlıkla başlıyor");
            for(int i=0;i<16;i++){
                a.Begin(-2);a.Observe(.5,.5,.5,.5,false);a.Complete();
            }
            Check(Near(a.CueWeight(-1),(a.NextRecentWeight+.125)/1.0625)&&a.CueWeight(-2)==a.NextRecentWeight,
                "Başka sözcükler ortak tahmini güncelliyor, ilk sözcüğün kendi kanıtını yaşlandırmıyor");
        }
        static void ReturnSoundChecks(){
            CueReturnChecks();
            var rows=ReturnSoundRows();
            var later=new double[4,2];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=6;j<14;j++)if(!Near(r[j],rows[i%256][j]))throw new Exception("Target multiplicity");
                if(r[4]<=32)continue;
                later[(int)r[3],0]+=r[8]/256;later[(int)r[3],1]+=r[9]/256;
            }
            Check(rows.Length==2048&&Math.Abs(later[1,0]-.440454291)<1e-8&&
                Math.Abs(later[1,1]-.283865797)<1e-8&&Math.Abs(later[2,1]-.108731552)<1e-8&&
                later[3,1]>later[3,0]&&later[0,1]>later[0,0],
                "Sözcük ile dönüş ilişkisi değiştiğinde yakın geçmiş daha çabuk uyum sağlıyor, sabit dizide hata artabiliyor");
            var a=new SightForecast.ReturnBlend();var b=new SightForecast.ReturnBlend();
            for(int i=0;i<7;i++){
                a.Begin();b.Begin();
                a.Observe(.75,.75,.5,.5,i<4);b.Observe(.75,.75,.5,.5,i<4);
                a.Complete();b.Complete();
                a.Begin();a.Observe(.25,.25,.5,.5,true);a.Observe(.9,.9,.1,.1,null);
                a.Complete();a.Complete();a.Begin();a.Complete();
            }
            Check(a.Windows==7&&a.IncompleteWindows==7&&a.NextRecentWeight==b.NextRecentWeight&&
                a.NextSoundWeight==b.NextSoundWeight&&a.RecentSoundError==b.RecentSoundError,
                "Eksik hedef, boş pencere veya yinelenen tamamlanma sözcük güvenini ve kanıt yaşını değiştirmiyor");
            a=new SightForecast.ReturnBlend();
            a.Begin();a.Observe(.75,.75,.5,.5,true);a.Observe(.75,.75,.5,.5,false);a.Complete();
            Check(a.NextRecentWeight==.5/1.0625&&Near(a.LastRecentLoss,.265625)&&a.LastSoundWeight==.5,
                "Aynı dönüşün iki hedefi sonucu görmeden aynı ağırlığı kullanıyor ve tek gözlem kadar öğreniyor");
        }
        static void BlendChecks(){
            ReturnSoundChecks();
            PartialReturnChecks();
            FirstPairChecks();
            var rows=BlendRows();
            double successes=0,total=0;
            foreach(var r in rows){
                double n=r[5]-1;
                if(n==0){successes=total=0;}
                // Independently refit from numbers of hits and misses.
                double w=Math.Max(0,Math.Min(1,(4+4*successes-n)/(8+2*n)));
                double loss=Math.Pow(.25+.5*w-r[6],2);
                total+=loss;successes+=r[6];
                if(!Near(w,r[7])||!Near(loss,r[8])||!Near(r[10],total/(n+1))||
                    !Near(r[11],.25)||!Near(r[12],.25)||
                    !Near(r[13],.5625-.5*successes/(n+1))||!Near(r[14],.0625+.5*successes/(n+1)))
                    throw new Exception("Prior-only return weights");
            }
            Check(rows.Length==288&&Near(rows[2][7],5.0/6)&&Near(rows[2][8],4.0/9)&&
                Near(rows[2][9],9.0/14)&&Near(rows[3][9],.5),
                "288 dönüşte ağırlık eski sonuçlarla kuruluyor, ilişki dönünce önce hata ölçülüyor ve sonra ağırlık değişiyor");
            foreach(bool distant in new[]{false,true})foreach(int first in new[]{1,2}){
                var m=new SightForecast();double t=5;
                BlendReturn(m,ref t,distant,3,first,false);
                var fit=distant?m.DistantBlend:m.DirectBlend;
                if(fit.Windows!=1||fit.NextWeight!=.5||fit.LastLoss!=.25)
                    throw new Exception("Same-window leakage");
                BlendReturn(m,ref t,distant,3,3,true);
                m.Interrupt();
                if(fit.Windows!=2||!Near(fit.NextWeight,2.0/3))throw new Exception("Unequal event weights");
                m.Clear();
                if(m.DirectBlend.Windows+m.DistantBlend.Windows!=0||m.DirectBlend.NextWeight!=.5||
                    m.DistantBlend.NextWeight!=.5)throw new Exception("Blend session");
            }
            var control=new SightForecast.ReturnBlend();
            control.Begin();control.Observe(.6,.6,.75,.25,true);control.Complete();control.Complete();
            control.Begin();control.Observe(.6,.6,.75,.25,true);control.Complete();
            Check(control.Windows==2&&control.NextWeight==.5&&Near(control.PoolError,(.25+.16)/2),
                "Aynı andaki nesneler birbirini eğitmiyor, sözcüksüz karşılaştırmanın ağırlığı bağımsız öğreniliyor");
        }
        static void DistantSceneChecks(){
            BlendChecks();
            var rows=DistantSceneRows();
            foreach(var r in rows){
                double a=r[3]==1?1.0/16:9.0/16,c=r[3]==1?4.0/9:1.0/9;
                if(!Near(r[7],a)||!Near(r[8],c)||!Near(r[9],r[6]==1?a:.25)||!Near(r[10],r[6]==1?c:.25))
                    throw new Exception("Distant controls");
            }
            Check(rows.Length==256,"256 dizide 2–13 ara sahneden sonra yalnız eski sahne ile son sahnenin aynı sözcüğe ait tahminleri karşılaştırılıyor");
            int excluded=0;
            foreach(string mode in new[]{"new","late","break","uncertain","mixed","visible","stale","flat","noOld","noRecent","direct"}){
                var m=TrainedOpening(2,8,false,false);
                if(mode=="stale"||mode=="flat"||mode=="noOld"){
                    OpeningRunExample(m,-3,90,new[]{9},2);
                    OpeningRunExample(m,mode=="flat"?-1:-3,105,new[]{8},2);
                    if(mode!="stale")OpeningRunExample(m,-2,120,new[]{8},mode=="flat"?2:0);
                }
                if(mode!="direct")OpeningRunExample(m,-2,140,new[]{10},0);
                if(mode=="break")m.Interrupt();
                if(mode=="uncertain")OpeningRunExample(m,-3,160,new[]{10},1);
                if(mode=="mixed")OpeningRunExample(m,-3,160,new[]{10,12},0);
                if(mode=="visible")OpeningRunExample(m,-3,160,new[]{41},0);
                OpeningRunExample(m,mode=="noRecent"?-3:-1,180,new[]{75},0);
                OpeningRunExample(m,-2,200,new[]{75},2);
                long before=m.DistantReturns;
                OpeningRunExample(m,-1,220,new[]{mode=="new"?12:8},2,mode=="late"?12:0);
                if(m.DistantReturns!=before||mode=="direct"&&m.Returns!=1)
                    throw new Exception("Invalid recall "+mode);
                excluded++;
            }
            Check(excluded==11,"Kesinti, eski sözcüğün kaybolduğu yeni karşılaşma ve sonradan düzeltilen açılış uzak dönüşü taklit etmiyor");
        }
        static void ReturnedOpeningChecks(){
            DistantSceneChecks();
            ReturnControlChecks();
            var rows=ReturnedOpeningRows();
            foreach(var r in rows){
                double a=(r[7]==1?1:r[0]+1)/(r[0]+2);
                double b=(r[7]==1?r[1]+1:1)/(r[1]+2);
                if(!Near(a*a,r[8])||!Near(b*b,r[9]))throw new Exception("Return loss");
            }
            Check(rows.Length==512,
                "512 dizide sınıf geri gelince iki eski beklenti aynı ilk görünümle sınanıyor, geç kare sonucu değiştirmiyor");
            int accepted=0;
            for(int mode=0;mode<10;mode++){
                var m=TrainedOpening(2,8,false,false);
                OpeningRunExample(m,mode==8?-3:-1,100,new[]{75},0);
                OpeningRunExample(m,-2,120,new[]{75},2);
                if(mode==0)m.Interrupt();
                if(mode==1)OpeningRunExample(m,-1,140,new int[0],0);
                if(mode==2)OpeningRunExample(m,-1,140,new[]{8,75},0);
                if(mode==3)OpeningRunExample(m,-1,140,new[]{8},1);
                if(mode==4)OpeningRunExample(m,-1,140,new[]{41},2);
                if(mode==5)OpeningRunExample(m,-1,140,new[]{33},0);
                if(mode==6)OpeningRunExample(m,-1,140,new[]{8},2,75);
                if(mode==7){
                    m.Start(-1,139,140,140,140,new[]{8});
                    m.Frame(141,null,true);
                }
                if(mode==9){
                    OpeningRunExample(m,-3,140,new[]{8},2);
                    OpeningRunExample(m,-2,160,new[]{8},0);
                    OpeningRunExample(m,-1,180,new[]{75},0);
                    OpeningRunExample(m,-4,200,new[]{75},2);
                }
                // Case 6 is still in the second scene after the replacement.
                if(m.Returns!=0)throw new Exception("Unusable return "+mode);
                OpeningRunExample(m,-1,220,new[]{8},2);
                if(m.Returns!=(mode==6?1:0))throw new Exception("Stale scene "+mode);
                if(m.Returns==1)accepted++;
                m.Clear();
                if(m.Returns!=0||m.ReturningError!=0||m.RecentError!=0)throw new Exception("Session end");
            }
            Check(accepted==1,"Eksik görünüm, üçüncü bağlam veya atlanan sözcük eski diziyi yeniden kullanmıyor");
        }
        static void ChangedOpeningChecks(){
            ReturnedOpeningChecks();
            ChangedOpeningDisplay();
            var rows=ChangedOpeningRows();
            foreach(var r in rows){
                double miss=(r[5]==0?1:r[0]+1)/(r[0]+2);
                if(!Near(miss*miss,r[8])||!Near(.25,r[9]))throw new Exception("Held-out opening loss");
            }
            Check(rows.Length==256,
                "256 dizide açılış sınıfı değişince ilk tahmin eski verilerle sınanıyor, tersine dönen bağ da hesaba katılıyor");
            for(int mode=0;mode<7;mode++){
                var m=TrainedOpening(2,8,false,false);
                if(mode==0)m.Interrupt();
                if(mode==1)OpeningRunExample(m,-1,100,new int[0],0);
                if(mode==2)OpeningRunExample(m,-1,100,new[]{8,75},2);
                if(mode==3)OpeningRunExample(m,-1,100,new[]{75},1);
                if(mode==4)OpeningRunExample(m,-1,100,new[]{41},2);
                if(mode==5)OpeningRunExample(m,-1,100,new[]{75},2,8);
                if(mode==6)OpeningRunExample(m,-3,100,new[]{75},2);
                if(m.Changes!=0)throw new Exception("Unusable opening "+mode);
                OpeningRunExample(m,-1,120,new[]{75,75},2);
                if(m.Changes!=(mode==5?1:0))throw new Exception("Opening reset "+mode);
            }
            var run=TrainedOpening(2,8,false,false);
            OpeningRunExample(run,-1,100,new[]{75},0);
            OpeningRunExample(run,-2,120,new[]{75},2);
            OpeningRunExample(run,-1,140,new[]{8},0);
            Check(run.Changes==2&&Near(run.ChangeWordError,(9.0/16+1.0/9)/2)&&Near(run.ChangePoolError,.25),
                "İlk sonuç yalnız sonraki açılış için öğreniliyor, geri gelen sınıf eski diziyi canlandırmıyor");
            Check(run.Returns==1&&Near(run.ReturningError,9.0/16)&&Near(run.RecentError,1.0/9),
                "İlk sınıf geri gelse de sözcük ilişkisi dönmeyebilir, iki geçmiş ayrı puanlanıyor");
            run.Clear();
            Check(run.Changes==0&&run.ChangeWordError==0&&run.ChangePoolError==0,
                "Oturum bitince değişen açılışların karşılaştırması temizleniyor");
        }
        static void SightForecastChecks(string dir){
            ChangedOpeningChecks();
            QueuedWordChecks();
            OpeningSightChecks();
            UnclearOpeningChecks();
            FieldOpeningChecks();
            SightControlChecks();
            SightPairChecks();
            MatchedSightChecks();
            TimedSightChecks();
            AcousticTimingChecks();
            var rows=SightForecastRows();
            double[] expected={.018338464085,.273488,.283852};
            for(int series=0;series<3;series++){
                double pool=0,own=0;
                for(int i=0;i<40;i++){
                    var row=rows[40*series+i];
                    if(i<2){
                        if(row[4].HasValue||row[5].HasValue)throw new Exception("First observation scored");
                        continue;
                    }
                    pool+=row[4].Value;own+=row[5].Value;
                }
                Check(Math.Abs(pool/38-.266133)<1e-6&&Math.Abs(own/38-expected[series])<1e-6,
                    "Geçmişe dayalı sözcük karşılaştırması, yapay dizi "+(series+1));
            }
            var m=new SightForecast();
            var cup=OneClass();
            m.Start(-1,18,20,20,19,new[]{41});
            m.Frame(21,cup,false);m.Frame(23,cup,false);m.Frame(26,NoClass,false);
            Check(m.Completed==1&&m.Trials(41)==0&&m.Trials(42)==1,
                "Sözcük çözüldüğünde görünen sınıf sonraki başarılara veya hatalara eklenmiyor");
            m.Start(-2,29,30,30,29,new int[0]);
            m.Frame(30,cup,false);m.Frame(32,cup,false);m.Frame(33,cup,false);m.Frame(36,cup,false);
            Check(m.Completed==2&&m.Trials(41)==0,"Geç gelen açılış karesi görünür sınıfı tahminden çıkarıyor");
            m.Start(-1,39,40,40,40,new int[0]);
            m.Frame(41,cup,false);m.Frame(41,cup,false);m.Frame(43,NoClass,false);m.Frame(46,cup,false);
            Check(m.Completed==3&&m.Trials(41)==0&&m.Hits(41)==0,
                "Tekrarlanan veya aralıklı tekil görüntüler sınıfı doğrulamıyor, yokluk da sayılmıyor");
            m.Start(-2,49,50,50,50,new int[0]);
            m.Frame(52,new[]{cup[0],cup[0]},false);m.Frame(54,NoClass,false);m.Frame(56,NoClass,false);
            Check(m.Trials(41)==0&&m.Trials(42)==4,"Tek karede aynı sınıf iki kez görünse bile tek gözlem sayılıyor");
            m.Start(-2,59,60,60,60,new int[0]);
            m.Frame(61,cup,false);m.Frame(62,cup,false);m.Frame(64,NoClass,true);m.Frame(66,cup,false);
            m.Start(-2,69,70,70,70,new int[0]);m.Frame(73.0001,cup,false);m.Frame(76,cup,false);
            m.Start(-1,79,80,80,80,new int[0]);m.Frame(83,cup,false);m.Expire(88.5);
            Check(!m.Active&&m.Completed==4&&m.Hits(41)==0,"Belirsiz alan, ölçüm boşluğu ve tek kare yarım örneği iptal ediyor");
            m.Start(-1,89,90,90,90,new int[0]);
            m.Start(-2,90,91,91,91,new int[0]);
            m.Frame(93,cup,false);m.Frame(96,cup,false);
            m.Start(-2,96,98,98,98,new int[0]);bool clip=!m.Active;
            m.Start(-2,97,98,98,96,new int[0]);
            Check(clip&&!m.Active&&m.Trials(41)==1&&m.Hits(41)==1&&m.Scored==0,
                "İlk sözcüğün aralığını paylaşan ses veya kamera kaydı ikinci örnek oluşturmuyor");
            SightExample(m,-2,110,false);
            m.Start(-1,119,120,120,120,new int[0]);
            m.Frame(121,cup,false);m.Frame(123,cup,false);
            bool waiting=m.Completed==6&&m.Scored==0;
            m.Expire(128.499);waiting&=m.Scored==0;
            m.Expire(128.5);
            Check(waiting&&m.Scored==1&&Near(m.PooledError,.25)&&Near(m.WordError,1.0/9),
                "İlk iki örnekten kurulan tahmin yeni görüntü öğrenilmeden önce ve bir kez puanlanıyor");
            m.Clear();
            Check(!m.Active&&m.Scored==0&&m.Completed==0&&m.Trials(41)==0&&m.Hits(41)==0,
                "Oturum kapanınca geçici sözcük ve sınıf sayaçları temizleniyor");
            SightIntegrationChecks();
            var bird=Fresh();
            var transient=bird.Attention.Language.LaterObjects;
            SightExample(transient,-1,20,true);
            SightExample(transient,-2,40,false);
            SightExample(transient,-1,60,true);
            transient.Start(-2,79,80,80,80,new int[0]);
            var store=new Store(System.IO.Path.Combine(dir,"nesne-tahmini"));
            store.Save(bird);
            var restored=Store.Read(store.FileName).Attention.Language.LaterObjects;
            Check(transient.PairCompared==1&&restored.PairCompared==0&&
                transient.Scored==1&&transient.Active&&!restored.Active&&restored.Compared==0&&restored.Completed==0&&
                restored.Scored==0&&restored.Trials(41)==0&&!System.IO.File.ReadAllText(store.FileName).Contains("LaterObjects"),
                "Tahminin geçici sözcük ve sınıf sayaçlarıyla açık gözlemi kayıt dosyasına taşınmıyor");
        }

        static SightForecast TailOpening(bool firstHit){
            var m=new SightForecast();
            m.Start(-1,99,100,100,100,new int[0]);
            m.Frame(102,NoClass,false);m.Frame(104,NoClass,false);
            m.Frame(105,firstHit?OneClass():NoClass,false);
            return m;
        }
        static double[][] SuccessorRows(){
            var rows=new List<double[]>();
            // Same capture times. Move delivery of the opening across
            // decode, optionally leaving a final first-window frame in flight.
            for(int tail=0;tail<3;tail++)foreach(bool late in new[]{false,true})
            foreach(bool present in new[]{false,true})for(int count=0;count<=2;count++)
            foreach(double lag in new[]{0.0,.25,.5}){
                var m=TailOpening(tail==2);
                var view=present?OneClass():NoClass;
                if(!late&&tail!=0)m.Frame(106,tail==2?OneClass():NoClass,false);
                if(!late)m.Frame(107,view,false);
                m.Start(-2,106.5,107.5-lag,107.5,late?105:107,
                    present&&!late?new[]{41}:new int[0]);
                if(late&&tail!=0)m.Frame(106,tail==2?OneClass():NoClass,false);
                if(late)m.Frame(107,view,false);
                m.Frame(107,view,false);
                if(!m.Active||m.Completed!=1)throw new Exception("No successor");
                m.Frame(109,count>=1?OneClass():NoClass,false);
                m.Frame(111,count==2?OneClass():NoClass,false);
                m.Frame(113.5,NoClass,false);
                rows.Add(new[]{(double)tail,late?.75:0,present?1:0,count,lag,m.Completed,
                    m.Trials(41),m.Hits(41),m.EarlyCount,m.LateCount,m.UncertainCount});
            }
            return rows.ToArray();
        }
        static double[][] FailedOpeningRows(){
            var rows=new List<double[]>();
            // An ambiguous capture or a long gap breaks the first window.
            // Deliver the failure and the next clear capture on either side
            // of decode at 107. All delivery lags are below 2.5 seconds.
            foreach(bool gap in new[]{false,true})foreach(bool late in new[]{false,true})
            foreach(double cap in new[]{105.875,106,106.125,106.75,107})
            foreach(bool present in new[]{false,true})for(int count=0;count<=2;count++){
                var m=new SightForecast();
                m.Start(-1,99,100,100,100,new int[0]);
                m.Frame(101.5,NoClass,false);
                if(!gap)m.Frame(103,NoClass,false);
                var view=present?OneClass():NoClass;
                if(late)m.Start(-2,106.375,106.75,107,gap?101.5:103,new int[0]);
                m.Frame(104.75,NoClass,!gap);
                m.Frame(cap,view,false);
                if(!late)m.Start(-2,106.375,106.75,107,cap,present?new[]{41}:new int[0]);
                bool open=m.Active;
                m.Frame(108.5,count>0?OneClass():NoClass,false);
                m.Frame(110.5,count>1?OneClass():NoClass,false);
                m.Frame(113,NoClass,false);
                rows.Add(new[]{gap?1.0:0,late?1:0,cap,present?1:0,count,open?1:0,
                    m.Completed,m.Trials(41),m.Hits(41),m.Trials(42)});
            }
            return rows.ToArray();
        }
        static void FailedOpeningChecks(){
            var rows=FailedOpeningRows();
            foreach(var r in rows){
                int eligible=r[2]>106?1:0;
                int trials=r[3]==0&&r[4]!=1?eligible:0;
                if(r[5]!=eligible||r[6]!=eligible||r[7]!=trials||r[8]!=(r[4]==2?trials:0)||r[9]!=eligible)
                    throw new Exception("Abandoned window "+string.Join(" ",r));
            }
            Check(rows.Length==120,
                "120 sırada yarım kalan gözlemin son karesi yeni ses için başlangıç sayılmıyor");
            int recovered=0;
            foreach(string mode in new[]{"later","expired","inside","clear","restart"}){
                var m=TailOpening(false);
                m.Frame(105.5,NoClass,true);
                if(mode=="clear")m.Clear();
                if(mode=="restart")m.Interrupt();
                if(mode=="inside")m.Start(-2,105.625,105.75,105.875,105.875,new int[0]);
                else m.Start(-2,106.125,106.75,107,105.75,new int[0]);
                if(mode=="later"||mode=="expired"){
                    m.Frame(106,NoClass,false);
                    if(m.Active||!m.AwaitingOpening)throw new Exception("Stale delayed opening");
                    if(mode=="expired")m.Expire(109.5);
                    m.Frame(106.125,NoClass,false);
                }
                if(m.Active!=(mode!="expired"))throw new Exception("Opening reset "+mode);
                recovered++;
            }
            Check(recovered==5,"Sonraki geçerli kare, süre aşımı, yeni seri ve kesinti sonrası erken ses ayrı tutuluyor");
        }
        static void SuccessorChecks(){
            FailedOpeningChecks();
            var rows=SuccessorRows();
            foreach(var r in rows){
                int first=r[0]==2?1:0,trial=r[2]==0&&r[3]!=1?1:0;
                int hits=first+(trial==1&&r[3]==2?1:0);
                if(r[5]!=2||r[6]!=1+trial||r[7]!=hits||r[8]!=hits-first||r[9]!=first||r[10]!=0)
                    throw new Exception("Cue handoff "+string.Join(" ",r));
            }
            Check(rows.Length==108,"108 zamanlamada açılışın geç teslimi bağımsız ikinci sesi kaybettirmiyor");
            int verified=0;
            foreach(string mode in new[]{"overlap","interrupt","clear","post","timeout","recover","gap","replace"}){
                var m=TailOpening(false);
                m.Start(-2,mode=="overlap"?106:106.5,107.5,107.5,105,new int[0]);
                if(mode=="interrupt")m.Interrupt();
                if(mode=="clear")m.Clear();
                if(mode=="timeout")m.Expire(110);
                if(mode=="gap")m.Frame(106,null,true);
                if(mode=="replace")m.Start(-3,107.6,107.7,107.8,105,new int[0]);
                if(mode=="recover"){
                    m.Expire(108.5);
                    if(!m.AwaitingOpening||m.Completed!=1)throw new Exception("Early expiry");
                }
                if(mode!="post")m.Frame(107,NoClass,false);
                m.Frame(109,OneClass(),false);m.Frame(111,OneClass(),false);m.Frame(113.5,NoClass,false);
                bool hit=mode=="recover"||mode=="gap"||mode=="replace";
                int prior=mode=="clear"||mode=="interrupt"||mode=="gap"?0:1;
                if(m.Active||m.AwaitingOpening||m.Hits(41)!=(hit?1:0)||m.Completed!=prior+(hit?1:0))
                    throw new Exception("Successor "+mode);
                verified++;
            }
            Check(verified==8,"Örtüşen ses, eksik başlangıç, zaman aşımı ve kamera kesintisi yeni kanıt sayılmıyor");
            int matches=0;
            foreach(bool late in new[]{false,true}){
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);TrendWord(b,'y',false,40);
                At(b,100);CameraView(b,NoClass);
                var x=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                s.Recognized(b,x,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                foreach(double t in new[]{102,104,105}){At(b,t);CameraView(b,NoClass);}
                if(!late){At(b,107);CameraView(b,NoClass);}
                At(b,107.5);
                var y=s.Begin(b,"t",clock:new WordClock(107.5,0,0,1));
                s.Recognized(b,y,new List<HeardWord>{TimedSymbol('y',.1,.7)});
                if(late){At(b,107.75);CameraView(b,NoClass,.75);}
                At(b,109);CameraView(b,OneClass());At(b,111);CameraView(b,OneClass());
                At(b,113.5);CameraView(b,NoClass);
                if(m.Completed==2&&m.Hits(41)==1&&m.Trials(41)==2)matches++;
            }
            Check(matches==2,"İki bilinen sözcüğün yapay kamera akışında 750 ms teslim farkı sonucu değiştirmiyor");
        }
        static void SightIntegrationChecks(){
            SuccessorChecks();
            var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
            TrendWord(b,'x',true,20);TrendWord(b,'y',false,40);
            for(int i=0;i<3;i++){
                double t=100+20*i;
                At(b,t);CameraView(b,NoClass);
                var e=s.Begin(b,"t",clock:new WordClock(t,0,0,1));
                s.Recognized(b,e,new List<HeardWord>{TimedSymbol(i==1?'y':'x',.1,.7)});
                if(!m.Active)throw new Exception("Timed known word was ignored");
                for(int j=1;j<=6;j++){
                    At(b,t+j);
                    CameraView(b,i==1?NoClass:OneClass());
                }
            }
            Check(m.Completed==3&&m.Hits(41)==2&&m.Scored==1&&Near(m.WordError,1.0/9),
                "Kamera ve ses saatleri gerçek giriş yolunda aynı üç yapay örneği veriyor");
            var stamp=s.LastObjectFrame;var input=new CareSignals();
            var action=b.Action;var seed=b.Seed;var target=b.Target;
            Func<bool,string> read=fresh=>CareReading.Read(b,stamp,input,fresh,false,stamp,0,false,false,stamp,0).ObjectDetail;
            string detail=read(true);
            Check(detail!=null&&detail.Contains("1 karşılaştırma")&&detail.Contains("1 ortak karşılaştırma")&&
                detail.Contains("Son iki sonuç")&&detail==read(true)&&read(false)==null&&
                b.Seed==seed&&b.Action==action&&b.Target==target&&m.Scored==1,
                "Nesne açıklaması sayıları gösteriyor, tekrar okuma karar veya yeni örnek üretmiyor");
            for(int i=0;i<5;i++){
                double t=180+i*20;
                At(b,t);CameraView(b,NoClass);
                var e=s.Begin(b,"t",clock:new WordClock(t,0,0,1));
                var token=TimedSymbol(i==0?'z':'x',.1,.7);
                if(i==1)token.OmittedEnds=new[]{double.NaN};
                var list=new List<HeardWord>{token};
                if(i==2)list.Add(TimedSymbol('y',.75,.95));
                if(i==3)token.Start=double.NaN;
                if(i==4)s.NewCameraSeries(t);
                s.Recognized(b,e,list);
                if(m.Active)throw new Exception("Ineligible cue accepted");
            }
            Check(m.Completed==3&&m.Scored==1,
                "Bilinmeyen, eksik, çok sözcüklü, zamansız veya kamera değişimini aşan ses tahmin açmıyor");
            At(b,300);CameraView(b,NoClass);
            var active=s.Begin(b,"t",clock:new WordClock(300,0,0,1));
            s.Recognized(b,active,new List<HeardWord>{TimedSymbol('x',.1,.7)});
            bool open=m.Active;
            s.NewCameraSeries(300);
            Check(open&&!m.Active&&m.Scored==1,"Kamera dizisi değişince açık karşılaştırma iptal ediliyor");
            s.Clear();
            Check(m.Scored==0,"Dil oturumu temizlenince nesne tahminleri de temizleniyor");
        }
    }
}
