using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum CarrierHistory { Clear, Hidden, Shared, Prior, Return, Single }

        static VisualField CarrierField(int band,int id,bool hidden,bool shared,bool reversed,bool positive){
            var x=new double[VisualMap.Width];var y=new double[VisualMap.Width];
            x[id]=1;y[50]=1;
            x[band+(positive?0:1)]=1;
            if(!positive||!hidden)y[band+(positive&&shared?0:1)]=1;
            var items=new Dictionary<int,double[]>();
            if(reversed)items[50]=y;
            items[id]=x;
            if(!reversed)items[50]=y;
            return new VisualField(items,null,null);
        }

        static void VisualAttributionChecks(){
            int count=0,unique=0,unknown=0,known=0;
            foreach(CarrierHistory history in Enum.GetValues(typeof(CarrierHistory)))
            foreach(int band in new[]{VisualMap.Aspect,VisualMap.Hue,VisualMap.Shape})
            foreach(int n in new[]{8,16,32,64})foreach(int width in new[]{2,3,4,6})
            foreach(bool order in new[]{false,true}){
                var links=new VisualLinks();var bg=new VisualLinks();int j=band-VisualMap.Aspect;
                for(int i=0;i<n;i++){
                    bool hidden=history==CarrierHistory.Hidden||history==CarrierHistory.Prior&&i>=6||
                        history==CarrierHistory.Return&&i<n-6;
                    int id=history==CarrierHistory.Single?20:20+i%width;
                    var scene=CarrierField(band,id,hidden,history==CarrierHistory.Shared,order,true);
                    var other=CarrierField(band,id,false,false,!order,false);
                    double located=links.Located[j],balance=links.Balance[j];byte owner=links.Owner[j];
                    links.Observe(scene);bg.Observe(scene);bg.Observe(other);
                    if(hidden&&(located!=links.Located[j]||balance!=links.Balance[j]||owner!=links.Owner[j]))
                        throw new Exception("Gizli rakip konum kanıtını değiştirdi");
                }
                int channel;double tuning=links.Tuning(bg,out channel);
                bool transferable=history==CarrierHistory.Clear||history==CarrierHistory.Prior||history==CarrierHistory.Return;
                if(!Near(links.Support[band],links.Mass)||!Near(links.Samples(band),links.Mass)||channel!=band||
                    (transferable?tuning<=.1:tuning!=0))throw new Exception("Özellik ve taşıyıcı karıştı "+history);
                if(history==CarrierHistory.Hidden&&links.Located[j]==0)unknown++;
                if(history==CarrierHistory.Clear&&tuning>.1)unique++;
                if((history==CarrierHistory.Prior||history==CarrierHistory.Return)&&tuning>.1)known++;
                count++;
            }
            Check(count==576&&unknown==96&&unique==96&&known==192,
                "576 görsel geçmişte özellik görünür kalıyor, belirsiz taşıyıcı konum oyu kazanmıyor, açık örneklerle bağ kurulabiliyor");
            PartialCarrierTransitions();
            IndependentCarrierBands();
        }

        static void PartialCarrierTransitions(){
            int n=0;
            foreach(bool hue in new[]{true,false})foreach(bool dense in new[]{false,true}){
                var b=Fresh();var m=b.Mind.Language;int index=0;
                double located=0;var seed=b.Seed;var action=b.Action;
                int[] length={16,8,48,64};
                for(int phase=0;phase<length.Length;phase++){
                    for(int i=0;i<length[phase];i++)PartialFieldPair(b,hue,i,false,phase==0||phase==2,phase==3,dense);
                    var word=Learned(b,'x').Concepts;int channel;
                    double strength=word.Tuning(m.ContextFrequency,out channel);
                    if(phase==0)index=channel;
                    if(VisualMap.Band(index)!=(hue?2:3)||!m.Valid(b.ObservationTime))
                        throw new Exception("Görünen özellik kayboldu");
                    double here=word.Located[index-VisualMap.Aspect];
                    if(phase==0&&(here!=0||strength!=0||word.Support[index]<11)||
                        phase==1&&(here<6||strength<.35)||
                        phase==2&&(here!=located||strength<.35||word.Support[index]<23)||
                        phase==3&&(here>=1||strength>.05))
                        throw new Exception("Örtülme ve gerçek değişim ayrılmadı "+hue+" / "+phase);
                    located=here;
                }
                if(seed!=b.Seed||action!=b.Action||b.VocalMotif!=0)throw new Exception("Görsel öğrenme seçime yazdı");
                n++;
            }
            Check(n==4,"Renk ve dış hatta örtülü başlangıç, açık kanıt, yeniden örtülme ve gerçek karşı kanıt ayrı işleniyor");
        }

        static void IndependentCarrierBands(){
            int n=0;
            foreach(int hidden in new[]{VisualMap.Aspect,VisualMap.Hue,VisualMap.Shape})
            foreach(int open in new[]{VisualMap.Aspect,VisualMap.Hue,VisualMap.Shape}){
                if(open==hidden)continue;
                var links=new VisualLinks();
                for(int i=0;i<16;i++){
                    int id=20+i%4;var field=CarrierField(hidden,id,true,false,false,true);
                    field.Items[id][open]=1;field.Items[50][open+1]=1;
                    links.Observe(new VisualField(field.Items,null,null));
                }
                int h=hidden-VisualMap.Aspect,o=open-VisualMap.Aspect;
                if(links.Located[h]!=0||links.Located[o]<11||!Near(links.Support[open],links.Support[hidden]))
                    throw new Exception("Bir nitelikteki eksik ölçüm diğerini bastırdı");
                // Even with a third, occluded item, two visible maxima
                // establish a tie and must advance the location clock.
                var tie=CarrierField(open,20,false,true,false,true);
                tie.Items[51]=new double[VisualMap.Width];tie.Items[51][51]=1;
                double before=links.Located[o];links.Observe(new VisualField(tie.Items,null,null));
                if(!Near(links.Located[o],.96*before))throw new Exception("Gözlenen eşitlik atlandı");
                n++;
            }
            Check(n==6,"Altı özellik çiftinde sağlam ölçüm korunuyor, iki görünür eşit taşıyıcıya üçüncü nesne fazladan oy vermiyor");
        }
    }
}
