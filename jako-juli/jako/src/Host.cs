using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
using Rect=System.Drawing.Rectangle;

namespace Tunek
{
    [Flags]
    internal enum StreamIssue
    {
        None=0, NoPermission=1, CameraInactive=2, MicrophoneInactive=4,
        CameraMissing=8, MicrophoneMissing=16, CameraStale=32, MicrophoneStale=64,
        CameraClockAhead=128, MicrophoneClockAhead=256, StartupTimeout=512,
        MicrophoneStartup=1024, CameraStartup=2048, SessionStartup=4096, AudioProcessing=8192,
        NoLaterCameraCallback=16384, CameraBufferEmpty=32768, CameraBufferPending=65536
    }

    internal static class Presence
    {
        // Only elapsed TimeSpan ticks measure transport age. Reserve zero
        // for sessions which have yet to receive their first real buffer.
        static readonly Stopwatch transport=Stopwatch.StartNew();
        internal static long TransportNow {get{return transport.Elapsed.Ticks+1;}}
        // Classify the same snapshot used to decide freshness. Stop() clears
        // both clocks, so a second read after cleanup cannot identify a loss.
        internal static StreamIssue Inspect(bool permitted,bool camera,bool microphone,DateTime frame,DateTime buffer,DateTime now)
        {
            return InspectTransport(permitted,camera,microphone,frame.Ticks,buffer.Ticks,now.Ticks);
        }
        internal static StreamIssue InspectTransport(bool permitted,bool camera,bool microphone,long frame,long buffer,long now)
        {
            if(!permitted)return StreamIssue.NoPermission;
            var issue=StreamIssue.None;
            if(!camera)issue|=StreamIssue.CameraInactive;
            else if(frame<=0)issue|=StreamIssue.CameraMissing;
            else if(now<frame)issue|=StreamIssue.CameraClockAhead;
            else if(TimeSpan.FromTicks(now-frame).TotalSeconds>=3)issue|=StreamIssue.CameraStale;
            if(!microphone)issue|=StreamIssue.MicrophoneInactive;
            else if(buffer<=0)issue|=StreamIssue.MicrophoneMissing;
            else if(now<buffer)issue|=StreamIssue.MicrophoneClockAhead;
            else if(TimeSpan.FromTicks(now-buffer).TotalSeconds>=1.6)issue|=StreamIssue.MicrophoneStale;
            return issue;
        }
        internal static bool Continuous(FaceObservation? view,double audio,double now){
            // Both inputs use the same acquisition clock as the speaker and
            // touch circuits. A live transport is not evidence of a current face.
            return view.HasValue&&now>=view.Value.At&&now<view.Value.At+.75&&now>=audio&&now<audio+.4;
        }
        public static bool Ready(bool permitted,bool camera,bool microphone,DateTime frame,DateTime buffer,DateTime now)
        {
            return Inspect(permitted,camera,microphone,frame,buffer,now)==StreamIssue.None;
        }
        // One replaceable category, outside bird memory. No messages, device
        // names, samples, timestamps, session IDs or growing event history.
        internal static void RecordInterruption(string folder,StreamIssue issue){
            if(issue==StreamIssue.None||(issue&StreamIssue.NoPermission)!=0)return;
            try{File.WriteAllText(Path.Combine(folder,"last-interruption.txt"),issue.ToString());}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
            catch(System.Security.SecurityException){}
        }
    }

    internal static class MotorClock
    {
        // Supply the existing neural output at composition time, with a
        // fallback when the desktop stops delivering render callbacks.
        internal static bool Due(long gap,bool timer,bool visible){
            return !visible||gap>=(timer?60:14);
        }
        internal static double Seconds(long gap,double wallSeconds){
            // Taking the maximum on every frame adds rounding noise to
            // biological time. Only use wall time to bridge a suspension.
            double elapsed=Math.Max(0,gap)*.001;
            return wallSeconds>elapsed+1?wallSeconds:elapsed;
        }
    }

