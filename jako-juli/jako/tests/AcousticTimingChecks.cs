using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Decoder delay varies with the key. Series 0 shifts the reference
        // to decode for comparison. Series 2 changes the actual onset too.
        static double?[][] AcousticTimingRows(){
            var rows=new List<double?[]>();
            const string cycle="XXXXYXXYYXYXYYYY";
            for(int series=0;series<3;series++){
                var m=new SightForecast();
                var scene=OneClass();
                for(int block=0;block<8;block++){
                    long count=m.TimedCount;
                    double a=count*m.TimedWithKeyError,b=count*m.TimedWithoutKeyError;
                    foreach(char symbol in cycle){
                        bool x=symbol=='X';
                        double t=20+15*m.Completed,decoded=t+(x?.9:.1);
                        m.Start(x?-1:-2,t-1,series==0?decoded:t,decoded,decoded,new int[0]);
                        bool earlier=series==2&&x;
                        m.Frame(t+2,earlier?scene:NoClass,false);
                        m.Frame(t+3,earlier?scene:NoClass,false);
                        m.Frame(t+3.25,NoClass,false);
                        m.Frame(t+3.5,earlier?NoClass:scene,false);
                        m.Frame(t+4,earlier?NoClass:scene,false);
                        m.Frame(decoded+6,NoClass,false);
                    }
                    long n=m.TimedCount-count;
                    rows.Add(new double?[]{series,block+1,m.Hits(41),m.EarlyCount,m.LateCount,m.UncertainCount,n,
                        n>0?(m.TimedCount*m.TimedWithKeyError-a)/n:(double?)null,
                        n>0?(m.TimedCount*m.TimedWithoutKeyError-b)/n:(double?)null});
                }
            }
            return rows.ToArray();
        }
        static SightForecast FractionalSight(double onset,bool boundary){
            var b=Fresh();var s=b.Attention.Language;
            TrendWord(b,'x',true,20);TrendWord(b,'y',false,40);
            // Give the synthetic frame stamp tick precision even on runtimes
            // whose DateTime.AddSeconds rounds to the nearest millisecond.
            Action<double,RoomItem[]> view=(time,items)=>{
                At(b,time);
                var stamp=CameraEpoch.AddTicks((long)Math.Round(time*TimeSpan.TicksPerSecond));
                s.See(b,items,stamp,stamp,null);
            };
            view(101,NoClass);
            var e=s.Begin(b,"t",clock:new WordClock(100.000025,Acoustics.Rate/10,.2,1));
            s.Recognized(b,e,new List<HeardWord>{TimedSymbol('x',.2,.62501875)});
            view(102,NoClass);
            if(boundary)view(102.32504375,NoClass);
            view(onset,OneClass());view(103,OneClass());view(105,NoClass);view(107,NoClass);
            return s.LaterObjects;
        }
        static void AcousticTimingChecks(){
            var rows=AcousticTimingRows();
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];
                int total=16*(i%8+1),early=i/8==1?0:total/2;
                if(row[2]!=total||row[3]!=early||row[4]!=total-early||row[5]!=0)
                    throw new Exception("Acoustic onset counts "+i);
            }
            var control=rows[7];var fixedEnd=rows[15];var changed=rows[23];
            Check(control[6]==16&&Near(control[7].Value,1.0/36)&&Near(control[8].Value,.25)&&
                fixedEnd[6]==16&&Near(fixedEnd[7].Value,1.0/36)&&Near(fixedEnd[8].Value,.01),
                "Aynı 128 görünümde çözüm süresinin yarattığı yapay sözcük üstünlüğü kayboluyor");
            Check(changed[6]==16&&Near(changed[7].Value,1.0/36)&&Near(changed[8].Value,.25),
                "Gerçek görünüm zamanı ayrıştığında sesle zaman ilişkisi öğrenilebiliyor");
            var m=new SightForecast();var scene=OneClass();
            foreach(double wordEnd in new[]{17.0,16.9,double.NaN,20.1,14.9}){
                m.Clear();m.Start(-1,15,wordEnd,20,20,new int[0]);
                m.Frame(21,scene,false);m.Frame(22,scene,false);m.Frame(24,NoClass,false);m.Frame(26,NoClass,false);
                if(m.Hits(41)!=1||m.UncertainCount!=1)throw new Exception("Unavailable onset clock");
            }
            Check(m.EarlyCount+m.LateCount==0,"Eksik veya geç açılan zaman penceresi sınıfın görünümünü silmiyor");
            m.Clear();
            foreach(double t in new[]{40.0,60.0}){
                m.Start(-1,t-1,t,t+1,t+1,new int[0]);
                m.Frame(t+3,NoClass,false);m.Frame(t+5,scene,false);
                m.Frame(t+6+(t==40?0:.001),scene,false);m.Frame(t+7,scene,false);
            }
            Check(m.Hits(41)==2&&m.LateCount==1&&m.UncertainCount==1,
                "Sözcükten altı saniye sonra doğrulama sınırı kapanıyor, önceki doğrulama korunuyor");
            var before=FractionalSight(102.325040,false);
            var after=FractionalSight(102.325050,false);
            var empty=FractionalSight(102.325050,true);
            Check(before.Hits(41)==1&&after.Hits(41)==1&&empty.Hits(41)==1&&before.EarlyCount==1&&
                after.UncertainCount==1&&empty.LateCount==1,
                "Ses kuyruğu ve kesirli sözcük bitişi korunuyor, geç görünüm için sınırda yokluk gerekiyor");
        }
    }
}
