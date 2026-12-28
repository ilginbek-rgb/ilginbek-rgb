using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Windows.AI.MachineLearning;
using Windows.Graphics.Imaging;

namespace Tunek
{
    public sealed class Person
    {
        public string Id=Guid.NewGuid().ToString("N"),Name="";
        public bool Owner;
        public byte[] ProtectedFace=new byte[0];
        public VisualEngram Engram=new VisualEngram();
        public SpeakerTrace Speaker=new SpeakerTrace();
        public ContactLearning Contact=new ContactLearning();
        public double Trust=.035, Seconds, LastSeen=-86400, LastPositive=-900;
        public int Visits, Exchanges;
        public List<SoundLink> SoundLinks=new List<SoundLink>();
        public double Answers, Opportunities;
        public double ResponseBias(){return (Answers-.5*Opportunities)/(3+Opportunities);}
        [System.Xml.Serialization.XmlIgnore] public float[] Vector {get;set;}
        public override string ToString(){return Name+"   ·   "+Visits+" ziyaret   ·   güven %"+Math.Round(100*Trust);}
        public void Unlock(){
            try{byte[] bytes=ProtectedData.Unprotect(ProtectedFace,null,DataProtectionScope.CurrentUser);
                if(bytes.Length!=512)return;Vector=new float[128];Buffer.BlockCopy(bytes,0,Vector,0,512);
                Array.Clear(bytes,0,bytes.Length);Engram.Unlock();}
            catch(CryptographicException){Vector=null;}
        }
        public void SetFace(float[] v){
            var bytes=new byte[v.Length*4];Buffer.BlockCopy(v,0,bytes,0,bytes.Length);
            ProtectedFace=ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser);Vector=v;
        }
    }

    [ComImport,Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface CameraBufferAccess {void GetBuffer(out IntPtr data,out uint capacity);}

    internal struct FaceCrop
    {
        internal const int Size=112;
        readonly double side,cx,cy;
        readonly int width,height;
        internal FaceCrop(double x,double y,double w,double h,int width,int height){
            side=Math.Max(w,h)*1.12;cx=x+w*.5;cy=y+h*.52;
            this.width=width;this.height=height;
        }
        int Pixel(double centre,int index,int limit){
            return Math.Min(limit-1,Math.Max(0,(int)(centre+side*((index+.5)/Size-.5))));
        }
        internal int X(int index){return Pixel(cx,index,width);}
        internal int Y(int index){return Pixel(cy,index,height);}
    }

    public sealed class FaceModel:IDisposable
    {
        readonly Inference model;
        public FaceModel(){
            model=new Inference(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","sface.onnx"));
        }
        public float[] Feature(SoftwareBitmap source,BitmapBounds box)
        {
            float[] unused;return Feature(source,box,out unused);
        }
        internal float[] Feature(SoftwareBitmap source,BitmapBounds box,out float[] edges)
        {
            const int size=FaceCrop.Size,plane=size*size;
            var input=new float[3*plane];
            using(var rgb=SoftwareBitmap.Convert(source,BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore))
            using(var buffer=rgb.LockBuffer(BitmapBufferAccessMode.Read))
            using(var reference=buffer.CreateReference()){
                IntPtr ptr;uint capacity;((CameraBufferAccess)(object)reference).GetBuffer(out ptr,out capacity);
                var desc=buffer.GetPlaneDescription(0);
                var crop=new FaceCrop(box.X,box.Y,box.Width,box.Height,rgb.PixelWidth,rgb.PixelHeight);
                var columns=new int[size];for(int x=0;x<size;x++)columns[x]=crop.X(x)*4;
                var row=new byte[rgb.PixelWidth*4];
                for(int y=0;y<size;y++){
                    int sy=crop.Y(y);
                    int off=desc.StartIndex+sy*desc.Stride;if(off<0||(long)off+row.Length>capacity)throw new IOException("Kamera satırı okunamadı.");
                    Marshal.Copy(IntPtr.Add(ptr,off),row,0,row.Length);
                    for(int x=0;x<size;x++){
                        int sx=columns[x],k=y*size+x;
                        input[k]=row[sx+2];input[plane+k]=row[sx+1];input[2*plane+k]=row[sx];
                    }
                }
            }
            edges=VisualEngram.Encode(input,true);
            return Normalize(model.Evaluate(input,size)[0]);
        }
        public static float[] Normalize(float[] v){double n=Math.Sqrt(v.Sum(x=>(double)x*x));if(n==0)return v;for(int i=0;i<v.Length;i++)v[i]=(float)(v[i]/n);return v;}
        public static double Similarity(float[] a,float[] b){double s=0;for(int i=0;i<a.Length;i++)s+=a[i]*b[i];return s;}
        public void Dispose(){model.Dispose();}
    }

    // The part of one audio clip covered by the current continuous identity.
    // This is evidence of co-presence only, never of who produced the sound.
    internal struct PartnerInterval
    {
        readonly double firstSight;
        readonly DeviceClip clip;
        internal PartnerInterval(double firstSight,double clipEnd,double duration)
            :this(firstSight,new DeviceClip(clipEnd,duration)){}
        internal PartnerInterval(double firstSight,DeviceClip clip){
            this.firstSight=firstSight;this.clip=clip;
        }
        internal bool Covers(HeardWord word){
            return word.Start>=0&&word.End>word.Start&&word.End<=clip.Duration&&firstSight<=clip.Onset(word.Start);
        }
        internal bool Whole {get{return clip.Duration>0&&firstSight<=clip.Start;}}
    }

    public sealed class PeopleMemory
    {
        public bool Enrolling {get;private set;}
        bool owner;
        string name="",candidate="";
        int votes;
        readonly List<float[]> samples=new List<float[]>();
        readonly Queue<float[]> views=new Queue<float[]>();
        int sinceDirect;
        // An opaque token separates two tracks of the same person even
        // when a lost or ambiguous face is reacquired within a second.
        object track;
        double candidateStart=double.NaN,lastSample=double.NaN,newestCapture=double.NaN;
        double matchedSince;
        int timedVotes;
        // A token carries no identity. Only uninterrupted direct observations
        // may share it. A pooled or ambiguous match cannot bridge two runs.
        internal object DirectRun {get;private set;}
        internal bool Gathering {get{return Current==null&&timedVotes>0&&timedVotes<3;}}
        internal PartnerInterval During(Person person,double end,double duration){
            return During(person,new DeviceClip(end,duration));
        }
        internal PartnerInterval During(Person person,DeviceClip clip){
            if(person==null||Current!=person||timedVotes<3||!(clip.Duration>0&&clip.Start>=0)||
                double.IsInfinity(clip.End)||!CameraTimeline.WithinSight(clip.End,lastSample))return new PartnerInterval();
            // A camera observation can fall between consecutive PCM samples.
            // Keep its timestamp and project each onset onto the same clock.
            return new PartnerInterval(matchedSince,clip);
        }
        public Person Current {get;private set;}
        public string Status="";
        public bool AutoMeet {get;private set;}
        float[] unfamiliar;
        double familiarSeconds,unfamiliarAt=double.NaN,lastExchange=-1000;
        int exchanges;
        public void AllowNewcomers(bool allow){AutoMeet=allow;ClearNewcomer();}
        void ClearNewcomer(){unfamiliar=null;unfamiliarAt=double.NaN;familiarSeconds=0;exchanges=0;lastExchange=-1000;}
        public void Begin(string label,bool isOwner)
        {Reset();name=label.Trim();owner=isOwner;Enrolling=true;Status="Tek yüzle tanışma · 0/4";}
        // A scheduled comparison can end one sequence and start another
        // within the same call, even when both match the same profile.
        // Count only breaks of an existing sequence, including candidates
        // still awaiting confirmation. No identity or sample leaves here.
        internal long TrackBreaks {get;private set;}
        void EndTrack(){
            if(views.Count>0)TrackBreaks++;
            Current=null;track=DirectRun=null;candidate="";votes=timedVotes=0;views.Clear();
            sinceDirect=5;candidateStart=lastSample=double.NaN;
        }
        public void Reset(){EndTrack();newestCapture=double.NaN;Enrolling=false;samples.Clear();Status="";AllowNewcomers(false);}
        public void NoFace(){EndTrack();newestCapture=double.NaN;samples.Clear();ClearNewcomer();Status=Enrolling?"Tanışmak için tek yüz bekleniyor":"";}
        const double TrackSimilarity=.63;
        static Person Match(Bird s,float[] v,out Person possible){
            Person best=null;double first=-1,second=-1;
            foreach(var p in s.People){
                if(p.Vector==null)continue;double similarity=FaceModel.Similarity(v,p.Vector);
                if(similarity>first){second=first;first=similarity;best=p;}else second=Math.Max(second,similarity);
            }
            possible=first>.47&&first-second>=.09?best:null;
            return first>=.58?possible:null;
        }
        // Intermediate views may disprove continuity but cannot add a
        // vote or enter the rolling mean. Use the same candidate margin
        // and track consistency required at the next scheduled vote.
        internal bool FitsTrack(Bird s,float[] vector){
            if(Current==null||vector==null||views.Count==0)return false;
            Person possible;
            Match(s,vector,out possible);
            return possible==Current&&FaceModel.Similarity(views.Peek(),vector)>=TrackSimilarity;
        }
        Person ObserveIdentity(Bird s,float[] v,double seconds,double sampledAt){
            Person possible;
            var direct=Match(s,v,out possible);
            if(possible==null){EndTrack();return null;}
            if(candidate!=possible.Id||seconds>1.6||seconds<=0||
                (views.Count>0&&FaceModel.Similarity(views.Peek(),v)<TrackSimilarity)){
                if(!String.IsNullOrEmpty(candidate))s.Attention.Recall.AmbiguousView();
                EndTrack();candidate=possible.Id;candidateStart=sampledAt;
            }
            // The third vote confirms a track that may have begun before
            // a sound. A broken clock invalidates review of this track, but
            // three fresh matches can still support a later sound association.
            else if(!(sampledAt>lastSample&&CameraTimeline.WithinSight(sampledAt,lastSample))){
                candidateStart=double.NaN;timedVotes=0;
            }
            lastSample=sampledAt;
            // Pool only a continuous view of one unambiguous candidate. The
            // saved profile never changes and a recent direct match is required.
            if(views.Count==5)views.Dequeue();
            views.Enqueue(v);
            sinceDirect=direct!=null?0:Math.Min(5,sinceDirect+1);
            if(direct!=null)return direct;
            if(sinceDirect<5&&views.Count>=2){
                var mean=FaceModel.Normalize(Enumerable.Range(0,v.Length).Select(i=>views.Average(x=>x[i])).ToArray());
                Person nearest;
                if(Match(s,mean,out nearest)==possible)return possible;
            }
            votes=Math.Max(0,Math.Min(2,votes)-1);
            return null;
        }
        public void Frame(Bird s,float[] v,double seconds,float[] edges=null,double sampledAt=double.NaN)
        {
            if(v==null||s.Paused){NoFace();return;}
            bool stamped=!double.IsNaN(sampledAt);
            if(stamped){
                if(sampledAt<0||double.IsInfinity(sampledAt)||sampledAt<=newestCapture){
                    // This delivery cannot vote on an identity, accrue time,
                    // or establish the relative timing of a voice and face.
                    DirectRun=null;timedVotes=0;candidateStart=double.NaN;s.Attention.Recall.AmbiguousView();return;
                }
                newestCapture=sampledAt;
            }
            if(Enrolling){
                if(!stamped&&!double.IsNaN(newestCapture))return;
                if(samples.Count>0&&FaceModel.Similarity(v,samples[0])<.63)samples.Clear();
                samples.Add(v);Status="Tanışma · "+samples.Count+"/4";
                if(samples.Count<4)return;
                var mean=FaceModel.Normalize(Enumerable.Range(0,v.Length).Select(i=>samples.Average(x=>x[i])).ToArray());
                Person nearest;
                var person=Match(s,mean,out nearest);
                if(person==null){
                    if(s.People.Count>=16 || (owner&&s.People.Any(p=>p.Owner))){Reset();Status="Önce eski yüz profilini sil.";return;}
                    person=new Person{Owner=owner,Name=name.Length>0?name:owner?"Bakıcım":"Ziyaretçi "+(s.People.Count+1),Trust=owner?s.Trust:.035};s.People.Add(person);
                }
                person.SetFace(mean);if(person.Owner)s.Caregiver=person.Name;
                s.Introductions++;Life.Log(s,person.Name+" ile tanıştı.");Enrolling=false;samples.Clear();
            }
            string priorCandidate=candidate;
            bool continuous=sampledAt>lastSample&&CameraTimeline.WithinSight(sampledAt,lastSample);
            double elapsed=continuous?sampledAt-lastSample:seconds;
            var found=ObserveIdentity(s,v,elapsed,sampledAt);
            if(!stamped||found==null||sinceDirect!=0)DirectRun=null;
            else if(!continuous||DirectRun==null)DirectRun=new object();
            if(found==null){
                s.Attention.Recall.AmbiguousView();
                Current=null;timedVotes=0;Status="Yüz görünüyor · kişi belirsiz";
                if(!AutoMeet||s.People.Count>=16)return;
                // An ambiguous known face must never acquire a second profile.
                if(s.People.Any(p=>p.Vector!=null&&FaceModel.Similarity(v,p.Vector)>.47)){ClearNewcomer();return;}
                bool continuing=unfamiliar!=null&&FaceModel.Similarity(v,unfamiliar)>=.66;
                if(!continuing){ClearNewcomer();unfamiliar=(float[])v.Clone();}
                // Only the interval between two views of this visitor belongs
                // to them. Recognition callbacks can arrive late or bunch up.
                if(sampledAt>=0&&!double.IsInfinity(sampledAt)){
                    if(sampledAt>unfamiliarAt&&CameraTimeline.WithinSight(sampledAt,unfamiliarAt))
                        familiarSeconds+=sampledAt-unfamiliarAt;
                    if(double.IsNaN(unfamiliarAt)||sampledAt>unfamiliarAt)unfamiliarAt=sampledAt;
                }else if(double.IsNaN(sampledAt)&&double.IsNaN(unfamiliarAt)&&continuing&&seconds>0&&!double.IsInfinity(seconds)){
                    familiarSeconds+=Math.Min(2,seconds);
                }
                if(familiarSeconds<90||exchanges<2)return;
                found=new Person{Name="Ziyaretçi "+(s.People.Count(p=>!p.Owner)+1),Exchanges=exchanges,Seconds=familiarSeconds};
                found.SetFace((float[])unfamiliar.Clone());s.People.Add(found);Life.Log(s,"Etkileşimlerden tanıdık bir yüz öğrendi · "+found.Name);
            }
            ClearNewcomer();
            if(candidate!=found.Id){candidate=found.Id;votes=timedVotes=0;Current=null;}
            if(sampledAt>=0&&!double.IsInfinity(sampledAt)){
                if(timedVotes==0)matchedSince=sampledAt;
                timedVotes=Math.Min(3,timedVotes+1);
            }else timedVotes=0;
            if(++votes<3){Status="Tanıdıklığı değerlendiriyor";return;}
            if(Current!=found && s.Time-found.LastSeen>=180){
                found.Visits++;s.ReturnUntil=s.Time+100;
                if(found.Owner)s.Returns++;
                Life.Log(s,found.Name+" göründü · "+(found.Trust>.30?"tanıdık bir ziyaret":"temkinle bakıyor")+".");
            }
            if(Current!=found)track=new object();
            double exposure=0;
            if(continuous&&priorCandidate==found.Id)exposure=elapsed;
            else if(!stamped&&double.IsNaN(newestCapture)&&seconds>0&&SensoryTrace.Finite(seconds))
                exposure=Math.Min(2,seconds);
            Current=found;found.LastSeen=s.Time;found.Seconds+=exposure;
            s.Attention.Recall.See(s,found,v,edges,sampledAt,track,candidateStart);
            if(exposure>0)found.Trust=Life.Unit(1-(1-found.Trust)*Math.Exp(-.000012*exposure));
            Status="Tanıdık yüz · "+found.Name;
        }
        public void Positive(Bird s)
        {
            if(s.Paused)return;
            if(Current==null){if(AutoMeet&&unfamiliar!=null&&s.Time-lastExchange>=10){lastExchange=s.Time;exchanges++;}return;}
            if(s.Time-Current.LastPositive<180)return;
            Current.LastPositive=s.Time;Current.Exchanges++;Current.Trust=Life.Unit(Current.Trust+.004*(1-Current.Trust));
        }
    }
}
