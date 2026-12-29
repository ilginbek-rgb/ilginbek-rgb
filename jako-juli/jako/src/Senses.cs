using System;
using System.IO;
using System.Linq;
using System.Media;

using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Foundation;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.FaceAnalysis;
using Windows.Devices.Enumeration;



namespace Tunek
{
    public sealed partial class CameraSense : IDisposable
    {
        internal const string RoomCamera="IW 3000";
        // Pin the requested device when the consent dialog first shows its name.
        internal static readonly string SelectedCamera=Environment.GetEnvironmentVariable("JAKO_CAMERA_NAME");
        internal static string CameraLabel {get{return SelectedCamera??RoomCamera;}}
        internal static bool MatchesCamera(string requested,string name,string id){
            if(requested==null)return IsRoomCamera(name,id);
            return !String.IsNullOrWhiteSpace(requested)&&!String.IsNullOrWhiteSpace(id)
                &&String.Equals(requested,name,StringComparison.OrdinalIgnoreCase);
        }
        internal string ActiveDevice {get;private set;}
        internal int FrameWidth {get;private set;}
        internal int FrameHeight {get;private set;}
        internal static bool IsRoomCamera(string name,string id){
            return String.Equals(name,RoomCamera,StringComparison.OrdinalIgnoreCase)&&id!=null&&
                id.IndexOf(@"usb#vid_1bcf&pid_28c4&",StringComparison.OrdinalIgnoreCase)>=0;
        }
        internal static MediaCaptureInitializationSettings CameraSettings(string id){
            if(String.IsNullOrWhiteSpace(id))throw new ArgumentException("Kamera kimliği eksik.");
            return new MediaCaptureInitializationSettings{StreamingCaptureMode=StreamingCaptureMode.Video,
                MemoryPreference=MediaCaptureMemoryPreference.Cpu,SharingMode=MediaCaptureSharingMode.SharedReadOnly,
                VideoDeviceId=id};
        }
        public readonly PeopleMemory Identity=new PeopleMemory();
        public Func<Bird> State;
        public volatile bool ProfilesAllowed;
        internal volatile bool VoiceAllowed;
        volatile Retina objectSession;
        volatile RetinalAim aim=RetinalAim.Centre;
        internal volatile Action<RetinalField> FieldSeen;
        internal bool ObjectsAllowed {
            set{
                if(!value){objectSession=null;aim=RetinalAim.Centre;}
                else if(objectSession==null)objectSession=new Retina();
            }
        }
        internal Action<RoomObservation,DateTime,TimeSpan?> ObjectsSeen;
        RoomVision room;
        public Func<bool> AcceptRecognition;
        readonly object inference=new object();
        FaceModel faceModel;
        MediaCapture camera;
        MediaFrameReader reader;
        volatile CameraTimeline timeline=new CameraTimeline();
        FaceDetector detector;
        int epoch;
        long nextIdentity;
        public bool Active {get;private set;}
        public bool Starting {get;private set;}
        public string Status="Kamera kapalı";
        public double Area {get;private set;}
        double lightLevel,lightAt=double.NegativeInfinity;
        public double Brightness {get{return BrightnessAt(SpeakerBinding.Clock);}}
        internal double BrightnessAt(double now){
            return CameraTimeline.Current(lightAt,now)?lightLevel:.5;
        }
        internal void NoteLight(double sampledAt,double value){
            if(!(value>=0&&value<=1&&sampledAt>lightAt&&SensoryTrace.Finite(sampledAt)))return;
            lightAt=sampledAt;lightLevel=value;
        }
        internal static double MeanLight(SoftwareBitmap gray)
        {
            using(var pixels=gray.LockBuffer(BitmapBufferAccessMode.Read))
            using(var reference=pixels.CreateReference()){
                var plane=pixels.GetPlaneDescription(0);
                IntPtr pointer;uint length;((CameraBufferAccess)(object)reference).GetBuffer(out pointer,out length);
                double sum=0;
                for(int y=0;y<6;y++)for(int x=0;x<8;x++){
                    int offset=plane.StartIndex+((2*y+1)*gray.PixelHeight/12)*plane.Stride+(2*x+1)*gray.PixelWidth/16;
                    if(offset<0||offset>=length)return double.NaN;
                    sum+=System.Runtime.InteropServices.Marshal.ReadByte(pointer,offset);
                }
                return sum/(48*255);
            }
        }
        public bool Seen {get;private set;}
        public double FaceX {get;private set;}
        public double FaceY {get;private set;}
        // Camera boxes use image coordinates; project into the viewer's mirrored screen space.
        internal static System.Windows.Point FaceDirection(BitmapBounds box,int width,int height)
        {
            return new System.Windows.Point(1-2*(box.X+.5*box.Width)/width,1-2*(box.Y+.44*box.Height)/height);
        }
        public async Task Start()
        {
            Stop();int token=epoch;Starting=true;
            Status="Kamera açılıyor…";
            var cam=new MediaCapture();camera=cam;room=new RoomVision();
            try{
                if(!FaceDetector.IsSupported)throw new NotSupportedException("Yüz algılama desteklenmiyor.");
                var cameras=await WinTask.Run(DeviceInformation.FindAllAsync(DeviceClass.VideoCapture));
                if(token!=epoch)return;
                var matches=cameras.Where(d=>d.IsEnabled&&MatchesCamera(SelectedCamera,d.Name,d.Id)).ToArray();
                if(matches.Length!=1)throw new IOException(matches.Length==0?
                    "Kamera bulunamadı · "+CameraLabel:"Aynı adda birden çok kamera var · "+CameraLabel);
                await WinTask.Run(cam.InitializeAsync(CameraSettings(matches[0].Id)));
                if(token!=epoch)return;
                var src=cam.FrameSources.Values.FirstOrDefault(x=>x.Info.SourceKind==MediaFrameSourceKind.Color);
                if(src==null)throw new InvalidOperationException("Renkli kamera akışı bulunamadı.");
                var face=await WinTask.Run(FaceDetector.CreateAsync());if(token!=epoch)return;detector=face;
                var frames=await WinTask.Run(cam.CreateFrameReaderAsync(src));
                if(token!=epoch){frames.Dispose();return;}
                reader=frames;timeline=new CameraTimeline();
                if(await WinTask.Run(frames.StartAsync())!=MediaFrameReaderStartStatus.Success)throw new IOException("Kamera akışı açılamadı.");
                if(token!=epoch)return;
                ActiveDevice=matches[0].Name;Active=true;Status="Kamera açık · kare bekleniyor";
                frames.FrameArrived+=Frame;
            }catch(Exception e){if(token==epoch){Stop();Status="Kamera kapalı · "+e.Message;}}
            finally{if(token==epoch)Starting=false;}
        }
        async void Frame(MediaFrameReader source,MediaFrameArrivedEventArgs args)
        {
            int token=epoch;var clock=timeline;
            long tick=Presence.TransportNow;
            if(!Active||source!=reader||clock==null)return;
            clock.Notified(tick);
            var sampled=DateTime.UtcNow;
            double sampledAt=SpeakerBinding.Clock;
            bool processing=false;
            System.Drawing.Bitmap compact=null;
            try{
                var app=System.Windows.Application.Current;if(app==null)return;
                RetinalField field=null;
                Retina observing;
                Action<RetinalField> display;
                double brightness;
                TimeSpan? cameraTime;
                CameraSample sample;
                int width,height;
                using(var frame=source.TryAcquireLatestFrame()){
                    if(frame==null||frame.VideoMediaFrame==null){clock.Empty(tick);return;}
                    using(var bitmap=frame.VideoMediaFrame.SoftwareBitmap){
                        if(bitmap==null){clock.Empty(tick);return;}
                        // Only an acquired pixel buffer confirms delivery. The
                        // preceding observation may still be on the UI queue.
                        // A stopped session owns a different transport clock.
                        if(token!=epoch||clock!=timeline||!Active)return;
                        processing=clock.BeginFrame(sampled,tick);
                        if(!processing)return;
                        cameraTime=frame.SystemRelativeTime;
                        sample=clock.ReadFrame(ref sampled,ref sampledAt,cameraTime);
                        if(sample==CameraSample.Duplicate)return;
                        observing=objectSession;display=FieldSeen;
                        using(var gray=SoftwareBitmap.Convert(bitmap,BitmapPixelFormat.Gray8))brightness=MeanLight(gray);
                        width=bitmap.PixelWidth;height=bitmap.PixelHeight;
                        if(observing!=null&&display!=null){
                            try{compact=RoomVision.Copy(bitmap);}
                            catch(Exception){observing.Reset();}
                        }
                    }
                }
                // Never hold the camera's buffer during retinal processing
                // or while waiting for the UI, including a change of series.
                if(token!=epoch||!Active)return;
                bool restart=sample==CameraSample.NewSeries;
                var next=restart&&observing!=null?new Retina():observing;
                if(compact!=null&&observing==objectSession&&display==FieldSeen){
                    try{
                        field=next.Read(compact,restart?RetinalAim.Centre:aim,sampled,sampledAt);
                        if(field!=null)field.CameraTime=cameraTime;
                    }catch(Exception){next.Reset();}
                }
                if(compact!=null){compact.Dispose();compact=null;}
                await app.Dispatcher.InvokeAsync(delegate{
                    if(token!=epoch||!Active)return;
                    if(!CameraTimeline.Current(sampledAt,SpeakerBinding.Clock)){
                        if(restart)NewViewSeries();
                        return;
                    }
                    bool current=observing!=null&&observing==objectSession&&display!=null&&display==FieldSeen;
                    if(restart)NewViewSeries(current?next:null);
                    NoteLight(sampledAt,brightness);FrameWidth=width;FrameHeight=height;
                    if(current&&next==objectSession&&display==FieldSeen)display(field);
                });
            }catch(Exception){ReportFrameFailure(token);}
            finally{
                if(processing)clock.EndFrame();
                if(compact!=null)compact.Dispose();
            }
        }
        void ReportFrameFailure(int token)
        {
            var app=System.Windows.Application.Current;
            if(app!=null&&!app.Dispatcher.HasShutdownStarted)
                app.Dispatcher.BeginInvoke(new Action(delegate{if(token==epoch){Stop();Status="Kamera kapalı · görüntü akışı kesildi.";}}));
        }
        public DateTime LastFrame {get{var clock=timeline;return clock==null?DateTime.MinValue:clock.LastDelivery;}}
        internal long LastReceipt {get{var clock=timeline;return clock==null?0:clock.LastReceipt;}}
        internal CameraDelivery Delivery {get{var clock=timeline;return clock==null?default(CameraDelivery):clock.Delivery;}}
        internal DateTime LastObservation {get;private set;}
        long faceSegment;
        internal FaceObservation? Observation {get;private set;}
        internal Person ObservedPerson {get{return Observation.HasValue&&Observation.Value.Count==1?Identity.Current:null;}}
        internal void NoteDelivery(DateTime sampled,CameraSample sample,double? acquiredAt=null,int faceCount=0,bool suitable=true){
            var clock=timeline;if(clock!=null)clock.Received(sampled,Presence.TransportNow);
            if(sample==CameraSample.Fresh)NoteObservation(sampled,acquiredAt,faceCount,suitable);
            if(sample==CameraSample.NewSeries)NewViewSeries();
        }
        // Resetting visual evidence on the UI thread is not a second
        // delivery. In particular it must never refresh the camera timeout.
        internal void NewViewSeries(Retina next=null){
            lightAt=double.NegativeInfinity;
            ForgetView(next);
            var current=State==null?null:State();
            if(current!=null)current.Attention.Language.NewCameraSeries(current.ObservationTime);
        }
        void NoteObservation(DateTime sampled,double? acquiredAt,int faceCount,bool suitable,double heightToWidth=1,bool separated=false,int gridWidth=0){
            LastObservation=sampled;
            int count=Math.Max(0,faceCount);
            if(count!=1||!suitable||separated){Identity.NoFace();lastIdentified=DateTime.MinValue;}
            if(separated||!Observation.HasValue||Observation.Value.Count!=count||
                Observation.Value.HeightToWidth!=heightToWidth||Observation.Value.GridWidth!=gridWidth)faceSegment++;
            Observation=new FaceObservation(acquiredAt??SpeakerBinding.Clock,count,faceSegment,heightToWidth,gridWidth);
        }
        DateTime lastIdentified;
        void ForgetView(Retina next=null){
            aim=RetinalAim.Centre;
            if(objectSession!=null)objectSession=next??new Retina();
            var display=FieldSeen;if(display!=null)display(null);
            LoseRoom();
        }
        public void Expire(){if(Active)ExpireView(DateTime.UtcNow);}
        internal void ExpireView(DateTime now){
            if(now<LastObservation)NewViewSeries();
            else if(LastObservation!=DateTime.MinValue&&(now-LastObservation).TotalSeconds>CameraTimeline.SightTimeout)ForgetView();
        }
        public void Stop()
        {
            FieldSeen=null;lightAt=double.NegativeInfinity;
            LoseRoom();Recognition.Clear();lastInput=DateTime.MinValue;
            ActiveDevice=null;FrameWidth=FrameHeight=0;
            epoch++;ObjectsAllowed=false;var vision=room;room=null;if(vision!=null)vision.Dispose();Identity.Reset();Active=false;Starting=false;Seen=false;FaceX=FaceY=Area=0;Status="Kamera kapalı";
            timeline=null;LastObservation=lastIdentified=DateTime.MinValue;Interlocked.Exchange(ref nextIdentity,0);
            if(reader!=null){reader.FrameArrived-=Frame;reader.Dispose();reader=null;}
            if(camera!=null){camera.Dispose();camera=null;}
        }
        public void Dispose(){Stop();lock(inference){if(faceModel!=null)faceModel.Dispose();faceModel=null;}}
    }

