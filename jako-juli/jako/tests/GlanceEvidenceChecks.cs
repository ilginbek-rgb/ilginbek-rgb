using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void GlanceAssociationChecks(){
            int held=0,recovered=0,otherObject=0;
            foreach(string mode in new[]{"colour","contour","aspect","legacy"}){
                bool plain=mode=="aspect"||mode=="legacy",outline=mode=="contour";
                var b=plain?AttributeStudy(4,false):MixedLearning(false,false);
                if(mode=="legacy")foreach(var word in b.Mind.Language.Entries)word.Attributes.Concepts=new VisualLinks();
                char key=plain?'x':outline?'s':'i',prior=plain?'y':outline?'t':'j',stable=plain?'p':outline?'i':'s';
                Func<int,int,RoomItem> build=(id,value)=>{
                    var item=plain?Stimulus(id,value,-1):Cutout(id,outline?0:value,outline?value:0);
                    if(plain)item.VisibleExtent=new System.Drawing.SizeF(.3f,.6f);
                    item.X=id==61?-.6:.6;
                    return item;
                };
                var initial=build(61,1);var changed=build(61,0);var other=build(62,0);
                var view=b.Attention.Language;int band=outline?3:2;
                foreach(bool second in new[]{false,true})foreach(double step in new[]{1.25,.25}){
                    var start=second?new[]{initial,other}:new[]{initial};
                    var next=second?new[]{other,changed}:new[]{changed};
                    PresentField(b,start,b.ObservationTime+35);
                    double t=b.ObservationTime,original=Association(b,prior),unchanged=Association(b,stable);
                    if(original<=.2||unchanged<=.2)throw new Exception("Başlangıçta görsel bağ eksik");
                    int last=1+(int)(3*RoomVision.SamplePeriod/step);
                    VisualField frozen=null;
                    for(int i=1;i<=last;i++){
                        At(b,t+i*step);CameraView(b,next);
                        if(i==1)continue;
                        int seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                        if(i==2){
                            var turn=view.Begin(b,"geçiş");
                            frozen=turn.Field;view.Discard(turn);
                            if(frozen==null||!VisualMap.HasBand(frozen.Items[61],band)||VisualMap.HasBand(frozen.Evidence[61],band))
                                throw new Exception("Çelişkili özellik ayrılmadı");
                        }
                        double fit=Association(b,key);
                        if(i==last){
                            if(fit<=.2||VisualMap.HasBand(frozen.Evidence[61],band))throw new Exception("Bağımsız doğrulama kayboldu veya geçmişi değiştirdi");
                            recovered++;
                        }else if(second){
                            if(fit<=.2)throw new Exception("Ayrı nesnenin kanıtı kayboldu");
                            otherObject++;
                        }else{
                            if(fit!=0||Association(b,prior)!=0)throw new Exception("Doğrulanmamış görsel değişim sözcükle eşleşti · "+mode);
                            held++;
                        }
                        if(!Near(Association(b,stable),unchanged)||!Near(Association(b,key),fit)||
                            seed!=b.Seed||intent!=b.Mind.Intention||action!=b.Action||goal!=b.Target)
                            throw new Exception("Görsel bağın okunması sağlam özelliği veya kararı etkiledi");
                    }
                }
            }
            Check(held==64,"64 belirsiz ölçümde renk ve dış hat için eski veya yeni değere sözcük desteği verilmiyor");
            Check(otherObject==64,"Bir nesnedeki çelişki aynı özelliği taşıyan başka nesnenin görsel desteğini kesmiyor");
            Check(recovered==16,"16 dizide yeni özellik bağımsız karelerle doğrulanıyor, önceki görsel kayıt değişmiyor");
        }
        static void GlanceEvidenceChecks(){
            GlanceAssociationChecks();
            int paths=0,isolated=0,snapshots=0;
            foreach(bool reversed in new[]{false,true}){
                var b=MixedLearning(reversed,false);var view=b.Attention.Language;
                string keys=reversed?"ks":"is";
                var mem=b.Mind.Language;
                var links=mem.Entries.SelectMany(w=>w.Concepts.Support).ToArray();
                var intent=b.Mind.Intention;var action=b.Action;
                foreach(bool contour in new[]{false,true})
                foreach(bool swap in new[]{false,true})
                foreach(double step in new[]{1.25,1.65,.125}){
                    // The initial two candidates are equally good. Only one
                    // of their features appears to change in the same patch.
                    var start=new[]{Cutout(61,0,0),Cutout(62,0,0),Cutout(63,2,2)};
                    var changed=new[]{start[0],Cutout(62,contour?0:1,contour?1:0),start[2]};
                    if(swap)Array.Reverse(changed);
                    PresentField(b,start,b.ObservationTime+35);
                    double t=b.ObservationTime;
                    int band=contour?3:2,other=5-band;
                    for(int i=1;i<=2;i++){At(b,t+step*i);CameraView(b,changed);}
                    for(int i=0;i<20;i++)CameraView(b,changed);
                    int seed=b.Seed;
                    if(FieldProbe(b,keys)!=-1||b.Seed!=seed)throw new Exception("Kısa değişim rakibi eledi veya seçim yaptı");
                    var turn=view.Begin(b,"aday");
                    var f=turn.Field;
                    if(f==null||!VisualMap.HasBand(f.Items[62],band)||VisualMap.HasBand(f.Evidence[62],band)||
                        !VisualMap.HasBand(f.Evidence[62],other)||!f.Incomplete[band]||f.Incomplete[other])
                        throw new Exception("Çelişki yanlış görsel özelliği etkiledi");
                    var channels=Enumerable.Range(VisualMap.Hue,VisualMap.Width-VisualMap.Hue)
                        .Where(j=>VisualMap.Band(j)==band);
                    int prior=channels.Single(j=>f.Items[61][j]>0);
                    int altered=channels.Single(j=>f.Items[62][j]>0);
                    var trial=new VisualLinks();trial.Observe(f);
                    if(trial.Samples(altered)!=0||trial.Support[altered]!=0||trial.Support[prior]!=1||
                        trial.Located[prior-VisualMap.Aspect]!=0)
                        throw new Exception("Çelişki görsel bağ için olumlu veya olumsuz deneyim sayıldı");
                    isolated++;
                    int last=step<1?31:4;
                    for(int i=3;i<=last;i++){
                        At(b,t+step*i);CameraView(b,changed);
                        if(i<last&&step!=1.25&&FieldProbe(b,keys)!=-1)
                            throw new Exception("Örtüşen iki ölçüm veya sık örnekleme bağımsız kanıt oldu");
                    }
                    if(step==1.25){
                        view.Recognized(b,turn,keys.Select(Symbol).ToList());
                        if(view.BoundKind(b.ObservationTime)!=-1||VisualMap.HasBand(f.Evidence[62],band))
                            throw new Exception("Geç çözümleme daha sonraki görüntüyle eski sözü tamamladı");
                        snapshots++;
                    }
                    view.Discard(turn);
                    seed=b.Seed;
                    if(FieldProbe(b,keys)!=61||b.Seed!=seed)throw new Exception("Süren yeni özellik doğrulanamadı veya seçim yapıldı");
                    paths++;
                }
                if(intent!=b.Mind.Intention||action!=b.Action||
                    !links.SequenceEqual(mem.Entries.SelectMany(w=>w.Concepts.Support)))
                    throw new Exception("Sözcük aktarımı eylem seçimine veya öğrenilen ağırlıklara karıştı");
            }
            Check(paths==24,"24 karşılaşmada renk ve biçim çelişkisi ayrı izleniyor, kalıcı değişim bağımsız karelerle doğrulanıyor");
            Check(isolated==24,"Belirsiz özellik gözlenmiş uyumsuzluk ya da tek nesnenin kanıtı sayılmıyor");
            Check(snapshots==8,"Sesin geç çözümlenmesi sözcüğe sonradan doğrulanan bir özellik eklemiyor");
            GlanceContinuityChecks();
        }

        static void GlanceContinuityChecks(){
            var b=MixedLearning(false,false);
            int correct=0;
            for(int path=0;path<7;path++){
                var start=new[]{Cutout(61,0,0),Cutout(62,1,0),Cutout(63,0,1)};
                var next=new[]{Cutout(61,1,0),Cutout(62,0,0),start[2]};
                if(path==1)next[0].X=next[1].X=.4;
                if(path==2){next[0]=start[0];next[1]=Cutout(62,1,1);}
                if(path==3){next[0]=start[0];next[1]=start[1];next[2]=Cutout(63,2,1);}
                PresentField(b,start,b.ObservationTime+35);
                double t=b.ObservationTime;
                if(path==4)b.Attention.Language.NewCameraSeries(t);
                if(path==5)for(int i=1;i<=3;i++){
                    At(b,t+i*1.25);
                    CameraView(b,new[]{MaskCue(Cutout(61,0,0),1),MaskCue(Cutout(62,1,0),1),start[2]});
                }
                double a=b.ObservationTime;
                At(b,a+1.25);CameraView(b,next);
                // A late second frame must be dated from the capture.
                double lag=path==6?1.8:0;
                At(b,a+2.5+lag);CameraView(b,next,lag);
                int expected=path==0||path==6?-1:path==2||path==3?61:62;
                if(FieldProbe(b,"is")!=expected)throw new Exception("Görsel süreklilik yolu "+path);
                if(path==0){
                    PresentField(b,start,b.ObservationTime+1.25);
                    if(FieldProbe(b,"is")!=61)throw new Exception("Önceki renk geri gelince çelişki sürdü");
                }
                correct++;
            }
            Check(correct==7,"Yer değişimi, yeni kamera dizisi ve eksik geçmiş ayrılıyor, sağlam özellik ve geri dönen ölçüm kullanılabiliyor");
            int formats=0;
            foreach(bool legacy in new[]{false,true}){
                var bird=AttributeStudy(4,false);
                if(legacy)Learned(bird,'x').Attributes.Concepts=new VisualLinks();
                var pair=new[]{Stimulus(61,0,-1),Stimulus(62,0,-1)};
                var shifted=new[]{pair[0],Stimulus(62,1,-1)};
                foreach(var item in pair.Concat(shifted))item.VisibleExtent=new System.Drawing.SizeF(.3f,.6f);
                PresentField(bird,pair,bird.ObservationTime+35);
                PresentField(bird,shifted,bird.ObservationTime+1.25);
                if(FieldProbe(bird,"xp")!=-1)throw new Exception("Renk çelişkisi eski kanaldan geçti");
                PresentField(bird,shifted,bird.ObservationTime+1.25);
                if(FieldProbe(bird,"xp")!=61)throw new Exception("Eski renk bağı geriye dönemedi");
                formats++;
            }
            Check(formats==2,"Yeni ve eski renk bağlarında aynı ölçüm çelişkisi korunuyor");
        }
    }
}
