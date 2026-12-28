using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.AI.MachineLearning;

namespace Tunek
{
    // Each model owns its session. A device loss retries just that frame on CPU.
    internal sealed class Inference : IDisposable
    {
        static readonly object reportLock=new object();
        static readonly Dictionary<string,string> devices=new Dictionary<string,string>();
        readonly object gate=new object();
        readonly string file;
        readonly LearningModel model;
        LearningModelSession session;
        bool gpu,disposed;
        internal bool OnGpu {get{return gpu;}}
        internal static string Status {
            get {lock(reportLock)return devices.Count==0?"Görüntü modeli henüz kullanılmadı":
                String.Join("   ·   ",devices.Select(p=>p.Key+" "+p.Value));}
        }
        void Report(string value){
            lock(reportLock)devices[file]=value;
        }
        internal Inference(string path):this(path,Environment.GetEnvironmentVariable("JAKO_CPU")!="1"){}
        internal Inference(string path,bool useGpu){
            file=Path.GetFileNameWithoutExtension(path).Replace("mobilenetv2-12","MobileNet").Replace("nanodet","NanoDet").Replace("sface","SFace");
            model=LearningModel.LoadFromFilePath(path);
            try{
                if(useGpu){
                    try{
                        session=new LearningModelSession(model,new LearningModelDevice(LearningModelDeviceKind.DirectXHighPerformance));
                        gpu=true;Report("GPU");return;
                    }catch(Exception){Report("GPU kullanılamadı");}
                }
                Cpu();
            }catch{model.Dispose();throw;}
        }
        void Cpu(){
            var next=new LearningModelSession(model,new LearningModelDevice(LearningModelDeviceKind.Cpu));
            var old=session;session=next;gpu=false;Report("CPU");
            if(old!=null)try{old.Dispose();}catch(Exception){}
        }
        // Include tensor readback in the retry boundary. No partially read
        // results reach the recognizer when the graphics driver resets.
        internal float[][] Evaluate(float[] input,int size){
            return WithFallback(s=>{
                using(var tensor=TensorFloat.CreateFromArray(new long[]{1,3,size,size},input)){
                    var binding=new LearningModelBinding(s);
                    binding.Bind(model.InputFeatures[0].Name,tensor);
                    var result=s.Evaluate(binding,"");
                    if(!result.Succeeded)throw new IOException("ONNX "+result.ErrorStatus);
                    var values=new float[model.OutputFeatures.Count][];
                    for(int i=0;i<values.Length;i++)
                        using(var output=(TensorFloat)result.Outputs[model.OutputFeatures[i].Name])
                            values[i]=output.GetAsVectorView().ToArray();
                    return values;
                }
            });
        }
        internal int Channels(int index){
            return (int)((TensorFeatureDescriptor)model.OutputFeatures[index]).Shape.Last();
        }
        internal T WithFallback<T>(Func<LearningModelSession,T> run){
            lock(gate){
                if(disposed)throw new ObjectDisposedException(file);
                try{return run(session);}
                catch(Exception){if(!gpu)throw;Cpu();return run(session);}
            }
        }
        public void Dispose(){
            lock(gate){
                if(disposed)return;disposed=true;
                try{session.Dispose();}finally{model.Dispose();}
            }
        }
    }
}
