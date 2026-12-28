using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird PartialHistory(bool outline,bool hideHue,string condition="",bool dense=false){
            Func<int,int,int,RoomItem> build=(id,c,f)=>outline?Cutout(id,c,f):Stimulus(id,c,f-1);
            var b=Fresh();
            for(int i=0;i<24;i++){
                int k=20+i%6,s=35+i%7,t=45+i%5;
                bool fixedPair=condition=="tie"||condition=="masked";
                int c=fixedPair?1:1+i%2,f=fixedPair?1:1+(i/2)%2;
                Func<bool,RoomItem> rival=after=>{
                    bool conflict=condition==(after?"after":"before");
                    var item=build(t,conflict?0:c,conflict?0:f);
                    if(hideHue||condition=="blank")MaskCue(item,1);
                    if(!hideHue||condition=="blank"){
                        item.Contour=null;
                        Array.Clear(item.Attributes,Appearance.Hues,3);
                    }
                    return item;
                };
                var previous=new[]{build(k,0,f),build(s,c,0),rival(false)};
                var current=new[]{build(k,0,0),build(s,c,f),rival(true)};
                if(condition=="masked"){
                    previous[2]=build(t,2,2);
                    current[2]=build(t,2,2);
                    if(i%2==0){
                        if(hideHue)MaskCue(current[1],1);
                        else{
                            current[1].Contour=null;
                            Array.Clear(current[1].Attributes,Appearance.Hues,3);
                        }
                    }
                }
                if(i%2==0)Array.Reverse(previous);
                if(i%3==0)Array.Reverse(current);
                FieldTrial(b,previous,"yz",dense);
                FieldTrial(b,current,dense?"xzxzxz":"xz",dense);
            }
            return b;
        }
        static RoomItem RivalItem(bool outline,int id,double tone,int form,int offset){
            var item=ShadeItem(id,tone,form,offset);
            if(outline)item.Contour=Cutout(id,0,form).Contour;
            return item;
        }
        static Bird RivalHistory(bool outline,string mode,bool dense){
            var b=Fresh();
            Func<int,double,int,int,RoomItem> build=(id,tone,form,offset)=>RivalItem(outline,id,tone,form,offset);
            foreach(int side in new[]{3,0})foreach(double tone in new[]{.34,.66})
                FieldTrial(b,new[]{build(52,tone,2,side)},"w",dense);
            for(int i=0;i<24;i++){
                int k=20+i%6,s=35+i%7,t=45+i%5,f=1+(i/2)%2,away=1+i%2;
                Func<bool,RoomItem> rival=after=>build(t,mode=="hidden"?-1:.5,0,
                    mode=="both"||mode==(after?"after":"before")?0:3);
                var previous=new[]{build(k,.34,f,0),build(s,.5,0,away),rival(false)};
                var current=new[]{build(k,.34,0,0),build(s,.5,f,away),rival(true)};
                if(i%2==0)Array.Reverse(previous);
                if(i%3==0)Array.Reverse(current);
                FieldTrial(b,previous,"yz",dense);
                FieldTrial(b,current,dense?"xzxzxz":"xz",dense);
            }
            return b;
        }
        static void RivalLayoutChecks(string dir){
            int matches=0,withheld=0,h,f;
            foreach(bool outline in new[]{true,false}){
                var b=RivalHistory(outline,"",false);
                var links=Learned(b,'x').Concepts;
                double gain=links.JointTuning(out h,out f);
                var dense=Learned(RivalHistory(outline,"",true),'x').Concepts;
                var store=new Store(Path.Combine(dir,"ton-rakibi-"+outline));
                store.Save(b);var copy=Store.Read(store.FileName);
                var saved=Learned(copy,'x').Concepts;
                var items=new[]{RivalItem(outline,61,.34,0,0),RivalItem(outline,62,.34,1,0),RivalItem(outline,63,.5,0,3)};
                PresentField(copy,items,copy.ObservationTime+35);
                if(gain>.6&&Near(gain,dense.JointTuning(out h,out f))&&Near(gain,saved.JointTuning(out h,out f))&&
                   saved.Conjunctions.All(p=>p.Owner<45||p.Owner>=50)&&FieldProbe(copy,"x")==61&&FieldProbe(copy,"z")==-1&&
                   copy.Mind.Language.Valid(copy.ObservationTime))matches++;
                foreach(string side in new[]{"before","after","both","hidden"}){
                    var control=RivalHistory(outline,side,false);
                    var uncertain=Learned(control,'x').Concepts;
                    if(uncertain.JointTuning(out h,out f)==0&&uncertain.Conjunctions.Any(p=>p.Uncertain>0)&&
                        control.Mind.Language.Valid(control.ObservationTime))withheld++;
                }
            }
            Check(matches==2,"Ayrık ara ton, renk ile şeklin aynı nesnede öğrenilmesini engellemiyor ve aktarım kayıtla korunuyor");
            Check(withheld==8,"Önceki veya yeni sahnede örtüşen tonlar ve kayıp renk, birleşim kanıtı sağlamıyor");

            var first=Fresh();
            foreach(double tone in new[]{.34,.66})FieldTrial(first,new[]{ShadeItem(21,tone,0,3)},"w");
            PresentField(first,new[]{ShadeItem(61,.5,0,1),ShadeItem(62,.5,0,3)},first.ObservationTime+35);
            var view=first.Attention.Language;var turn=view.Begin(first,"ilk");
            var field=turn.Field;
            Check(field.Options(62)==3&&field.Evidence[61][VisualMap.Hue+2]==1&&
                field.Layout.Unresolved(FeatureLayout.Key(VisualMap.Hue+2,VisualMap.Aspect)),
                "Aynı karede ilk kez oluşan renk birimi önceki ton seçenekleriyle dışlanmıyor");
            view.Discard(turn);
        }
        static void PartialLayoutChecks(string dir){
            HiddenSplitChecks(dir);
            RivalLayoutChecks(dir);
            int matches=0,withheld=0,consistent=0,masked=0,first,second;
            foreach(bool outline in new[]{true,false})foreach(bool hideHue in new[]{true,false}){
                var b=PartialHistory(outline,hideHue);
                var word=Learned(b,'x').Concepts;
                var pairs=word.Conjunctions;
                double gain=word.JointTuning(out first,out second);
                var dense=Learned(PartialHistory(outline,hideHue,"",true),'x').Concepts;
                if(pairs!=null&&dense.Conjunctions!=null&&Near(gain,dense.JointTuning(out first,out second))&&
                    pairs.Count==dense.Conjunctions.Count&&pairs.All(p=>dense.Conjunctions.Any(q=>
                    p.Key==q.Key&&Near(p.Contrast,q.Contrast)&&Near(p.Joined,q.Joined)&&
                    Near(p.Uncertain,q.Uncertain)&&Near(p.Balance,q.Balance))))consistent++;
                var field=outline?new[]{Cutout(61,0,0,72),Cutout(62,0,1,80),Cutout(63,1,0,88)}:
                    new[]{Stimulus(61,0,-1),Stimulus(62,0,0),Stimulus(63,1,-1)};
                var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                PresentField(b,field,b.ObservationTime+35);
                if(gain>.6&&FieldProbe(b,"x")==61&&FieldProbe(b,"z")==-1&&
                    b.Mind.Language.Valid(b.ObservationTime)&&seed==b.Seed&&decision==b.Action&&intent==b.Mind.Intention)matches++;
                foreach(string reason in new[]{"before","after","blank","tie"}){
                    var control=PartialHistory(outline,hideHue,reason);
                    var links=Learned(control,'x').Concepts;
                    if(links.JointTuning(out first,out second)==0&&control.Mind.Language.Valid(control.ObservationTime))withheld++;
                }
                var tied=Learned(PartialHistory(outline,hideHue,"masked"),'x').Concepts;
                if(tied.JointTuning(out first,out second)==0&&tied.Conjunctions.Any(p=>
                    p.Contrast>0&&p.Uncertain>0&&p.Joined<tied.Mass))masked++;
            }
            Check(matches==4,"Üçüncü nesnenin görünen özelliği rakip olmasını dışlıyorsa birleşim yeni sınıfa taşınıyor");
            Check(withheld==16,"Önceki veya sonraki olası rakip, tümü örtülü nesne ve eşdeğer iki açıklama ayrışmıyor");
            Check(consistent==4,"Fazladan kareler ve sözcük tekrarları eksik görünümlerin ağırlığını değiştirmiyor");
            Check(masked==4,"Eşdeğer iki birleşimden yalnız birini aralıklı örtmek sözcüğün anlamını belirlemiyor");

            var bird=PartialHistory(true,true,"tie");
            var store=new Store(Path.Combine(dir,"kismi-birlesim"));store.Save(bird);
            var restored=Store.Read(store.FileName);
            var saved=Learned(restored,'x').Concepts;
            var doubtful=saved.Conjunctions.Single(p=>p.Uncertain>0);
            var certain=saved.Conjunctions.Single(p=>p.Contrast>0);
            Check(doubtful.Owner==0&&doubtful.Contrast==0&&doubtful.Joined==0&&Near(doubtful.Uncertain,certain.Contrast)&&
                saved.JointTuning(out first,out second)==0,"Görünmeyen rakip saklama ve yükleme sonrasında da diğer açıklamayı tek başına geçerli kılmıyor");
            var map=restored.Mind.Language.VisualCodes;
            doubtful.Uncertain=double.NaN;bool bad=!saved.Valid(map);
            doubtful.Uncertain=saved.Mass+1;bad&=!saved.Valid(map);
            doubtful.Uncertain=-1;
            Check(bad&&!saved.Valid(map),"Eksik görüşte sonlu olmayan, aşırı ve negatif belirsizlik reddediliyor");

            var plain=ConjunctionHistory(true);
            store.Save(plain);
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("VisualConjunction").Attributes("Uncertain").Remove();
            string path=store.FileName+".prior";xml.Save(path);
            var prior=Learned(Store.Read(path),'x').Concepts;
            Check(prior.Conjunctions.All(p=>p.Uncertain==0)&&prior.JointTuning(out first,out second)>.6,
                "Önceki birleşim kayıtları eksik görüş sayısı eklenmeden açılıyor");

            int hue=VisualMap.Hue,aspect=VisualMap.Aspect,contour=VisualMap.Shape;
            var one=VisualMap.ClassOnly(21);one[hue]=1;one[aspect]=.96;
            var two=VisualMap.ClassOnly(22);two[hue+1]=1;two[contour]=1;
            var items=new Dictionary<int,double[]>{{21,one},{22,two}};
            var layout=new VisualField(items,null,null).Layout;
            Check(!layout.Together.ContainsKey(FeatureLayout.Key(hue,aspect))&&
                layout.Together.ContainsKey(FeatureLayout.Key(hue+1,contour))&&
                layout.Unresolved(FeatureLayout.Key(hue,contour))&&
                !layout.Unresolved(FeatureLayout.Key(hue+1,contour)),
                "Karma görünümde zayıf en-boy kanıtı ne tam ölçüm ne de dış hat yerine geçiyor");
        }
    }
}
