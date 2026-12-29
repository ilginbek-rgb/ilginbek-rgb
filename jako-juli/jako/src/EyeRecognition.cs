using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;

namespace Tunek
{
    public sealed partial class CameraSense
    {
        internal readonly RecognitionFlow Recognition=new RecognitionFlow();
        EyeRoom previousRoom;
        SpatialFrame latest;
        System.Drawing.Rectangle faceBox;
        long viewGeneration;
        bool recognizing;
        DateTime lastInput;
        void LoseRoom(){
            viewGeneration++;previousRoom=null;latest=null;faceBox=System.Drawing.Rectangle.Empty;aim=RetinalAim.Centre;
            Observation=null;Seen=false;FaceX=FaceY=Area=0;
            Identity.NoFace();LastObservation=lastIdentified=DateTime.MinValue;
            nextIdentity=0;Status="Kamera açık · oda görüşü bekleniyor";
        }
        internal static bool Independent(SpatialFrame f,DateTime last,DateTime now){
            return f!=null&&f.CameraAt>last&&f.Current(now)&&f.Eyes.Closure<=.55&&f.Pixels[7]>=64;
        }
        internal static bool CanLocate(SpatialFrame sample,SpatialFrame view,DateTime now){
            return sample!=null&&sample.SameRoomGrid(view)&&view.At>=sample.At&&view.CameraAt>=sample.CameraAt&&
                view.Current(now)&&view.Eyes.Closure<=.55&&view.Pixels[7]>=64;
        }
        // Called on the UI thread only after the spatial field has been transduced.
        // Model work cannot hold up the camera or change the bird's pose.
        internal async void ReadEyes(SpatialFrame frame){
            var observing=objectSession;var face=detector;var vision=room;
            if(frame==null||observing==null||frame.Pixels[7]<64||frame.Eyes.Closure>.55){
                if(Observation.HasValue||previousRoom!=null||recognizing)LoseRoom();
                return;
            }
            if((latest!=null&&!latest.SameRoomGrid(frame))||(Seen&&!EyeRoom.FaceWithin(frame,faceBox)))LoseRoom();
            latest=frame;
            if(!Active||recognizing||face==null||vision==null||!Independent(frame,lastInput,DateTime.UtcNow))return;
            var bird=State==null?null:State();
            if(bird==null||bird.Paused||bird.Action==Act.Uyuyor)return;
            int token=epoch;long generation=viewGeneration;
            bool profiles=ProfilesAllowed,voice=VoiceAllowed;
            bool compare=profiles&&(Identity.Enrolling||Identity.AutoMeet||bird.People.Count>0);
            bool match=compare&&CheckIdentity(frame.CameraAt);
            // Snapshot the previous rectified box on the UI thread. The
            // detector must not read evolving track state on its worker.
            var tracked=compare&&SingleView?faceBox:System.Drawing.Rectangle.Empty;
            var previous=previousRoom;lastInput=frame.CameraAt;
            recognizing=true;
            try{
                var result=await Task.Run(async delegate{
                    var roomView=EyeRoom.From(frame);
                    if(roomView==null)return null;
                    roomView.MotionAfter(previous);
                    return await Detect(roomView,face,match,profiles&&voice,token,tracked);
                });
                var delivered=DateTime.UtcNow;
                if(token!=epoch||generation!=viewGeneration||!Active||observing!=objectSession||bird.Paused||
                    bird.Action==Act.Uyuyor||result==null||!frame.Current(delivered)||!CanLocate(frame,latest,delivered))return;
                if(result.Count>0&&!EyeRoom.FaceWithin(latest,result.Box)){LoseRoom();return;}
                if(result.Suitable&&profiles&&latest!=frame&&!EyeRoom.IdentityWithin(latest,result.Box))result.Suitable=false;
                if(!Double.IsNaN(result.Contrast)&&latest!=frame&&!EyeRoom.SpeechWithin(latest,result.Box))
                    result.Contrast=result.Reference=Double.NaN;
                previousRoom=result.Room;
                var sampled=frame.CameraAt;
                vision.Offer(result.Room,field=>{
                    var app=System.Windows.Application.Current;
                    if(app!=null&&!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(new Action(delegate{
                        if(token==epoch&&generation==viewGeneration&&Active&&observing==objectSession&&ObjectsSeen!=null&&
                            CanLocate(frame,latest,DateTime.UtcNow))
                            ObjectsSeen(EyeRoom.AtDelivery(latest,field),sampled,frame.CameraTime);
                    }));
                });
                ApplyView(bird,result,profiles&&ProfilesAllowed,voice&&VoiceAllowed);
            }catch(Exception e){
                System.Diagnostics.Trace.WriteLine("Eye recognition: "+e.GetType().Name);
                if(token==epoch&&generation==viewGeneration)LoseRoom();
            }finally{recognizing=false;}
        }
        internal sealed class FaceView
        {
            internal EyeRoom Room;
            internal int Count;
            internal System.Drawing.Rectangle Box;
            internal bool Suitable,Matched,Multiple;
            internal double Area,Reference=Double.NaN,Contrast=Double.NaN;
            internal System.Windows.Point Direction;
            internal float[] Vector,Edges;
        }
        bool SingleView {get{return Observation.HasValue&&Observation.Value.Count==1;}}
        // EyeRoom uses a fixed room grid even when the head rotates. Two
        // disjoint rectangles cannot establish continuity by location alone.
        static bool Disjoint(System.Drawing.Rectangle prior,System.Drawing.Rectangle current){
            return prior.Width>0&&prior.Height>0&&current.Width>0&&current.Height>0&&!prior.IntersectsWith(current);
        }
        internal async Task<FaceView> Detect(EyeRoom field,FaceDetector face,bool identify,bool voice,int token,
            System.Drawing.Rectangle tracked=default(System.Drawing.Rectangle)){
            var result=new FaceView{Room=field};
            using(var color=field.Image())
            using(var gray=SoftwareBitmap.Convert(color,BitmapPixelFormat.Gray8)){
                var all=await WinTask.Run(face.DetectFacesAsync(gray));
                var faces=all.Select(f=>f.FaceBox).Where(b=>field.Supports(b))
                    .OrderByDescending(b=>(double)b.Width*b.Height).ToArray();
                result.Count=faces.Length;
                if(faces.Length==0)return result;
                var box=faces[0];
                result.Box=new System.Drawing.Rectangle((int)box.X,(int)box.Y,(int)box.Width,(int)box.Height);
                result.Area=(double)box.Width*box.Height/(gray.PixelWidth*gray.PixelHeight);
                result.Direction=FaceDirection(box,gray.PixelWidth,gray.PixelHeight);
                result.Multiple=all.Count>1;
                result.Suitable=!result.Multiple&&box.Width>=RecognitionFlow.MinWidth&&EyeRoom.IdentityWithin(field.Input,result.Box);
                if(!result.Suitable)return result;
                if(voice&&EyeRoom.SpeechWithin(field.Input,result.Box))result.Contrast=SpeakerBinding.Mouth(gray,box,out result.Reference);
                if(identify||Disjoint(tracked,result.Box))lock(inference){
                    if(token==epoch&&ProfilesAllowed){
                        if(faceModel==null)faceModel=new FaceModel();
                        result.Vector=faceModel.Feature(color,box,out result.Edges);
                        result.Matched=true;
                    }
                }
            }
            return result;
        }
        internal bool IdentityDue(DateTime sampled){return sampled.Ticks>=nextIdentity;}
        internal bool CheckIdentity(DateTime sampled){return IdentityDue(sampled)||Identity.Current!=null;}
        internal void ApplyView(Bird bird,FaceView view,bool profiles,bool voice){
            var input=view.Room.Input;var sampled=input.CameraAt;var sampledAt=input.Acquired;
            var direction=view.Direction;
            // A second person can replace the first at exactly the same
            // location. Checking continuity cannot train a stable face more
            // often just because more camera frames were available.
            bool verify=profiles&&view.Suitable&&view.Matched&&Identity.Current!=null&&!IdentityDue(sampled);
            bool jump=profiles&&view.Suitable&&!view.Matched&&
                (Math.Abs(direction.X-FaceX)>.36||Math.Abs(direction.Y-FaceY)>.32);
            bool separated=SingleView&&view.Count==1&&(Disjoint(faceBox,view.Box)||jump||
                verify&&!Identity.FitsTrack(bird,view.Vector));
            long priorBreaks=Identity.TrackBreaks,priorSegment=faceSegment;
            NoteObservation(sampled,sampledAt,view.Count,view.Suitable,input.RoomHeight/(double)input.RoomWidth,separated,input.RoomWidth);
            Status=view.Count==0?"Görüşte yüz algılanmadı":"Yüz görünüyor";
            if(!view.Suitable||separated)nextIdentity=0;
            if(profiles&&(AcceptRecognition==null||AcceptRecognition())){
                if(separated||!view.Suitable&&(view.Count>0||Seen))bird.Attention.Recall.AmbiguousView();
                bool vote=view.Suitable&&view.Matched&&(!verify||separated);
                if(vote){
                    Identity.Frame(bird,view.Vector,lastIdentified==DateTime.MinValue?0:(sampled-lastIdentified).TotalSeconds,view.Edges,sampledAt);
                    // Finish an unresolved track on fresh captures. Once a
                    // face is known, resume the ordinary recognition cadence.
                    nextIdentity=sampled.AddMilliseconds(Identity.Gathering?CameraTimeline.SampleIntervalMs:700).Ticks;
                    lastIdentified=sampled;
                }
                // A scheduled vote can disprove the track just as an
                // intermediate check can. Publish that boundary to both
                // sensors before they compare positions or mouth contrast.
                // Keep the new first vote. Don't split a spatial break twice.
                if(Identity.TrackBreaks!=priorBreaks&&faceSegment==priorSegment){
                    var observed=Observation.Value;
                    Observation=new FaceObservation(observed.At,observed.Count,++faceSegment,observed.HeightToWidth,observed.GridWidth);
                }
                if(voice)bird.Attention.Speaker.ViewAt(sampledAt,view.Count>0,view.Suitable?Identity.Current:null,
                    view.Contrast,view.Reference,vote?Identity.DirectRun:null,Observation.Value.Segment);
                Recognition.Count(view,Identity.Current);
                if(Identity.Status.Length>0)Status=Identity.Status;
            }
            bird.Attention.Flock.RoomView(sampledAt,view.Count>0);
            faceBox=view.Box;Seen=view.Count>0;FaceX=direction.X;FaceY=direction.Y;Area=view.Area;
            aim=RetinalAim.Observe(bird,sampled,Seen,FaceX,FaceY);
        }
    }
}
