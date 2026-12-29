using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static double[][] FieldOpeningRows(){
            var rows=new List<double[]>();
            var sample=CoverFrame(99.8,0);
            var partial=CoverFrame(99.9,.035);
            var hidden=CoverFrame(99.9,.14);
            var room=EyeRoom.From(sample);
            using(var image=room.Field.ForObjects())
            foreach(int kind in new[]{41,63,64,79})
            for(int mode=0;mode<9;mode++)
            for(int result=0;result<2;result++){
                var a=new BirdDetector.Proposal{Class=kind,Confidence=.95f,Bounds=new Rectangle(50,30,44,38)};
                var other=new BirdDetector.Proposal{Class=42,Confidence=.84f,Bounds=a.Bounds};
                var proposals=mode==0?new BirdDetector.Proposal[0]:mode==1||mode==6?
                    new[]{a,other}:new[]{a};
                var input=RoomItem.MeasureField(proposals,image,mode==8?EyeRoom.From(hidden):room);
                var view=EyeRoom.AtDelivery(mode==2?partial:mode==7?hidden:sample,input);
                var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                TrendWord(b,'x',true,20);
                At(b,98.6);CameraView(b,mode>=3&&mode<=5?new[]{CoverItem(kind,0,1)}:NoClass);
                At(b,99.8);s.See(b,view,sample.CameraAt,sample.CameraAt,null);
                if(mode==4||mode==5){At(b,99.9);s.RestrictSight(hidden,b);}
                if(mode==5||mode==6){At(b,99.95);CameraView(b,NoClass);}
                At(b,100);
                var visible=s.VisibleKinds(100);
                var word=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                s.Recognized(b,word,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                int open=m.Active?1:0;
                for(int j=1;j<=6;j++){
                    At(b,100+j);CameraView(b,result==1&&j<=2?OneClass(kind):NoClass);
                }
                rows.Add(new[]{(double)kind,mode,result,input.Items.Length,view.Items.Length,visible.Length,open,
                    m.Completed,m.Trials(kind),m.Hits(kind),m.Trials(42),view.Unresolved?1:0,view.LostAtDelivery?1:0});
            }
            return rows.ToArray();
        }

        static void FieldOpeningChecks(){
            var rows=FieldOpeningRows();
            int done=0,eligible=0,hits=0;
            foreach(var r in rows){
                int mode=(int)r[1];
                int complete=mode==1||mode==2||mode==7?0:1;
                int trial=mode==3||mode==4?0:complete;
                if(r[6]!=complete||r[7]!=complete||r[8]!=trial||r[9]!=trial*r[2]||r[10]!=complete||
                    r[5]!=(mode==3?1:0)||r[11]!=(mode==1||mode==2||mode==6?1:0)||
                    r[12]!=(mode==2||mode==7?1:0))
                    throw new Exception("Opening field "+string.Join(",",r));
                done+=complete;eligible+=trial;hits+=(int)r[9];
            }
            Check(rows.Length==72&&done==48&&eligible==32&&hits==16,
                "72 durumda çekimden sonra kaybolma, örtülme, belirsiz alan ve açık boş alan ayrılıyor");
            int orders=0;
            var sample=CoverFrame(101,0);var room=EyeRoom.From(sample);
            using(var image=room.Field.ForObjects()){
                var first=new BirdDetector.Proposal{Class=41,Bounds=new Rectangle(50,30,44,38)};
                var second=new BirdDetector.Proposal{Class=42,Bounds=first.Bounds};
                foreach(bool reversed in new[]{true,false}){
                    var field=RoomItem.MeasureField(reversed?new[]{first,second}:new[]{second,first},image,room);
                    var view=EyeRoom.AtDelivery(sample,field);
                    var b=Fresh();var s=b.Attention.Language;var m=s.LaterObjects;
                    TrendWord(b,'x',true,20);At(b,100);CameraView(b,NoClass);
                    var episode=s.Begin(b,"t",clock:new WordClock(100,0,0,1));
                    s.Recognized(b,episode,new List<HeardWord>{TimedSymbol('x',.1,.7)});
                    if(!m.Active)throw new Exception("Clear opening");
                    At(b,101);s.See(b,view,sample.CameraAt,sample.CameraAt,null);
                    for(int j=2;j<=6;j++){At(b,100+j);CameraView(b,NoClass);}
                    if(m.Completed!=0||m.Active||m.AwaitingOpening||s.VisibleKinds(106).Length!=0)
                        throw new Exception("Ambiguous result was scored");
                    orders++;
                }
            }
            Check(orders==2,"Sonuç sırasında tüm adaylar çelişirse iki sırada da yokluk öğrenilmiyor");
        }
    }
}
