using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static RoomItem ShadeItem(int id,double fraction,int aspect,int offset=0){
            var a=new double[Appearance.Width];
            if(fraction>=0){a[offset]=1-fraction;a[(offset+1)%Appearance.Hues]=fraction;}
            a[Appearance.Hues+aspect]=1;
            return new RoomItem{Class=id,Attributes=a,VisibleExtent=new System.Drawing.SizeF(.2f,.2f)};
        }
        static Bird ShadeHistory(string mode,bool dense=false){
            var b=Fresh();
            for(int n=0;n<40;n++)for(int k=0;k<2;k++){
                int aspect=n/2%2;
                bool high=mode=="change"?n>=20:n%2==1;
                int offset=k>0?3:mode=="far"&&high?2:0;
                var item=ShadeItem(mode=="one"?20:20+n/4%4,k>0?.5:high?.66:.34,aspect,offset);
                var field=mode=="both"&&k==0?new[]{item,ShadeItem(32+n/4%4,high?.34:.66,aspect)}:new[]{item};
                if(mode=="reset")b.Attention.Language.NewCameraSeries(b.ObservationTime);
                string labels=(k==0?"x":"y")+(aspect==0?"a":"b");
                FieldTrial(b,field,dense?labels+labels:labels,dense);
            }
            return b;
        }
        static Bird RivalShades(bool wide,bool dense){
            var b=Fresh();
            if(!wide)FieldTrial(b,new[]{ShadeItem(50,.66,1)},"w");
            for(int n=0;n<40;n++)for(int k=0;k<2;k++){
                int aspect=n/2%2;
                double tone=(k!=0||wide)&&n%2==1?.66:.34;
                string labels=(k==0?"x":"y")+(aspect==0?"a":"b");
                FieldTrial(b,new[]{ShadeItem(20+n/4%4,tone,aspect,k*3)},dense?labels+labels:labels,dense);
            }
            return b;
        }
        static void BoundedHueChecks(){
            int correct=0,ambiguous=0,unchanged=0;
            foreach(bool wide in new[]{true,false})foreach(bool dense in new[]{true,false}){
                var b=RivalShades(wide,dense);var links=Learned(b,'x').Concepts;
                var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                var support=links.Support.ToArray();
                foreach(bool reverse in new[]{true,false})for(int mode=0;mode<6;mode++){
                    var items=new[]{ShadeItem(61,mode==1?.5:.34,0),
                        ShadeItem(62,mode==2?-1:mode==3?.34:.5,0,mode==3||mode==4?0:3)};
                    var scene=mode==5?items.Concat(new[]{ShadeItem(63,.5,0,0)}).ToArray():items;
                    if(reverse)Array.Reverse(scene);
                    PresentField(b,scene,b.ObservationTime+35);
                    int found=FieldProbe(b,"x"),repeat=FieldProbe(b,"axax");
                    bool match=mode==0||mode==1&&wide;
                    if(found==61&&repeat==61&&match)correct++;
                    if(found==-1&&repeat==-1&&!match)ambiguous++;
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
                }
                if(seed==b.Seed&&decision==b.Action&&intent==b.Mind.Intention&&links.Support.SequenceEqual(support))unchanged++;
            }
            Check(correct==12&&unchanged==4,"Rakibin iki tonu da sözün kapsamı dışındaysa yeni nesne ayırt ediliyor, okuma bağı eğitmiyor");
            Check(ambiguous==36,"Tek ton için ara renk, okunamayan rakip ve ikinci olası taşıyıcı belirsiz kalıyor");

            int stable=0;
            foreach(bool wide in new[]{true,false})for(int test=0;test<6;test++){
                var b=RivalShades(wide,false);var reader=b.Attention.Language;
                bool geometry=test==1||test==3;
                var entries=new[]{ShadeItem(61,.34,0),ShadeItem(62,.50,geometry?1:0,3)};
                PresentField(b,entries,b.ObservationTime+35);
                if(test>=4)At(b,b.ObservationTime+.2);
                var q=reader.Begin(b,"çift");
                string key=geometry?"xa":"x";int first=-1;
                if(test<2){reader.Recognized(b,q,key.Select(Symbol).ToList());first=reader.BoundKind(b.ObservationTime);}
                uint original=q.Field.Options(62);
                // A tiny drift breaks the tie without breaking the track.
                // In the last two cases this capture predates the word.
                At(b,b.ObservationTime+.25);
                var changed=new[]{entries[0],ShadeItem(62,test==5?.50:.48,geometry?1:0,3)};
                CameraView(b,changed,test>=4?.34:0);
                if(test>=2)reader.Recognized(b,q,key.Select(Symbol).ToList());
                if((test>=2||first==61)&&original!=0&&q.Field!=null&&q.Field.Options(62)==(test==4?0:original)&&
                   reader.BoundKind(b.ObservationTime)==(geometry||test==5?61:-1))stable++;
                reader.Discard(q);
            }
            Check(stable==12,"Gecikmiş kare, çözümleme ve sonraki bakışta yalnız eski ton ayrımına bağlı eşleşme geri çekiliyor");

            var map=new VisualMap();
            foreach(double tone in new[]{.303,.715}){
                var item=ShadeItem(21,tone,0);
                map.Encode(21,item.Attributes,item,item,true);
            }
            var mid=ShadeItem(21,.5,0);
            Check(map.Colours.Count==2&&map.HueOptions(mid.Attributes,mid,mid,null)==0,
                "İki yakın rakipten biri ölçüm yarıçapı dışındaysa eksik listeyle renk elenmiyor");
        }
        static Bird ColourHistory(string mode,bool dense=false){
            var b=Fresh();var view=b.Attention.Language;
            for(int n=0;n<40;n++)for(int j=0;j<2;j++){
                double centre=n%2==1?.66:.34,shift=n/2%2==0?.025:-.025;
                if(mode=="still"||mode=="one family"&&j==1||mode=="one tone"&&n%2==0||
                    mode=="few"&&n<32)shift=0;
                if(mode=="drift")shift=.025;
                var first=ShadeItem(20+n/4%4,centre-shift,n/2%2,3*j);
                var second=ShadeItem(first.Class,centre+shift,n/2%2,3*j);
                if(mode=="clipped")first.Clipped=true;
                if(mode=="moved")second.X=.1;
                double t=b.ObservationTime+35;
                At(b,t);CameraView(b,new[]{first});
                At(b,t+1.25);CameraView(b,new[]{second});
                var episode=view.Begin(b,"renk");
                string label=j==0?"x":"y";
                view.Recognized(b,episode,(dense?label+label:label).Select(Symbol).ToList());
                if(dense)for(int m=1;m<=12;m++){At(b,t+1.25+m*.1);CameraView(b,new[]{second});}
                At(b,t+9);view.Tick(b);CameraView(b,new RoomItem[0]);
            }
            return b;
        }
        static uint ShiftOptions(VisualMap map,int sector=0){
            var a=ShadeItem(61,.475,0,sector);var b=ShadeItem(61,.525,0,sector);
            return map.HueOptions(Appearance.Joint(a.Attributes,b.Attributes),a,b,null);
        }
        static bool SameVariation(VisualMap a,VisualMap b){
            return a.Variation.Count==b.Variation.Count&&a.Variation.All(p=>
                b.Variation.Any(v=>v.Unit==p.Unit&&p.Rise.SequenceEqual(v.Rise)&&
                p.Fall.SequenceEqual(v.Fall)&&p.Weight==v.Weight));
        }
        static void ConcurrentVariation(){
            var bird=ColourHistory("both");var other=ColourHistory("both");
            var map=bird.Mind.Language.VisualCodes;
            var before=map.Variation.ToDictionary(v=>v.Unit,v=>v.Weight);
            var first=new[]{ShadeItem(63,.315,0),ShadeItem(64,.365,1),ShadeItem(65,.315,0,3)};
            var second=new[]{ShadeItem(63,.365,0),ShadeItem(64,.315,1),ShadeItem(65,.365,0,3)};
            At(bird,bird.ObservationTime+35);CameraView(bird,first);
            At(bird,bird.ObservationTime+1.25);CameraView(bird,second);
            At(other,other.ObservationTime+35);CameraView(other,first.Reverse().ToArray());
            At(other,other.ObservationTime+1.25);CameraView(other,second.Reverse().ToArray());
            Check(SameVariation(map,other.Mind.Language.VisualCodes)&&map.Variation.Count==before.Count&&
                map.Variation.All(v=>v.Unit==1?v.Weight>before[v.Unit]:v.Weight==before[v.Unit]),
                "Aynı karede iki taşıyıcının ortak tonu çoğaltılmıyor, tek taşıyıcıdaki değişim sıradan bağımsız");
        }
        static void HueVariationChecks(string root){
            ConcurrentVariation();
            var bird=ColourHistory("both");var map=bird.Mind.Language.VisualCodes;
            var repeated=ColourHistory("both",true).Mind.Language.VisualCodes;
            uint first=ShiftOptions(map),second=ShiftOptions(map,3);
            Check(first!=0&&second!=0&&(first&second)==0&&map.Variation.Count==4&&SameVariation(map,repeated),
                "İki yöndeki renk değişimi yakın tonlarda ayrı öğreniliyor, ek kare ve sözcükler ölçümü çoğaltmıyor");
            int blocked=0;
            foreach(string mode in new[]{"still","one family","one tone","drift","few","clipped","moved"}){
                var control=ColourHistory(mode).Mind.Language.VisualCodes;
                if(control.Valid()&&(ShiftOptions(control)==0||ShiftOptions(control,3)==0))blocked++;
            }
            Check(blocked==7,"Sabit veya tek yönlü ölçümler, az örnek, tek taraf, kırpılma ve yer değişimi iki renk ailesini ayırt ettirmiyor");

            var view=bird.Attention.Language;var links=Learned(bird,'x').Concepts;
            var support=links.Support.ToArray();var seed=bird.Seed;var decision=bird.Action;var intent=bird.Mind.Intention;
            int visits=map.Colours.Sum(c=>c.Visits);
            At(bird,bird.ObservationTime+35);
            var a=HuePatch(0,.475,120);var b=HuePatch(3,.525,120);a.Class=61;b.Class=62;
            CameraView(bird,new[]{a,b});At(bird,bird.ObservationTime+1.25);
            a=HuePatch(0,.525,160);b=HuePatch(3,.475,160);a.Class=61;b.Class=62;
            CameraView(bird,new[]{b,a});
            var turn=view.Begin(bird,"yeni");var field=turn.Field;view.Discard(turn);
            Check(field.Options(61)==first&&field.Options(62)==second&&
                !field.Measured[2]&&FieldProbe(bird,"xx")==61&&FieldProbe(bird,"y")==62&&
                seed==bird.Seed&&decision==bird.Action&&intent==bird.Mind.Intention&&support.SequenceEqual(links.Support)&&
                visits==map.Colours.Sum(c=>c.Visits)&&SameVariation(map,repeated),
                "İki farklı parlaklıktaki yeni görüntülerde sözcükler ayrılıyor, belirsiz renk kendi dayanağını eğitmiyor");
            At(bird,bird.ObservationTime+.2);CameraView(bird,new[]{ShadeItem(61,-1,0),b});
            Check(view.BoundKind(bird.ObservationTime)<0,"Ton kanıtı kaybolunca öğrenilen dalgalanma görüntünün yerini tutmuyor");
            var store=new Store(Path.Combine(root,"renk-degisimi"));store.Save(bird);
            var copy=Store.Read(store.FileName);var loaded=copy.Mind.Language.VisualCodes;
            Check(loaded.Valid()&&SameVariation(map,loaded)&&ShiftOptions(loaded)==first,
                "Ölçümler arası değişim kayıtta korunuyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("VisualCodes").Elements("Variation").Remove();
            string path=store.FileName+".old";xml.Save(path);
            var old=Store.Read(path).Mind.Language.VisualCodes;
            Check(old.Valid()&&ShiftOptions(old)==0&&old.Colours.Count==map.Colours.Count,
                "Eski kayıttaki renk merkezlerinden geçmiş ölçüm farkı üretilmiyor");
            var broken=XDocument.Load(store.FileName);
            broken.Descendants("VisualCodes").Elements("Colours").Remove();
            string orphan=store.FileName+".orphan";broken.Save(orphan);
            bool rejected=false;
            try{Store.Read(orphan);}catch(InvalidDataException){rejected=true;}
            Check(rejected,"İlgili renk merkezleri kaybolmuş ölçüm geçmişi geçerli sayılmıyor");
            FieldTrial(copy,new[]{ShadeItem(21,.34,0)},"");
            bool kept=ShiftOptions(loaded)==first;
            for(int i=1;i<24;i++)FieldTrial(copy,new[]{ShadeItem(21,.34,0)},"");
            Check(kept&&ShiftOptions(loaded)==0&&ShiftOptions(loaded,3)==second,
                "Tek durağan karşılaşma belleği silmiyor, süren kararlılık yalnız ilgili renk aralığını daraltıyor");

            var left=ShadeItem(61,.48,0);var right=ShadeItem(61,.49,0);
            right.Attributes[0]=.45;right.Attributes[2]=.06;
            bool bounded=map.HueOptions(Appearance.Joint(left.Attributes,right.Attributes),left,right,null)==0;
            // The new unit lies just inside the radius one quarter along the
            // segment, yet outside it at both endpoints and the midpoint.
            double z=.28985*Math.Sqrt(2.0/3);
            map.Colours.Add(new VisualUnit{Centre=new[]{.5125-.5*z,.4875-.5*z,z,0,0,0},Visits=1});
            Check(bounded&&ShiftOptions(map)==0,"Farklı bir kanaldaki sapma veya iki ölçüm arasındaki üçüncü renk güveni sınırlıyor");

            var v=map.Variation[0];map.Variation.Add(v);bool bad=!map.Valid();
            map.Variation.RemoveAt(map.Variation.Count-1);
            int unit=v.Unit;v.Unit=map.Colours.Count;bad&=!map.Valid();v.Unit=unit;
            double mass=v.Weight;v.Weight=double.NaN;bad&=!map.Valid();v.Weight=mass;
            var values=v.Fall;v.Fall=new double[1];bad&=!map.Valid();v.Fall=values;
            v.Rise[0]+=1;bad&=!map.Valid();v.Fall[0]=double.NaN;
            Check(bad&&!map.Valid(),"Yinelenen, eksik, ölçüm dışı ve dengesi bozuk renk geçmişleri reddediliyor");
        }
        static void MixedHueEvidence(){
            int hue=VisualMap.Hue+2,slot=hue-VisualMap.Aspect;
            foreach(string mode in new[]{"new","all tied","withdrawn","overlap","two clear","two ties","late stable"}){
                var b=Fresh();var view=b.Attention.Language;
                // Enrol the rival pair first. The separate pair is unavailable
                // for exclusion if it first appears in the mixed view.
                foreach(int sector in new[]{3,0}){
                    if(mode=="new"&&sector==0)continue;
                    foreach(double tone in new[]{.34,.66})FieldTrial(b,new[]{ShadeItem(50,tone,0,sector)},"w");
                }
                var item=ShadeItem(61,mode=="all tied"?.5:.34,1);
                var rival=ShadeItem(62,.50,1,3);
                var scene=new[]{item,rival};
                if(mode=="overlap"||mode=="two clear"||mode=="two ties")
                    scene=new[]{item,rival,ShadeItem(63,mode=="two clear"?.34:.5,1,mode=="two ties"?3:0)};
                PresentField(b,scene,b.ObservationTime+35);
                At(b,b.ObservationTime+.2);
                var turn=view.Begin(b,"örnek");
                bool bounded=turn.Field.Options(62)==3;
                if(mode=="withdrawn"||mode=="late stable"){
                    At(b,b.ObservationTime+.25);
                    CameraView(b,new[]{item,ShadeItem(62,mode=="withdrawn"?.48:.50,1,3)},.34);
                }
                var field=turn.Field;var links=new VisualLinks();links.Observe(field);
                var history=new VisualHistory();history.Record(field,1,new ReceptiveWindow(),true);
                var upper=history.Comparison(2,-1);
                bool sole=mode=="two ties"||mode=="late stable";
                bool separated=sole||mode=="two clear";
                Check(bounded&&links.Valid(b.Mind.Language.VisualCodes)&&
                    links.Support[hue]==(mode=="all tied"?0:1)&&links.Located[slot]==(sole?1:0)&&
                    upper[hue+1]==(separated?0:1)&&links.Samples(hue+1)==(separated?1:0)&&
                    upper[hue+2]==1&&links.Samples(hue+2)==0&&upper[hue-2]==1&&links.Samples(hue-2)==0&&
                    links.Support.Skip(VisualMap.Hue).Take(2).Sum()==0,
                    "Belirsiz tonlar yalnız ölçümün dışladığı eski renkleri ayırıyor · "+mode);
                view.Discard(turn);
            }
        }
        static void MixedHueLearning(string root){
            int identified=0,ambiguous=0,stable=0;
            int h=VisualMap.Hue,j=h-VisualMap.Aspect;
            foreach(string mode in new[]{"separate","unknown","overlap","extra unknown"})
            foreach(bool dense in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                var b=Fresh();
                foreach(int sector in new[]{0,3})foreach(double tone in new[]{.34,.66})
                    FieldTrial(b,new[]{ShadeItem(50,tone,0,sector)},"w");
                for(int n=0;n<30;n++)for(int k=0;k<2;k++){
                    var main=ShadeItem(20+n/2%5,k==0?.34:.66,n%2);
                    var rival=ShadeItem(28+n/2%4,mode=="unknown"?-1:.5,n%2,mode=="overlap"?0:3);
                    var scene=mode=="extra unknown"?new[]{main,rival,ShadeItem(34+n/2%4,-1,n%2)}:new[]{main,rival};
                    if(reverse)Array.Reverse(scene);
                    string label=k==0?"x":"y";
                    FieldTrial(b,scene,dense?label+label:label,dense);
                }
                if(mode=="separate"&&reverse&&dense){
                    var store=new Store(Path.Combine(root,"karisik-ton"));store.Save(b);
                    b=Store.Read(store.FileName);
                }
                var lang=b.Mind.Language;var links=Learned(b,'x').Concepts;
                var bg=lang.ContextFrequency;var support=links.Support.ToArray();
                var novel=new[]{ShadeItem(61,.34,1),ShadeItem(62,.66,1)};
                if(!reverse)Array.Reverse(novel);
                PresentField(b,novel,b.ObservationTime+35);
                int seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                int x=FieldProbe(b,"x"),y=FieldProbe(b,"y");
                if(mode=="separate"){
                    if(x==61&&y==62&&links.Located[j]==links.Mass&&bg.Coverage.Missing[j]==0&&
                        (links.Shared==null||links.Shared[h]==0))identified++;
                }else if(x==-1&&y==-1&&links.Located[j]==0&&bg.Coverage.Missing[j]>0)ambiguous++;
                if(lang.Valid(b.ObservationTime)&&Near(links.Mass,(1-Math.Pow(.96,30))/.04)&&
                    links.Samples(h+2)==(mode=="overlap"?links.Mass:0)&&
                    links.Support[h+2]==0&&links.Support[h+3]==0&&support.SequenceEqual(links.Support)&&
                    b.Seed==seed&&b.Action==decision&&b.Mind.Intention==intent)stable++;
            }
            Check(identified==4,"Ayrık ara ton varken öğrenilen iki ses yeni nesnelerde ve kayıt dönüşünde ayrılıyor");
            Check(ambiguous==12,"Örtüşen veya okunamayan tek rakip bile yeni nesnelerde kesin renk bağı kurdurmuyor");
            Check(stable==16,"Ek kare ve ses tekrarları kanıtı çoğaltmıyor, yeni nesneleri okumak karar ve bağları değiştirmiyor");
        }
        static void SeparateHueChanges(){
            // The same word sees two pairs. Only the second pair is
            // ambiguous on the return to the lower shade.
            var b=Fresh();
            foreach(int sector in new[]{0,2,4})foreach(double tone in new[]{.34,.66})
                FieldTrial(b,new[]{ShadeItem(50,tone,0,sector)},"w");
            for(int n=0;n<6;n++){
                double tone=n==0||n==2||n==5?.34:.66;
                var a=ShadeItem(20,tone,0);var other=ShadeItem(21,tone,1,2);
                var items=n==2?new[]{a,other,ShadeItem(22,.50,0,2)}:
                    n==4?new[]{a,other,ShadeItem(22,-1,0)}:new[]{a,other};
                FieldTrial(b,items,"x");
                if(n!=3&&n!=5)continue;
                var pairs=Learned(b,'x').Concepts.Alternations;
                var first=pairs.Single(p=>p.Low==VisualMap.Hue);
                var second=pairs.Single(p=>p.Low==VisualMap.Hue+2);
                if(n==3)Check(pairs.Count==2&&Near(first.ToLow,.96)&&Near(first.ToHigh,1+.96*.96)&&
                    second.ToLow==0&&Near(second.ToHigh,.96*.96)&&Near(first.HighOnly,second.HighOnly),
                    "Aynı sözcükte yalnız açıkça yer değiştiren iki tonun geçişi sayılıyor");
                else Check(Near(first.ToLow,Math.Pow(.96,3))&&second.ToLow==0&&
                    Near(second.LowOnly,1)&&b.Mind.Language.Valid(b.ObservationTime),
                    "Aradaki okunamayan yüzey iki ton çiftinin de değişim zincirini kesiyor");
            }

            var fresh=Fresh();
            FieldTrial(fresh,new[]{ShadeItem(50,.34,0)},"w");
            foreach(double tone in new[]{.34,.66})FieldTrial(fresh,new[]{ShadeItem(50,tone,0,4)},"w");
            for(int n=0;n<3;n++){
                FieldTrial(fresh,new[]{ShadeItem(61,n==1?.66:.34,0),ShadeItem(62,.50,0,4)},"x");
                var pairs=Learned(fresh,'x').Concepts.Alternations;
                if(n==1)Check(pairs==null,"Önceki belirsiz görüntüde sınanmamış yeni ton geçmişe taşınmıyor");
                if(n==2)Check(pairs.Single().ToLow==1&&pairs.Single().ToHigh==0,
                    "Yeni ton ancak ölçümden sonraki karşılaştırmaya katılıyor");
            }
        }
        static Bird MixedShadeHistory(string mode,bool dense,bool reverse){
            var b=Fresh();
            foreach(int sector in new[]{0,2,4})foreach(double tone in new[]{.34,.66})
                FieldTrial(b,new[]{ShadeItem(50,tone,0,sector)},"w");
            for(int n=0;n<40;n++)for(int k=0;k<2;k++){
                bool high=mode=="one change"?n>=20:n%2==1;
                int aspect=n/2%2;
                var main=ShadeItem(20+n/4%4,high?.66:.34,aspect,k*2);
                var rival=ShadeItem(30+n/4%4,mode=="hidden"?-1:mode=="together"?(high?.34:.66):.5,aspect,
                    mode=="together"||mode=="overlap"||mode=="one side"&&high?k*2:4);
                var scene=mode=="clear"||mode=="half"&&high?new[]{main}:
                    mode=="extra"?new[]{main,rival,ShadeItem(39,-1,aspect)}:new[]{main,rival};
                if(reverse)Array.Reverse(scene);
                if(mode=="reset")b.Attention.Language.NewCameraSeries(b.ObservationTime);
                string label=k==0?"x":"y";
                FieldTrial(b,scene,dense?label+label:label,dense);
            }
            return b;
        }
        static void MixedShadeTransfer(string root){
            var reference=Learned(MixedShadeHistory("clear",false,false),'x').Concepts.Alternations.Single();
            int found=0,uncertain=0,unchanged=0;
            foreach(string mode in new[]{"separate","half","hidden","extra","overlap","one side","together","one change","reset"})
            foreach(bool dense in new[]{false,true}){
                var b=MixedShadeHistory(mode,dense,dense);
                if(mode=="separate"&&dense){
                    var store=new Store(Path.Combine(root,"karisik-gecis"));store.Save(b);
                    b=Store.Read(store.FileName);
                }
                var mem=b.Mind.Language;var links=Learned(b,'x').Concepts;
                int first,second;
                double gain=links.Tuning(mem.ContextFrequency,mem.VisualCodes,out first,out second);
                var support=links.Support.ToArray();
                var scene=new[]{ShadeItem(61,.5,2),ShadeItem(62,.5,2,2)};
                if(!dense)Array.Reverse(scene);
                PresentField(b,scene,b.ObservationTime+35);
                var decision=b.Action;var intent=b.Mind.Intention;int seed=b.Seed;
                int x=FieldProbe(b,"x"),y=FieldProbe(b,"y");
                if(mode=="separate"||mode=="half"){
                    var link=links.Alternations.Single();
                    if(gain>.3&&first==reference.Low&&second==reference.High&&x==61&&y==62&&
                        link.ToLow==reference.ToLow&&link.ToHigh==reference.ToHigh&&
                        link.LowOnly==reference.LowOnly&&link.HighOnly==reference.HighOnly)found++;
                }else if(second<0&&x<0&&y<0)uncertain++;
                if(support.SequenceEqual(links.Support)&&links.Support[VisualMap.Hue+4]==0&&
                    links.Support[VisualMap.Hue+5]==0&&mem.Valid(b.ObservationTime)&&
                    seed==b.Seed&&decision==b.Action&&intent==b.Mind.Intention)unchanged++;
            }
            Check(found==4,"Ayrı bir ara renk varken iki tonun bağlantısı açık sahnedeki kadar öğreniliyor ve yeni nesnelere aktarılıyor");
            Check(uncertain==14,"Örtüşme, eksik renk, tek yönlü değişim, eşzamanlı tonlar ve kesilen görüntülerde genelleme yapılmıyor");
            Check(unchanged==18,"Belirsiz alan yeni renk kanıtı vermiyor, okuma kararları ve sözcük desteklerini değiştirmiyor");
        }
        static void HueAlternationChecks(string root){
            HueVariationChecks(root);
            BoundedHueChecks();
            MixedHueEvidence();
            MixedHueLearning(root);
            SeparateHueChanges();
            MixedShadeTransfer(root);
            var b=ShadeHistory("both ways");var dense=ShadeHistory("both ways",true);
            var memory=b.Mind.Language;var links=Learned(b,'x').Concepts;
            var link=links.Alternations.Single();var repeated=Learned(dense,'x').Concepts.Alternations.Single();
            int first,other;
            double gain=links.Tuning(memory.ContextFrequency,memory.VisualCodes,out first,out other);
            Check(gain>.3&&first==link.Low&&other==link.High&&link.ToLow==repeated.ToLow&&
                link.ToHigh==repeated.ToHigh&&link.LowOnly==repeated.LowOnly&&link.HighOnly==repeated.HighOnly&&
                links.Mass==Learned(dense,'x').Concepts.Mass,
                "İki yönde birbirinin yerini alan tonlar birleşiyor, yinelenen kare ve sözcükler ek kanıt vermiyor");
            int controls=0;
            foreach(var mode in new[]{"one","both","change","far","reset"}){
                var single=ShadeHistory(mode);var lang=single.Mind.Language;
                Learned(single,'x').Concepts.Tuning(lang.ContextFrequency,lang.VisualCodes,out first,out other);
                if(other<0&&lang.Valid(single.ObservationTime))controls++;
            }
            Check(controls==5,"Tek taşıyıcı, beraber görünme, tek yönlü değişim, uzak renk ve kamera kesintisi birleşme sağlamıyor");

            var store=new Store(Path.Combine(root,"tonlar"));store.Save(b);
            var copy=Store.Read(store.FileName);var loaded=Learned(copy,'x').Concepts;
            Check(loaded.Alternations.Single().ToLow==link.ToLow&&
                Near(gain,loaded.Tuning(copy.Mind.Language.ContextFrequency,copy.Mind.Language.VisualCodes,out first,out other))&&
                first==link.Low&&other==link.High,"Tonların birlikte kullanımına ilişkin kanıt kayıttan geri geliyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Alternations").Remove();
            string path=store.FileName+".old";xml.Save(path);
            var legacy=Store.Read(path);var previous=Learned(legacy,'x').Concepts;
            previous.Tuning(legacy.Mind.Language.ContextFrequency,legacy.Mind.Language.VisualCodes,out first,out other);
            loaded.Alternations.Add(loaded.Alternations[0]);bool bad=!loaded.Valid(copy.Mind.Language.VisualCodes);
            loaded.Alternations.RemoveAt(1);loaded.Alternations[0].High=VisualMap.Width;
            bad&=!loaded.Valid(copy.Mind.Language.VisualCodes);
            loaded.Alternations[0].High=link.High;loaded.Alternations[0].ToHigh=Double.NaN;
            Check(bad&&!loaded.Valid(copy.Mind.Language.VisualCodes)&&other<0&&previous.Support.SequenceEqual(links.Support),
                "Eski kayda geçiş uydurulmuyor, yinelenen veya tutarsız ton bağları reddediliyor");

            int correct=0,seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
            var support=links.Support.ToArray();double before=link.ToLow;
            foreach(double hue in new[]{.31,.5,.69})foreach(bool reverse in new[]{false,true})
            for(int hidden=0;hidden<4;hidden++){
                var scene=new[]{ShadeItem(61,hidden==1?-1:hue,0),ShadeItem(62,hidden==2?-1:.65,1),
                    ShadeItem(63,hidden==3?-1:.5,0,3)};
                if(reverse)Array.Reverse(scene);
                PresentField(b,scene,b.ObservationTime+35);
                int expected=hidden==0||hidden==2?61:-1;
                if(FieldProbe(b,"xa")==expected&&FieldProbe(b,"axax")==expected&&
                    FieldProbe(b,"a")==-1&&FieldProbe(b,"x")==-1)correct++;
                At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
            }
            Check(correct==24&&seed==b.Seed&&decision==b.Action&&intent==b.Mind.Intention&&
                links.Support.SequenceEqual(support)&&link.ToLow==before,
                "24 yeni görünümde ton ile oran tek nesnede birleşiyor, eksik renk ve eşit adaylar belirsiz kalıyor");
            var view=b.Attention.Language;
            var middle=new[]{ShadeItem(61,.5,0),ShadeItem(62,.5,0,3)};
            PresentField(b,middle,b.ObservationTime+35);
            var turn=view.Begin(b,"ara");
            bool unresolved=turn.Field.Options(61)!=0&&!VisualMap.HasBand(turn.Field.Evidence[61],2);
            view.Discard(turn);
            Check(unresolved&&FieldProbe(b,"x")==61&&Association(b,'x')>.3,
                "İki ölçümü de aynı iki tona uyan ara ton sözü destekliyor, kesin renk olarak öğrenilmiyor");
            At(b,b.ObservationTime+.3);CameraView(b,new[]{ShadeItem(61,-1,0),middle[1]});
            Check(view.BoundKind(b.ObservationTime)==-1,"Renk kanıtı kaybolunca ara tona dayanan çıkarım taşınmıyor");

            var clear=ShadeHistory("both ways");var lang2=clear.Mind.Language;
            var narrow=Learned(clear,'x').Concepts;
            bool kept=false;
            for(int i=0;i<64;i++){
                FieldTrial(clear,new[]{ShadeItem(20+i%4,.34,i/4%2)},"x");
                FieldTrial(clear,new[]{ShadeItem(20+i%4,.66,i/4%2)},"y");
                if(i==0)kept=narrow.Tuning(lang2.ContextFrequency,lang2.VisualCodes,out first,out other)>.16&&other>=0;
            }
            Check(kept&&narrow.Tuning(lang2.ContextFrequency,lang2.VisualCodes,out first,out other)>.3&&
                first==link.Low&&other==-1,"Tek sapma bağı koparmıyor, kalıcı ayrım sözcüğün kapsamını yeniden daraltıyor");

            // Delay the decoder while a previously unreadable colour
            // clears. No later candidate set belongs to that earlier word.
            var late=ShadeHistory("both ways");var reader=late.Attention.Language;
            var obscured=new[]{ShadeItem(61,-1,0),middle[1]};
            PresentField(late,obscured,late.ObservationTime+35);
            var queued=reader.Begin(late,"önce");
            for(int n=0;n<2;n++){At(late,late.ObservationTime+.3);CameraView(late,middle);}
            reader.Recognized(late,queued,new[]{Symbol('x')}.ToList());
            Check(reader.BoundKind(late.ObservationTime)<0,"Sonraki iki ölçüm önceki sözün eksik tonunu doldurmuyor");
            reader.Discard(queued);
            int stable=0;
            foreach(int seedIndex in new[]{5,11,27,37}){
                var uneven=Fresh();var rng=new Random(seedIndex*971);
                for(int i=0;i<64;i++){
                    double shade=rng.Next(10)==0?.66:.34;
                    FieldTrial(uneven,new[]{ShadeItem(20+rng.Next(21)%7,shade,i%2)},"x");
                    FieldTrial(uneven,new[]{ShadeItem(20+(i*3)%7,.5,i%2,3)},"y");
                }
                PresentField(uneven,new[]{ShadeItem(61,.34,1),ShadeItem(62,.50,1,3)},uneven.ObservationTime+35);
                if(FieldProbe(uneven,"x")==61&&Association(uneven,'x')>.3)stable++;
            }
            Check(stable==4,"Nadir tonla kurulmamış bir genelleme güçlü tek ton bağını bastırmıyor");
        }
    }
}
