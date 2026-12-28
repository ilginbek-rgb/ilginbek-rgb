using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum DriftTrial { Common,Distinct,Reverse,Shuffled,First,Last }
        static Bird DriftStudy(bool hue,int size,DriftTrial mode,bool dense,out double peak,int run=2){
            var b=Fresh();var memory=b.Mind.Language;
            var position=new Random(3765);var shuffle=new Random(745);
            var items=new RoomItem[4,3,3];
            for(int k=0;k<4;k++)for(int c=0;c<3;c++)for(int f=0;f<3;f++)items[k,c,f]=Cutout(20+k,c,f);
            var other=Cutout(50,1,1);var target=items[0,0,0];
            peak=0;
            for(int i=0;i<56;i++){
                int slot=position.Next(size),unrelated=shuffle.Next(size);
                bool adjacent=mode==DriftTrial.First||mode==DriftTrial.Last;
                if(adjacent)slot=mode==DriftTrial.First?0:run-1;
                if(i%4==0)At(b,b.ObservationTime+900);
                for(int h=0;h<size;h++){
                    bool word=h==slot;
                    bool present=adjacent?h<run:mode==DriftTrial.Common?i<32:mode==DriftTrial.Shuffled?h==unrelated:
                        mode==DriftTrial.Reverse?(i<32?!word:word):i<32||word;
                    int value=present?0:2,extra=(i+h)%3;
                    var item=items[(i+h)%4,hue?value:extra,hue?extra:value];
                    string key=word?"x":"z";
                    FieldTrial(b,new[]{item,other},dense?key+key:key,dense);
                }
                if(i<32)continue;
                var code=memory.VisualCodes.Encode(20,target.Attributes,target,target,false);
                int id=Array.IndexOf(code,1.0,hue?VisualMap.Hue:VisualMap.Shape,hue?24:32),channel;
                if(id<0)throw new Exception("Deney özelliği kodlanmadı");
                double score=Learned(b,'x').Concepts.Tuning(memory.ContextFrequency,out channel);
                if(id==channel)peak=Math.Max(peak,score);
            }
            return b;
        }
        static bool TransferAfterDrift(bool hue,int run){
            double score;var b=DriftStudy(hue,8,DriftTrial.Last,false,out score,run);
            var word=Learned(b,'x').Concepts;
            var shared=(double[])word.Shared.Clone();var support=(double[])word.Support.Clone();
            var rng=new Random(37816+run);
            for(int i=0;i<12;i++){
                int target=60+i%3,f=i/3%3,size=68+2*i;
                var scene=new[]{Cutout(target,hue?0:f,hue?f:0,size),
                    Cutout(60+(i+1)%3,hue?2:(f+1)%3,hue?(f+1)%3:2,size),
                    Cutout(60+(i+2)%3,1,1,size)}.OrderBy(k=>rng.Next()).ToArray();
                PresentField(b,scene,b.ObservationTime+35);
                int seed=b.Seed;var action=b.Action;var intention=b.Mind.Intention;
                int found=FieldProbe(b,"x");
                if(found!=(run==8?-1:target)||seed!=b.Seed||action!=b.Action||intention!=b.Mind.Intention)return false;
                At(b,b.ObservationTime+1);CameraView(b,new RoomItem[0]);
            }
            return shared.SequenceEqual(word.Shared)&&support.SequenceEqual(word.Support);
        }
        static void SceneDriftChecks(string folder){
            foreach(bool hue in new[]{true,false}){
                string label=hue?"renk":"dış hat";double common,emerging,reverse,shuffled;
                var b=DriftStudy(hue,8,DriftTrial.Common,false,out common);
                DriftStudy(hue,2,DriftTrial.Distinct,false,out emerging);
                DriftStudy(hue,8,DriftTrial.Reverse,false,out reverse);
                DriftStudy(hue,8,DriftTrial.Shuffled,false,out shuffled);
                Check(common<.05&&shuffled<.05&&emerging>.35&&reverse>.30,
                    "Ortak değişim ve karışık etiketler ayrışmıyor, yeni ve tersine dönen bağ öğreniliyor · "+label);
                double first,second;
                DriftStudy(hue,8,DriftTrial.First,false,out first);
                DriftStudy(hue,8,DriftTrial.Last,false,out second);
                Check(first>.55&&second>.55&&Math.Abs(first-second)<.1,
                    "Seyrek özelliğin art arda iki gözleminde sözcüğün sırası bağı silmiyor · "+label);
                Check(TransferAfterDrift(hue,3)&&TransferAfterDrift(hue,6)&&TransferAfterDrift(hue,8),
                    "Ayırt edici özellik yeni nesne sınıflarına aktarılıyor, her sahnede bulunan özellik seçilmiyor · "+label);
                if(!hue)continue;
                double repeated;var dense=DriftStudy(true,8,DriftTrial.Common,true,out repeated);
                var w=Learned(b,'x').Concepts;
                Check(Near(common,repeated)&&w.Shared.SequenceEqual(Learned(dense,'x').Concepts.Shared),
                    "Sözcük tekrarı ve 12 ek kare karşılaştırma kanıtını artırmıyor");
                var store=new Store(Path.Combine(folder,"drift"));store.Save(b);var loaded=Store.Read(store.FileName);
                Check(w.Shared.SequenceEqual(Learned(loaded,'x').Concepts.Shared)&&
                    loaded.Mind.Language.ContextFrequency.Shared==null,
                    "Yalnız sözcük başına ortak kanıt kaydedilip geri yükleniyor");
                var xml=XDocument.Load(store.FileName);xml.Descendants("Concepts").Attributes("Shared").Remove();
                xml.Save(store.FileName);var old=Store.Read(store.FileName);
                Check(Learned(old,'x').Concepts.Shared==null&&Learned(old,'x').Concepts.Support.SequenceEqual(w.Support),
                    "Eski kayıt önceden yapılmamış karşılaştırmalar üretmiyor");
                w.Shared[VisualMap.Hue]=double.NaN;
                Check(!b.Mind.Language.Valid(b.ObservationTime),"Geçersiz ortak kanıt kayda alınmıyor");
            }
            var series=Fresh();var same=new[]{Cutout(20,0,0),Cutout(50,1,1)};
            FieldTrial(series,same,"x");FieldTrial(series,same,"xy");
            Check(Learned(series,'x').Concepts.Shared==null&&Learned(series,'y').Concepts.Shared[20]==1,
                "Aynı sözcük kendisine karşı örnek sayılmıyor, yeni sözcük ayrı kıyaslanıyor");
            series.Attention.Language.NewCameraSeries(series.ObservationTime);FieldTrial(series,same,"z");
            series.Attention.Language.Clear();FieldTrial(series,same,"f");
            Check(Learned(series,'z').Concepts.Shared==null&&Learned(series,'f').Concepts.Shared==null,
                "Kamera dizisi değişince veya algı temizlenince geçmiş sahne taşınmıyor");
        }
    }
}
