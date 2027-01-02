using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void DiagonalBounds(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            int accepted=0,rejected=0;
            foreach(int direction in new[]{-1,1})for(int n=1;n<=12;n++){
                int width=n+4,x=direction==1?1:width-2;
                int start=9*SpatialFrame.W+20+x,d=SpatialFrame.W+direction;
                Array.Clear(f.Source,0,f.Source.Length);
                for(int i=-1;i<=n+2;i++){
                    int k=start+i*d;
                    bool hidden=i>=1&&i<=n;
                    f.Source[k]=(byte)(hidden?1:3);
                    f.Distance[k]=hidden?.4f:.6f;
                }
                Action<bool,int,int> read=(valid,w,h)=>{
                    HashSet<int> gaps=null;
                    FormGap.Diagonals(f,3,start,x,1,w,h,ref gaps);
                    if(valid!=(gaps!=null)||valid&&!gaps.SetEquals(Enumerable.Range(1,n).Select(i=>start+i*d)))
                        throw new Exception("Invalid diagonal extent");
                    if(valid)accepted++;else rejected++;
                };
                read(true,width,width);
                read(false,width,width-1);
                if(direction==1)read(false,width-1,width);
                foreach(int index in new[]{-1,0,1,n+1,n+2}){
                    int k=start+index*d;
                    float z=f.Distance[k];f.Distance[k]=float.NaN;
                    read(false,width,width);f.Distance[k]=z;
                }
                foreach(int index in new[]{-1,n+2}){
                    int k=start+index*d;
                    f.Source[k]=4;read(false,width,width);f.Source[k]=3;
                    f.Distance[k]=.4f;read(false,width,width);f.Distance[k]=.6f;
                }
                f.Distance[start+d]=.599f;read(false,width,width);
                f.Distance[start+d]=.4f;
                f.Source[start+d]=(byte)(n==1?7:2);read(false,width,width);
            }
            Check(accepted==24&&rejected==300,
                "İki çaprazda 1–12 piksellik aralıklar için iki uçta da devam, geçerli derinlik ve tek ön yüzey gerekiyor");
        }

        static EyeEvidence.Sample Ribbon(SpatialFrame f,int direction,int width,int strip,float depth=.4f){
            const int side=28;
            Array.Clear(f.Source,0,f.Source.Length);
            for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                int k=(8+y)*SpatialFrame.W+28+x;
                if(Math.Abs(2*x+1-side)<strip){
                    f.Source[k]=1;f.Distance[k]=depth;continue;
                }
                if(Math.Abs(2*y-side+1-direction*(2*x+1-side))>=width)continue;
                f.Source[k]=3;f.Distance[k]=.6f;
                f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
            }
            return EyeEvidence.Read(f).Forms.Single();
        }

        static void DiagonalRibbons(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            int count=0;
            foreach(int direction in new[]{-1,1})foreach(int strip in new[]{10,12})
            foreach(int width in new[]{6,8,10,12,14}){
                var seen=Ribbon(f,direction,width,strip);
                var estimate=seen.ExtendedGap.Value;
                var behind=Ribbon(f,direction,width,strip,.8f);
                var known=Ribbon(f,direction,width,0);
                if(!GapView(behind).Same(GapView(seen))||behind.AcrossGap.HasValue||behind.ExtendedGap.HasValue||
                    GapView(known).Distance(estimate)>1e-10||estimate.Graded!=seen.Graded||
                    estimate.Contrast!=seen.Contrast||estimate.Spread!=seen.Spread||
                    !estimate.Raw.Take(13).SequenceEqual(seen.Values.Take(13)))
                    throw new Exception("Geometry changed a visible colour or ignored depth");
                if(trials.Test(known,AxisOnly(seen),true)!=0||trials.PossibleBehind!=0||
                    trials.Test(known,seen,true)!=0||trials.PossibleBehind!=1||
                    trials.Test(known,behind,true)!=0||trials.PossibleBehind!=0)
                    throw new Exception("Unexpected ribbon match");
                count++;
            }
            var large=Ribbon(f,1,6,16);
            Check(count==20&&!large.AcrossGap.HasValue&&!large.ExtendedGap.HasValue,
                "20 eğik şeritte yalnız öndeki engel olası biçimi destekliyor. Yarısından fazlası eksikse tamamlama yok");
        }

        static string DiagonalSaved(FormMemory m){
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(FormMemory)).Serialize(output,m);
                return output.ToString();
            }
        }

        static void DiagonalConflict(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            var one=Ribbon(f,1,10,0);var other=Ribbon(f,-1,10,0);
            var view=Ribbon(f,1,10,12);
            var control=new FormMemory();var memory=new FormMemory();
            foreach(int ms in new[]{0,600,26000,26600}){
                ShowColour(memory,at,ms,ms,true,one,other);
                ShowColour(control,at,ms,ms,true,one,other);
            }
            if(memory.Patterns.Count!=2)throw new Exception("Missing competitors");
            // Inject two candidate explanations of one observed pattern.
            // Neither can create a third learned appearance on its own.
            int stamp=28000;
            foreach(var rival in new FormSignal?[]{null,GapView(one),GapView(other)}){
                view.AcrossGap=rival;
                ShowColour(memory,at,stamp,28000,true,view);
                ShowColour(control,at,stamp,28000,true,WithoutHypothesis(view));
                if(memory.PossibleBehind!=(stamp==28200?0:1)||memory.Familiar!=0)
                    throw new Exception("Conflicting completion or double count");
                stamp+=100;
            }
            view.AcrossGap=null;
            foreach(int ms in new[]{30000,30600,57000,57600}){
                ShowColour(memory,at,ms,ms,true,view);
                ShowColour(control,at,ms,ms,true,WithoutHypothesis(view));
            }
            Check(memory.Patterns.Count==3&&memory.Patterns.All(x=>x.Pattern.Visits==2)&&
                DiagonalSaved(control)==DiagonalSaved(memory),
                "Rakip siluetler olasılığı durduruyor. Öğrenilen üç görünüm ve ziyaretler çapraz varsayım olmadan aynı");
        }

        static EyeEvidence.Sample WithoutHypothesis(EyeEvidence.Sample view){
            var s=AxisOnly(view);s.AcrossGap=null;return s;
        }

        static void FormDiagonalChecks(DateTime at){
            DiagonalBounds(at);DiagonalRibbons(at);DiagonalConflict(at);
            DiagonalStudy(at);
        }
    }
}
