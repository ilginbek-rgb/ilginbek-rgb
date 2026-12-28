using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Complete the hidden features in all possible ways without
        // consulting the learned association or the layout under test.
        static bool CanSplit(int[] hues,int[] forms,int n=0,bool colour=false,bool shape=false){
            if(n==hues.Length)return colour&&shape;
            foreach(int h in new[]{1,2,4})if((hues[n]&h)!=0)
            foreach(int f in new[]{1,2})if((forms[n]&f)!=0&&!(h==1&&f==1))
                if(CanSplit(hues,forms,n+1,colour||h==1,shape||f==1))return true;
            return false;
        }
        static void SplitBounds(){
            int checkedLayouts=0,hidden=0;
            int[] masks={1,2,5,6,7};
            foreach(int form in new[]{VisualMap.Aspect,VisualMap.Shape})for(int serial=0;serial<15*15*15;serial++){
                var items=new Dictionary<int,double[]>();var options=new Dictionary<int,uint>();
                var hues=new int[3];var forms=new int[3];int value=serial;
                for(int n=0;n<3;n++,value/=15){
                    int id=20+n;var code=VisualMap.ClassOnly(id);items[id]=code;
                    int h=hues[n]=masks[value%5],f=forms[n]=1+value/5%3;
                    if(h<3)code[VisualMap.Hue+h-1]=1;
                    else if(h!=7)options[id]=(uint)h;
                    if(f<3)code[form+f-1]=1;
                }
                var field=new VisualField(items,null,null){HueOptions=options};
                var layout=field.Layout;if(layout==null)continue;
                int key=FeatureLayout.Key(VisualMap.Hue,form);
                bool possible=CanSplit(hues,forms);
                bool obscured=!hues.Contains(1)||!forms.Contains(1);
                if(layout.HiddenSplit(key)!=(possible&&obscured)||layout.Splits.Contains(key)!=(possible&&!obscured))
                    throw new Exception("Olası ayrım "+form+" / "+serial);
                checkedLayouts++;if(obscured&&possible)hidden++;
            }
            Check(checkedLayouts==5096&&hidden==1620,
                "5.096 sahnede olası ayrımlar tüm tamamlamalarla uyumlu, 1.620 belirsiz ayrım gözlem sayılmıyor");
        }
        // Only the earlier view is ambiguous. A late clear measurement of
        // the second object cannot settle its colour back in that view.
        static void RivalExchange(Bird b,bool outline,int start,int count,int cadence,bool dense,
            bool varied=false,int bothUntil=0,double hidden=.50){
            Func<int,double,int,int,RoomItem> build=(id,tone,shape,offset)=>RivalItem(outline,id,tone,shape,offset);
            if(start==0)foreach(int side in new[]{3,0})foreach(double tone in new[]{.34,.66})
                FieldTrial(b,new[]{build(52,tone,2,side)},"w",dense);
            for(int i=start;i<start+count;i++){
                int k=20+i%6,s=35+i%7,f=varied?1+(i/2)%2:1;
                double hue=varied&&i%2==1?.66:.34;
                bool masked=cadence>0&&i%cadence==0;
                var before=new[]{build(k,.34,f,0),build(s,masked?hidden:hue,0,3)};
                var after=new[]{build(k,.34,0,0),build(s,masked&&i<bothUntil?hidden:hue,f,3)};
                if(i%2==0)Array.Reverse(before);
                if(i%3==0)Array.Reverse(after);
                FieldTrial(b,before,dense?"yzyz":"yz",dense);
                FieldTrial(b,after,dense?"xzxz":"xz",dense);
            }
        }
        static int QueryRivals(Bird b,bool outline,int k,int s){
            var field=new[]{RivalItem(outline,k,.34,0,0),RivalItem(outline,s,.34,1,3)};
            if(k%2==0)Array.Reverse(field);
            PresentField(b,field,b.ObservationTime+35);
            int result=FieldProbe(b,"x");
            At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
            return result;
        }
        static void HiddenSplitChecks(string dir){
            SplitBounds();
            TiedRivalChecks(dir);
            int withheld=0,resumed=0;
            foreach(bool outline in new[]{true,false})foreach(int cadence in new[]{0,1,2,3})
            foreach(bool dense in new[]{false,true}){
                var b=Fresh();RivalExchange(b,outline,0,24,cadence,dense);
                var word=Learned(b,'x').Concepts;
                int h,f;var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
                double before=word.Mass;
                var rival=word.Conjunctions.OrderByDescending(p=>p.Uncertain).First();
                // Both readings fit every clear comparison. Removing colour
                // from just one side cannot make the other reading unique.
                if(word.JointTuning(out h,out f)!=0||QueryRivals(b,outline,61,62)!=-1||
                    !Near(rival.Contrast+rival.Uncertain,word.Mass)||!Near(rival.Joined,word.Mass)||
                    !Near(rival.JoinedUncertain,rival.Uncertain)||(cadence==0)!=(rival.Uncertain==0)||
                    (cadence==1&&(rival.Contrast!=0||rival.Owner!=0||rival.Balance!=0))||
                    seed!=b.Seed||decision!=b.Action||intent!=b.Mind.Intention||word.Mass!=before)
                    throw new Exception("Eksik karşılaştırma tek yoruma dönüştü");
                withheld++;
                RivalExchange(b,outline,24,1,0,dense,true);
                if(word.JointTuning(out h,out f)!=0)throw new Exception("İlk tekrar belirsizliği sildi");
                RivalExchange(b,outline,25,11,0,dense,true);
                if(word.JointTuning(out h,out f)>.6&&QueryRivals(b,outline,64,63)==64&&
                    b.Mind.Language.Valid(b.ObservationTime))resumed++;
            }
            Check(withheld==16,"Önceki görüntüde tek bir rakibin tonunu örtmek birleşimi kanıtlamıyor, yeni nesneler belirsiz kalıyor");
            Check(resumed==16,"Daha sonra ayırt edici karşılaştırmalar görüldüğünde yeni taşıyıcıya aktarım gerçekleşiyor");

            var bird=Fresh();RivalExchange(bird,true,0,24,2,false);
            var store=new Store(Path.Combine(dir,"ayrim"));store.Save(bird);
            var copy=Store.Read(store.FileName);var links=Learned(copy,'x').Concepts;
            var saved=links.Conjunctions.Single(p=>p.Uncertain>0);
            double overlap=saved.JoinedUncertain;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("VisualConjunction").Attributes("JoinedUncertain").Remove();
            string legacy=store.FileName+".old";xml.Save(legacy);
            var prior=Store.Read(legacy);
            Check(overlap>0&&Near(overlap,saved.Uncertain)&&QueryRivals(copy,true,66,67)==-1&&
                Learned(prior,'x').Concepts.Conjunctions.All(p=>p.JoinedUncertain==0)&&
                QueryRivals(prior,true,67,66)==-1,"Görülen birleşimin belirsiz karşılaştırmayla ortak payı korunuyor, eski kayda eklenmiyor");
            var map=copy.Mind.Language.VisualCodes;
            bool rejected=true;
            foreach(double bad in new[]{double.NaN,-.01,overlap+.01}){
                saved.JoinedUncertain=bad;rejected&=!links.Valid(map);
            }
            saved.JoinedUncertain=overlap;
            saved.Joined-=.1;
            Check(rejected&&!links.Valid(map),"Ölçülen birleşimi veya belirsizlik payını aşan ortak kanıt reddediliyor");
        }
    }
}
