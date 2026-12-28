using System;
using System.Threading.Tasks;
using Windows.Foundation;

namespace Tunek
{
    // Adapt the installed, split Windows metadata to CLR tasks without an external SDK.
    static class WinTask
    {
        public static Task<T> Run<T>(IAsyncOperation<T> operation)
        {
            var result=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            operation.Completed=delegate(IAsyncOperation<T> op,AsyncStatus status){
                try{if(status==AsyncStatus.Canceled)result.TrySetCanceled();else result.TrySetResult(op.GetResults());}
                catch(Exception e){result.TrySetException(e);}
                finally{op.Close();}
            };
            return result.Task;
        }
        public static Task Run(IAsyncAction operation)
        {
            var result=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            operation.Completed=delegate(IAsyncAction op,AsyncStatus status){
                try{if(status==AsyncStatus.Canceled)result.TrySetCanceled();else {op.GetResults();result.TrySetResult(true);}}
                catch(Exception e){result.TrySetException(e);}
                finally{op.Close();}
            };
            return result.Task;
        }
    }
}
