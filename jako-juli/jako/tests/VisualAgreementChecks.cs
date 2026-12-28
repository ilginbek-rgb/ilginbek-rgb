using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void AgreementExample(Bird b,bool outline,string mode,int i,bool dense=false){
            Func<int,int,int,RoomItem> build=(id,c,f)=>outline?Cutout(id,c,f):Stimulus(id,c,f-1);
            int kind=mode=="fixed"?20:20+i%6,other=35+i%7;
            int hue=1+i%2,form=1+(i/2)%2;
            var background=new[]{build(kind,hue,3-form),build(other,3-hue,form)};
            var scene=new[]{build(kind,0,0),build(mode=="third"?50:other,hue,form)};
            if(mode=="split")scene=new[]{build(kind,0,form),build(other,hue,0)};
            if(mode=="duplicate")scene[1]=build(other,0,0);
            if(mode=="masked")MaskCue(scene[1],1);
            if(mode=="no hue"||mode=="both"||mode=="mixed"&&i%2==0)MaskCue(scene[0],1);
            if(mode=="no form"||mode=="both"||mode=="mixed"&&i%2==1){
                if(outline)MaskCue(scene[0],2);
                else Array.Clear(scene[0].Attributes,Appearance.Hues,3);
            }
            if(mode=="different hue")scene[0]=build(kind,3-hue,0);
            if(mode=="different form")scene[0]=build(kind,0,3-form);
            if(mode=="neither")scene[0]=build(kind,3-hue,3-form);
            if(mode=="tied form")scene=new[]{build(kind,3-hue,0),build(other,hue,0)};
            if(mode=="shared")background=scene;
            if(i%2==0)Array.Reverse(scene);
            FieldTrial(b,background,"yz",dense);
            FieldTrial(b,scene,dense?"xzxzxz":"xz",dense);
        }

        static Bird AgreementScenes(bool outline,string mode="",bool dense=false){
            var b=Fresh();
            for(int i=0;i<24;i++)AgreementExample(b,outline,mode,i,dense);
            return b;
        }

        static double AgreementScore(Bird b,out VisualAgreement pair){
            var m=b.Mind.Language;
            return Learned(b,'x').Concepts.AgreementFit(m.ContextFrequency,m.VisualCodes,out pair);
        }

        static RoomItem AgreementShade(bool outline,int kind,double tone,int form,int offset){
            var item=ShadeItem(kind,tone,outline?1:form,offset);
            if(outline)item.Contour=Cutout(kind,0,form).Contour;
            return item;
        }
        static Bird ShadeAgreementHistory(bool outline,string mode,bool dense=false){
            var b=Fresh();
            foreach(int offset in new[]{3,0})foreach(double tone in new[]{.34,.66})
                FieldTrial(b,new[]{AgreementShade(outline,52,tone,2,offset)},"w",dense);
            for(int i=0;i<24;i++){
                int k=20+i%6,s=35+i%7,f=1+(i/2)%2;
                var before=new[]{AgreementShade(outline,k,.34,3-f,3),AgreementShade(outline,s,.66,f,3)};
                var scene=new[]{AgreementShade(outline,k,.34,0,0),
                    AgreementShade(outline,s,mode=="clear"?.34:mode=="hidden"?-1:.5,
                        mode=="form"?0:f,mode=="overlap"?0:3)};
                if(i%2==0)Array.Reverse(scene);
                FieldTrial(b,before,"yz",dense);
                FieldTrial(b,scene,dense?"xzxzxz":"xz",dense);
            }
            return b;
        }
        static void ShadeAgreementChecks(string dir){
            int learned=0,controls=0,matches=0,uncertain=0,drift=0;
            foreach(bool outline in new[]{true,false}){
                VisualAgreement clear,tied,repeated;
                double before=AgreementScore(ShadeAgreementHistory(outline,"clear"),out clear);
                var b=ShadeAgreementHistory(outline,"apart");
                double score=AgreementScore(b,out tied);
                var dense=ShadeAgreementHistory(outline,"apart",true);
                if(score>.16&&Near(score,before)&&Near(score,AgreementScore(dense,out repeated))&&
                    Near(clear.Evidence,tied.Evidence)&&Near(tied.Evidence,repeated.Evidence)&&
                    Near(tied.Balance,clear.Balance)&&tied.Limit==0&&tied.Excluded==0)learned++;
                foreach(string mode in new[]{"overlap","hidden","form"}){
                    var blocked=ShadeAgreementHistory(outline,mode);
                    if(AgreementScore(blocked,out repeated)==0&&blocked.Mind.Language.Valid(blocked.ObservationTime))controls++;
                }
                var store=new Store(Path.Combine(dir,"ortak-ton-"+outline));
                store.Save(b);b=Store.Read(store.FileName);
                if(score<=.16||!Near(score,AgreementScore(b,out tied)))throw new Exception("Ortaklık kayıtta değişti");
                var seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;
                double evidence=tied.Evidence;
                Func<int,double,int,int,RoomItem> build=(id,tone,form,offset)=>AgreementShade(outline,id,tone,form,offset);
                foreach(bool reverse in new[]{true,false})for(int test=0;test<8;test++){
                    var target=build(61,test==3?.5:.34,0,0);
                    var other=build(62,test==2?-1:.5,test==4?0:1,test==1?0:3);
                    var third=build(63,test==5?-1:.5,2,test==6?0:3);
                    if(test==7){third.Contour=null;Array.Clear(third.Attributes,Appearance.Hues,3);}
                    var field=new[]{target,other,third};
                    if(reverse)Array.Reverse(field);
                    PresentField(b,field,b.ObservationTime+35);
                    int got=FieldProbe(b,reverse?"xxx":"x");
                    if(test==0&&got==61)matches++;
                    if(test!=0&&got==-1)uncertain++;
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
                }
                var view=b.Attention.Language;
                // The old exclusion is needed both before and after decoding.
                // A late pre-speech capture can also withdraw it.
                for(int test=0;test<4;test++){
                    var scene=new[]{build(61,.34,0,0),build(62,.50,1,3)};
                    PresentField(b,scene,b.ObservationTime+35);
                    At(b,b.ObservationTime+.2);
                    var turn=view.Begin(b,"ortak");uint original=turn.Field.Options(62);
                    if(test==0){
                        view.Recognized(b,turn,"x".Select(Symbol).ToList());
                        if(view.BoundKind(b.ObservationTime)!=61)throw new Exception("Önceki ton ayrımı bulunamadı");
                    }
                    At(b,b.ObservationTime+.25);
                    CameraView(b,new[]{scene[0],build(62,test==3?.5:.48,1,3)},test>=2?.34:0);
                    if(test!=0)view.Recognized(b,turn,"x".Select(Symbol).ToList());
                    if(original!=0&&turn.Field!=null&&turn.Field.Options(62)==(test==2?0:original)&&
                        view.BoundKind(b.ObservationTime)==(test==3?61:-1))drift++;
                    view.Discard(turn);
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
                }
                if(action!=b.Action||intent!=b.Mind.Intention||seed!=b.Seed||evidence!=tied.Evidence||
                    !b.Mind.Language.Valid(b.ObservationTime))throw new Exception("Ortaklık okuması iz veya karar değiştirdi");
            }
            Check(learned==2&&controls==6,"İki ayrı tonun da dışladığı renk ile biçim aynı nesnede öğreniliyor, tekrar kanıtı çoğaltmıyor");
            Check(matches==4&&uncertain==28,"İki ara tonlu yeni sahnede her iki okuma aynı nesneyi gerektiriyor, örtülü veya çakışan rakip engelliyor");
            Check(drift==8,"Gecikmiş kare veya sonraki bakış ton ayrımını bozunca ortak gönderge geri çekiliyor");
        }

        static void VisualAgreementChecks(string dir){
            ShadeAgreementChecks(dir);
            VisualAgreement pair;
            int clear=0,unresolved=0,blocked=0;
            foreach(bool outline in new[]{true,false}){
                var b=AgreementScenes(outline);var memory=b.Mind.Language;
                var word=Learned(b,'x').Concepts;int a,f;
                double gain=AgreementScore(b,out pair);
                if(gain<=.16||word.Tuning(memory.ContextFrequency,out a)>.16||word.JointTuning(out a,out f)>.16)
                    throw new Exception("İki okuma ayrı bir birleşim veya tek özellik gibi değerlendirildi");
                var dense=AgreementScenes(outline,"",true);
                VisualAgreement repeated;
                if(!Near(AgreementScore(dense,out repeated),gain)||!Near(pair.Evidence,repeated.Evidence)||
                    !Near(pair.Balance,repeated.Balance)||repeated.Owner!=pair.Owner)
                    throw new Exception("Aynı görüntü ortak nesne izini çoğalttı");
                double old=pair.Evidence;var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                Func<int,int,int,RoomItem> build=(id,c,t)=>outline?Cutout(id,c,t,72):Stimulus(id,c,t-1);
                for(int test=0;test<9;test++)foreach(bool reverse in new[]{false,true}){
                    var target=build(61,0,0);var other=build(62,1,1);
                    if(test==1||test==2)MaskCue(test==1?target:other,1);
                    if(test==3||test==4){
                        var hidden=test==3?target:other;
                        hidden.Contour=null;Array.Clear(hidden.Attributes,Appearance.Hues,3);
                    }
                    if(test==5)other=build(62,0,1);
                    if(test==6)other=build(62,1,0);
                    if(test==7)other=build(62,0,0);
                    if(test==8){target=build(61,0,1);other=build(62,1,0);}
                    var field=new[]{target,other,build(63,2,2)};
                    if(reverse)Array.Reverse(field);
                    PresentField(b,field,b.ObservationTime+35);
                    int response=FieldProbe(b,reverse?"xxx":"x");
                    if(test==0&&response==61)clear++;
                    if(test>0&&response==-1)unresolved++;
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
                }
                if(seed!=b.Seed||decision!=b.Action||intent!=b.Mind.Intention||old!=pair.Evidence||
                    !memory.Valid(b.ObservationTime))throw new Exception("Yorum belleği veya eylemi değiştirdi");
                foreach(string mode in new[]{"split","duplicate","shared","fixed","masked","third"}){
                    var control=AgreementScenes(outline,mode);
                    if(AgreementScore(control,out pair)==0&&control.Mind.Language.Valid(control.ObservationTime))blocked++;
                }
            }
            Check(clear==4,"Sözcük renk veya biçimi anlatabilirken ikisi de tek bir yeni nesneyi ayrı ayrı gösteriyor");
            Check(unresolved==32,"32 bölünmüş, eşit veya örtülü görünümde iki olası okuma tek anlama indirgenmiyor");
            Check(blocked==12,"Ayrı taşıyıcılar, tek sınıf, çift hedef, üçüncü açıklama, örtü ve ortak arka plan aktarım sağlamıyor");
            var change=AgreementScenes(false);
            AgreementExample(change,false,"split",0);
            double first=AgreementScore(change,out pair);
            for(int i=1;i<20;i++)AgreementExample(change,false,"split",i);
            double weakened=AgreementScore(change,out pair);
            for(int i=0;i<36;i++)AgreementExample(change,false,"",i);
            Check(first>.16&&weakened==0&&AgreementScore(change,out pair)>.16,
                "Tek ayrışma kalıcı sayılmıyor, çelişkilerle zayıflayan ortak gönderge yeni deneyimle geri gelebiliyor");
            AgreementOcclusionChecks(dir);
            AgreementMixedChecks(dir);
            AgreementRecovery();
            AgreementCompetition();
            AgreementStore(dir);
        }

        static int ProbeOccludedWord(Bird b,bool outline,int test){
            Func<int,int,int,RoomItem> build=(id,c,t)=>outline?Cutout(id,c,t,72):Stimulus(id,c,t-1);
            var first=build(61,0,test==1?1:0);var second=build(62,1,test==1?0:1);
            if(test==2)MaskCue(first,1);
            if(test==3)MaskCue(second,1);
            PresentField(b,new[]{first,second,build(63,2,2)},b.ObservationTime+35);
            int kind=FieldProbe(b,"x");
            At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);return kind;
        }

        static void AgreementOcclusionChecks(string dir){
            int held=0,ambiguous=0,faded=0;
            VisualAgreement p;
            foreach(bool outline in new[]{true,false})
            foreach(string mode in new[]{"no hue","no form","both","masked","mixed"}){
                if(!outline&&mode=="both")continue; // No usable object measurement at all.
                var b=AgreementScenes(outline);
                for(int i=24;i<34;i++)AgreementExample(b,outline,"",i);
                double gain=AgreementScore(b,out p),evidence=p.Evidence;
                var pair=p;
                for(int i=34;i<42;i++){
                    AgreementExample(b,outline,mode,i,i%2==0);
                    if(i==35&&ProbeOccludedWord(b,outline,1)!=-1)
                        throw new Exception("İki eksik görünüm tek özelliği seçtirdi");
                }
                double now=AgreementScore(b,out p);
                var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                if(now>.16&&now<gain&&pair==p&&p.Retained>0&&Near(p.Evidence,evidence*Math.Pow(.96,8))&&
                    ProbeOccludedWord(b,outline,0)==61)held++;
                for(int test=1;test<=3;test++)if(ProbeOccludedWord(b,outline,test)==-1)ambiguous++;
                if(seed!=b.Seed||decision!=b.Action||intent!=b.Mind.Intention||!Near(now,AgreementScore(b,out p)))
                    throw new Exception("Görsel okuma belleği veya kararı değiştirdi");
                for(int i=42;i<66;i++)AgreementExample(b,outline,mode,i);
                if(AgreementScore(b,out p)<.16&&ProbeOccludedWord(b,outline,0)==-1&&
                    ProbeOccludedWord(b,outline,1)==-1&&b.Mind.Language.Valid(b.ObservationTime))faded++;
            }
            Check(held==9,"Kısmi görünümler önceki ortaklık kanıtını artırmıyor, yeni ve açık nesneye aktarım kısa süre korunuyor");
            Check(ambiguous==27,"Örtüden sonra bölünmüş veya hâlâ eksik nesnelerden biri seçilmiyor");
            Check(faded==9,"Uzun belirsizlikte geçmiş ortaklık tek başına yeterli olmuyor");
            int revised=0;
            foreach(string mode in new[]{"different hue","different form","duplicate","split"}){
                var b=AgreementScenes(true);
                for(int i=24;i<32;i++)AgreementExample(b,true,mode=="different form"?"no form":"no hue",i);
                if(AgreementScore(b,out p)<=.16||p.Retained<=0)throw new Exception("Başlangıç ortaklığı yok");
                AgreementExample(b,true,mode,32);
                if(p.Retained!=0)throw new Exception("Görülmüş çelişki örtü gibi değerlendirildi");
                for(int i=33;i<42;i++)AgreementExample(b,true,mode,i);
                int expected=mode=="different hue"?62:mode=="different form"?61:-1;
                if(ProbeOccludedWord(b,true,1)==expected)revised++;
            }
            Check(revised==4,"Örtü sonrasında gerçek renk ve biçim değişimleri çift veya ayrık hedeften ayırt ediliyor");
            var candidate=new double[VisualMap.Width];candidate[VisualMap.Shape]=1;
            var rival=new double[VisualMap.Width];rival[VisualMap.Hue+1]=rival[VisualMap.Shape+1]=1;
            var field=new VisualField(new System.Collections.Generic.Dictionary<int,double[]>{{21,candidate},{35,rival}},null,null);
            var reading=new VisualAgreement{Hue=VisualMap.Hue,Form=VisualMap.Shape};
            field.HueOptions=new System.Collections.Generic.Dictionary<int,uint>{{21,3}};
            bool possible=reading.Possible(field)&&VisualAgreement.Margin(field,reading.Hue,reading.Form,21)==0;
            field.HueOptions[21]=6;
            bool excluded=!reading.Possible(field);
            field.EstablishedHues=6;
            bool pending=reading.Possible(field)&&VisualAgreement.Margin(field,reading.Hue,reading.Form,21)==0;
            field.EstablishedHues=uint.MaxValue;
            reading.Evidence=10;reading.Retain(2);
            reading.Age(field,.96,field.UnresolvedHues());
            Check(pending&&reading.SurvivingChannel==reading.Form&&reading.SurvivingCredit>0&&reading.SurvivingCredit<2,
                "Yeni renk elenmiyor, önceki renk dışlandığında yalnız doğrulanan biçimin payı zayıflayarak kalıyor");
            field.HueOptions=null;rival[VisualMap.Shape]=1;
            Check(possible&&excluded&&!reading.Possible(field),"Olası renkler ile görünür rakip örtülü eski eşleşmeyi dışlayabiliyor");
            var saved=AgreementScenes(true);
            for(int i=24;i<32;i++)AgreementExample(saved,true,"mixed",i);
            var store=new Store(Path.Combine(dir,"ortak-nesne-ortu"));store.Save(saved);
            var copy=Store.Read(store.FileName);VisualAgreement current;
            Check(Near(AgreementScore(saved,out p),AgreementScore(copy,out current))&&p.Retained>0&&
                Near(p.Retained,current.Retained),"Örtü öncesinden kalan zayıflamış ortaklık kayıtta korunuyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Agreements").Elements().Attributes("Retained").Remove();
            string path=store.FileName+".old";xml.Save(path);
            var legacy=Store.Read(path);
            Check(AgreementScore(legacy,out p)==0&&ProbeOccludedWord(legacy,true,1)==-1,
                "Önceki kayıt biçiminden eksik gözlemlere ortaklık puanı uydurulmuyor");
            current.Retained=current.Evidence+1;
            bool invalid=!copy.Mind.Language.Valid(copy.ObservationTime);
            current.Retained=double.NaN;
            Check(invalid&&!copy.Mind.Language.Valid(copy.ObservationTime),"Kanıttan büyük veya sayısal olmayan geçmiş puan reddediliyor");
        }

        static Bird MixedAgreement(bool outline,bool changeHue,bool dense,out VisualAgreement pair){
            var b=AgreementScenes(outline);
            for(int i=24;i<30;i++)AgreementExample(b,outline,"",i);
            if(AgreementScore(b,out pair)<=.16)throw new Exception("Başlangıç bağlantısı yetersiz");
            double evidence=pair.Evidence;
            for(int i=0;i<12;i++){
                bool change=i==2||i==6||i==9;
                string mode=change?(changeHue?"different hue":"different form"):(changeHue?"no form":"no hue");
                double previous=pair.Limit;
                AgreementExample(b,outline,mode,30+i,dense);
                if(change&&(pair.Retained!=0||pair.SurvivingCredit<=0||pair.SurvivingCredit>=previous*.96))
                    throw new Exception("Tek özellik değişimi sıradan örtü gibi değerlendirildi");
                if(i>=2&&pair.SurvivingChannel!=(changeHue?pair.Form:pair.Hue))
                    throw new Exception("Örtülen özellik ile değişen özellik karıştı");
                if(!Near(pair.Evidence,evidence*Math.Pow(.96,i+1)))
                    throw new Exception("Eksik veya değişmiş özellik ortak konum kanıtı üretti");
            }
            return b;
        }
        static void AgreementMixedChecks(string dir){
            VisualAgreement p,q;int clear=0,ambiguous=0,unchanged=0;
            foreach(bool outline in new[]{true,false})foreach(bool changeHue in new[]{true,false}){
                var b=MixedAgreement(outline,changeHue,false,out p);
                var dense=MixedAgreement(outline,changeHue,true,out q);
                double strength=AgreementScore(b,out p);
                if(strength<=.16||!Near(strength,AgreementScore(dense,out q))||
                    !Near(p.SurvivingCredit,q.SurvivingCredit))throw new Exception("Tekrar sayısı yorumu değiştirdi");
                var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                if(ProbeOccludedWord(b,outline,0)==61)clear++;
                for(int test=1;test<=3;test++)if(ProbeOccludedWord(b,outline,test)==-1)ambiguous++;
                if(seed==b.Seed&&decision==b.Action&&intent==b.Mind.Intention&&
                    Near(strength,AgreementScore(b,out q))&&q==p)unchanged++;
                AgreementExample(b,outline,changeHue?"different form":"different hue",42);
                if(p.Limit!=0||p.SurvivingChannel!=0||ProbeOccludedWord(b,outline,0)!=-1)
                    throw new Exception("Ters yöndeki değişim ikinci yorumu dışlamadı");
            }
            Check(clear==4,"Örtü ve tek yönlü değişim birlikteyken iki yorumun aynı yeni nesneye işaret ettiği durum ayrılıyor");
            Check(ambiguous==12,"Kalan tek yorum güncel ayrık veya eksik sahnede nesne seçtirmiyor");
            Check(unchanged==4,"Karışık geçmişi okumak bağlantı gücünü, rastgele sayı dizisini veya niyeti değiştirmiyor");
            var source=MixedAgreement(true,true,false,out p);
            var store=new Store(Path.Combine(dir,"ortak-nesne-karisik"));store.Save(source);
            var copy=Store.Read(store.FileName);
            Check(Near(AgreementScore(source,out p),AgreementScore(copy,out q))&&
                p.SurvivingChannel==q.SurvivingChannel&&Near(p.SurvivingCredit,q.SurvivingCredit),
                "Tek yönlü zayıflamanın sınırı ve değişmeyen kanal kayıtta korunuyor");
            int cancelled=0;
            foreach(string mode in new[]{"split","duplicate","neither","tied form"}){
                var b=Store.Read(store.FileName);AgreementScore(b,out q);
                AgreementExample(b,true,mode,42);
                if(q.Limit==0&&q.SurvivingChannel==0&&ProbeOccludedWord(b,true,0)==-1)cancelled++;
            }
            Check(cancelled==4,"Ayrık, çift, kayıp veya eşit güçte rakipler eski yorumu sürdürmüyor");
            var resumed=Store.Read(store.FileName);AgreementScore(resumed,out q);
            AgreementExample(resumed,true,"",42);
            Check(q.SurvivingChannel==0&&q.SurvivingCredit==0&&q.Retained>0&&q.Evidence>p.Evidence,
                "Gerçek ortak gözlem iki yorumu yeniden destekleyebiliyor");
            for(int i=42;i<74;i++)AgreementExample(copy,true,"no form",i);
            Check(ProbeOccludedWord(copy,true,0)==-1&&ProbeOccludedWord(copy,true,1)==-1,
                "Yeni ölçüm gelmediğinde tek taraflı iz süresiz aktarılmıyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Agreements").Elements().Attributes("Excluded").Remove();
            xml.Descendants("Agreements").Elements().Attributes("SurvivingCredit").Remove();
            string path=store.FileName+".old";xml.Save(path);
            var legacy=Store.Read(path);
            Check(AgreementScore(legacy,out q)==0&&ProbeOccludedWord(legacy,true,0)==-1,
                "Önceki kayıttan geriye dönük tek taraflı iz üretilmiyor");
            var links=Learned(source,'x').Concepts;var map=source.Mind.Language.VisualCodes;
            byte original=p.Excluded;
            p.Excluded=0;bool bad=!links.Valid(map);
            p.Excluded=3;bad&=!links.Valid(map);
            p.Excluded=4;bad&=!links.Valid(map);
            p.Excluded=original;p.Retained=.1;bad&=!links.Valid(map);p.Retained=0;
            foreach(double value in new[]{-1,p.Evidence+1,double.NaN,double.PositiveInfinity}){
                p.SurvivingCredit=value;bad&=!links.Valid(map);
            }
            Check(bad,"Eksik, çifte, yanlış kanallı veya kanıttan yüksek kalan puanlar reddediliyor");
            int blocked=0;
            foreach(int start in new[]{0,1,2,3}){
                var b=Fresh();
                for(int i=0;i<41;i++)AgreementExample(b,true,"",i);
                AgreementScore(b,out q);
                for(int i=0;i<12;i++){
                    string mode=i==start||i==start+2?"different hue":i==start+1||i==10?"different form":"no form";
                    AgreementExample(b,true,mode,i+41);
                }
                if(q.Limit==0&&ProbeOccludedWord(b,true,0)==-1&&ProbeOccludedWord(b,true,1)==-1)blocked++;
            }
            Check(blocked==4,"İlk örtünün öncesinde veya sonrasında iki yorumu da dışlayan ölçümler saklanıyor");
        }

        static void AgreementRecovery(){
            var b=Fresh();
            for(int i=0;i<24;i++)AgreementExample(b,false,"fixed",i);
            Check(!Learned(b,'x').Concepts.ShouldSerializeAgreements(),
                "Tek taşıyıcıdaki yan yana özellikler kalıcı ortaklık kaydı açmıyor");
            b=Fresh();VisualAgreement p;
            var channels=new int[3];
            for(int stage=0;stage<3;stage++){
                int tone=stage%2;
                for(int i=0;i<44;i++){
                    int k=20+i%6,s=40+i%5;
                    FieldTrial(b,new[]{Stimulus(k,1-tone,-tone),Stimulus(s,2,1)},"yz");
                    FieldTrial(b,new[]{Stimulus(k,tone,tone-1),Stimulus(s,2,1)},"xz");
                }
                if(AgreementScore(b,out p)>.16)channels[stage]=p.Key;
            }
            Check(channels[0]>0&&channels[1]>0&&channels[0]!=channels[1]&&channels[0]==channels[2],
                "Yeni özellikler öne geçebiliyor ve önceki ortaklık yeni deneyimlerle tekrar güçleniyor");
        }

        static void AgreementCompetition(){
            var b=Fresh();
            for(int i=0;i<24;i++)for(int j=0;j<2;j++)
                FieldTrial(b,new[]{Stimulus(20+i%6,j,j-1),Stimulus(35+i%5,2,1)},j==0?"x":"y");
            PresentField(b,new[]{Stimulus(60,0,-1),Stimulus(61,1,0),Stimulus(62,2,1)},b.ObservationTime+35);
            Check(FieldProbe(b,"x")==60&&FieldProbe(b,"y")==61&&FieldProbe(b,"xy")==-1&&
                FieldProbe(b,"yxy")==-1,"Bağımsız iki söz ayrı nesnelere uyunca sıra veya tekrar birini seçtirmiyor");
        }

        static void AgreementStore(string dir){
            var b=AgreementScenes(true);var store=new Store(Path.Combine(dir,"ortak-nesne"));
            store.Save(b);var copy=Store.Read(store.FileName);
            VisualAgreement a,p;
            Check(Near(AgreementScore(b,out a),AgreementScore(copy,out p))&&p.Key==a.Key&&
                Near(p.Evidence,a.Evidence)&&Near(p.Balance,a.Balance),"Ortak taşıyıcı kanıtı ve sınıf çeşitliliği kayıtta korunuyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Agreements").Remove();
            string path=store.FileName+".old";xml.Save(path);
            var legacy=Store.Read(path);
            Check(AgreementScore(legacy,out a)==0&&Learned(legacy,'x').Concepts.Support.SequenceEqual(Learned(b,'x').Concepts.Support),
                "Eski kayıttaki ayrı özellikler geçmişte aynı nesnede görülmüş sayılmıyor");
            var links=Learned(copy,'x').Concepts;var map=copy.Mind.Language.VisualCodes;
            links.Agreements.Add(p);bool bad=!links.Valid(map);links.Agreements.RemoveAt(links.Agreements.Count-1);
            int form=p.Form;p.Form=VisualMap.Hue;bad&=!links.Valid(map);p.Form=form;
            double mass=p.Evidence;p.Evidence=links.Mass+1;bad&=!links.Valid(map);p.Evidence=mass;p.Balance=double.NaN;
            Check(bad&&!links.Valid(map),"Yinelenen, yanlış kanallı, ölçümden büyük veya geçersiz ortaklık reddediliyor");
        }
    }
}
