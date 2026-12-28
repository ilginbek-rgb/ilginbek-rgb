using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using Windows.Storage.Streams;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;

namespace Tunek
{
    public static partial class Checks
    {
        static SoftwareBitmap PortraitAt(Rectangle target)
        {
            const int w=600,h=380;
            using(var src=typeof(Checks).Assembly.GetManifestResourceStream("Tunek.TestPortrait"))
            using(var portrait=new Bitmap(src))
            using(var canvas=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(canvas)){
                    g.Clear(Color.Gray);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(portrait,target);
                }
                var bits=canvas.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,canvas.PixelFormat);
                var pixels=new byte[w*h*4];
                try{System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);}
                finally{canvas.UnlockBits(bits);}
                var frame=new SoftwareBitmap(BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore);
                using(var writer=new DataWriter()){writer.WriteBytes(pixels);frame.CopyFromBuffer(writer.DetachBuffer());}
                return frame;
            }
        }
        static void MouthClippingChecks(){
            var box=new BitmapBounds{X=8,Y=8,Width=80,Height=80};
            const int size=96;
            using(var gray=new SoftwareBitmap(BitmapPixelFormat.Gray8,size,size)){
                int cases=0;
                foreach(bool mouth in new[]{true,false})foreach(int column in Enumerable.Range(0,10)){
                    int top=mouth?60:30;
                    int row=SpeakerBinding.ContrastRow(8,80,top,5);
                    foreach(var patch in new[]{new byte[0],new byte[]{0},new byte[]{255},new byte[]{0,255},new byte[]{255,0},
                        new byte[]{0,0},new byte[]{255,255},new byte[]{1,1},new byte[]{254,254}}){
                        var pixels=Enumerable.Repeat((byte)160,size*size).ToArray();
                        for(int x=0;x<size;x++)pixels[row*size+x]=60;
                        for(int i=0;i<patch.Length;i++)pixels[row*size+SpeakerBinding.ContrastColumn(8,80,(column+i)%10)]=patch[i];
                        bool clipped=patch.Count(v=>v==255)>1||patch.Count(v=>v==0)>1;
                        double rowLevel=patch.Length==2&&patch[0]==patch[1]?(7*60+patch[0])/8.0:60;
                        double expected=1-10*rowLevel/(9*160+rowLevel);
                        using(var writer=new DataWriter()){writer.WriteBytes(pixels);gray.CopyFromBuffer(writer.DetachBuffer());}
                        double reference;double lip=SpeakerBinding.Mouth(gray,box,out reference);
                        double patched=mouth?lip:reference,untouched=mouth?reference:lip;
                        if(untouched!=0||(clipped?!double.IsNaN(patched):!Near(patched,expected)))
                            throw new Exception("Ağız veya referans yamasında kırpılmış düzey yanlış ölçüldü · "+mouth+" / "+BitConverter.ToString(patch));
                        if(clipped){
                            Person owner;var bird=TrainingVoice(out owner);var sense=bird.Attention.Speaker;
                            bird.Time=220;bird.VisiblePerson=owner;bird.PersonSeen=true;
                            var levels=GainLevels(12,2143*(column+1));
                            for(int i=0;i<levels.Length;i++)
                                sense.ViewAt(217+i*.25,true,owner,i==5?lip:.2+.5*levels[i],i==5?reference:0);
                            var clip=sense.Capture(bird,220,3,true,EdgeEnvelope(levels));
                            if(clip!=null||sense.Flow[VoiceResult.UncertainFace]!=1)
                                throw new Exception("Doygun ölçüm ses-yüz eşleşmesini destekledi");
                        }
                        cases++;
                    }
                }
                Check(cases==180,"180 yapay görüntüde siyah ve beyaz sınırlara kırpılan satırlar ölçülmüyor, ölçülebilen koyu ve açık ayrıntı korunuyor");
            }
        }
        static void MirroredMouthChecks(){
            const int w=416,h=224;int cases=0;
            using(var gray=new SoftwareBitmap(BitmapPixelFormat.Gray8,w,h)){
                foreach(int width in new[]{60,64,80,100,120,160,200})
                foreach(int height in new[]{75,100})foreach(int phase in new[]{0,3}){
                    double mouth=0,control=0;
                    for(int view=0;view<4;view++){
                        bool mirror=(view&1)!=0;
                        var box=new BitmapBounds{X=(uint)(view<2?9:161),Y=(uint)(view<2?7:87),Width=(uint)width,Height=(uint)height};
                        var pixels=new byte[w*h];
                        for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                            int ink=(17*x+13*y+3*x*y+phase)%71;
                            int light=((y+phase)/5)%3==0?38+ink:100+ink;
                            pixels[((int)box.Y+y)*w+(int)box.X+(mirror?width-1-x:x)]=(byte)light;
                        }
                        using(var writer=new DataWriter()){writer.WriteBytes(pixels);gray.CopyFromBuffer(writer.DetachBuffer());}
                        double reference;double lip=SpeakerBinding.Mouth(gray,box,out reference);
                        if(view==0){mouth=lip;control=reference;}
                        if(!(mouth>.05&&control>.05&&Near(lip,mouth)&&Near(reference,control)))
                            throw new Exception("Aynı yüz yamasının ağız ölçümü: "+width+" / "+height+" / "+view);
                    }
                    cases++;
                }
            }
            Check(cases==28,"28 dokulu yüz yamasının ağız ve referans kontrastı yatay yansıma ve görüntüde yer değiştirmeyle değişmiyor");
        }
        static void IndependentMouthPixels(){
            const int size=144;int cases=0;
            using(var gray=new SoftwareBitmap(BitmapPixelFormat.Gray8,size,size)){
                var pixels=Enumerable.Repeat((byte)125,size*size).ToArray();
                using(var writer=new DataWriter()){writer.WriteBytes(pixels);gray.CopyFromBuffer(writer.DetachBuffer());}
                var field=new RetinalField(size,size,RetinalAim.Centre,CameraEpoch);
                var frame=new SpatialRetina(EyeSample(0),CameraEpoch).Observe(field,null,null,null);
                foreach(int width in new[]{18,28,30,31,32,33,34,35,48,70})foreach(int height in new[]{12,24,29,30,31,32,33,34,35,80})
                foreach(bool outside in new[]{false,true}){
                    var box=new Rectangle(outside?size-width+2:(size-width)/2,(size-height)/2,width,height);
                    var distinctX=Enumerable.Range(0,10).Select(k=>SpeakerBinding.ContrastColumn(box.X,width,k)).Distinct().Count();
                    var distinctY=new[]{30,60}.SelectMany(top=>Enumerable.Range(0,10).Select(k=>SpeakerBinding.ContrastRow(box.Y,height,top,k))).Distinct().Count();
                    bool available=!outside&&distinctX==10&&distinctY==20;
                    var cameraBox=new BitmapBounds{X=(uint)box.X,Y=(uint)box.Y,Width=(uint)width,Height=(uint)height};
                    double reference,lip=SpeakerBinding.Mouth(gray,cameraBox,out reference);
                    if((!double.IsNaN(lip))!=available||(!double.IsNaN(reference))!=available||
                        EyeRoom.SpeechWithin(frame,box)!=available)
                        throw new Exception("Aynı yüz pikseli bağımsız dudak ölçümü sayıldı · "+width+" / "+height+" / "+outside);
                    cases++;
                }
            }
            Check(cases==200,"200 yüz alanında dudak ve kontrol şeritleri yalnız birbirinden ayrı ve görüntü içindeki piksellerden ölçülüyor");
        }
        static void MouthExposureChecks(){
            IndependentMouthPixels();
            MirroredMouthChecks();
            MouthClippingChecks();
            var box=new BitmapBounds{X=8,Y=8,Width=80,Height=80};
            const int size=96;
            using(var gray=new SoftwareBitmap(BitmapPixelFormat.Gray8,size,size)){
                Func<double,double,double[]> measure=(gain,opening)=>{
                    var pixels=Enumerable.Repeat((byte)Math.Round(124*gain),size*size).ToArray();
                    int mouth=SpeakerBinding.ContrastRow(8,80,60,5),control=SpeakerBinding.ContrastRow(8,80,30,4);
                    for(int x=0;x<size;x++){
                        pixels[mouth*size+x]=(byte)Math.Round((104-80*opening)*gain);
                        pixels[control*size+x]=(byte)Math.Round(90*gain);
                    }
                    using(var writer=new DataWriter()){writer.WriteBytes(pixels);gray.CopyFromBuffer(writer.DetachBuffer());}
                    double reference;double lip=SpeakerBinding.Mouth(gray,box,out reference);
                    return new[]{lip,reference};
                };
                int staticWindows=0,moving=0;
                foreach(bool still in new[]{true,false})for(int seed=1;seed<=16;seed++){
                    Person owner;var bird=TrainingVoice(out owner);var sense=bird.Attention.Speaker;
                    var levels=GainLevels(12,2143*seed);var noise=new Random(7319*seed);
                    double lo=1,hi=0;bird.Time=220;bird.VisiblePerson=owner;bird.PersonSeen=true;
                    for(int i=0;i<levels.Length;i++){
                        var face=measure(.35+1.4*noise.NextDouble(),still?.65:levels[i]);
                        sense.ViewAt(217+i*.25,true,owner,face[0],face[1]);
                        lo=Math.Min(lo,face[0]);hi=Math.Max(hi,face[0]);
                    }
                    var clip=sense.Capture(bird,220,3,true,EdgeEnvelope(levels));
                    if(still&&hi-lo<.025&&clip==null&&sense.Flow[VoiceResult.StillFace]==1)staticWindows++;
                    if(!still&&clip!=null&&clip.Distinct)moving++;
                    sense.Discard(clip);sense.Clear();
                }
                Check(staticWindows==16&&moving>=14,"Kamera kazancı değişirken sabit ağız 16 dizide durgun kaldı, eşzamanlı hareket "+moving+"/16 dizide ölçüldü");
                var dark=measure(.1,.65);
                Check(double.IsNaN(dark[0])&&double.IsNaN(dark[1]),"Karanlık ağız ve kontrol bölgesi konuşma zamanlamasına ölçüm vermiyor");
            }
        }
        static async Task MovingPortrait(FaceDetector detector)
        {
            MouthExposureChecks();
            TexturePortraitChecks();
            var eyeBird=Fresh();var eyePose=new BirdMotion();var eyeGaze=new GazeMotion();
            double[] pupils=new double[2],light=new double[2];
            for(int exposure=0;exposure<2;exposure++){
                using(var gray=new SoftwareBitmap(BitmapPixelFormat.Gray8,80,48)){
                    byte[] samples=Enumerable.Repeat((byte)(exposure==0?25:225),80*48).ToArray();
                    using(var writer=new DataWriter()){writer.WriteBytes(samples);gray.CopyFromBuffer(writer.DetachBuffer());}
                    light[exposure]=CameraSense.MeanLight(gray);
                }
                eyeBird.Brightness=light[exposure];
                for(int t=0;t<35;t++){double now=20+(exposure*35+t)*.04;eyePose.Sample(eyeBird,now,false);eyeGaze.Update(eyeBird,eyePose,now);}
                pupils[exposure]=eyePose.Pupil;
            }
            Check(light[1]-light[0]>.75&&pupils[0]-pupils[1]>.40,"Gerçek kare parlaklığı hesabı göz bebeğini karanlıkta genişletip ışıkta küçültüyor");
            var bird=Fresh();var motion=new BirdMotion();var gaze=new GazeMotion();double clock=35;
            var inputs=new[]{new Rectangle(38,42,128,140),new Rectangle(342,120,204,224)};
            var views=new System.Windows.Point[2];var areas=new double[2];var turns=new double[2];float[] first=null,firstEdges=null;
            using(var recognition=new FaceModel())for(int i=0;i<2;i++){
                using(var color=PortraitAt(inputs[i]))
                using(var gray=SoftwareBitmap.Convert(color,BitmapPixelFormat.Gray8)){
                    var faces=await WinTask.Run(detector.DetectFacesAsync(gray));
                    Check(faces.Count==1,"Windows yüz algılayıcısı taşınmış portreyi buluyor · kare "+(i+1));
                    var box=faces[0].FaceBox;views[i]=CameraSense.FaceDirection(box,color.PixelWidth,color.PixelHeight);
                    areas[i]=(double)box.Width*box.Height/(color.PixelWidth*color.PixelHeight);
                    float[] edges;var feature=recognition.Feature(color,box,out edges);
                    Check(edges!=null&&edges.Length==VisualEngram.Count&&Math.Abs(FaceModel.Similarity(edges,edges)-1)<.001,
                        "Test portresi yön hücrelerini uyarıyor · kare "+(i+1));
                    if(firstEdges==null)firstEdges=edges;
                    else {
                        double overlap=FaceModel.Similarity(firstEdges,edges);
                        Console.WriteLine("    Test portresi yön benzerliği {0:F3}",overlap);
                        Check(overlap>.30,"Konum ve ölçek değişirken test portresinin yön örüntüsü korunuyor");
                    }
                    if(first==null)first=feature;
                    else Check(FaceModel.Similarity(first,feature)>.58,"Ölçeği ve konumu değişen test portresinde yerel yüz temsili eşleşiyor");
                    Life.ObservePerson(bird,true,false,0);bird.FaceX=views[i].X;bird.FaceY=views[i].Y;bird.FaceArea=areas[i];
                    for(int t=0;t<20;t++){clock+=.04;motion.Sample(bird,clock,false);gaze.Update(bird,motion,clock);}
                    turns[i]=motion.HeadTurn;
                }
            }
            Check(views[0].X-views[1].X>.65&&views[0].Y>views[1].Y&&areas[1]>1.8*areas[0]&&turns[0]>turns[1]+15,
                "Gerçek portre piksellerindeki yer ve ölçek değişikliği Windows algısından 3B baş dönüşüne ulaşıyor");
        }
    }
}
