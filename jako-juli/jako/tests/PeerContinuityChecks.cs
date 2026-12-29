using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PeerContinuityChecks(string dir){
            var bird=Fresh();var mem=bird.Mind.Peers;bird.Time=1000;
            var seed=bird.Seed;var intent=bird.Mind.Intention;var action=bird.Action;
            var first=new PlumageMemory{Colors=Grey(0,0).Colors,Encounters=5,LastSeen=20};
            mem.Known.Add(first);
            for(int i=1;i<12;i++)mem.Known.Add(new PlumageMemory{Colors=Grey(0,0).Colors,LastSeen=20+i});
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            var track=new FlockTracker();PlumageMemory learned=null;
            for(int k=0;k<11;k++){
                var patch=Grey(410,0);patch.Colors=new double[]{0,0,0,1,0,0,0,0,0,0};
                patch.CapturedUtc=origin.AddMilliseconds(50*k);
                track.Update(new[]{patch},.05*k);
                if(track.Visible.Length!=0)learned=mem.Identify(track.Visible.Single(),null,new PlumageMemory[0],true);
                if(k<8&&learned!=null)throw new Exception("Yüksek kare hızı erken kimlik oluşturdu");
            }
            Check(learned!=null&&mem.Known.Count==13&&mem.Known.Contains(first)&&track.Visible[0].PigmentSamples==3,
                "Saniyede yirmi kare tutarlı ölçümleri biriktirir, on üçüncü görünüm ilk izi silmez");
            var store=new Store(dir);store.Save(bird);var restored=Store.Read(store.FileName);
            Check(restored.Mind.Peers.Known.Count==13&&restored.Mind.Peers.Known[0].Encounters==5,
                "On ikiyi aşan tüy görünümlerinin ilk ve son kayıtları birlikte geri yüklenir");
            foreach(bool rapidMesh in new[]{true,false}){
                var eye=new EyeFlock();
                for(int i=0;i<8;i++){
                    var t=origin.AddMilliseconds(i*550);var remote=Grey(210,0);remote.MeshSample=true;
                    var local=Grey(500,0);var slow=origin.AddMilliseconds(2200*(i/4));
                    remote.CapturedUtc=rapidMesh?t:slow;local.CapturedUtc=rapidMesh?slow:t;
                    var scene=new SpatialFrame(EyeSample(0),t){HasMesh=true,Body=remote.Bounds,MeshAt=remote.CapturedUtc,Evidence=new EyeEvidence()};
                    scene.Evidence.Birds.Add(remote);scene.Evidence.Birds.Add(local);
                    eye.Observe(scene);
                }
                Check(eye.Visible.Length==2&&eye.Visible.Single(p=>p.Sight.MeshSample==rapidMesh).Hits==8&&
                    eye.Visible.Single(p=>p.Sight.MeshSample!=rapidMesh).Hits==2,
                    "3B ve 2B kaynakların bağımsız alım saatleri korunur · hızlı 3B "+rapidMesh);
                eye.Observe(new SpatialFrame(EyeSample(180),origin.AddSeconds(5)){Evidence=new EyeEvidence()});
                Check(eye.Visible.Length==0,"Görüşten çıkış tekrar çizilen bir kuş izi bırakmaz");
            }
            foreach(int step in new[]{250,1000,2000}){
                var profile=new PlumageMemory{Colors=Grey(0,0).Colors};
                var moving=new PeerTrack{Sight=Grey(0,0),Samples=8};
                moving.Movement[0]=.4;
                for(int i=0;i<=12000;i+=step){
                    moving.Sight.CapturedUtc=origin.AddMilliseconds(i);
                    for(int j=0;j<15;j++)profile.See(moving,120+i/1000.0);
                }
                Check(profile.MotionSamples==7&&profile.Encounters==1&&Near(profile.Movement[0],.4),
                    "Aynı süre ve hareket farklı örnekleme hızlarında yedi bağımsız ölçüm verir · "+step);
            }
            Check(seed==bird.Seed&&intent==bird.Mind.Intention&&action==bird.Action,"Görsel kimlik belleği niyet, seçim ve hareket üretmez");
            PartialIdentityChecks();
            RegionalMotionChecks(dir);
            PeerEvidenceChecks();
            RegionalCallChecks();
            PeerPigmentChecks();
            HeldPlumageChecks();
            CallRepertoireChecks(dir);
        }

        static ParrotSight TimedView(ParrotSight source,int ms){
            return new ParrotSight{Bounds=source.Bounds,MeshSample=source.MeshSample,Surface=source.Surface,
                Colors=source.Colors,CapturedUtc=CameraEpoch.AddMilliseconds(ms)};
        }
        static void RegionalMotionChecks(string dir){
            int paths=0;
            var bird=Fresh();var seed=bird.Seed;var intent=bird.Mind.Intention;
            for(int source=0;source<3;source++){
                var views=new[]{"mask","head","still"}.ToDictionary(mode=>mode,
                    mode=>PlumageView(10,source,mode).Evidence.Birds.Single());
                var tracker=new FlockTracker();
                var profile=new PlumageMemory{Colors=views["still"].Colors,MotionSamples=5};
                profile.Movement[4]=.8;
                for(int n=0;n<=66;n++){
                    // Broad frames bracket a real interruption of the head only.
                    string mode=n<=60&&n%2==1?"mask":n>60&&n%4>=2?"head":"still";
                    var item=TimedView(views[mode],100*n);
                    tracker.Update(new[]{item},100+n*.1);
                    if(n==0)continue;
                    var t=tracker.Visible.Single();
                    profile.See(t,100+n*.1);
                    if(n==60&&(!Near(profile.Movement[4],.8)||!profile.RegionSamples.SequenceEqual(new[]{8,5,8})||
                        !Near(profile.MotionMatch(t),5/6.0)))throw new Exception("Örtülen baş, hareketsiz baş olarak öğrenildi");
                    if(n>=62&&(t.Movement[4]<.99||((t.MotionMask&PeerTrack.Head)!=0)!=(n==66)))
                        throw new Exception("Görünmeyen aralık ilk geçerli baş ölçümlerini seyreltti");
                }
                if(!profile.RegionSamples.SequenceEqual(new[]{9,6,9})||!Near(profile.Movement[4],5/6.0))
                    throw new Exception("Açılan bölgenin ağırlığı kendi ölçüm sayısından gelmedi");
                bird.Mind.Peers.Known.Add(profile);paths++;
            }
            Check(paths==3&&bird.Seed==seed&&bird.Mind.Intention==intent,
                "Üç izdüşümde örtülü baş önceki hareketi silmiyor, gövde bağımsız öğreniliyor ve açılan baş kendi ağırlığıyla dönüyor");
            var old=new PlumageMemory{Colors=Grey(0,0).Colors,MotionSamples=8};
            bird.Mind.Peers.Known.Add(old);
            var store=new Store(Path.Combine(dir,"regional-motion"));store.Save(bird);
            var recovered=Store.Read(store.FileName).Mind.Peers;
            var partial=recovered.Known.First();
            bool restored=recovered.Valid()&&recovered.Known.Last().RegionSamples==null&&
                partial.RegionSamples.SequenceEqual(new[]{9,6,9})&&Near(partial.Movement[4],5/6.0);
            foreach(var bad in new[]{new[]{1,2},new[]{1,-1,0},new[]{9,10,9}}){
                partial.RegionSamples=bad;
                if(recovered.Valid())throw new Exception("Geçersiz yerel hareket sayacı kabul edildi");
            }
            var other=new PlumageMemory{Colors=old.Colors,MotionSamples=8,RegionSamples=new[]{8,0,8}};
            var visible=TrainingPartner();Array.Clear(visible.Movement,0,6);visible.Movement[4]=.3;
            var alternatives=new PeerMemory();alternatives.Known.Add(old);alternatives.Known.Add(other);
            Check(restored&&alternatives.Identify(visible,null,new PlumageMemory[0],false)==null,
                "Yerel sayaçlar kayıtla korunuyor, eski ölçümler okunuyor ve eksik geçmiş benzer iki adaydan birine üstünlük sağlamıyor");

            var full=PlumageView(10,0,"still").Evidence.Birds.Single();
            int timing=0;
            foreach(int step in new[]{10,20,25,30,40,50,60,70,75,80,90,100})foreach(int offset in new[]{0,1}){
                var tracker=new FlockTracker();var profile=new PlumageMemory{Colors=full.Colors};
                int previous=0;
                for(int ms=0;ms<=13500;ms+=step){
                    tracker.Update(new[]{TimedView(full,ms)},ms*.001);
                    if(ms==0||ms/step%2!=offset)continue;
                    var t=tracker.Visible.Single();int count=profile.MotionSamples;
                    profile.See(t,100+ms*.001);
                    if(profile.MotionSamples>count&&previous==t.Samples)
                        throw new Exception("Yeni poz olmadan hareket penceresi ilerledi");
                    previous=t.Samples;
                }
                if(profile.MotionSamples==7&&profile.RegionSamples==null)timing++;
            }
            Check(timing==24,"24 farklı okuma zamanlamasında her hareket penceresi yeni bir duruşla açılıyor");
        }

        static void RegionalCallChecks(){
            int paths=0;
            for(int source=0;source<3;source++){
                var views=new[]{"mask","head","still"}.ToDictionary(mode=>mode,
                    mode=>PlumageView(10,source,mode).Evidence.Birds.Single());
                foreach(int hz in new[]{10,20,40})foreach(bool delayed in new[]{false,true})foreach(bool reverse in new[]{false,true})
                foreach(string path in new[]{"hidden","still","move","call","return"}){
                    var b=SocialSubject();b.PersonSeen=false;var intent=b.Mind.Intention;var action=b.Action;
                    var f=b.Attention.Flock;var tracker=new FlockTracker();var mem=b.Mind.Peers;
                    var active=new PlumageMemory{Encounters=5,VisitStart=70,LastSeen=99,MotionSamples=5,Colors=(double[])views["still"].Colors.Clone()};
                    active.Movement[4]=.8;
                    var quiet=new PlumageMemory{Encounters=5,VisitStart=70,LastSeen=99,MotionSamples=5,Colors=(double[])active.Colors.Clone()};
                    mem.Known.AddRange(reverse?new[]{quiet,active}:new[]{active,quiet});
                    var sound=SyntheticCallBand(4);PeerListening clip=null;
                    if(path=="call")for(int i=1;i<=3;i++)PeerCall.Record(active.Calls,sound,i);
                    for(int n=0;n<=hz*5;n++){
                        int span=hz/5,p=n/span;
                        bool lost=path=="hidden"||path=="call"||path=="return"&&p<8;
                        bool moving=path=="move"||path=="return"&&p>=8;
                        string mode=lost&&n%span==span/2?"mask":moving&&p%2!=0?"head":"still";
                        var next=TimedView(views[mode],1000*n/hz);
                        // Identical gross motion for both candidates, once
                        // at the sound and again after either delivery time.
                        if(n>=3*hz&&n<hz*4.4)next.Bounds.Offset(4,0);
                        At(b,100+n/(double)hz);tracker.Update(new[]{next},b.ObservationTime);
                        f.Attend(b,tracker.Visible,1,null,0,next.CapturedUtc);
                        if(n==3*hz)clip=f.Listening(b,new WordClock(103,0,0,.25));
                        if(n==(delayed?4:3)*hz){f.Heard(b,clip,sound);f.Heard(b,clip,sound);}
                    }
                    int expected=path=="call"?4:path=="move"||path=="return"?1:0;
                    if(active.Calls.Sum(c=>c.Votes)!=expected||quiet.Calls.Sum(c=>c.Votes)!=(path=="still"?1:0)||
                        mem.Known.Count!=2||clip==null||!mem.Valid()||b.Mind.Intention!=intent||b.Action!=action)
                        throw new Exception("Eksik hareket ve çağrı bağı karıştı · "+source+" / "+hz+" / "+path);
                    paths++;
                }
            }
            Check(paths==180,"180 dizide belirsiz harekete ses atanmıyor, görünür duruş ve ayırt edici çağrı ayrı kanıt sağlayabiliyor");
        }

        // The occluder is a nearer mesh. Change only the light arriving
        // from the exposed patch, never the tracked bounds or the subject id.
        static SpatialFrame PartialView(int n,int source,bool swap,bool conflict){
            var frame=PlumageView(n,source,"only");
            if(n<9||!swap&&!conflict)return frame;
            for(int k=0;k<frame.Source.Length;k++){
                if(frame.Source[k]!=(source==2?14:8))continue;
                int p=4*k;byte light=frame.Bgr[p];
                if(swap)light=(byte)(259-light);
                frame.Bgr[p]=frame.Bgr[p+1]=frame.Bgr[p+2]=light;
                if(conflict){frame.Bgr[p+2]=(byte)(light+40);frame.Bgr[p+1]=(byte)(light-20);}
            }
            frame.Evidence=EyeEvidence.Read(frame);return frame;
        }

        static void PartialIdentityChecks(){
            int paths=0;
            for(int source=0;source<3;source++)foreach(bool delayed in new[]{false,true})
            foreach(string mode in new[]{"still","move","conflict"}){
                var b=SocialSubject();b.PersonSeen=false;var intent=b.Mind.Intention;var action=b.Action;
                var f=b.Attention.Flock;var tracker=new EyeFlock();var mem=b.Mind.Peers;
                var sound=SyntheticCallBand(5);PeerListening clip=null;PlumageMemory peer=null;
                int samples=0;double[] pigment=null;int measures=0;
                for(int n=0;n<13;n++){
                    var frame=PartialView(n,source,mode=="move",mode=="conflict");
                    tracker.Observe(frame);var visible=tracker.Visible;At(b,100+n*.25);
                    f.Attend(b,visible,tracker.Count,null,0,frame.At);
                    if(n==8){
                        peer=mem.Known.Single();samples=peer.MotionSamples;
                        pigment=(double[])peer.Colors.Clone();measures=visible.Single().PigmentSamples;
                        clip=f.Listening(b,new WordClock(102,0,0,.25));
                    }
                    if(n==(delayed?12:8))f.Heard(b,clip,sound);
                    if(n>=9&&visible.Length!=0){
                        var t=visible.Single();
                        if(!t.Sight.Fragment||t.ConsistentColour||mode!="conflict"&&
                            (t.ConfirmedPeer!=peer||t.PigmentSamples!=measures))
                            throw new Exception("Parça bütün olarak ölçüldü · "+source+" / "+mode+" / "+n);
                    }
                }
                if(clip==null||mem.Known.Count!=1||peer.Calls.Count!=(mode=="move"?1:0)||
                    !Near(peer.LastSeen,102)||peer.Encounters!=1||samples!=peer.MotionSamples||
                    !pigment.SequenceEqual(peer.Colors)||b.Mind.Intention!=intent||b.Action!=action||!mem.Valid())
                    throw new Exception("Parça yeni birey veya ilgisiz çağrı üretti · "+source+" / "+mode+" / "+delayed);
                paths++;
            }
            Check(paths==18,"18 kısmi görüşte yalnız görünür hareket ve uyumlu tüyler çağrıyla eşleşir, ikinci kimlik oluşmaz");

            int gaps=0;
            for(int source=0;source<3;source++){
                var empty=new PlumageMemory[0];
                foreach(string kind in new[]{"age","gap","switch","brief","tie"}){
                    var tracker=new FlockTracker();var mem=new PeerMemory();PlumageMemory first=null;
                    for(int n=0;n<=22;n++){
                        if(n==9&&kind=="gap"){tracker.Update(new ParrotSight[0],n*.25);continue;}
                        var sight=PartialView(n,source,false,n==9&&kind=="brief").Evidence.Birds.Single();
                        if(n==9&&kind=="brief")sight.CapturedUtc=CameraEpoch.AddMilliseconds(2010);
                        if(n>=9&&kind=="switch")sight.MeshSample=!sight.MeshSample;
                        if(n==9&&kind=="tie")mem.Known.Add(new PlumageMemory{Colors=(double[])first.Colors.Clone()});
                        if(n==10&&kind=="tie")mem.Known.RemoveAt(1);
                        tracker.Update(new[]{sight},n*.25);
                        if(tracker.Visible.Length==0)continue;
                        var track=tracker.Visible.Single();
                        var match=mem.Identify(track,null,empty,true);track.Confirm(match);
                        if(n==8)first=match;
                        if(n>=9&&match!=(kind=="age"&&n<=20?first:null))
                            throw new Exception("Kesinti üzerinden kimlik taşındı · "+source+" / "+kind+" / "+n);
                    }
                    if(first==null||mem.Known.Count!=1)throw new Exception("Kısmi iz saklandı");
                    gaps++;
                }
            }
            Check(gaps==15,"15 dizide kısmi tanıma üç saniyede sona erer, kayıp, kaynak değişimi, kısa çelişki ve belirsizlikte kesilir");

            int recovered=0;
            for(int source=0;source<3;source++){
                var tracker=new FlockTracker();var mem=new PeerMemory();var empty=new PlumageMemory[0];
                for(int n=9;n<=19;n++){
                    var frame=n<17?PartialView(n,source,false,false):PlumageView(n,source,"still");
                    tracker.Update(frame.Evidence.Birds,n*.25);
                    if(tracker.Visible.Length==0)continue;
                    var t=tracker.Visible.Single();var peer=mem.Identify(t,null,empty,true);
                    if(n<19&&(peer!=null||mem.Known.Count!=0)||n<17&&t.PigmentSamples>0)
                        throw new Exception("Yalnız parça görünürken tanıma öğrenildi");
                    if(n==19&&peer!=null&&mem.Known.Count==1&&t.PigmentSamples==3)recovered++;
                }
            }
            Check(recovered==3,"Üç izdüşümde yinelenen parçalar kimlik öğretmez, ardından üç geniş gözlemle yeni birey öğrenilebilir");

            int spans=0;
            for(int source=0;source<3;source++){
                var frame=PlumageView(9,source,"still");
                var full=frame.Evidence.Birds.Single();
                for(int k=0;k<frame.Source.Length;k++)
                    if(frame.Source[k]==(source==2?14:8)&&k/SpatialFrame.W>=SpatialFrame.H/2)frame.Source[k]=3;
                var part=EyeEvidence.Read(frame).Birds.Single();
                if(!full.Fragment&&part.Fragment&&
                    RetinalMotion.SharedDifference(full.Surface.Pigments,part.Surface.Pigments)<=.22)spans++;
            }
            var flat=Enumerable.Repeat((byte)2,RetinalMotion.Cells).ToArray();
            var mixed=Enumerable.Range(0,RetinalMotion.Cells).Select(i=>(byte)(1+i%2)).ToArray();
            var tiny=(byte[])mixed.Clone();Array.Clear(tiny,11,tiny.Length-11);
            Check(spans==3&&!RetinalMotion.SharedDifference(flat,flat).HasValue&&
                !RetinalMotion.SharedDifference(mixed,tiny).HasValue,
                "Yarım görünüm bütün sayılmaz, tek renk ya da az sayıda ortak hücre kimliği doğrulamaz");
        }
    }
}
