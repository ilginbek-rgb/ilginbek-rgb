using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static EyeEvidence.Sample WithoutOutline(EyeEvidence.Sample sample){
            return new EyeEvidence.Sample{Values=sample.Values,Graded=sample.Graded,Spread=sample.Spread,
                Contrast=sample.Contrast,Offsets=sample.Offsets,External=sample.External};
        }
        // Render a 4 by 4 stencil. All lit squares belong to one visible
        // surface. A move changes both its origin and renderer tag.
        static EyeEvidence.Sample Stencil(SpatialFrame f,int mask,int side=12,bool moved=false){
            Array.Clear(f.Source,0,f.Source.Length);
            for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                int cell=4*((4*y+2)/side)+(4*x+2)/side;
                int k=(y+(moved?21:8))*SpatialFrame.W+x+(moved?32:12);
                if((mask&(1<<cell))==0)continue;
                f.Source[k]=(byte)(moved?4:3);
                f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
            }
            return EyeEvidence.Read(f).Forms.Single();
        }
        static void OutlineProjection(DateTime at){
            var rng=new Random(827341);var f=new SpatialFrame(EyeSample(0),at);
            int total=0,sparse=0;double worst=0;
            // Independent direct integration over quarter-pixel squares.
            // Two tags denote the same surface. All other pixels are
            // unrelated to it, irrespective of how their colours change.
            for(int run=0;run<192;run++){
                Array.Clear(f.Source,0,f.Source.Length);
                int w=rng.Next(11,25),h=rng.Next(11,25);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int k=SpatialFrame.W*(y+10)+x+26;
                    bool seen=x==0||x==w-1||y==0||y==h-1||rng.NextDouble()<.55;
                    f.Source[k]=(byte)(seen?15+rng.Next(2):1);
                    for(int i=0;i<3;i++)f.Bgr[4*k+i]=(byte)rng.Next(256);
                }
                var sample=EyeEvidence.Read(f).Forms.Single();
                if(sample.Contrast==null)sparse++;
                if(!FormOutline.Valid(sample.Outline)||!FormOutline.ValidCross(sample.CrossBands)||
                    !FormOutline.ValidDetail(sample.Detail))
                    throw new Exception("Invalid shape");
                var reference=new int[8];int columns=0,rows=0;
                var detail=new int[3];
                for(int y=0;y<4*h;y++)for(int x=0;x<4*w;x++){
                    int k=SpatialFrame.W*(10+y/4)+26+x/4;
                    if(f.Source[k]<15)continue;
                    bool left=x<2*w,top=y<2*h,outerX=x<w||x>=3*w,outerY=y<h||y>=3*h;
                    reference[0]+=left?1:-1;reference[1]+=top?1:-1;
                    reference[2]+=left==top?1:-1;reference[3]+=left==outerY?1:-1;
                    reference[4]+=outerX==top?1:-1;reference[5]+=outerX==outerY?1:-1;
                    reference[6]+=x/w%2==0?1:-1;reference[7]+=y/h%2==0?1:-1;
                    columns+=(x/w+y/(2*h))%2==0?1:-1;
                    rows+=(y/h+x/(2*w))%2==0?1:-1;
                    detail[0]+=(y/h%2==0)==outerX?1:-1;
                    detail[1]+=(x/w%2==0)==outerY?1:-1;
                    detail[2]+=(x/w+y/h)%2==0?1:-1;
                }
                for(int j=0;j<8;j++){
                    worst=Math.Max(worst,Math.Abs(sample.Outline[j]-(.5+reference[j]/(16.0*w*h))));
                    total++;
                }
                worst=Math.Max(worst,Math.Abs(sample.CrossBands[0]-(.5+columns/(16.0*w*h))));
                worst=Math.Max(worst,Math.Abs(sample.CrossBands[1]-(.5+rows/(16.0*w*h))));
                for(int i=0;i<3;i++)worst=Math.Max(worst,Math.Abs(sample.Detail[i]-(.5+detail[i]/(16.0*w*h))));
                total+=5;
                rng.NextBytes(f.Bgr);
                var other=EyeEvidence.Read(f).Forms.Single();
                if(!sample.Outline.SequenceEqual(other.Outline)||!sample.CrossBands.SequenceEqual(other.CrossBands)||
                    !sample.Detail.SequenceEqual(other.Detail))
                    throw new Exception("Colour changed the outline");
            }
            Console.WriteLine("    Outline area {0} worst {1:E5} sparse {2}",total,worst,sparse);
            Check(total==2496&&worst<1e-12&&sparse>0,
                "Görünen alanın 13 ölçümü bağımsız alan hesabıyla uyuşuyor. Renk ve yerel karşıtlık gerekmiyor");
        }

        static void OutlineStorage(DateTime at,string dir){
            var f=new SpatialFrame(EyeSample(0),at);
            var left=Stencil(f,0xf111);var right=Stencil(f,0xf888);
            var old=WithoutOutline(left);
            var a=new FormSignal(left.Values,left.Graded,left.Spread,left.Contrast,left.Outline);
            var b=new FormSignal(right.Values,right.Graded,right.Spread,right.Contrast,right.Outline);
            var earlier=new FormSignal(old.Values,old.Graded,old.Spread,old.Contrast);
            if(a.Distance(earlier)>1e-12||b.Distance(earlier)>1e-12||a.Distance(b)<=.255||
                FormSignal.Average(new[]{a,earlier}).Outline!=null||a.Same(earlier))
                throw new Exception("Incorrect fallback for an earlier surface");
            var bird=Fresh();bird.Time=200;
            var m=bird.Mind.Vision.Forms;
            ShowColour(m,at,0,0,true,old);ShowColour(m,at,600,600,true,old);
            var file=new Store(Path.Combine(dir,"silhouette"));file.Save(bird);
            if(File.ReadAllText(file.FileName).Contains("VisibleShape"))throw new Exception("Inferred missing outline");
            var loaded=Store.Read(file.FileName);m=loaded.Mind.Vision.Forms;
            ShowColour(m,at,26000,26000,true,left);
            ShowColour(m,at,26500,26000,true,left);
            if(m.Patterns.Single().VisibleShape!=null)throw new Exception("Redraw trained shape");
            ShowColour(m,at,27100,27100,true,left);
            if(m.Patterns.Single().VisibleShape.Visits!=1||m.Patterns.Single().VisibleShape.Centre==left.Outline)
                throw new Exception("Old visits counted twice");
            foreach(int ms in new[]{53000,53600,79000,79600})ShowColour(m,at,ms,ms,true,right);
            ShowColour(m,at,82000,82000,true,left,right);
            if(m.Patterns.Count!=2||m.Familiar!=2||m.Observed!=2||m.Patterns[0].Pattern.Visits!=2||
                m.Patterns[1].VisibleShape.Visits!=2)throw new Exception("Mirrored surfaces merged");
            file.Save(loaded);
            var restored=Store.Read(file.FileName).Mind.Vision.Forms;
            if(!restored.Valid(200)||restored.Patterns.Count!=2||restored.Familiar!=0||
                !restored.Patterns[0].VisibleShape.Centre.SequenceEqual(left.Outline)||
                !restored.Patterns[1].VisibleShape.Centre.SequenceEqual(right.Outline))
                throw new Exception("Lost distinct outlines");
            var unit=restored.Patterns[0].VisibleShape;
            int rejected=0;
            unit.Visits=0;if(!restored.Valid(200))rejected++;
            unit.Visits=3;if(!restored.Valid(200))rejected++;
            unit.Visits=1;
            foreach(var bad in new[]{null,new double[7],new double[9],new double[8],
                Enumerable.Repeat(double.NaN,8).ToArray(),Enumerable.Repeat(.75,8).ToArray()}){
                unit.Centre=bad;if(!restored.Valid(200))rejected++;
            }
            Check(rejected==8,"Aynadaki iki görünüm ayrı öğreniliyor. Eksik biçim ilk yeni ölçüm çiftiyle ediniliyor, bozuk kayıt reddediliyor");
        }
        static void OutlineConflict(DateTime at){
            var f=new SpatialFrame(EyeSample(0),at);
            var left=Stencil(f,0xf111);var right=Stencil(f,0xf888);
            var old=WithoutOutline(left);
            foreach(bool reversed in new[]{false,true}){
                var m=new FormMemory();
                ShowColour(m,at,0,0,true,old);
                ShowColour(m,at,600,600,true,old);
                ShowColour(m,at,26000,26000,true,reversed?right:left,reversed?left:right);
                ShowColour(m,at,26600,26600,true,reversed?left:right,reversed?right:left);
                var record=m.Patterns.Single();
                if(record.VisibleShape!=null||record.Pattern.Visits!=2)
                    throw new Exception("Conflicting silhouettes were combined");
                ShowColour(m,at,52000,52000,true,left);
                ShowColour(m,at,52600,52600,true,left);
                if(record.VisibleShape.Visits!=1||!record.VisibleShape.Centre.SequenceEqual(left.Outline))
                    throw new Exception("Isolated view did not recover");
            }
            Check(true,"Aynı eski izle eşleşen iki zıt siluet birbirine karışmıyor. İlk açık çiftle biçim öğreniliyor");

            // Supply conflicting outline evidence to an otherwise
            // exact displacement fit. It must remain a mismatch.
            var trials=new ColourTrials(at);
            var palette=new[]{0,0,255,255,0,0,0,255,0,255,255,0};
            var train=trials.Read(palette);var query=trials.Read(palette,shifted:true);
            train.Outline=left.Outline;query.Outline=left.Outline;
            if(trials.Test(train,query,true)!=0||trials.Tentative!=1)
                throw new Exception("Lost displacement with matched shape");
            query.Outline=right.Outline;
            Check(trials.Test(train,query,true)==0&&trials.Tentative==0,
                "Sabit yüzeyde renklerin yer değiştirmesi farklı bir silueti açıklamıyor");
        }

        static void FormOutlineChecks(DateTime at,string dir){
            OutlineProjection(at);
            OutlineStorage(at,dir);
            OutlineConflict(at);
            CrossBandStorage(at,dir);
            DetailStorage(at,dir);
            AxisMoments(at);AxisStorage(at,dir);AxisExample(at);AxisOvals(at);
            FormTurnChecks(at);
            DetailStudy(at);
            CrossBandTransfer(at);
            OutlineCatalogue(at);
            OutlineTransfer(at);
        }
    }
}
