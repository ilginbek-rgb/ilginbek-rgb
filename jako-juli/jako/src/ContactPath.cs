using System;

namespace Tunek
{
    // Chord length relative to distance travelled. No desktop coordinates
    // or sequence of points survive the encounter.
    internal struct StrokeShape
    {
        internal readonly double Directness,Quality;
        internal StrokeShape(double chord,double length,double uncertainty){
            Directness=Quality=0;
            if(!(length>uncertainty&&uncertainty>=0&&chord>=0&&chord<=length+1e-8)||
                !SensoryTrace.Finite(length))return;
            Directness=Life.Unit(chord/length);
            Quality=1-uncertainty/length;
        }
    }

    // Compare paths at similar speeds. Partial out the part of both path
    // shape and outcome that can already be predicted from speed alone.
    public sealed class PathField
    {
        public double Mass,Speed,Shape,Value,LastShape,Minimum,Maximum;
        public double SpeedVar,ShapeVar,ValueVar,SpeedShape,SpeedValue,ShapeValue;
        public ContactConfidence Lower,Upper;
        public ContactCalibration Scale;

        static double Bound(double value){return Math.Max(-1,Math.Min(1,value));}
        bool Forecast(double speed,double shape,out double reference,out double estimate){
            reference=estimate=0;
            if(!(ShapeVar>0))return false;
            double inverse=SpeedVar>1e-12?1/SpeedVar:0;
            double spread=ShapeVar-SpeedShape*SpeedShape*inverse;
            if(spread<=1e-10)return false;
            double limit=2*Math.Sqrt(SpeedVar);
            double offset=Math.Max(-limit,Math.Min(limit,speed-Speed))*inverse;
            // A rare return may still be familiar. Bound the estimate by
            // actual experience, not by how often each path occurred.
            double measured=Math.Max(Minimum,Math.Min(Maximum,shape));
            double unexplained=measured-Shape-SpeedShape*offset;
            double joint=ShapeValue-SpeedShape*SpeedValue*inverse;
            double baseline=Value+SpeedValue*offset;
            reference=Bound(baseline);
            // Shrink a contrast that is small compared with the range of
            // possible shapes. A vanishing spread must not imply a steep fit.
            estimate=Bound(baseline+unexplained*joint/(spread+.01));
            return true;
        }
        internal double Adjust(double speed,double shape,double broad){
            if(Lower==null||Upper==null)return broad;
            double confidence=Math.Min(Lower.Influence,Upper.Influence);
            if(confidence<=0)return broad;
            double reference,estimate;
            if(!Forecast(speed,shape,out reference,out estimate))return broad;
            double support=Life.Unit(4*Math.Min(Lower.Evidence,Upper.Evidence));
            double discount=Scale==null?0:Scale.Discount;
            return broad+support*confidence*(1-discount)*(estimate-broad);
        }
        internal void Observe(double speed,double shape,double value,double broad,double rate){
            double reference,estimate;
            if(Forecast(speed,shape,out reference,out estimate)){
                double old=broad-value,control=reference-value,error=estimate-value;
                double loss=Math.Min(old*old,control*control);
                // Check the increment over the old forecast on every new
                // outcome. This faster trace leaves its largest miss out.
                if(Scale==null)Scale=new ContactCalibration();
                Scale.Observe(2*rate,.5*(estimate-broad),.5*(value-broad));
                // A long run followed by one change cannot validate both
                // directions. One very large miss cannot dominate all the
                // smaller contrasts. Weight is independent of this outcome.
                double change=Math.Abs(shape-LastShape);
                double weight=rate/8*change;
                if(weight>1e-12){
                    var comparison=shape<Shape?(Lower??(Lower=new ContactConfidence())):
                        (Upper??(Upper=new ContactConfidence()));
                    double scale=loss+error*error+.01;
                    comparison.Score(weight,loss/scale,error*error/scale);
                }
            }
            double step=rate*.5;
            Minimum=Mass==0?shape:Math.Min(Minimum,shape);
            Maximum=Mass==0?shape:Math.Max(Maximum,shape);
            Mass+=step*(1-Mass);
            double gain=step/Mass,keep=1-gain;
            double x=speed-Speed,y=shape-Shape,z=value-Value;
            SpeedVar=keep*(SpeedVar+gain*x*x);
            ShapeVar=keep*(ShapeVar+gain*y*y);
            ValueVar=keep*(ValueVar+gain*z*z);
            SpeedShape=keep*(SpeedShape+gain*x*y);
            SpeedValue=keep*(SpeedValue+gain*x*z);
            ShapeValue=keep*(ShapeValue+gain*y*z);
            Speed+=gain*x;Shape+=gain*y;Value+=gain*z;LastShape=shape;
        }
        static bool ValidScore(ContactConfidence score,int episodes,double mass){
            return score==null||episodes>=3&&score.Evidence>0&&score.Evidence<=mass+1e-10&&
                score.Squares>0&&score.Positive==null&&score.Negative==null&&score.Valid(episodes-1);
        }
        internal bool Valid(int episodes){
            // A joint covariance matrix must be positive semidefinite.
            double determinant=SpeedVar*ShapeVar*ValueVar+2*SpeedShape*SpeedValue*ShapeValue-
                SpeedVar*ShapeValue*ShapeValue-ShapeVar*SpeedValue*SpeedValue-ValueVar*SpeedShape*SpeedShape;
            return episodes>0&&Mass>0&&Mass<=1&&Mass<=.16*episodes+1e-10&&
                Speed>=0&&Speed<=1&&Shape>=0&&Shape<=1&&Math.Abs(Value)<=1&&
                Minimum>=0&&Maximum<=1&&Minimum<=LastShape&&LastShape<=Maximum&&
                Shape>=Minimum-1e-10&&Shape<=Maximum+1e-10&&
                SpeedVar>=0&&SpeedVar<=Speed*(1-Speed)+1e-10&&
                ShapeVar>=0&&ShapeVar<=(Shape-Minimum)*(Maximum-Shape)+1e-10&&
                ValueVar>=0&&ValueVar<=1-Value*Value+1e-10&&
                SpeedShape*SpeedShape<=SpeedVar*ShapeVar+1e-10&&SpeedValue*SpeedValue<=SpeedVar*ValueVar+1e-10&&
                ShapeValue*ShapeValue<=ShapeVar*ValueVar+1e-10&&determinant>=-1e-10&&
                (episodes>1||SpeedVar==0&&ShapeVar==0&&ValueVar==0&&LastShape==Shape&&Minimum==Maximum)&&
                (Scale==null?Lower==null&&Upper==null:Scale.Valid(episodes-1,2*Mass))&&
                ValidScore(Lower,episodes,Mass)&&ValidScore(Upper,episodes,Mass);
        }
    }

