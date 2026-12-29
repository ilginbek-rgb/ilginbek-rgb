using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // A single short-lived landmark in scene coordinates. Only accumulated
    // reveal outcomes are saved. Recalled geometry never enters the motor map.
    internal sealed class SupportRecall
    {
        enum View { Unmeasured, Delayed, Hidden, Outside, Agrees, Changed }
        struct SurfaceVotes
        {
            public int Total,WithoutMesh,WithoutHollow,WithoutResident;
            public void Add(bool local,bool hollow){
                Total++;
                if(local)WithoutMesh++;
                if(!hollow)WithoutHollow++;
                if(!local||hollow)WithoutResident++;
            }
            // Compare only the sources necessary for a four-point verdict.
            // A stray fifth pixel at the edge cannot change the supplier.
            public bool SameSources(SurfaceVotes other){
                return (WithoutMesh<4)==(other.WithoutMesh<4)&&
                    (WithoutHollow<4)==(other.WithoutHollow<4)&&
                    (WithoutResident<4)==(other.WithoutResident<4);
            }
        }
        // Centre, then clockwise in retinal coordinates.
        static readonly int[] Cross={0,1,SpatialFrame.W,-1,-SpatialFrame.W};
        static readonly TimeSpan ConfirmTime=TimeSpan.FromMilliseconds(200);
        Point3D point,projectionOrigin;
        readonly Vector3D[] colours=new Vector3D[Cross.Length];
        Vector3D rightAtCapture,downAtCapture;
        bool tracking,external,established;
        byte sourceTag;
        DateTime requiredHollow;
        string sourceSession,coverSession,revealSession;
        string meshStream;
        DateTime newestMesh;
        double scale;
        DateTime receivedAt,frameAt,acquired,firstVisible,latestView,lastVisible,hiddenAt;
        DateTime lastRevealSample,confirmationAt,confirmationSample;
        View reveal;
        SurfaceVotes revealEvidence;
        double duration;
        readonly SupportPrediction[] predictions=new SupportPrediction[3];
        internal bool Recalling {get{return tracking&&established&&hiddenAt!=DateTime.MinValue;}}
        internal double? Expectation(ObjectContinuity memory){
            if(!Recalling||memory==null)return null;
            double elapsed=lastRevealSample==DateTime.MinValue?(frameAt-hiddenAt).TotalSeconds:duration;
            var forecast=predictions[ObjectContinuity.Interval(elapsed)-1];
            return forecast.Known?(double?)forecast.Value:null;
        }

        void Release(){
            tracking=established=false;sourceSession=coverSession=revealSession=null;
            requiredHollow=hiddenAt=lastRevealSample=confirmationAt=DateTime.MinValue;
            Array.Clear(colours,0,colours.Length);
        }
        static bool Support(byte tag){return tag==2||tag==9||tag==SpatialRetina.NestBough;}
        static bool CurrentMesh(SpatialFrame f){
            return f.HasMesh&&!string.IsNullOrEmpty(f.MeshSession)&&CareReading.Recent(f.At,f.MeshAt,3);
        }
        static Vector3D Colour(SpatialFrame f,int k){
            double open=1-f.Eyes.Closure;
            if(f.LidFractions!=null)
                return new Vector3D(f.SurfaceChannel(k,0,open),f.SurfaceChannel(k,1,open),f.SurfaceChannel(k,2,open))/255;
            int p=k*4;
            return new Vector3D(f.Bgr[p],f.Bgr[p+1],f.Bgr[p+2])/(255*open);
        }
        static double DepthError(EyePose eyes,double z){
            return Math.Max(2.5/eyes.PixelsPerUnit,1.5*z/SpatialRetina.Focal);
        }
        void Acquire(SpatialFrame f,bool mesh){
            var eyes=f.Eyes;
            int best=-1;double nearest=double.PositiveInfinity;
            // A three-pixel-wide bough can have just one valid centre across
            // its width. A strided scan loses it when the head moves a pixel.
            // Search outwards from fixation and prune by retinal distance.
            const int cx=SpatialFrame.W/2,cy=SpatialFrame.H/2;
            for(int row=0;row<cy-2;row++){
                double dy=row+.5;
                if(dy*dy>=nearest)break;
                for(int half=0;half<2;half++){
                    int y=half==0?cy-1-row:cy+row;
                    int mid=y*SpatialFrame.W+cx;
                    for(int column=0;column<cx-2;column++){
                        double dx=column+.5,score=dx*dx+dy*dy;
                        if(score>=nearest)break;
                        int left=mid-1-column,right=mid+column;
                        if(ValidCentre(f,left,mesh))best=left;
                        else if(ValidCentre(f,right,mesh))best=right;
                        else continue;
                        nearest=score;break;
                    }
                }
            }
            if(best<0)return;
            double u=(best%SpatialFrame.W+.5-SpatialFrame.W*.5)/SpatialRetina.Focal;
            double v=(SpatialFrame.H*.5-best/SpatialFrame.W-.5)/SpatialRetina.Focal;
            point=eyes.Origin+f.Distance[best]*(eyes.Forward+eyes.Right*u+eyes.Up*v);
            // A colour average across a grain boundary can disagree with
            // every sample in the very frame that established the landmark.
            for(int n=0;n<Cross.Length;n++)colours[n]=Colour(f,best+Cross[n]);
            rightAtCapture=eyes.Right;downAtCapture=-eyes.Up;
            tracking=true;sourceTag=f.Source[best];external=sourceTag==9;
            requiredHollow=sourceTag==SpatialRetina.NestBough?f.HollowRevision:DateTime.MinValue;
            sourceSession=external?f.MeshSession:null;
            acquired=latestView=external?f.MeshAt:f.At;firstVisible=lastVisible=f.At;
            scale=eyes.PixelsPerUnit;projectionOrigin=eyes.ToDesktop(new Point3D());
        }
        internal static bool ValidCentre(SpatialFrame f,int k,bool mesh){
            byte tag=f.Source[k];
            if(!Support(tag)||tag==9&&!mesh||tag==SpatialRetina.NestBough&&f.HollowRevision==DateTime.MinValue)return false;
            double z=f.Distance[k];
            if(!(z>0)||!SensoryTrace.Finite(z))return false;
            double tolerance=DepthError(f.Eyes,z);
            foreach(int offset in Cross){
                double d=f.Distance[k+offset];
                if(f.Source[k+offset]!=tag||!(d>0)||!(Math.Abs(d-z)<=tolerance))return false;
            }
            return true;
        }
        int QuarterTurns(EyePose eyes){
            // Choose the closest alignment of the two retinal crosses by
            // eye pose alone. Never rotate to maximise the colour match.
            double straight=Vector3D.DotProduct(rightAtCapture,eyes.Right)-Vector3D.DotProduct(downAtCapture,eyes.Up);
            double turned=Vector3D.DotProduct(downAtCapture,eyes.Right)+Vector3D.DotProduct(rightAtCapture,eyes.Up);
            if(Math.Abs(turned)>Math.Abs(straight))return turned>0?1:3;
            return straight>=0?0:2;
        }
        const double ColourTolerance=.20;
        bool FamiliarColour(Vector3D sample){
            foreach(var prior in colours)if((sample-prior).Length<ColourTolerance)return true;
            return false;
        }
        View Compare(SpatialFrame f,bool mesh,bool delayed,out SurfaceVotes evidence,bool occlusionOnly=false){
            evidence=new SurfaceVotes();
            var eyes=f.Eyes;var d=point-eyes.Origin;
            double z=Vector3D.DotProduct(d,eyes.Forward);
            if(z<=.03)return View.Outside;
            double u=SpatialFrame.W*.5+Vector3D.DotProduct(d,eyes.Right)*SpatialRetina.Focal/z;
            double v=SpatialFrame.H*.5-Vector3D.DotProduct(d,eyes.Up)*SpatialRetina.Focal/z;
            if(u<1||v<1||u>=SpatialFrame.W-1||v>=SpatialFrame.H-1)return View.Outside;
            int k=(int)v*SpatialFrame.W+(int)u;
            var near=new SurfaceVotes();var same=new SurfaceVotes();var changed=new SurfaceVotes();
            double tolerance=DepthError(eyes,z);
            bool skipped=false;
            int turn=QuarterTurns(eyes);
            for(int n=0;n<Cross.Length;n++){
                int i=k+Cross[n];double measured=f.Distance[i];byte tag=f.Source[i];
                bool local=tag<8||tag>13;
                if(!local&&delayed){skipped=true;continue;}
                if(!(measured>0)||!SensoryTrace.Finite(measured)||tag==7||tag==14)continue;
                bool nest=SpatialRetina.SurfaceGroup(tag)==15;
                if(!local&&!mesh||nest&&f.HollowRevision==DateTime.MinValue)continue;
                if(measured<z-tolerance)near.Add(local,nest);
                else if(occlusionOnly)continue;
                else if(Math.Abs(measured-z)<=tolerance&&Support(tag)&&(hiddenAt!=DateTime.MinValue||tag==sourceTag)){
                    var sample=Colour(f,i);
                    int slot=n==0?0:1+(n-1+turn)%4;
                    if((sample-colours[slot]).Length<ColourTolerance)same.Add(local,nest);
                    // A familiar shade in a different slot can result from
                    // resampling the edge. It cannot confirm either outcome.
                    else if(!FamiliarColour(sample))changed.Add(local,nest);
                }
                else changed.Add(local,nest);
            }
            if(near.Total>=3){
                if(near.WithoutMesh<3)coverSession=f.MeshSession;
                if(near.WithoutHollow<3)requiredHollow=f.HollowRevision;
                return View.Hidden;
            }
            evidence=same.Total>=4?same:changed;
            if(evidence.Total<4)return skipped?View.Delayed:View.Unmeasured;
            if(evidence.WithoutHollow<4)requiredHollow=f.HollowRevision;
            return same.Total>=4?View.Agrees:View.Changed;
        }
        internal void Observe(SpatialFrame f,ObjectContinuity memory){
            if(f==null){Release();receivedAt=frameAt=newestMesh=DateTime.MinValue;meshStream=null;return;}
            if(f.At<=receivedAt)return;
            receivedAt=f.At;
            if(!CareReading.Recent(f.At,frameAt,1.5))Release();
            bool mesh=CurrentMesh(f);
            bool delayed=f.HasMesh&&meshStream!=null&&meshStream==f.MeshSession&&
                f.MeshAt!=DateTime.MinValue&&f.MeshAt<newestMesh;
            if(mesh&&!delayed){meshStream=f.MeshSession;newestMesh=f.MeshAt;}
            if(!(f.Eyes.PixelsPerUnit>0)){Release();return;}
            if(tracking&&(!CareReading.Recent(f.At,lastVisible,8)||Math.Abs(f.Eyes.PixelsPerUnit-scale)>.01||
                (f.Eyes.ToDesktop(new Point3D())-projectionOrigin).Length>1.5))Release();
            // SpatialRetina stops before projecting either shared surface
            // behind shut eyelids. Check their continuity on reopening.
            bool skippedScene=f.Eyes.Closure>=.97&&!f.HasMesh&&f.HollowRevision==DateTime.MinValue;
            if(tracking&&!skippedScene&&requiredHollow!=DateTime.MinValue&&requiredHollow!=f.HollowRevision)Release();
            // The local background cannot settle a question about a missing
            // shared branch or cover. Do not refresh the measured clock.
            if(tracking&&!f.HasMesh&&f.PendingMeshSession!=null&&(external||coverSession!=null)&&
                (!external||sourceSession==f.PendingMeshSession)&&
                (coverSession==null||coverSession==f.PendingMeshSession)){
                if(f.Eyes.Closure>.55)InterruptView();
                else if(!established||lastRevealSample!=DateTime.MinValue){
                    // A nearer local obstacle or a turn away still
                    // separates two looks, even without the shared file.
                    SurfaceVotes ignored;
                    var local=Compare(f,false,false,out ignored,true);
                    if(local==View.Hidden||local==View.Outside)Release();
                }
                return;
            }
            if(tracking&&!skippedScene&&(external&&(!f.HasMesh||f.MeshSession!=sourceSession)||
                coverSession!=null&&(!f.HasMesh||f.MeshSession!=coverSession)))Release();
            frameAt=f.At;
            if(f.Eyes.Closure>.55){InterruptView();return;}
            if(!tracking){Acquire(f,mesh&&!delayed);return;}
            var sample=external?f.MeshAt:f.At;
            if(sample<latestView&&!delayed){Release();return;}
            SurfaceVotes evidence;
            var observed=Compare(f,mesh,delayed,out evidence);
            // An older publication is not another look at this surface. A
            // current local patch in the same frame can still disprove it.
            if(observed==View.Delayed)return;
            if(observed==View.Hidden||observed==View.Outside){
                // A second cover before confirmation leaves two ambiguous
                // episodes. Do not join their durations into a long absence.
                if(!established||lastRevealSample!=DateTime.MinValue){Release();return;}
                if(hiddenAt==DateTime.MinValue){
                    hiddenAt=f.At;
                    // Freeze all durations now. A later turn while a surface
                    // remains hidden cannot relabel the first loss of sight.
                    bool outside=observed==View.Outside;
                    predictions[0]=memory.PredictSupport(0,outside);
                    predictions[1]=memory.PredictSupport(1,outside);
                    predictions[2]=memory.PredictSupport(3,outside);
                }
                return;
            }
            if(observed==View.Unmeasured){InterruptView();return;}
            bool needsMesh=evidence.WithoutMesh<4;
            if(hiddenAt==DateTime.MinValue){
                if(observed!=View.Agrees){Release();return;}
                if(needsMesh!=external){Release();Acquire(f,mesh&&!delayed);return;}
                latestView=sample;lastVisible=f.At;
                // Scene updates can arrive in a burst while the eye has
                // only just turned to a support. Require time on both clocks.
                if(sample-acquired>=ConfirmTime&&f.At-firstVisible>=ConfirmTime)established=true;
                return;
            }
            // Select the forecast made at disappearance for this duration.
            // Two independent views must agree, irrespective of display rate.
            if((needsMesh||coverSession!=null)&&f.MeshAt<sample)sample=f.MeshAt;
            if(sample<=latestView||sample<hiddenAt)return;
            // A change of supplier restarts verification only. The first
            // measured return already ended the time out of sight.
            bool first=lastRevealSample==DateTime.MinValue;
            if(first){
                reveal=observed;
                duration=(f.At-hiddenAt).TotalSeconds;
            }
            else if(observed!=reveal){Release();return;}
            string source=needsMesh?f.MeshSession:null;
            if(first||source!=revealSession||!evidence.SameSources(revealEvidence)){
                revealSession=source;revealEvidence=evidence;confirmationAt=DateTime.MinValue;
            }
            else if(sample<=lastRevealSample)return;
            lastRevealSample=sample;
            if(confirmationAt==DateTime.MinValue){
                confirmationAt=f.At;confirmationSample=sample;return;
            }
            if(sample-confirmationSample<ConfirmTime||f.At-confirmationAt<ConfirmTime)return;
            if(duration>=.35)memory.ScoreSupport(predictions[ObjectContinuity.Interval(duration)-1],observed==View.Agrees);
            Release();
        }
        void InterruptView(){
            if(!established)Release();
            // A blink or missing depth interrupts verification, not the
            // measured duration. Require two fresh samples on return.
            else confirmationAt=DateTime.MinValue;
        }
    }
}
