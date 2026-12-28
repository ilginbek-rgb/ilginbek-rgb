using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    // Does the length of a witnessed cover predict the change in apparent
    // area, even when the object had the same initial width and height?
    // Camera calibration is local to this series. No image or position is kept.
    internal sealed class AreaTiming
    {
        internal struct Comparison
        {
            internal double Clock,Gain;
            internal int Sign;
        }
        internal struct Forecast
        {
            internal double Mass,Min,Max,Time,TimeVariance,Mean,Variance,Covariance;
            internal bool Earlier,Later;
            internal bool Supported {get{return Earlier||Later;}}
            internal double? Candidate(double x){
                if(Mass<5||TimeVariance<=.0004||x<Min||x>Max)return null;
                double dx=x-Time;
                if(dx*dx>6.25*TimeVariance||Math.Abs(Covariance)<1e-10)return null;
                double slope=Covariance/(TimeVariance+.0004);
                return Math.Max(-1,Math.Min(1,Mean+slope*dx));
            }
            internal void Add(double x,double y){
                Min=Mass==0?x:Math.Min(x,Min);
                Max=Mass==0?x:Math.Max(x,Max);
                double dx=x-Time,dy=y-Mean;
                Mass=.95*Mass+1;
                double rate=1/Mass,keep=1-rate;
                TimeVariance=keep*(TimeVariance+rate*dx*dx);
                Variance=keep*(Variance+rate*dy*dy);
                Covariance=keep*(Covariance+rate*dx*dy);
                Time+=rate*dx;Mean+=rate*dy;
            }
        }

        sealed class Curve
        {
            internal Forecast Data;
            internal DateTime At;
            internal readonly Queue<Comparison> Recent=new Queue<Comparison>();
            PairedForecastScore early=new PairedForecastScore(),late=new PairedForecastScore(),overall=new PairedForecastScore();
            double surprise;
            static double Error(double value,double prediction){
                double d=value-prediction;
                return d*d;
            }
            internal void Add(Trial trial,double x,double change,double? general,double? scale){
                var prior=trial.Prior;
                double? p=prior.Candidate(x),gain=null;
                int sign=Math.Sign(Data.Covariance);
                surprise*=.85;
                if(p.HasValue&&sign==Math.Sign(prior.Covariance)){
                    double error=Error(change,p.Value),flat=Error(change,prior.Mean);
                    // A more accurate intercept, or the previously known
                    // effect of size alone, cannot earn credit for duration.
                    double reference=Math.Min(flat,change*change);
                    if(general.HasValue)reference=Math.Min(reference,Error(change,general.Value));
                    if(scale.HasValue)reference=Math.Min(reference,Error(change,scale.Value));
                    gain=(reference-error)/4;
                    double noise=Math.Max(0,prior.Variance-prior.Covariance*prior.Covariance/prior.TimeVariance);
                    double budget=trial.Resolution*trial.Resolution+noise;
                    // Accumulate contradictory returns only when the time
                    // relationship itself is worse than the untimed mean.
                    surprise=Math.Max(0,surprise+Math.Max(-1,Math.Min(1,(error-flat-budget)/budget)));
                    if(surprise>2){
                        Data=new Forecast();
                        surprise=0;
                        gain=null;
                    }
                }
                early.Record(x<prior.Time?gain:null);
                late.Record(x>prior.Time?gain:null);
                overall.Record(gain);
                Data.Add(x,change);
                if(sign!=Math.Sign(Data.Covariance)){
                    early=new PairedForecastScore();late=new PairedForecastScore();overall=new PairedForecastScore();
                    Recent.Clear();
                }else{
                    if(Recent.Count>=48)Recent.Dequeue();
                    Recent.Enqueue(new Comparison{Clock=x,Gain=gain.GetValueOrDefault(),
                        Sign=p.HasValue&&Math.Sign(p.Value)==Math.Sign(change)?Math.Sign(change):0});
                }
                // Both sides must earn trust first. A local exception may
                // suspend one side without discarding the other, provided
                // both still show a gain and the overall gain is reliable.
                bool retain=prior.Supported&&overall.Useful&&early.Checks>2&&late.Checks>2&&
                    early.Advantage>0&&late.Advantage>0;
                Data.Earlier=early.Useful&&(late.Useful||retain);
                Data.Later=late.Useful&&(early.Useful||retain);
                At=trial.At;
            }
        }

        internal sealed class Trial
        {
            internal AreaTiming Bank;
            internal Tuple<int,int,int> Key;
            internal DateTime At;
            internal Forecast Prior;
            internal Comparison[] Recent;
            internal double Resolution;
            internal double? Estimate(double seconds){
                if(!Prior.Supported||!(seconds>0&&seconds<=12))return null;
                double x=RevealPrediction.Clock(seconds);
                if(x<=Prior.Time&&!Prior.Earlier||x>=Prior.Time&&!Prior.Later)return null;
                var p=Prior.Candidate(x);
                if(Math.Abs(p.GetValueOrDefault())<=2*Resolution)return null;
                // Two clusters of short and long covers do not establish
                // what happens between them. Require prior successful
                // predictions bracketing this duration in its vicinity.
                double gain=0;
                int wins=0;
                bool below=false,above=false;
                foreach(var test in Recent){
                    if(Math.Abs(test.Clock-x)>.075)continue;
                    gain+=test.Gain;
                    if(test.Gain<=0||test.Sign!=Math.Sign(p.Value))continue;
                    wins++;
                    below|=test.Clock<=x;
                    above|=test.Clock>=x;
                }
                return gain>0&&wins>=3&&below&&above?p:null;
            }
            internal void Finish(double seconds,double change,double? general,double? scale){
                if(!(seconds>0&&seconds<=12))return;
                Curve curve;
                if(!Bank.curves.TryGetValue(Key,out curve)){
                    if(Bank.curves.Count>=128)
                        Bank.curves.Remove(Bank.curves.OrderBy(p=>p.Value.At).First().Key);
                    Bank.curves[Key]=curve=new Curve();
                }
                if(curve.At>=At)return;
                curve.Add(this,RevealPrediction.Clock(seconds),change,general,scale);
            }
        }
        readonly Dictionary<Tuple<int,int,int>,Curve> curves=new Dictionary<Tuple<int,int,int>,Curve>();
        int width,height;
        DateTime swept;
        internal void Clear(){curves.Clear();swept=DateTime.MinValue;}
        internal void Grid(int w,int h,DateTime at){
            if(w!=width||h!=height)Clear();
            width=w;height=h;
            if(CareReading.Recent(at,swept,60))return;
            swept=at;
            foreach(var key in curves.Where(k=>!CareReading.Recent(at,k.Value.At,1800)).Select(k=>k.Key).ToArray())
                curves.Remove(key);
        }
        internal Trial Start(int kind,System.Windows.Rect prior,DateTime at){
            if(prior.IsEmpty)return null;
            // The intersection of two pixel intervals may be centred at
            // a half pixel. Never substitute the dimensions seen on return.
            int w=(int)Math.Round((prior.Left+prior.Right)*width);
            int h=(int)Math.Round((prior.Top+prior.Bottom)*height);
            if(w<=0||h<=0)return null;
            var key=Tuple.Create(kind,w,h);
            var trial=new Trial{Bank=this,Key=key,At=at,Resolution=1.0/w+1.0/h};
            Curve curve;
            if(curves.TryGetValue(key,out curve)){
                if(CareReading.Recent(at,curve.At,1800)){
                    trial.Prior=curve.Data;
                    if(curve.Data.Supported)trial.Recent=curve.Recent.ToArray();
                }
                else curves.Remove(key);
            }
            return trial;
        }
    }
}