    public sealed partial class Host:IDisposable
    {
        readonly Store store;
        readonly HabitatPresence shared;
        readonly SpatialInput spatial;
        readonly EyeFlock eyeFlock=new EyeFlock();
        readonly string habitatFolder;
        readonly NestClient nest=new NestClient();
        long lastGeometry=-250;
        long lastShared=-1000;
        long lastNest=-1000;
        bool sharedMoving;
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly string session=Guid.NewGuid().ToString("N");
        readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
        readonly System.Drawing.Icon trayIcon;
        public readonly CameraSense Camera=new CameraSense();
        public readonly Voice Voice=new Voice();
        public readonly Hearing Ear=new Hearing();
        public readonly ScreenSense ScreenSense=new ScreenSense();
        public Bird Bird {get;private set;}
        public Habitat Habitat {get;private set;}
        public bool Quitting {get;private set;}
        bool permitted,starting,shown,watchRequested,watchStarted;
        readonly DesktopCover cover;
        long previous,saved,monitorAt;
        DateTime previousUtc=DateTime.UtcNow,rewardUntil;
        long firstDeadline;
        int epoch;
        double lastCall=-1;
        WordListener listener;
        readonly CallObservation response=new CallObservation();
        readonly PanelRequest panelRequest;
        bool openWhenReady;
        public Host(string folder):this(folder,null){}
        internal Host(string folder,PanelRequest requests,bool showTray=true)
        {
            panelRequest=requests;
            panelAccess=new PanelAccess(()=>new CareWindow(ReadCare,Maintain,ShowVision),()=>Bird.ObservationTime);
            store=new Store(folder);Bird=store.Load(DateTime.UtcNow,true);
            habitatFolder=Path.Combine(folder,"Habitat","v1");shared=new HabitatPresence(habitatFolder);
            spatial=new SpatialInput(Bird.Mind.Vision.Spatial,new SceneExchange(habitatFolder,shared.Session,
                Path.ChangeExtension(NeighbourHabitat.FileName,"p3d")));
            spatial.Received=frame=>{
                eyeFlock.Observe(frame);
                Bird.Mind.Vision.Support.Observe(frame,Bird.Mind.Vision.Continuity);
                Bird.Room.EyeSupports=frame==null?new PerchSight[0]:frame.Supports;
                Bird.Room.SeeWater(frame);
                Bird.Room.NestReport.Observe(frame);
                Bird.Room.ResidentSight=frame==null?null:frame.ResidentGrip;
                Bird.Room.ResidentSightAt=frame==null?DateTime.MinValue:frame.At;
                Bird.Mind.Vision.Forms.Observe(frame,Bird.ObservationTime);
                Bird.Attention.Language.RestrictSight(frame,Bird);
                Camera.ReadEyes(frame);
            };
            ScreenSense.SupportGeometry=()=>new[]{Bird.Room.Peer,Bird.Room.Nest};
            Bird.Speed=1;Bird.Paused=false;Camera.State=()=>Bird;
            Camera.ObjectsSeen=(observation,sampled,cameraTime)=>{
                var delivered=DateTime.UtcNow;
                if(shown&&Fresh())Bird.Attention.Language.See(Bird,observation,sampled,delivered,cameraTime);
            };
            Camera.AcceptRecognition=()=>!starting&&Fresh();
            Habitat=new Habitat{ScreenSlot=Bird.ScreenSlot};
            cover=new DesktopCover(Habitat);
            var menu=new Forms.ContextMenuStrip();
            Menu(menu,"Jako · Canlı takip ve bakım panelini aç",ShowCare);
            Menu(menu,"Jako’nun gözünden · Canlı görüntü",ShowVision);
            var learning=new Forms.ToolStripMenuItem("Öğrenme ve görüntü işleme");
            var link=learning.DropDownItems.Add("");
            var history=learning.DropDownItems.Add("");
            var devices=learning.DropDownItems.Add("");
            learning.DropDownOpening+=delegate{
                var v=Bird.Mind.Vision;
                link.Text="Python · "+(v.Worker==null?"Oturum bekleniyor":v.Worker.Status);
                history.Text="Öğrenme güncellemeleri · Görsel "+v.Associations.Sum(c=>(long)c.Trials)+
                    " · Ses "+Bird.Sounds.Where(m=>m.Association!=null).Sum(m=>(long)m.Association.Trials);
                devices.Text=Inference.Status;
            };
            menu.Items.Add(learning);
            tray.MouseUp+=delegate(object sender,Forms.MouseEventArgs e){
                if(PanelAccess.Opens(e.Button))Habitat.Dispatcher.BeginInvoke(new Action(ShowCare));
            };
            menu.Items.Add(new Forms.ToolStripSeparator());
            var displays=new Forms.ToolStripMenuItem("Tüneğin ekranı");
            displays.DropDownOpening+=delegate{
                displays.DropDownItems.Clear();
                foreach(var sc in Habitat.Screens()){
                    var device=sc.DeviceName;displays.DropDownItems.Add(device,null,delegate{MoveTo(device);});
                }
            };
            menu.Items.Add(displays);
            var mute=new Forms.ToolStripMenuItem("Jako’nun sesini kıs"){Checked=Bird.Muted,CheckOnClick=true};
            mute.CheckedChanged+=delegate{Bird.Muted=mute.Checked;if(Bird.Muted)Voice.Silence();Save();};menu.Items.Add(mute);
            Menu(menu,"Hafızayı dışa aktar",Export);
            Menu(menu,"Yedeği geri yükle",Restore);
            Menu(menu,"Yüz ve konuşmacı hafızasını sil",ForgetFaces);
            Menu(menu,"Algıları kapat ve çık",Quit);
            Menu(menu,"Çıkış",Quit);
            trayIcon=JakoIcon.Load(Forms.SystemInformation.SmallIconSize.Width);
            tray.Icon=trayIcon;tray.Text="Jako · Açılış izni bekleniyor";
            tray.ContextMenuStrip=menu;tray.Visible=showTray;
            previous=elapsed.ElapsedMilliseconds;
            previousUtc=DateTime.UtcNow;
            timer.Interval=TimeSpan.FromMilliseconds(40);timer.Tick+=Tick;timer.Start();
            Application.Current.SessionEnding+=SessionEnding;
        }
        void RefreshCover(){
            if(cover.Update(cover.Obscured(),Habitat,null,ScreenSense,Bird))
                watchStarted=false;
        }
        void Menu(Forms.ContextMenuStrip menu,string text,Action action){menu.Items.Add(text,null,delegate{Habitat.Dispatcher.BeginInvoke(action);});}
        void SessionEnding(object sender,SessionEndingCancelEventArgs e){Save();}
        internal async Task Start(bool screen,bool faces,bool visitors,bool speaker=false)
        {
            if(permitted||Quitting||!Bird.Vitals.Alive)return;
            int token=++epoch;permitted=true;starting=true;watchRequested=screen;watchStarted=false;firstDeadline=Presence.TransportNow+25*TimeSpan.TicksPerSecond;
            spatial.Start();
            ScreenSense.PreviewOwner=screen?new object():null;
            var stage=StreamIssue.MicrophoneStartup;
            try{
                Ear.Open();stage=StreamIssue.CameraStartup;await Camera.Start();
                if(token!=epoch)return;
                if(!Camera.Active)throw new IOException(Camera.Status);
                Camera.FieldSeen=spatial.Camera;
                stage=StreamIssue.SessionStartup;
                if(faces){
                    foreach(var p in Bird.People){
                        p.Unlock();
                        if(speaker&&p.Owner&&p.Vector!=null)p.Speaker.Unlock();
                    }
                    if(!Bird.People.Any(p=>p.Owner))Camera.Identity.Begin("Bakıcım",true);
                    Camera.Identity.AllowNewcomers(visitors);
                    Bird.Attention.Recall.Enabled=true;
                    Bird.Attention.Speaker.Enabled=Camera.VoiceAllowed=speaker;
                    Camera.ProfilesAllowed=true;
                }
                firstDeadline=Presence.TransportNow+8*TimeSpan.TicksPerSecond;
            }catch(Exception e){if(token==epoch)StreamEnded("Jako görünemiyor. "+e.Message,stage);}
            finally{if(token==epoch)starting=false;}
        }
        StreamIssue CurrentStreams(){
            // Read the clock after the transport timestamps. A camera callback
            // may advance independently while the UI is evaluating this tick.
            var camera=Camera.Delivery;
            return camera.Describe(Presence.InspectTransport(permitted,Camera.Active,Ear.Active,camera.Tick,Ear.LastReceipt,Presence.TransportNow));
        }
        bool Fresh(){return CurrentStreams()==StreamIssue.None;}
        void Tick(object sender,EventArgs e)
        {
            if(Quitting)return;
            if(sender==timer&&panelRequest!=null&&panelRequest.Take())ShowCare();
            if(!Bird.Vitals.Alive){EndLife();return;}
            long now=elapsed.ElapsedMilliseconds;
            if(!MotorClock.Due(now-previous,sender==timer,shown&&!cover.Covered))return;
            var utc=DateTime.UtcNow;
            double dt=MotorClock.Seconds(now-previous,(utc-previousUtc).TotalSeconds);
            bool clockReversed=utc<previousUtc;
            previous=now;previousUtc=utc;
            RefreshCover();
            if(clockReversed&&Camera.Active)Camera.NewViewSeries();
            else Camera.Expire();
            bool present=!starting&&Fresh();

            bool seen=present&&Camera.Seen;
            var person=seen?Camera.ObservedPerson:null;
            Life.ObservePerson(Bird,seen,person);
            response.Update(person,utc,false);
            bool listening=shown&&present&&Voice.CanListen&&Bird.Action!=Act.Uyuyor;
            // Life.Advance consumes this tick after the queued audio callbacks.
            try{Ear.Pump(listening,Hear,Bird.ObservationTime+dt);}
            catch(Exception err){StreamEnded(err.Message,StreamIssue.AudioProcessing);return;}
            var checkedAt=DateTime.UtcNow;
            if(careWindow!=null&&careWindow.WindowState!=WindowState.Minimized)
                careSignals.Sound(checkedAt,listening,Ear.Activity,Ear.DisplayRms);
            var issue=starting?StreamIssue.StartupTimeout:CurrentStreams();
            present=issue==StreamIssue.None;
            if(!present&&permitted&&(shown||Presence.TransportNow>=firstDeadline)){StreamEnded("Kamera veya mikrofondan veri gelmiyor. Cihazlar hazır olduğunda Jako’yu yeniden açabilirsin.",issue);return;}
            Bird.FaceX=Bird.PersonSeen?Camera.FaceX:0;Bird.FaceY=Bird.PersonSeen?Camera.FaceY:0;
            Bird.FaceArea=Bird.PersonSeen?Camera.Area:0;Bird.Brightness=present?Camera.Brightness:.5;
            if(present&&watchRequested&&now-lastGeometry>=250){
                lastGeometry=now;
                var previousPeer=Bird.Room.Peer;
                Bird.Room.UpdatePeer(NeighbourHabitat.Read(NeighbourHabitat.FileName,Bird.Id,()=>DateTime.UtcNow,previousPeer));
                var sample=Bird.Room.ContactSample;
                Bird.WaterBook.Receipt(sample);
                if(sample==null||!sample.Vent.HasValue||previousPeer!=null&&sample.Session!=previousPeer.Session)
                    shared.Contact.Clear();
                Bird.Room.Nest=NeighbourHabitat.Read(Path.Combine(habitatFolder,"nest.json"),Bird.Id,()=>DateTime.UtcNow,Bird.Room.Nest);
                Bird.Room.CheckSupport(Bird);
            }
            if(dt>10)Life.AdvanceAway(Bird,dt);else Life.Advance(Bird,dt);
            if(!Bird.Vitals.Alive){EndLife();return;}
            Camera.ObjectsAllowed=present&&!cover.Covered&&!Bird.Paused&&Bird.Action!=Act.Uyuyor;
            if(present){
                if(!shown){
                    Habitat.Render(Bird);Habitat.Show();shown=true;
                    Bird.Mind.Vision.Worker=new LocalLearning(AppDomain.CurrentDomain.BaseDirectory);
                    if(store.StartedManual||openWhenReady)Habitat.Dispatcher.BeginInvoke(new Action(ShowCare));
                    if(visionWhenReady)Habitat.Dispatcher.BeginInvoke(new Action(ShowVision));
                    visionWhenReady=false;
                    openWhenReady=false;
                    System.Windows.Media.CompositionTarget.Rendering+=MotorFrame;
                    tray.Text=watchRequested?"Jako · Takip ve bakım · Kamera, mikrofon ve ekran açık":"Jako · Takip ve bakım · Kamera ve mikrofon açık";
                }
                if(watchRequested&&!cover.Covered&&!watchStarted){watchStarted=true;Watch();}
                double onset=Bird.Time-Bird.Elapsed;
                if(Bird.Action==Act.Sesleniyor&&lastCall!=onset){
                    var motif=Acoustics.CurrentVoice(Bird);
                    if(Voice.Say(motif,Bird.Muted)){
                        Bird.Attention.Language.Said(Bird,motif);
                        bool peer=Bird.Attention.SocialFocus.Peer(Bird);
                        if(peer)Bird.Attention.Flock.BeginAction(Bird,SocialCircuit.Call);
                        response.Start(peer?null:person,DateTime.UtcNow);
                        rewardUntil=motif==null?DateTime.MinValue:utc.AddSeconds(8);
                    }
                    lastCall=onset;
                }
                bool movingAtRender=Bird.Moving;
                Habitat.Scene.VocalOpening=Voice.JawOpening;
                Habitat.Render(Bird);
                if(cover.Covered||Bird.Paused)spatial.Suspend();
                else spatial.Sample(Habitat.Scene,Bird,watchRequested,DateTime.UtcNow,watchRequested?nest.Read(Bird.Room.Nest,DateTime.UtcNow):null);
                Habitat.Scene.SenseFeathers(Bird);
                bool pointer=Habitat.SamplePointer(Bird);
                // Same monotonic time base as the camera's acquisition stamp.
                double pointerClock=SpeakerBinding.Clock;
                bool continuous=Presence.Continuous(Camera.Observation,Ear.LastTimedAt,pointerClock);
                var roomSound=Ear.WindowActivity(pointerClock);
                Bird.Attention.ObserveSenses(Bird,continuous,roomSound==true,!listening||!roomSound.HasValue||!Voice.CanListen,pointer,Camera.Observation,pointerClock);
                Life.AfterRoomFrame(Bird);
                if(watchRequested&&!cover.Covered){
                    var scene=Habitat.Scene;
                    var feet=scene.PointToScreen(scene.GroundBelowFeet())+Habitat.BirdOffset;
                    var flock=Bird.Attention.Flock;
                    if(!flock.SelfMotion.Record(DateTime.UtcNow,Pixels(feet),Pixels(scene.PointToScreen(scene.Support(Place.Tunek))),
                        Pixels(scene.PointToScreen(scene.Support(Place.Suluk))))||Bird.Room.Blocked)
                        flock.InterruptApproach();
                }
                if(movingAtRender!=sharedMoving||now-lastShared>=(movingAtRender?250:1000)){
                    lastShared=now;sharedMoving=movingAtRender;
                    SharePresence(DateTime.UtcNow,now);
                }
                if(now-monitorAt>=2500){Habitat.LayoutOnScreen();Bird.Screen=Habitat.Device;monitorAt=now;}
            }
            if(now-saved>=(Bird.WaterBook.Dirty?1000:15000)){Save();saved=now;}
        }
        void MotorFrame(object sender,EventArgs e){
            if(shown&&!cover.Covered)Tick(sender,e);
        }
        void Hear(short[] audio)
        {
            if(!shown||!Fresh()||Bird.Paused||Bird.Action==Act.Uyuyor)return;
            int token=epoch;var bird=Bird;var scene=bird.Attention.Language;
            var flock=bird.Attention.Flock;
            double duration=audio.Length/(double)Acoustics.Rate;
            var clock=Ear.Timing(duration);
            var device=Ear.DeviceTiming(duration);
            var capture=new DeviceClip(device);
            var exposure=ScreenSense.HasFrame?flock.Listening(bird,clock,device):null;
            bool peerVisible=ScreenSense.HasFrame&&flock.PeerDuring(bird,clock);
            double frameAge=(DateTime.UtcNow-ScreenSense.ScanStartedUtc).TotalSeconds;
            // Use one capture interval for the face track, speaker and
            // recall. The simulation clock still dates the language trace.
            var episode=scene.Begin(bird,session,exposure!=null&&exposure.Shared,
                !cover.Covered&&ScreenSense.HasFrame&&frameAge>=0&&frameAge<=3,capture.End,
                Camera.Identity.During(bird.VisiblePerson,capture),clock);
            var speaker=bird.Attention.Speaker;
            if(episode==null){
                if(speaker.Enabled&&bird.Attention.Recall.Enabled)speaker.Flow.Skip(VoiceResult.QueueFull);
                return;
            }
            var window=speaker.Capture(bird,capture,peerVisible,audio);
            var dispatcher=Habitat.Dispatcher;
            if(listener==null)listener=new WordListener(message=>dispatcher.BeginInvoke(new Action(delegate{
                if(token==epoch&&!Quitting)Notice(message);
            })));
            // Only the visible observer can request the current caption. Never
            // write recognizer text into the bird, its word key or its journal.
            var observer=careWindow;
            double clipStart,clipEnd=0;
            var caption=observer!=null&&observer.WindowState!=WindowState.Minimized&&
                clock.TryClip(out clipStart,out clipEnd)&&clipStart>=careSignals.Opened?
                new System.Collections.Generic.List<string>():null;
            double captured=caption!=null?clipEnd:0;
            bool queued=listener.Submit(audio,bird.Id,exposure!=null||peerVisible&&window!=null,window!=null,(words,fallback,call,print)=>dispatcher.BeginInvoke(new Action(delegate{
                if(token!=epoch||Quitting||!shown||!Fresh()||!scene.Contains(episode)||
                    bird.Action==Act.Uyuyor||bird.Paused){
                    speaker.Discard(window);scene.Discard(episode);return;
                }
                if(caption!=null&&observer==careWindow&&observer.WindowState!=WindowState.Minimized&&words.Count==caption.Count)
                    careSignals.Decode(captured,bird.ObservationTime,caption,fallback!=null&&fallback.Length>0);
                speaker.Receive(bird,window,print,words.Any(w=>w.Confidence>=.8),call);
                if(words.Count>0)scene.Recognized(bird,episode,words);
                else{
                    if(ScreenSense.HasFrame)flock.Heard(bird,exposure,call);
                    scene.Nonverbal(bird,episode,fallback);
                }
            })),caption);
            if(!queued){speaker.Discard(window,true);scene.Discard(episode);}
            response.Update(Bird.VisiblePerson,DateTime.UtcNow,true);
            Camera.Identity.Positive(Bird);
            if(DateTime.UtcNow<=rewardUntil){Acoustics.Reward(Bird);rewardUntil=DateTime.MinValue;}
        }
        void SharePresence(DateTime utc,long now)
        {
            var box=Habitat.ScreenBody();
            if(box.IsEmpty){shared.Withdraw();return;}
            var a=box.TopLeft;var b=box.BottomRight;
            var scene=Habitat.Scene;
            var display=PresentationSource.FromVisual(scene);
            if(display==null||display.CompositionTarget==null){shared.Withdraw();return;}
            var left=scene.PointToScreen(scene.BranchTip(false));
            var right=scene.PointToScreen(scene.BranchTip(true));
            // Preserve mesh slot numbers until the publisher assigns their names.
            var parts=scene.ContactParts().Select(r=>{
                if(r.IsEmpty)return Rect.Empty;
                var low=scene.PointToScreen(r.TopLeft)+Habitat.BirdOffset;
                var high=scene.PointToScreen(r.BottomRight)+Habitat.BirdOffset;
                return Rect.FromLTRB((int)Math.Floor(low.X),(int)Math.Floor(low.Y),(int)Math.Ceiling(high.X),(int)Math.Ceiling(high.Y));
            }).ToArray();
            double foodDepth,waterDepth;
            var food=scene.BowlRim(false,out foodDepth);var water=scene.BowlRim(true,out waterDepth);
            var eyes=watchRequested&&!cover.Covered?scene.ReadEyes():null;
            if(eyes!=null)eyes.AtDepth(Bird.Room.Depth(Bird));
            shared.Publish(Bird,Rect.FromLTRB((int)Math.Floor(a.X),(int)Math.Floor(a.Y),(int)Math.Ceiling(b.X),(int)Math.Ceiling(b.Y)),
                left,right,display.CompositionTarget.TransformToDevice.M11,scene.VisiblePose,utc,food,water,parts,foodDepth,waterDepth,
                eyes==null?null:scene.VentOnDesktop(eyes),eyes);
            if(now-lastNest<1000)return;
            lastNest=now;
            nest.Ensure(utc,Bird.Room.Nest);
        }

