using System;
using System.Linq;
using System.Threading.Tasks;

namespace Tunek
{
    // Owned by the running senses. There is no window, visibility or viewer
    // subscription in this path. At most one detached sample may be in flight.
    internal sealed class SpatialInput
    {
        readonly SurfaceReader reader=new SurfaceReader();
        readonly SceneExchange exchange;
        readonly SpatialVision cortex;
        internal Action<SpatialFrame> Received;
        RetinalField camera;
        PeerCrop[] crops=new PeerCrop[0];
        WireScene remote;
        long generation;
        DateTime nextSample,nextPublish,nextRead;
        bool sharing,busy,enabled;
        internal SpatialInput(SpatialVision target,SceneExchange bridge){cortex=target;exchange=bridge;}
        internal void Start(){Clear();enabled=true;}
        internal void Camera(RetinalField field){
            if(!enabled)return;
            if(field==null){ResetSight();return;}
            if(camera==null||camera.At<field.At)camera=field;
        }
        internal void Desktop(PeerCrop[] frame){if(enabled)crops=frame??new PeerCrop[0];}
        void ResetSight(){
            generation++;camera=null;remote=null;crops=new PeerCrop[0];cortex.Reset();
            if(Received!=null)Received(null);
        }
        internal void Clear(){
            enabled=false;ResetSight();exchange.Withdraw();sharing=false;
            nextSample=nextPublish=nextRead=DateTime.MinValue;
        }
        internal void Suspend(){
            if(sharing){exchange.Withdraw();sharing=false;}
            if(cortex.Last!=null||camera!=null||remote!=null||crops.Length>0)ResetSight();
        }
        static bool SameBird(PeerCrop crop,NeighbourHabitat peer){
            var r=crop.Bounds;
            return peer!=null&&peer.Body.IntersectsWith(new System.Windows.Rect(r.Left,r.Top,r.Width,r.Height));
        }
        // A report and its 3D file can arrive on different polls. A
        // pending session describes a gap only, never a usable surface.
        internal static WireScene SelectMesh(NeighbourHabitat peer,DateTime at,bool polled,
            WireScene received,WireScene previous,out string pending){
            pending=null;
            if(peer==null)return null;
            var candidate=polled?received:previous;
            if(candidate!=null){
                if(candidate.Current(peer,at))return candidate;
                if(candidate.Session!=peer.Session||!CareReading.Recent(at,candidate.At,3))return null;
            }else if(polled){
                // No file on a real read. Only an already verified pair can survive.
                return previous!=null&&previous.Current(peer,at)?previous:null;
            }
            if(peer.FreshMeshNotice(at))pending=peer.Session;
            return null;
        }
        internal async void Sample(AviaryScene stage,Bird bird,bool desktop,DateTime at,MeshFrame hollow=null){
            if(!enabled)return;
            if(!desktop&&sharing){exchange.Withdraw();sharing=false;ResetSight();}
            if(bird.Action==Act.Uyuyor||camera!=null&&!CareReading.Recent(at,camera.At,CameraTimeline.SightTimeout)){
                if(camera!=null||cortex.Last!=null)ResetSight();
            }
            bool see=camera!=null&&bird.Action!=Act.Uyuyor;
            bool publish=desktop&&at>=nextPublish;
            if(busy||at<nextSample||(!see&&!publish))return;
            var eyes=stage.ReadEyes();if(!(eyes.PixelsPerUnit>0))return;
            eyes.AtDepth(bird.Room.Depth(bird));
            nextSample=at.AddMilliseconds(125);
            if(publish){sharing=true;nextPublish=at.AddMilliseconds(bird.Moving?650:1950);}
            bool read=desktop&&see&&at>=nextRead;
            if(read)nextRead=at.AddMilliseconds(300);
            var neighbour=desktop?bird.Room.Peer:null;
            var nest=desktop?bird.Room.Nest:null;
            var previous=remote;
            var photo=camera;var screen=crops;
            long token=generation,writeToken=exchange.Revision;
            busy=true;
            try{
                var mesh=stage.SampleSurfaces(reader,eyes,at);
                WireScene fromPeer=null;
                var output=await Task.Run(delegate{
                    if(publish)exchange.Send(mesh,eyes,writeToken);
                    if(!see)return null;
                    string pending=null;
                    if(neighbour!=null){
                        fromPeer=SelectMesh(neighbour,at,read,read?exchange.Read(neighbour,at):null,previous,out pending);
                        if(fromPeer!=null){
                            if(previous!=null&&previous.Session==fromPeer.Session&&previous.At==fromPeer.At)fromPeer=previous;
                            else fromPeer.Outline=PeerSilhouette.Project(fromPeer);
                        }
                    }
                    var alternatives=desktop?screen.Where(c=>fromPeer==null||!SameBird(c,neighbour)).ToArray():null;
                    var view=new SpatialRetina(eyes,at).Observe(photo,mesh,fromPeer,alternatives,desktop?hollow:null,neighbour,nest);
                    view.PendingMeshSession=pending;
                    if(fromPeer!=null&&!neighbour.Body.IsEmpty){
                        var r=fromPeer.Outline!=null?fromPeer.Outline.Bounds:neighbour.Body;
                        view.Body=System.Drawing.Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),
                            (int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom));
                    }
                    view.Evidence=EyeEvidence.Read(view);
                    return view;
                });
                if(!enabled||generation!=token||bird.Action==Act.Uyuyor||output==null)return;
                var delivered=DateTime.UtcNow;
                if(fromPeer!=null&&!fromPeer.Current(bird.Room.Peer,delivered))return;
                remote=fromPeer;
                bird.Room.MatchSurface(fromPeer,delivered);
                if(cortex.Receive(output,delivered)&&Received!=null)Received(output);
            }catch(Exception e){
                // An unavailable surface cannot be allowed to kill the sensor session.
                System.Diagnostics.Trace.WriteLine("Spatial input: "+e.GetType().Name);
                if(token==generation){ResetSight();nextSample=at.AddSeconds(1);}
            }finally{busy=false;}
        }
    }
}
