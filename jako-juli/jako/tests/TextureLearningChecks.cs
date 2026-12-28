using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // The default reproduces the historical unfiltered baseline. The
        // within-cell variant isolates the filter from the sampling geometry.
        static float[] UnfilteredOrientations(float[] planes,bool withinCell=false){
            const int Width=112,Cells=4,Bins=8,Count=Cells*Cells*Bins,MinimumCells=6;
            int n=Width*Width;
            if(planes==null||planes.Length!=3*n)return null;
            var result=new float[Count];
            for(int y=1;y<Width-1;y+=2)for(int x=1;x<Width-1;x+=2){
                int k=y*Width+x;
                if(withinCell){
                    const int span=Width/Cells;
                    if(x%span==span-1)k--;
                    if(y%span==span-1)k-=Width;
                }
                double dx=SyntheticLight(planes,n,k+1)-SyntheticLight(planes,n,k-1);
                double dy=SyntheticLight(planes,n,k+Width)-SyntheticLight(planes,n,k-Width);
                double magnitude=Math.Sqrt(dx*dx+dy*dy);
                if(magnitude<5)continue;
                double angle=Math.Atan2(dy,dx)*Bins/Math.PI;
                if(angle<0)angle+=Bins;
                int bin=(int)angle,start=(y*Cells/Width*Cells+x*Cells/Width)*Bins;
                double part=angle-bin,energy=Math.Min(80,magnitude-5);
                result[start+bin%Bins]+=(float)(energy*(1-part));
                result[start+(bin+1)%Bins]+=(float)(energy*part);
            }
            // Remove the common contrast response before comparing two views.
            int occupied=0;
            for(int i=0;i<Count;i+=Bins){
                double sum=0;for(int j=0;j<Bins;j++)sum+=result[i+j];
                if(sum>80)occupied++;
                for(int j=0;j<Bins;j++)result[i+j]=(float)((result[i+j]-sum/Bins)/(sum+80));
            }
            return occupied>=MinimumCells&&FaceModel.Similarity(result,result)>.015?FaceModel.Normalize(result):null;
        }
        static double SyntheticLight(float[] p,int n,int i){return .299*p[i]+.587*p[i+n]+.114*p[i+2*n];}

        enum Texture { Noise, Spot, Cluster, Stripe, Diagonal, BetweenBins, Cross, Segment, Step }
        static float[] TextureSample(Texture kind,double amplitude,Random random,double phase){
            const int n=112*112;
            var plane=new float[n*3];
            for(int y=0;y<112;y++)for(int x=0;x<112;x++){
                int dx=x%28-14,dy=y%28-14;
                double value;
                if(y<56)value=70*Math.Sin(.31*y);
                else switch(kind){
                    case Texture.Noise:value=amplitude*(2*random.NextDouble()-1);break;
                    case Texture.Spot:value=dx==0&&dy==1?amplitude:0;break;
                    case Texture.Cluster:value=Math.Abs(dx)+Math.Abs(dy)<3?amplitude:0;break;
                    case Texture.Stripe:value=amplitude*Math.Sin(.31*x+phase);break;
                    case Texture.Diagonal:value=amplitude*Math.Sin(.31*(x+y)/Math.Sqrt(2)+phase);break;
                    case Texture.BetweenBins:value=amplitude*Math.Sin(.31*(x*Math.Cos(Math.PI/16)+y*Math.Sin(Math.PI/16))+phase);break;
                    case Texture.Cross:value=amplitude*(Math.Sin(.31*x+phase)+Math.Sin(.31*y-phase));break;
                    case Texture.Segment:value=dx==0&&Math.Abs(dy)<5?amplitude:0;break;
                    default:value=x>70?amplitude:0;break;
                }
                int k=112*y+x;plane[k]=plane[k+n]=plane[k+2*n]=(float)(120+value);
            }
            return plane;
        }
        static int LowerRegions(float[] view){
            int count=0;
            for(int i=64;i<128;i+=8)for(int k=i;k<i+8;k++)if(view[k]!=0){count++;break;}
            return count;
        }
        static float[] FineStripes(bool horizontal,int shift,bool colour,int contrast){
            const int n=112*112;
            var plane=new float[3*n];var wave=new[]{0,1,0,-1};
            for(int y=0;y<112;y++)for(int x=0;x<112;x++){
                int k=y*112+x;
                float v=contrast*wave[((horizontal?y:x)+shift)%4];
                plane[k]=128+v;
                plane[k+n]=colour?128-v*(.299f/.587f):128+v;
                plane[k+2*n]=colour?128:128+v;
            }
            return plane;
        }
        static void OffsetOrientationChecks(){
            const int w=VisualEngram.Width,n=w*w,span=w/VisualEngram.Cells,bins=VisualEngram.Bins;
            var wave=new[]{0,1,0,-1};
            int cases=0;
            // Expected bins follow from the analytic gradient, independent
            // of the encoder. Each untextured cell gets the same defect.
            foreach(int mask in new[]{0xa5a5,0x6996})foreach(int channel in new[]{0,1,2})
            foreach(int bin in new[]{0,2,4,6})for(int shift=0;shift<4;shift++)foreach(int spot in new[]{0,21}){
                var plane=new float[3*n];
                for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                    int k=y*w+x,cell=x/span+VisualEngram.Cells*(y/span);
                    int axis=bin==0?x:bin==2?x+y:bin==4?y:x-y;
                    int stripe=(mask&(1<<cell))==0?0:24*wave[(axis+shift+4*w)%4];
                    float v=stripe+(x%span==14&&y%span==13?spot:0);
                    plane[k]=128+(channel==2?-.228f:1)*v;
                    plane[k+n]=128+(channel==2?-.228f:channel==1?-.299f/.587f:1)*v;
                    plane[k+2*n]=128+(channel==2?1.772f:channel==1?0:1)*v;
                }
                var view=VisualEngram.Encode(plane,true);
                if(VisualEngram.VisibleMask(view)!=mask)throw new Exception("İnce yön kayboldu veya tek nokta doku oldu");
                for(int cell=0;cell<16;cell++)if((mask&(1<<cell))!=0)
                    for(int i=0;i<bins;i++)if(i!=bin&&!(view[cell*bins+bin]>view[cell*bins+i]))
                        throw new Exception("Çizgi yönü örnekleme konumuna bağlandı");
                cases++;
            }
            Check(cases==192,"192 görünümde iki çapraz yön dahil ince çizgiler seçiliyor, tek nokta düz alanı değiştirmiyor");

            int axes=0;
            foreach(bool horizontal in new[]{false,true})foreach(int contrast in new[]{36,48})foreach(int sign in new[]{-1,1}){
                var basis=FineStripes(horizontal,1,true,contrast);
                var reference=VisualEngram.Encode(basis,true);
                var orthogonal=VisualEngram.Encode(FineStripes(!horizontal,1,false,25),true);
                foreach(double light in new[]{0,4,4.99,5.01,6,8,12,16}){
                    var plane=(float[])basis.Clone();
                    for(int i=0;i<n;i++){
                        float v=(float)(sign*light*wave[((horizontal?i%w:i/w)+1)%4]);
                        plane[i]+=v;plane[i+n]+=v;plane[i+2*n]+=v;
                    }
                    var view=VisualEngram.Encode(plane,true);double same,turn;
                    if(!VisualRecall.CompareVisible(reference,view,out same)||!VisualRecall.CompareVisible(orthogonal,view,out turn)||
                        !(same<.005&&turn-same>.45))throw new Exception("Zayıf parlaklık çizgisi renk yönünü değiştirdi");
                    axes++;
                }
            }
            Check(axes==64,"64 görünümde dik yöndeki daha zayıf ışık değişimi güçlü renk çizgisinin yönünü koruyor");
        }
        static void FineOrientationChecks(){
            OffsetOrientationChecks();
            TextureBoundaryChecks();
            NeighbourContrastChecks();
            int views=0;
            foreach(bool colour in new[]{false,true})foreach(int contrast in new[]{18,51})
            foreach(bool horizontal in new[]{false,true}){
                var reference=VisualEngram.Encode(FineStripes(horizontal,1,colour,contrast),colour);
                var orthogonal=VisualEngram.Encode(FineStripes(!horizontal,1,colour,contrast),colour);
                for(int phase=0;phase<4;phase++){
                    var input=FineStripes(horizontal,phase,colour,contrast);
                    var view=VisualEngram.Encode(input,colour);
                    double same,turned;
                    if(VisualEngram.VisibleMask(view)!=65535||!VisualRecall.CompareVisible(reference,view,out same)||
                        !VisualRecall.CompareVisible(orthogonal,view,out turned)||same>.001||turned<.45||
                        (colour&&VisualEngram.Encode(input)!=null))
                        throw new Exception("İnce doku yönü kaydırmayla kayboldu");
                    views++;
                }
            }
            var checker=new float[3*112*112];
            for(int i=0;i<checker.Length;i++)checker[i]=((i%112+i/112)%2==0)?200:40;
            Check(views==32&&VisualEngram.Encode(checker,true)==null&&VisualEngram.Encode(new float[checker.Length],true)==null,
                "32 ince desende kaydırma yönü koruyor, düz alan ve tek piksel dama yön belleği üretmiyor");
            var half=FineStripes(true,0,false,51);
            for(int i=0;i<half.Length;i++)if(i/112%112>=56)half[i]=210;
            Check(VisualEngram.VisibleMask(VisualEngram.Encode(half))==255,
                "İnce doku ile düz alanın sınırı komşu sessiz bölgede yön oluşturmuyor");
        }
        static void NeighbourContrastChecks(){
            const int w=VisualEngram.Width,n=w*w,span=w/VisualEngram.Cells;
            int views=0;
            foreach(bool horizontal in new[]{false,true})foreach(bool colour in new[]{false,true})
            for(int phase=0;phase<4;phase++){
                var plane=FineStripes(horizontal,phase,colour,18);
                var reference=VisualEngram.Encode(plane,colour);
                for(int cell=0;cell<16;cell++){
                    int column=cell%4,row=cell/4;
                    if(horizontal?column==3:row==3)continue;
                    int nextColumn=column+(horizontal?1:0),nextRow=row+(horizontal?0:1);
                    var changed=(float[])plane.Clone();
                    for(int y=nextRow*span;y<(nextRow+1)*span;y++)
                    for(int x=nextColumn*span;x<(nextColumn+1)*span;x++){
                        int k=y*w+x;
                        changed[k]=240;
                        changed[k+n]=colour?128-112*(.299f/.587f):240;
                        changed[k+2*n]=colour?128:240;
                    }
                    var view=VisualEngram.Encode(changed,colour);
                    double dot=0,firstPower=0,secondPower=0;
                    for(int i=cell*VisualEngram.Bins;i<(cell+1)*VisualEngram.Bins;i++){
                        dot+=reference[i]*view[i];
                        firstPower+=reference[i]*reference[i];secondPower+=view[i]*view[i];
                    }
                    double agreement=dot/Math.Sqrt(firstPower*secondPower);
                    if(!(agreement>.99999))throw new Exception("Komşu alanın kontrastı aynı yerel izin yönünü değiştirdi: "+agreement);
                    views++;
                }
            }
            Check(views==192,"192 görüntü çiftinde komşunun renk veya parlaklık değişimi aynı bölgedeki iz yönünü koruyor");
        }
        static void TextureBoundaryChecks(){
            int views=0;
            foreach(int mask in new[]{0x00ff,0xff00,0x3333,0xcccc,0xa5a5,0x5a5a})
            foreach(bool colour in new[]{false,true})foreach(bool horizontal in new[]{false,true})for(int phase=0;phase<4;phase++){
                const int w=VisualEngram.Width,n=w*w;
                var plane=FineStripes(horizontal,phase,colour,51);
                for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                    int cell=(x/28)+4*(y/28),k=y*w+x;
                    if((mask&(1<<cell))!=0)continue;
                    plane[k]=colour?214:204;plane[k+n]=colour?128-86*(.299f/.587f):204;plane[k+2*n]=colour?128:204;
                }
                var view=VisualEngram.Encode(plane,colour);
                if(VisualEngram.VisibleMask(view)!=mask)throw new Exception("Düz yama komşu dokuyu aldı: "+mask+" / "+phase);
                var previous=VisualEngram.Encode(FineStripes(!horizontal,1,colour,51),colour);
                var learned=VisualEngram.Integrate(previous,view,.24);
                for(int i=0;i<learned.Length;i++)if((mask&(1<<(i/VisualEngram.Bins)))==0&&!Near(learned[i],previous[i]))
                    throw new Exception("Düz görünen bölgede eski yön izi komşu çizgilere kaydı");
                views++;
            }
            Check(views==96,"96 parlaklık ve renk deseninde komşu bölgenin çizgileri düz yamaya yön kanıtı eklemiyor");
        }
        static void TextureLearningChecks(){
            FineOrientationChecks();
            var original=BandTest(1);var other=VisibleBands(BandTest(0),65280);
            int runs=0,falseRegions=0,regions=0;double worst=0;
            foreach(double noise in new[]{2.25,2.75,3.25,4.25,5.5,7.25,14.5,29}){
                double oldLoss=0,newLoss=0,hidden=0,recovered=0;
                const int repeats=16;
                for(int j=0;j<repeats;j++){
                    var rng=new Random(882107+j);var prior=original;var learned=original;
                    for(int t=1;t<=24;t++){
                        var plane=TextureSample(Texture.Noise,noise,rng,0);
                        var raw=UnfilteredOrientations(plane);var view=VisualEngram.Encode(plane);
                        falseRegions+=LowerRegions(view);regions+=8;
                        double eta=.24/Math.Sqrt(1+.04*t);
                        prior=VisualEngram.Integrate(prior,raw,eta);
                        learned=VisualEngram.Integrate(learned,view,eta);
                    }
                    oldLoss+=1-FaceModel.Similarity(prior,original);
                    double loss=1-FaceModel.Similarity(learned,original);
                    newLoss+=loss;worst=Math.Max(worst,loss);hidden+=HiddenPower(learned);
                    for(int t=25;t<=32;t++)learned=VisualEngram.Integrate(learned,original,.24/Math.Sqrt(1+.04*t));
                    recovered+=1-FaceModel.Similarity(learned,original);
                    runs++;
                }
                Console.WriteLine("Yön gürültüsü ±{0} · eski {1:F6} · yeni {2:F6} · gizli güç {3:F6} · dönüş {4:F6}",
                    noise,oldLoss/repeats,newLoss/repeats,hidden/repeats,recovered/repeats);
                if(!(newLoss<oldLoss&&newLoss/repeats<.005&&hidden/repeats>.45&&recovered/repeats<.001))
                    throw new Exception("Gürültülü örtüde aşırı aşınma "+noise);
            }
            Console.WriteLine("Yanlış dolu bölge {0}/{1} · en yüksek dizi hatası {2:F6}",falseRegions,regions,worst);
            Check(runs==128&&falseRegions<.01*regions,"Sekiz gürültü düzeyinde 128 dizide görünmeyen yönler korunuyor");
            int intact=0,rejected=0;double weakest=1;
            foreach(Texture kind in Enum.GetValues(typeof(Texture))){
                if(kind==Texture.Noise)continue;
                foreach(double a in new[]{9.3,21})for(int j=0;j<16;j++){
                    var plane=TextureSample(kind,a,null,j*Math.PI/8);
                    var raw=UnfilteredOrientations(plane,true);var view=VisualEngram.Encode(plane);
                    if(kind==Texture.Spot||kind==Texture.Cluster){
                        if(LowerRegions(view)==0&&LowerRegions(raw)>0)rejected++;
                    }else{
                        if(raw.SequenceEqual(view))intact++;
                        if(kind==Texture.Stripe){
                            var learned=original;
                            for(int t=1;t<=24;t++)learned=VisualEngram.Integrate(learned,view,.24/Math.Sqrt(1+.04*t));
                            weakest=Math.Min(weakest,FaceModel.Similarity(VisibleBands(learned,65280),other));
                        }
                    }
                }
            }
            Console.WriteLine("Doku · aynı {0} · bastırılan {1} · en düşük yeni yön benzerliği {2:F6}",intact,rejected,weakest);
            Check(rejected==64,"Yalıtılmış nokta ve küçük leke tek başına bölgeyi görünür yapmıyor");
            Check(intact==192&&weakest>.98,"İki kontrastta çizgi, ara açı, çapraz doku ve basamak kenarı korunuyor");
            RecallAfterNoisyViews();
        }
        static void RecallAfterNoisyViews(){
            var b=Fresh();var p=SpeakerOwner(b);var recall=b.Attention.Recall;
            var start=p.Engram.Pattern.ToArray();var random=new Random(771289);
            var identity=p.Vector.ToArray();var voice=SpeechAxis(0);
            int seed=b.Seed;var choice=b.Action;
            for(int t=1;t<=24;t++){
                At(b,30+40*t);
                var view=VisualEngram.Encode(TextureSample(Texture.Noise,5.5,random,0));
                recall.See(b,p,p.Vector,view);
            }
            foreach(int when in new[]{1000,1040,1080})p.Speaker.Learn(voice,when,1);
            var stored=p.Engram.ProtectedWeights.ToArray();var speaker=p.Speaker.ProtectedMean.ToArray();
            recall.Clear();b.PersonSeen=false;b.VisiblePerson=null;At(b,1120);
            double error;
            Check(recall.VoiceCue(b,1120,voice)==p&&VisualRecall.CompareVisible(start,recall.Activity,out error)&&
                error<.005&&p.Engram.Encounters==25&&p.Engram.Tests==0&&p.Speaker.Recalls==1&&
                !b.PersonSeen&&b.VisiblePerson==null&&p.Vector.SequenceEqual(identity)&&
                stored.SequenceEqual(p.Engram.ProtectedWeights)&&speaker.SequenceEqual(p.Speaker.ProtectedMean)&&
                seed==b.Seed&&b.Action==choice,
                "Gürültülü 24 görünümden 130 saniye sonra sesle hatırlama yeni bir görüş veya eğitim sayılmıyor");
        }
        // Static public fixture only. Count rejected views separately so
        // dropping difficult inputs cannot by itself improve the comparison.
        static void TexturePortraitChecks(){
            const int n=112*112;
            var src=new float[3*n];
            using(var stream=typeof(Checks).Assembly.GetManifestResourceStream("Tunek.TestPortrait"))
            using(var original=new System.Drawing.Bitmap(stream))
            using(var resized=new System.Drawing.Bitmap(original,112,112)){
                for(int y=0;y<112;y++)for(int x=0;x<112;x++){
                    var color=resized.GetPixel(x,y);int i=112*y+x;
                    src[i]=color.R;src[i+n]=color.G;src[i+2*n]=color.B;
                }
            }
            var reference=VisualEngram.Encode(src);var plane=new float[3*n];
            int ordinary=0,dim=0,baseline=0;
            int paired=0,previous=0;
            double oldSame=0,newSame=0,oldTurn=0,newTurn=0;
            foreach(double contrast in new[]{.2,.25,.3,.35,.4,.6,.8,1,1.2}){
                int index=0,kept=0;
                foreach(int dx in new[]{-2,-1,0,1,2})foreach(int dy in new[]{-2,-1,0,1,2})
                foreach(double noise in new[]{0.0,2,4,8}){
                    var rng=new Random(7915239+index++);
                    for(int y=0;y<112;y++)for(int x=0;x<112;x++){
                        int i=y*112+x,k=Math.Min(111,Math.Max(0,y+dy))*112+Math.Min(111,Math.Max(0,x+dx));
                        double z=noise*(2*rng.NextDouble()-1);
                        for(int c=0;c<3;c++)plane[i+c*n]=(float)Math.Min(255,Math.Max(0,120+contrast*(src[k+c*n]-120)+z));
                    }
                    double mismatch;
                    if(VisualRecall.CompareVisible(reference,UnfilteredOrientations(plane),out mismatch))baseline++;
                    var view=VisualEngram.Encode(plane);
                    if(view==null)continue;
                    double prior;
                    bool oldOk=GlobalOrientationComparison(reference,view,out prior);
                    if(oldOk)previous++;
                    if(!VisualRecall.CompareVisible(reference,view,out mismatch))continue;
                    kept++;
                    if(!oldOk)continue;
                    paired++;oldSame+=prior;newSame+=mismatch;
                    // Rotate the local orientations by 90 degrees. Spatial
                    // coverage, strength, shift and noise are held constant.
                    var turned=new float[view.Length];
                    for(int k=0;k<view.Length;k+=VisualEngram.Bins)
                        for(int i=0;i<VisualEngram.Bins;i++)
                            turned[k+i]=view[k+(i+VisualEngram.Bins/2)%VisualEngram.Bins];
                    if(!GlobalOrientationComparison(reference,turned,out prior)||
                        !VisualRecall.CompareVisible(reference,turned,out mismatch))
                        throw new Exception("Yön dönüşü ortak alanı değiştirdi");
                    oldTurn+=prior;newTurn+=mismatch;
                }
                Console.WriteLine("Test portresi · kontrast {0} · değerlendirilebilir {1}/100",contrast,kept);
                if(contrast<.35)dim+=kept;else ordinary+=kept;
            }
            Console.WriteLine("Test portresi · eski {0}/900 · yeni {1}/900",baseline,ordinary+dim);
            Check(ordinary>=590&&dim>=225,"Sabit portre dönüşümlerinde kullanılabilir yönler ve düşük kontrast kayıpları ayrı ölçülüyor");
            Console.WriteLine("    Ortak {0} · aynı yön {1:F5} → {2:F5}, çevrilmiş {3:F5} → {4:F5}",
                paired,oldSame/paired,newSame/paired,oldTurn/paired,newTurn/paired);
            Check(paired==previous&&paired==ordinary+dim&&newSame-oldSame<.015*paired&&
                newTurn-newSame>oldTurn-oldSame,
                "Aynı örtülerde kaydırma ve gürültü hatası sınırlı, çevrilmiş yönlerle ayrım artıyor");
        }
    }
}
