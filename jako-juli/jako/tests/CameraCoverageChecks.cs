using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Times are relative to the onset of a synthetic utterance. A null
        // delivery is different from a camera frame containing no objects.
        const double CoverageOrigin=1000.25;
        static void CoverageFrame(Bird b,double time,bool objectSeen=false,double delay=0,double? stamp=null){
            At(b,CoverageOrigin+time);
            var objects=objectSeen?new[]{new RoomItem{Class=41,X=.15}}:new RoomItem[0];
            CameraView(b,objects,delay,TimeSpan.FromSeconds(stamp??(20+time-delay)));
        }
        static Bird CoverageTrial(Action<Bird> frames,bool initial=true,bool slow=false){
            var b=Fresh();var scenes=b.Attention.Language;
            for(int i=0;i<40;i++)TrendWord(b,i%2==0?'x':'y',i%2==0,100+20*i);
            At(b,CoverageOrigin);
            if(initial)CoverageFrame(b,0);
            var item=scenes.Begin(b,"s",false,true);
            var tokens=new List<HeardWord>{Symbol('x')};
            if(!slow)scenes.Recognized(b,item,tokens);
            scenes.Mark(b,Surrounding.Water);scenes.Mark(b,Surrounding.OtherBird);
            frames(b);
            At(b,CoverageOrigin+10);
            if(slow)scenes.Recognized(b,item,tokens);
            scenes.Tick(b);return b;
        }
        static bool CoverageResult(Bird b,int trials,int hits){
            var memory=b.Mind.Language;var pool=memory.ReceptivePool;
            var unit=memory.Lookup(Symbol('x').Key).Receptive;var link=TrendLink(b);
            return unit.Trials[0]==21&&unit.Trials[1]==1&&unit.Trials[2]==trials&&
                pool.Windows[0]==41&&pool.Windows[1]==1&&pool.Windows[2]==20+trials&&
                pool.Present[TrendCue]==hits&&pool.Present[1]==1&&pool.Present[4]==1&&
                link.Hits==hits&&link.Probes==trials-1&&Near(link.Trend.Rate,hits==trials?1:.875);
        }
        static void CameraCoverageChecks(string dir){
            var empty=CoverageTrial(b=>{for(int i=1;i<=6;i++)CoverageFrame(b,i);});
            var visible=CoverageTrial(b=>{for(int i=1;i<=6;i++)CoverageFrame(b,i,true);});
            Check(CoverageResult(empty,21,20)&&CoverageResult(visible,21,21),
                "Güncel boş kareler de doğrulanan nesne de birer görsel deneme, altı kare tek karşılaşma");
            var missing=CoverageTrial(b=>{});
            var late=CoverageTrial(b=>{CoverageFrame(b,5);CoverageFrame(b,6);});
            var duplicate=CoverageTrial(b=>{for(int i=1;i<=6;i++)CoverageFrame(b,i,false,0,20);});
            var inactive=CoverageTrial(b=>{for(int i=1;i<=6;i++)CoverageFrame(b,i);},false);
            Check(new[]{missing,late,duplicate,inactive}.All(b=>CoverageResult(b,20,20)),
                "Kopuk, tekrarlanan ve başlangıçta eksik görüntü görsel bağı zayıflatmıyor, olay ve ekran ölçümü korunuyor");
            var lost=CoverageTrial(b=>{CoverageFrame(b,1,true);CoverageFrame(b,2,true);});
            var broken=CoverageTrial(b=>{CoverageFrame(b,1);CoverageFrame(b,4.125,true);CoverageFrame(b,5,true);});
            Check(CoverageResult(lost,20,20)&&CoverageResult(broken,20,20)&&
                lost.Mind.Language.Lookup(Symbol('x').Key).Scenes[TrendCue]>missing.Mind.Language.Lookup(Symbol('x').Key).Scenes[TrendCue],
                "Kesinti öncesi ve sonrasındaki olumlu görüntü de sınama dışı, asıl konuşma bağlamı korunuyor");
            var exact=CoverageTrial(b=>CoverageFrame(b,3));
            var early=CoverageTrial(b=>CoverageFrame(b,2.875));
            var gap=CoverageTrial(b=>CoverageFrame(b,3.125));
            Check(CoverageResult(exact,21,20)&&CoverageResult(early,20,20)&&CoverageResult(gap,20,20),
                "Üç saniye sınırı iki uçta da kesirli yakalama zamanıyla ölçülüyor");
            var within=CoverageTrial(b=>CoverageFrame(b,5.375,false,2.375));
            var expired=CoverageTrial(b=>CoverageFrame(b,5.5,false,2.5));
            var stale=CoverageTrial(b=>CoverageFrame(b,4,false,2));
            Check(CoverageResult(within,21,20)&&CoverageResult(expired,20,20)&&CoverageResult(stale,20,20),
                "Teslim saati yakalama yerine geçmiyor, 2,5 saniyede süresi dolan kare kanıt olmuyor");
            var restarted=CoverageTrial(b=>{
                CoverageFrame(b,3);b.Attention.Language.NewCameraSeries(b.ObservationTime);
                CoverageFrame(b,4,false,0,0);CoverageFrame(b,5,false,0,1);
            });
            var finished=CoverageTrial(b=>{
                CoverageFrame(b,3);At(b,CoverageOrigin+6.125);b.Attention.Language.NewCameraSeries(b.ObservationTime);
            },true,true);
            Check(CoverageResult(restarted,20,20)&&CoverageResult(finished,21,20),
                "Kamera saati sıfırlanınca açık gözlem iptal oluyor, bitmiş ve çözüm bekleyen gözlem korunuyor");
            Action<Bird> delayed=b=>{
                CoverageFrame(b,2);CoverageFrame(b,4,true);
                At(b,CoverageOrigin+7);b.Attention.Language.Tick(b);
                CoverageFrame(b,7.25,true,1.5);
            };
            var quick=CoverageTrial(delayed);var slow=CoverageTrial(delayed,true,true);
            var edge=CoverageTrial(b=>{CoverageFrame(b,2);CoverageFrame(b,4,true);CoverageFrame(b,6,true,.25);});
            Check(CoverageResult(quick,21,21)&&CoverageResult(slow,21,21)&&CoverageResult(edge,21,21),
                "Altıncı saniyeden önce yakalanan geç onay hızlı ve yavaş çözülen sözcüklere aynı kanıtı veriyor");
            var pair=Fresh();var context=pair.Attention.Language;
            CoverageFrame(pair,-1,true);CoverageFrame(pair,0,true);
            var first=context.Begin(pair,"a");context.NewCameraSeries(pair.ObservationTime);
            var blind=context.Begin(pair,"b");CoverageFrame(pair,1);
            var second=context.Begin(pair,"c");CoverageFrame(pair,3);CoverageFrame(pair,5);
            At(pair,CoverageOrigin+10);
            context.Recognized(pair,second,new List<HeardWord>{Symbol('z')});
            context.Recognized(pair,blind,new List<HeardWord>{Symbol('y')});
            context.Recognized(pair,first,new List<HeardWord>{Symbol('x')});context.Tick(pair);
            var m=pair.Mind.Language;
            Check(m.ReceptivePool.Windows[0]==3&&m.ReceptivePool.Windows[2]==1&&m.ReceptivePool.Present[TrendCue]==0&&
                m.Lookup(Symbol('z').Key).Receptive.Trials[2]==1&&(blind.Sensors&ReceptiveMemory.Camera)==0,
                "İç içe konuşmalardan yalnız yeni diziyi gören ölçülüyor, eski görüntü ve zaman damgası taşınmıyor");
            IncompleteCoverageChecks();
            CameraDeliveryChecks(dir);
        }
        // A word can still be waiting for its decoder, or already be
        // committed while a camera capture from the same interval arrives.
        static double[][] SeriesBoundaryRows(){
            var rows=new List<double[]>();
            foreach(bool reset in new[]{false,true})foreach(bool prior in new[]{false,true})
            foreach(bool visible in new[]{false,true})for(int shift=0;shift<4;shift++)
            for(int decode=0;decode<3;decode++){
                var b=Fresh();var scenes=b.Attention.Language;
                CoverageFrame(b,0);
                var item=scenes.Begin(b,"s",false,true);
                var words=new List<HeardWord>{Symbol('x')};
                if(decode==0)scenes.Recognized(b,item,words);
                scenes.Mark(b,Surrounding.Water);scenes.Mark(b,Surrounding.OtherBird);
                CoverageFrame(b,1.5,prior);CoverageFrame(b,3.125,prior);
                At(b,CoverageOrigin+6.125);scenes.Tick(b);
                At(b,CoverageOrigin+6.25);
                if(reset)scenes.NewCameraSeries(b.ObservationTime);
                At(b,CoverageOrigin+6.375);
                if(decode==1)scenes.Recognized(b,item,words);
                scenes.Tick(b);
                double second=5.375+.125*shift;
                CoverageFrame(b,6.5,visible,2);
                CoverageFrame(b,6.75,visible,6.75-second);
                At(b,CoverageOrigin+10);
                if(decode==2)scenes.Recognized(b,item,words);
                scenes.Tick(b);
                var memory=b.Mind.Language;
                var w=memory.Lookup(words[0].Key);
                rows.Add(new[]{reset?1.0:0,prior?1:0,visible?1:0,second,decode,
                    w.Scenes[TrendCue],w.Support[TrendCue],memory.Background[TrendCue],
                    memory.CueExposure[TrendCue],memory.ReceptivePool.Present[TrendCue],
                    w.Scenes[1],w.Scenes[4],w.Voice.Heard});
            }
            return rows.ToArray();
        }
        static double[][] OpeningContextRows(){
            var rows=new List<double[]>();
            // Change delivery only. The final pre-word frame can sustain
            // an older track, confirm a new one, or show an empty field.
            for(int mode=0;mode<4;mode++)foreach(bool slow in new[]{false,true})
            foreach(bool extra in new[]{false,true})
            foreach(double delivery in new[]{-.125,.03125,.0625,.09375}){
                var b=Fresh();var scenes=b.Attention.Language;
                bool old=mode<2,shown=mode%2==0;
                if(old){
                    foreach(double t in new[]{-7.5,-6.25,-5,-3.75})CoverageFrame(b,t,true);
                    if(!shown)CoverageFrame(b,-1.25,true);
                }else{
                    CoverageFrame(b,-3.625,true);
                    if(!shown)CoverageFrame(b,-2.375,true);
                }
                double cap=shown?(old?-1.25:-2.375):-.25;
                if(delivery<0)CoverageFrame(b,cap,shown);
                At(b,CoverageOrigin);
                var word=scenes.Begin(b,"s",false,true);
                scenes.Mark(b,Surrounding.Water);scenes.Mark(b,Surrounding.OtherBird);
                var tokens=new List<HeardWord>{Symbol('x')};
                if(!slow)scenes.Recognized(b,word,tokens);
                if(delivery>=0)CoverageFrame(b,delivery,shown,delivery-cap);
                // Additional views of an already visible object do not
                // introduce a second encounter after the word.
                CoverageFrame(b,.5,extra&&shown);
                CoverageFrame(b,3,extra&&shown);CoverageFrame(b,5.5);CoverageFrame(b,6);
                At(b,CoverageOrigin+10);
                if(slow)scenes.Recognized(b,word,tokens);
                scenes.Tick(b);
                var memory=b.Mind.Language;var w=memory.Lookup(tokens[0].Key);
                rows.Add(new[]{(double)mode,slow?1:0,extra?1:0,cap,delivery<0?cap:delivery,
                    w.Scenes[TrendCue],w.Support[TrendCue],memory.Background[TrendCue],
                    memory.CueExposure[TrendCue],memory.ReceptivePool.Present[TrendCue],
                    w.Scenes[1],w.Scenes[4],w.Voice.Heard});
            }
            return rows.ToArray();
        }
        // Two captures precede an interruption. Only processing order
        // changes. The final row of the time grid can settle after Learn.
        static double[][] PriorFeatureRows(){
            var rows=new List<double[]>();
            OpeningSchedule(rows,.25,.875,false);
            return rows.ToArray();
        }
        static double[][] OpeningAgeRows(){
            var rows=new List<double[]>();
            foreach(double lost in new[]{.25,.5,.500125,.625,.875})
                foreach(bool two in new[]{false,true})OpeningSchedule(rows,lost,1.125,two);
            return rows.ToArray();
        }
        // Capture at -1.25. With two reports, the second is captured
        // exactly at onset and is always an unchanged, clear image.
        static void OpeningSchedule(List<double[]> rows,double lost,double arrival,bool two){
            for(int scene=0;scene<10;scene++)
            foreach(bool slow in new[]{false,true})foreach(bool timed in new[]{false,true})
            foreach(bool late in new[]{false,true}){
                if(scene==9&&lost!=.25)continue; // one pre-word withdrawal control
                var b=Fresh();var s=b.Attention.Language;
                Action<double> original=t=>{
                    At(b,CoverageOrigin+t);CameraView(b,new[]{CoverItem(41,1,1)});
                };
                if(scene!=7)original(-3.75);
                original(-2.5);
                Action<double> last=when=>{
                    At(b,CoverageOrigin+when);
                    var item=CoverItem(41,scene==1?2:1,scene==2?2:1,scene==3?0:50);
                    if(scene==3)item.X=-.85;
                    if(scene==5)item.Clipped=true;
                    var items=scene==4?new[]{item,CoverItem(55,2,1,100)}:scene==6?new RoomItem[0]:new[]{item};
                    var stamp=CameraEpoch.AddSeconds(CoverageOrigin-1.25);
                    s.See(b,new RoomObservation(items,scene==8,false),stamp,
                        stamp.AddSeconds(when+1.25),null);
                };
                Action<double> final=when=>{
                    At(b,CoverageOrigin+when);
                    var stamp=CameraEpoch.AddSeconds(CoverageOrigin);
                    s.See(b,new[]{CoverItem(41,1,1)},stamp,stamp.AddSeconds(when),null);
                };
                if(!late)last(-1.25);
                Action<double> hide=t=>{
                    At(b,CoverageOrigin+t);s.RestrictSight(CoverFrame(CoverageOrigin+t,.14),b);
                    At(b,CoverageOrigin+t+.25);s.RestrictSight(CoverFrame(CoverageOrigin+t+.25,0),b);
                };
                if(scene==9)hide(-.5);
                if(two&&!late)final(0);
                At(b,CoverageOrigin);
                var word=timed?s.Begin(b,"s",clock:new WordClock(CoverageOrigin,0,0,1)):s.Begin(b,"s");
                var words=new List<HeardWord>{timed?TimedSymbol('x',.1,.7):Symbol('x')};
                bool qualified=word.Example!=null&&word.Field!=null;
                if(!slow)s.Recognized(b,word,words);
                if(two&&late)last(.125);
                if(scene!=9)hide(lost);
                if(late){
                    if(two)final(arrival);else last(arrival);
                }
                int visible=s.VisibleKinds(b.ObservationTime).Count(k=>k==41);
                CoverageFrame(b,1.5);CoverageFrame(b,3.75);CoverageFrame(b,6);
                At(b,CoverageOrigin+10);
                if(slow)s.Recognized(b,word,words);
                s.Tick(b);
                var w=Learned(b,'x');
                rows.Add(new[]{(double)scene,slow?1:0,timed?1:0,late?1:0,qualified?1:0,visible,
                    w.Voice.Heard,w.Attributes.Mass,w.Concepts.Mass,w.Scenes[TrendCue],
                    b.Mind.Language.ReceptivePool.Present[TrendCue],scene==9?-.5:lost,two?1:0});
            }
        }
        static double[][] PriorSightRows(){
            var rows=new List<double[]>();
            for(int mode=0;mode<5;mode++)
            foreach(bool turn in new[]{false,true})foreach(bool slow in new[]{false,true})
            foreach(bool gap in new[]{false,true})foreach(bool third in new[]{false,true})
            foreach(bool late in new[]{false,true}){
                var b=Fresh();var s=b.Attention.Language;
                double first=new[]{-2.75,-1.875,-.75,1.25,4.5}[mode];
                double second=new[]{-1.5,-1.5,.5,2.5,5.75}[mode];
                double hide=new[]{-.75,.125,1.25,3.25,6.25}[mode];
                double arrival=late?hide+.375:second;
                var steps=new SortedDictionary<double,Action>();
                Action<double,double,bool> frame=(t,received,seen)=>steps.Add(received,()=>{
                    At(b,CoverageOrigin+received);
                    CameraView(b,seen?new[]{CoverItem(41,1,1)}:new RoomItem[0],received-t);
                });
                if(mode>=3)frame(-.25,-.25,false);
                if(mode==4)frame(2.25,2.25,false);
                frame(first,first,true);
                if(gap)frame(second-.125,arrival-.125,false);
                frame(second,arrival,true);
                if(third)frame(second+.125,arrival+.125,true);
                steps.Add(hide,()=>{
                    At(b,CoverageOrigin+hide);
                    s.RestrictSight(CoverFrame(CoverageOrigin+hide,turn?.14:0),b);
                });
                steps.Add(hide+.1875,()=>{
                    At(b,CoverageOrigin+hide+.1875);
                    s.RestrictSight(CoverFrame(CoverageOrigin+hide+.1875,0),b);
                });
                SpeechEpisode word=null;var speech=new List<HeardWord>{Symbol('x')};
                steps.Add(0,()=>{
                    At(b,CoverageOrigin);word=s.Begin(b,"s",false,true);
                    if(!slow)s.Recognized(b,word,speech);
                    s.Mark(b,Surrounding.Water);s.Mark(b,Surrounding.OtherBird);
                });
                if(mode<2)frame(1,1,false);
                if(mode<3)frame(3,3,false);
                if(mode<4){frame(5,5,false);frame(6,6,false);}
                steps.Add(6.125,()=>{At(b,CoverageOrigin+6.125);s.Tick(b);});
                int visible=-1;
                steps.Add(hide+.5625,()=>visible=s.VisibleKinds(b.ObservationTime).Length);
                foreach(var run in steps.Values)run();
                At(b,CoverageOrigin+10);
                if(slow)s.Recognized(b,word,speech);
                s.Tick(b);
                var m=b.Mind.Language;var w=m.Lookup(Symbol('x').Key);
                rows.Add(new[]{(double)mode,turn?1:0,slow?1:0,gap?1:0,third?1:0,first,second,hide,arrival,
                    visible,w.Scenes[TrendCue],w.Support[TrendCue],m.Background[TrendCue],
                    m.CueExposure[TrendCue],w.Receptive.Trials[2],m.ReceptivePool.Present[TrendCue],
                    w.Scenes[1],w.Scenes[4],w.Voice.Heard});
            }
            return rows.ToArray();
        }
        static double[][] AcrossTurnRows(){
            var rows=new List<double[]>();
            foreach(bool blocked in new[]{false,true})foreach(bool present in new[]{false,true})
            foreach(bool second in new[]{false,true})foreach(bool slow in new[]{false,true})
            foreach(double delivery in new[]{-1.5,-.375,.25,.75}){
                var b=Fresh();var s=b.Attention.Language;
                Action<double,double,bool> frame=(t,delay,show)=>{
                    At(b,CoverageOrigin+t);
                    var other=CoverItem(55,0,1,100);
                    CameraView(b,show?new[]{CoverItem(41,1,1),other}:new[]{other},delay);
                };
                frame(-5,0,true);frame(-3.5,0,true);
                if(delivery< -1)frame(delivery,0,present);
                At(b,CoverageOrigin-.75);
                s.RestrictSight(CoverFrame(CoverageOrigin-.75,blocked?.14:0),b);
                At(b,CoverageOrigin-.5);
                s.RestrictSight(CoverFrame(CoverageOrigin-.5,0),b);
                if(delivery> -1&&delivery<0)frame(delivery,delivery+1.5,present);
                At(b,CoverageOrigin);var word=s.Begin(b,"s",false,true);
                var wordsAtTurn=new List<HeardWord>{Symbol('x')};
                if(!slow)s.Recognized(b,word,wordsAtTurn);
                s.Mark(b,Surrounding.Water);s.Mark(b,Surrounding.OtherBird);
                if(delivery>0)frame(delivery,delivery+1.5,present);
                frame(1,0,true);
                int seen=s.VisibleKinds(b.ObservationTime).Contains(41)?1:0;
                int neighbour=s.VisibleKinds(b.ObservationTime).Contains(55)?1:0;
                if(second)frame(2.5,0,true);
                CoverageFrame(b,3);CoverageFrame(b,5);CoverageFrame(b,6);
                At(b,CoverageOrigin+10);
                if(slow)s.Recognized(b,word,wordsAtTurn);
                s.Tick(b);
                var m=b.Mind.Language;var w=m.Lookup(Symbol('x').Key);
                rows.Add(new[]{blocked?1.0:0,present?1:0,second?1:0,slow?1:0,delivery,
                    seen,neighbour,w.Scenes[TrendCue],w.Support[TrendCue],
                    w.Receptive.Trials[2],m.ReceptivePool.Present[TrendCue],
                    w.Scenes[1],w.Scenes[4],w.Voice.Heard});
            }
            return rows.ToArray();
        }
        static void OpeningAgeChecks(){
            var rows=OpeningAgeRows();
            int retained=0,current=0,absent=0;
            foreach(var r in rows){
                if(r[6]!=1)throw new Exception("Repeated acoustic input");
                if(r[0]==0){
                    if(r[4]!=1||r[5]!=0||r[7]!=1||r[8]!=1||r[10]!=1||
                        !Near(r[9],.18+.82*Math.Exp(-3.75/18)))throw new Exception("Lost feature");
                    retained++;
                }else if(r[3]==1){
                    // The shifted patch can stay inside the new visual field.
                    // It never qualifies as a restored, withdrawn object.
                    if(r[5]>0){
                        if(r[0]!=3||r[12]!=1)throw new Exception("Unexpected live track");
                        current++;
                    }else{
                        if(r[7]!=0||r[8]!=0)throw new Exception("Unsupported feature");
                        absent++;
                    }
                }
            }
            Check(rows.Length==736&&retained==80&&current==20&&absent==308,
                "Sözcük anındaki ölçüm yaşlanınca ve iki kare geç gelince özgün bağ korunuyor, kayıp nesne geri eklenmiyor");
        }
        static void PriorFeatureChecks(){
            OpeningAgeChecks();
            var rows=PriorFeatureRows();
            int retained=0;
            foreach(var r in rows){
                if(r[6]!=1)throw new Exception("Acoustic count");
                if(r[0]==0){
                    if(r[4]!=1||r[5]!=0||r[7]!=1||r[8]!=1||r[10]!=1||
                        !Near(r[9],.18+.82*Math.Exp(-3.75/18)))throw new Exception("Frozen evidence");
                    retained++;
                }else if(r[3]==1&&(r[5]!=0||r[7]!=0||r[8]!=0))
                    throw new Exception("Unqualified surface "+string.Join(" ",r));
            }
            Check(rows.Length==80&&retained==8,
                "Sözcükten sonra kaybolan tek yüzeyde eski ölçüm korunuyor, çelişkili veya eksik kare özellik kazandırmıyor");
        }
        static void PriorSightChecks(){
            PriorFeatureChecks();
            var rows=PriorSightRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                bool interrupted=r[1]==1,blank=r[3]==1,confirmed=!blank||r[4]==1;
                double stamp=r[6]+(blank?.125:0);
                double expected=confirmed?1-Math.Abs(stamp)/15:0;
                bool absent=r[0]==0&&interrupted;
                if(confirmed&&stamp<0&&!absent)
                    expected=Math.Max(expected,.18+.82*Math.Exp((blank?r[6]:r[5])/18));
                if(r[9]!=(confirmed&&!interrupted?1:0)||r[14]!=(absent?0:1)||
                    r[15]!=(confirmed&&!absent?1:0)||r[16]!=1||r[17]!=1||r[18]!=1)
                    throw new Exception("Historical view "+string.Join(" ",r));
                for(int j=10;j<=13;j++)if(!Near(expected,r[j])||!Near(r[j],rows[i-i%2][j]))
                    throw new Exception("Historical evidence "+string.Join(" ",r));
            }
            Check(rows.Length==160,"160 sırada kesinti öncesi iki gerçek kare aynı sözcük kanıtını koruyor, geçmiş görüntü yeniden görünür olmuyor");
        }
        static void AcrossTurnChecks(){
            PriorSightChecks();
            var rows=AcrossTurnRows();
            foreach(var r in rows){
                bool interrupted=r[0]==1,earlier=r[1]==1,second=r[2]==1;
                bool continuous=earlier&&!interrupted;
                double trial=interrupted&&earlier?0:1;
                double expected=continuous?.18+.82*Math.Exp(-5.0/18):second?1-2.5/15:1-3.5/15;
                if(r[5]!=(continuous?1:0)||r[6]!=1||!Near(r[7],expected)||!Near(r[8],expected)||
                    r[9]!=trial||r[10]!=(continuous||second?trial:0)||r[11]!=1||r[12]!=1||r[13]!=1)
                    throw new Exception("Sight across a turn "+string.Join(" ",r));
            }
            Check(rows.Length==64,"64 zamanlamada kaybolan sınıfın eski karesi yeni bakışı doğrulamıyor, yanındaki nesnenin izi kesilmiyor");
        }
        static void OpeningContextChecks(){
            AcrossTurnChecks();
            var rows=OpeningContextRows();
            double[] expected={.18+.82*Math.Exp(-7.5/18),0,.18+.82*Math.Exp(-3.625/18),1-2.375/15};
            foreach(var r in rows){
                for(int j=5;j<=8;j++)if(!Near(expected[(int)r[0]],r[j]))
                    throw new Exception("Opening context "+string.Join(" ",r));
                if(r[9]!=1-r[0]%2||r[10]!=1||r[11]!=1||r[12]!=1)
                    throw new Exception("Opening count "+string.Join(" ",r));
            }
            Check(rows.Length==64,"64 teslimde açılış görüntüsü ile eski nesne izi ayrı tutuluyor, aynı nesneye tekrar bakmak kanıt eklemiyor");
        }
        static void SeriesBoundaryChecks(){
            OpeningContextChecks();
            var rows=SeriesBoundaryRows();
            int isolated=0,late=0;
            foreach(var r in rows){
                double expected=r[1]==1?1-3.125/15:r[0]==0&&r[2]==1?1-r[3]/15:0;
                for(int j=5;j<=8;j++)if(!Near(expected,r[j]))
                    throw new Exception("Camera context "+string.Join(" ",r));
                if(r[9]!=(expected>0?1:0)||r[10]!=1||r[11]!=1||r[12]!=1)
                    throw new Exception("Other modalities "+string.Join(" ",r));
                if(r[1]==0&&r[2]==1){if(r[0]==1)isolated++;else late++;}
            }
            Check(rows.Length==96&&isolated==12&&late==12,
                "96 zamanlamada yeni kamera dizisi eski sözcüğe kanıt yazmıyor, aynı dizide geciken doğrulama korunuyor");
        }
        static void CameraDeliveryChecks(string dir){
            SeriesBoundaryChecks();
            int hits=0,empty=0,misses=0,unknown=0,wrong=0;
            foreach(bool slow in new[]{false,true})foreach(bool visible in new[]{false,true})
            for(int n=0;n<20;n++){
                double delay=.125*n;
                var result=CoverageTrial(b=>{
                    for(int i=1;i<=4;i++){
                        CoverageFrame(b,1.25*i+delay,visible&&i>=3,delay);
                        b.Attention.Language.Tick(b);
                    }
                },true,slow);
                if(CoverageResult(result,20,20))unknown++;
                else if(CoverageResult(result,21,21)){if(visible)hits++;else wrong++;}
                else if(CoverageResult(result,21,20)){if(!visible)empty++;else misses++;}
                else wrong++;
            }
            Check(hits==40&&empty==40&&misses==0&&unknown==0&&wrong==0,
                "80 teslim dizisinde olumlu "+hits+", boş "+empty+", yanlış yokluk "+misses+", ölçülemeyen "+unknown+", diğer hata "+wrong);
            int correct=0;
            foreach(bool slow in new[]{false,true})
            foreach(double capture in new[]{5.999,6,6.001})
            foreach(double delivery in new[]{8.499,8.5,8.501}){
                var result=CoverageTrial(b=>{
                    CoverageFrame(b,2);CoverageFrame(b,4,true);
                    At(b,CoverageOrigin+7);b.Attention.Language.Tick(b);
                    CoverageFrame(b,delivery,true,Math.Round(delivery-capture,3));
                },true,slow);
                bool valid=capture<=6&&Math.Round(delivery-capture,3)<2.5;
                if(CoverageResult(result,21,valid?21:20))correct++;
            }
            Check(correct==18,"Yakalama sınırı dahil, 2,5 saniye teslim sınırı hariç, 18 sınır koşulunda gelecekten görüntü sızmıyor");
            var earlyReset=CoverageTrial(b=>{
                CoverageFrame(b,2);CoverageFrame(b,4,true);
                At(b,CoverageOrigin+5.999);b.Attention.Language.NewCameraSeries(b.ObservationTime);
            });
            var frozen=CoverageTrial(b=>{
                CoverageFrame(b,2);CoverageFrame(b,4);
                At(b,CoverageOrigin+6);b.Attention.Language.NewCameraSeries(b.ObservationTime);
                CoverageFrame(b,6.125,true,1,0);CoverageFrame(b,6.25,true,.5,1);
            });
            Check(CoverageResult(earlyReset,20,20)&&CoverageResult(frozen,21,20),
                "Sınırdan bir milisaniye önce sıfırlama ölçümü iptal ediyor, sınırda kapanan ölçüme yeni dizi eklenmiyor");
            var outOfOrder=CoverageTrial(b=>{
                CoverageFrame(b,2);CoverageFrame(b,4,true);
                CoverageFrame(b,6.125);CoverageFrame(b,6.5,true,1);
            });
            Check(CoverageResult(outOfOrder,21,20),
                "Daha yeni kareden sonra teslim edilen eski kare sıralı görüntü geçmişini değiştirmiyor");
            var during=Fresh();var scenes=during.Attention.Language;
            CoverageFrame(during,0);var item=scenes.Begin(during,"s",false,true);
            scenes.Recognized(during,item,new List<HeardWord>{Symbol('x')});
            CoverageFrame(during,2);CoverageFrame(during,4,true);
            At(during,CoverageOrigin+7);scenes.Tick(during);
            var storage=new Store(Path.Combine(dir,"gorsel-bekleme"));storage.Save(during);
            var saved=Store.Read(storage.FileName);
            var previous=saved.Mind.Language.Lookup(Symbol('x').Key);
            At(saved,CoverageOrigin+10);saved.Attention.Language.Tick(saved);
            Check(previous.Voice.Heard==1&&previous.Receptive.Trials.SequenceEqual(new long[]{1,1,0})&&
                saved.Mind.Language.ReceptivePool.Windows.SequenceEqual(new long[]{1,1,0}),
                "Görsel kanıt beklerken kayıt geçerli, sözcük ve ekran zamanında işlendi, yükleme eksik görüntüyü yokluk saymıyor");
            CoverageFrame(during,8.375,true,2.375);
            At(during,CoverageOrigin+8.5);scenes.Tick(during);scenes.Tick(during);
            storage.Save(during);var restored=Store.Read(storage.FileName);
            var word=restored.Mind.Language.Lookup(Symbol('x').Key);
            Check(word.Voice.Heard==1&&word.Receptive.Trials.SequenceEqual(new long[]{1,1,1})&&
                word.Receptive.Links.Single(l=>l.Cue==TrendCue).Hits==1,
                "Geciken kanıt tek görsel denemeyle kayda geçiyor, aynı sözcük ve olay yeniden yazılmıyor");
            CameraOverlapChecks();
            SerialCameraCadence();
            CameraSamplingStudy();
        }
        // Approximate RoomVision's single worker. A busy detector cannot
        // start another inference every 1.25 s when its own work takes longer.
        static void SerialCameraCadence(){
            int correct=0,empty=0,wrong=0,single=0,unseen=0,unsupported=0,unknown=0;
            foreach(bool slow in new[]{false,true})foreach(bool visible in new[]{false,true})
            for(int n=0;n<20;n++){
                double delay=.125*n;int observed=0;
                var result=CoverageTrial(b=>{
                    double next=1.25;
                    for(int tick=1;tick<=32;tick++){
                        double t=Math.Round(tick*.22,3);
                        if(t+1e-9<next)continue;
                        next=t+Math.Max(1.25,delay);
                        bool shown=visible&&t>=3.75;
                        if(shown&&t<=6)observed++;
                        CoverageFrame(b,t+delay,shown,delay);b.Attention.Language.Tick(b);
                    }
                },true,slow);
                if(!visible){if(CoverageResult(result,21,20))empty++;else wrong++;}
                else if(observed>=2){if(CoverageResult(result,21,21))correct++;else wrong++;}
                else{
                    if(observed==1)single++;else unseen++;
                    if(CoverageResult(result,20,20))unknown++;
                    else if(CoverageResult(result,21,20))unsupported++;
                    else wrong++;
                }
            }
            Check(correct==26&&empty==40&&wrong==0&&single==10&&unseen==4,
                "Tek işleyicide iki karede görülen "+correct+" nesne ve "+empty+" boş dizi doğru, tek kare "+single+
                ", örneklenmeyen "+unseen+", yokluk sayılan "+unsupported+", belirsiz "+unknown);
        }
        static void CameraOverlapChecks(){
            foreach(bool reverse in new[]{false,true}){
                var b=Fresh();var scenes=b.Attention.Language;
                CoverageFrame(b,0);var first=scenes.Begin(b,"a");
                if(!reverse)scenes.Recognized(b,first,new List<HeardWord>{Symbol('x')});
                CoverageFrame(b,1);var second=scenes.Begin(b,"b");
                scenes.Recognized(b,second,new List<HeardWord>{Symbol('y')});
                var repeated=scenes.Begin(b,"c");
                scenes.Recognized(b,repeated,new List<HeardWord>{Symbol('y'),Symbol('z')});
                CoverageFrame(b,3);CoverageFrame(b,5,true);
                At(b,CoverageOrigin+7);scenes.Tick(b);
                CoverageFrame(b,8.125,true,1.625);
                At(b,CoverageOrigin+10);
                if(reverse)scenes.Recognized(b,first,new List<HeardWord>{Symbol('x')});
                scenes.Tick(b);scenes.Tick(b);
                var m=b.Mind.Language;
                Check(m.ReceptivePool.Windows.SequenceEqual(new long[]{2,0,2})&&m.ReceptivePool.Present[TrendCue]==1&&
                    !m.Lookup(Symbol('x').Key).Receptive.Links.Any(l=>l.Cue==TrendCue)&&
                    m.Lookup(Symbol('y').Key).Receptive.Links.Single(l=>l.Cue==TrendCue).Hits==1&&
                    m.Lookup(Symbol('z').Key).Voice.Heard==1&&m.Lookup(Symbol('z').Key).Receptive.Trials.Sum()==0,
                    "6,5 saniyedeki doğrulama yalnız ikinci pencereye giriyor, kısmi tekrar ek oy almıyor · "+(reverse?"ters sıra":"normal sıra"));
            }
            var cleared=CoverageTrial(b=>{
                CoverageFrame(b,2);CoverageFrame(b,4,true);
                At(b,CoverageOrigin+7);b.Attention.Language.Tick(b);b.Attention.Language.Clear();
                CoverageFrame(b,7.25,true,1.5);
            });
            Check(CoverageResult(cleared,20,20),"Algı oturumu temizlenince bekleyen kamera ölçümü sonraki oturuma taşınmıyor");
        }
    }
}
