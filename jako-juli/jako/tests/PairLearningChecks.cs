using System;
using System.Linq;
using System.Xml.Linq;
using D=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        // Synthetic camera measurements and anonymous recognizer IDs only.
        // No film labels, audio, frames or saved bird are used by these trials.
        static RoomItem[] PairStimuli(int round,int cell,int fixedFeature=0){
            int h=fixedFeature==2?0:round%3,s=fixedFeature==3?0:(round+round/3)%3;
            int a=fixedFeature==1?20:20+round%5,b=40+(round+1)%5;
            return new[]{Cutout(a,h,s),Cutout(b,(h+1-(cell&1))%3,(s+1-(cell>>1))%3)};
        }
        static void PairSeries(Bird b,int rounds,bool reverse=false,bool dense=false,int fixedFeature=0){
            var order=new Random(1103);
            for(int r=0;r<rounds;r++)foreach(int cell in Enumerable.Range(0,4).OrderBy(x=>order.Next())){
                if(fixedFeature==4&&cell!=0&&cell!=3)continue;
                var pair=PairStimuli(r,cell,fixedFeature);
                string phrase=(((cell&1)==1)^reverse?"a":"b")+((cell&2)==2?"c":"d")+"z";
                if(dense)Array.Reverse(pair);
                FieldTrial(b,pair,dense?phrase+phrase:phrase,dense);
            }
        }
        static double PairCue(Bird bird,string keys,int axis){
            var view=bird.Attention.Language;
            var item=view.Begin(bird,"test");
            view.Recognized(bird,item,keys.Select(Symbol).ToList());
            view.Discard(item);
            return item.PairExpectation==null?0:item.PairExpectation.Read(axis);
        }
        static void PairLearningChecks(string dir){
            FirstPairEvidenceChecks(System.IO.Path.Combine(dir,"ilk-karsilasma"));
            PairSensorChecks();
            var b=Fresh();var memory=b.Mind.Language;
            var missing=Cutout(20,1,0);missing.Contour=null;
            FieldTrial(b,new[]{Cutout(20,0,1)},"a");
            FieldTrial(b,new[]{missing,Cutout(21,1,0)},"b");
            FieldTrial(b,new[]{Cutout(20,4,1),Cutout(21,1,0)},"b");
            FieldTrial(b,new[]{Cutout(20,0,1),Cutout(21,0,1),Cutout(22,2,2)},"a");
            FieldTrial(b,PairStimuli(0,3),"");
            Check(memory.Pairs==null&&memory.Entries.All(entry=>entry.PairLink==null),
                "Tek nesne, okunamayan renk veya dış hat, üçüncü nesne ve sessizlik ikili kanıt oluşturmuyor");
            PairSeries(b,1);
            Check(memory.Pairs.Clock==4&&PairCue(b,"a",0)==0&&PairCue(b,"d",1)==0,
                "İlk dört sahne seslere peşinen karşılaştırma anlamı vermiyor");
            PairSeries(b,23);
            var dense=Fresh();PairSeries(dense,1,false,true);PairSeries(dense,23,false,true);
            double h=PairCue(b,"a",0),nh=PairCue(b,"b",0),s=PairCue(b,"c",1),ns=PairCue(b,"d",1);
            Console.WriteLine("    İkili beklenti · renk {0:F3}/{1:F3}, dış hat {2:F3}/{3:F3}, bağımsız sahne {4}",h,nh,s,ns,memory.Pairs.Clock);
            Check(h>.5&&s>.5&&nh<-.5&&ns<-.5&&PairCue(b,"a",1)==0&&PairCue(b,"c",0)==0,
                "Ses tek başına iki ayrı görsel ilişkiyi iki yönde öngörebiliyor ve eksenleri karıştırmıyor");
            Check(PairCue(b,"z",0)==0&&PairCue(b,"z",1)==0&&PairCue(b,"x",0)==0&&
                Math.Abs(PairCue(b,"ab",0))<.1&&Near(PairCue(b,"aad",0),h)&&Near(PairCue(b,"aad",1),ns),
                "Ortak ses, bilinmeyen ses ve çelişki tek yön seçtirmiyor, iki farklı beklenti birlikte okunabiliyor");
            Check(dense.Mind.Language.Pairs.Clock==96&&memory.Pairs.Seen.SequenceEqual(dense.Mind.Language.Pairs.Seen)&&
                "abcdz".All(k=>Enumerable.Range(0,2).All(i=>Near(PairCue(b,k.ToString(),i),PairCue(dense,k.ToString(),i)))),
                "Yer değiştirme, on iki ek kamera karesi ve iki kez duyulan sözcükler ikili öğrenmeyi artırmıyor");
            var seed=b.Seed;var act=b.Action;var intent=b.Mind.Intention;var w=Learned(b,'a');var count=w.Voice.Heard;
            var tests=(double[])w.PairLink.Tests.Clone();
            for(int i=0;i<50;i++)PairCue(b,"aac",0);
            Check(seed==b.Seed&&act==b.Action&&intent==b.Mind.Intention&&w.Voice.Heard==count&&
                memory.Pairs.Clock==96&&tests.SequenceEqual(w.PairLink.Tests)&&Near(PairCue(b,"a",0),h),
                "Beklentiyi okumak deneyim, rastgele sayı, niyet, hareket veya yeni doğrulama üretmiyor");
            for(int fixedFeature=1;fixedFeature<=4;fixedFeature++){
                var control=Fresh();PairSeries(control,18,false,false,fixedFeature);
                Check("abcd".All(k=>PairCue(control,k.ToString(),0)==0&&PairCue(control,k.ToString(),1)==0),
                    "Genelleme için yeterli karşı örnek yok · "+new[]{"","ortak nesne","ortak renk","ortak dış hat","iki ilişki hep birlikte değişiyor"}[fixedFeature]);
            }
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            Check(copy.Mind.Language.Pairs.Clock==96&&Near(PairCue(copy,"a",0),h)&&Near(PairCue(copy,"d",1),ns),
                "Karşılaştırma ve sonraki karşılaşmalarda sınama kayıt sonrasında korunuyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Pairs").Remove();xml.Descendants("PairLink").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName);
            Check(old.Mind.Language.Pairs==null&&old.Mind.Language.Entries.Count==memory.Entries.Count&&
                Learned(old,'a').Voice.Heard==count&&PairCue(old,"a",0)==0,"Önceki kayıttan ilişki uydurulmadan sözcükler korunuyor");
            var link=Learned(copy,'a').PairLink;link.Cells[1].Variety=double.NaN;
            Check(!copy.Mind.Language.Valid(copy.ObservationTime),"Bozuk çeşitlilik sayacı reddediliyor");
            copy.Mind.Language.Pairs.Seen[0]=double.PositiveInfinity;
            Check(!copy.Mind.Language.Pairs.Valid(),"Sonsuz ikili gözlem kütlesi reddediliyor");
            PairTransferChecks(b);
            PairSeries(b,56,true);
            Check(PairCue(b,"a",0)<-.4&&PairCue(b,"b",0)>.4&&PairCue(b,"c",1)>.45&&PairCue(b,"d",1)<-.45,
                "Yeni karşı deneyimler eski renk ilişkisini tersine çeviriyor ve biçim ilişkisini koruyor");
        }
        static void PairSensorChecks(){
            TwoClearPairViews();
            ApparentExtentChecks();
            VisibleProposalChecks();
            DeliveredPairCoverage();
            ClusterOrderChecks();
            OverlappingMotionChecks();
            StackedPairChecks();
            SeparatedAppearanceChecks();
            AdjoiningAppearanceChecks();
            EdgeAppearanceChecks();
            MaskedOutlineChecks();
            DeliveredOutlineChecks();
            ChangedObjectMask();
            SplitHueChecks();
            PatternedHueChecks();
            RotatedColourChecks();
            HueContinuityChecks();
            JointHueEvidence();
            DisconnectedOutlines();
            BackgroundOrderChecks();
            SupportedOutlineBackground();
            UnresolvedOutlineBackground();
            FrameBorderContours();
            RotatedOutlineChecks();
            var first=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(24,30,80,80)};
            var adjacent=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(25,29,79,82)};
            var second=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(148,30,80,80)};
            var third=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(260,30,80,80)};
            Check(!BirdDetector.RoomGroup(new[]{first,adjacent}).Multiple&&
                BirdDetector.RoomGroup(new[]{first,adjacent,second,third}).Partner.IsEmpty,
                "Üst üste iki öneri ikinci bir nesne yaratmıyor, üç ayrı örnekten keyfî bir çift seçilmiyor");
            var touching=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(93,30,80,80)};
            var mixed=BirdDetector.RoomGroup(new[]{first,adjacent,touching});
            var reversed=BirdDetector.RoomGroup(new[]{touching,adjacent,first});
            using(var blank=new D.Bitmap(200,150)){
                var uncertain=RoomItem.MeasureGroup(blank,mixed);
                Check(mixed.Multiple&&mixed.Partner.IsEmpty&&reversed.Multiple&&reversed.Partner.IsEmpty&&
                    uncertain.Attributes==null&&uncertain.Contour==null&&uncertain.Twins==null&&
                    !first.Multiple&&!touching.Multiple,
                    "Kısmen örtüşen iki ayrı adayın rengi ve şekli tek nesnenin belleğine yazılmıyor");
            }
            var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Language;
            using(var img=new D.Bitmap(352,146)){
                using(var g=D.Graphics.FromImage(img)){
                    g.Clear(D.Color.WhiteSmoke);g.FillRectangle(D.Brushes.DarkOrange,first.Bounds);
                    g.FillRectangle(D.Brushes.RoyalBlue,second.Bounds);
                }
                var a=RoomItem.MeasureGroup(img,BirdDetector.RoomGroup(new[]{first,adjacent,second}));
                var b=RoomItem.MeasureGroup(img,BirdDetector.RoomGroup(new[]{second,first,adjacent}));
                At(bird,50);CameraView(bird,new[]{a});
                var early=scene.Begin(bird,"ilk");scene.Discard(early);
                At(bird,51.25);CameraView(bird,new[]{b});
                var one=scene.Begin(bird,"bir");var two=scene.Begin(bird,"iki");
                Check(early.Comparison==null&&one.Comparison!=null&&one.Comparison.Observation.Cell==2&&
                    one.Field==null&&one.Example==null&&a.Attributes==null&&a.Contour==null,
                    "Aynı sınıfın iki örneği iki karede doğrulanıyor, güven sırası ters dönse de özellikleri tek nesneye yazılmıyor");
                At(bird,52.5);CameraView(bird,new[]{a});
                At(bird,53.75);CameraView(bird,new RoomItem[0]);
                scene.Recognized(bird,two,new[]{Symbol('b')}.ToList());
                scene.Recognized(bird,one,new[]{Symbol('a')}.ToList());
                At(bird,60);scene.Tick(bird);
                Check(memory.Pairs.Clock==1&&Learned(bird,'a').PairLink.Cells[2].Heard==1&&Learned(bird,'b').PairLink==null&&
                    memory.VisualCodes.Colours.Sum(x=>x.Visits)==2&&memory.VisualCodes.Contours.Sum(x=>x.Visits)==2,
                    "Geç ve ters çözülen sözler aynı ikiliyi bir kez, konuşma anındaki haliyle kaydediyor");
                var conflict=Fresh();At(conflict,50);CameraView(conflict,new[]{a});
                using(var draw=D.Graphics.FromImage(img)){
                    draw.FillRectangle(D.Brushes.RoyalBlue,first.Bounds);
                    draw.FillRectangle(D.Brushes.DarkOrange,second.Bounds);
                }
                var changed=RoomItem.MeasureGroup(img,BirdDetector.RoomGroup(new[]{first,second}));
                At(conflict,51.25);CameraView(conflict,new[]{changed});
                Check(conflict.Attention.Language.Begin(conflict,"belirsiz").Comparison==null,
                    "Konumu ve renkleri tutmayan iki örnek ortak karşılaştırma belleğine geçmiyor");
            }
            var other=Fresh();var view=other.Attention.Language;
            var background=Cutout(55,2,1);
            for(int j=0;j<=9;j++){At(other,42+1.25*j);CameraView(other,new[]{background});}
            var pair=PairStimuli(1,1);
            PresentField(other,new[]{background,pair[0],pair[1]},54.5);
            var frame=view.Begin(other,"sabit");
            Check(frame.Comparison!=null&&frame.Comparison.Observation.Cell==1,
                "Önceden sabit duran arka plan yeni giren iki nesneyi karşılaştırmayı engellemiyor");
            view.Discard(frame);
            var moving=Cutout(55,2,1);moving.X=.25;
            At(other,57);CameraView(other,new[]{moving,pair[0],pair[1]});
            Check(view.Begin(other,"değişken").Comparison==null,
                "Yeri değişen üçüncü nesne arka plan sayılmıyor");
            var crossing=Fresh();pair[0].Bounds=first.Bounds;pair[1].Bounds=adjacent.Bounds;
            FieldTrial(crossing,pair,"c");
            Check(crossing.Mind.Language.Pairs==null,"Aynı bölgeyi örten iki sınıf tek nesneyi kendiyle karşılaştırmıyor");
            var stale=Fresh();var speech=stale.Attention.Language;
            PresentField(stale,PairStimuli(2,0),36);speech.NewCameraSeries(stale.ObservationTime);
            Check(speech.Begin(stale,"sonra").Comparison==null,"Kamera serisi kesilince eski ikili yeni söze bağlanmıyor");
        }
        static void RotatedOutlineChecks(){
            int measured=0,unresolved=0;
            foreach(var size in new[]{new D.Size(24,25),new D.Size(37,39),new D.Size(48,72),new D.Size(81,80)})
            for(int form=0;form<40;form++)using(var source=new D.Bitmap(size.Width+16,size.Height+16)){
                using(var draw=D.Graphics.FromImage(source))draw.Clear(D.Color.WhiteSmoke);
                for(int y=0;y<size.Height;y++)for(int x=0;x<size.Width;x++){
                    double u=2*(x+.5)/size.Width-1,v=2*(y+.5)/size.Height-1,theta=Math.Atan2(v,u);
                    double radius=.66+.29*Math.Cos((form%7+2)*theta+.31*form)+.035*Math.Sin(3*theta+.21);
                    if(u*u+v*v<=radius*radius)source.SetPixel(8+x,8+y,D.Color.Gray);
                }
                var original=Silhouette.Measure(source,new D.Rectangle(8,8,size.Width,size.Height));
                for(int mode=0;mode<8;mode++)using(var image=(D.Bitmap)source.Clone()){
                    image.RotateFlip((D.RotateFlipType)mode);
                    var contour=Silhouette.Measure(image,new D.Rectangle(8,8,image.Width-16,image.Height-16));
                    if(original==null||contour==null){
                        if(original!=contour)throw new Exception("Dış hat yalnız bir dönüş yönünde geçerli sayıldı");
                        unresolved++;continue;
                    }
                    for(int i=0;i<original.Length;i++)
                        if(Math.Abs(contour[i]-original[i])>1e-10)throw new Exception("Çeyrek dönüş aynı nesnenin dış hat kodunu değiştirdi");
                    measured++;
                }
            }
            Check(measured+unresolved==1280&&measured>1100&&unresolved>0,
                "1280 çeyrek dönüş ve yansımada "+measured+" dış hat aynı kodu korudu, "+unresolved+" belirsiz görünüm belirsiz kaldı");
        }
        static void FrameBorderContours(){
            int cases=0;
            using(var image=new D.Bitmap(144,144))using(var g=D.Graphics.FromImage(image)){
                foreach(int extent in new[]{55,64,65})foreach(bool round in new[]{false,true}){
                    Func<int,int,RoomItem> view=(x,y)=>{
                        var box=new D.Rectangle(x,y,extent,extent);
                        g.Clear(D.Color.WhiteSmoke);
                        if(round)g.FillEllipse(D.Brushes.ForestGreen,box);else g.FillRectangle(D.Brushes.ForestGreen,box);
                        return RoomItem.MeasureBox(image,box,41,true);
                    };
                    var centre=view(36,36);
                    if(centre.Contour==null)throw new Exception("Merkezdeki şeklin dış hattı ölçülemedi");
                    int margin=Silhouette.Margin(centre.Bounds);
                    var points=Enumerable.Range(0,32).Select(i=>Silhouette.RingPoint(centre.Bounds,margin,i)).ToArray();
                    foreach(var p in points)if(!points.Contains(new D.Point(centre.Bounds.Left+centre.Bounds.Right-1-p.X,p.Y))||
                        !points.Contains(new D.Point(p.X,centre.Bounds.Top+centre.Bounds.Bottom-1-p.Y)))
                        throw new Exception("Çevre örnekleri aynalanınca farklı piksellere düştü");
                    foreach(int edge in new[]{0,1,2,3})foreach(int inset in new[]{0,1,margin-1,margin}){
                        int far=image.Width-extent-inset;
                        var item=view(edge==0?inset:edge==1?far:36,edge==2?inset:edge==3?far:36);
                        int support=Enumerable.Range(0,32).Count(i=>(item.ContourSupport&(1u<<i))!=0);
                        int expected=inset==0?0:inset<margin?24:32;
                        if(support!=expected||(item.Contour!=null)!=(expected>0)||
                            expected>0&&!item.Contour.SequenceEqual(centre.Contour))throw new Exception("Görüntü kenarındaki tam nesnenin dış hattı: "+edge+" / "+inset);
                        cases++;
                    }
                    var near=view(1,36).Bounds;
                    var visible=Enumerable.Range(0,32).Select(i=>Silhouette.RingPoint(near,margin,i)).Where(p=>p.X>=0).Take(3).ToArray();
                    for(int i=0;i<visible.Length;i++){
                        image.SetPixel(visible[i].X,visible[i].Y,D.Color.Navy);
                        uint support;var contour=Silhouette.Measure(image,near,null,out support);
                        if((contour!=null)!=(24-i-1>=Silhouette.BackgroundMinimum)||
                            contour!=null&&!contour.SequenceEqual(centre.Contour))throw new Exception("Kadraj dışındaki zemin gözlenmiş sayıldı");
                        cases++;
                    }
                    var corner=view(1,1);
                    if(corner.Contour!=null||corner.ContourSupport!=0||corner.Clipped||corner.Attributes==null)
                        throw new Exception("İki dış kenarı kayıp çevre şekil kanıtı verdi");
                    cases++;
                }
            }
            Check(cases==120,"120 kenar ve köşe görünümünde yalnız yeterli zeminle tam dış hat ölçüldü, sağ ve sol örnekleri simetrik");
        }
        static void BackgroundOrderChecks(){
            var box=new D.Rectangle(25,25,72,72);
            int margin=Silhouette.Margin(box),cases=0;
            foreach(bool round in new[]{false,true}){
                using(var image=new D.Bitmap(122,122))
                using(var brush=new D.SolidBrush(D.Color.FromArgb(97,30,30))){
                    using(var g=D.Graphics.FromImage(image)){
                        g.Clear(D.Color.FromArgb(35,30,30));
                        if(round)g.FillEllipse(brush,box);else g.FillRectangle(brush,box);
                    }
                    var reference=Silhouette.Measure(image,box);
                    if(reference==null)throw new Exception("Dış hat karşılaştırması için zemin eksik");
                    for(int phase=0;phase<32;phase++){
                        uint wanted=0;
                        for(int i=0;i<32;i++){
                            int band=(i+phase)%32;
                            if(band<22)wanted|=1u<<i;
                            var p=Silhouette.RingPoint(box,margin,i);
                            image.SetPixel(p.X,p.Y,band>=22?D.Color.Blue:D.Color.FromArgb(band<11?20:50,30,30));
                        }
                        uint support;
                        var code=Silhouette.Measure(image,box,null,out support);
                        if(code==null||!code.SequenceEqual(reference)||support!=wanted)
                            throw new Exception("Aynı zemin örneklerinde dış hat tarama sırasına bağlı · "+phase+" / "+round);
                        for(int i=0;i<32;i++){
                            var p=Silhouette.RingPoint(box,margin,i);
                            image.SetPixel(p.X,p.Y,D.Color.FromArgb(30*(((i+phase)%32)/8),30,30));
                        }
                        if(Silhouette.Measure(image,box,null,out support)!=null||support!=0)
                            throw new Exception("Eşit destekli iki ayrı zemine tek dış hat yazıldı");
                        cases++;
                    }
                }
            }
            Check(cases==64,"64 dış çevre sıralamasında aynı şekil ve görünür destek korunuyor, çelişkili zemin dış hat üretmiyor");
        }
        static void UnresolvedOutlineBackground(){
            const int w=240,h=180;
            var box=new D.Rectangle(83,48,70,72);int margin=Silhouette.Margin(box),cases=0;
            var objectBox=new BirdDetector.Proposal{Class=41,Bounds=box};
            var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
            var room=EyeRoom.From(new SpatialRetina(EyeSample(0),CameraEpoch).Observe(field,null,null,null));
            using(var image=new D.Bitmap(w,h))using(var draw=D.Graphics.FromImage(image)){
                foreach(int missing in new[]{1,8,10,11,24})foreach(int phase in new[]{0,5,16})
                foreach(bool distinct in new[]{false,true}){
                    draw.Clear(D.Color.DarkGray);draw.FillEllipse(D.Brushes.ForestGreen,box);
                    var reference=RoomItem.MeasureBox(image,box,41,true);
                    var occupied=new D.Rectangle[missing];uint expected=uint.MaxValue;
                    for(int n=0;n<missing;n++){
                        int index=(5*n+phase)%32;var p=Silhouette.RingPoint(box,margin,index);
                        occupied[n]=new D.Rectangle(p.X-1,p.Y-1,3,3);expected&=~(1u<<index);
                        if(distinct)image.SetPixel(p.X,p.Y,D.Color.Blue);
                    }
                    var disputed=new BirdDetector.Proposal{Class=55,Multiple=true,Bounds=occupied[0],UnresolvedBounds=occupied};
                    var seen=RoomItem.MeasureProposals(new[]{disputed,objectBox},image,room).Single();
                    bool enough=32-missing>=Silhouette.BackgroundMinimum;
                    if(reference.Contour==null||!Appearance.Measured(seen.Attributes,0)||seen.AppearanceDeferred||
                        (seen.Contour!=null)!=enough||seen.ContourSupport!=(enough?expected:0)||
                        enough&&!Silhouette.Agree(reference.Contour,seen.Contour))
                        throw new Exception("Belirsiz çevre yamaları zemine katıldı · "+missing+" / "+phase+" / "+distinct);
                    var early=RoomItem.MeasureBox(image,box,41,true);
                    var late=early.WithUnresolvedField(occupied);
                    if(!Appearance.Measured(late.Attributes,0)||((early.ContourSupport&~expected)!=0&&late.Contour!=null)||
                        ((early.ContourSupport&~expected)==0&&late.Contour!=early.Contour))
                        throw new Exception("Sonradan belirsizleşen zemin dış hat belleğine aktarıldı");
                    cases++;
                }
            }
            Check(cases==30,"30 çevre düzeninde yalnızca bağımsız zemin noktaları dış hattı destekliyor, nesnenin kendi renk ölçümü korunuyor");
        }
        static void SupportedOutlineBackground(){
            int cases=0;
            using(var image=new D.Bitmap(144,144)){
                var box=new D.Rectangle(32,32,80,80);int margin=Silhouette.Margin(box);
                foreach(bool enough in new[]{true,false})foreach(int phase in Enumerable.Range(0,32)){
                    int baseCount=enough?22:19;
                    using(var draw=D.Graphics.FromImage(image)){
                        draw.Clear(D.Color.FromArgb(21,30,30));
                        using(var ink=new D.SolidBrush(D.Color.FromArgb(enough?80:150,30,30)))draw.FillEllipse(ink,box);
                    }
                    uint wanted=0;
                    for(int i=0;i<32;i++){
                        var p=Silhouette.RingPoint(box,margin,i);int slot=(i+phase)%32;
                        if(slot<=baseCount)wanted|=1u<<i;
                        int red=slot<baseCount?20:slot==baseCount?50:slot<=baseCount+2?65:
                            slot<=baseCount+(enough?4:3)?80:-1;
                        image.SetPixel(p.X,p.Y,red<0?D.Color.Blue:D.Color.FromArgb(red,30,30));
                    }
                    var measured=RoomItem.MeasureBox(image,box,41,true);
                    if(!enough){
                        if(measured.Contour!=null||measured.ContourSupport!=0)
                            throw new Exception("Dış hat çok az sayıda geçerli zemin pikseliyle doğrulandı");
                    }else{
                        for(int i=0;i<32;i++)if((wanted&(1u<<i))==0){
                            var p=Silhouette.RingPoint(box,margin,i);image.SetPixel(p.X,p.Y,D.Color.Blue);
                        }
                        var clean=RoomItem.MeasureBox(image,box,41,true);
                        if(clean.Contour==null||measured.Contour==null||measured.ContourSupport!=wanted||
                            !measured.Contour.SequenceEqual(clean.Contour))
                            throw new Exception("Dışarıda bırakılan çevre pikselleri nesnenin görünür biçimini değiştirdi");
                        var bird=Fresh();At(bird,100);CameraView(bird,new[]{measured});
                        At(bird,101);CameraView(bird,new[]{clean});
                        if(bird.Mind.Language.VisualCodes.Contours.Sum(c=>c.Visits)!=1)
                            throw new Exception("Geçerli zeminle ölçülen dış hat görsel belleğe ulaşmadı");
                    }
                    cases++;
                }
            }
            Check(cases==64,"64 dış çevre düzeninde yalnızca kalıcı desteği sağlayan pikseller şekil belleğine katkıda bulunuyor");
        }
        static void SeparatedAppearanceChecks(){
            using(var image=new D.Bitmap(256,128)){
                var leftBox=new D.Rectangle(12,48,36,36);var rightBox=new D.Rectangle(185,48,36,36);
                var middleBox=new D.Rectangle(196,48,36,36);var otherBox=new D.Rectangle(90,16,36,36);
                using(var draw=D.Graphics.FromImage(image)){
                    draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,leftBox);
                    draw.FillRectangle(D.Brushes.ForestGreen,D.Rectangle.Union(rightBox,middleBox));
                    draw.FillRectangle(D.Brushes.DarkOrange,otherBox);
                }
                var left=RoomItem.MeasureBox(image,leftBox,41,true);var right=RoomItem.MeasureBox(image,rightBox,41,true);
                var middle=RoomItem.MeasureBox(image,middleBox,41,true);var other=RoomItem.MeasureBox(image,otherBox,22,true);
                right.MotionDirection=0;middle.MotionDirection=Math.PI/2;
                var bird=Fresh();var scene=bird.Attention.Language;var codes=bird.Mind.Language.VisualCodes;
                At(bird,50);CameraView(bird,new[]{left,other});
                At(bird,51.25);CameraView(bird,new[]{right,other});
                var jump=scene.Begin(bird,"ayrı");bool visible=scene.VisibleKinds(bird.ObservationTime).Contains(41);
                Check(visible&&jump.Comparison==null&&codes.Colours.Sum(c=>c.Visits)==1,
                    "Aynı sınıf ayrı bir noktada görünür kalıyor, iki uzak leke tek nesnenin ikinci ölçümü sayılmıyor");
                Check(bird.Mind.Vision.Directions.Sum()==0,"Uzakta görünen aynı sınıfın hareketi eski nesnenin yönü olarak öğrenilmiyor");
                scene.Discard(jump);
                At(bird,52.5);CameraView(bird,new[]{middle,other});
                var corroborated=scene.Begin(bird,"örtüşen");
                Check(corroborated.Comparison!=null&&corroborated.Comparison.Observation.Cell==2&&
                    codes.Colours.Sum(c=>c.Visits)==2,"Yeni yerdeki örtüşen ikinci ölçüm karşılaştırmayı açıyor");
                Check(bird.Mind.Vision.Directions[41*8+2]==1&&bird.Mind.Vision.Directions.Sum()==1,
                    "Yeni noktada doğrulanan yerel hareketin yönü tek karşılaşma olarak belleğe geçiyor");
                scene.Discard(corroborated);
                At(bird,53.75);CameraView(bird,new[]{left,other});
                Check(scene.Begin(bird,"uzak").Comparison==null&&codes.Colours.Sum(c=>c.Visits)==2,
                    "Önceden doğrulanmış çiftin kanıtı uzaktaki yeni görünüme taşınmıyor");
                foreach(double missing in new[]{double.NaN,double.NegativeInfinity,Math.PI+.01}){
                    var uncertain=Fresh();var reading=RoomItem.MeasureBox(image,rightBox,41,true);
                    reading.MotionDirection=missing;
                    At(uncertain,50);CameraView(uncertain,new[]{right});At(uncertain,51);CameraView(uncertain,new[]{reading});
                    At(uncertain,52);CameraView(uncertain,new[]{middle});At(uncertain,53);CameraView(uncertain,new[]{right});
                    Check(uncertain.Mind.Vision.Directions[41*8+2]==1&&uncertain.Mind.Vision.Directions.Sum()==1,
                        "Ölçülemeyen yön karşılaşmayı tüketmiyor, ilk geçerli yön bir kez işleniyor");
                }
            }
        }
        static void AdjoiningAppearanceChecks(){
            int cases=0;
            foreach(int scale in new[]{1,2})using(var oldImage=new D.Bitmap(179,135))
            using(var newImage=new D.Bitmap(oldImage.Width*scale,oldImage.Height*scale)){
                using(var draw=D.Graphics.FromImage(oldImage))draw.Clear(D.Color.ForestGreen);
                using(var draw=D.Graphics.FromImage(newImage))draw.Clear(D.Color.ForestGreen);
                var box=new D.Rectangle(63,47,37,29);
                var old=RoomItem.MeasureBox(oldImage,box,41,true);
                foreach(int dx in new[]{-1,0,1})foreach(int dy in new[]{-1,0,1}){
                    if(dx==0&&dy==0)continue;
                    foreach(int edge in new[]{-1,0,1}){
                        var next=new D.Rectangle(scale*box.X+dx*(scale*box.Width+edge),
                            scale*box.Y+dy*(scale*box.Height+edge),scale*box.Width,scale*box.Height);
                        var later=RoomItem.MeasureBox(newImage,next,41,true);
                        bool apart=edge>=0;
                        if(later.SpatiallySeparate(old)!=apart||old.SpatiallySeparate(later)!=apart)
                            throw new Exception("Görsel yamaların ortak piksel alanı yanlış ölçüldü · "+dx+" / "+dy+" / "+edge);
                        var bird=Fresh();var colours=bird.Mind.Language.VisualCodes.Colours;
                        At(bird,100);CameraView(bird,new[]{old});At(bird,101);CameraView(bird,new[]{later});
                        if(colours.Sum(c=>c.Visits)!=(apart?0:1))throw new Exception("Yalnız sınıra dokunan yamalar renk belleğini doğruladı");
                        At(bird,102);CameraView(bird,new[]{later});
                        if(colours.Sum(c=>c.Visits)!=1)throw new Exception("Yeni yerdeki ikinci renk görüşü kayboldu veya tekrar sayıldı");
                        cases++;
                    }
                }
            }
            Check(cases==48,"48 görüş dizisinde kenar ve köşe komşuluğu, bir piksellik ortak alan ve aralık iki çözünürlükte ayrılıyor");
        }
        static void EdgeAppearanceChecks(){
            var bird=Fresh();var codes=bird.Mind.Language.VisualCodes;
            using(var image=new D.Bitmap(256,128))using(var larger=new D.Bitmap(512,256)){
                using(var draw=D.Graphics.FromImage(image))draw.Clear(D.Color.ForestGreen);
                using(var draw=D.Graphics.FromImage(larger))draw.Clear(D.Color.ForestGreen);
                var left=RoomItem.MeasureBox(image,new D.Rectangle(-8,40,44,40),41,true);
                var right=RoomItem.MeasureBox(image,new D.Rectangle(220,40,44,40),41,true);
                var sameRight=RoomItem.MeasureBox(larger,new D.Rectangle(440,80,88,80),41,true);
                At(bird,50);CameraView(bird,new[]{left});At(bird,51.25);CameraView(bird,new[]{right});
                Check(left.Clipped&&right.Clipped&&left.Bounds.Width==36&&left.SpatiallySeparate(right)&&
                    codes.Colours.Sum(c=>c.Visits)==0,"Kameranın karşı kenarlarındaki kırpılmış renkler birbirini doğrulamıyor");
                At(bird,52.5);CameraView(bird,new[]{sameRight});
                Check(!right.SpatiallySeparate(sameRight)&&codes.Colours.Sum(c=>c.Visits)==1&&
                    codes.Contours.Sum(c=>c.Visits)==0,"Aynı kenarda çözünürlük değişse de görülen renk doğrulanabiliyor, eksik dış hat öğrenilmiyor");
            }
        }
        static void MaskedOutlineChecks(){
            var now=DateTime.UtcNow;
            const int w=160,h=144;
            var camera=new RetinalField(w,h,RetinalAim.Centre,now);
            var box=new D.Rectangle(42,36,64,64);int margin=4;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=(y*w+x)*4;bool green=box.Contains(x,y);
                camera.Colour[i]=camera.Colour[i+2]=(byte)(green?12:96);
                camera.Colour[i+1]=(byte)(green?200:96);camera.Colour[i+3]=255;
            }
            foreach(string mode in new[]{"clear","edge","8 outside","10 outside","11 outside"}){
                var eyes=EyeSample(0);var frame=new SpatialRetina(eyes,now).Observe(camera,null,null,null);
                Action<int,int> hide=(x,y)=>{
                    double dx=(.5*w-x-.5)*1.82/w,dy=(.5*h-y-.5)*1.82/w;
                    int u=(int)(SpatialFrame.W*.5+SpatialRetina.Focal*dx*eyes.Right.X);
                    int v=(int)(SpatialFrame.H*.5-SpatialRetina.Focal*dy*eyes.Up.Y);
                    int k=v*SpatialFrame.W+u;
                    frame.Pixels[frame.Source[k]]--;frame.Source[k]=3;frame.Pixels[3]++;
                };
                if(mode=="edge")hide(box.Left,box.Top+32);
                int outside=mode=="8 outside"?8:mode=="10 outside"?10:mode=="11 outside"?11:0;
                for(int i=0;i<outside;i++){
                    var p=Silhouette.RingPoint(box,margin,(i%8)*4+i/8);
                    hide(p.X,p.Y);
                }
                var room=EyeRoom.From(frame);
                using(var image=room.Field.ForObjects()){
                    var item=RoomItem.MeasureProposals(new[]{new BirdDetector.Proposal{Class=41,Bounds=box}},image,room).Single();
                    var bird=Fresh();var codes=bird.Mind.Language.VisualCodes;
                    for(int i=0;i<3;i++){At(bird,100+i);CameraView(bird,new[]{item});}
                    bool whole=mode!="edge",outline=whole&&outside<=10;
                    Check(item.Clipped==!whole&&item.AgreedArea(item).HasValue==whole&&Appearance.Measured(item.Attributes,0)&&
                        Appearance.Measured(item.Attributes,Appearance.Hues)==whole&&(item.Contour!=null)==outline&&
                        codes.Colours.Count==1&&codes.Contours.Count==(outline?1:0),
                        "Görünür renk korunuyor, dış hat ve en-boy ayrı ayrı gerçek piksellerden doğrulanıyor · "+mode);
                }
            }
        }
        static void DeliveredOutlineChecks(){
            const int w=160,h=144;
            var box=new D.Rectangle(42,36,64,64);int margin=Silhouette.Margin(box);
            using(var image=new D.Bitmap(w,h)){
                using(var draw=D.Graphics.FromImage(image)){
                    draw.Clear(D.Color.DarkGray);draw.FillRectangle(D.Brushes.ForestGreen,box);
                }
                for(int i=0;i<10;i++){
                    var p=Silhouette.RingPoint(box,margin,i);image.SetPixel(p.X,p.Y,D.Color.Blue);
                }
                var eyes=EyeSample(0);var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
                var acquired=new SpatialRetina(eyes,CameraEpoch).Observe(field,null,null,null);
                var item=RoomItem.MeasureBox(image,box,41,true,EyeRoom.From(acquired));
                item.MotionDirection=.3;
                foreach(int missing in new[]{-1,0,9,10,31}){
                    var frame=new SpatialRetina(eyes,CameraEpoch).Observe(field,null,null,null);
                    if(missing>=0){
                        var p=Silhouette.RingPoint(box,margin,missing);
                        double dx=(.5*w-p.X-.5)*1.82/w,dy=(.5*h-p.Y-.5)*1.82/w;
                        int u=(int)(SpatialFrame.W*.5+SpatialRetina.Focal*dx*eyes.Right.X);
                        int v=(int)(SpatialFrame.H*.5-SpatialRetina.Focal*dy*eyes.Up.Y);
                        frame.Source[v*SpatialFrame.W+u]=3;frame.Pixels[7]--;frame.Pixels[3]++;
                    }
                    var visible=EyeRoom.VisiblePart(frame,item);
                    Check(item.Contour!=null&&item.ContourSupport==0xfffffc00u&&visible!=null&&
                        (visible.Contour!=null)==(missing<10)&&visible.AgreedArea(item).HasValue&&
                        visible.Attributes==item.Attributes&&visible.MotionDirection==item.MotionDirection&&
                        EyeRoom.VisiblePart(frame,visible)==visible,
                        "Geciken dış hat ölçümü yalnız ilk ölçümde zemine uyan ve hâlâ görünen noktalarla doğrulanır · "+missing);
                }
            }
        }
        static void ChangedObjectMask(){
            const int w=160,h=144;
            var a=new D.Rectangle(30,42,40,52);var b=new D.Rectangle(90,42,40,52);
            using(var image=new D.Bitmap(w,h)){
                using(var draw=D.Graphics.FromImage(image)){
                    draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,a);draw.FillRectangle(D.Brushes.DarkOrange,b);
                }
                var left=RoomItem.MeasureBox(image,a,41,true);var right=RoomItem.MeasureBox(image,b,41,true);
                left.MotionDirection=.3;
                var pair=new RoomItem{Class=41,Bounds=a,Twins=new[]{left,right}};
                foreach(string mask in new[]{"clear","rim","rim left","rim right","rim top","rim bottom","core"})foreach(bool reverse in new[]{false,true}){
                    pair.Twins=reverse?new[]{right,left}:new[]{left,right};
                    var eyes=EyeSample(0);var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
                    var frame=new SpatialRetina(eyes,CameraEpoch).Observe(field,null,null,null);
                    if(mask!="clear"){
                        int x=mask=="core"?a.Left+13:a.Left,y=a.Top+11;
                        if(mask=="rim left"||mask=="rim right"){
                            x=a.Left+a.Width*(mask=="rim left"?1:7)/8;y=a.Top+a.Height/2;
                        }
                        if(mask=="rim top"||mask=="rim bottom"){
                            x=a.Left+a.Width/2;y=a.Top+a.Height*(mask=="rim top"?1:7)/8;
                        }
                        double dx=(.5*w-x-.5)*1.82/w,dy=(.5*h-y-.5)*1.82/w;
                        int u=(int)(SpatialFrame.W*.5+SpatialRetina.Focal*dx*eyes.Right.X);
                        int v=(int)(SpatialFrame.H*.5-SpatialRetina.Focal*dy*eyes.Up.Y);
                        frame.Source[v*SpatialFrame.W+u]=3;frame.Pixels[7]--;frame.Pixels[3]++;
                    }
                    var single=EyeRoom.VisiblePart(frame,left);var seen=EyeRoom.VisiblePart(frame,pair);
                    bool ok=mask=="clear"?single==left&&seen==pair:mask=="core"?single==null&&seen==right:
                        single!=null&&single.Clipped&&single.MotionDirection==null&&single.Contour==null&&!single.AgreedArea(left).HasValue&&
                        Appearance.Measured(single.Attributes,0)&&!Appearance.Measured(single.Attributes,Appearance.Hues)&&
                        seen.Twins[reverse?0:1]==right&&seen.Twins[reverse?1:0].Clipped&&EyeRoom.VisiblePart(frame,seen)==seen;
                    if(mask.StartsWith("rim")&&single!=null){
                        var bird=Fresh();var codes=bird.Mind.Language.VisualCodes;
                        At(bird,100);CameraView(bird,new[]{single});At(bird,101);CameraView(bird,new[]{single});
                        ok&=codes.Colours.Sum(c=>c.Visits)==1&&codes.Contours.Count==0&&bird.Mind.Vision.Directions.Sum()==0;
                    }
                    Check(ok&&EyeRoom.Within(frame,a)&&left.Contour!=null&&left.MotionDirection==.3&&left.AgreedArea(left).HasValue&&
                        Appearance.Measured(left.Attributes,Appearance.Hues),
                        "Bakış değişirken her nesnenin görünür rengi, kenarı ve ölçüm geçmişi ayrı tutuluyor · "+mask+" / "+reverse);
                }
            }
        }
        static void HueContinuityChecks(){
            int paths=0;
            Func<int,int,RoomItem> view=(colour,strength)=>{
                using(var image=new D.Bitmap(80,80)){
                    int r=45+(colour==0?strength:0),g=45+(colour==1?strength:0),b=45+(colour==2?strength:0);
                    using(var draw=D.Graphics.FromImage(image))draw.Clear(D.Color.FromArgb(r,g,b));
                    return RoomItem.MeasureBox(image,new D.Rectangle(16,16,48,48),41,true);
                }
            };
            foreach(int hue in new[]{0,1,2})foreach(bool brightFirst in new[]{true,false})
            foreach(bool change in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;var colours=b.Mind.Language.VisualCodes.Colours;
                var a=view(hue,brightFirst?120:43);int nextHue=change?(hue+1)%3:hue;
                var other=view(nextHue,brightFirst?43:120);var final=view(nextHue,brightFirst?120:43);
                At(b,100);CameraView(b,new[]{a});At(b,100.8);CameraView(b,new[]{other});
                var first=scene.Begin(b,"oda");
                if((first.Example!=null)==change||colours.Count!=(change?0:1))throw new Exception("Renk ve ışık karıştı");
                scene.Discard(first);
                At(b,101.6);CameraView(b,new[]{final});At(b,102.4);CameraView(b,new[]{final});
                var next=scene.Begin(b,"oda");
                if(next.Example==null||next.Field==null||colours.Count!=1||colours[0].Visits!=1||
                    colours[0].Centre[2*nextHue]<.99||b.Mind.Language.Entries.Count!=0)
                    throw new Exception("Aynı nesne görünürken renk örneği kayboldu veya çoğaltıldı");
                paths++;
            }
            var mixture=new double[Appearance.Width];var replacement=new double[Appearance.Width];
            for(int i=0;i<6;i++)if(i%2==0)mixture[i]=.18;else replacement[i]=.18;
            Check(paths==12&&!Appearance.Consistent(mixture,replacement),
                "12 dizide aynı rengin ışıkla zayıflaması sözcüğe açık tek görsel örneği koruyor, değişen renk bağımsız doğrulama bekliyor");
        }
        static void DisconnectedOutlines(){
            var box=new D.Rectangle(12,12,72,72);
            int cases=0;
            using(var image=new D.Bitmap(96,96))using(var g=D.Graphics.FromImage(image)){
                foreach(bool square in new[]{false,true}){
                    g.Clear(D.Color.WhiteSmoke);
                    if(square)g.FillRectangle(D.Brushes.Crimson,26,26,44,44);
                    else g.FillEllipse(D.Brushes.Crimson,22,22,52,52);
                    var single=RoomItem.MeasureBox(image,box,41,true);
                    if(single.Contour==null)throw new Exception("Testte tek dış hat bekleniyordu");
                    foreach(var offset in new[]{new D.Point(32,0),new D.Point(-32,0),new D.Point(0,32),new D.Point(0,-32),
                        new D.Point(29,29),new D.Point(-29,29),new D.Point(29,-29),new D.Point(-29,-29)}){
                        var speck=new D.Rectangle(45+offset.X,45+offset.Y,6,6);
                        g.FillRectangle(D.Brushes.Crimson,speck);
                        var next=RoomItem.MeasureBox(image,box,41,true);
                        if(next.Contour==null||!next.Contour.SequenceEqual(single.Contour))
                            throw new Exception("Ayrı parça merkezdeki nesnenin dış hattını değiştirdi · "+offset);
                        var b=Fresh();At(b,100);CameraView(b,new[]{single});At(b,101);CameraView(b,new[]{next});
                        if(b.Mind.Language.VisualCodes.Contours.Single().Visits!=1)throw new Exception("Tek görünümden birden çok şekil öğrenildi");
                        g.FillRectangle(D.Brushes.WhiteSmoke,speck);cases++;
                    }
                }
                g.Clear(D.Color.WhiteSmoke);g.FillRectangle(D.Brushes.Crimson,13,16,30,62);
                g.FillRectangle(D.Brushes.Crimson,49,16,32,62);
                var ambiguous=RoomItem.MeasureBox(image,box,41,true);
                Check(cases==16&&ambiguous.Contour==null&&Appearance.Measured(ambiguous.Attributes,0),
                    "16 görünümde ayrı leke ana nesnenin dış hattına eklenmedi, iki yeterli parçada şekil belirsiz kaldı");
            }
        }
        static void JointHueEvidence(){
            int cases=0;
            using(var image=new D.Bitmap(96,96)){
                var box=new D.Rectangle(24,24,48,48);
                using(var draw=D.Graphics.FromImage(image)){draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.Crimson,box);}
                for(int hue=0;hue<Appearance.Hues;hue++)for(int variant=0;variant<5;variant++){
                    var b=Fresh();var views=new[]{RoomItem.MeasureBox(image,box,41,true),RoomItem.MeasureBox(image,box,41,true)};
                    for(int i=0;i<2;i++){
                        var v=views[i].Attributes;
                        Array.Clear(v,0,Appearance.Hues);
                        v[hue]=.78;
                        bool mixed=variant==0||variant==1&&i==0||variant==2&&i==1;
                        int extra=mixed?2+i:variant==4?5:0;
                        v[(hue+extra)%Appearance.Hues]+=.22;
                        At(b,100+i);CameraView(b,new[]{views[i]});
                    }
                    var map=b.Mind.Language.VisualCodes;
                    var seen=b.Attention.Language.Begin(b,"oda");
                    if(seen.Example==null||map.Contours.Count!=1||map.Colours.Count!=(variant>=3?1:0)||
                        VisualMap.HasBand(seen.Example.Code,2)!=(variant>=3)||seen.Example.Activity[hue]<.77)
                        throw new Exception("İki ölçümün ortak renginden sahte tek ton çıkarıldı · "+hue+" / "+variant);
                    cases++;
                }
            }
            Check(cases==30,"30 dizide tek ton için iki ölçüm birlikte gerekiyor, iki görünümün ortak rengi ve dış hat ayrı kalıyor");
        }
        static void RotatedColourChecks(){
            int cases=0;
            foreach(var extent in new[]{new D.Size(16,17),new D.Size(39,39),new D.Size(48,65),new D.Size(80,56)}){
                var box=new D.Rectangle(new D.Point(8,8),extent);
                for(int phase=0;phase<3;phase++)using(var source=new D.Bitmap(extent.Width+16,extent.Height+16)){
                    for(int y=0;y<extent.Height;y++)for(int x=0;x<extent.Width;x++){
                        bool band=(x+2*y+phase)%11<3;
                        var pigment=band?D.Color.SteelBlue:x<extent.Width/3?D.Color.Goldenrod:D.Color.Firebrick;
                        source.SetPixel(box.X+x,box.Y+y,pigment);
                    }
                    var original=RoomItem.MeasureBox(source,box,41,true).Attributes;
                    if(original.Take(Appearance.Hues).Count(v=>v>.05)<3)throw new Exception("Test örneğinin renkleri ayırt edilemedi");
                    for(int flip=0;flip<2;flip++)for(int turn=0;turn<4;turn++)using(var image=(D.Bitmap)source.Clone()){
                        image.RotateFlip((D.RotateFlipType)(turn+4*flip));
                        var bounds=new D.Rectangle(8,8,image.Width-16,image.Height-16);
                        var measured=RoomItem.MeasureBox(image,bounds,41,true).Attributes;
                        for(int hue=0;hue<Appearance.Hues;hue++)
                            if(Math.Abs(original[hue]-measured[hue])>1e-10)
                                throw new Exception("Dönen veya aynalanan aynı yüzeyin renk kanıtı değişti · "+extent+" / "+turn+" / "+flip);
                        cases++;
                    }
                }
            }
            Check(cases==96,"96 döndürülmüş ve aynalanmış görünümde aynı yamanın renk kanalları korunuyor");
        }
        static void PatternedHueChecks(){
            int views=0;
            var map=new VisualMap();
            foreach(int band in new[]{1,2,4,8})foreach(int pattern in new[]{0,1,2,3}){
                using(var image=new D.Bitmap(216,184)){
                    for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++){
                        int ink=pattern==0?x/band:pattern==1?y/band:pattern==2?(x/band)^(y/band):(x+y)/band;
                        image.SetPixel(x,y,(ink&1)==0?D.Color.Red:D.Color.Blue);
                    }
                    foreach(var size in new[]{new D.Size(32,32),new D.Size(64,48),new D.Size(96,64),new D.Size(128,96),new D.Size(192,160)}){
                        if(Math.Min(size.Width,size.Height)<8*band)continue;
                        for(int phase=0;phase<2*band;phase++){
                            var box=new D.Rectangle(2+phase,2+phase,size.Width,size.Height);
                            var activity=Appearance.Measure(image,box);
                            if(Math.Abs(activity[0]+activity[4]-1)>1e-8||Math.Min(activity[0],activity[4])<.20)
                                throw new Exception("Düzenli desen tek renk olarak ölçüldü · "+pattern+" / "+band+" / "+size);
                            var view=new RoomItem{Attributes=activity};
                            var code=map.Encode(41,activity,view,view,true);
                            if(VisualMap.HasBand(code,2)||map.Colours.Count!=0)throw new Exception("İki renkli doku tek renk izi oluşturdu");
                            views++;
                        }
                    }
                }
            }
            using(var solid=new D.Bitmap(64,64)){
                using(var g=D.Graphics.FromImage(solid))g.Clear(D.Color.Red);
                var colour=Appearance.Measure(solid,new D.Rectangle(8,8,48,48));
                var view=new RoomItem{Attributes=colour};
                Check(views>400&&VisualMap.HasBand(map.Encode(41,colour,view,view,true),2)&&map.Colours.Count==1,
                    "Çizgili ve damalı "+views+" görünümde iki renk de ölçüldü, düz yüzey ayrı bir renk izi oluşturdu");
            }
        }
        static void SplitHueChecks(){
            var tones=new[]{D.Color.FromArgb(126,106,86),D.Color.FromArgb(106,126,86),D.Color.FromArgb(86,126,106),
                D.Color.FromArgb(86,106,126),D.Color.FromArgb(106,86,126),D.Color.FromArgb(126,86,106)};
            foreach(var tone in tones){
                var bird=Fresh();var codes=bird.Mind.Language.VisualCodes;
                using(var image=new D.Bitmap(120,100)){
                    using(var draw=D.Graphics.FromImage(image))draw.Clear(tone);
                    var item=RoomItem.MeasureBox(image,new D.Rectangle(0,20,50,45),41,true);
                    for(int i=0;i<5;i++){At(bird,100+i);CameraView(bird,new[]{item});}
                    if(!item.Clipped||item.Attributes.Max()>=.45||!Appearance.Measured(item.Attributes,0)||
                        codes.Colours.Count!=1||codes.Colours[0].Visits!=1||codes.Contours.Count!=0)
                        throw new Exception("Komşu renk kanalları birlikte ölçülmedi · "+tone);
                }
            }
            Check(true,"Altı renk geçişinde iki komşu kanal bir görünür rengi doğruluyor, kırpılmış dış hat öğrenilmiyor");
            var strong=new double[Appearance.Width];strong[0]=1;strong[Appearance.Hues]=1;
            var weak=(double[])strong.Clone();weak[0]=.46;
            var shapeOnly=Appearance.Joint(strong,weak);
            var weakAspect=(double[])strong.Clone();weakAspect[Appearance.Hues]=.4;
            var colourOnly=Appearance.Joint(strong,weakAspect);
            var other=(double[])weak.Clone();other[Appearance.Hues]=0;
            var learned=AttributeStudy(0,false);var old=Learned(learned,'x').Attributes;
            var baseline=learned.Mind.Language.VisualBackground;
            Check(shapeOnly!=null&&shapeOnly[0]==0&&shapeOnly[Appearance.Hues]==1&&colourOnly!=null&&colourOnly[0]==1&&
                colourOnly[Appearance.Hues]==0&&Appearance.Joint(strong,other)==null&&old.Fit(weak,baseline)==0&&old.Fit(strong,baseline)>.25,
                "Ölçülemeyen renk ve oran birbirinden bağımsız kalıyor, zayıf renk eski sözcüğe eşleşme sağlamıyor");
        }
        static void SmallPairContinuity(){
            int cases=0;
            using(var image=new D.Bitmap(1024,1024))using(var draw=D.Graphics.FromImage(image)){
                foreach(bool vertical in new[]{false,true})foreach(int direction in new[]{-1,1})
                foreach(int shift in new[]{23,24,25})foreach(bool both in new[]{false,true}){
                    var bird=Fresh();var scene=bird.Attention.Language;
                    for(int i=0;i<3;i++){
                        var a=new D.Rectangle(380,405,24,24);var b=new D.Rectangle(525,485,24,24);
                        int step=i==0?0:direction*shift;
                        a.Offset(vertical?0:step,vertical?step:0);
                        if(both)b.Offset(vertical?0:-step,vertical?-step:0);
                        draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.Crimson,a);
                        draw.FillRectangle(D.Brushes.ForestGreen,b);
                        var pair=RoomItem.MeasureGroup(image,new BirdDetector.Proposal{Class=41,Multiple=true,Bounds=a,Partner=b});
                        At(bird,100+i);CameraView(bird,new[]{pair});
                        var probe=scene.Begin(bird,"çift");
                        bool confirmed=i==2||i==1&&shift<24;
                        var map=bird.Mind.Language.VisualCodes;
                        if((probe.Comparison!=null)!=confirmed||map.Colours.Sum(c=>c.Visits)!=(confirmed?2:0)||
                            map.Contours.Sum(c=>c.Visits)!=(confirmed?2:0))throw new Exception("Küçük nesne çiftinde iz sürekliliği: "+shift+" / "+i);
                        scene.Discard(probe);
                    }
                    cases++;
                }
            }
            Check(cases==24,"24 küçük nesne çiftinde yalnız kenarı değen eski görüntü eşlemeyi doğrulamıyor, yeni yerdeki ikinci ölçüm çifti bir kez doğruluyor");
        }
        static void StackedPairChecks(){
            SmallPairContinuity();
            var bird=Fresh();var scene=bird.Attention.Language;
            using(var image=new D.Bitmap(240,300)){
                for(int i=0;i<5;i++){
                    var top=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(80+i%2*2,40,65,65)};
                    var low=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(82-i%2*2,155,65,65)};
                    using(var draw=D.Graphics.FromImage(image)){
                        draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.RoyalBlue,top.Bounds);
                        draw.FillRectangle(D.Brushes.DarkOrange,low.Bounds);
                    }
                    var seen=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(new[]{top,low}));
                    At(bird,50+i*1.25);CameraView(bird,new[]{seen});
                    var probe=scene.Begin(bird,"çift");
                    if(i==0?probe.Comparison!=null:probe.Comparison==null||probe.Comparison.Observation.Cell!=2)
                        throw new Exception("Dikey çiftin konum eşlemesi · "+i);
                    scene.Discard(probe);
                }
            }
            Check(bird.Mind.Language.VisualCodes.Colours.Sum(c=>c.Visits)==2&&
                bird.Mind.Language.VisualCodes.Contours.Sum(c=>c.Visits)==2,
                "Üst üste duran iki nesnenin yatay sırası dört kez değişse de görsel örnekler yalnız bir kez öğreniliyor");
            var unclear=Fresh();var distinct=Fresh();
            using(var image=new D.Bitmap(512,512)){
                for(int i=0;i<2;i++){
                    var a=new BirdDetector.Proposal{Class=41,Bounds=i==0?new D.Rectangle(226,236,24,24):new D.Rectangle(240,222,24,24)};
                    var b=new BirdDetector.Proposal{Class=41,Bounds=i==0?new D.Rectangle(254,236,24,24):new D.Rectangle(240,250,24,24)};
                    using(var draw=D.Graphics.FromImage(image)){
                        draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,a.Bounds);draw.FillRectangle(D.Brushes.ForestGreen,b.Bounds);
                    }
                    var measured=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(new[]{a,b}));
                    if(measured.Twins.Any(t=>t.Contour==null))throw new Exception("Belirsizlik örneğinin dış hattı eksik");
                    At(unclear,50+i*1.25);CameraView(unclear,new[]{measured});
                    if(i==0)PresentField(distinct,new[]{measured},50);
                }
            }
            Check(unclear.Attention.Language.Begin(unclear,"iki aday").Comparison==null&&
                unclear.Mind.Language.VisualCodes.Colours.Sum(c=>c.Visits)==0&&
                distinct.Attention.Language.Begin(distinct,"yerinde").Comparison!=null,
                "İki fiziksel eşleme de görüntüye uyduğunda hangi nesnenin izlendiği varsayılmıyor");
        }
        static void ClusterOrderChecks(){
            NestedObjectMeasurements();
            int cases=0;
            using(var image=new D.Bitmap(380,380)){
                using(var draw=D.Graphics.FromImage(image))draw.Clear(D.Color.ForestGreen);
                foreach(bool vertical in new[]{false,true})foreach(string mode in new[]{"one","two","chain","chain and far","overlap","three"}){
                    int[] starts=mode=="one"?new[]{40,42,45,46}:mode=="two"?new[]{40,46,158,160}:
                        mode=="chain"?new[]{40,58,76,58}:mode=="chain and far"?new[]{40,58,76,174}:
                        mode=="overlap"?new[]{40,52,115,106}:new[]{40,110,185,188};
                    var entries=starts.Select(x=>new BirdDetector.Proposal{Class=41,
                        Bounds=new D.Rectangle(vertical?64:x,vertical?x:64,64,64)}).ToArray();
                    for(int i=0;i<4;i++)for(int j=0;j<4;j++)for(int k=0;k<4;k++){
                        if(i==j||j==k||i==k)continue;
                        var ranked=new[]{entries[i],entries[j],entries[k],entries[6-i-j-k]};
                        var box=BirdDetector.RoomGroup(ranked);var item=RoomItem.MeasureGroup(image,box);
                        if(box.Bounds!=ranked[0].Bounds||box.Multiple!=(mode!="one")||
                            box.Partner.IsEmpty==(mode=="two")||(item.Attributes!=null)!=(mode=="one")||
                            (item.Twins!=null)!=(mode=="two"))
                            throw new Exception("Aynı kutuların güven sırası nesne sayısını değiştirdi · "+mode+" / "+i+j+k);
                        cases++;
                    }
                }
            }
            Check(cases==288,"288 aday sıralamasında tek yama, ayrı çift, zincirleme benzerlik ve üçüncü nesne farklı değerlendiriliyor");
        }
        static void NestedObjectMeasurements(){
            int paths=0;
            using(var image=new D.Bitmap(380,280))using(var draw=D.Graphics.FromImage(image)){
                var large=new D.Rectangle(42,36,100,100);
                var other=new D.Rectangle(202,60,54,54);
                foreach(int extent in new[]{24,59,60,61,72})foreach(bool vertical in new[]{false,true})
                foreach(bool overhang in new[]{false,true})foreach(bool companion in new[]{false,true}){
                    int start=overhang?-2:(100-extent)/2;
                    var small=vertical?new D.Rectangle(large.Left,large.Top+start,100,extent):
                        new D.Rectangle(large.Left+start,large.Top,extent,100);
                    var overlap=D.Rectangle.Intersect(large,small);
                    bool onePatch=Math.Min(overlap.Width,overlap.Height)>60;
                    var boxes=companion?new[]{large,small,other}:new[]{large,small};
                    foreach(var first in boxes)foreach(var second in boxes.Where(box=>box!=first)){
                        var ranked=new[]{first,second}.Concat(boxes.Where(box=>box!=first&&box!=second))
                            .Select(box=>new BirdDetector.Proposal{Class=41,Bounds=box}).ToArray();
                        var group=BirdDetector.RoomGroup(ranked);
                        if(group.Multiple!=(!onePatch||companion)||!group.Partner.IsEmpty!=(onePatch&&companion))
                            throw new Exception("İç içe gelen iki ölçümden tek nesne çıkarıldı · "+extent+" / "+vertical+" / "+overhang);
                        draw.Clear(D.Color.WhiteSmoke);
                        draw.FillRectangle(D.Brushes.ForestGreen,ranked.First(p=>p.Bounds!=other).Bounds);
                        if(companion)draw.FillRectangle(D.Brushes.Crimson,other);
                        var bird=Fresh();var scene=bird.Attention.Language;
                        for(int i=0;i<2;i++){
                            At(bird,100+i);CameraView(bird,new[]{RoomItem.MeasureGroup(image,group)});
                        }
                        var heard=scene.Begin(bird,"yüzey");
                        if((heard.Comparison!=null)!=(onePatch&&companion)||
                            bird.Mind.Language.VisualCodes.Colours.Sum(c=>c.Visits)!=(onePatch?boxes.Length-1:0))
                            throw new Exception("Belirsiz nesne sayısı görsel sözcük belleğine geçti · "+extent+" / "+vertical+" / "+companion);
                        scene.Discard(heard);paths++;
                    }
                }
            }
            Check(paths==160,"160 sıralamada birbirini yeterince örtmeyen iç içe ölçümler tek nesne veya karşılaştırma çifti sayılmıyor");
        }
        static void DeliveredPairCoverage(){
            const int w=240,h=180;
            var clear=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(42,40,20,20)};
            var centre=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(110,80,20,20)};
            var open=CoverItem(41,1,1);open.Bounds=clear.Bounds;
            var middle=CoverItem(41,2,2);middle.Bounds=centre.Bounds;
            int ambiguous=0,singles=0,pairs=0;
            foreach(int yaw in new[]{-10,0,10})foreach(double radius in new[]{0,.012,.028,.12})
            foreach(bool reverse in new[]{false,true}){
                var eyes=EyeSample(yaw);var field=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
                var frame=new SpatialRetina(eyes,CameraEpoch).Observe(field,radius==0?null:EyeBlock(CameraEpoch,radius,3),null,null);
                var room=EyeRoom.From(frame);
                var proposal=BirdDetector.RoomGroup(reverse?new[]{centre,clear}:new[]{clear,centre});
                var expected=room.VisibleGroup(proposal);
                var measured=new RoomItem{Class=41,Twins=reverse?new[]{middle,open}:new[]{open,middle}};
                var published=EyeRoom.VisiblePart(frame,measured,requireUnseenSibling:true);
                if(expected==null){
                    if(published!=null)throw new Exception("Geciken ölçüm, eşi kısmen görünürken tek nesne üretti");
                    ambiguous++;
                }else if(expected.Multiple){
                    if(published==null||published.Twins==null)throw new Exception("Görünen çift kayboldu");
                    pairs++;
                }else{
                    if(published==null||published.Twins!=null||published.Bounds!=expected.Bounds)
                        throw new Exception("Eşi görüşten tamamen çıkınca açık nesne yanlış seçildi");
                    singles++;
                }
                var bird=Fresh();var scene=bird.Attention.Language;
                var items=published==null?new RoomItem[0]:new[]{published};
                At(bird,100);CameraView(bird,items);At(bird,101.25);CameraView(bird,items);
                var visit=bird.Mind.Vision.Encounters[41];
                if(visit!=(expected==null?0:1)||scene.VisibleKinds(bird.ObservationTime).Length!=(expected==null?0:1))
                    throw new Exception("Belirsiz çiftin algısı yeni karşılaşma belleğine girdi");
            }
            Check(ambiguous>0&&singles>0&&pairs>0&&ambiguous+singles+pairs==24,
                "24 görüşte ilk ölçüm ile geciken çiftin kabulü eşleşiyor · belirsiz "+ambiguous+" / tek "+singles+" / çift "+pairs);
        }
        static void VisibleProposalChecks(){
            MemberLossChecks();
            UnresolvedWordField();
            UnresolvedSurfaceLearning();
            PartialWordField();
            CrowdedWordField();
            var now=DateTime.UtcNow;
            var field=new RetinalField(240,180,RetinalAim.Centre,now);
            var room=EyeRoom.From(new SpatialRetina(EyeSample(0),now).Observe(field,EyeBlock(now,.12,3),null,null));
            var covered=new D.Rectangle(110,80,20,20);
            var open=Enumerable.Range(0,9).Select(i=>new BirdDetector.Proposal{
                Class=10+i,Bounds=new D.Rectangle(35+i*19,42,16,16)}).ToArray();
            var hidden=Enumerable.Range(1,8).Select(i=>new BirdDetector.Proposal{Class=i,Bounds=covered});
            Check(!room.Supports(covered)&&open.All(p=>room.Supports(p.Bounds))&&
                RoomItem.EyeProposals(hidden.Concat(open).ToArray(),room).SequenceEqual(open),
                "Örtülü nesne adayları elenirken dokuz görünür nesnenin sınıfı korunuyor");
            var alias=new BirdDetector.Proposal{Class=30,Bounds=open[0].Bounds};
            Check(RoomItem.EyeProposals(open.Concat(new[]{alias}).ToArray(),room).SequenceEqual(open.Skip(1)),
                "Ölçüm sırasının sonundaki çelişkili sınıf ilk sınıfa hatalı bellek kazandırmıyor");
            var twins=new BirdDetector.Proposal{Class=40,Bounds=open[1].Bounds,Partner=alias.Bounds,Multiple=true};
            var otherTwins=new BirdDetector.Proposal{Class=41,Bounds=open[2].Bounds,Partner=alias.Bounds,Multiple=true};
            var ok=open[3];
            Check(RoomItem.EyeProposals(new[]{twins,alias,ok},room).SequenceEqual(new[]{ok})&&
                RoomItem.EyeProposals(new[]{ok,otherTwins,twins},room).SequenceEqual(new[]{ok}),
                "İkinci örneğe verilen iki farklı etiket de eleniyor, ayrı nesnenin görünümü korunuyor");
            var bright=new BirdDetector.Proposal{Class=50,Bounds=covered,Confidence=.92f};
            var dim=new BirdDetector.Proposal{Class=50,Bounds=open[0].Bounds,Confidence=.48f};
            var group=BirdDetector.RoomGroup(new[]{bright,dim});
            var left=room.VisibleGroup(group);
            var right=room.VisibleGroup(BirdDetector.RoomGroup(new[]{dim,bright}));
            Check(left!=null&&right!=null&&!left.Multiple&&!right.Multiple&&left.Bounds==dim.Bounds&&
                right.Bounds==dim.Bounds&&left.Confidence==dim.Confidence&&right.Confidence==dim.Confidence&&group.Multiple,
                "İki adaydan bütünüyle örtülenin rengi, konumu ve güven puanı görünür olana aktarılmıyor");
            foreach(var p in open.Skip(1))p.Confidence=.60f;
            Check(RoomItem.EyeProposals(new[]{group}.Concat(open.Skip(1)).ToArray(),room).Select(p=>p.Class)
                .SequenceEqual(open.Skip(1).Select(p=>p.Class).Concat(new[]{group.Class})),
                "Yalnız görünen üye kendi güven puanıyla ölçüm sırasına giriyor");
            var partial=new BirdDetector.Proposal{Class=50,Bounds=new D.Rectangle(110,49,20,20)};
            Check(room.VisibleGroup(BirdDetector.RoomGroup(new[]{dim,partial}))==null&&
                room.VisibleGroup(BirdDetector.RoomGroup(new[]{partial,dim}))==null,
                "İkinci adaydan belirsiz bir parça görünürken tek nesne kararı verilmiyor");
        }
        static void CrowdedWordField(){
            DeferredWordPatch();
            int paths=0;
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var room=EyeRoom.From(new SpatialRetina(EyeSample(0),CameraEpoch).Observe(
                    new RetinalField(240,180,RetinalAim.Centre,CameraEpoch),null,null,null));
                foreach(int count in new[]{8,9,12})foreach(bool reverse in new[]{false,true})foreach(bool rotate in new[]{false,true}){
                    var boxes=Enumerable.Range(0,count).Select(i=>new BirdDetector.Proposal{Class=10+i,
                        Bounds=new D.Rectangle(42+i%4*42,36+i/4*36,26,26)}).ToArray();
                    draw.Clear(D.Color.WhiteSmoke);
                    foreach(var box in boxes)draw.FillRectangle(box.Class%2==0?D.Brushes.Crimson:D.Brushes.ForestGreen,box.Bounds);
                    var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Language;
                    var expectedClasses=boxes.Select(p=>p.Class).ToArray();
                    for(int i=0;i<4;i++){
                        int pivot=rotate&&i>=2?count-1:0;
                        for(int k=0;k<count;k++)boxes[k].Confidence=1-((k+count-pivot)%count)*.02f;
                        var ranked=boxes.OrderByDescending(p=>p.Confidence).Select(p=>p.Class).ToArray();
                        var observed=RoomItem.MeasureProposals(reverse?boxes.Reverse().ToArray():boxes,image,room);
                        if(!observed.Select(o=>o.Class).SequenceEqual(ranked)||observed.Take(8).Any(o=>o.Attributes==null||o.Contour==null)||
                            observed.Skip(8).Any(o=>o.Attributes!=null||o.Contour!=null||o.MotionDirection.HasValue))
                            throw new Exception("Ayrıntısı ölçülmeyen nesnenin görünürlüğü kayboldu · "+count+" / "+i);
                        At(bird,100+i);CameraView(bird,observed);
                        var heard=scene.Begin(bird,"yüzey");
                        if(i>0){
                            if(!scene.VisibleKinds(100+i).SequenceEqual(expectedClasses)||heard.Field==null||heard.Field.Items.Count!=count||
                                expectedClasses.Any(kind=>heard.Scene[LanguageMemory.ObjectStart+kind]<=0||heard.Field.Items[kind][kind]!=1)||
                                heard.Field.Incomplete[2]!=(count>8)||heard.Field.Incomplete[3]!=(count>8))
                                throw new Exception("Kalabalık görünümde sınıf ile ölçülemeyen görünüş ayrılmadı");
                            if(count>8){
                                bool detailed=rotate&&i==3;
                                if(VisualMap.HasBand(heard.Field.Items[ranked[rotate&&i>=2?0:count-1]],2)!=detailed)
                                    throw new Exception("Önceliği değişen yüzeye iki yeni ölçümden önce renk yazıldı");
                            }
                            int learnt=Math.Min(8,count)+(rotate&&count>8&&i==3?1:0);
                            if(memory.VisualCodes.Colours.Sum(c=>c.Visits)!=learnt||memory.VisualCodes.Contours.Sum(c=>c.Visits)!=learnt)
                                throw new Exception("Aynı karşılaşmada ayrıntı yeniden öğrenildi");
                        }
                        if(i<3)scene.Discard(heard);
                        else{
                            scene.Recognized(bird,heard,new System.Collections.Generic.List<HeardWord>{Symbol('x')});
                            At(bird,114);scene.Tick(bird);
                            var learned=Learned(bird,'x');
                            if(learned.Voice.Heard!=1||learned.Attributes.Mass!=0||learned.Concepts.Mass!=1||
                                expectedClasses.Any(kind=>learned.Concepts.Support[kind]!=1))
                                throw new Exception("Sözcük bağlamından görünür aday çıkarıldı");
                        }
                    }
                    paths++;
                }
            }
            Check(paths==12,"12 kalabalık sahne dizisinde görülen her sınıf korunuyor ve ayrıntı sırası değişince renk ile dış hat iki ölçümle öğreniliyor");
        }
        static void PartialWordField(){
            int paths=0,delayed=0,partial=0,hidden=0;
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var targets=new[]{new D.Rectangle(42,40,30,30),new D.Rectangle(162,76,30,30)};
                var centre=new D.Rectangle(110,80,20,20);
                foreach(int count in new[]{1,2})foreach(bool reverse in new[]{false,true})
                foreach(int layout in new[]{0,1,2,3})foreach(double radius in new[]{.012,.028,.12}){
                    var positions=layout==0?new[]{centre}:layout==1?new[]{centre,new D.Rectangle(111,82,9,12)}:
                        layout==2?new[]{centre,new D.Rectangle(112,82,9,12),new D.Rectangle(80,40,16,16)}:
                        new[]{centre,new D.Rectangle(80,40,16,16)};
                    var candidates=positions.Select(r=>new BirdDetector.Proposal{Class=55,Bounds=r}).ToArray();
                    if(reverse)Array.Reverse(candidates);
                    var group=BirdDetector.RoomGroup(candidates);
                    var boxes=targets.Take(count).Select((r,i)=>new BirdDetector.Proposal{Class=41+i,Bounds=r}).Concat(new[]{group}).ToArray();
                    draw.Clear(D.Color.WhiteSmoke);foreach(var box in targets)draw.FillRectangle(D.Brushes.ForestGreen,box);
                    foreach(var box in positions)draw.FillRectangle(D.Brushes.Crimson,box);
                    var field=new RetinalField(240,180,RetinalAim.Centre,CameraEpoch);
                    var frame=new SpatialRetina(EyeSample(0),CameraEpoch).Observe(field,EyeBlock(CameraEpoch,radius,3),null,null);
                    var room=EyeRoom.From(frame);
                    Func<D.Rectangle,bool> seen=r=>Enumerable.Range(r.Top,r.Height).Any(y=>Enumerable.Range(r.Left,r.Width)
                        .Any(x=>room.FullyVisible(new D.Rectangle(x,y,1,1))));
                    bool any=positions.Any(seen);
                    if(room.VisibleGroup(group)!=null)continue;
                    var visible=RoomItem.MeasureProposals(boxes,image,room);var bird=Fresh();var scene=bird.Attention.Language;
                    var expected=new System.Collections.Generic.HashSet<D.Rectangle>(group.Footprints().Where(seen));
                    if(visible.Any(item=>!expected.SetEquals(item.UnresolvedBounds??new D.Rectangle[0])))
                        throw new Exception("Belirsiz konumlara tamamen örtülü bir aday karıştı");
                    At(bird,100);CameraView(bird,visible);At(bird,101);CameraView(bird,visible);
                    var word=scene.Begin(bird,"yüzey");
                    if(visible.Length!=count||(word.Field!=null)==any||(count==1?word.Example!=null:word.Comparison!=null)==any||
                        scene.VisibleKinds(101).Length!=count)
                        throw new Exception("Kısmen görünen çözümsüz nesne gözden kayboldu · "+layout+" / "+radius+" / "+reverse);
                    scene.Discard(word);paths++;if(any)partial++;else hidden++;
                    if(layout!=0&&layout!=3)continue;
                    var clean=new SpatialRetina(EyeSample(0),CameraEpoch).Observe(field,null,null,null);
                    var measured=RoomItem.MeasureProposals(boxes,image,EyeRoom.From(clean));
                    var after=EyeRoom.AtDelivery(frame,measured);var laterBird=Fresh();var laterScene=laterBird.Attention.Language;
                    if(after.Any(item=>!expected.SetEquals(item.UnresolvedBounds??new D.Rectangle[0])))
                        throw new Exception("Gecikmeli görünüm belirsiz konumu yanlış yere taşıdı");
                    At(laterBird,100);CameraView(laterBird,after);At(laterBird,101);CameraView(laterBird,after);
                    var pending=laterScene.Begin(laterBird,"oda");
                    if(after.Length!=count||(pending.Field!=null)==any||(count==1?pending.Example!=null:pending.Comparison!=null)==any||
                        measured.Any(item=>item.FieldHasUnresolvedObjects)||EyeRoom.AtDelivery(clean,measured).Any(item=>item.FieldHasUnresolvedObjects))
                        throw new Exception("Gecikmeli görünüm ilk ölçümü değiştirdi veya kısmi nesneyi yok saydı");
                    laterScene.Discard(pending);delayed++;
                }
            }
            Check(partial>0&&hidden>0&&delayed>0,"Kısmi görüşte "+paths+" sahnede ve "+delayed+" gecikmeli sonuçta çözülemeyen adayın görünen parçası ile tamamen örtülü nesne ayrılıyor");
        }
        static void DeferredWordPatch(){
            int paths=0;
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var room=EyeRoom.From(new SpatialRetina(EyeSample(0),CameraEpoch).Observe(
                    new RetinalField(240,180,RetinalAim.Centre,CameraEpoch),null,null,null));
                foreach(bool reversed in new[]{false,true})foreach(bool earlyDecode in new[]{false,true})
                foreach(string change in new[]{"same","jitter","shift","resize","later shift"}){
                    var bird=Fresh();var scene=bird.Attention.Language;
                    var boxes=Enumerable.Range(0,9).Select(i=>new BirdDetector.Proposal{Class=10+i,
                        Confidence=.99f-i*.01f,Bounds=new D.Rectangle(42+i%4*42,36+i/4*36,26,26)}).ToArray();
                    Func<RoomItem[]> observe=()=>{
                        draw.Clear(D.Color.WhiteSmoke);
                        foreach(var box in boxes)draw.FillRectangle(box.Class==18?D.Brushes.Crimson:D.Brushes.ForestGreen,box.Bounds);
                        return RoomItem.MeasureProposals(reversed?boxes.Reverse().ToArray():boxes,image,room);
                    };
                    At(bird,100);CameraView(bird,observe());
                    boxes[7].Confidence=.4f;
                    At(bird,101);CameraView(bird,observe());
                    At(bird,101.5);var word=scene.Begin(bird,"yüzey");var snapshot=word.Field;
                    if(snapshot==null||VisualMap.HasBand(snapshot.Items[18],2)||snapshot.Legacy[18]!=null)
                        throw new Exception("Testte sözcük öncesi ayrıntısız nesne kurulamadı");
                    var speech=new System.Collections.Generic.List<HeardWord>{Symbol('x')};
                    if(earlyDecode)scene.Recognized(bird,word,speech);
                    var box18=boxes[8].Bounds;
                    if(change=="jitter")box18.Offset(2,1);
                    if(change=="shift"||change=="later shift")box18.Offset(44,0);
                    if(change=="resize")box18.Width+=12;
                    boxes[8].Bounds=box18;
                    At(bird,change=="later shift"?102.25:101.75);CameraView(bird,observe(),.5);
                    bool kept=change=="same"||change=="jitter"||change=="later shift";
                    if((word.Field!=null)!=kept||kept&&(word.Field!=snapshot||VisualMap.HasBand(word.Field.Items[18],2)))
                        throw new Exception("Sonradan ölçülen yüzey sözcük anındaki sınıf bağlamını değiştirdi · "+change);
                    if(!earlyDecode)scene.Recognized(bird,word,speech);
                    At(bird,112);scene.Tick(bird);var learned=Learned(bird,'x');
                    if(learned.Voice.Heard!=1||learned.Concepts.Mass!=(kept?1:0)||learned.Concepts.Support[18]!=(kept?1:0))
                        throw new Exception("Ayrıntısız yüzey sözcük belleğine yanlış aktarıldı");
                    paths++;
                }
            }
            Check(paths==20,"20 kalabalık sahnede sonradan ölçülen renk sözcüğe eklenmiyor, süren sınıf gözlemi ile değişen yüzey ayrılıyor");
        }
        static void UnresolvedSurfaceLearning(){
            int paths=0;
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var targets=new[]{new D.Rectangle(42,40,36,36),new D.Rectangle(150,80,40,40)};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,targets[0]);
                draw.FillRectangle(D.Brushes.Crimson,targets[1]);
                foreach(int side in new[]{0,1})foreach(bool reverse in new[]{false,true})foreach(bool group in new[]{false,true}){
                    var bird=Fresh();var map=bird.Mind.Language.VisualCodes;
                    var patch=targets[side];patch.Inflate(-8,-8);
                    var ambiguous=new BirdDetector.Proposal{Class=54,Bounds=patch};
                    var alias=new BirdDetector.Proposal{Class=55,Bounds=patch};
                    if(group){ambiguous.Multiple=true;ambiguous.UnresolvedBounds=new[]{new D.Rectangle(108,96,16,16),patch};}
                    for(int i=0;i<5;i++){
                        var stamp=CameraEpoch.AddSeconds(100+i);var field=new RetinalField(240,180,RetinalAim.Centre,stamp);
                        var frame=new SpatialRetina(EyeSample(0),stamp).Observe(field,null,null,null);
                        var boxes=targets.Select((r,k)=>new BirdDetector.Proposal{Class=41+k,Bounds=r}).ToList();
                        if(i<2){boxes.Add(ambiguous);if(!group)boxes.Add(alias);}
                        if(reverse)boxes.Reverse();
                        var items=EyeRoom.AtDelivery(frame,RoomItem.MeasureProposals(boxes.ToArray(),image,EyeRoom.From(frame)));
                        if(items.Length!=2||items.Any(o=>Appearance.Measured(o.Attributes,0)!=(i>=2||o.Class!=41+side)))
                            throw new Exception("Belirsiz yamadan ölçülen renk bir nesneye verildi");
                        At(bird,100+i);CameraView(bird,items);
                        int expected=i==0?0:i<3?1:2;
                        if(map.Colours.Count!=expected||i>=1&&bird.Mind.Vision.Encounters[41+side]!=1)
                            throw new Exception("Örtüşen iki yüzeyin rengi veya karşılaşma sayısı erken öğrenildi · "+i);
                    }
                    paths++;
                }
                foreach(int side in new[]{0,1})foreach(bool reverse in new[]{false,true}){
                    var twin=new BirdDetector.Proposal{Class=41,Multiple=true,Bounds=targets[reverse?1:0],Partner=targets[reverse?0:1]};
                    var measured=RoomItem.MeasureGroup(image,twin);
                    var marked=measured.WithUnresolvedField(new[]{targets[side]});
                    if(measured.Twins.Any(member=>!Appearance.Measured(member.Attributes,0)||member.Contour==null)||
                        marked.Twins.Any(member=>(member.Bounds==targets[side])!=member.AppearanceDeferred||
                            (member.Bounds!=targets[side])!=Appearance.Measured(member.Attributes,0)||
                            (member.Bounds!=targets[side])!=(member.Contour!=null)))
                        throw new Exception("Aynı sınıftaki iki yüzeyin belirsizliği birbirine veya ilk alıma aktarıldı");
                    paths++;
                }
            }
            Check(paths==12,"12 sahnede tartışmalı yüzeyin rengi ve dış hattı ayrılıyor, aynı sınıftaki açık nesne ve sonraki temiz ölçümler korunuyor");
        }
        static void UnresolvedWordField(){
            int paths=0;
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                var left=new BirdDetector.Proposal{Class=41,Bounds=new D.Rectangle(42,40,36,36)};
                var right=new BirdDetector.Proposal{Class=48,Bounds=new D.Rectangle(155,76,40,40)};
                var middle=new BirdDetector.Proposal{Class=60,Bounds=new D.Rectangle(110,80,20,20)};
                var alias=new BirdDetector.Proposal{Class=61,Bounds=middle.Bounds};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,left.Bounds);
                draw.FillRectangle(D.Brushes.Crimson,right.Bounds);draw.FillRectangle(D.Brushes.Gold,middle.Bounds);
                foreach(bool pair in new[]{false,true})foreach(bool reverse in new[]{false,true})
                foreach(int conflict in new[]{0,1,2,3}){
                    var bird=Fresh();var scene=bird.Attention.Language;bool previous=false;
                    for(int i=0;i<5;i++){
                        var stamp=CameraEpoch.AddSeconds(100+i);bool revealed=(i==1&&(conflict&1)!=0)||(i==2&&(conflict&2)!=0);
                        var field=new RetinalField(240,180,RetinalAim.Centre,stamp);
                        var room=EyeRoom.From(new SpatialRetina(EyeSample(0),stamp).Observe(field,revealed?null:EyeBlock(stamp,.12,3),null,null));
                        var boxes=pair?new[]{left,right,middle,alias}:new[]{left,middle,alias};
                        if(reverse)Array.Reverse(boxes);
                        if(room.Supports(middle.Bounds)!=revealed)throw new Exception("Test örtüsü üçüncü yamayı ayırmadı");
                        var observed=RoomItem.MeasureProposals(boxes,image,room);
                        At(bird,100+i);CameraView(bird,observed);
                        var word=scene.Begin(bird,"yüzey");
                        bool clear=i>0&&!previous&&!revealed;
                        if(observed.Length!=(pair?2:1)||(word.Comparison!=null)!=(pair&&clear)||
                            (word.Example!=null)!=(!pair&&clear)||(word.Field!=null)!=clear||
                            scene.VisibleKinds(bird.ObservationTime).Length!=(i==0?0:observed.Length))
                            throw new Exception("Ayrı yerdeki okunamayan nesne eksiksiz sözcük örneği sayıldı · "+pair+" / "+conflict+" / "+i);
                        previous=revealed;scene.Discard(word);
                    }
                    At(bird,105);var pending=scene.Begin(bird,"yüzey");
                    var speech=new System.Collections.Generic.List<HeardWord>{Symbol('x')};
                    if(!reverse)scene.Recognized(bird,pending,speech);
                    double offset=conflict==0?-.125:conflict==1?0:.125;
                    var lateStamp=CameraEpoch.AddSeconds(105+offset);
                    var lateField=new RetinalField(240,180,RetinalAim.Centre,lateStamp);
                    var lateRoom=EyeRoom.From(new SpatialRetina(EyeSample(0),lateStamp).Observe(lateField,null,null,null));
                    var lateBoxes=pair?new[]{left,right,alias,middle}:new[]{left,alias,middle};
                    At(bird,105+offset+.5);CameraView(bird,RoomItem.MeasureProposals(lateBoxes,image,lateRoom),.5);
                    bool kept=offset>0;
                    if((pending.Field!=null)!=kept||(pending.Example!=null)!=(!pair&&kept)||(pending.Comparison!=null)!=(pair&&kept))
                        throw new Exception("Gecikmeli çelişkili yama önceki sözcüğün görüntüsüne yanlış bağlandı");
                    At(bird,115);if(reverse)scene.Recognized(bird,pending,speech);scene.Tick(bird);
                    var learned=Learned(bird,'x');
                    if(learned.Voice.Heard!=1||learned.Concepts.Mass!=(kept?1:0)||learned.Attributes.Mass!=(kept&&!pair?1:0))
                        throw new Exception("Yama belirsizliğinin sözcük ve sahne belleğine yansıması hatalı");
                    paths++;
                }
            }
            Check(paths==16,"16 dizide görünür bir yamaya çelişen adlar verilince tekil ve ikili sözcük örneği bekliyor, açık nesneler algılanmaya devam ediyor");
        }
        static void OverlappingMotionChecks(){
            CoMovingObjects();
            UnresolvedMotionPatches();
            var now=DateTime.UtcNow;
            var camera=new RetinalField(240,180,RetinalAim.Centre,now);
            var room=EyeRoom.From(new SpatialRetina(EyeSample(0),now).Observe(camera,null,null,null));
            var first=new BirdDetector.Proposal{Class=41,Confidence=.95f,Bounds=new D.Rectangle(32,48,122,90)};
            var second=new BirdDetector.Proposal{Class=42,Confidence=.80f,Bounds=new D.Rectangle(96,48,109,90)};
            room.Field.HasPair=true;
            Action<int,int,int> add=(x,dx,dy)=>{
                for(int y=70;y<=100;y+=15)room.Field.Flow.Add(new FlowSample(x,y,dx,dy,.12));
            };
            using(var image=room.Field.ForObjects()){
                add(120,3,0);
                var both=RoomItem.MeasureProposals(new[]{first,second},image,room);
                Check(both.Length==2&&both.All(o=>!o.MotionDirection.HasValue),
                    "İki nesnenin ortak alanındaki hareket iki sınıftan birine mal edilmiyor");
                var bird=Fresh();var scene=bird.Attention.Language;
                At(bird,100);CameraView(bird,both);At(bird,101);CameraView(bird,both);
                var vision=bird.Mind.Vision;
                bool held=vision.Encounters[41]==1&&vision.Encounters[42]==1&&vision.Directions.Sum()==0;
                add(69,0,3);add(180,-3,0);
                var clear=RoomItem.MeasureProposals(new[]{second,first},image,room);
                At(bird,102);CameraView(bird,clear);
                Check(held&&Near(vision.Directions[41*8+6],1)&&Near(vision.Directions[42*8],1)&&Near(vision.Directions.Sum(),2),
                    "Ayrı bölgelerdeki iki farklı yön birer kez doğru sınıfın belleğine giriyor");
                room.Field.Flow.Clear();add(120,3,0);
                var others=Enumerable.Range(0,7).Select(i=>new BirdDetector.Proposal{
                    Class=i+1,Confidence=.90f,Bounds=new D.Rectangle(35+i*19,25,12,12)});
                var limited=RoomItem.MeasureProposals(new[]{first}.Concat(others).Concat(new[]{second}).ToArray(),image,room);
                Check(limited.Length==9&&limited.Single(o=>o.Class==42).AppearanceDeferred&&
                    !limited.Single(o=>o.Class==42).MotionDirection.HasValue&&!limited.Single(o=>o.Class==41).MotionDirection.HasValue,
                    "Ayrıntı ölçümüne girmeyen dokuzuncu nesnenin hareketi ilk nesneye aktarılmıyor");
                var twins=new BirdDetector.Proposal{Class=42,Multiple=true,Bounds=new D.Rectangle(20,25,18,18),Partner=second.Bounds};
                var paired=RoomItem.MeasureProposals(new[]{first,twins},image,room);
                Check(paired.Length==2&&paired.All(o=>!o.MotionDirection.HasValue),
                    "Görünen bir çiftin ikinci üyesiyle paylaşılan hareket de belirsiz kalıyor");
            }
        }
        static void UnresolvedMotionPatches(){
            var camera=new RetinalField(240,180,RetinalAim.Centre,CameraEpoch);
            var room=EyeRoom.From(new SpatialRetina(EyeSample(0),CameraEpoch).Observe(camera,null,null,null));
            room.Field.HasPair=true;
            var target=new BirdDetector.Proposal{Class=41,Confidence=.95f,Bounds=new D.Rectangle(32,48,122,90)};
            var patches=new[]{108,160,190}.Select(x=>new BirdDetector.Proposal{
                Class=42,Confidence=.8f,Bounds=new D.Rectangle(x,53,24,65)}).ToArray();
            int cases=0;
            using(var image=room.Field.ForObjects()){
                for(int first=0;first<3;first++)foreach(int step in new[]{1,2})
                foreach(bool reversed in new[]{false,true})foreach(bool exclusive in new[]{false,true}){
                    var group=BirdDetector.RoomGroup(Enumerable.Range(0,3).Select(i=>patches[(first+i*step)%3]));
                    if(group.UnresolvedBounds==null||group.UnresolvedBounds.Length!=3)throw new Exception("Test yamaları ayrışmadı");
                    room.Field.Flow.Clear();
                    for(int y=70;y<=100;y+=15){
                        room.Field.Flow.Add(new FlowSample(120,y,3,0,.12));
                        if(exclusive)room.Field.Flow.Add(new FlowSample(69,y,0,3,.12));
                    }
                    var items=RoomItem.MeasureProposals(reversed?new[]{group,target}:new[]{target,group},image,room);
                    var seen=items.Single();var direction=seen.MotionDirection;
                    if(seen.Class!=41||direction.HasValue!=exclusive||exclusive&&Math.Abs(direction.Value+Math.PI/2)>1e-8)
                        throw new Exception("Belirsiz nesnenin ortak yamasından hareket yönü öğrenildi · "+first+" / "+exclusive);
                    var bird=Fresh();At(bird,100);CameraView(bird,items);At(bird,101);CameraView(bird,items);
                    if(!Near(bird.Mind.Vision.Directions.Sum(),exclusive?1:0)||
                        !Near(bird.Mind.Vision.Directions[41*8+6],exclusive?1:0))
                        throw new Exception("Görsel belleğe yanlış nesnenin hareketi ulaştı");
                    cases++;
                }
            }
            Check(cases==24,"24 görüntü çiftinde belirsiz kümenin bütün yamaları ortak hareketten ayrılıyor, nesneye özgü yön belleğe ulaşıyor");
        }
        static void CoMovingObjects(){
            const int w=240,h=180;
            var first=new BirdDetector.Proposal{Class=41,Confidence=.92f,Bounds=new D.Rectangle(32,54,76,72)};
            var second=new BirdDetector.Proposal{Class=42,Confidence=.90f,Bounds=new D.Rectangle(132,54,76,72)};
            var noise=new byte[w*h];new Random(3194).NextBytes(noise);
            int cases=0;
            foreach(var delta in new[]{new D.Point(3,0),new D.Point(-3,0),new D.Point(0,3),new D.Point(0,-3)})
            foreach(string reference in new[]{"upper and lower","left and right","upper only","flat","pan","partial pan","parallel stripes","repeated surface"})
            foreach(bool reversed in new[]{false,true}){
                var previous=new byte[w*h];var current=new byte[w*h];
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    bool item=first.Bounds.Contains(x,y)||second.Bounds.Contains(x,y);
                    bool side=x<first.Bounds.Left||x>=first.Bounds.Right&&x<second.Bounds.Left||x>=second.Bounds.Right;
                    bool move=item||reference=="pan"||reference=="partial pan"&&y>=42&&y<138;
                    bool textured=move||reference=="left and right"&&side||
                        (reference=="upper only"||reference=="upper and lower"||reference=="partial pan")&&y<42||
                        (reference=="upper and lower"||reference=="partial pan")&&y>=138;
                    int at=y*w+x;previous[at]=textured?noise[at]:(byte)110;
                    if(!item&&reference=="parallel stripes")previous[at]=(byte)(((delta.X==0?x:y)%9)*26);
                    if(!item&&reference=="repeated surface")previous[at]=(byte)(20+80*(x%3)+24*(y%3));
                    int from=((y-delta.Y+h)%h)*w+(x-delta.X+w)%w;
                    current[at]=move?noise[from]:previous[at];
                }
                var camera=new RetinalField(w,h,RetinalAim.Centre,CameraEpoch);
                var room=EyeRoom.From(new SpatialRetina(EyeSample(0),CameraEpoch).Observe(camera,null,null,null));
                room.Field.HasPair=true;Retina.Flow(room.Field,previous,current,.12);
                using(var image=room.Field.ForObjects()){
                    var objects=RoomItem.MeasureProposals(reversed?new[]{second,first}:new[]{first,second},image,room);
                    bool anchored=reference=="upper and lower"||reference=="left and right";
                    if(objects.Length!=2||objects.Any(o=>o.MotionDirection.HasValue!=anchored||
                        anchored&&Math.Cos(o.MotionDirection.Value)*delta.X+Math.Sin(o.MotionDirection.Value)*delta.Y> -2.99))
                        throw new Exception("Birlikte hareket eden iki nesnenin yönü yanlış ölçüldü · "+delta+" / "+reference);
                    var bird=Fresh();At(bird,100);CameraView(bird,objects);
                    At(bird,101);CameraView(bird,objects);At(bird,102);CameraView(bird,objects);
                    if(!Near(bird.Mind.Vision.Directions.Sum(),anchored?2:0))
                        throw new Exception("Eş yönlü harekette nesne başına bağımsız gözlem sayısı değişti");
                }
                cases++;
            }
            Check(cases==64,"64 görüntü çiftinde eş yönlü hareket yalnızca iki yandaki ayırt edilebilir sabit dokuyla nesnelere bağlanıyor");
        }
        static RoomItem BackdropBox(int imageSize,int boxWidth){
            using(var image=new D.Bitmap(imageSize,imageSize)){
                var rect=new D.Rectangle((imageSize-boxWidth)/2,(imageSize-boxWidth)/2,boxWidth,boxWidth);
                using(var draw=D.Graphics.FromImage(image)){
                    draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.ForestGreen,rect);
                }
                return RoomItem.MeasureBox(image,rect,55,true);
            }
        }
        static RoomItem[] BorderingPair(int gap,bool vertical,bool reverse){
            using(var image=new D.Bitmap(230,230)){
                var first=new D.Rectangle(42,42,60,60);
                var second=first;second.Offset(vertical?0:first.Width+gap,vertical?first.Height+gap:0);
                using(var draw=D.Graphics.FromImage(image)){
                    draw.Clear(D.Color.WhiteSmoke);
                    draw.FillEllipse(D.Brushes.DarkOrange,first);
                    draw.FillEllipse(D.Brushes.RoyalBlue,second);
                }
                var pair=new[]{RoomItem.MeasureBox(image,first,36,true),RoomItem.MeasureBox(image,second,42,true)};
                if(reverse)Array.Reverse(pair);
                return pair;
            }
        }
        static void TwoClearPairViews(){
            int trials=0;
            foreach(bool vertical in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(int earlierGap in new[]{-1,0,2})foreach(int currentGap in new[]{-1,0,2}){
                var bird=Fresh();var scene=bird.Attention.Language;
                At(bird,100);CameraView(bird,BorderingPair(earlierGap,vertical,reverse));
                At(bird,101);CameraView(bird,BorderingPair(currentGap,vertical,!reverse));
                var second=scene.Begin(bird,"ofis");
                bool measured=second.Comparison!=null;
                if(measured!=(earlierGap>=0&&currentGap>=0))
                    throw new Exception("İki nesne her iki karede ayrı görülmeden karşılaştırıldı · "+earlierGap+" / "+currentGap);
                var clear=BorderingPair(1,vertical,reverse);
                At(bird,102);CameraView(bird,clear);
                At(bird,103);CameraView(bird,clear);
                var later=scene.Begin(bird,"ofis");
                if(later.Comparison==null||later.Comparison.Observation.Cell!=2)
                    throw new Exception("Ayrı görülen iki nesnenin renk ve biçim ilişkisi geri gelmedi");
                scene.Recognized(bird,later,new[]{Symbol('b')}.ToList());
                scene.Recognized(bird,second,new[]{Symbol('a')}.ToList());
                At(bird,112);scene.Tick(bird);
                if(bird.Mind.Language.Pairs.Clock!=1||(Learned(bird,'a').PairLink!=null)!=measured||
                    (Learned(bird,'b').PairLink!=null)==measured)
                    throw new Exception("Daha sonraki temiz görüntü yanlış söze karşılaştırma kanıtı verdi");
                trials++;
            }
            Check(trials==36,"36 kamera dizisinde iki sınıfı ayrı gösteren iki kare aranıyor, ilk uygun söz tek karşılaştırma alıyor");
        }
        static bool PairWithBackdrop(RoomItem first,RoomItem later){
            var bird=Fresh();var pair=PairStimuli(1,1);
            for(int i=0;i<10;i++)PresentField(bird,new[]{first},10+2*i);
            PresentField(bird,new[]{later,pair[0],pair[1]},30);
            return bird.Attention.Language.Begin(bird,"ofis").Comparison!=null;
        }
        static void ApparentExtentChecks(){
            StationaryTwinBackground();
            var middle=BackdropBox(160,64);var near=BackdropBox(160,100);var far=BackdropBox(160,38);
            Check(!PairWithBackdrop(middle,near)&&!PairWithBackdrop(middle,far),
                "Merkezi sabitken büyüyen veya küçülen üçüncü görünüm ikili karşılaştırmada arka plan sayılmıyor");
            Check(PairWithBackdrop(middle,BackdropBox(160,66))&&PairWithBackdrop(middle,BackdropBox(320,128)),
                "Küçük kenar oynaması ve aynı görünümün farklı çözünürlükte alınması boyut değişimi sayılmıyor");
            var clipped=BackdropBox(160,160);
            Check(clipped.Clipped&&!PairWithBackdrop(clipped,clipped),
                "Görüntü sınırında kesilen nesneye sabit büyüklük atanmıyor");
        }
        static void StationaryTwinBackground(){
            int paths=0;
            using(var image=new D.Bitmap(240,180))using(var draw=D.Graphics.FromImage(image)){
                foreach(string change in new[]{"still","jitter","shift","colour","larger","hidden","single"})
                foreach(bool lower in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                    var bird=Fresh();var scene=bird.Attention.Language;var foreground=PairStimuli(1,1);
                    for(int i=0;i<13;i++){
                        var upperBox=new D.Rectangle(100+(i%2),36,30,30);var lowerBox=new D.Rectangle(101-(i%2),102,30,30);
                        var changed=lower?lowerBox:upperBox;bool latest=i>=11;
                        if(latest&&change=="shift")changed.Offset(15,0);
                        if(latest&&change=="jitter")changed.Offset(1,1);
                        if(latest&&change=="larger")changed.Width+=14;
                        if(lower)lowerBox=changed;else upperBox=changed;
                        draw.Clear(D.Color.WhiteSmoke);
                        draw.FillRectangle(latest&&!lower&&change=="colour"?D.Brushes.Crimson:D.Brushes.ForestGreen,upperBox);
                        draw.FillRectangle(latest&&lower&&change=="colour"?D.Brushes.Crimson:D.Brushes.RoyalBlue,lowerBox);
                        var a=new BirdDetector.Proposal{Class=55,Bounds=upperBox};
                        var b=new BirdDetector.Proposal{Class=55,Bounds=lowerBox};
                        var items=latest&&change=="single"?new[]{lower?a:b}:reverse?new[]{b,a}:new[]{a,b};
                        var group=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(items));
                        if(latest&&change=="hidden")group.Twins.Single(t=>t.Bounds==changed).Clipped=true;
                        At(bird,100+i);CameraView(bird,i<11?new[]{group}:new[]{group,foreground[0],foreground[1]});
                    }
                    var word=scene.Begin(bird,"yüzey");bool stable=change=="still"||change=="jitter";
                    if((word.Comparison!=null)!=stable||stable&&word.Comparison.Observation.Cell!=1)
                        throw new Exception("Sabit çift ile yeni görülen iki nesne ayrılamadı · "+change+" / "+lower+" / "+reverse);
                    scene.Recognized(bird,word,new[]{Symbol('a')}.ToList());At(bird,122);scene.Tick(bird);
                    var pairs=bird.Mind.Language.Pairs;
                    if((pairs==null?0:pairs.Clock)!=(stable?1:0)||Learned(bird,'a').Voice.Heard!=1)
                        throw new Exception("Değişen arka plan sözcüğün çift belleğine yanlış aktarıldı");
                    paths++;
                }
            }
            Check(paths==28,"28 sahnede aynı türden iki sabit nesne arka planda kalabiliyor, birinin görünüşü veya yeri değişince sözcüğe ikili ilişki yazılmıyor");
        }
        static void PairTransferChecks(Bird b){
            var mem=b.Mind.Language;var view=b.Attention.Language;
            int correct=0;long before=mem.Pairs.Clock;
            for(int i=0;i<16;i++){
                int cell=(i*3)%4;
                var items=new[]{Cutout(66+i%6,3,i%3,72),Cutout(73+i%6,(cell&1)==1?3:i%3,(i+1-(cell>>1))%3,90)};
                if(i%2==0)Array.Reverse(items);
                var t=b.ObservationTime+35;PresentField(b,items,t);
                var episode=view.Begin(b,"gizli");
                if(episode.Comparison==null||episode.Comparison.Observation.Cell!=cell)
                    throw new Exception("Algısal ayrıştırma başarısız · "+i+" / "+cell);
                string phrase=((cell&1)==1?"a":"b")+((cell&2)==2?"c":"d");
                view.Recognized(b,episode,phrase.Select(Symbol).ToList());
                var p=episode.PairExpectation;
                if(p!=null&&p.Read(0)*((cell&1)==1?1:-1)>.4&&p.Read(1)*((cell&2)==2?1:-1)>.4)correct++;
                view.Discard(episode);
                At(b,t+4);CameraView(b,new RoomItem[0]);
            }
            Check(correct==16&&mem.Pairs.Clock==before,
                "Öğrenme kapalıyken yeni nesne sınıfları ve yeni renkte 16 çiftin ikişer ilişkisi doğrulandı");
            var w=Learned(b,'a');double rank=PairCue(b,"a",0);
            double right=w.PairLink.Hits[1],trials=w.PairLink.Tests[1];
            double retain=Math.Pow(PairEnvironment.Keep,before+1-w.PairLink.At);
            FieldTrial(b,PairStimuli(2,0),"a");
            Check(Near(w.PairLink.Hits[1],right*retain)&&Near(w.PairLink.Tests[1],trials*retain+1)&&
                PairCue(b,"a",0)<rank,"Beklenmedik çift önceden yapılmış tahmini zayıflatıyor ve kendine başarı yazamıyor");
        }
    }
}
