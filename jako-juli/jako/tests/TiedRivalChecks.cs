using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static VisualField RivalField(int band,int mask,bool swapped,bool reverse){
            var items=new Dictionary<int,double[]>();
            var anchor=VisualMap.ClassOnly(20);var rival=VisualMap.ClassOnly(21);
            anchor[VisualMap.Hue+4]=1;
            anchor[band+(swapped?0:1)]=1;rival[band+(swapped?1:0)]=1;
            // The other form channel never moves.
            int fixedForm=band==VisualMap.Shape?VisualMap.Aspect:VisualMap.Shape;
            anchor[fixedForm]=rival[fixedForm]=1;
            if(reverse){items[21]=rival;items[20]=anchor;}
            else{items[20]=anchor;items[21]=rival;}
            var field=new VisualField(items,null,null);
            if(mask!=0)field.HueOptions=new Dictionary<int,uint>{{21,(uint)mask}};
            return field;
        }
        static void TiedRivalBounds(){
            int total=0;
            // Zero means no colour reading, not an empty set of colours.
            // Only a bounded reading can introduce a possible rival.
            int[] options={0,3,5,6,7,9,10,11,12,13,14,15};
            foreach(int band in new[]{VisualMap.Aspect,VisualMap.Shape})
            foreach(bool reversed in new[]{false,true})foreach(bool change in new[]{false,true})
            foreach(int a in options)foreach(int b in options){
                var previous=RivalField(band,a,false,reversed);
                var current=RivalField(band,b,change,!reversed);
                var actual=current.Layout.TiedRivals(previous.Layout).ToArray();
                var expected=new HashSet<int>();
                if(change&&(a!=0||b!=0))for(int i=0;i<4;i++){
                    if(a!=0&&(a&(1<<i))==0||b!=0&&(b&(1<<i))==0)continue;
                    expected.Add(FeatureLayout.Key(VisualMap.Hue+i,band+1));
                }
                if(actual.Length!=expected.Count||!expected.SetEquals(actual)||
                    actual.Any(key=>current.Layout.Candidate(key)!=-1||previous.Layout.Splits.Contains(key)))
                    throw new Exception("Ara ton kesişimi "+band+" "+a+" "+b);
                previous.CheckOptions(21,0);current.CheckOptions(21,0);
                if(current.Layout.TiedRivals(previous.Layout).Any())throw new Exception("Geçersizleşen ton izi");
                total++;
            }
            Check(total==1152,"1.152 çiftte ortak ton olasılıkları ayrı tutuluyor, sabit biçim ve silinen seçenekler kanıt üretmiyor");
        }
        // Two readings have equally good support. In the next two views
        // there is no eligible comparison, but one join can still be seen.
        static Bird UnpairedViews(bool outline,bool dense,string mode){
            var b=Fresh();RivalExchange(b,outline,0,20,0,dense);
            Func<int,double,int,int,RoomItem> build=(id,tone,shape,offset)=>RivalItem(outline,id,tone,shape,offset);
            for(int i=20;i<22;i++){
                int k=20+i%6,s=35+i%7;
                double before=mode=="repeat"||mode=="expired"?.34:.50;
                var earlier=new[]{build(k,before,1,0),build(s,before,0,3)};
                var current=new[]{build(k,.34,0,0),build(s,mode=="excluded"?.66:.50,1,3)};
                if(mode=="other form")current[1]=build(s,.50,2,3);
                if(mode=="no colour")current=new[]{build(k,-1,0,0),build(s,-1,1,3)};
                if(mode=="no form")foreach(var item in current){
                    item.Contour=null;Array.Clear(item.Attributes,Appearance.Hues,3);
                }
                if(i%2==0)Array.Reverse(earlier);else Array.Reverse(current);
                FieldTrial(b,earlier,mode=="repeat"?"xyz":"yz",dense);
                if(mode=="expired")At(b,b.ObservationTime+130);
                FieldTrial(b,current,dense?"xzxz":"xz",dense);
            }
            return b;
        }
        static void HiddenJoinChecks(string dir){
            int held=0,clear=0,transferred=0,bands=0;
            foreach(bool outline in new[]{false,true})foreach(bool dense in new[]{false,true})
            foreach(string mode in new[]{"tied","repeat","expired","excluded","other form","no colour","no form"}){
                var b=UnpairedViews(outline,dense,mode);var links=Learned(b,'x').Concepts;
                int h,f,seed=b.Seed;var purpose=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                double gain=links.JointTuning(out h,out f),mass=links.Mass;
                var cells=links.Conjunctions;
                int found=QueryRivals(b,outline,61,62);
                if(b.Seed!=seed||b.Mind.Intention!=purpose||b.Action!=action||b.Target!=goal||mass!=links.Mass||
                    !b.Mind.Language.Valid(b.ObservationTime)||cells.Count!=2||cells.Any(p=>p.Uncertain!=0)||
                    !Near(cells[0].Contrast,cells[1].Contrast))
                    throw new Exception("Eksik birleşim karşılaştırmaya veya eyleme dönüştü");
                if(mode=="excluded"||mode=="other form"){
                    if(gain>.16&&found==61&&cells.All(p=>p.HiddenJoin==0))clear++;
                }else if(mode=="no colour"||mode=="no form"){
                    if(gain==0&&found==-1&&cells.All(p=>Near(p.HiddenJoin,1.96)&&Near(p.Joined,p.Contrast)))bands++;
                }else{
                    var possible=cells.Single(p=>p.HiddenJoin>0);
                    var visible=cells.Single(p=>p.HiddenJoin==0);
                    if(gain!=0||found!=-1||!Near(possible.Joined+possible.HiddenJoin,visible.Joined)||
                        !Near(possible.Joined,possible.Contrast))throw new Exception("Örtülen rakip tek yoruma yol açtı");
                    held++;
                    RivalExchange(b,outline,22,18,0,dense,true);
                    if(links.JointTuning(out h,out f)>.6&&QueryRivals(b,outline,64,63)==64&&
                        b.Mind.Language.Valid(b.ObservationTime))transferred++;
                }
            }
            Check(held==12&&transferred==12,"Örtülü rakip, tekrarlanan söz veya süresi geçmiş karşılaştırma tek yorum üretmiyor, yeni ayırt edici kanıt aktarılıyor");
            Check(clear==8&&bands==8,"Görünen uyumsuz ton ya da biçim rakibi eliyor, eksik renk veya biçim tek başına iki birleşimi ayırmıyor");

            var bird=UnpairedViews(true,true,"tied");
            var store=new Store(Path.Combine(dir,"olasi-birlesim"));store.Save(bird);
            var copy=Store.Read(store.FileName);var restored=Learned(copy,'x').Concepts;
            var rival=restored.Conjunctions.Single(p=>p.HiddenJoin>0);double hidden=rival.HiddenJoin;
            var xml=System.Xml.Linq.XDocument.Load(store.FileName);
            foreach(var pair in xml.Descendants("VisualConjunction")){
                var attr=pair.Attribute("HiddenJoin");if(attr!=null)attr.Remove();
            }
            string legacy=store.FileName+".prior";xml.Save(legacy);
            var old=Learned(Store.Read(legacy),'x').Concepts;
            bool valid=Near(hidden,1.96)&&QueryRivals(copy,true,65,66)==-1&&
                old.Conjunctions.All(p=>p.HiddenJoin==0)&&old.Support.SequenceEqual(restored.Support);
            foreach(double bad in new[]{-.01,double.NaN,double.PositiveInfinity,hidden+.01}){
                rival.HiddenJoin=bad;valid&=!restored.Valid(copy.Mind.Language.VisualCodes);
            }
            rival.HiddenJoin=hidden;
            Check(valid&&restored.Valid(copy.Mind.Language.VisualCodes),"Olası birleşim kayıtta korunuyor, eski kayda eklenmiyor ve geçersiz kanıt reddediliyor");
        }
        static void TiedRivalChecks(string dir){
            TiedRivalBounds();
            HiddenJoinChecks(dir);
            CrossViewRivalChecks(dir);
            UnreadableColourChecks();
            int ambiguous=0,recovered=0,isolated=0,saved=0;
            foreach(bool outline in new[]{true,false})foreach(bool dense in new[]{false,true})
            foreach(int until in new[]{12,24})foreach(int cadence in new[]{1,2}){
                var b=Fresh();
                RivalExchange(b,outline,0,24,cadence,dense,false,until);
                var links=Learned(b,'x').Concepts;
                var rivals=links.Conjunctions.Where(p=>p.Uncertain>0).ToArray();
                int h,f;double mass=links.Mass;
                // Once the later view clears, overlap is real for just
                // that alternative. The preceding view is still tied.
                double common=0;
                for(int i=0;i<24;i++)common=.96*common+(i>=until&&i%cadence==0?1:0);
                var action=b.Action;var seed=b.Seed;var purpose=b.Mind.Intention;var target=b.Target;
                if(links.JointTuning(out h,out f)==0&&QueryRivals(b,outline,61,62)==-1&&
                    rivals.Length==2&&Near(rivals.Sum(p=>p.JoinedUncertain),common)&&
                    rivals.Any(p=>Near(p.Uncertain+p.Contrast,mass))&&b.Mind.Language.Valid(b.ObservationTime)&&
                    action==b.Action&&seed==b.Seed&&purpose==b.Mind.Intention&&target==b.Target&&mass==links.Mass)
                    ambiguous++;
                if(until==24&&cadence==1){
                    if(rivals.Length==2&&rivals.All(p=>p.Joined==0&&p.Owner==0&&p.Balance==0&&
                        p.Contrast==0&&Near(p.Uncertain,mass)))isolated++;
                    var store=new Store(Path.Combine(dir,"iki-ara-ton-"+outline+"-"+dense));
                    store.Save(b);var copy=Store.Read(store.FileName);
                    var restored=Learned(copy,'x').Concepts;
                    if(restored.Conjunctions.Count(p=>p.Owner==0&&Near(p.Uncertain,mass))==2&&
                        restored.JointTuning(out h,out f)==0&&QueryRivals(copy,outline,65,66)==-1)saved++;
                }
                // Later clear and discriminating exchanges must still transfer.
                RivalExchange(b,outline,24,16,0,dense,true);
                if(links.JointTuning(out h,out f)>.6&&QueryRivals(b,outline,64,63)==64&&
                   b.Mind.Language.Valid(b.ObservationTime))recovered++;
            }
            Check(ambiguous==16,"Her iki görüntüdeki renk belirsizliği tek başına sözcüğün anlamını belirlemiyor");
            Check(isolated==4&&saved==4,"İki görünümdeki ara tonlar sahip, gözlem veya karşıtlık kazanmadan kayda dönüyor");
            Check(recovered==16,"Sonraki ayırt edici karşılaştırmalar yeni taşıyıcıya aktarılabiliyor");
        }
        static void UnreadableColourChecks(){
            int equal=0,transferred=0;
            foreach(bool outline in new[]{true,false})foreach(bool dense in new[]{false,true})
            foreach(int n in new[]{6,12,16}){
                var b=Fresh();
                // The colour channel is completely missing at first.
                // No finite set of alternatives can be read from it.
                RivalExchange(b,outline,0,n,1,dense,false,n,-1);
                var links=Learned(b,'x').Concepts;
                var visible=links.Conjunctions.Single();
                if(visible.Contrast!=0||!Near(visible.JoinedUncertain,links.Mass))
                    throw new Exception("Eksik renkten ayırt edici kanıt üretildi");
                RivalExchange(b,outline,n,24-n,0,dense);
                var later=links.Conjunctions.Single(p=>p!=visible);
                int h,f;
                if(Near(visible.Contrast,later.Contrast)&&visible.Joined>later.Joined&&
                    Near(visible.Joined-visible.JoinedUncertain,later.Joined)&&
                    links.JointTuning(out h,out f)==0&&QueryRivals(b,outline,61,62)==-1)equal++;
                RivalExchange(b,outline,24,20,0,dense,true);
                // In this series every usable co-occurrence is a verified
                // contrast. The unseen prefix still discounts confidence.
                double expected=visible.Contrast*visible.Contrast/(links.Mass*(links.Mass+3));
                if(Near(links.JointTuning(out h,out f),expected)&&QueryRivals(b,outline,64,63)==64&&
                    b.Mind.Language.Valid(b.ObservationTime))transferred++;
            }
            Check(equal==12,"Önce rengi tümüyle kayıp olan rakip, sonraki eşit kanıtta ilk görülen adaya yenilmiyor");
            Check(transferred==12,"Başlangıçtaki renk kaybından sonra ayırt edici örnekler yeni biçim ilişkisini destekliyor");
        }
    }
}
