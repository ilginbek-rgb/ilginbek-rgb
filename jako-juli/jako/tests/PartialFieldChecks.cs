using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static RoomItem OccludedItem(int kind,int colour,int shape,bool missing,bool hue){
            // Low chroma still supplies a stable bounding box. A cropped
            // outline can lack a shape code while the colour remains visible.
            var item=Cutout(kind,missing&&hue?4:colour,shape);
            if(missing&&!hue)item.Contour=null;
            return item;
        }
        static void PartialFieldPair(Bird b,bool hue,int i,bool unknown,bool hideOther,bool different,bool dense=false){
            int k=20+i%4;
            var a=OccludedItem(k,hue?(different?2:0):i%3,hue?i%3:(different?2:0),unknown,hue);
            var other=OccludedItem(50,1,1,hideOther,hue);
            FieldTrial(b,i%2==0?new[]{a,other}:new[]{other,a},dense?"xx":"x",dense);
            FieldTrial(b,new[]{Cutout(k,hue?2:i%3,hue?i%3:2),Cutout(50,1,1)},"z");
        }
        // Complete each unknown in the comparison scenes in the least
        // favourable way. An upper bound must include that completion.
        static void PartialBackgroundChecks(Store store,bool hue,int index,string label){
            var partial=Store.Read(store.FileName);var full=Store.Read(store.FileName);
            for(int i=0;i<12;i++){
                foreach(var bird in new[]{partial,full}){
                    int kind=20+i%4,tone=hue?0:i%3,form=hue?i%3:0;
                    FieldTrial(bird,new[]{Cutout(kind,tone,form),Cutout(50,1,1)},"x");
                    FieldTrial(bird,new[]{OccludedItem(kind,tone,form,bird==partial&&i<8,hue),Cutout(50,1,1)},"z");
                }
            }
            int j=index-VisualMap.Aspect,first,second;
            var bg=partial.Mind.Language.ContextFrequency;var complete=full.Mind.Language.ContextFrequency;
            var coverage=bg.Coverage;
            double a=Learned(partial,'x').Concepts.Tuning(bg,out first);
            double b=Learned(full,'x').Concepts.Tuning(complete,out second);
            Check(first==index&&second==index&&b>.10&&Near(a,b)&&
                Near(coverage.Observed[j]+coverage.Missing[j],complete.Support[index]),
                "Eksik arka plan en olumsuz tam karşılaştırmadan güçlü bağ üretmiyor · "+label);
            var saved=new Store(Path.Combine(Path.GetDirectoryName(store.FileName),"prior"));saved.Save(partial);
            var xml=XDocument.Load(saved.FileName);
            xml.Descendants("Coverage").Elements("Observed").Remove();
            xml.Descendants("Concepts").Attributes("Shared").Remove();xml.Save(saved.FileName);
            var previous=Store.Read(saved.FileName);var baseline=previous.Mind.Language.ContextFrequency;
            double prior=baseline.Support[index]/baseline.Samples(index)*(baseline.Mass-baseline.Coverage.Missing[j]);
            bool before=baseline.Coverage.Observed==null;
            PartialFieldPair(previous,hue,0,false,false,false);
            Check(before&&Near(baseline.Coverage.Observed[j],(prior*.96+1)*.96)&&
                previous.Mind.Language.Valid(previous.ObservationTime),
                "Eski kısmi kayıt yalnız bir kez önceki tahminle başlatılıyor · "+label);
            coverage.Observed[j]=bg.Mass;
            Check(!partial.Mind.Language.Valid(partial.ObservationTime),
                "Gözlenebilir miktarı aşan görsel kanıt reddediliyor · "+label);
        }
        static void CoverageBoundsChecks(){
            var random=new Random(843214);
            int channel=VisualMap.Hue,j=channel-VisualMap.Aspect;
            bool valid=true;
            for(int trial=0;trial<256;trial++){
                var links=new VisualLinks();double truth=0;
                for(int i=0;i<96;i++){
                    int mask=random.Next(4),kind=20+i%4;
                    bool present=random.Next(2)==0;
                    var first=new double[VisualMap.Width];var second=new double[VisualMap.Width];
                    first[kind]=second[50]=1;
                    if(mask<2)first[present?channel:channel+2]=1;
                    if(mask!=3)second[channel+1]=1;
                    var items=new Dictionary<int,double[]>{{kind,first},{50,second}};
                    links.Observe(new VisualField(items,null,null));
                    truth=.96*truth+(present?1:0);
                    var c=links.Coverage;
                    double lower=c==null?links.Support[channel]:c.Observed[j];
                    double unknown=c==null?links.Mass-links.Samples(channel):c.Missing[j];
                    valid&=lower<=truth+1e-9&&truth<=lower+unknown+1e-9;
                }
            }
            Check(valid,"24.576 kısmi sahnede tam kanıt alt ve üst sınırlar içinde kalıyor");
        }
        static void PartialFieldChecks(string dir){
            CoverageBoundsChecks();
            VisualAttributionChecks();
            foreach(bool hue in new[]{true,false}){
                var b=Fresh();string label=hue?"renk":"dış hat";
                for(int i=0;i<32;i++)PartialFieldPair(b,hue,i,false,false,false);
                var mem=b.Mind.Language;var word=Learned(b,'x').Concepts;int index;
                double initial=word.Tuning(mem.ContextFrequency,out index);
                int j=index-VisualMap.Aspect;
                if(initial<.35||VisualMap.Band(index)!=(hue?2:3))throw new Exception("Önkoşul "+label);
                var store=new Store(Path.Combine(dir,label));store.Save(b);
                PartialBackgroundChecks(store,hue,index,label);
                double old=word.Support[index],location=word.Located[j],balance=word.Balance[j];
                var control=Store.Read(store.FileName);
                var visible=Store.Read(store.FileName);var empty=Store.Read(store.FileName);
                for(int i=0;i<48;i++){
                    PartialFieldPair(b,hue,i,true,false,false,i%2==0);
                    PartialFieldPair(control,hue,i,false,false,true);
                    PartialFieldPair(visible,hue,i,false,true,false);
                    PartialFieldPair(empty,hue,i,true,true,false);
                }
                int channel;var changed=Learned(control,'x').Concepts;
                var known=Learned(visible,'x').Concepts;var none=Learned(empty,'x').Concepts;
                Check(word.Coverage!=null&&word.Support[index]==old&&word.Samples(index)==old&&
                    word.Located[j]==location&&word.Balance[j]==balance&&word.Coverage.Missing[j]>20&&
                    word.Tuning(mem.ContextFrequency,out channel)<.05&&
                    none.Support[index]==old&&none.Tuning(empty.Mind.Language.ContextFrequency,out channel)<.05,
                    "Kısmen veya tamamen örtülen özellik silinmiyor, güven artmıyor · "+label);
                Check(changed.Support[index]/changed.Samples(index)<.12&&changed.Located[j]<3&&
                    known.Samples(index)>24&&known.Tuning(visible.Mind.Language.ContextFrequency,out channel)>.35&&
                    channel==index,"Açıkça farklı kanıt bağı zayıflatıyor, görünür olumlu kanıt işleniyor · "+label);
                store.Save(b);var loaded=Store.Read(store.FileName);
                var trace=Learned(loaded,'x').Concepts;
                Check(trace.Coverage.Missing.SequenceEqual(word.Coverage.Missing)&&
                    trace.Coverage.Observed.SequenceEqual(word.Coverage.Observed)&&
                    trace.Coverage.Samples.SequenceEqual(word.Coverage.Samples)&&trace.Support[index]==old&&
                    loaded.Mind.Language.Valid(loaded.ObservationTime),"Eksik ölçümler kayıtla birlikte korunuyor · "+label);
                for(int i=0;i<64;i++)PartialFieldPair(loaded,hue,i,false,false,false);
                Check(trace.Tuning(loaded.Mind.Language.ContextFrequency,out channel)>.25&&channel==index&&
                    trace.Coverage.Missing[j]<2,"Net görüntüler eski bağın güvenini yeniden artırıyor · "+label);
                trace.Coverage.Missing[j]=double.NaN;
                Check(!loaded.Mind.Language.Valid(loaded.ObservationTime),"Geçersiz eksik ölçüm sayacı reddediliyor · "+label);
            }
            // Equal class and colour distributions. Only visibility differs
            // between words, so conditioning on complete scenes alone is biased.
            var biased=Fresh();
            for(int i=0;i<40;i++){
                var blue=Cutout(50,1,1);int tone=i%2==1?0:2;
                FieldTrial(biased,new[]{OccludedItem(20+i%4,tone,i%3,i%2==0,true),blue},"x");
                FieldTrial(biased,new[]{OccludedItem(20+i%4,tone,i%3,i%2==1,true),blue},"y");
            }
            int k;var bg=biased.Mind.Language.ContextFrequency;
            Check(Learned(biased,'x').Concepts.Tuning(bg,out k)<.05&&Learned(biased,'y').Concepts.Tuning(bg,out k)<.05,
                "Sistematik renk kaybı eşit dağılımlı iki sözcüğe sahte ayrım vermiyor");
        }
    }
}
