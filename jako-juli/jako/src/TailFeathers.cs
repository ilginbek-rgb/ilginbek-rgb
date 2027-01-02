using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed class TailFeathers:AviaryGeometry
    {
        const int Count=12,Rows=12,Cols=4;
        readonly MeshGeometry3D mesh=new MeshGeometry3D();
        readonly MatrixTransform3D lift=new MatrixTransform3D();
        public readonly GeometryModel3D Model;
        double previous=-1;
        const int RootRow=4,Feather=(Rows+1)*Stride;
        internal const int Stride=Cols+1,VertexCount=Count*Feather;
        internal static int PanelStart(int index){return index/Rows*Feather+index%Rows*Stride;}
        internal const int PanelCount=Count*Rows;
        // One projection shared with the solver. Overlap is only a way to
        // rank blocked trials. A finite value never grants clearance.
        internal sealed class Trial {
            internal readonly Rect[] Panels=new Rect[PanelCount];
            internal readonly Point[] Vertices=new Point[VertexCount];
            internal double Overlap=double.NaN;
        }
        internal readonly Trial Load=new Trial();
        internal Rect[] Panels{get{return Load.Panels;}}
        internal bool Projected {get;private set;}
        const double Limit=12,DegreesPerSecond=180,Relaxation=.07;
        readonly Point3D[] free=new Point3D[Count*Feather],bent=new Point3D[Count*Feather];
        Point3DCollection rest;
        double bend,pivot,lastAt=double.NegativeInfinity;
        internal bool Flexed {get{return bend!=0||pivot!=0;}}
        public TailFeathers(){
            var material=Texture("Rectrix",.035,38);
            Model=new GeometryModel3D(mesh,material){BackMaterial=material,Transform=lift};
            for(int i=0;i<Count;i++){
                int start=i*(Rows+1)*(Cols+1);
                for(int r=0;r<=Rows;r++)for(int c=0;c<=Cols;c++)mesh.TextureCoordinates.Add(new Point(.008+.984*c/Cols,.01+.98*r/Rows));
                for(int r=0;r<Rows;r++)for(int c=0;c<Cols;c++){
                    int a=start+r*(Cols+1)+c,b=a+1,j=a+Cols+1,k=j+1;
                    foreach(int h in new[]{a,b,j,b,k,j})mesh.TriangleIndices.Add(h);
                }
            }
            mesh.TextureCoordinates.Freeze();mesh.TriangleIndices.Freeze();
        }
        public void Pose(BirdMotion motion,Matrix3D rotation,bool supported=false){
            Projected=false;
            lift.Matrix=rotation;double fan=motion.Spread*(.21+.79*motion.Brake);
            if(!supported&&!motion.Crossing&&!Flexed)lastAt=double.NegativeInfinity;
            if(Math.Abs(previous-fan)<.00015){
                if(mesh.Positions!=rest)mesh.Positions=rest;
                return;
            }
            previous=fan;int index=0;
            for(int i=0;i<Count;i++){
                double side=2.0*i/(Count-1)-1,a=Math.Abs(side);
                for(int j=0;j<=Rows;j++){
                    double t=j/(double)Rows;
                    double z=-.31-(.63-.053*a*a)*t;
                    double y=.090-(.564-.031*a)*t+.035*Math.Sin(Math.PI*t)+.014*(1-a);
                    double shaft=side*(.073+.057*t+.255*fan*t);
                    double shape=Math.Max(.006,Math.Pow(Math.Sin(Math.PI*t),.30))+.17*(1-t)*(1-t);
                    for(int k=0;k<=Cols;k++){
                        double cross=2.0*k/Cols-1;
                        double x=shaft+.055*shape*cross;
                        free[index++]=P(x,y-.009*shape*cross*cross+.007*side*cross+.024*fan*a*t*t,z+.027*fan*a*a*t);
                    }
                }
            }
            mesh.Positions=rest=new Point3DCollection(free);
        }

        // A small tip load bends only the exposed length. Turning each
        // successive link preserves shaft length and the attachment to the
        // rump. Always integrate from the current unloaded fan.
        Point3D[] Shape(double degrees,double baseAngle){
            if(degrees==0&&baseAngle==0)return free;
            // The fan can yield at its base if bending the exposed shafts
            // leaves a collision. Every root vertex remains attached.
            int fixedRows=baseAngle==0?RootRow+1:1;
            for(int i=0;i<Count;i++)Array.Copy(free,i*Feather,bent,i*Feather,fixedRows*Stride);
            for(int row=fixedRows;row<=Rows;row++){
                double u=Math.Max(0,(row-RootRow-.5)/(Rows-RootRow));
                double angle=(Math.PI/180)*(baseAngle+degrees*u*(2-u));
                double c=Math.Cos(angle),s=Math.Sin(angle);
                for(int start=row*Stride;start<free.Length;start+=Feather)
                    for(int j=start;j<start+Stride;j++){
                        var d=free[j]-free[j-Stride];var p=bent[j-Stride];
                        bent[j]=P(free[j].X,p.Y+c*d.Y-s*d.Z,p.Z+s*d.Y+c*d.Z);
                    }
            }
            return bent;
        }
        // Keep the identity of each strip along each shaft across poses.
        // Two successive rows enclose both triangles of every cell between
        // them. Empty corners of the fan do not transmit a contact force.
        Rect Project(BodyProjection.Plane plane,Point3D[] shape){
            var box=Rect.Empty;
            int vertex=0,part=0;
            for(int i=0;i<Count;i++){
                var previousRow=Rect.Empty;
                for(int r=0;r<=Rows;r++){
                    var row=Rect.Empty;
                    for(int j=0;j<Stride;j++,vertex++){
                        var p=plane.Project(shape[vertex]);
                        Load.Vertices[vertex]=p;row.Union(p);
                    }
                    if(r>0)Panels[part++]=Rect.Union(previousRow,row);
                    previousRow=row;box.Union(row);
                }
            }
            return box;
        }
        static bool FindClearAngle(double prior,double rest,double step,double limit,Func<double,bool> clear,out double choice){
            choice=rest;
            double low=Math.Max(-limit,prior-step),high=Math.Min(limit,prior+step);
            for(int i=1;i<=4;i++){
                double up=rest+(high-rest)*i/4,down=rest+(low-rest)*i/4;
                if(clear(up))choice=up;
                else if(clear(down))choice=down;
                else continue;
                double blocked=rest;
                for(int k=0;k<8;k++){
                    double mid=.5*(blocked+choice);
                    if(clear(mid))choice=mid;else blocked=mid;
                }
                return true;
            }
            return false;
        }
        // Relaxing one joint while loading the other can strand a bent
        // shaft at its limit. In sum/difference coordinates the shared
        // angle and speed bounds are two boxes. Their intersection also
        // admits transfer between the two joints within this one step.
        bool FindSharedAngle(double neutral,double baseRest,double step,Func<double,double,bool> clear,
                             out double choice,out double root){
            choice=neutral;root=baseRest;
            if(bend==0&&pivot==0)return false; // The two axes already covered all four corners.
            double sum=bend+pivot,diff=bend-pivot;
            for(int i=0;i<=4;i++){
                double a=bend,b=pivot; // Retest the held load against the current surfaces first.
                if(i!=0){
                    double s=i<=2?Math.Min(Limit,sum+step):Math.Max(-Limit,sum-step);
                    double d=i%2==1?Math.Min(Limit,diff+step):Math.Max(-Limit,diff-step);
                    a=(s+d)*.5;b=(s-d)*.5;
                }
                if(!clear(a,b))continue;
                // The angular segment is feasible. A collision-free point
                // still needs its own projection and swept contact test.
                choice=a;root=b;
                double blocked=0,open=1;
                for(int k=0;k<8;k++){
                    double t=.5*(blocked+open);
                    double x=neutral+t*(a-neutral),y=baseRest+t*(b-baseRest);
                    if(clear(x,y)){open=t;choice=x;root=y;}
                    else blocked=t;
                }
                return true;
            }
            return false;
        }
        internal void Fit(double now,GeneralTransform3DTo2D camera,Matrix3D matrix,Func<Rect[],int,bool> fits){
            double dt=0;
            if(SensoryTrace.Finite(now)&&now>lastAt){
                if(SensoryTrace.Finite(lastAt))dt=Math.Min(.05,now-lastAt);
                lastAt=now;
            }
            // A repeated render cannot add flexion or release time.
            double step=DegreesPerSecond*dt,decay=Math.Exp(-dt/Relaxation);
            double total=Math.Abs(bend)+Math.Abs(pivot);
            if(total*decay<.001&&total<=step)decay=0;
            double neutral=bend*decay,baseRest=pivot*decay;
            double choice=neutral,root=baseRest,residual=double.NaN;
            double projectedAngle=double.NaN,projectedRoot=double.NaN;
            Projected=camera!=null;
            var plane=Projected?new BodyProjection.Plane(camera,matrix):default(BodyProjection.Plane);
            if(dt>0&&fits!=null&&Projected){
                var bands=new BodyProjection(camera).Parts;
                double best=double.NaN,flex=neutral,joint=baseRest;
                Func<double,double,bool> clear=(angle,tilt)=>{
                    bands[BodyProjection.Tail]=Project(plane,Shape(angle,tilt));
                    projectedAngle=angle;projectedRoot=tilt;
                    Load.Overlap=double.NaN;
                    if(fits(bands,BodyProjection.Tail))return true;
                    if(Load.Overlap<best){
                        best=Load.Overlap;flex=angle;joint=tilt;
                    }
                    return false;
                };
                if(!clear(neutral,baseRest)){
                    best=Load.Overlap;
                    // Both components share one angular and rate limit.
                    // Spend only the range left by the other's relaxation.
                    if(!FindClearAngle(bend,neutral,step-Math.Abs(pivot-baseRest),Limit-Math.Abs(baseRest),
                        a=>clear(a,baseRest),out choice)&&
                        !FindClearAngle(pivot,baseRest,step-Math.Abs(bend-neutral),Limit-Math.Abs(neutral),
                            a=>clear(neutral,a),out root)&&
                        !FindSharedAngle(neutral,baseRest,step,clear,out choice,out root)){
                        // Leave any residual pressure to the swept body solver.
                        choice=flex;root=joint;residual=best;
                    }
                }
            }
            // A rejected sample may have been projected last.
            Load.Overlap=residual;
            bend=choice;pivot=root;
            var final=Shape(bend,pivot);
            if(Projected&&(projectedAngle!=bend||projectedRoot!=pivot))Project(plane,final);
            if(Flexed)mesh.Positions=new Point3DCollection(final);
            else if(mesh.Positions!=rest)mesh.Positions=rest;
        }
    }
}
