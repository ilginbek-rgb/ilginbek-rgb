using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace Tunek
{
    // One immutable published snapshot. Autosave can read it during an update.
    public sealed class NeuralCue
    {
        public int Class;
        volatile byte[] weights;
        public byte[] V1 {get{return weights;} set{weights=value;}}
        internal int Trials {get{var w=weights;return w==null?0:BitConverter.ToInt32(w,0);}}
        internal static bool Valid(byte[] w){
            if(w==null)return true;
            if(w.Length!=236||BitConverter.ToInt32(w,0)<1||BitConverter.ToInt32(w,0)>1000000000)return false;
            for(int i=4;i<w.Length;i+=4)if(!(Math.Abs(BitConverter.ToSingle(w,i))<=6))return false;
            return true;
        }
    }

    // Only the active track holds its pre-outcome estimate. Nothing from a
    // previous track, session, or bird can be mistaken for a fresh observation.
    internal sealed class CueTrial
    {
        readonly LocalLearning owner;
        readonly NeuralCue cue;
        readonly float[] context;
        volatile float[] prediction;
        bool finished;
        internal CueTrial(LocalLearning worker,NeuralCue memory,Bird b){
            owner=worker;cue=memory;
            context=new[]{(float)b.Hunger,(float)b.Thirst,(float)Life.Unit(b.ExploreNeed),(float)Life.Unit(b.Stress)};
            if(cue.Trials>=3)owner.Post(()=>Exchange(-2,0));
        }
        internal double Estimate(int k){
            var p=prediction;
            return finished||p==null||!owner.Ready?0:Life.Unit((p[k]-.45)/.55);
        }
        internal void Complete(int outcome,double credit){
            if(finished)return;
            finished=true;
            owner.Post(()=>Exchange(outcome,(float)credit));
        }
        void Exchange(int label,float credit){
            var previous=cue.V1;
            var data=new byte[24+(previous==null?0:previous.Length)];
            Buffer.BlockCopy(BitConverter.GetBytes(label),0,data,0,4);
            Buffer.BlockCopy(BitConverter.GetBytes(credit),0,data,4,4);
            Buffer.BlockCopy(context,0,data,8,16);
            if(previous!=null)Buffer.BlockCopy(previous,0,data,24,previous.Length);
            var result=owner.Request(data);
            if(label==-2){
                if(result.Length!=16)throw new InvalidDataException();
                var p=new float[4];Buffer.BlockCopy(result,0,p,0,16);
                if(p.Any(x=>!(x>=0&&x<=1))||Math.Abs(p.Sum()-1)>.00001)throw new InvalidDataException();
                prediction=p;
            }else{
                if(!NeuralCue.Valid(result)||BitConverter.ToInt32(result,0)!=Math.Min(1000000000,cue.Trials+1))
                    throw new InvalidDataException();
                cue.V1=result;
            }
        }
    }

    // The WPF thread only offers work. A private pipe, no listener, no files
    // and no sensor handles. Model snapshots remain part of the existing save.
    internal sealed class LocalLearning : IDisposable
    {
        readonly BlockingCollection<Action> work=new BlockingCollection<Action>(128);
        readonly Thread thread;
        readonly string python,script;
        volatile Process child;
        volatile string state="Başlatılıyor";
        volatile bool ready;
        int skipped;
        internal bool Ready {get{return ready;}}
        internal string Status {get{return state+(skipped>0?" · Atlanan işlem "+skipped:"");}}
        internal LocalLearning(string root){
            python=Path.Combine(root,@".venv\Scripts\python.exe");
            script=Path.Combine(root,@"Mamba\ogrenme.py");
            if(Environment.GetEnvironmentVariable("JAKO_PYTHON")=="0"){state="Kapalı";return;}
            if(!File.Exists(python)||!File.Exists(script)){state="Ortam bulunamadı · C# etkin";return;}
            thread=new Thread(Loop){IsBackground=true,Name="Jako local learning"};
            thread.Start();
        }
        internal void Post(Action job){
            if(!ready)return;
            try{if(!work.TryAdd(job))Interlocked.Increment(ref skipped);}
            catch(InvalidOperationException){}
        }
        string Line(int timeout){
            var read=child.StandardOutput.ReadLineAsync();
            if(!read.Wait(timeout))throw new TimeoutException();
            if(read.Result==null||read.Result.Length>320)throw new InvalidDataException();
            return read.Result;
        }
        internal byte[] Request(byte[] data){
            child.StandardInput.WriteLine(Convert.ToBase64String(data));
            child.StandardInput.Flush();
            return Convert.FromBase64String(Line(3000));
        }
        void Loop(){
            try{
                var info=new ProcessStartInfo(python,"-I -B -u \""+script+"\""){
                    CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,
                    RedirectStandardOutput=true,WorkingDirectory=Path.GetDirectoryName(script)};
                info.EnvironmentVariables["OPENBLAS_NUM_THREADS"]="1";
                info.EnvironmentVariables["OMP_NUM_THREADS"]="1";
                child=Process.Start(info);
                if(Line(15000)!="JAKO-ML-1")throw new InvalidDataException();
                state="Bağlı";ready=true;
                while(!work.IsCompleted){
                    Action action;
                    if(work.TryTake(out action,500))action();
                    else if(child.HasExited)throw new EndOfStreamException();
                }
            }catch(Exception e){state="C# etkin · "+(e is TimeoutException?"Python yanıt vermedi":"Python bağlantısı kesildi");}
            finally{
                ready=false;
                var p=child;
                if(p!=null){
                    try{p.StandardInput.Close();if(!p.WaitForExit(350))Terminate();}catch(Exception){Terminate();}
                    p.Dispose();
                }
            }
        }
        void Terminate(){
            try{var p=child;if(p!=null&&!p.HasExited)p.Kill();}catch(Exception){}
        }
        public void Dispose(){
            work.CompleteAdding();
            if(thread!=null&&!thread.Join(900)){Terminate();thread.Join(300);}
            ready=false;
        }
    }
}
