using System;
using System.Collections.Generic;
using D=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static SpatialFrame MemberFrame(double at,bool covered){
            var stamp=CameraEpoch.AddSeconds(at);
            var field=new RetinalField(240,180,RetinalAim.Centre,stamp);
            return new SpatialRetina(EyeSample(0),stamp).Observe(field,covered?EyeBlock(stamp,.12,3):null,null,null);
        }
        static double[][] MemberLossRows(){
            var rows=new List<double[]>();
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var left=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(42,40,36,36)};
                var right=new BirdDetector.Proposal{Class=48,Bounds=new D.Rectangle(155,76,40,40)};
                var middle=new BirdDetector.Proposal{Class=60,Bounds=new D.Rectangle(110,80,20,20)};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,left.Bounds);
                draw.FillRectangle(D.Brushes.Crimson,right.Bounds);draw.FillRectangle(D.Brushes.Gold,middle.Bounds);
                for(int arrangement=0;arrangement<3;arrangement++)
                for(int mode=0;mode<12;mode++)
                foreach(bool timed in new[]{false,true})
                foreach(bool reversed in new[]{false,true})
                foreach(bool slow in new[]{false,true}){
                    var b=Fresh();var s=b.Attention.Language;
                    middle.Class=arrangement==2?41:60;
                    var boxes=arrangement==1?new[]{left,right,middle}:new[]{left,middle};
                    if(reversed)Array.Reverse(boxes);
                    if(arrangement==2)boxes=new[]{BirdDetector.RoomGroup(boxes)};
                    Action<double,double,int> capture=(at,delay,state)=>{
                        var start=MemberFrame(at,state==0);
                        var end=MemberFrame(at+delay,state!=2);
                        var measured=RoomItem.MeasureField(boxes,image,EyeRoom.From(start));
                        var view=EyeRoom.AtDelivery(end,measured);
                        if(state==1&&(arrangement==2?measured.Items[0].Twins==null:
                            measured.Items.Length!=view.Items.Length+1))throw new Exception("Test surface "+arrangement+" / "+mode);
                        At(b,at+delay);s.See(b,view,start.CameraAt,end.CameraAt,null);
                    };
                    bool turn=mode==6||mode>=10;
                    capture(100,.125,mode==1||mode==3?1:turn?2:0);
                    capture(101,.125,mode==2||mode==3||mode==4||mode==5?1:turn?2:0);
                    if(mode==4||mode==5)capture(102,.125,0);
                    if(mode==5)capture(103,.125,0);
                    if(turn){
                        At(b,101.25);s.RestrictSight(MemberFrame(101.25,true),b);
                        if(mode>=10)capture(102,.125,0);
                        if(mode==11)capture(103,.125,0);
                    }
                    double when=mode==4||mode==10?102.5:mode==5||mode==11?103.5:101.5;
                    At(b,when);
                    int visible=s.VisibleKinds(when).Length;
                    var episode=timed?s.Begin(b,"m",clock:new WordClock(when,0,0,.4)):s.Begin(b,"m");
                    var speech=new List<HeardWord>{timed?TimedSymbol('x',.05,.35):Symbol('x')};
                    if(!slow)s.Recognized(b,episode,speech);
                    if(mode>=7&&mode<=9)capture(when+.125*(mode-8),.5,1);
                    bool field=episode.Field!=null,example=episode.Example!=null,pair=episode.Comparison!=null;
                    At(b,when+10);if(slow)s.Recognized(b,episode,speech);s.Tick(b);
                    var learned=Learned(b,'x');
                    rows.Add(new[]{(double)arrangement,mode,reversed?1:0,slow?1:0,visible,
                        field?1:0,example?1:0,pair?1:0,learned.Voice.Heard,learned.Concepts.Mass,
                        learned.Attributes.Mass,learned.PairLink==null?0:1,episode.Camera.Incomplete?1:0,timed?1:0});
                }
            }
            return rows.ToArray();
        }
        // A camera observation starts before an intervening occlusion
        // and reaches the object decoder after the gaze has returned.
        // A complete pair was seen before the word. One surface is
        // withdrawn after onset, before processing the last capture.
        static double[][] PairClosureRows(){return PairReportSchedule(false);}
        static double[][] PairedReportsRows(){return PairReportSchedule(true);}
        static SpatialFrame WideCover(double at){
            var stamp=CameraEpoch.AddSeconds(at);
            var field=new RetinalField(240,180,RetinalAim.Centre,stamp);
            return new SpatialRetina(EyeSample(0),stamp).Observe(field,EyeBlock(stamp,.5,3),null,null);
        }
        static double[][] BothHiddenRows(){
            var rows=new List<double[]>();
            for(int cover=1;cover<=3;cover++)foreach(bool twice in new[]{false,true})
                rows.AddRange(PairReportSchedule(twice,cover));
            return rows.ToArray();
        }
        static double[][] BetweenLossRows(){
            var rows=new List<double[]>();
            foreach(double offset in new[]{.03125,.0625,.09375})foreach(int cover in new[]{2,3})
                rows.AddRange(PairReportSchedule(true,cover,offset));
            return rows.ToArray();
        }
        static double[][] CompanionAgeRows(){
            var rows=new List<double[]>();
            foreach(double second in new[]{.5,.500125,.625})foreach(int cover in new[]{2,3})
                rows.AddRange(PairReportSchedule(false,cover,0,second));
            return rows.ToArray();
        }
        static double[][] PairReportSchedule(bool twice,int cover=0,double offset=0,double second=.375){
            var rows=new List<double[]>();
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                for(int scene=0;scene<12;scene++)
                foreach(bool reversed in new[]{false,true})
                foreach(bool slow in new[]{false,true})
                foreach(bool timed in new[]{false,true})
                foreach(bool late in new[]{false,true}){
                    var b=Fresh();var s=b.Attention.Language;
                    Action<double,double,bool> capture=(at,delay,last)=>{
                        int variant=last?scene:0;
                        var left=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(variant==3?36:42,40,36,36)};
                        var mid=new BirdDetector.Proposal{Class=48,Bounds=new D.Rectangle(variant==4?106:100,70,40,40)};
                        var third=new BirdDetector.Proposal{Class=60,Bounds=new D.Rectangle(166,60,28,30)};
                        draw.Clear(D.Color.WhiteSmoke);
                        draw.FillRectangle(variant==1?D.Brushes.Gold:D.Brushes.ForestGreen,left.Bounds);
                        draw.FillRectangle(variant==2?D.Brushes.Gold:D.Brushes.Crimson,mid.Bounds);
                        var boxes=variant==5?new[]{left}:variant==6?new[]{left,mid,third}:new[]{left,mid};
                        if(variant==6)draw.FillRectangle(D.Brushes.Gold,third.Bounds);
                        if(reversed&&last)Array.Reverse(boxes);
                        var start=MemberFrame(at,false);var end=MemberFrame(at+delay,variant==11);
                        var measured=RoomItem.MeasureField(boxes,image,EyeRoom.From(start));
                        var view=EyeRoom.AtDelivery(end,measured);
                        if(variant==7)view.Items[0].Clipped=true;
                        if(variant==10)view=new RoomObservation(view.Items,true,false);
                        At(b,at+delay);s.See(b,view,start.CameraAt,end.CameraAt,null);
                    };
                    if(scene!=9)capture(CoverageOrigin-3.75,0,false);
                    capture(CoverageOrigin-2.5,0,false);
                    if(!late){
                        capture(CoverageOrigin-1.25,0,true);
                        if(twice)capture(CoverageOrigin-.25,0,false);
                    }
                    Action<double> turn=at=>{
                        At(b,at);s.RestrictSight(cover==1?WideCover(at):MemberFrame(at,true),b);
                        if(offset>0&&late&&scene!=8)
                            capture(CoverageOrigin-1.25,1.5+offset,true);
                        if(cover>=2){
                            At(b,at+.125);
                            s.RestrictSight(cover==2?WideCover(at+.125):null,b);
                        }
                        At(b,at+.25);s.RestrictSight(MemberFrame(at+.25,false),b);
                    };
                    if(scene==8)turn(CoverageOrigin-.5);
                    At(b,CoverageOrigin);
                    var word=timed?s.Begin(b,"m",clock:new WordClock(CoverageOrigin,0,0,1)):s.Begin(b,"m");
                    bool ready=word.Comparison!=null&&word.Field!=null;
                    var words=new List<HeardWord>{timed?TimedSymbol('x',.1,.7):Symbol('x')};
                    if(!slow)s.Recognized(b,word,words);
                    // The earlier measurement can arrive before the first
                    // withdrawal or between the two. The last report is clear.
                    if(twice&&late&&(offset==0||scene==8))capture(CoverageOrigin-1.25,1.375,true);
                    if(scene!=8)turn(CoverageOrigin+second-.125);
                    if(late){
                        if(twice)capture(CoverageOrigin-.25,1.125,false);
                        else capture(CoverageOrigin-1.25,2.125,true);
                    }
                    var kinds=s.VisibleKinds(b.ObservationTime);
                    bool visible=Array.IndexOf(kinds,48)>=0;
                    bool leftVisible=Array.IndexOf(kinds,41)>=0;
                    CoverageFrame(b,1.5);CoverageFrame(b,3.75);CoverageFrame(b,6);
                    At(b,CoverageOrigin+10);
                    if(slow)s.Recognized(b,word,words);
                    s.Tick(b);
                    var w=Learned(b,'x');
                    rows.Add(new[]{(double)scene,reversed?1:0,slow?1:0,timed?1:0,late?1:0,ready?1:0,
                        visible?1:0,w.Voice.Heard,w.Concepts.Mass,w.PairLink==null?0:1,b.Mind.Language.Pairs==null?0:b.Mind.Language.Pairs.Clock,
                        cover,twice?1:0,leftVisible?1:0,1000*offset,1000*second});
                }
            }
            return rows.ToArray();
        }
        static double[][] TurnDelayRows(){
            var rows=new List<double[]>();
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var left=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(42,40,36,36)};
                var middle=new BirdDetector.Proposal{Class=48,Bounds=new D.Rectangle(100,70,40,40)};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,left.Bounds);
                draw.FillRectangle(D.Brushes.Crimson,middle.Bounds);
                foreach(bool reversed in new[]{false,true})
                foreach(bool slow in new[]{false,true})
                foreach(bool turn in new[]{false,true})
                foreach(bool late in new[]{false,true})
                foreach(bool second in new[]{false,true})
                for(int token=0;token<3;token++){
                    var b=Fresh();var s=b.Attention.Language;
                    var boxes=reversed?new[]{middle,left}:new[]{left,middle};
                    Action<double,double> capture=(at,delay)=>{
                        var start=MemberFrame(at,false);
                        var end=MemberFrame(at+delay,false);
                        var measured=RoomItem.MeasureField(boxes,image,EyeRoom.From(start));
                        At(b,at+delay);s.See(b,EyeRoom.AtDelivery(end,measured),start.CameraAt,end.CameraAt,null);
                    };
                    capture(101,.125);
                    At(b,101.25);s.RestrictSight(MemberFrame(101.25,turn),b);
                    At(b,101.5);s.RestrictSight(MemberFrame(101.5,false),b);
                    if(late)capture(101.1875,.375);
                    capture(102,.125);
                    if(second)capture(103,.125);
                    double when=second?103.5:102.5;
                    At(b,when);
                    var episode=token==2?s.Begin(b,"m"):s.Begin(b,"m",clock:new WordClock(when,0,0,when-101));
                    var speech=new List<HeardWord>{token==2?Symbol('x'):
                        token==0?TimedSymbol('x',.26,.375):TimedSymbol('x',1.2,1.4)};
                    if(!slow)s.Recognized(b,episode,speech);
                    int visible=s.VisibleKinds(when).Length;
                    At(b,when+10);if(slow)s.Recognized(b,episode,speech);s.Tick(b);
                    var learned=Learned(b,'x');
                    rows.Add(new[]{turn?1.0:0,late?1:0,second?1:0,token,reversed?1:0,slow?1:0,visible,
                        episode.Comparison==null?0:1,learned.Voice.Heard,learned.Concepts.Mass,
                        learned.PairLink==null?0:1,episode.Camera.Incomplete?1:0});
                }
            }
            return rows.ToArray();
        }
        // Two visible classes can stand for either two or three objects.
        // The middle object becomes hidden between the second and third images.
        static double[][] TwinTurnRows(){
            var rows=new List<double[]>();
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var left=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(42,40,36,36)};
                var right=new BirdDetector.Proposal{Class=48,Bounds=new D.Rectangle(155,76,40,40)};
                var middle=new BirdDetector.Proposal{Class=60,Bounds=new D.Rectangle(110,80,20,20)};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,left.Bounds);
                draw.FillRectangle(D.Brushes.Crimson,right.Bounds);draw.FillRectangle(D.Brushes.Gold,middle.Bounds);
                foreach(int kind in new[]{41,73})
                for(int arrangement=0;arrangement<3;arrangement++)
                foreach(bool reversed in new[]{false,true})
                foreach(bool slow in new[]{false,true})
                foreach(bool repeat in new[]{false,true})
                foreach(bool early in new[]{false,true}){
                    var b=Fresh();var s=b.Attention.Language;
                    left.Class=kind;middle.Class=arrangement==2?kind:60;
                    var group=BirdDetector.RoomGroup(reversed?new[]{middle,left}:new[]{left,middle});
                    var boxes=arrangement==0?new[]{left,right}:arrangement==1?
                        new[]{left,middle,right}:new[]{group,right};
                    if(reversed)Array.Reverse(boxes);
                    for(int i=0;i<4;i++){
                        if(i==2){
                            At(b,101.25);s.RestrictSight(MemberFrame(101.25,true),b);
                            if(repeat){At(b,101.5);s.RestrictSight(MemberFrame(101.5,true),b);}
                        }
                        double at=100+i;
                        var start=MemberFrame(at,i>=2);var end=MemberFrame(at+.125,i>=2);
                        var view=RoomItem.MeasureField(boxes,image,EyeRoom.From(start));
                        At(b,at+.125);s.See(b,EyeRoom.AtDelivery(end,view),start.CameraAt,end.CameraAt,null);
                    }
                    At(b,103.5);
                    int visible=s.VisibleKinds(103.5).Length;
                    var episode=s.Begin(b,"m",clock:new WordClock(103.5,0,0,2.5));
                    var speech=new List<HeardWord>{early?TimedSymbol('x',.26,.375):TimedSymbol('x',1.26,1.375)};
                    if(!slow)s.Recognized(b,episode,speech);
                    At(b,113.5);if(slow)s.Recognized(b,episode,speech);s.Tick(b);
                    var learned=Learned(b,'x');
                    rows.Add(new[]{(double)arrangement,reversed?1:0,slow?1:0,repeat?1:0,early?1:0,visible,
                        episode.Field==null?0:1,learned.Voice.Heard,learned.Concepts.Mass,
                        learned.PairLink==null?0:1,episode.Camera.Incomplete?1:0,kind});
                }
            }
            return rows.ToArray();
        }
        // A forecast needs two sightings of a class. A gaze update is
        // neither a camera capture nor an observation of an empty room.
        static double[][] ForecastGapRows(){
            var rows=new List<double[]>();
            foreach(int kind in new[]{41,63,64,79})
            foreach(bool repeat in new[]{false,true})
            foreach(bool neighbour in new[]{false,true})
            for(int mode=0;mode<10;mode++){
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);
                At(b,99.8);CameraView(b,NoClass);
                At(b,100);
                var word=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                s.Recognized(b,word,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                var mid=CoverItem(kind,1,1);mid.Bounds=new D.Rectangle(110,80,20,20);
                var left=CoverItem(kind,0,1);left.Bounds=new D.Rectangle(42,40,36,36);
                var right=CoverItem(48,1,1);right.Bounds=new D.Rectangle(155,76,40,40);
                var first=mid;
                if(mode==7){
                    first=CoverItem(kind,0,1);first.Twins=new[]{left,mid};
                    first.Bounds=D.Rectangle.Union(left.Bounds,mid.Bounds);
                }
                Action<double,double,RoomItem> view=(when,delay,item)=>{
                    var items=new List<RoomItem>();
                    if(item!=null)items.Add(item);
                    if(neighbour&&when<=102)items.Add(right);
                    At(b,when);CameraView(b,items.ToArray(),delay);
                };
                view(101,0,first);
                if(mode==6)view(101.1875,0,mid);
                At(b,101.25);s.RestrictSight(MemberFrame(101.25,mode!=0),b);
                if(repeat){At(b,101.375);s.RestrictSight(MemberFrame(101.375,mode!=0),b);}
                At(b,101.5);s.RestrictSight(MemberFrame(101.5,false),b);
                if(mode>=3&&mode<=5)view(101.6875,mode==3?.5:.0625,mid);
                if(mode>=8)view(101.75,mode==8?.5:.501,mid);
                view(102,0,mode==7?left:mode==5||mode>=8?null:mid);
                view(103,0,mode==2?mid:null);
                for(int j=104;j<=106;j++)view(j,0,null);
                rows.Add(new[]{(double)kind,mode,repeat?1:0,neighbour?1:0,m.Completed,m.Trials(kind),m.Hits(kind),
                    m.Trials(48),m.Hits(48),m.EarlyCount,m.LateCount,m.UncertainCount});
            }
            return rows.ToArray();
        }
        static double[][] LastTwinRows(){return TwinCoverRows(false);}
        static double[][] ClippedTwinRows(){return TwinCoverRows(true);}
        static double[][] TwinCoverRows(bool clipped){
            var rows=new List<double[]>();
            foreach(int kind in new[]{41,63,64,79})foreach(bool reverse in new[]{false,true})
            foreach(bool neighbour in new[]{false,true})foreach(bool again in new[]{false,true})
            for(int mode=0;mode<5;mode++){
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);
                At(b,99.8);CameraView(b,NoClass);
                At(b,100);
                var word=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                s.Recognized(b,word,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                var mid=CoverItem(kind,1,1);mid.Bounds=new D.Rectangle(110,80,20,20);
                var left=CoverItem(kind,0,1);left.Bounds=new D.Rectangle(clipped?74:69,80,16,20);
                if(clipped)mid.Bounds=new D.Rectangle(150,80,16,20);
                var right=CoverItem(48,1,1);right.Bounds=new D.Rectangle(185,76,26,28);
                var pair=CoverItem(kind,0,1);pair.Twins=reverse?new[]{mid,left}:new[]{left,mid};
                pair.Bounds=D.Rectangle.Union(left.Bounds,mid.Bounds);
                Action<double,double,RoomItem> view=(when,delay,item)=>{
                    var items=new List<RoomItem>();
                    if(item!=null)items.Add(item);
                    if(neighbour&&when<=102)items.Add(right);
                    At(b,when);CameraView(b,items.ToArray(),delay);
                };
                view(101,0,pair);
                var small=MemberFrame(101.25,true);
                var stamp=CameraEpoch.AddSeconds(101.375);
                var field=new RetinalField(240,180,RetinalAim.Centre,stamp);
                var wide=new SpatialRetina(EyeSample(0),stamp).Observe(field,EyeBlock(stamp,.21,3),null,null);
                var partial=EyeRoom.VisiblePart(small,pair);
                if(partial==null||partial==pair||(partial.Twins!=null)!=clipped||
                    EyeRoom.VisiblePart(small,left)==null||EyeRoom.VisiblePart(wide,pair)!=null||
                    EyeRoom.VisiblePart(wide,right)==null)throw new Exception("Twin geometry");
                At(b,101.25);s.RestrictSight(small,b);
                At(b,101.375);s.RestrictSight(mode==0?small:wide,b);
                if(again){At(b,101.4375);s.RestrictSight(mode==0?small:wide,b);}
                At(b,101.5);s.RestrictSight(MemberFrame(101.5,false),b);
                if(mode>=3)view(101.875,mode==3?.501:.5,left);
                view(102,0,mode>=3?null:left);
                view(103,0,mode==2?left:null);
                for(int j=104;j<=106;j++)view(j,0,null);
                rows.Add(new[]{(double)kind,mode,reverse?1:0,neighbour?1:0,again?1:0,m.Completed,
                    m.Trials(kind),m.Hits(kind),m.Trials(48),m.Hits(48),m.EarlyCount,m.UncertainCount});
            }
            return rows.ToArray();
        }
        // Hide each side in turn. At least one rectangle is visible in
        // every individual view, but no member survives both masks.
        static SpatialFrame SideMask(double at,double shift){
            var stamp=CameraEpoch.AddSeconds(at);
            var field=new RetinalField(240,180,RetinalAim.Centre,stamp);
            var block=EyeBlock(stamp,.13,3);
            var points=block.Parts[0].Points;
            for(int i=0;i<points.Length;i++)points[i].X+=shift;
            return new SpatialRetina(EyeSample(0),stamp).Observe(field,block,null,null);
        }
        static void AlternatingCoverChecks(){
            var left=CoverItem(41,0,1);left.Bounds=new D.Rectangle(74,80,16,20);
            var right=CoverItem(41,1,1);right.Bounds=new D.Rectangle(150,80,16,20);
            var pair=CoverItem(41,0,1);pair.Twins=new[]{left,right};
            pair.Bounds=D.Rectangle.Union(left.Bounds,right.Bounds);
            int withheld=0,kept=0;
            foreach(double shift in new[]{.10,-.10})foreach(bool swap in new[]{false,true}){
                var a=SideMask(101.3,shift);var b=SideMask(101.4,swap?-shift:shift);
                var p=EyeRoom.VisiblePart(a,pair);var q=EyeRoom.VisiblePart(b,pair);
                if(p==null||q==null||p.Twins!=null||q.Twins!=null||(p.Bounds==q.Bounds)==swap)
                    throw new Exception("Alternating geometry");
                var f=new SightForecast();
                f.Start(-1,99,99.8,100,99.9,new int[0]);
                f.Frame(101,new[]{pair},false);
                f.RetainBounds(41,EyeRoom.VisiblePart(MemberFrame(101.25,true),pair));
                f.Restrict(a,101.3);f.Restrict(b,101.4);
                f.Frame(102,new[]{left},false);
                for(int i=103;i<=106;i++)f.Frame(i,new RoomItem[0],false);
                if(f.Completed!=1||f.Trials(41)!=(swap?0:1))throw new Exception("Alternating masks");
                if(f.Trials(41)==0)withheld++;else kept++;
            }
            Check(withheld==2&&kept==2,"Bakışla gizlenen eş, yeni kamera karesi olmadan öbür eşin yerini alamıyor");
        }
        static void LastTwinChecks(){
            AlternatingCoverChecks();
            CheckTwinCover(LastTwinRows(),false);
            CheckTwinCover(ClippedTwinRows(),true);
        }
        static void CheckTwinCover(double[][] rows,bool clipped){
            foreach(var r in rows){
                int mode=(int)r[1],hit=mode==1||mode==4?0:1,uncertain=mode==2?1:0;
                if(r[5]!=1||r[6]!=hit||r[7]!=hit||r[8]!=1||r[9]!=r[3]||
                    r[10]!=hit-uncertain+r[3]||r[11]!=uncertain)throw new Exception("Last member "+String.Join(",",r));
            }
            Check(rows.Length==160,clipped?
                "160 dizide kısmen görünen iki nesne de kaybolunca aradaki kesinti korunuyor":
                "160 dizide son eşin de görüşten çıkması yalnız ilgili sınıfın görsel sürekliliğini kesiyor");
        }
        static void CompanionAgeChecks(){
            CheckSecondLoss(CompanionAgeRows(),
                "İkinci nesnenin görünürlüğü sözcükten sonra sona erince eski karşılaştırma korunuyor, güncel görüş uzamıyor");
        }
        static void BetweenLossChecks(){
            CompanionAgeChecks();
            CheckSecondLoss(BetweenLossRows(),
                "İki nesne sırayla görüşten çıkarken araya giren aynı ölçüm çifti koruyor, çelişkili veya eksik kare korumuyor");
        }
        static void CheckSecondLoss(double[][] rows,string label){
            int retained=0,controls=0;
            foreach(var r in rows){
                if(r[7]!=1)throw new Exception("Repeated sound");
                if(r[0]==0&&r[11]==2){
                    if(r[6]!=0||r[13]!=0||r[8]!=1||r[9]!=1||r[10]!=1)
                        throw new Exception("Comparison across two turns "+string.Join(" ",r));
                    retained++;
                }else if(r[4]==1){
                    if(r[8]!=0||r[9]!=0||r[10]!=0)throw new Exception("Lost conflict "+string.Join(" ",r));
                    controls++;
                }
            }
            Check(rows.Length==1152&&retained==48&&controls==552,label);
        }
        static void BothHiddenChecks(){
            BetweenLossChecks();
            var rows=BothHiddenRows();
            int retained=0,controls=0;
            foreach(var r in rows){
                if(r[7]!=1)throw new Exception("Sound duplicated");
                if(r[0]==0&&r[11]<3){
                    if(r[6]!=0||r[13]!=0||r[8]!=1||r[9]!=1||r[10]!=1)
                        throw new Exception("Lost or visible comparison "+string.Join(" ",r));
                    retained++;
                }else if(r[4]==1){
                    if(r[8]!=0||r[9]!=0||r[10]!=0)throw new Exception("Unsupported withdrawal "+string.Join(" ",r));
                    controls++;
                }
            }
            Check(rows.Length==1152&&retained==64&&controls==544,
                "İki nesne de görüşten çıkınca önceki karşılaştırma korunuyor, eksik kare ikinci kaybı doğrulamıyor");
        }
        static void PairedReportsChecks(){
            BothHiddenChecks();
            var rows=PairedReportsRows();
            int retained=0,controls=0;
            foreach(var r in rows){
                if(r[6]!=0||r[7]!=1)throw new Exception("View or sound duplicated");
                if(r[0]==0){
                    if(r[5]!=1||r[8]!=1||r[9]!=1||r[10]!=1)throw new Exception("Lost comparison "+string.Join(" ",r));
                    retained++;
                }else if(r[4]==1){
                    if(r[8]!=0||r[9]!=0||r[10]!=0)throw new Exception("Conflict bypassed "+string.Join(" ",r));
                    controls++;
                }
            }
            Check(rows.Length==192&&retained==16&&controls==88,
                "Görüş kesilmeden önce ve sonra ulaşan iki özdeş rapor eski çifti bir kez koruyor, ara çelişkiyi atlamıyor");
        }
        static void PairClosureChecks(){
            PairedReportsChecks();
            var rows=PairClosureRows();
            int retained=0,controls=0;
            foreach(var r in rows){
                if(r[6]!=0||r[7]!=1)throw new Exception("View or sound duplicated");
                if(r[0]==0){
                    if(r[5]!=1||r[8]!=1||r[9]!=1||r[10]!=1)throw new Exception("Lost pair "+string.Join(" ",r));
                    retained++;
                }else if(r[4]==1){
                    if(r[8]!=0||r[9]!=0||r[10]!=0)throw new Exception("Unsupported pair "+string.Join(" ",r));
                    controls++;
                }
            }
            Check(rows.Length==192&&retained==16&&controls==88,
                "Sözcükten sonra tek üye kaybolunca geç gelen aynı çift bir kez sayılıyor, eksik veya değişmiş çift eklenmiyor");
        }
        static void MemberLossChecks(){
            PairClosureChecks();
            LastTwinChecks();
            var gaps=ForecastGapRows();
            int withheld=0,ambiguous=0;
            foreach(var r in gaps){
                int mode=(int)r[1];
                int seen=mode==1||mode==5||mode==8?0:1;
                int uncertain=mode==2||mode==4?1:0;
                if(r[4]!=1||r[5]!=seen||r[6]!=seen||r[7]!=1||r[8]!=r[3]||
                    r[9]!=r[3]+seen-uncertain||r[10]!=0||r[11]!=uncertain)
                    throw new Exception("Sight interruption "+String.Join(",",r));
                withheld+=1-seen;ambiguous+=uncertain;
            }
            Check(gaps.Length==160&&withheld==48&&ambiguous==32,
                "160 dizide bakış kesilince tekil görüntüler birleşmiyor, diğer sınıf ve zamanında alınan kareler korunuyor");
            var twinRows=TwinTurnRows();
            int countedFields=0;
            foreach(var r in twinRows){
                bool eligible=r[0]==0||r[4]==0;
                if(r[5]!=2||r[6]!=1||r[7]!=1||r[8]!=(eligible?1:0)||r[9]!=(eligible?1:0)||r[10]!=0)
                    throw new Exception("View multiplicity "+String.Join(",",r));
                if(eligible)countedFields++;
            }
            Check(twinRows.Length==96&&countedFields==64,
                "96 dizide sınıf listesi aynı kalsa da üç nesnenin görünümü iki nesneye ait sözcük kanıtı olmuyor");
            var turns=TurnDelayRows();
            int acceptedTurns=0;
            foreach(var r in turns){
                bool turn=r[0]==1,second=r[2]==1;
                bool compared=!turn||second,learnedPair=!turn||second&&r[3]!=0;
                // Even if the last pre-turn image finished processing
                // afterwards, one new capture cannot confirm the lost class.
                if(r[6]!=(turn&&!second?1:2)||r[7]!=(compared?1:0)||r[8]!=1||
                    r[9]!=(learnedPair?1:0)||r[10]!=(learnedPair?1:0)||r[11]!=0)
                    throw new Exception("Delayed pair "+String.Join(",",r));
                if(learnedPair)acceptedTurns++;
            }
            Check(turns.Length==96&&acceptedTurns==64,
                "96 dizide geç ulaşan görüntü dönüşten sonraki görünüme eklenmiyor, iki yeni kare sonraki sözcüğü destekliyor");
            var rows=MemberLossRows();
            int counted=0;
            foreach(var r in rows){
                int mode=(int)r[1];bool accepted=mode==0||mode==5||mode==9||mode==11;
                bool pair=r[0]==1;
                if(r[4]!=(pair?2:1)||r[5]!=(accepted?1:0)||r[6]!=(accepted&&!pair?1:0)||
                    r[7]!=(accepted&&pair?1:0)||r[8]!=1||r[9]!=(accepted?1:0)||
                    r[10]!=(accepted&&!pair?1:0)||r[11]!=(accepted&&pair?1:0))
                    throw new Exception("Word field after member loss "+String.Join(",",r));
                if(accepted)counted++;
            }
            // Losing one of two members removes the unique word example,
            // not the fact that class 41 was already present.
            var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
            TrendWord(b,'x',true,20);
            var view=MemberFrame(99.8,true);
            var l=CoverItem(41,1,1);l.Bounds=new D.Rectangle(42,40,20,20);
            var c=CoverItem(41,2,2);c.Bounds=new D.Rectangle(110,80,20,20);
            var both=new RoomItem{Class=41,Twins=new[]{l,c}};
            var only=EyeRoom.AtDelivery(view,new RoomObservation(new[]{both}));
            At(b,98.6);CameraView(b,new[]{l});
            At(b,99.8);s.See(b,only,view.CameraAt,view.CameraAt,null);
            At(b,100);
            var word=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
            s.Recognized(b,word,new List<HeardWord>{TimedSymbol('x',.1,.7)});
            for(int j=1;j<=6;j++){
                At(b,100+j);CameraView(b,j<=2?OneClass(41):NoClass);
            }
            Check(only.LostMember&&!only.LostAtDelivery&&word.Example==null&&word.Field==null&&
                m.Completed==1&&m.Trials(41)==0&&m.Trials(42)==1,
                "Biri örtülen iki eşin sınıfı sonradan beliren nesne sayılmıyor");
            Check(rows.Length==288&&counted==96,
                "288 dizide dönüş veya örtülme sonrası eksik nesne tekil örnek ya da ikili karşılaştırma üretmiyor, duyulan sözcük ve görünür sınıflar korunuyor");
        }
    }
}
