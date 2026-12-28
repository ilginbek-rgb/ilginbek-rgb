using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using Drawing=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static byte[] RetinalPattern(int width,int height,int shift,bool all=false,int extra=0){
            var result=new byte[width*height*4];var noise=new Random(123);
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                int v=noise.Next(24,205);
                if(!all&&(x<44||x>=146||y<34||y>=112))v=41;
                int k=(y*width+(x+width+shift)%width)*4;
                result[k]=result[k+1]=result[k+2]=(byte)(v+extra);result[k+3]=255;
            }
            return result;
        }
        static void HighRateRetinalMotion(){
            const int w=210,h=150;
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            var region=new Drawing.Rectangle(30,26,174,94);
            foreach(int rate in new[]{15,25,30,60,120}){
                var eye=new Retina();var bird=Fresh();var scene=bird.Attention.Language;
                int measured=0;
                for(int i=0;i<=rate/2;i++){
                    double seconds=i/(double)rate;
                    int shift=3*(int)Math.Floor(25*seconds+1e-8);
                    var stamp=origin.AddSeconds(seconds);
                    var field=eye.Read(RetinalPattern(w,h,shift),w,h,null,stamp,500+seconds);
                    double? direction=field.LocalDirection(region);
                    if(seconds>=.04){
                        if(!field.HasPair||!direction.HasValue||Math.Abs(direction.Value)<3||
                            field.Flow.Any(v=>v.Seconds<.04-1e-10||v.Seconds>.15))
                            throw new Exception("Retina hareket zamanını kaybetti · "+rate+" / "+i);
                        measured++;
                    }else if(field.HasPair)throw new Exception("Tek veya çok yakın iki kareden hareket üretildi");
                    At(bird,100+seconds);
                    scene.See(bird,new[]{new RoomItem{Class=41,MotionDirection=direction}},stamp,stamp,null);
                }
                var vision=bird.Mind.Vision;
                Check(measured>0&&vision.Encounters[41]==1&&Near(vision.Directions[41*8+4],1)&&Near(vision.Directions.Sum(),1),
                    "Kameranın örnekleme hızından bağımsız olarak aynı yatay hareket bir kez öğreniliyor · "+rate+" kare/sn");
            }
            foreach(string change in new[]{"grid","device","arrival","reset"}){
                var eye=new Retina();int width=w;
                var stationary=RetinalPattern(w,h,0);
                for(int i=0;i<8;i++)eye.Read(stationary,w,h,null,origin.AddMilliseconds(10*i),i*.01);
                var stamp=origin.AddMilliseconds(change=="arrival"?1100:80);
                double acquired=change=="device"?1.1:.08;
                if(change=="grid")width-=6;
                if(change=="reset")eye.Reset();
                var image=RetinalPattern(width,h,0);
                var first=eye.Read(image,width,h,null,stamp,acquired);
                var early=eye.Read(image,width,h,null,stamp.AddMilliseconds(15),acquired+.015);
                var later=eye.Read(image,width,h,null,stamp.AddMilliseconds(50),acquired+.05);
                Check(!first.HasPair&&!early.HasPair&&later.HasPair&&later.Flow.Count==0,
                    "Görüntü kesintisinden sonra iki eski hareket örneği de bırakılıyor · "+change);
            }
        }
        static void ExposureOrTranslation(){
            const int w=80,h=80,centre=34;
            int cases=0;
            foreach(bool vertical in new[]{false,true})foreach(int orientation in new[]{-1,1})
            foreach(int step in new[]{-1,1})foreach(string pattern in new[]{"random","gain","detail"})
            foreach(bool rounded in new[]{false,true})foreach(int seed in new[]{43,193,777}){
                var previous=new byte[w*h];var now=new byte[w*h];var noise=new Random(seed);
                var motif=new byte[9*w];
                for(int i=0;i<motif.Length;i++)motif[i]=(byte)noise.Next(3,25);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int axis=orientation*((vertical?y:x)-centre)+16;
                    int level=axis>=0&&axis<33?motif[(vertical?x:y)*9+axis%9]*(1<<(axis/9)):20;
                    previous[y*w+x]=(byte)(pattern=="random"?noise.Next(7,220):level+7);
                }
                int shift=9*orientation*step,dx=vertical?0:shift,dy=vertical?shift:0;
                if(pattern=="detail"){
                    int srcX=centre+dx+4*Math.Sign(dx),srcY=centre+dy+4*Math.Sign(dy);
                    previous[srcY*w+srcX]+=40;
                }
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int quantization=rounded&&(5*x+y)%7==0?1:0;
                    now[y*w+x]=(byte)(3+quantization+previous[(y+dy+h)%h*w+(x+dx+w)%w]);
                }
                var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch){HasPair=true};
                Retina.Flow(field,previous,now,.08,(x,y)=>x==centre&&y==centre||x==centre+dx&&y==centre+dy,
                    (x,y)=>x==centre&&y==centre);
                bool measured=field.Flow.Count==1&&field.Flow[0].Dx==-dx&&field.Flow[0].Dy==-dy;
                bool ambiguous=pattern=="gain";
                if(measured==ambiguous||ambiguous&&(field.Flow.Count!=0||field.StationaryTexture.Count!=0))
                    throw new Exception("Parlaklık kazancı ile kayma ayırt edilemedi · "+vertical+" / "+orientation+" / "+step+" / "+pattern+" / "+rounded);
                cases++;
            }
            Check(cases==144,"144 karşılaştırmada hem ışık değişimi hem kaymayla açıklanan doku belirsiz kalıyor, ayırt edici ayrıntının kayması korunuyor");
        }
        static void FineRetinalMotion(){
            WideRetinalOffsets();
            ExposureOrTranslation();
            const int w=128,h=112;
            var region=new Drawing.Rectangle(24,22,82,70);
            var origin=new byte[w*h];new Random(873).NextBytes(origin);
            foreach(int dx in new[]{-2,-1,0,1,2})foreach(int dy in new[]{-2,-1,0,1,2}){
                var now=(byte[])origin.Clone();var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch){HasPair=true};
                for(int y=region.Top;y<region.Bottom;y++)for(int x=region.Left;x<region.Right;x++)
                    now[y*w+x]=origin[(y-dy)*w+x-dx];
                Retina.Flow(field,origin,now,.08);
                var direction=field.LocalDirection(region);
                if(dx==0&&dy==0){
                    if(direction.HasValue||field.Flow.Count!=0)throw new Exception("Duran dokuda yön oluştu");
                }else if(!direction.HasValue||Math.Abs(Math.Cos(direction.Value)*dx+Math.Sin(direction.Value)*dy+
                    Math.Sqrt(dx*dx+dy*dy))>1e-8||field.Flow.Count(v=>v.Dx==dx&&v.Dy==dy)<9)
                    throw new Exception("Küçük yer değişimi çözülemedi · "+dx+" / "+dy);
            }
            Check(true,"24 küçük yer değişiminin yönü doğru ölçülürken duran doku yön üretmiyor");
            foreach(int shift in new[]{-2,-1,1,2}){
                var now=new byte[w*h];var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch){HasPair=true};
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)now[y*w+x]=origin[y*w+(w+x-shift)%w];
                Retina.Flow(field,origin,now,.08);
                var middle=new Drawing.Rectangle(45,34,40,47);
                Check(field.Flow.Count(v=>v.Dx==shift&&v.Dy==0)>25&&!field.LocalDirection(middle).HasValue,
                    "Tüm görüntünün küçük kayması ortadaki nesneye hareket olarak yazılmıyor · "+shift);
            }
            var stripes=new byte[w*h];var shifted=new byte[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                stripes[y*w+x]=(byte)((x%8)*32);shifted[y*w+x]=(byte)(((x+7)%8)*32);
            }
            var ambiguous=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch){HasPair=true};
            Retina.Flow(ambiguous,stripes,shifted,.08);
            Check(ambiguous.Flow.Count==0,"Yinelenen çizgilerde birden çok yön aynı uyumu verince küçük hareket belirsiz kalır");
        }
        static void WideRetinalOffsets(){
            const int w=48,h=48,c=20,r=Retina.PatchRadius;
            var before=new byte[w*h];new Random(213).NextBytes(before);
            int paths=0;
            for(int dy=-12;dy<=12;dy++)for(int dx=-12;dx<=12;dx++){
                if(dx==0&&dy==0)continue;
                var now=(byte[])before.Clone();
                for(int y=c-r;y<=c+r;y++)for(int x=c-r;x<=c+r;x++)now[y*w+x]=before[(y-dy)*w+x-dx];
                var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
                Retina.Flow(field,before,now,.08);
                if(field.Flow.Count!=1||field.Flow[0].Dx!=dx||field.Flow[0].Dy!=dy)
                    throw new Exception("Retinanın ölçüm alanında çözülemeyen yer değişimi · "+dx+" / "+dy);
                paths++;
            }
            foreach(bool vertical in new[]{false,true})foreach(int sign in new[]{-1,1}){
                var earlier=(byte[])before.Clone();var now=(byte[])before.Clone();
                var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
                int stride=sign*(vertical?w:1);
                for(int y=c-r;y<=c+r;y++)for(int x=c-r;x<=c+r;x++){
                    int i=y*w+x;
                    earlier[i-7*stride]=now[i]=before[i+12*stride];
                }
                Retina.Flow(field,earlier,now,.08);
                if(field.Flow.Count!=0)throw new Exception("Özdeş iki görünür kaynak arasından yön seçildi");
                Retina.Flow(field,earlier,now,.08,(x,y)=>x!=c-(vertical?0:7*sign)||y!=c-(vertical?7*sign:0));
                if(field.Flow.Count!=1||field.Flow[0].Dx!=(vertical?0:-12*sign)||field.Flow[0].Dy!=(vertical?-12*sign:0))
                    throw new Exception("Yalnızca bir kaynak görünürken gerçek yer değişimi kayboldu");
            }
            Check(paths==624,"624 tam piksel kaymasında görülen konum ölçülüyor, iki eşleşme görünürse yön belirsiz kalıyor");
            NoisyMotionReference();
        }
        static void NoisyMotionReference(){
            const int w=48,c=20,r=Retina.PatchRadius;
            var random=new Random(4041);int moving=0,uncertain=0;
            for(int trial=0;trial<64;trial++){
                var before=new byte[w*w];var now=new byte[w*w];
                random.NextBytes(before);random.NextBytes(now);
                int dx=random.Next(-12,13),dy=random.Next(-12,13);
                int noise=new[]{0,12,60,220}[trial%4];
                for(int y=c-r;y<=c+r;y++)for(int x=c-r;x<=c+r;x++)
                    now[y*w+x]=(byte)Math.Max(0,Math.Min(255,before[(y-dy)*w+x-dx]+random.Next(-noise,noise+1)));
                Func<int,int,bool> visible=(x,y)=>x==c&&y==c||(x*7+y+trial)%9!=0;
                Func<int,int,int> distance=(sx,sy)=>{
                    int sum=0;
                    for(int y=c-6;y<=c+6;y+=3)for(int x=c-6;x<=c+6;x+=3){
                        int a=y*w+x,b=(y-sy)*w+x-sx;
                        sum+=Math.Abs((now[a+1]-now[a-1])-(before[b+1]-before[b-1]));
                        sum+=Math.Abs((now[a+w]-now[a-w])-(before[b+w]-before[b-w]));
                    }
                    return sum;
                };
                var scores=(from sy in Enumerable.Range(-12,25) from sx in Enumerable.Range(-12,25)
                    where visible(c-sx,c-sy) let cost=distance(sx,sy) orderby cost select new{sx,sy,cost}).Take(2).ToArray();
                int still=distance(0,0);var best=scores[0];
                bool accepted=still>=420&&best.cost<still*.57&&best.cost+60<scores[1].cost*.87;
                var field=new RetinalField(w,w,RetinalAim.Centre,CameraEpoch);
                Retina.Flow(field,before,now,.08,visible);
                if(field.Flow.Count!=(accepted?1:0)||accepted&&(field.Flow[0].Dx!=best.sx||field.Flow[0].Dy!=best.sy))
                    throw new Exception("Retina yönü eksiksiz piksel karşılaştırmasından ayrıldı · "+trial);
                if(accepted)moving++;else uncertain++;
            }
            Check(moving>0&&uncertain>0,"64 gürültülü ve kısmen örtülü yamada hızlandırılmış karşılaştırma tam hesapla aynı yönü veya belirsizliği veriyor");
        }
        static void OccludedRetinalMotion(){
            const int w=210,h=150,x=90,y=76;
            var before=new byte[w*h];new Random(4371).NextBytes(before);
            var after=new byte[w*h];
            for(int j=0;j<h;j++)for(int i=6;i<w;i++)after[j*w+i]=before[j*w+i-6];
            var at=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(string mode in new[]{"clear","newly visible","origin hidden","destination hidden"}){
                var field=new RetinalField(w,h,RetinalAim.Centre,at);
                Retina.Flow(field,before,after,.12,
                    (a,b)=>b!=y||!(mode=="newly visible"&&a==x||mode=="origin hidden"&&a==x-6),
                    (a,b)=>mode!="destination hidden"||a!=x||b!=y);
                Check(field.Flow.Any(v=>v.X==x&&v.Y==y&&v.Dx==6&&v.Dy==0)==(mode=="clear")&&
                    field.Flow.Any(v=>v.X==x&&v.Y==y+14&&v.Dx==6&&v.Dy==0),
                    "Örtülü yama yön kanıtından çıkarılırken yanındaki görünür hareket ölçülüyor · "+mode);
            }
            var camera=new RetinalField(w,h,RetinalAim.Centre,at);
            for(int i=0;i<camera.Colour.Length;i+=4){camera.Colour[i+1]=230;camera.Colour[i+3]=255;}
            var input=new SpatialRetina(EyeSample(0),at).Observe(camera,EyeBlock(at,.12,3),null,null);
            var room=EyeRoom.From(input);var colours=room.Field.Colour;
            int yes=0,no=0;
            var random=new Random(4129);
            for(int i=0;i<500;i++){
                int width=random.Next(2,70),height=random.Next(2,65);
                var box=new Drawing.Rectangle(random.Next(w-width+1),random.Next(h-height+1),width,height);
                bool face=i%2==0,core=true;int seen=0,mx=width/5,my=height/6;
                for(int row=0;row<height;row++)for(int col=0;col<width;col++){
                    if(colours[((box.Top+row)*w+box.Left+col)*4+1]!=96){seen++;continue;}
                    if(col>=mx&&col<width-mx&&row>=my&&row<height-my)core=false;
                }
                bool visible=core&&seen>=(face?.94:.82)*width*height;
                if(visible)yes++;else no++;
                if(room.Supports(box,face)!=visible)throw new Exception("Görünür piksel toplamı doğrudan sayımla uyuşmadı");
            }
            Check(yes>0&&no>0,"500 yüz ve nesne alanında örtü hesabı tek tek görülen piksellerle eşleşiyor");
        }
        static void ObjectMotionBoundaries(){
            RelativeRetinalMotion();
            RelativePatchMotion();
            RelativePatchSupport();
            var region=new Drawing.Rectangle(50,50,80,80);
            foreach(bool vertical in new[]{false,true})foreach(int sign in new[]{-1,1}){
                var field=new RetinalField(210,210,RetinalAim.Centre,DateTime.UtcNow){HasPair=true};
                Action<int,int> add=(position,count)=>{
                    int p=sign>0?position:179-position;
                    for(int i=0;i<count;i++){
                        int q=65+i*10;
                        field.Flow.Add(new FlowSample(vertical?q:p,vertical?p:q,vertical?0:3*sign,vertical?3*sign:0,.12));
                    }
                };
                // Both centres are inside. Part of each measured patch is outside.
                add(55,3);
                bool uncertain=!field.LocalDirection(region).HasValue;
                field.Flow.Clear();
                // The first complete patch starts exactly at the object's edge.
                add(60,3);
                double? first=field.LocalDirection(region);
                // Five neighbouring patches that cross the boundary cannot vote for a pan.
                add(131,5);double? near=field.LocalDirection(region);
                add(151,5);
                Check(uncertain&&first.HasValue&&near==first&&!field.LocalDirection(region).HasValue,
                    "Kenar yaması ne nesneye ne arka plana yön oyu veriyor, tümüyle dışarıdaki hareket kamera kaymasını ayırıyor · "+vertical+" / "+sign);
            }
            const int w=168,h=150;
            var box=new Drawing.Rectangle(48,27,90,90);
            var before=Enumerable.Repeat((byte)80,w*h).ToArray();
            var after=(byte[])before.Clone();var random=new Random(759);
            for(int y=28;y<112;y++)for(int x=43;x<48;x++){
                byte texture=(byte)random.Next(240);
                before[y*w+x]=texture;after[(y+3)*w+x]=texture;
            }
            var measured=new RetinalField(w,h,RetinalAim.Centre,DateTime.UtcNow){HasPair=true};
            Retina.Flow(measured,before,after,.12);
            var direction=measured.LocalDirection(box);
            var bird=Fresh();var scene=bird.Attention.Language;
            for(int i=0;i<4;i++){
                At(bird,100+i);var at=measured.At.AddSeconds(i);
                scene.See(bird,new[]{new RoomItem{Class=41,MotionDirection=direction}},at,at,null);
            }
            Check(measured.Flow.Count(v=>v.Dy==3&&box.Contains(v.X,v.Y)&&box.Contains(v.X-v.Dx,v.Y-v.Dy))>=3&&
                !direction.HasValue&&bird.Mind.Vision.Encounters[41]==1&&bird.Mind.Vision.Directions.Sum()==0,
                "Sabit nesnenin yanında akan beş piksel genişliğindeki doku nesnenin hareket belleğine yazılmıyor");
        }
        static void RelativeRetinalMotion(){
            const int w=196,h=154;
            var box=new Drawing.Rectangle(52,36,90,78);
            var original=new byte[w*h];new Random(328).NextBytes(original);
            int cases=0;
            foreach(var pan in new[]{new Drawing.Point(3,0),new Drawing.Point(-3,0),new Drawing.Point(0,3),new Drawing.Point(0,-3)})
            foreach(int relative in new[]{-3,0,3}){
                int dx=pan.Y==0?0:relative,dy=pan.X==0?0:relative;
                var now=new byte[original.Length];
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    bool item=box.Contains(x,y);
                    int fromX=(x+w-pan.X-(item?dx:0))%w,fromY=(y+h-pan.Y-(item?dy:0))%h;
                    now[y*w+x]=original[fromY*w+fromX];
                }
                var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch){HasPair=true};
                Retina.Flow(field,original,now,.08);
                var direction=field.LocalDirection(box);
                if(relative==0?direction.HasValue:!direction.HasValue||
                    Math.Cos(direction.Value)*dx+Math.Sin(direction.Value)*dy>-.999*Math.Abs(relative))
                    throw new Exception("Arka planın kayması nesnenin göreli yönüne karıştı · "+pan+" / "+relative);
                if(relative!=0){
                    var neighbours=new List<Drawing.Rectangle>{
                        new Drawing.Rectangle(0,0,box.Left,h),new Drawing.Rectangle(box.Right,0,w-box.Right,h),
                        new Drawing.Rectangle(0,0,w,box.Top),new Drawing.Rectangle(0,box.Bottom,w,h-box.Bottom)};
                    if(field.LocalDirection(box,neighbours).HasValue)throw new Exception("Diğer nesnelerin hareketi kamera kaymasına dönüştü");
                    var fixedPatch=new Drawing.Rectangle(12,12,30,30);
                    for(int y=fixedPatch.Top;y<fixedPatch.Bottom;y++)
                        Array.Copy(original,y*w+fixedPatch.Left,now,y*w+fixedPatch.Left,fixedPatch.Width);
                    var mixed=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch){HasPair=true};
                    Retina.Flow(mixed,original,now,.08);
                    if(mixed.StationaryTexture.Count==0||mixed.LocalDirection(box).HasValue)
                        throw new Exception("Sabit dokulu zemin varken bütün görüntüye ortak hareket atandı");
                }
                cases++;
            }
            Check(cases==12,"Dört kamera kaymasında nesnenin arka plana göre iki hareket yönü ve durgunluk ayrılıyor");
        }
        static void RelativePatchMotion(){
            const int w=294,h=238;
            var box=new Drawing.Rectangle(74,48,146,142);
            var proposal=new BirdDetector.Proposal{Class=41,Confidence=.93f,Bounds=box};
            var original=new byte[w*h];new Random(527).NextBytes(original);
            Func<byte[],double,EyeRoom> render=(pixels,age)=>{
                var at=CameraEpoch.AddSeconds(age);
                var sensor=new RetinalField(w,h,RetinalAim.Centre,at){Acquired=age};
                for(int i=0;i<pixels.Length;i++){
                    for(int c=0;c<3;c++)sensor.Colour[i*4+c]=pixels[i];
                    sensor.Colour[i*4+3]=255;
                }
                return EyeRoom.From(new SpatialRetina(EyeSample(0),at).Observe(sensor,null,null,null));
            };
            var before=render(original,100);
            int paths=0,missed=0,falseVotes=0;
            double worst=0;
            foreach(bool vertical in new[]{false,true})foreach(int sign in new[]{-1,1})
            foreach(string mode in new[]{"held","part held","faster","slower","across","opposing","together","partial"}){
                var now=new byte[original.Length];
                // Translate the backdrop by six pixels. The two halves of
                // the object need not move at the same speed on the sensor.
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int along=6,across=0;
                    if(box.Contains(x,y)){
                        bool first=vertical?x<147:y<119;
                        if(mode=="held")along=0;
                        if(mode=="part held")along=first?0:3;
                        if(mode=="faster")along=first?9:11;
                        if(mode=="slower")along=first?2:3;
                        if(mode=="across")across=first?2:4;
                        if(mode=="opposing")across=first?3:-3;
                        if(mode=="partial")along=first?6:9;
                    }
                    int dx=sign*(vertical?across:along),dy=sign*(vertical?along:across);
                    now[y*w+x]=original[(y+h-dy)%h*w+(x+w-dx)%w];
                }
                var room=render(now,100.08);room.MotionAfter(before);
                RoomItem[] items;
                using(var image=room.Field.ForObjects())items=RoomItem.MeasureProposals(new[]{proposal},image,room);
                var direction=items.Single().MotionDirection;
                bool coherent=mode!="opposing"&&mode!="together"&&mode!="partial";
                int relative=mode=="faster"||mode=="across"?sign:-sign;
                bool alongY=vertical!=(mode=="across");
                int channel=alongY?(relative>0?6:2):(relative>0?4:0);
                var bird=Fresh();
                for(int i=0;i<5;i++){At(bird,100+i);CameraView(bird,items);}
                var vision=bird.Mind.Vision;
                if(vision.Encounters[41]!=1||!Near(vision.Directions.Sum(),direction.HasValue?1:0)||!vision.Valid(bird.Time))
                    throw new Exception("Aynı nesneye ait hareket birden çok kez öğrenildi");
                if(coherent&&!direction.HasValue)missed++;
                if(!coherent&&direction.HasValue)falseVotes++;
                // The projected texture can yield an occasional mismatched
                // patch. Each neighbouring memory channel spans 45 degrees.
                if(coherent&&direction.HasValue)worst=Math.Max(worst,45*(1-vision.Directions[41*8+channel]));
                paths++;
            }
            if(missed+falseVotes>0||worst>1)throw new Exception("Göreli yön kaybı / fazla oy / en büyük açı hatası · "+missed+" / "+falseVotes+" / "+worst);
            Check(paths==32,"32 görüntü çiftinde göreli hareket ve ortak kayma ayrılıyor, yön belleğinin en büyük açı hatası "+worst.ToString("F3")+" derece");
        }
        static void RelativePatchSupport(){
            var box=new Drawing.Rectangle(60,40,120,120);
            int paths=0;
            foreach(bool vertical in new[]{false,true})foreach(int sign in new[]{-1,1})
            foreach(string mode in new[]{"clear","one side","too few","shared","edge","background","disputed","unpaired"}){
                var field=new RetinalField(240,200,RetinalAim.Centre,CameraEpoch){HasPair=mode!="unpaired"};
                var competing=new List<Drawing.Rectangle>();
                for(int i=0;i<6;i++){
                    int x=i<3||mode=="one side"?24:210,y=60+i*14;
                    field.Flow.Add(new FlowSample(x,y,vertical?0:sign*4,vertical?sign*4:0,.12));
                }
                foreach(int y in new[]{70,100,130})
                    if(mode!="too few"||y!=100)field.StationaryTexture.Add(new Drawing.Point(mode=="edge"?61:120,y));
                if(mode=="background")field.StationaryTexture.Add(new Drawing.Point(24,166));
                if(mode=="shared")competing.Add(new Drawing.Rectangle(126,97,5,6));
                if(mode=="disputed")competing.Add(new Drawing.Rectangle(188,40,50,120));
                var angle=field.LocalDirection(box,competing);
                if(angle.HasValue!=(mode=="clear")||angle.HasValue&&
                    (vertical?Math.Sin(angle.Value):Math.Cos(angle.Value))*sign<.999)
                    throw new Exception("Yetersiz doku desteği yön üretti veya geçerli ölçüm kayboldu · "+mode);
                paths++;
            }
            Check(paths==32,"32 alanda sabit görünen bir doku için iki yanda ortak kayma ve en az üç bağımsız iç yama gerekiyor");
        }
        static void ProjectionCoverageChecks(){
            var random=new Random(62711);const int w=217,h=153;
            var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
            foreach(int yaw in new[]{-32,0,32})foreach(int tilt in new[]{-15,12}){
                int complete=0,partial=0,missing=0;
                foreach(bool occluded in new[]{false,true}){
                    var frame=new SpatialRetina(EyeSample(yaw,tilt),CameraEpoch).Observe(field,occluded?EyeBlock(CameraEpoch,.085,3):null,null,null);
                    var room=EyeRoom.From(frame);
                    for(int i=0;i<240;i++){
                        int width=random.Next(2,94),height=random.Next(2,79);
                        var box=new Drawing.Rectangle(random.Next(w-width+1),random.Next(h-height+1),width,height);
                        var item=new RoomItem{Class=41,Bounds=box};
                        var current=EyeRoom.VisiblePart(frame,item);
                        bool full=room.FullyVisible(box);
                        bool expected=room.Supports(box);
                        if((current!=null)!=expected||expected&&(current==item)!=full||
                            EyeRoom.FaceWithin(frame,box)!=room.Supports(box,true))
                            throw new Exception("Görünürlük kısayolu doğrudan izdüşümle farklı sonuç verdi · "+yaw+" / "+tilt+" / "+box);
                        if(!expected)missing++;else if(full)complete++;else partial++;
                    }
                }
                Check(complete>0&&missing>0&&partial>0,"480 bölgede son bakışın yüz ve nesne görünürlüğü piksel sayımıyla eşleşiyor · "+yaw+" / "+tilt);
            }
        }
        static void RetinaChecks(string dir){
            FineRetinalMotion();
            ProjectionCoverageChecks();
            HighRateRetinalMotion();
            OccludedRetinalMotion();
            ObjectMotionBoundaries();
            EyeViewChecks();
            EyeRecognitionChecks(Path.Combine(dir,"goz-tanima"));
            const int w=210,h=150;
            var now=DateTime.UtcNow;var retina=new Retina();
            var colour=RetinalPattern(w,h,0,true);
            int centre=(75*w+105)*4;
            colour[centre]=4;colour[centre+1]=60;colour[centre+2]=220;
            var first=retina.Read(colour,w,h,null,now,1);
            Check(!first.HasPair&&first.Flow.Count==0&&first.Colour[centre]==4&&first.Colour[centre+1]==60&&first.Colour[centre+2]==220,
                "İlk renkli kare doğru kanal sırasını korur, tek kareden hareket çıkmaz");
            using(var observed=first.ForObjects()){
                var c=observed.GetPixel(105,75);
                Check(c.R==220&&c.G==60&&c.B==4,"Nesne belleğine giden görüntü ile izlenen renkli alan aynı örnekleri taşır");
            }
            var side=new RetinalAim(.8,.6,"odak",now);
            var shifted=retina.Read(colour,w,h,side,now.AddMilliseconds(240),1.24);
            int left=(30*w+21)*4;
            Check(shifted.Aim==side&&Math.Abs(side.X-.1)<1e-5&&shifted.Colour[left]==colour[left]&&
                shifted.Colour[centre+2]!=220&&first.Colour[centre+2]==220&&shifted.HasPair&&shifted.Flow.Count==0,
                "Değişen ayrıntı merkezi çevreyi yumuşatır, sabit odada yön sinyali üretmez");
            Check(retina.Read(colour,w,h,side,now.AddMilliseconds(400),1.24)==null,"Aynı edinim saati ikinci bir retina karesi sayılmaz");
            var late=retina.Read(colour,w,h,side,now.AddSeconds(2),3);
            Check(!late.HasPair&&late.Aim==RetinalAim.Centre,"Uzun kesinti eski odağı ve hareket çiftini geçersiz kılar");
            retina.Reset();var a=RetinalPattern(w,h,0);var b=RetinalPattern(w,h,6);
            retina.Read(a,w,h,null,now,4);
            var moved=retina.Read(b,w,h,null,now.AddMilliseconds(240),4.24);
            double? direction=moved.LocalDirection(new Drawing.Rectangle(42,30,114,86));
            Check(moved.Flow.Count>12&&moved.Flow.Count(v=>v.Dx==6&&v.Dy==0)>moved.Flow.Count*.85&&
                direction.HasValue&&Math.Abs(direction.Value)>3,"Yerel altı piksel kayma algılanır, yön ayna eksenine çevrilir");
            var exposure=retina.Read(RetinalPattern(w,h,6,false,20),w,h,null,now.AddMilliseconds(500),4.5);
            Check(exposure.HasPair&&exposure.Flow.Count==0,"Işık artışı tek başına hareket sayılmaz");
            retina.Reset();retina.Read(RetinalPattern(w,h,0,true),w,h,null,now,0);
            var pan=retina.Read(RetinalPattern(w,h,6,true),w,h,null,now.AddMilliseconds(220),.22);
            Check(pan.Flow.Count>25&&!pan.LocalDirection(new Drawing.Rectangle(55,40,80,70)).HasValue,
                "Kamera bütünüyle kaydığında arka plan hareketi nesneye öğretilmez");
            var stripes=new float[112*112*3];const int n=112*112;
            for(int i=0;i<n;i++){
                bool red=(i%112/6)%2==0;stripes[i]=red?196:0;stripes[i+n]=red?0:100;
            }
            Check(VisualEngram.Encode(stripes)==null&&VisualEngram.Usable(VisualEngram.Encode(stripes,true)),
                "Yakın parlaklıktaki kırmızı ve yeşil kenarlarda yön belleği renk karşıtlığından yararlanır");
            var bird=Fresh();bird.Time=100;var scene=bird.Attention.Language;
            var item=new[]{new RoomItem{Class=41,MotionDirection=direction}};
            for(int i=0;i<20;i++){
                bird.Time=100+i;var at=now.AddSeconds(i);scene.See(bird,item,at,at,null);
            }
            var learning=bird.Mind.Vision;
            Check(learning.Encounters[41]==1&&Near(learning.Directions.Sum(),1)&&learning.Directions[41*8+4]>.95&&learning.Valid(120),
                "Yirmi ardışık kare tek bir yön deneyimi verir");
            var store=new Store(dir);store.Save(bird);var copy=Store.Read(store.FileName);
            Check(copy.Mind.Vision.Directions.SequenceEqual(learning.Directions)&&!File.ReadAllText(store.FileName).Contains("RetinalField"),
                "Yalnız toplu yön ağırlıkları kayda girer, görüntü ve hareket alanı geçicidir");
            var frames=new Dictionary<ParrotSight,PeerCrop>();
            var screens=new[]{new Drawing.Rectangle(-320,-40,320,240)};
            var hits=ScreenSense.ScanFrames(screens,new Drawing.Rectangle[0],System.Threading.CancellationToken.None,null,null,
                (g,r)=>{g.Clear(Drawing.Color.Blue);g.FillRectangle(Drawing.Brushes.Red,32,44,48,58);},
                (im,r,cancel)=>new[]{new ParrotSight{Bounds=new Drawing.Rectangle(32,44,48,58)}},frames);
            var preview=frames[hits[0]];byte[] pixel=new byte[4];
            Array.Copy(preview.Bytes,(12*preview.Width+12)*4,pixel,0,4);
            Check(hits[0].Bounds.Left==-288&&preview.Bounds==hits[0].Bounds&&pixel[2]==255&&preview.Width==48&&preview.Height==58&&
                preview.At==hits[0].CapturedUtc,"Negatif ekran konumunda yalnız saptanan kuş alanı tarama anından gelir");
            using(var bmp=new Drawing.Bitmap(200,100))
                Check(PeerCrop.Read(bmp,new Drawing.Rectangle(0,0,200,100),now)==null&&
                    PeerCrop.Read(bmp,new Drawing.Rectangle(-1,4,30,30),now)==null,"Masaüstünün tamamı veya geçersiz alan canlı kuş görüntüsüne giremez");
            var kind=bird.Action;int seed=bird.Seed;var activity=bird.Mind.Intention;var signals=new CareSignals();
            var cortex=bird.Mind.Vision.Spatial;
            var window=new VisionWindow(()=>CareReading.Read(bird,DateTime.UtcNow,signals,true,true,DateTime.UtcNow,1,true,false,now,1),
                ()=>null,cortex){ShowInTaskbar=false,ShowActivated=false,Opacity=0};
            try{
                window.Show();var fresh=new Retina().Read(colour,w,h,null,DateTime.UtcNow,19);
                var frame=new SpatialRetina(EyeSample(0),fresh.At).Observe(fresh,null,null,null);
                cortex.Receive(frame,DateTime.UtcNow);window.UpdateView(DateTime.UtcNow);
                Check(window.HasImage&&window.DisplayBounds().Width>0,"Canlı görünüm yalnız açık pencereye bağlanır ve masaüstü taramasından maskelenebilir");
                window.UpdateView(fresh.At.AddSeconds(2));
                Check(!window.HasImage,"Kamera durduğunda son görüntü canlı gibi bekletilmez");
                window.WindowState=WindowState.Minimized;
                Check(!window.HasImage&&cortex.Last==frame,"Görüş ekranı küçültülünce panel görüntüyü bırakır ve ağ girdisi korunur");
                window.WindowState=WindowState.Normal;window.UpdateView(DateTime.UtcNow);
                Check(!window.HasImage,"Geri açılan izleme penceresi önceki görüntüyü kabul etmez");
            }finally{window.Close();}
            Check(cortex.Last!=null&&bird.Seed==seed&&bird.Action==kind&&bird.Mind.Intention==activity,
                "Canlı görüşü açmak ve kapatmak rastgelelik dizisini, niyeti veya hareketi değiştirmez");
        }
    }
}