    // Transient motor output from the bird's own synthesizer, in 10 ms
    // blocks. The display reads it on the playback clock without training.
    internal sealed class VocalEnvelope
    {
        const int Block=Acoustics.Rate/100;
        readonly double[] opening;
        internal VocalEnvelope(byte[] wav){
            int samples=(wav.Length-44)/2,blocks=(samples+Block-1)/Block;
            opening=new double[blocks+3];
            for(int block=0;block<blocks;block++){
                int first=block*Block,end=Math.Min(samples,first+Block);
                double power=0;
                for(int i=first;i<end;i++){
                    double sample=BitConverter.ToInt16(wav,44+2*i);
                    power+=sample*sample;
                }
                // Preserve the rig's nine-degree excursion. A completed
                // block can drive the jaw from the next boundary onwards.
                double rms=Math.Sqrt(power/Block)/32768;
                opening[block+2]=9*Math.Sqrt(rms);
            }
        }
        internal double At(double elapsed){
            double position=elapsed*Acoustics.Rate/Block;
            if(!(position>=0&&position<opening.Length-1))return 0;
            int i=(int)position;
            double blend=AviaryGeometry.Smooth(0,1,position-i);
            return opening[i]+blend*(opening[i+1]-opening[i]);
        }
    }

    public sealed class Voice : IDisposable
    {
        readonly SoundPlayer player=new SoundPlayer();
        readonly byte[] call=Call(1310,560);
        MemoryStream playing;
        VocalEnvelope effort;
        double started;
        internal double JawOpening {get{return effort==null?0:effort.At(SpeakerBinding.Clock-started);}}
        DateTime quietAfter;
        public bool CanListen {get{return DateTime.UtcNow>=quietAfter;}}
        internal static byte[] Call(double start,double glide)
        {
            var samples=new short[10560];double phase=0;
            for(int i=0;i<samples.Length;i++){
                double t=i/(double)Acoustics.Rate,local=t<.30?t:t-.33;
                double env=local<0?0:Math.Pow(Math.Max(0,Math.Sin(Math.PI*Math.Min(1,local/.30))),1.7);
                phase+=2*Math.PI*(start+(t>.33?150:0)+glide*local+23*Math.Sin(local*24))/Acoustics.Rate;
                samples[i]=(short)(6000*env*(Math.Sin(phase)+.12*Math.Sin(2*phase)));
            }
            return Acoustics.Wav(samples);
        }
        public bool Say(Motif motif,bool muted)
        {
            if(!muted&&!CanListen)return false;
            var bytes=motif==null?call:Acoustics.Render(motif);
            effort=new VocalEnvelope(bytes);started=SpeakerBinding.Clock;
            if(muted)return false;
            quietAfter=DateTime.UtcNow.AddSeconds((bytes.Length-44)/32000.0+.85);
            try{
                player.Stop();if(playing!=null)playing.Dispose();
                playing=new MemoryStream(bytes);player.Stream=playing;player.Play();started=SpeakerBinding.Clock;return true;
            }catch(InvalidOperationException){return false;}
        }
        public void Silence(){player.Stop();quietAfter=DateTime.UtcNow.AddMilliseconds(850);}
        public void Dispose(){player.Stop();player.Dispose();if(playing!=null)playing.Dispose();}
    }
}
