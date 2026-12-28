using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird ConjunctionHistory(bool outline,string condition="",bool dense=false){
            var b=Fresh();
            Func<int,int,int,RoomItem> build=(id,c,f)=>outline?Cutout(id,c,f):Stimulus(id,c,f-1);
            for(int i=0;i<24;i++){
                int k=condition=="fixed"?20:20+i%5,other=35+i%7;
                int c=condition=="two"?1:1+i%2,f=condition=="two"?1:1+(i/2)%2;
                var previous=new[]{build(k,0,f),build(other,c,0)};
                var current=new[]{build(k,0,0),build(other,c,f)};
                if(condition=="hidden")MaskCue(previous[0],1);
                if(condition=="always")previous=current;
                if(i%2==0)Array.Reverse(previous);
                if(i%3==0)Array.Reverse(current);
                FieldTrial(b,previous,condition=="shared"?"xz":"yz",dense);
                if(condition=="reset")b.Attention.Language.NewCameraSeries(b.ObservationTime);
                if(condition=="stale")At(b,b.ObservationTime+130);
                FieldTrial(b,current,dense?"xzxzxz":"xz",dense);
            }
            return b;
        }
        static void JointEvidenceChecks(){
            int recognized=0,isolated=0,unchanged=0;
            foreach(bool outline in new[]{false,true}){
                var b=ConjunctionHistory(outline);
                var word=Learned(b,'x');var memory=b.Mind.Language;
                var quiet=new double[LanguageMemory.Dimensions];
                int hue,form;double gain=word.Concepts.JointTuning(out hue,out form);
                var links=word.Concepts.Support.ToArray();
                var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;var goal=b.Target;
                Func<int,int,int,RoomItem> build=(id,c,s)=>outline?Cutout(id,c,s):Stimulus(id,c,s-1);
                foreach(bool reversed in new[]{false,true})for(int mode=0;mode<6;mode++){
                    var target=build(61,0,0);var colour=build(62,0,1);var formOnly=build(63,1,0);
                    var items=mode==0?new[]{target}:mode==1?new[]{colour,formOnly}:
                        mode==2?new[]{target,colour,formOnly}:mode==3?new[]{target,build(64,0,0)}:
                        mode==4?new[]{MaskCue(target,1),colour}:new[]{formOnly};
                    if(reversed)Array.Reverse(items);
                    PresentField(b,items,b.ObservationTime+35);
                    double score=Association(b,'x');
                    bool present=mode==0||mode==2||mode==3;
                    if(present&&gain>.6&&Near(score,gain))recognized++;
                    if(!present&&score==0)isolated++;
                    // The view can support the word even when two carriers
                    // make it impossible to identify a unique referent.
                    double access=word.Access(b,b.ObservationTime);
                    if(!Near(word.Use(b,quiet,memory),score*access)||
                       FieldProbe(b,"x")!=(mode==2?61:-1)||!Near(Association(b,'x'),score))
                        throw new Exception("Birleşik görsel kanıtı okuma · "+outline+" / "+mode);
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
                    if(Association(b,'x')==0&&Near(word.Concepts.JointTuning(out hue,out form),gain)&&
                        links.SequenceEqual(word.Concepts.Support)&&seed==b.Seed&&goal==b.Target&&
                        decision==b.Action&&intent==b.Mind.Intention)unchanged++;
                }
            }
            Check(recognized==12&&isolated==12,
                "Öğrenilen renk ve biçim aynı nesnede sözcüğe kanıt sağlıyor, iki ayrı nesne veya eksik renk yetmiyor");
            Check(unchanged==24,"Görsel desteği okumak birleşim bağını, eylemi veya hedefi değiştirmiyor, erişim etkisi bir kez uygulanıyor");

            var bird=ConjunctionHistory(true);var view=bird.Attention.Language;
            var map=bird.Mind.Language.VisualCodes;
            int disputed=0,restored=0,continued=0;
            foreach(bool twins in new[]{false,true})foreach(bool contour in new[]{false,true})
            foreach(bool reverse in new[]{true,false}){
                Func<bool,bool,RoomItem[]> field=(changed,swap)=>{
                    var a=Cutout(61,changed||contour?0:1,changed||!contour?0:1);
                    var b=Cutout(twins?61:62,1,1);
                    a.X=-.61;b.X=.61;
                    var members=swap?new[]{b,a}:new[]{a,b};
                    return twins?new[]{new RoomItem{Class=61,Twins=members}}:members;
                };
                PresentField(bird,field(false,reverse),bird.ObservationTime+35);
                double t=bird.ObservationTime;
                var visits=map.Colours.Concat(map.Contours).Select(v=>v.Visits).ToArray();
                for(int i=1;i<=9;i++){
                    var next=field(true,reverse^(i%2==0));
                    At(bird,t+i*1.25);CameraView(bird,next);
                    for(int j=0;j<12;j++)CameraView(bird,next);
                    double score=Association(bird,'x');
                    if(i<=3&&score==0)disputed++;
                    if(i>=4&&score>.6)restored++;
                }
                if(visits.SequenceEqual(map.Colours.Concat(map.Contours).Select(v=>v.Visits)))continued++;
                view.NewCameraSeries(bird.ObservationTime);
                if(Association(bird,'x')!=0)throw new Exception("Kamera değişince eski birleşim kaldı");
            }
            Check(disputed==24&&restored==48,"Renk veya dış hat değişince aynı karedeki tekrarlar birleşimi doğrulamıyor, bağımsız görüntüler desteği geri getiriyor");
            Check(continued==8,"Aynı sınıftaki iki nesne yerlerine göre izleniyor, karşılaştırma süresi dolunca görsel okuma yeni öğrenme sayılmıyor");

            int paired=0;
            foreach(bool reversed in new[]{true,false})for(int mode=0;mode<5;mode++){
                var a=Cutout(61,0,mode==0?1:0);var b=Cutout(61,mode==4?0:1,0);
                if(mode==2)MaskCue(a,1);
                if(mode!=1){a.X=-.61;b.X=.61;}
                var members=reversed?new[]{b,a}:new[]{a,b};
                var pair=new RoomItem{Class=61,Twins=members};
                PresentField(bird,new[]{pair},bird.ObservationTime+35);
                double score=Association(bird,'x');
                if((mode>=3?score>.6:score==0)&&view.BoundKind(bird.ObservationTime)==-1)paired++;
                At(bird,bird.ObservationTime+1.25);CameraView(bird,new[]{pair.WithUnresolvedField()});
                if(Association(bird,'x')!=0)throw new Exception("Örtülen nesnede eski çift okundu");
                view.NewCameraSeries(bird.ObservationTime);
            }
            Check(paired==10,"Aynı sınıftaki iki yüzeyde parçalar birleştirilmiyor, tam eşleşmeler tek bir hedef seçmiyor");
        }

        static void VisualConjunctionChecks(string dir){
            JointEvidenceChecks();
            VisualHistoryClockChecks();
            VisualAgreementChecks(dir);
            PartialLayoutChecks(dir);
            int a,c;var b=ConjunctionHistory(true);
            var word=Learned(b,'x').Concepts;
            double gain=word.JointTuning(out a,out c);
            var target=word.Conjunctions.Single(x=>x.Hue==a&&x.Form==c);
            int channel,other;
            Check(gain>.6&&a>=VisualMap.Hue&&c>=VisualMap.Shape&&
                word.Tuning(b.Mind.Language.ContextFrequency,b.Mind.Language.VisualCodes,out channel,out other)<.16&&
                Learned(b,'z').Concepts.JointTuning(out channel,out other)==0,
                "Tek başına renk ve dış hat ayırt etmezken aynı nesnedeki birleşim bir sözcüğe kanıt sağlıyor");
            var dense=Learned(ConjunctionHistory(true,"",true),'x').Concepts;
            var repeated=dense.Conjunctions.Single(x=>x.Hue==a&&x.Form==c);
            Check(Near(target.Joined,repeated.Joined)&&Near(target.Balance,repeated.Balance)&&
                Near(target.Contrast,repeated.Contrast)&&Near(gain,dense.JointTuning(out channel,out other)),
                "Ek kamera kareleri ve yinelenen sözcükler birleşime ikinci oy vermiyor");
            int controls=0;
            foreach(var reason in new[]{"always","shared","fixed","hidden","stale","two","reset"}){
                var test=ConjunctionHistory(false,reason);
                if(Learned(test,'x').Concepts.JointTuning(out channel,out other)==0&&
                    test.Mind.Language.Valid(test.ObservationTime))controls++;
            }
            Check(controls==7,"Birlikte değişen iki aday, tek taşıyıcı, ortak söz, örtülü, eski veya kesintili karşılaştırma genellenmiyor");
            var store=new Store(Path.Combine(dir,"birlesim"));store.Save(b);
            var saved=Store.Read(store.FileName);var restored=Learned(saved,'x').Concepts;
            Check(Near(gain,restored.JointTuning(out channel,out other))&&channel==a&&other==c,
                "Birleşim bağı renk ve dış hat belleğiyle birlikte geri geliyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Conjunctions").Remove();
            string path=store.FileName+".old";xml.Save(path);
            var legacy=Learned(Store.Read(path),'x').Concepts;
            Check(legacy.JointTuning(out channel,out other)==0&&legacy.Support.SequenceEqual(word.Support),
                "Eski kayıttaki ayrı özelliklere uydurma birleşim eklenmiyor");
            var item=restored.Conjunctions[0];var map=saved.Mind.Language.VisualCodes;
            restored.Conjunctions.Add(item);bool bad=!restored.Valid(map);
            restored.Conjunctions.RemoveAt(restored.Conjunctions.Count-1);
            int previous=item.Hue;item.Hue=VisualMap.Width;bad&=!restored.Valid(map);item.Hue=previous;
            item.Contrast=item.Joined+1;bad&=!restored.Valid(map);item.Contrast=double.NaN;
            Check(bad&&!restored.Valid(map),"Yinelenen, ölçülemeyen ve eksik kanıtı aşan birleşimler reddediliyor");

            var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
            double contrast=target.Contrast;int correct=0,withheld=0;
            for(int mask=0;mask<64;mask++){
                var field=new[]{MaskCue(Cutout(61,0,0,72),mask&3),MaskCue(Cutout(62,0,1,80),(mask>>2)&3),
                    MaskCue(Cutout(63,1,0,88),(mask>>4)&3)};
                if(mask%3==0)Array.Reverse(field);
                PresentField(b,field,b.ObservationTime+35);
                bool unique=(mask&3)==0&&(mask&8)==0&&(mask&16)==0;
                int response=FieldProbe(b,"x");
                if(unique&&response==61)correct++;
                if(!unique&&response==-1)withheld++;
                At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
            }
            Check(correct==4&&withheld==60&&target.Contrast==contrast&&b.Seed==seed&&
                decision==b.Action&&intent==b.Mind.Intention,
                "64 yeni görünümde okunamayan rakipler ve eksik hedefler ayrılıyor, çıkarım belleği eğitmiyor");
            var aspect=ConjunctionHistory(false);
            var shape=Learned(aspect,'x').Concepts;
            var scene=new[]{Stimulus(61,0,-1),Stimulus(62,0,1),Stimulus(63,1,-1)};
            PresentField(aspect,scene,aspect.ObservationTime+35);
            bool good=FieldProbe(aspect,"xx")==61&&FieldProbe(aspect,"z")==-1;
            At(aspect,aspect.ObservationTime+2);CameraView(aspect,new RoomItem[0]);
            foreach(bool duplicate in new[]{true,false}){
                var items=duplicate?scene.Concat(new[]{Stimulus(64,0,-1)}).ToArray():scene.Skip(1).ToArray();
                PresentField(aspect,items,aspect.ObservationTime+35);
                good&=FieldProbe(aspect,"x")==-1;
                At(aspect,aspect.ObservationTime+2);CameraView(aspect,new RoomItem[0]);
            }
            Check(good,"Renk ile en-boy oranı yeni sınıfa taşınıyor, iki eşit aday ve iki ayrı nesne birleşmiyor");
            for(int i=0;i<24;i++){
                FieldTrial(aspect,new[]{Stimulus(23+i%4,0,1),Stimulus(35+i%4,1,-1)},"x");
                if(i==0)good&=shape.JointTuning(out channel,out other)>.16;
            }
            Check(good&&shape.JointTuning(out channel,out other)==0,
                "Tek karşı örnek eski yorumu silmiyor, kalıcı ayrışma güveni geri çekiyor");
        }
    }
}
