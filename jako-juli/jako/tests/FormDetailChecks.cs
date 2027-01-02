using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static FormSignal? DropDetail(FormSignal? view){
            if(!view.HasValue)return null;
            var v=view.Value;
            return new FormSignal(v.Raw,v.Graded,v.Spread,v.Contrast,v.Outline,v.CrossBands);
        }
        static EyeEvidence.Sample WithoutDetail(EyeEvidence.Sample view){
            var s=AxisOnly(view);s.Detail=null;s.Axis=null;
            s.AcrossGap=DropDetail(view.AcrossGap);
            s.ExtendedGap=DropDetail(view.ExtendedGap);
            return s;
        }

        // Every row and column has two occupied tiles. The two
        // polarities of each pattern agree on all ten older signs.
        static void DetailStorage(DateTime at,string dir){
            var f=new SpatialFrame(EyeSample(0),at);
            int i=0;
            foreach(int mask in new[]{0x6969,0xa55a,0x5a5a}){
                var a=Stencil(f,mask);var b=Stencil(f,0xffff^mask);
                var older=WithoutDetail(a);var old=GapView(older);
                var left=GapView(a);var right=GapView(b);
                var mixed=FormSignal.Average(new[]{left,old});
                if(!NearToe(old.Distance(right),0)||!NearToe(left.Distance(right),1)||
                    !NearToe(Math.Abs(a.Detail[i]-b.Detail[i]),1)||left.Same(right)||left.Same(old)||
                    mixed.Detail!=null||mixed.CrossBands==null)
                    throw new Exception("Inconsistent detail or legacy match "+i);
                foreach(bool swap in new[]{false,true}){
                    var bird=Fresh();bird.Time=350;
                    var m=bird.Mind.Vision.Forms;
                    foreach(int ms in new[]{0,600})ShowColour(m,at,ms,ms,true,older);
                    var store=new Store(Path.Combine(dir,"detail-"+i+"-"+swap));
                    store.Save(bird);
                    if(File.ReadAllText(store.FileName).Contains("ShapeDetail"))throw new Exception("Invented detail");
                    bird=Store.Read(store.FileName);m=bird.Mind.Vision.Forms;
                    foreach(int ms in new[]{26000,26600})ShowColour(m,at,ms,ms,true,swap?b:a,swap?a:b);
                    var learnt=m.Patterns.Single();
                    if(learnt.ShapeDetail!=null||learnt.CrossBands.Visits!=2||learnt.VisibleShape.Visits!=2)
                        throw new Exception("Conflicting details erased shared evidence");
                    ShowColour(m,at,52000,52000,true,a);ShowColour(m,at,52600,52000,true,a);
                    if(learnt.ShapeDetail!=null)throw new Exception("Repeated image learned detail");
                    ShowColour(m,at,53200,53200,true,a);
                    if(learnt.ShapeDetail.Visits!=1||learnt.ShapeDetail.Centre==a.Detail||
                        !learnt.ShapeDetail.Centre.SequenceEqual(a.Detail))
                        throw new Exception("Old visits trained a new response");
                    foreach(int ms in new[]{80000,80600,106000,106600})ShowColour(m,at,ms,ms,true,b);
                    store.Save(bird);
                    var read=Store.Read(store.FileName).Mind.Vision.Forms;
                    if(!read.Valid(350)||read.Patterns.Count!=2||read.Patterns[0].ShapeDetail.Visits!=1||
                        !read.Patterns[1].ShapeDetail.Centre.SequenceEqual(b.Detail)||read.Patterns[1].ShapeDetail.Visits!=2)
                        throw new Exception("Lost fine contrast in storage");
                    var form=read.Patterns[0];var unit=form.ShapeDetail;var saved=unit.Centre;
                    foreach(var bad in new[]{null,new double[2],new double[4],new[]{.5,double.NaN,.5},
                        new[]{.5,.51,1.0},new[]{-.1,.5,.5},new[]{.5,.5,double.PositiveInfinity}}){
                        unit.Centre=bad;
                        if(read.Valid(350))throw new Exception("Invalid detail");
                    }
                    unit.Centre=saved;
                    foreach(int n in new[]{0,form.CrossBands.Visits+1}){
                        unit.Visits=n;
                        if(read.Valid(350))throw new Exception("Invalid visits");
                    }
                    unit.Visits=1;form.CrossBands=null;
                    if(read.Valid(350))throw new Exception("Detail without older features");
                }
                i++;
            }
            Check(i==3,"Üç ters desen çiftinde eski ölçümler eşit. Yeni ayrıntılar yalnızca desteklenen ziyaretlerden öğreniliyor");
        }
    }
}
