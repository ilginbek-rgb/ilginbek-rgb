using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // The anchor shows the form under test in the first view and a
        // different form in the second. Its own hue never overlaps the
        // three alternatives. A zero mask denotes a completely blank hue.
        static FeatureLayout CrossLayout(int band,int mask,int form,bool first){
            var anchor=VisualMap.ClassOnly(20);var rival=VisualMap.ClassOnly(21);
            anchor[VisualMap.Hue+4]=1;
            anchor[band+(first?1:0)]=1;
            if(form>=0)rival[band+form]=1;
            if(mask==1||mask==2||mask==4)rival[VisualMap.Hue+mask/2]=1;
            var field=new VisualField(new Dictionary<int,double[]>{{20,anchor},{21,rival}},null,null);
            if((mask&(mask-1))!=0)field.HueOptions=new Dictionary<int,uint>{{21,(uint)mask}};
            return field.Layout;
        }

        static void CrossViewBounds(){
            int checkedPairs=0;
            foreach(int band in new[]{VisualMap.Aspect,VisualMap.Shape})
            foreach(int start in new[]{-1,0,1})foreach(int end in new[]{-1,0,1})
            for(int a=0;a<8;a++)for(int b=0;b<8;b++){
                var before=CrossLayout(band,a,start,true);
                var after=CrossLayout(band,b,end,false);
                var rivals=after.TiedRivals(before).ToArray();
                var expected=new HashSet<int>();
                // Explicit exchanges and visible final pairs have their
                // own paths. Here both the split and the join are hidden.
                bool hiddenSplit=start!=1&&(a==0||(a&(a-1))!=0);
                bool hiddenJoin=end!=0&&(end<0||b==0||(b&(b-1))!=0);
                if(hiddenSplit&&hiddenJoin&&(a!=0||b!=0))for(int h=0;h<3;h++){
                    if(a!=0&&(a&(1<<h))==0||b!=0&&(b&(1<<h))==0)continue;
                    expected.Add(FeatureLayout.Key(VisualMap.Hue+h,band+1));
                }
                if(rivals.Length!=expected.Count||!expected.SetEquals(rivals)||
                    rivals.Any(k=>after.Candidate(k)!=-1||!before.HiddenSplit(k)))
                    throw new Exception("Görüntüler arası rakip "+band+" "+a+" "+b+" "+start+" "+end);
                checkedPairs++;
            }
            Check(checkedPairs==1152,"1.152 karşılaştırmada renk seçenekleri ve örtülü biçimler yalnız mümkün rakipleri koruyor");
        }

        static Bird CrossViewHistory(bool outline,bool tiedAfter,bool dense,int period){
            var b=Fresh();
            Func<int,double,int,int,RoomItem> build=(id,tone,shape,offset)=>RivalItem(outline,id,tone,shape,offset);
            foreach(int side in new[]{3,0})foreach(double tone in new[]{.34,.66})
                FieldTrial(b,new[]{build(52,tone,2,side)},"w",dense);
            for(int i=0;i<24;i++){
                int k=20+i%6,s=35+i%7;
                bool masked=i%period==0;
                var before=new[]{build(k,.34,1,0),build(s,masked?.50:.34,0,3)};
                var after=new[]{build(k,.34,0,0),build(s,masked&&tiedAfter?.50:.34,1,3)};
                if(masked){
                    after[1].Contour=null;
                    Array.Clear(after[1].Attributes,Appearance.Hues,3);
                }
                if(i%2==0)Array.Reverse(before);
                if(i%3==0)Array.Reverse(after);
                FieldTrial(b,before,dense?"yzyz":"yz",dense);
                FieldTrial(b,after,dense?"xzxz":"xz",dense);
            }
            return b;
        }

        static void CrossViewRivalChecks(string dir){
            CrossViewBounds();
            int held=0,isolated=0,saved=0,recovered=0;
            foreach(bool outline in new[]{false,true})foreach(bool tiedAfter in new[]{false,true})
            foreach(bool dense in new[]{false,true})foreach(int period in new[]{1,2}){
                var b=CrossViewHistory(outline,tiedAfter,dense,period);
                var links=Learned(b,'x').Concepts;
                var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;var target=b.Target;
                int h,f;double mass=links.Mass;
                var rivals=links.Conjunctions.Where(p=>p.Uncertain>0).ToArray();
                if(rivals.Length==(tiedAfter?2:1)&&rivals.Any(p=>Near(p.Uncertain+p.Contrast,mass))&&
                    rivals.All(p=>Near(p.Joined,p.Contrast)&&p.JoinedUncertain==0)&&
                    links.JointTuning(out h,out f)==0&&QueryRivals(b,outline,61,62)==-1&&
                    b.Seed==seed&&b.Action==decision&&b.Mind.Intention==intent&&b.Target==target&&
                    links.Mass==mass&&b.Mind.Language.Valid(b.ObservationTime))held++;
                if(period==1){
                    if(rivals.Length>0&&rivals.All(p=>Near(p.Uncertain,mass)&&p.Owner==0&&
                        p.Joined==0&&p.Contrast==0&&p.Balance==0))isolated++;
                    if(!dense){
                        var store=new Store(Path.Combine(dir,"farkli-kanallar-"+outline+"-"+tiedAfter));
                        store.Save(b);var copy=Store.Read(store.FileName);
                        var restored=Learned(copy,'x').Concepts;
                        if(restored.Conjunctions.Count(p=>p.Owner==0&&Near(p.Uncertain,mass))==(tiedAfter?2:1)&&
                            restored.JointTuning(out h,out f)==0&&QueryRivals(copy,outline,65,66)==-1)saved++;
                    }
                }
                // Restoring both channels still leaves two equal readings.
                // Only later exchanges change one pairing independently.
                RivalExchange(b,outline,24,6,0,dense);
                if(links.JointTuning(out h,out f)!=0)throw new Exception("İki eşit açıklama ayrıştı");
                RivalExchange(b,outline,30,18,0,dense,true);
                if(links.JointTuning(out h,out f)>.6&&QueryRivals(b,outline,64,63)==64&&
                    b.Mind.Language.Valid(b.ObservationTime))recovered++;
            }
            Check(held==16,"Önce renk, sonra biçim belirsizleştiğinde tek bir nesneye işaret eden yanıltıcı bağ oluşmuyor");
            Check(isolated==8&&saved==4,"Farklı görüntülerde kalan ipuçları birleşim veya taşıyıcı kazanmadan kayda dönüyor");
            Check(recovered==16,"Ayırt edici sonraki karşılaştırmalar sözcük bağını yeni bir taşıyıcıya aktarıyor");
        }
    }
}
