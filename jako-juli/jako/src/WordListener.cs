using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Tunek
{
    internal sealed class HeardWord
    {
        public string Key;
        public byte[] Features,Envelope;
        public double Confidence;
        // Decoder positions within this clip, before acoustic padding.
        // These travel with the pending result only, never with a stored word.
        internal double Start=double.NaN,End=double.NaN;
        // Half-open unshared core in this clip, without template padding.
        internal int? CoreStartSample,CoreEndSample;
        // A discarded decoder row can hide a change of context even when
        // every retained token is individually reliable.
        // All retained tokens from this decoding share the missing
        // intervals. A NaN means the gap cannot be localized. No rejected
        // text, waveform or word identity travels with this information.
        internal double[] OmittedEnds;
        internal int[] OmittedStartSamples;
        internal bool IncompleteSequence {get{return OmittedEnds!=null;}}
    }

    // One wide-vocabulary Turkish decoder. It has no list of household words or their meanings.
    internal sealed class TurkishDecoder:IDisposable
    {
        const string Library="libvosk.dll";
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
        [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr module);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void vosk_set_log_level(int level);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr vosk_model_new(byte[] path);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void vosk_model_free(IntPtr model);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr vosk_recognizer_new(IntPtr model,float rate);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr vosk_spk_model_new(byte[] path);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void vosk_spk_model_free(IntPtr model);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr vosk_recognizer_new_spk(IntPtr model,float rate,IntPtr speaker);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void vosk_recognizer_free(IntPtr recognizer);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void vosk_recognizer_set_words(IntPtr recognizer,int enabled);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern int vosk_recognizer_accept_waveform_s(IntPtr recognizer,[In] short[] samples,int count);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr vosk_recognizer_final_result(IntPtr recognizer);
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        IntPtr module,model,speaker;
        internal bool SpeakerUnavailable{get;private set;}
        void LoadSpeaker(){
            if(speaker!=IntPtr.Zero||SpeakerUnavailable)return;
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","konusma","vosk-model-spk-0.4");
            try{
                if(new[]{"final.ext.raw","mean.vec","mfcc.conf","transform.mat"}.All(f=>File.Exists(Path.Combine(path,f))))
                    speaker=vosk_spk_model_new(Encoding.UTF8.GetBytes(path+"\0"));
            }catch(EntryPointNotFoundException){}
            SpeakerUnavailable=speaker==IntPtr.Zero;
        }
        public TurkishDecoder()
        {
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","konusma");
            module=LoadLibraryEx(Path.Combine(folder,Library),IntPtr.Zero,0x100|0x800);
            if(module==IntPtr.Zero)throw new IOException("Yerel konuşma kitaplığı yüklenemedi.",new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
            try{
                vosk_set_log_level(-1);
                string path=Path.Combine(folder,"vosk-model-small-tr-0.3");
                if(!File.Exists(Path.Combine(path,"final.mdl")))throw new FileNotFoundException("Türkçe konuşma modeli bulunamadı.");
                model=vosk_model_new(Encoding.UTF8.GetBytes(path+"\0"));
                if(model==IntPtr.Zero)throw new IOException("Türkçe konuşma modeli açılamadı.");
            }catch{Dispose();throw;}
        }
        public class Result {public Row[] result{get;set;}public float[] spk{get;set;}public int spk_frames{get;set;}}
        public class Row {public double conf{get;set;}public double? start{get;set;}public double end{get;set;}public string word{get;set;}}
        static string ReadUtf8(IntPtr pointer)
        {
            if(pointer==IntPtr.Zero)return "{}";
            int size=0;while(size<65536&&Marshal.ReadByte(pointer,size)!=0)size++;
            var bytes=new byte[size];Marshal.Copy(pointer,bytes,0,size);return Encoding.UTF8.GetString(bytes);
        }
        internal static string Key(string identity,string token)
        {
            string normalized=token.Normalize(NormalizationForm.FormC).ToLower(Turkish);
            using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(identity+"\0"+normalized)),0,18);
        }
        static readonly CultureInfo Turkish=CultureInfo.GetCultureInfo("tr-TR");
        public List<HeardWord> Decode(short[] audio,string identity)
        {
            SpeechPrint ignored;return Decode(audio,identity,false,out ignored);
        }
        internal List<HeardWord> Decode(short[] audio,string identity,bool extract,out SpeechPrint print,List<string> caption=null)
        {
            print=null;
            var words=new List<HeardWord>();
            if(audio==null||audio.Length<1280)return words;
            if(extract)LoadSpeaker();
            var rec=extract&&speaker!=IntPtr.Zero?vosk_recognizer_new_spk(model,Acoustics.Rate,speaker):
                vosk_recognizer_new(model,Acoustics.Rate);
            if(rec==IntPtr.Zero)throw new IOException("Konuşma dinleyicisi başlatılamadı.");
            try{
                vosk_recognizer_set_words(rec,1);
                if(vosk_recognizer_accept_waveform_s(rec,audio,audio.Length)<0)throw new IOException("Ses örneği çözülemedi.");
                var result=json.Deserialize<Result>(ReadUtf8(vosk_recognizer_final_result(rec)));
                if(result==null)return words;
                if(extract)print=SpeechPrint.From(result.spk,result.spk_frames);
                if(result.result==null)return words;
                ExtractWords(result.result,audio,identity,words,caption);
                return words;
            }finally{vosk_recognizer_free(rec);}
        }
        static int SampleIndex(double seconds,int length){
            if(!(seconds>=0)||double.IsInfinity(seconds))return -1;
            return (int)Math.Min(length,Math.Round(seconds*Acoustics.Rate));
        }
        // A low-confidence row still occupies time. A shorter nested row
        // must not release any of that audio, even for template padding.
        static int[] FollowingLimits(Row[] rows,int length){
            var rightLimit=new int[rows.Length];
            if(rows.Length==0)return rightLimit;
            int earliest=length;
            rightLimit[rows.Length-1]=length;
            for(int i=rows.Length-2;i>=0;i--){
                var next=rows[i+1];
                int boundary=next==null?-1:SampleIndex(next.start??double.NaN,length);
                if(boundary>=0)earliest=Math.Min(earliest,boundary);
                rightLimit[i]=earliest;
                // A missing next start prevents padding only at this join.
                if(boundary<0&&rows[i]!=null)
                    rightLimit[i]=Math.Min(earliest,SampleIndex(rows[i].end,length));
            }
            return rightLimit;
        }
        internal static void ExtractWords(Row[] rows,short[] audio,string identity,List<HeardWord> words,List<string> caption){
            const int leading=Acoustics.Rate*16/1000,trailing=Acoustics.Rate*22/1000;
            int prior=words.Count;
            var rightLimit=FollowingLimits(rows,audio.Length);
            var retained=new bool[rows.Length];
            int latest=0;
            for(int i=0;i<rows.Length;i++){
                var previous=i>0?rows[i-1]:null;
                int boundary=previous==null?-1:SampleIndex(previous.end,audio.Length);
                latest=Math.Max(latest,boundary);
                var row=rows[i];
                if(row==null||!(row.conf>=.73&&row.conf<=1)||String.IsNullOrEmpty(row.word)||row.word.Length>42||!row.word.Any(Char.IsLetter))continue;
                int start=SampleIndex(row.start.GetValueOrDefault(),audio.Length),end=SampleIndex(row.end,audio.Length);
                if(start<0||end<=start)continue;
                int left=latest,right=rightLimit[i];
                if(i>0&&boundary<=0){
                    if(!row.start.HasValue)continue;
                    left=Math.Max(left,start);
                }
                int coreStart=Math.Max(left,start),coreEnd=Math.Min(right,end);
                int first=Math.Max(left,start-leading),count=Math.Min(right,end+trailing)-first;
                if(count<Acoustics.MinimumWordSamples||count>2*Acoustics.Rate)continue;
                if(!Acoustics.HasWordSignal(audio,coreStart,coreEnd))continue;
                var clip=new short[count];
                Array.Copy(audio,first,clip,0,count);
                var features=Acoustics.EncodeWord(clip);
                if(features==null)continue;
                retained[i]=true;
                if(caption!=null)caption.Add(row.word);
                words.Add(new HeardWord{Key=Key(identity,row.word),Features=features,Envelope=WordVoice.Encode(clip,features),
                    Confidence=row.conf,Start=row.start??double.NaN,End=row.end,CoreStartSample=coreStart,CoreEndSample=coreEnd});
            }
            int missing=rows.Length-(words.Count-prior);
            if(missing==0||words.Count==prior)return;
            var ends=new double[missing];var starts=new int[missing];
            latest=0;
            for(int i=0,n=0;i<rows.Length;i++){
                if(i>0&&rows[i-1]!=null)latest=Math.Max(latest,SampleIndex(rows[i-1].end,audio.Length));
                if(retained[i])continue;
                var row=rows[i];
                starts[n]=row==null?-1:Math.Max(latest,SampleIndex(row.start.GetValueOrDefault(),audio.Length));
                // Inverted, clipped or overlapping boundaries cannot
                // certify that a missing token fell outside a given view.
                ends[n++]=row!=null&&row.end>0&&row.end<=audio.Length/(double)Acoustics.Rate&&
                    (!row.start.HasValue||row.start>=0&&row.start<row.end)&&
                    Math.Round(row.end*Acoustics.Rate)<=rightLimit[i]?row.end:double.NaN;
            }
            for(int i=prior;i<words.Count;i++){
                words[i].OmittedEnds=ends;words[i].OmittedStartSamples=starts;
            }
        }
        public void Dispose()
        {
            if(speaker!=IntPtr.Zero){vosk_spk_model_free(speaker);speaker=IntPtr.Zero;}
            if(model!=IntPtr.Zero){vosk_model_free(model);model=IntPtr.Zero;}
            if(module!=IntPtr.Zero){FreeLibrary(module);module=IntPtr.Zero;}
        }
    }

    // Only the worker touches native handles. The host applies results on its UI thread.
    internal sealed class WordListener:IDisposable
    {
        sealed class Job {public short[] Audio;public string Identity;public bool ListenForPeer,Extract;public List<string> Caption;public Action<List<HeardWord>,byte[],byte[],SpeechPrint> Done;}
        readonly BlockingCollection<Job> jobs=new BlockingCollection<Job>(4);
        readonly Action<string> problem;
        volatile bool stopped;
        public WordListener(Action<string> problem){this.problem=problem;Task.Run((Action)Run);}
        public bool Submit(short[] audio,string id,bool listenForPeer,Action<List<HeardWord>,byte[],byte[]> done)
        {
            return Submit(audio,id,listenForPeer,false,(words,features,call,print)=>done(words,features,call));
        }
        internal bool Submit(short[] audio,string id,bool listenForPeer,bool extract,Action<List<HeardWord>,byte[],byte[],SpeechPrint> done,List<string> caption=null)
        {
            return !stopped&&jobs.TryAdd(new Job{Audio=audio,Identity=id,ListenForPeer=listenForPeer,Extract=extract,Done=done,Caption=caption});
        }
        void Run()
        {
            TurkishDecoder decoder=null;bool unavailable=false,warned=false;
            try{
                foreach(var job in jobs.GetConsumingEnumerable()){
                    if(stopped)break;
                    var words=new List<HeardWord>();SpeechPrint print=null;
                    if(!unavailable){
                        try{if(decoder==null)decoder=new TurkishDecoder();
                            words=decoder.Decode(job.Audio,job.Identity,job.Extract,out print,job.Caption);
                            if(!stopped&&!warned&&decoder.SpeakerUnavailable){
                                warned=true;problem("Konuşmacı modeli açılamadı. Kelime tanıma devam ediyor.");
                            }}
                        catch(Exception){unavailable=true;if(!stopped)problem("Türkçe kelime tanıma açılamadı. Jako kısa ses örüntülerini dinliyor.");}
                    }
                    var fallback=words.Count==0?Acoustics.Encode(job.Audio):null;
                    // Speech recognition is not proof that a familiar call
                    // was absent. Check short overlapping speech on this worker.
                    var call=job.ListenForPeer&&job.Audio.Length<=Acoustics.Rate*2.5&&
                        (fallback!=null||print!=null)?PeerCall.Describe(job.Audio,fallback??Acoustics.Encode(job.Audio)):null;
                    if(!stopped)job.Done(words,fallback,call,print);
                }
            }finally{if(decoder!=null)decoder.Dispose();lock(jobs)jobs.Dispose();}
        }
        public void Dispose(){lock(jobs){if(stopped)return;stopped=true;jobs.CompleteAdding();}}
    }
}