    public sealed class ContactPath
    {
        const int Spans=4;
        public PathField[] Fields=new PathField[Spans+1];

        internal double Adjust(double speed,StrokeShape path,double broad){
            double position=speed*Spans;
            int i=Math.Min(Spans-1,(int)position);
            double right=position-i;
            double a=Fields[i]==null?broad:Fields[i].Adjust(speed,path.Directness,broad);
            double b=Fields[i+1]==null?broad:Fields[i+1].Adjust(speed,path.Directness,broad);
            return broad+path.Quality*((1-right)*(a-broad)+right*(b-broad));
        }
        internal void Observe(double speed,StrokeShape path,double value,double broad,double step){
            double position=speed*Spans;
            int i=Math.Min(Spans-1,(int)position);
            for(int k=i;k<=i+1;k++){
                double rate=step*path.Quality*(1-Math.Abs(position-k));
                if(rate<=1e-12)continue;
                if(Fields[k]==null)Fields[k]=new PathField();
                Fields[k].Observe(speed,path.Directness,value,broad,rate);
            }
        }
        internal bool Valid(int episodes){
            if(Fields==null||Fields.Length!=Spans+1)return false;
            double total=0;
            for(int k=0;k<Fields.Length;k++){
                var f=Fields[k];
                if(f==null)continue;
                if(!f.Valid(episodes)||Math.Abs(f.Speed*Spans-k)>1+1e-10)return false;
                total+=f.Mass;
            }
            return total>0&&total<=.16*episodes+1e-10;
        }
    }
}
