using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using D=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        // Synthetic sensors, never an import or a training set for the running bird.
        static RoomItem Cutout(int kind,int tone,int shape,int size=84,int turn=0){
            var colours=new[]{D.Color.FromArgb(235,118,0),D.Color.RoyalBlue,D.Color.ForestGreen,D.Color.DeepPink,D.Color.Gray};
            using(var bmp=new D.Bitmap(160,160)){
                var rect=new D.Rectangle(80-size/2,80-size/2,size,size);
                using(var g=D.Graphics.FromImage(bmp))using(var fill=new D.SolidBrush(colours[tone])){
                    g.Clear(D.Color.WhiteSmoke);
                    if(shape==0)g.FillEllipse(fill,rect);
                    else if(shape==1&&turn==0)g.FillRectangle(fill,rect);
                    else {
                        int count=shape==1?4:3;
                        double start=Math.PI*(turn-90)/180.0+(count==4?Math.PI/4:0);
                        double radius=size*.5/(count==4&&turn==0?Math.Sqrt(.5):1);
                        var points=Enumerable.Range(0,count).Select(i=>new D.PointF(
                            (float)(80+radius*Math.Cos(start+2*i*Math.PI/count)),
                            (float)(80+radius*Math.Sin(start+2*i*Math.PI/count)))).ToArray();
                        g.FillPolygon(fill,points);
                    }
                }
                return new RoomItem{Class=kind,Attributes=Appearance.Measure(bmp,rect),Contour=Silhouette.Measure(bmp,rect),
                    VisibleExtent=new D.SizeF((float)rect.Width/bmp.Width,(float)rect.Height/bmp.Height)};
            }
        }
        static void PresentField(Bird bird,RoomItem[] items,double at){
            At(bird,at);CameraView(bird,items);
            At(bird,at+1.25);CameraView(bird,items);
        }
        static void FieldTrial(Bird bird,RoomItem[] items,string labels,bool dense=false){
            double t=bird.ObservationTime+35;var view=bird.Attention.Language;
            PresentField(bird,items,t);
            if(labels.Length>0){
                var turn=view.Begin(bird,"deney");
                view.Recognized(bird,turn,labels.Select(Symbol).ToList());
            }
            if(dense)for(int k=1;k<=12;k++){At(bird,t+1.25+k*.1);CameraView(bird,items);}
            At(bird,t+9);view.Tick(bird);CameraView(bird,new RoomItem[0]);
        }
        static Bird MixedLearning(bool reverse,bool dense){
            var bird=Fresh();var order=new Random(804);
            for(int round=0;round<3;round++)foreach(int i in Enumerable.Range(0,36).OrderBy(k=>order.Next())){
                int id=i%4,hue=(i/4)%3,form=i/12;
                if(id==0&&hue==0&&form==0)continue; // Never show this combination during learning.
                var anchor=Cutout(20+id,hue,form);
                var other=Cutout(40+order.Next(6),3,order.Next(3));
                string keys=new string(new[]{(char)('A'+id),(char)('i'+(reverse?2-hue:hue)),(char)('s'+form),'z'});
                FieldTrial(bird,order.Next(2)==0?new[]{anchor,other}:new[]{other,anchor},dense?keys+keys:keys,dense);
            }
            return bird;
        }
        static WordExperience Learned(Bird b,char name){return b.Mind.Language.Entries.Single(w=>w.Key[0]==name);}
        static int FieldProbe(Bird b,string keys){
            var view=b.Attention.Language;
            var turn=view.Begin(b,"yeni");
            view.Recognized(b,turn,keys.Select(Symbol).ToList());
            view.Discard(turn);
            return view.BoundKind(b.ObservationTime);
        }
        static double Association(Bird b,char name){
            return b.Attention.Language.AttributeFit(b,Learned(b,name),b.Mind.Language);
        }
        static void VariedFields(Bird bird){
            var random=new Random(609);var trials=new int[4];
            var orders=Enumerable.Range(0,48).OrderBy(k=>random.Next()).ToArray();
            var view=bird.Attention.Language;
            var learned=bird.Mind.Language.Entries.SelectMany(w=>w.Concepts.Support).ToArray();
            foreach(int trial in orders){
                int direction=trial%4,index=trial/4,id=index%4,hue=(index+direction)%3,form=(index/4+direction)%3;
                var target=Cutout(20+id,hue,form,64+2*(trial%18));
                var field=Enumerable.Range(1,6).Select(i=>Cutout(i<=3?20+(i+id)%4:40+((trial+i)%6),
                    (1+hue+random.Next(2))%3,(1+form+random.Next(2))%3)).Concat(new[]{target}).OrderBy(i=>random.Next()).ToArray();
                PresentField(bird,field,bird.ObservationTime+35);
                int seed=bird.Seed;var intention=bird.Mind.Intention;var action=bird.Action;
                var key=(direction<2?(char)('A'+id):direction==2?(char)('i'+hue):(char)('s'+form)).ToString();
                char[] labels=new[]{"ijk","stu","ABCD","ABCD"}[direction].ToCharArray();
                int correct=direction==0?hue:direction==1?form:id;
                int bound=FieldProbe(bird,key);
                var memory=bird.Mind.Language;var cues=view.SpeakingContext(bird);
                var scores=labels.Select(c=>Learned(bird,c).Use(bird,cues,memory)).ToArray();
                if(bound==20+id&&scores[correct]>.2&&scores[correct]-scores.Where((s,i)=>i!=correct).Max()>.12)trials[direction]++;
                else Console.WriteLine("    Kaçan deneme {0} · sınıf {1}/{2}, renk {3}, biçim {4}, puanlar {5}",
                    trial,bound,20+id,hue,form,String.Join(" ",scores.Select(x=>x.ToString("F3"))));
                if(seed!=bird.Seed||intention!=bird.Mind.Intention||action!=bird.Action)
                    throw new Exception("Görsel sınama motor durumuna yazdı");
                At(bird,bird.ObservationTime+1);CameraView(bird,new RoomItem[0]);
            }
            Console.WriteLine("    Yeni çevrelerde nesne→renk, nesne→biçim, renk→nesne, biçim→nesne · "+String.Join(", ",trials));
            Check(trials.All(n=>n==12)&&learned.SequenceEqual(bird.Mind.Language.Entries.SelectMany(w=>w.Concepts.Support)),
                "Dört yönde okuma, 48 karışık dizilimde ilk ölçümde başka özelliğe taşmıyor ve kelime bağlarını eğitmiyor");
        }
        static void MissingAndConflictingViews(Bird b){
            var lang=b.Mind.Language;var shape=Learned(b,'s').Concepts;
            var oldSupport=shape.Support.Skip(VisualMap.Shape).ToArray();double oldMass=shape.Exposure[3];
            var masked=Cutout(21,1,1);masked.Contour=null;
            PresentField(b,new[]{Cutout(20,0,0),masked},b.ObservationTime+35);
            Check(FieldProbe(b,"s")<0&&FieldProbe(b,"i")==20,
                "Rakibin okunamayan dış hattı biçim kanıtı sayılmıyor, güvenilir renk hâlâ seçilebiliyor");
            At(b,b.ObservationTime+1);CameraView(b,new RoomItem[0]);
            for(int i=0;i<9;i++)FieldTrial(b,new[]{Stimulus(20+i%3,1,0)},"s");
            Check(shape.Exposure[3]==oldMass&&shape.Support.Skip(VisualMap.Shape).SequenceEqual(oldSupport),
                "Dış hattın görünmediği karşılaşmalar biçim bağlantılarında silinme yaratmıyor");
            var label=Learned(b,'i').Concepts;
            int before;double gain=label.Tuning(lang.ContextFrequency,out before);
            for(int j=0;j<84;j++){
                FieldTrial(b,new[]{Cutout(30+j%4,1,j%3)},"i");
                FieldTrial(b,new[]{Cutout(35+j%4,0,j%3)},"j");
            }
            int after;double changed=label.Tuning(lang.ContextFrequency,out after);
            Check(before!=after&&gain>.2&&changed>.2&&before>=VisualMap.Hue&&after>=VisualMap.Hue&&
                label.Support[before]<.06*label.Support[after],"Ters yönde yeni deneyimler önceki renk bağını zayıflatıp yenisini güçlendiriyor");
        }
        static void ContourBoundaryChecks(){
            var baseline=Enumerable.Repeat(.4,Silhouette.Width).ToArray();
            var first=Cutout(20,0,0);var second=Cutout(20,0,0);
            var joint=Appearance.Joint(first.Attributes,second.Attributes);int cases=0;
            foreach(int axis in Enumerable.Range(0,Silhouette.Width))
            foreach(bool reverse in new[]{false,true})foreach(bool adapt in new[]{false,true}){
                Func<double,double[]> signal=d=>{var a=(double[])baseline.Clone();a[axis]+=d;return a;};
                foreach(string kind in new[]{"split","tie","outside","agree","novel","around"}){
                    var map=new VisualMap();
                    map.Contours.Add(new VisualUnit{Centre=signal(0),Visits=3});
                    if(kind!="outside"&&kind!="around")map.Contours.Add(new VisualUnit{Centre=signal(.04),Visits=3});
                    int before=map.Contours.Count;
                    double lo=.004,hi=.028;
                    if(kind=="tie")hi=.019;
                    if(kind=="outside"){lo=.022;hi=.034;}
                    if(kind=="agree")hi=.012;
                    if(kind=="novel"){lo=.084;hi=.092;}
                    if(kind=="around")lo=hi=.028;
                    first.Contour=signal(lo);second.Contour=signal(hi);
                    if(kind=="around"){
                        int across=(axis+1)%Silhouette.Width;
                        first.Contour[across]-=.011;second.Contour[across]+=.011;
                    }
                    var code=map.Encode(20,joint,reverse?second:first,reverse?first:second,adapt);
                    bool newShape=adapt&&kind=="novel";bool known=kind=="agree"||newShape;
                    if(!Silhouette.Agree(first.Contour,second.Contour)||VisualMap.HasBand(code,3)!=known||
                        known&&code[VisualMap.Shape+(newShape?before:0)]!=1||
                        map.Contours.Count!=before+(newShape?1:0)||
                        map.Contours.Sum(c=>c.Visits)!=3*before+(known&&adapt?1:0)||
                        adapt&&!VisualMap.HasBand(code,2))throw new Exception("Dış hat sınırında iki gözlem: "+kind+" / "+axis);
                    cases++;
                }
            }
            Check(cases==144,"144 çiftte kararsız dış hat prototipi değiştirmiyor, tutarlı tanıma, yeni biçim ve renk kanıtı korunuyor");
            var bird=Fresh();var codes=bird.Mind.Language.VisualCodes;
            codes.Contours.Add(new VisualUnit{Centre=(double[])baseline.Clone(),Visits=1});
            var neighbour=(double[])baseline.Clone();neighbour[0]+=.04;
            codes.Contours.Add(new VisualUnit{Centre=neighbour,Visits=1});
            first.Contour=(double[])baseline.Clone();first.Contour[0]+=.004;
            second.Contour=(double[])baseline.Clone();second.Contour[0]+=.028;
            At(bird,60);CameraView(bird,new[]{first});At(bird,61.25);CameraView(bird,new[]{second});
            Check(codes.Colours.Sum(c=>c.Visits)==1&&codes.Contours.All(c=>c.Visits==1),
                "Aynı karşılaşmada renk bir kez öğrenilirken iki ayrı biçime yakın ölçümler eski biçimleri güçlendirmiyor");
        }
        static D.Color HuePigment(int sector,double fraction,int contrast){
            int low=40,high=low+contrast,rising=low+(int)Math.Round(fraction*contrast),falling=high-(rising-low);
            var pigments=new[]{D.Color.FromArgb(high,rising,low),D.Color.FromArgb(falling,high,low),
                D.Color.FromArgb(low,high,rising),D.Color.FromArgb(low,falling,high),
                D.Color.FromArgb(rising,low,high),D.Color.FromArgb(high,low,falling)};
            return pigments[sector];
        }
        static RoomItem HuePatch(int sector,double fraction,int contrast){
            using(var bmp=new D.Bitmap(80,80)){
                var box=new D.Rectangle(10,10,60,60);
                using(var g=D.Graphics.FromImage(bmp))using(var brush=new D.SolidBrush(HuePigment(sector,fraction,contrast))){
                    g.Clear(D.Color.WhiteSmoke);g.FillRectangle(brush,box);
                }
                return RoomItem.MeasureBox(bmp,box,20,true);
            }
        }
        static void HueBoundaryChecks(){
            int cases=0;
            foreach(int sector in Enumerable.Range(0,Appearance.Hues))foreach(bool dimFirst in new[]{false,true})
            foreach(bool reversed in new[]{false,true})foreach(bool conflicting in new[]{false,true}){
                var first=HuePatch(sector,.16,dimFirst?50:150);
                var second=HuePatch(sector,conflicting?.38:.23,dimFirst?150:50);
                var bird=Fresh();var map=bird.Mind.Language.VisualCodes;
                if(conflicting)foreach(double p in new[]{.12,.44}){
                    var centre=new double[Appearance.Hues];centre[sector]=1-p;centre[(sector+1)%Appearance.Hues]=p;
                    map.Colours.Add(new VisualUnit{Centre=centre,Visits=2});
                }
                At(bird,100);CameraView(bird,new[]{reversed?second:first});
                At(bird,101);CameraView(bird,new[]{reversed?first:second});
                var example=bird.Attention.Language.Begin(bird,"oda").Example;
                if(example==null||map.Contours.Count!=1||VisualMap.HasBand(example.Code,2)==conflicting||
                    (conflicting?map.Colours.Count!=2||map.Colours.Any(c=>c.Visits!=2):map.Colours.Count!=1))
                    throw new Exception("İki renk ölçümünün görünür kanıtı: "+sector+" / "+conflicting);
                if(!conflicting){
                    int k=(sector+1)%Appearance.Hues;
                    double a=first.Attributes[k]/first.Attributes.Take(Appearance.Hues).Sum();
                    double b=second.Attributes[k]/second.Attributes.Take(Appearance.Hues).Sum();
                    if(!Near(map.Colours[0].Centre[k],.5*(a+b)))
                        throw new Exception("Yeni renk izi soluk görüntüye kaydı: "+sector);
                }
                cases++;
            }
            Check(cases==48,"48 iki kareli renk deneyiminde iki ayrı tona yakın ölçümler ayrılıyor, birlikte öğrenilen ton çekim sırası ve doygunlukla kaymıyor");
        }
        static void NewHuePairChecks(){
            int cases=0;
            using(var image=new D.Bitmap(180,100))using(var draw=D.Graphics.FromImage(image)){
                foreach(int sector in Enumerable.Range(0,Appearance.Hues))
                foreach(double shift in new[]{.20,.21,.24})foreach(bool reverse in new[]{false,true})
                foreach(bool swap in new[]{false,true})foreach(bool familiar in new[]{false,true})foreach(bool similar in new[]{false,true}){
                    var bird=Fresh();var bank=bird.Mind.Language.VisualCodes;
                    if(familiar){
                        var centre=new double[Appearance.Hues];
                        centre[sector]=.7;centre[(sector+1)%Appearance.Hues]=.3;
                        bank.Colours.Add(new VisualUnit{Centre=centre,Visits=2});
                    }
                    var moving=new D.Rectangle(swap?108:18,22,54,54);
                    var steady=new D.Rectangle(swap?18:108,22,54,54);
                    for(int i=0;i<2;i++){
                        double variant=(reverse?i==0:i==1)?shift:0;
                        draw.Clear(D.Color.WhiteSmoke);
                        using(var brush=new D.SolidBrush(HuePigment(sector,.2+variant,100)))draw.FillRectangle(brush,moving);
                        var neighbour=similar?HuePigment(sector,.3,100):HuePigment((sector+3)%Appearance.Hues,.2,100);
                        using(var brush=new D.SolidBrush(neighbour))draw.FillRectangle(brush,steady);
                        var pair=RoomItem.MeasureGroup(image,new BirdDetector.Proposal{Class=20,Bounds=moving,Partner=steady,Multiple=true});
                        At(bird,100+i);CameraView(bird,new[]{pair});
                    }
                    var probe=bird.Attention.Language.Begin(bird,"çift");
                    bool resolved=familiar||shift==.20;
                    if((probe.Comparison!=null)!=resolved||resolved&&probe.Comparison.Observation.Cell!=(similar?3:2)||
                        bank.Colours.Count!=(resolved&&!similar?2:1)||
                        bank.Colours.Sum(c=>c.Visits)!=(familiar?4:resolved?2:1)||
                        bank.Contours.Sum(c=>c.Visits)!=2)throw new Exception("Yeni çiftte değişken renk izi: "+sector+" / "+shift+" / "+familiar+" / "+similar+" / "+swap);
                    bird.Attention.Language.Discard(probe);
                    cases++;
                }
            }
            Check(cases==288,"288 iki nesneli sahnede yeni renk için iki ölçüm birbirini doğruluyor, komşunun rengi ve sırası eksik kanıtı tamamlamıyor");
        }
        static void ClearerSingleChecks(){
            int paths=0;
            using(var image=new D.Bitmap(230,140))using(var draw=D.Graphics.FromImage(image)){
                foreach(int sector in Enumerable.Range(0,Appearance.Hues))foreach(bool jump in new[]{false,true})
                foreach(bool firstUsed in new[]{false,true}){
                    var bird=Fresh();var scene=bird.Attention.Language;var bank=bird.Mind.Language.VisualCodes;
                    SpeechEpisode early=null;
                    for(int i=0;i<5;i++){
                        var box=new D.Rectangle(jump&&i>=2?136:32,28,54,54);
                        draw.Clear(D.Color.WhiteSmoke);
                        using(var ink=new D.SolidBrush(HuePigment(sector,i==0?.20:.43,100)))draw.FillRectangle(ink,box);
                        At(bird,100+i);CameraView(bird,new[]{RoomItem.MeasureBox(image,box,20,true)});
                        var episode=scene.Begin(bird,"görünüm");
                        if(i==1){
                            early=episode;
                            if(early.Field==null||early.Example==null||VisualMap.HasBand(early.Field.Items[20],2)||
                                firstUsed&&!early.Field.Consume())throw new Exception("İlk kısmi görüş oluşmadı");
                        }
                        if(i>=2){
                            if(bank.Colours.Sum(c=>c.Visits)!=(jump?0:1)||bank.Contours.Sum(c=>c.Visits)!=1||
                                VisualMap.HasBand(early.Example.Code,2)||VisualMap.HasBand(early.Field.Items[20],2))
                                throw new Exception("Netleşen renk yeni ölçüme yazılmadı veya önceki söze geri taşındı");
                            if(!jump&&(episode.Field==null||!VisualMap.HasBand(episode.Field.Items[20],2)||
                                episode.Field.Consume()!=(i==2&&!firstUsed)||early.Field.Consume()))
                                throw new Exception("Bir görüş renk netleşince ikinci bir sözcük örneği üretti");
                        }
                        if(episode!=early)scene.Discard(episode);
                    }
                    scene.Discard(early);paths++;
                }
            }
            Check(paths==24,"24 tek nesne dizisinde sonra netleşen renk, eski sözün görüntüsüne eklenmeden aynı karşılaşmada öğreniliyor");
        }
        static void DelayedSingleColour(){
            int paths=0;
            using(var image=new D.Bitmap(230,140))using(var draw=D.Graphics.FromImage(image)){
                foreach(int sector in Enumerable.Range(0,Appearance.Hues))foreach(bool jump in new[]{false,true})
                foreach(double offset in new[]{-.125,0,.125})foreach(bool slow in new[]{false,true}){
                    var bird=Fresh();var scene=bird.Attention.Language;
                    Action<double,double,double,bool> frame=(capture,delay,colour,shift)=>{
                        var box=new D.Rectangle(shift?136:32,28,54,54);
                        draw.Clear(D.Color.WhiteSmoke);
                        using(var ink=new D.SolidBrush(HuePigment(sector,colour,100)))draw.FillRectangle(ink,box);
                        At(bird,capture+delay);CameraView(bird,new[]{RoomItem.MeasureBox(image,box,20,true)},delay);
                    };
                    frame(98,0,.20,false);frame(99,0,.43,false);
                    At(bird,100);var early=scene.Begin(bird,"kenar");
                    var words=new System.Collections.Generic.List<HeardWord>{Symbol('x')};
                    if(!slow)scene.Recognized(bird,early,words);
                    frame(100+offset,.75,.43,jump);
                    At(bird,110);if(slow)scene.Recognized(bird,early,words);scene.Tick(bird);
                    var word=Learned(bird,'x');int expected=jump&&offset<=0?0:1;
                    if(word.Attributes.Mass!=expected||word.Concepts.Mass!=expected||word.Concepts.Exposure[2]!=0||
                        word.Concepts.Exposure[3]!=expected||word.Voice.Heard!=1)
                        throw new Exception("Sözden önceki şekil veya belirsiz renk kayboldu: "+sector+"/"+jump+"/"+offset+"/"+slow);
                    paths++;
                }
            }
            Check(paths==72,"72 gecikmeli görüntüde ilk söz yalnız önceden görülen biçime bağlanır, çelişkili konum eski sahneyi geri çeker");
        }
        static void ClearerSingleContours(){
            using(var image=new D.Bitmap(144,112))using(var draw=D.Graphics.FromImage(image)){
                var box=new D.Rectangle(42,24,54,54);
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.Crimson,box);
                for(int axis=0;axis<Silhouette.Width;axis++){
                    var bird=Fresh();var scene=bird.Attention.Language;var bank=bird.Mind.Language.VisualCodes;
                    Func<double,double[]> form=value=>{
                        var vector=Enumerable.Repeat(.4,Silhouette.Width).ToArray();vector[axis]=value;return vector;
                    };
                    foreach(double value in new[]{.38,.42})bank.Contours.Add(new VisualUnit{Centre=form(value),Visits=3});
                    SpeechEpisode early=null;
                    for(int i=0;i<5;i++){
                        var item=RoomItem.MeasureBox(image,box,20,true);item.Contour=form(i<2?.40:.415);
                        At(bird,100+i);CameraView(bird,new[]{item});
                        var probe=scene.Begin(bird,"kenar");
                        if(i==1)early=probe;
                        if(i>=1&&(probe.Field==null||VisualMap.HasBand(probe.Field.Items[20],3)!=(i>=3)||
                            early.Example==null||VisualMap.HasBand(early.Example.Code,3)||
                            bank.Contours.Sum(c=>c.Visits)!=(i>=3?7:6)||bank.Colours.Sum(c=>c.Visits)!=1))
                            throw new Exception("Tek nesnenin dış hattı iki bağımsız ölçüme uymadı: "+axis+" / "+i);
                        if(probe!=early)scene.Discard(probe);
                    }
                    scene.Discard(early);
                }
            }
            Check(true,"Altı dış hat kanalında iki ölçüm bilinen biçime yaklaştığında yalnız eksik biçim öğreniliyor");
        }
        static void ClearerPairChecks(){
            int paths=0;
            using(var image=new D.Bitmap(230,260))using(var draw=D.Graphics.FromImage(image)){
                foreach(int sector in Enumerable.Range(0,Appearance.Hues))foreach(bool both in new[]{false,true})
                foreach(bool swapOrder in new[]{false,true})foreach(bool interrupted in new[]{false,true}){
                    var bird=Fresh();var scene=bird.Attention.Language;var bank=bird.Mind.Language.VisualCodes;
                    SpeechEpisode early=null;
                    for(int i=0;i<6;i++){
                        var a=new D.Rectangle(42+(swapOrder?i%2*4:0),24,54,54);
                        var b=new D.Rectangle(44,150,54,54);
                        if(interrupted&&i>=2)a.Offset(90,0);
                        draw.Clear(D.Color.WhiteSmoke);
                        using(var brush=new D.SolidBrush(HuePigment(sector,i==0?.20:.43,100)))draw.FillRectangle(brush,a);
                        using(var brush=new D.SolidBrush(HuePigment((sector+3)%Appearance.Hues,both&&i==0?.20:.43,100)))draw.FillRectangle(brush,b);
                        var group=RoomItem.MeasureGroup(image,new BirdDetector.Proposal{Class=20,Bounds=a,Partner=b,Multiple=true});
                        At(bird,100+i);CameraView(bird,new[]{group});
                        var probe=scene.Begin(bird,"yeni kare");
                        if(i==1)early=probe;
                        if(i==2&&!interrupted){
                            if(probe.Comparison==null||probe.Comparison.Observation.Cell!=2||!probe.Comparison.Consume())
                                throw new Exception("Netleşen renk yeni karede doğrulanmadı");
                        }else if(probe.Comparison!=null)throw new Exception("Çifte yeniden veya erken kanıt yazıldı");
                        if(probe!=early)scene.Discard(probe);
                        if(i>0){
                            int colours=i==1||interrupted?(both?0:1):2;
                            if(early.Comparison!=null||bank.Colours.Sum(c=>c.Visits)!=colours||
                                bank.Contours.Sum(c=>c.Visits)!=2)throw new Exception("Bekleyen söze veya öğrenilmiş özelliğe ikinci kanıt yazıldı");
                        }
                    }
                    scene.Discard(early);paths++;
                }
            }
            Check(paths==48,"48 iki nesneli dizide sonradan netleşen renk yalnız kendi izini tamamlıyor, kopan konum ve önceki söz yeni ölçüm almıyor");
        }
        static void ClearerPairContours(){
            int paths=0;
            using(var image=new D.Bitmap(230,260))using(var draw=D.Graphics.FromImage(image)){
                var a=new D.Rectangle(42,24,54,54);var b=new D.Rectangle(44,150,54,54);
                var detector=new BirdDetector.Proposal{Class=20,Bounds=a,Partner=b,Multiple=true};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.Crimson,a);draw.FillRectangle(D.Brushes.ForestGreen,b);
                foreach(int axis in Enumerable.Range(0,Silhouette.Width))foreach(bool contradict in new[]{false,true}){
                    var bird=Fresh();var scene=bird.Attention.Language;var bank=bird.Mind.Language.VisualCodes;
                    // Set this one contour channel directly to probe either
                    // side of a known category boundary, keeping the pixels,
                    // retinal colours and both physical boxes unchanged.
                    Func<double,double[]> form=value=>{
                        var vector=Enumerable.Repeat(.4,Silhouette.Width).ToArray();vector[axis]=value;return vector;
                    };
                    foreach(double value in new[]{.38,.42,.55,.59})bank.Contours.Add(new VisualUnit{Centre=form(value),Visits=3});
                    for(int i=0;i<5;i++){
                        var group=RoomItem.MeasureGroup(image,detector);
                        group.Twins[0].Contour=form(i<2?.40:.415);
                        group.Twins[1].Contour=form(contradict&&i>=2?.57:.55);
                        At(bird,100+i);CameraView(bird,new[]{group});
                        var probe=scene.Begin(bird,"yüzey");
                        if((probe.Comparison!=null)!=(i>=3&&!contradict)||
                            probe.Comparison!=null&&probe.Comparison.Observation.Cell!=0||
                            bank.Colours.Sum(c=>c.Visits)!=(i==0?0:2)||
                            bank.Contours.Sum(c=>c.Visits)!=12+(i>0?1:0)+(i>=3&&!contradict?1:0))
                            throw new Exception("Biçim netleşirken önceki çiftle uyuşmayan ölçüm: "+axis+" / "+i);
                        scene.Discard(probe);
                    }
                    paths++;
                }
            }
            Check(paths==12,"12 çiftte belirsiz dış hat iki açık ölçümle öğreniliyor, öteki üyenin bilinen biçimi kaybolduğunda çifte ek kanıt yazılmıyor");
        }
        static void SimultaneousContours(){
            int paths=0;
            using(var image=new D.Bitmap(230,260))using(var draw=D.Graphics.FromImage(image)){
                var a=new D.Rectangle(42,24,54,54);var b=new D.Rectangle(44,150,54,54);
                var detector=new BirdDetector.Proposal{Class=20,Bounds=a,Partner=b,Multiple=true};
                draw.Clear(D.Color.WhiteSmoke);draw.FillRectangle(D.Brushes.Crimson,a);draw.FillRectangle(D.Brushes.ForestGreen,b);
                foreach(int axis in Enumerable.Range(0,Silhouette.Width))foreach(bool swapped in new[]{false,true})
                foreach(bool sameClass in new[]{false,true})foreach(bool rival in new[]{false,true}){
                    var bird=Fresh();var bank=bird.Mind.Language.VisualCodes;
                    Func<double,double[]> form=value=>{
                        var vector=Enumerable.Repeat(.4,Silhouette.Width).ToArray();vector[axis]=value;return vector;
                    };
                    bank.Contours.Add(new VisualUnit{Centre=form(rival?.38:.40),Visits=rival?1:32});
                    if(rival)bank.Contours.Add(new VisualUnit{Centre=form(.42),Visits=1});
                    var first=form(rival?.395:.38);var second=form(rival?.399:.41);
                    for(int i=0;i<2;i++){
                        var group=RoomItem.MeasureGroup(image,detector);
                        var items=sameClass?new[]{group}:new[]{RoomItem.MeasureBox(image,a,20,true),RoomItem.MeasureBox(image,b,21,true)};
                        var members=sameClass?group.Twins:items;
                        members[0].Contour=swapped?second:first;members[1].Contour=swapped?first:second;
                        At(bird,100+i);CameraView(bird,items);
                    }
                    double expected=rival?.3875:.395+.005*Math.Pow(23.0/24,2);
                    if(bank.Contours.Count!=(rival?2:1)||bank.Contours[0].Visits!=(rival?2:34)||
                        rival&&bank.Contours[1].Visits!=1||Math.Abs(bank.Contours[0].Centre[axis]-expected)>1e-12)
                        throw new Exception("Eşzamanlı biçimlerin öğrenimi tarama sırasına bağlı: "+axis+" / "+sameClass+" / "+swapped+" / "+rival);
                    var probe=bird.Attention.Language.Begin(bird,"yüzey");
                    if((probe.Comparison!=null)==rival||!sameClass&&
                        (probe.Field==null||!VisualMap.HasBand(probe.Field.Items[swapped?21:20],3)||
                         VisualMap.HasBand(probe.Field.Items[swapped?20:21],3)==rival))
                        throw new Exception("Aynı karedeki diğer yüzey belirsiz dış hat için kanıt sağladı");
                    bird.Attention.Language.Discard(probe);
                    paths++;
                }
            }
            Check(paths==48,"48 çift görünümde tanıdık biçimin merkezi ve belirsiz üyenin kanıtı tarama sırasından bağımsız");
        }
        static void VisualConceptChecks(string folder){
            HueAlternationChecks(folder);
            PartialCueChecks();
            GlanceEvidenceChecks();
            SimultaneousContours();
            ClearerPairChecks();
            ClearerSingleChecks();
            ClearerSingleContours();
            DelayedSingleColour();
            ClearerPairContours();
            NewHuePairChecks();
            HueBoundaryChecks();
            ContourBoundaryChecks();
            PairLearningChecks(System.IO.Path.Combine(folder,"ikili"));
            VisualMentionChecks();
            SceneDriftChecks(folder);
            PartialFieldChecks(folder);
            var circle=Cutout(20,0,0);var square=Cutout(21,0,1);var triangle=Cutout(22,0,2);
            var mute=Fresh();
            Check(circle.Contour!=null&&square.Contour!=null&&triangle.Contour!=null&&
                circle.Attributes.Skip(Appearance.Hues).SequenceEqual(square.Attributes.Skip(Appearance.Hues)),
                "Aynı kutuya sığan üç farklı dış hat en-boy oranından bağımsız ölçülüyor");
            var scene=new[]{circle,square,triangle};var model=mute.Mind.Language;
            At(mute,60);CameraView(mute,scene);
            Check(model.VisualCodes.Contours.Count==0,"Tek görüntüden kalıcı görsel temsil kurulmadı");
            At(mute,61.25);CameraView(mute,scene);
            Check(model.VisualCodes.Colours.Count==1&&model.VisualCodes.Contours.Count==3&&model.Entries.Count==0,
                "Söz duyulmadan ortak renk ve üç farklı dış hat deneyimden ayrışıyor");
            for(int i=1;i<=25;i++){At(mute,61.25+i);CameraView(mute,scene);}
            Check(model.VisualCodes.Contours.All(u=>u.Visits==1)&&model.ContextFrequency.Mass==0,
                "Sürekli görüntü prototipi tekrar eğitmiyor ve kendiliğinden kelime üretmiyor");
            FieldTrial(mute,new[]{Cutout(20,0,1,104,45)},"");
            Check(model.VisualCodes.Contours.Count==3&&model.VisualCodes.Contours[1].Visits==2,
                "Aynı dış hat büyüdüğünde ve döndüğünde önceki temsil yeniden kullanılıyor");
            var changing=Fresh();
            At(changing,60);CameraView(changing,new[]{circle});
            var substitute=new[]{Cutout(20,0,1)};
            At(changing,61.25);CameraView(changing,substitute);
            bool held=changing.Mind.Language.VisualCodes.Contours.Count==0;
            At(changing,62.5);CameraView(changing,substitute);
            var recovered=changing.Mind.Language.VisualCodes.Contours;
            Check(held&&recovered.Count==1&&recovered[0].Visits==1&&recovered[0].Centre.SequenceEqual(square.Contour),
                "Aynı sınıftaki kayan görüntü iki farklı biçimi karıştırmıyor, ilk kararlı çift tek kez öğreniliyor");
            using(var empty=new D.Bitmap(100,100)){
                Check(Silhouette.Measure(empty,new D.Rectangle(15,15,70,70))==null&&
                    Silhouette.Measure(empty,new D.Rectangle(0,0,75,75))==null,
                    "Sınırı görünmeyen veya kesik nesneye dış hat uydurulmuyor");
            }
            var bird=MixedLearning(false,false);var mem=bird.Mind.Language;
            var dense=MixedLearning(false,true);var other=dense.Mind.Language;
            Check(mem.VisualBackground.Mass==0&&mem.ContextFrequency.Mass>20&&
                mem.Entries.All(w=>w.Concepts.Support.SequenceEqual(Learned(dense,w.Key[0]).Concepts.Support))&&
                mem.VisualCodes.Contours.SelectMany(u=>u.Centre).SequenceEqual(other.VisualCodes.Contours.SelectMany(u=>u.Centre)),
                "Yalnız çok nesneli karşılaşmalardan öğrenme, sözcük tekrarından ve 12 ek kareden bağımsız");
            var items=new[]{Cutout(20,0,0,68),Cutout(21,1,1),Cutout(22,2,2),Cutout(23,1,2),
                Cutout(52,2,1),Cutout(53,1,1),Cutout(54,2,2)};
            PresentField(bird,items,bird.ObservationTime+35);
            var seed=bird.Seed;var act=bird.Action;var intent=bird.Mind.Intention;
            double evidence=mem.ContextFrequency.Mass;
            int target=FieldProbe(bird,"A");double colour=Association(bird,'i'),shape=Association(bird,'s');
            Console.WriteLine("    Yedi nesnede yeni birleşim · hedef {0}, renk {1:F3}/{2:F3}, biçim {3:F3}/{4:F3}",
                target,colour,Association(bird,'j'),shape,Association(bird,'t'));
            Check(target==20&&colour>.22&&shape>.22&&Association(bird,'j')==0&&Association(bird,'t')==0,
                "Yedi nesnede ilk kez görülen birleşimin iki ayrı özelliği öğrenilen nesne izinden okunuyor");
            Check(FieldProbe(bird,"i")==20&&Association(bird,'A')>.25&&Association(bird,'B')==0&&
                FieldProbe(bird,"s")==20&&Association(bird,'A')>.25&&Association(bird,'C')==0,
                "Renkten ve dış hattan aynı nesneye ters yönde genelleme yapılabiliyor");
            Check(FieldProbe(bird,"zz")<0&&FieldProbe(bird,"it")<0&&FieldProbe(bird,"jj")<0&&
                FieldProbe(bird,"A")==20&&seed==bird.Seed&&act==bird.Action&&intent==bird.Mind.Intention&&mem.ContextFrequency.Mass==evidence,
                "Dolgu sözü, çelişki ve eşit adaylar hedef üretmiyor, sınama eylem seçimini ve öğrenmeyi değiştirmiyor");
            var reversed=MixedLearning(true,false);PresentField(reversed,items.Reverse().ToArray(),reversed.ObservationTime+35);
            Check(FieldProbe(reversed,"k")==20&&Association(reversed,'i')==0&&Association(reversed,'k')>.22,
                "Akustik eşleşmeler ters yaşandığında aynı görüntünün çağrıştırdığı ses de değişiyor");
            var store=new Store(folder);store.Save(bird);var copy=Store.Read(store.FileName);
            PresentField(copy,items.Reverse().ToArray(),copy.ObservationTime+35);
            Check(FieldProbe(copy,"A")==20&&Near(Association(copy,'s'),shape)&&Near(Association(copy,'i'),colour),
                "Öğrenilen renk, nesne ve dış hat bağları yeniden açılış ve konum sırası değişiminden sonra korunuyor");
            VariedFields(copy);
            MissingAndConflictingViews(dense);
            var duplicate=Fresh();var dv=duplicate.Attention.Language;
            PresentField(duplicate,new[]{circle,square},40);
            var one=dv.Begin(duplicate,"a");var two=dv.Begin(duplicate,"b");
            dv.Recognized(duplicate,two,new List<HeardWord>{Symbol('b')});
            dv.Recognized(duplicate,one,new List<HeardWord>{Symbol('a')});
            At(duplicate,50);dv.Tick(duplicate);
            Check(Learned(duplicate,'a').Concepts.Mass==1&&Learned(duplicate,'b').Concepts.Mass==0&&
                duplicate.Mind.Language.ContextFrequency.Mass==1,"Ters zamanda çözülen iki konuşma aynı karşılaşmayı ikinci kez yazamıyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Concepts").Remove();xml.Descendants("VisualCodes").Remove();
            xml.Save(store.FileName);var old=Store.Read(store.FileName);
            Check(old.Mind.Language.Entries.Count==mem.Entries.Count&&old.Mind.Language.VisualCodes.Colours.Count==0&&
                old.Mind.Language.ContextFrequency.Mass==0,"Yeni alanlar olmadan eski hafıza, yeni görsel kanıt eklenmeden açılıyor");
            var prior=AttributeStudy(4,false);store.Save(prior);xml=XDocument.Load(store.FileName);
            xml.Descendants("Concepts").Remove();xml.Descendants("VisualCodes").Remove();xml.Save(store.FileName);
            prior=Store.Read(store.FileName);PresentField(prior,new[]{Stimulus(55,0,-1),Stimulus(56,0,1),Stimulus(57,1,-1)},1500);
            Check(FieldProbe(prior,"xp")==55,"Önceki sürümün renk ve oran bağları yeni deneyim birikene kadar birlikte kullanılabiliyor");
            copy.Mind.Language.VisualCodes.Contours[0].Centre[0]=Double.NaN;
            Check(!copy.Mind.Language.Valid(copy.ObservationTime),"Geçersiz prototip kayda kabul edilmiyor");
            Learned(bird,'s').Concepts.Balance[0]=Double.NaN;
            Check(!mem.Valid(bird.ObservationTime),"Bozuk görsel bağ belleğe alınmıyor");
        }
    }
}
