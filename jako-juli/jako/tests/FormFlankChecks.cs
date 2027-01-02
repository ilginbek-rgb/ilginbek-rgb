using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static EyeEvidence.Sample SlantedStrip(SpatialFrame f,int slope,int radius,int strip,bool transpose,
            float depth=.4f,int shift=0,int phase=0){
            Array.Clear(f.Source,0,f.Source.Length);
            for(int x=0;x<36;x++){
                int centre=(350+phase+slope*(2*x-35))/20;
                for(int y=0;y<36;y++){
                    int k=(8+(transpose?x:y))*SpatialFrame.W+28+(transpose?y:x);
                    if(Math.Abs(2*(x-shift)-35)<strip){
                        f.Source[k]=1;f.Distance[k]=depth;continue;
                    }
                    if(Math.Abs(y-centre)>radius)continue;
                    f.Source[k]=3;f.Distance[k]=.6f;
                    f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
                }
            }
            return EyeEvidence.Read(f).Forms.Single();
        }

        static void FlankTransfer(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            var same=new DiagonalTrials();var mirror=new DiagonalTrials();var tilted=new DiagonalTrials();
            int rows=0,columns=0;
            foreach(bool transpose in new[]{false,true})foreach(int direction in new[]{-1,1})
            for(int angle=2;angle<=7;angle++)for(int radius=1;radius<=4;radius++){
                int slope=direction*angle;
                var known=SlantedStrip(f,slope,radius,0,transpose);
                var other=SlantedStrip(f,-slope,radius,0,transpose);
                var change=SlantedStrip(f,slope+direction*(angle<=4?3:-3),radius,0,transpose);
                for(int strip=10;strip<=16;strip+=2){
                    var view=SlantedStrip(f,slope,radius,strip,transpose);
                    var back=SlantedStrip(f,slope,radius,strip,transpose,.8f);
                    if(!GapView(view).Same(GapView(back))||back.AcrossColumns.HasValue||back.AcrossRows.HasValue)
                        throw new Exception("Rear layer supported a continuation");
                    var estimate=transpose?view.AcrossRows:view.AcrossColumns;
                    if(estimate.HasValue){
                        if(estimate.Value.Graded!=view.Graded||estimate.Value.Contrast!=view.Contrast||
                            estimate.Value.Spread!=view.Spread||!estimate.Value.Raw.Take(13).SequenceEqual(view.Values.Take(13)))
                            throw new Exception("Continuation changed visible pigment");
                    }
                    int prior=same.Interpolated;
                    same.Note(trials,known,view,false);
                    mirror.Note(trials,other,view,true);
                    tilted.Note(trials,change,view,trials.Test(change,known,true)==0);
                    if(transpose)rows+=same.Interpolated-prior;else columns+=same.Interpolated-prior;
                }
            }
            same.Report("slant");mirror.Report("opposite");tilted.Report("tilted");
            Console.WriteLine("    Flank rows={0} columns={1}",rows,columns);
            Check(same.Total==384&&rows>0&&columns>0&&mirror.Interpolated==0&&tilted.Interpolated==0,
                "Farklı eğimlerde iki yönde de yeni olasılıklar var. Ters veya değişmiş eğimde ek eşleşme yok");
        }

        // Off-centre covers and closely spaced slopes. Report false
        // suggestions even when the two complete bands already match.
        static void OffsetFlanks(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            var rng=new Random(4161601);
            var same=new DiagonalTrials();var close=new DiagonalTrials();
            int separate=0,confused=0;
            int priorApart=0;
            for(int i=0;i<768;i++){
                int direction=i%2==0?1:-1,slope=direction*rng.Next(2,5);
                int shift=(i%4<2?1:-1)*rng.Next(1,7),phase=rng.Next(20);
                int radius=rng.Next(1,5),strip=2*rng.Next(4,9);
                bool transpose=(i&4)!=0;
                var known=SlantedStrip(f,slope,radius,0,transpose,.4f,0,phase);
                var other=SlantedStrip(f,slope+direction*(1+i%3),radius,0,transpose,.4f,0,phase);
                var view=SlantedStrip(f,slope,radius,strip,transpose,.4f,shift,phase);
                // Supply the same query to a 13-channel outline learned
                // without the axis. The query cannot retrain either side.
                if(trials.Test(OlderAxis(other),known,true)==0)priorApart++;
                bool distinct=trials.Test(other,known,true)==0;
                same.Note(trials,known,view,false);
                int earlier=close.Interpolated;
                close.Note(trials,other,view,distinct);
                if(distinct){separate++;confused+=close.Interpolated-earlier;}
            }
            same.Report("offset");close.Report("close");
            Console.WriteLine("    Flank apart={0} new errors={1}",separate,confused);
            int held=same.Axial+same.Extra+same.Interpolated,wrong=close.Axial+close.Extra+close.Interpolated;
            int priorSame=same.BeforeAxis,priorHeld=same.BeforeAxisTotal-priorSame;
            int priorClose=close.BeforeAxis,priorWrong=close.BeforeAxisTotal-priorClose;
            Console.WriteLine("    Axis bands matched before/after full changed {0}/{1} hidden same {2}/{3} tentative {4}/{5} hidden changed {6}/{7} tentative {8}/{9}",
                same.Total-priorApart,same.Total-separate,priorSame,same.Direct,priorHeld,held,priorClose,close.Direct,priorWrong,wrong);
            Check(separate>priorApart&&priorSame==same.Direct&&priorHeld==held&&close.Direct<priorClose&&wrong<priorWrong,
                "768 örtüde aynı şeridin eşleşmeleri korunuyor. Eğim değiştiğinde daha az doğrudan ve olası eşleşme var");
            Check(same.Interpolated>close.Interpolated&&separate>0&&confused==0&&same.Total==768,
                "Kaydırılmış örtüde doğru ek olasılıklar ve yakın eğimlerdeki karışmalar ayrı sayılıyor");
        }

        static void FlankConflict(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            var known=SlantedStrip(f,5,1,0,false);
            var opposite=SlantedStrip(f,-5,1,0,false);
            var view=SlantedStrip(f,5,1,16,false);
            var control=new FormMemory();var memory=new FormMemory();
            foreach(int ms in new[]{0,600,26000,26600}){
                ShowColour(memory,at,ms,ms,true,known,opposite);
                ShowColour(control,at,ms,ms,true,known,opposite);
            }
            if(view.AcrossGap.HasValue||view.ExtendedGap.HasValue||!view.AcrossColumns.HasValue)
                throw new Exception("Expected a single oblique continuation");
            int stamp=28000;
            foreach(var rival in new FormSignal?[]{null,GapView(known),GapView(opposite)}){
                view.AcrossRows=rival;
                ShowColour(memory,at,stamp,28000,true,view);
                ShowColour(control,at,stamp,28000,true,WithoutHypothesis(view));
                if(memory.PossibleBehind!=(stamp==28200?0:1)||memory.Familiar!=0)
                    throw new Exception("Conflicting flank estimate or double count");
                stamp+=100;
            }
            view.AcrossRows=null;
            foreach(int ms in new[]{30000,30600,57000,57600}){
                ShowColour(memory,at,ms,ms,true,view);
                ShowColour(control,at,ms,ms,true,WithoutHypothesis(view));
            }
            Check(memory.Patterns.Count==3&&memory.Patterns.All(x=>x.Pattern.Visits==2)&&
                DiagonalSaved(control)==DiagonalSaved(memory),
                "İki kenarın devamı aynı karede bir kez sayılıyor. Çelişki olasılığı geri çekiyor ve kayıt değişmiyor");
        }

        // A 3-pixel band with a half-pixel step. Endpoints of the gap
        // are six steps apart. Each even interior slice has two ties.
        static void FlankLimits(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            int start=9*SpatialFrame.W+28,valid=0,invalid=0;
            foreach(bool mirror in new[]{false,true})foreach(bool transpose in new[]{false,true}){
                int dx=transpose?SpatialFrame.W:1,dy=transpose?1:SpatialFrame.W;
                Func<int,int,int> cell=(x,y)=>start+dx*x+dy*(mirror?12-y:y);
                Array.Clear(f.Source,0,f.Source.Length);
                var expected=new System.Collections.Generic.HashSet<int>();
                for(int x=0;x<13;x++)for(int y=0;y<13;y++){
                    int k=cell(x,y);
                    if(x>3&&x<9){
                        f.Source[k]=1;f.Distance[k]=.4f;
                        if(y>=2+x/2&&y<=4+(x-1)/2)expected.Add(k);
                    }else if(y>=2+x/2&&y<=4+x/2){
                        f.Source[k]=3;f.Distance[k]=.6f;
                    }
                }
                Action<bool,int> verify=(ok,visible)=>{
                    var gap=FormGap.Between(f,3,start,dx,dy,13,13,visible);
                    if(ok!=(gap!=null)||ok&&!gap.SetEquals(expected))
                        throw new Exception("Invalid slope, half-pixel tie or depth evidence");
                    if(ok)valid++;else invalid++;
                };
                verify(true,24);verify(true,12);verify(false,11);
                foreach(int index in expected.Concat(new[]{cell(0,2),cell(1,3),cell(3,3),cell(9,8),cell(12,9)})){
                    float original=f.Distance[index];
                    foreach(float z in new[]{float.NaN,float.PositiveInfinity,0f,-1f,expected.Contains(index)?.596f:.401f}){
                        f.Distance[index]=z;verify(false,24);
                    }
                    f.Distance[index]=original;
                }
                int centre=cell(6,5);
                foreach(byte tag in new byte[]{0,2,3,7,14}){
                    f.Source[centre]=tag;verify(false,24);
                }
                f.Source[centre]=1;
                // Split a visible run, then introduce a second gap.
                f.Source[cell(2,4)]=0;verify(false,23);
                f.Source[cell(2,3)]=f.Source[cell(2,5)]=0;verify(false,21);
                for(int y=3;y<=5;y++)f.Source[cell(2,y)]=3;
                // The distant end now contradicts a straight boundary.
                f.Source[cell(1,1)]=f.Source[cell(1,0)]=3;
                f.Distance[cell(1,1)]=f.Distance[cell(1,0)]=.6f;
                verify(false,26);
            }
            Check(valid==8&&invalid==376,
                "Yansıma ve eksen değişiminde yuvarlama tutarlı. Eksik derinlik, kesik kenar ve iki ayrı örtü reddediliyor");
        }

        static void FlankChecks(DateTime at){
            FlankLimits(at);FlankTransfer(at);OffsetFlanks(at);FlankConflict(at);
        }
    }
}
