using System;
using System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static CameraSense.FaceView FaceAtPixel(DateTime start,int index,int x,int y,float[] vector){
            var view=TimedPortrait(start.AddMilliseconds(250*index),120+.25*index,vector,index%2==0?.08:.22,512,448);
            view.Box=new Rectangle(x,y,64,64);
            view.Direction=new System.Windows.Point(1-2*(x+32.0)/512,1-2*(y+.44*64)/448);
            view.Area=64.0*64/(512*448);
            return view;
        }
        static double FaceStepSignal(int shift){
            var b=Fresh();var body=b.Attention.BodySense;
            using(var camera=new CameraSense()){
                var start=DateTime.UtcNow;
                for(int step=0;step<=20;step++){
                    double time=120+step/40.0;At(b,time);
                    if(step%10==0){
                        var view=FaceAtPixel(start,step/10,180+(step>0?shift:0),180,null);
                        camera.ApplyView(b,view,false,false);
                        b.PersonSeen=camera.Seen;b.FaceX=camera.FaceX;b.FaceY=camera.FaceY;b.FaceArea=camera.Area;
                    }
                    body.Sample(b,time,true,false,camera.Observation);
                }
                return body.Activation(120.5);
            }
        }
        static void FaceLocationBreakChecks(){
            SamePositionChanges();
            ScheduledFaceChanges();
            CandidateMotionChecks();
            int resumed=0,continuous=0;
            foreach(int shift in new[]{-67,-64,-16,16,64,67})
            foreach(bool vertical in new[]{false,true})
            foreach(bool compare in new[]{false,true}){
                var b=Fresh();var owner=SpeakerOwner(b);var speech=b.Attention.Speaker;
                var seed=b.Seed;var action=b.Action;
                bool cut=Math.Abs(shift)>=64;
                using(var camera=new CameraSense{ProfilesAllowed=true,VoiceAllowed=true}){
                    var start=DateTime.UtcNow;
                    long segment=0;
                    for(int i=0;i<9;i++){
                        bool due=camera.IdentityDue(start.AddMilliseconds(i*250));
                        int step=i<3?0:shift;
                        var view=FaceAtPixel(start,i,180+(vertical?0:step),180+(vertical?step:0),
                            due||compare&&i==3?owner.Vector:null);
                        camera.ApplyView(b,view,true,true);
                        b.PersonSeen=camera.Seen;b.VisiblePerson=camera.ObservedPerson;
                        if(i==2){
                            if(b.VisiblePerson!=owner)throw new Exception("İlk yüz doğrulanamadı");
                            segment=camera.Observation.Value.Segment;
                        }
                        if(i==3&&((camera.Observation.Value.Segment!=segment)!=cut||
                            (b.VisiblePerson==null)!=cut))throw new Exception("Önceki konumdan kimlik taşındı");
                    }
                    var overlap=camera.Identity.During(owner,122,2);
                    var across=speech.Capture(b,122,2,false);
                    if((across==null)!=cut||overlap.Whole==cut||!overlap.Covers(TimedSymbol('a',1.25,1.75)))
                        throw new Exception("Kişi aralığı ile ses kesiti uyuşmuyor");
                    if(across!=null)speech.Discard(across);
                    var after=speech.Capture(b,122,1,false);
                    if(after==null||after.Owner!=owner||b.VisiblePerson!=owner||b.Action!=action||b.Seed!=seed||
                        owner.Speaker.Encounters!=0)throw new Exception("Yeni görüş dizisi bağımsız doğrulanamadı");
                    speech.Discard(after);
                    if(cut)resumed++;else continuous++;
                }
            }
            Check(resumed==16&&continuous==8,
                "16 konum kopuşunda karma ses reddedilir, yeni ses korunur ve sekiz kesintisiz harekette bağ kaybolmaz");
            double stable=FaceStepSignal(0),slide=FaceStepSignal(12),jump=FaceStepSignal(67);
            Check(Near(stable,jump)&&slide>stable+1e-6,
                "Ayrık yüzler arasında beden duyusuna yapay hız geçmez, aynı yüzün yer değiştirmesi ölçülebilir");
        }
        static void ScheduledFaceChanges(){
            int cut=0,continuous=0,resumed=0;
            // Both vectors independently match the profile. Reversing the
            // off-axis component breaks the track without changing the box.
            foreach(int interval in new[]{220,250,350,450,550})
            foreach(bool scheduled in new[]{false,true})
            foreach(bool incompatible in new[]{false,true}){
                var b=Fresh();var owner=SpeakerOwner(b);var speech=b.Attention.Speaker;
                var initial=SpeechAxis(8,1).Cells;
                var next=SpeechAxis(8,incompatible?-1:.8).Cells;
                var start=DateTime.UtcNow;
                int change=scheduled?2+(699+interval)/interval:3;
                int finish=change+Math.Max(2,(899+interval)/interval);
                using(var camera=new CameraSense{ProfilesAllowed=true,VoiceAllowed=true}){
                    long prior=0;
                    for(int i=0;i<=finish;i++){
                        var stamp=start.AddMilliseconds(i*interval);
                        if(i==change&&(camera.IdentityDue(stamp)!=scheduled||camera.ObservedPerson!=owner))
                            throw new Exception("Yüzün karşılaştırma zamanı");
                        var sample=TimedPortrait(stamp,120+i*interval*.001,i<change?initial:next,i%2==0?.08:.22);
                        camera.ApplyView(b,sample,true,true);
                        b.VisiblePerson=camera.ObservedPerson;b.PersonSeen=true;
                        if(i==change-1)prior=camera.Observation.Value.Segment;
                        if(i>=change&&(camera.Observation.Value.Segment!=prior+(incompatible?1:0)||
                            b.VisiblePerson!=(incompatible&&i<change+2?null:owner)))
                            throw new Exception("Yüz dizisinin ayrımı veya ilk kanıt korunmadı");
                    }
                    double end=120+finish*interval*.001,recent=(finish-change)*interval*.001;
                    double full=recent+interval*.001+.001;
                    var mixed=speech.Capture(b,end,full,false);
                    if((mixed==null)!=incompatible||camera.Identity.During(owner,end,full).Whole==incompatible)
                        throw new Exception("Kişi aralığı ile ses aynı görüş kesintisini kullanmadı");
                    if(mixed==null)cut++;else{speech.Discard(mixed);continuous++;}
                    var later=speech.Capture(b,end,recent+.001,false);
                    if(later!=null&&later.Owner==owner&&owner.Speaker.Encounters==0){speech.Discard(later);resumed++;}
                }
            }
            Check(cut==10&&continuous==10,"Aynı profil yeniden doğrulansa bile kopuşu aşan ses elenir, uyumlu değişim korunur");
            Check(resumed==20,"Zamanlı veya ara karşılaştırmadan sonraki ilk üç kanıt yeni bir ses için kullanılabilir");
        }
        static double CandidateMotion(bool changed,bool apart,bool voice){
            var b=Fresh();SpeakerOwner(b);var body=b.Attention.BodySense;
            using(var camera=new CameraSense{ProfilesAllowed=true,VoiceAllowed=voice}){
                var start=DateTime.UtcNow;
                long first=0;
                for(int step=0;step<20;step++){
                    double now=120+step*.025;At(b,now);
                    if(step%10==0){
                        int shift=step==0?0:apart?70:18;
                        var view=FaceAtPixel(start,step/10,180+shift,180,SpeechAxis(8,step>0&&changed?-1:1).Cells);
                        camera.ApplyView(b,view,true,voice);
                        b.VisiblePerson=camera.ObservedPerson;b.PersonSeen=true;
                        b.FaceX=camera.FaceX;b.FaceY=camera.FaceY;b.FaceArea=camera.Area;
                        if(step==0)first=camera.Observation.Value.Segment;
                        if(b.VisiblePerson!=null||step>0&&camera.Observation.Value.Segment!=first+(changed||apart?1:0))
                            throw new Exception("Adaylar arasında tek bir kesinti bekleniyordu");
                    }
                    body.Sample(b,now,true,false,camera.Observation);
                }
                return body.Activation(120.475);
            }
        }
        static void CandidateMotionChecks(){
            foreach(bool voice in new[]{true,false}){
                double adjacent=CandidateMotion(true,false,voice),apart=CandidateMotion(true,true,voice);
                Check(Near(adjacent,apart)&&CandidateMotion(false,false,voice)>adjacent+1e-6,
                    "Henüz doğrulanmamış iki ayrı yüzün konum farkı hareket sayılmaz · ses belleği "+(voice?"açık":"kapalı"));
            }
        }
        static void SamePositionChanges(){
            int refused=0,kept=0;
            foreach(double step in new[]{.22,.25,.30})
            foreach(string mode in new[]{"same","other","unknown","ambiguous"}){
                var b=Fresh();var p=SpeakerOwner(b);var speech=b.Attention.Speaker;
                var guest=new Person{Vector=SpeechAxis(3).Cells};b.People.Add(guest);
                var both=new float[128];both[3]=both[8]=1;
                var changed=mode=="other"?guest.Vector:mode=="unknown"?SpeechAxis(4).Cells:
                    mode=="ambiguous"?FaceModel.Normalize(both):p.Vector;
                var start=DateTime.UtcNow;
                using(var camera=new CameraSense{ProfilesAllowed=true,VoiceAllowed=true}){
                    Action<int> deliver=i=>{
                        var stamp=start.AddMilliseconds(i*step*1000);
                        var face=i<3?p.Vector:changed;
                        var sample=TimedPortrait(stamp,120+i*step,camera.CheckIdentity(stamp)?face:null,i%2==0?.08:.22);
                        camera.ApplyView(b,sample,true,true);
                        b.VisiblePerson=camera.ObservedPerson;b.PersonSeen=true;
                    };
                    for(int i=0;i<3;i++)deliver(i);
                    if(camera.IdentityDue(start.AddMilliseconds(3000*step))||b.VisiblePerson!=p)
                        throw new Exception("Ara ölçüm kurulamadı");
                    double time=p.Seconds,trust=p.Trust;int visits=p.Visits,learned=p.Engram.Encounters;
                    deliver(3);deliver(4);
                    bool same=mode=="same";
                    var end=120+4*step;
                    var audio=speech.Capture(b,end,4*step,false);
                    var interval=camera.Identity.During(p,end,4*step);
                    if((audio!=null)!=same||interval.Whole!=same||b.VisiblePerson!=(same?p:null)||
                        p.Seconds!=time||p.Trust!=trust||p.Visits!=visits||p.Engram.Encounters!=learned)
                        throw new Exception("Aynı konumdaki yüz değişimi veya ara ölçüm · "+mode);
                    if(audio!=null){speech.Discard(audio);kept++;}else refused++;
                    deliver(5);
                    if(mode=="other"&&b.VisiblePerson!=guest)throw new Exception("Yeni yüz üç ölçümle doğrulanmadı");
                }
            }
            Check(kept==3&&refused==9,"Aynı konumda farklı, bilinmeyen ve belirsiz yüzler eski kişiye bağlanmaz, ara ölçüm öğrenmeyi artırmaz");
        }
    }
}
