using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class TurnViews {
            readonly DateTime at;
            readonly Dictionary<int,SpatialFrame> frames=new Dictionary<int,SpatialFrame>();
            internal TurnViews(DateTime start){at=start;}
            internal void Read(FormMemory memory,int ms,int stamp,params EyeEvidence.Sample[] samples){
                SpatialFrame view;
                if(!frames.TryGetValue(ms,out view)){
                    view=new SpatialFrame(EyeSample(0),at.AddMilliseconds(ms)){Evidence=new EyeEvidence()};
                    frames.Add(ms,view);
                }
                view.MeshAt=view.CameraAt=at.AddMilliseconds(stamp);
                view.MeshSession="one";
                view.Evidence.Forms.Clear();view.Evidence.Forms.AddRange(samples);
                memory.Observe(view,100+.001*ms);
            }
            internal FormMemory Learn(params EyeEvidence.Sample[] samples){
                var memory=new FormMemory();
                foreach(int t in new[]{0,600,26000,26600})Read(memory,t,t,samples);
                return memory;
            }
        }
        // Hold all descriptors except the measured direction fixed to
        // isolate the clock, wrap at 180 degrees and competition.
        static EyeEvidence.Sample TurnCode(SpatialFrame f,double degrees){
            double angle=degrees*Math.PI/90;
            var sample=AxisOval(f,0,15,.22,.5,.5);
            sample.Axis=new[]{.5+.45*Math.Cos(angle),.5+.45*Math.Sin(angle)};
            return sample;
        }
        static string TurnXml(FormMemory memory){
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(FormMemory)).Serialize(output,memory);
                return output.ToString();
            }
        }
        static void TurnClock(DateTime at){
            var v=new TurnViews(at);var f=new SpatialFrame(EyeSample(0),at);
            var a=TurnCode(f,174);var b=TurnCode(f,0);var c=TurnCode(f,6);
            var m=v.Learn(a);string saved=TurnXml(m);
            v.Read(m,31000,31000,a);v.Read(m,31200,31200,b);v.Read(m,31300,31200,b);
            v.Read(m,31400,31400,c);
            Check(m.PossibleTurn==1&&m.Familiar==0&&m.Observed==1&&m.Shifted==0&&
                m.PossibleBehind==0&&saved==TurnXml(m),
                "180° sınırında dönüş olasılığı doğrudan tanımayı ve kayıtlı görsel izi değiştirmiyor");
            v.Read(m,31410,31400,c);int held=m.PossibleTurn;
            v.Read(m,31415,31415,c);
            Check(held==1&&m.PossibleTurn==0,"Aynı örnek korunuyor, olasılık ikinci tahmine dayanak olmuyor");
            m=v.Learn(a);
            v.Read(m,31000,31000,a);v.Read(m,31290,31100,TurnCode(f,178));v.Read(m,31310,31300,c);
            Check(m.PossibleTurn==1,"Geliş süresi değişse de ölçüm aralığına göre dört ve sekiz derecelik adımlar uyuşuyor");
            m=v.Learn(a);
            for(int i=0;i<=15;i++)v.Read(m,31000+10*i,31000+10*i,TurnCode(f,174+.4*i));
            v.Read(m,31300,31300,c);
            Check(m.PossibleTurn==1,"Küçük adımlar açısal tahmin için yeterli zaman tabanı oluşturuyor");
            int blocked=0;
            for(int mode=0;mode<16;mode++){
                var mid=TurnCode(f,0);var end=TurnCode(f,6);
                m=v.Learn(a);
                if(mode==0)m.Patterns[0].ShapeAxis.Visits=1;
                if(mode==1)mid.Area.X+=24;
                if(mode==2)end.Area.Pixels*=4;
                if(mode==3)mid.External=true;
                if(mode==4)mid.AcrossGap=GapView(a);
                if(mode==5)mid=TurnCode(f,168);
                if(mode==6)mid.Axis=new[]{.5,.5};
                if(mode==13)end.Values[10]=1;
                if(mode==14)mid.Axis=null;
                v.Read(m,31000,31000,a);
                if(mode==7)v.Read(m,31200,31200,mid,mid);
                else v.Read(m,31200,mode==8?31000:31200,mid);
                if(mode==9)m.Break();
                if(mode==10)v.Read(m,31220,31220,mid);
                if(mode==11)v.Read(m,31220,31220);
                if(mode==15)v.Read(m,32800,32800,end);
                else v.Read(m,31400,mode==12?31260:31400,end);
                if(m.PossibleTurn==0)blocked++;
            }
            Check(blocked==16,"Kesinti, örtü, konum, kopya, yön, kaynak ve süre çelişkileri dönüş kanıtı üretmiyor");
            m=v.Learn(a,TurnCode(f,18));
            v.Read(m,31000,31000,a);v.Read(m,31200,31200,b);v.Read(m,31400,31400,c);
            Check(m.Patterns.Count==2&&m.Familiar==0&&m.PossibleTurn==0,
                "Yön bilgisi çıkınca eşit iki aday varsa tahmin aralarında seçim yapmıyor");
            a.External=b.External=c.External=true;
            m=v.Learn(a);
            v.Read(m,31000,31000,a);v.Read(m,31200,31200,b);
            var stamp=at.AddMilliseconds(31400);
            var switched=new SpatialFrame(EyeSample(0),stamp){MeshSession="two",MeshAt=stamp,Evidence=new EyeEvidence()};
            switched.Evidence.Forms.Add(c);m.Observe(switched,131.4);
            Check(m.PossibleTurn==0,"Yeni 3B yayın eski açısal izi devam ettirmiyor");
        }

        // Reuse the earlier ellipse catalogue and pair every final image
        // with both coherent and conflicting intermediate measurements.
        static void FormTurnChecks(DateTime at){
            TurnClock(at);
            FormDriftChecks(at);
            var v=new TurnViews(at);var f=new SpatialFrame(EyeSample(0),at);
            var rng=new Random(55027);var extra=new Random(55447);
            int total=0,middle=0,direct=0,possible=0,reverse=0,still=0,fast=0,early=0,changed=0;
            foreach(double aspect in new[]{.16,.22,.33,.85})for(int n=0;n<256;n++){
                double angle=Math.PI*rng.NextDouble();
                double change=(n%2==0?1:-1)*Math.PI*(7+n%9)/180;
                var a=AxisOval(f,angle,16,aspect,rng.NextDouble(),rng.NextDouble());
                var b=AxisOval(f,angle+change,16,aspect,rng.NextDouble(),rng.NextDouble());
                var x=AxisOval(f,angle,12,aspect,rng.NextDouble(),rng.NextDouble());
                var y=AxisOval(f,angle+change,12,aspect,rng.NextDouble(),rng.NextDouble());
                if(a==null||b==null||x==null||y==null)continue;
                double u=extra.NextDouble(),w=extra.NextDouble();
                var mid=AxisOval(f,angle+change/2,12,aspect,u,w);
                var other=AxisOval(f,angle-change/2,12,aspect,u,w);
                total++;if(mid!=null)middle++;
                int familiar=0;
                for(int mode=0;mode<5;mode++){
                    var memory=v.Learn(a);v.Read(memory,31000,31000,x);
                    var step=mode==1?other:mode==2?x:mid;
                    if(step==null)v.Read(memory,31200,31200);
                    else v.Read(memory,31200,31200,step);
                    v.Read(memory,31400,mode==3?31260:mode==4?31350:31400,y);
                    if(mode==0){
                        direct+=familiar=memory.Familiar;
                        possible+=memory.PossibleTurn;
                    }else if(mode==1)reverse+=memory.PossibleTurn;
                    else if(mode==2)still+=memory.PossibleTurn;
                    else if(mode==3)fast+=memory.PossibleTurn;
                    else early+=memory.PossibleTurn;
                    if(familiar!=memory.Familiar||memory.Familiar+memory.PossibleTurn>1||
                        memory.Patterns.Count!=1||memory.Patterns[0].ShapeAxis.Visits!=2)changed++;
                }
            }
            Console.WriteLine("    Turn views {0} middle {1} direct {2} possible {3} reverse {4} still {5} fast {6} early {7} changed {8}",
                total,middle,direct,possible,reverse,still,fast,early,changed);
            Check(total==991&&direct==480&&possible>early&&early>0&&reverse==0&&still==0&&fast==0&&changed==0,
                "Elipsin aynı son görüntüsünde doğrudan tanıma sabit, olası eşleşme ara yön ve süreye bağlı");
        }
    }
}