        Rect[] Exclusions()
        {
            // A projected camera/peer image must never become another bird
            // in the desktop detector's next input.
            var excluded=new System.Collections.Generic.List<Rect>();
            if(visionWindow!=null&&visionWindow.Displaying)excluded.Add(visionWindow.DisplayBounds());
            if(!Habitat.IsVisible)return excluded.ToArray();
            var bounds=Habitat.ScreenBody();
            if(bounds.IsEmpty)return excluded.ToArray();
            bounds.Inflate(8,8);
            var a=bounds.TopLeft;
            var b=bounds.BottomRight;
            excluded.Add(Rect.FromLTRB((int)Math.Floor(a.X),(int)Math.Floor(a.Y),(int)Math.Ceiling(b.X),(int)Math.Ceiling(b.Y)));
            return excluded.ToArray();
        }
        static System.Drawing.PointF Pixels(Point p){return new System.Drawing.PointF((float)p.X,(float)p.Y);}
        async void Watch()
        {
            await ScreenSense.Watch(Exclusions,seen=>{
                RefreshCover();
                if(cover.Covered)return;
                if(!ScreenSense.HasFrame){
                    spatial.Desktop(null);eyeFlock.Reset();
                    Bird.Attention.ScreenUnavailable(Bird);return;
                }
                if(!shown||!Fresh())return;
                Bird.Room.Sights=ScreenSense.Supports;
                PublishPeerInput(ScreenSense.Visible);
                var readAt=DateTime.UtcNow;
                double deviceNow=SpeakerBinding.Clock;
                if(!eyeFlock.Take(readAt))return;
                var visible=eyeFlock.Visible;
                var captured=eyeFlock.At;
                double frameAge=Math.Max(0,(readAt-captured).TotalSeconds);
                var flock=Bird.Attention.Flock;
                var target=flock.Attend(Bird,visible,eyeFlock.Count,flock.SelfMotion.At(captured),frameAge,captured,deviceNow-frameAge);
                seen=target!=null;
                Bird.Room.Seen=System.Windows.Rect.Empty;
                if(seen){
                    var r=target.Sight.Bounds;
                    var eyes=Habitat.Scene.ReadEyes();
                    var origin=eyes.PixelsPerUnit>0?eyes.Desktop:Habitat.Scene.PointToScreen(Habitat.Scene.GroundBelowFeet())+Habitat.BirdOffset;
                    Bird.Room.Seen=new System.Windows.Rect(r.X,r.Y,r.Width,r.Height);Bird.Room.SeenAt=target.Sight.CapturedUtc;
                    var centre=new Point(r.Left+r.Width*.5,r.Top+r.Height*.5);
                    Bird.Attention.Flock.NearestPerch=Habitat.Scene.ClosestStation(Habitat.Scene.PointFromScreen(centre).X,Bird.Station);
                    var display=Forms.Screen.FromPoint(new System.Drawing.Point((int)origin.X,(int)origin.Y)).Bounds;
                    double dx=r.Left+r.Width*.5-origin.X,dy=origin.Y-r.Top-r.Height*.5;
                    // A nearby visible surface can straddle the eyes. Movement of
                    // its outline through the midpoint is not a change of side.
                    if(r.Right<=origin.X)Bird.ScreenLeft=true;
                    else if(r.Left>=origin.X)Bird.ScreenLeft=false;
                    Bird.Attention.LocateScreen(dx/(display.Width*.42),dy/(display.Height*.50));
                }
                Life.ObserveBird(Bird,seen);
            });
            if(permitted&&!Quitting&&!ScreenSense.Active&&ScreenSense.Status.Contains("durdu"))Notice(ScreenSense.Status);
        }
        void Notice(string message){tray.BalloonTipText=message;tray.BalloonTipTitle="Tünek";tray.ShowBalloonTip(4500);}
        void Stop(string message)
        {
            if(visionWindow!=null)visionWindow.Close();
            Camera.FieldSeen=null;ScreenSense.PreviewOwner=null;ScreenSense.Previews=null;spatial.Clear();
            panelAccess.Close();
            System.Windows.Media.CompositionTarget.Rendering-=MotorFrame;
            shared.Withdraw();
            Bird.Room.Reset();Habitat.ReturnBird();nest.Read(null,DateTime.UtcNow);
            ++epoch;permitted=starting=shown=false;if(Habitat.IsVisible)Habitat.Hide();
            var learner=Bird.Mind.Vision.Worker;
            Bird.Mind.Vision.Worker=null;
            if(learner!=null)learner.Dispose();
            if(listener!=null){listener.Dispose();listener=null;}
            Camera.VoiceAllowed=Bird.Attention.Speaker.Enabled=false;
            Camera.ProfilesAllowed=false;Camera.Stop();Ear.Dispose();ScreenSense.Stop();Voice.Silence();
            Bird.Attention.Recall.Enabled=false;
            foreach(var p in Bird.People){p.Vector=null;p.Engram.Pattern=null;p.Speaker.Lock();}
            Bird.PersonSeen=Bird.OwnerVisible=Bird.ScreenBird=false;Bird.PersonTrust=0;Bird.VisiblePerson=null;Bird.Attention.Clear();response.Clear();rewardUntil=DateTime.MinValue;
            tray.Text="Jako · Algılar kapalı";if(!Quitting)Notice(message);
        }
        void StreamEnded(string message,StreamIssue issue)
        {
            Stop(message);
            var closing=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
            closing.Tick+=delegate{closing.Stop();if(!Quitting)Quit();};closing.Start();
            Presence.RecordInterruption(Path.GetDirectoryName(store.FileName),issue);
        }
        internal void EndLife()
        {
            if(Quitting)return;
            Quitting=true;timer.Stop();Stop("");Save();
            MessageBox.Show(Bird.Vitals.EndMessage(Bird.Name)+" Hafızası bu bilgisayarda korunuyor.","Tünek",MessageBoxButton.OK,MessageBoxImage.Information);
            Application.Current.Shutdown();
        }
        void Save(){try{store.Save(Bird);}catch(Exception e){if(!Quitting)Notice("Kayıt yazılamadı. "+e.Message);}}
        public void MoveTo(string device){
            int slot=Array.FindIndex(Habitat.Screens(),s=>s.DeviceName==device);
            if(slot<0)return;
            Bird.ScreenSlot=Habitat.ScreenSlot=slot;
            Habitat.LayoutOnScreen();Bird.Screen=Habitat.Device;Save();
        }
        void Export()
        {
            var d=new Microsoft.Win32.SaveFileDialog{FileName="Tunek-hafiza.xml",Filter="Tünek kaydı (*.xml)|*.xml"};
            if(d.ShowDialog()!=true)return;
            try{store.Export(d.FileName,Bird);}catch(Exception e){Notice(e.Message);}
        }
        void Restore()
        {
            var d=new Microsoft.Win32.OpenFileDialog{InitialDirectory=Path.GetDirectoryName(store.FileName),Filter="Tünek kaydı|*.xml;*.bak"};
            if(d.ShowDialog()!=true)return;
            try{
                var selected=Store.Read(d.FileName);
                if(MessageBox.Show(selected.Name+" adlı papağanın yedeği yüklensin mi?","Tünek",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                Stop("Yedek yüklendiğinde Jako’yu yeniden açabilirsin.");
                Bird=selected;Bird.Feeding.HandOver();Bird.Speed=1;Bird.Paused=false;Habitat.ScreenSlot=Bird.ScreenSlot;Habitat.InvalidateTraces();Save();Quit();
            }catch(Exception e){Notice(e.Message);}
        }
        void ForgetFaces()
        {
            if(MessageBox.Show("Kayıtlı yüz ve konuşmacı profilleri ile otomatik yedekteki kopyaları silinsin mi?","Tünek",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            Stop("Yüz hafızası kapatıldı.");Bird.People.Clear();Bird.Caregiver="";
            try{store.Forget(Bird);Quit();}catch(Exception e){Notice(e.Message);}
        }
        public void Quit(){Quitting=true;Application.Current.Shutdown();}
        public void Dispose()
        {
            cover.Dispose();
            Quitting=true;timer.Stop();Stop("");Save();if(Application.Current!=null)Application.Current.SessionEnding-=SessionEnding;
            tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();if(trayIcon!=null)trayIcon.Dispose();
            Camera.Dispose();Voice.Dispose();
        }
    }
    public static class Program
    {
        [STAThread] public static void Main(string[] args)
        {
            if(args.Length>0&&args[0]=="--ortak-yuva"||
               String.Equals(Path.GetFileNameWithoutExtension(System.Reflection.Assembly.GetExecutingAssembly().Location),
                   "OrtakYuva",StringComparison.OrdinalIgnoreCase)){
                string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tunek","Habitat","v1");
                NestService.Run(folder);return;
            }
            bool own;
            using(var requests=new PanelRequest(@"Local\Tunek.Desktop.v1.Panel"))
            using(var mutex=new Mutex(true,@"Local\Tunek.Desktop.v1",out own)){
                if(!own){requests.Request();return;}
                try{
                    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tunek");
                    using(var host=new Host(folder,requests)){
                        app.Dispatcher.BeginInvoke(new Action(async delegate{
                            if(!host.Bird.Vitals.Alive){host.EndLife();return;}
                            var consent=new StartupConsent();
                            if(consent.ShowDialog()==true)await host.Start(consent.ScreenAllowed,consent.FacesAllowed,consent.VisitorsAllowed,consent.SpeakerAllowed);
                            else if(!host.Quitting)host.Quit();
                        }));
                        app.Run();
                    }
                }catch(Exception e){MessageBox.Show(e.Message,"Tünek açılamadı",MessageBoxButton.OK,MessageBoxImage.Error);}
            }
        }
    }
}
