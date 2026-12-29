using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static void UncertainFrame(Bird b,double t,int problem,double delay=0){
            At(b,CoverageOrigin+t+delay);
            var stamp=CameraEpoch.AddSeconds(CoverageOrigin+t);
            b.Attention.Language.See(b,new RoomObservation(NoClass,problem==0,problem==1),
                stamp,stamp.AddSeconds(delay),TimeSpan.FromSeconds(20+t));
        }
        static double[][] IncompleteCoverageRows(){
            var rows=new List<double[]>();
            foreach(bool slow in new[]{false,true})
            for(int problem=0;problem<2;problem++)
            for(int scene=0;scene<12;scene++){
                var b=Fresh();var s=b.Attention.Language;
                for(int i=0;i<40;i++)TrendWord(b,i%2==0?'x':'y',i%2==0,100+20*i);
                if(scene==3||scene==4){
                    UncertainFrame(b,-.5,problem);
                    if(scene==4)CoverageFrame(b,-.25);
                }else if(scene==8||scene==9){
                    At(b,CoverageOrigin-1.5);CameraView(b,new[]{CoverItem(41,0,1)});
                    At(b,CoverageOrigin-.4);CameraView(b,new[]{CoverItem(41,0,1)});
                    At(b,CoverageOrigin-.2);s.RestrictSight(CoverFrame(CoverageOrigin-.2,.14),b);
                    if(s.VisibleKinds(b.ObservationTime).Length!=0)throw new Exception("Stale track");
                    if(scene==9)CoverageFrame(b,-.1);
                }else CoverageFrame(b,scene==10||scene==11?-1:0);
                At(b,CoverageOrigin);
                var item=s.Begin(b,"s",false,true);
                var tokens=new List<HeardWord>{Symbol('x')};
                if(!slow)s.Recognized(b,item,tokens);
                s.Mark(b,Surrounding.Water);s.Mark(b,Surrounding.OtherBird);
                if(scene==10||scene==11)UncertainFrame(b,-.5,problem,1);
                if(scene==11)CoverageFrame(b,.75,false,1);
                if(scene==1)UncertainFrame(b,3,problem);
                else {
                    if(scene==5)CoverageFrame(b,1,true);
                    CoverageFrame(b,2,scene==5);
                    if(scene==2||scene==5)UncertainFrame(b,3,problem);
                    CoverageFrame(b,4);
                    if(scene==6||scene==7)UncertainFrame(b,scene==6?6:6.125,problem,.25);
                }
                At(b,CoverageOrigin+10);
                if(slow)s.Recognized(b,item,tokens);
                s.Tick(b);
                var word=b.Mind.Language.Lookup(Symbol('x').Key);
                var link=TrendLink(b);
                int count=(int)word.Receptive.Trials[2],hits=(int)link.Hits;
                if(!CoverageResult(b,count,hits))throw new Exception("Independent sources "+scene);
                rows.Add(new[]{(double)scene,problem,slow?1:0,count-20,hits-20,
                    link.Trend.Rate,(link.ResolvedTrend??link.Trend).Rate,word.Scenes[TrendCue]});
            }
            return rows.ToArray();
        }
        static void IncompleteCoverageChecks(){
            var rows=IncompleteCoverageRows();
            int counted=0;
            foreach(var r in rows){
                int scene=(int)r[0];
                bool eligible=scene==0||scene==4||scene==7||scene==9||scene==11;
                if(r[3]!=(eligible?1:0)||r[4]!=0||!Near(r[5],eligible?.875:1)||!Near(r[6],r[5]))
                    throw new Exception("Incomplete coverage "+scene);
                if(scene==5&&!(r[7]>rows[0][7]))throw new Exception("Positive context lost");
                if(eligible)counted++;
            }
            Check(rows.Length==48&&counted==20,
                "48 zaman dizisinde eksik görüntü sözcüğün kamera bağını zayıflatmıyor, olumlu bağlam korunuyor");
        }
    }
}
