using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Drawing=System.Drawing;

namespace Tunek
{
    internal sealed class DesktopCover:IDisposable
    {
        [DllImport("user32.dll",EntryPoint="SystemParametersInfoW")]
        static extern bool SystemParametersInfo(uint action,uint size,out int value,uint flags);
        const uint GetScreenSaverRunning=0x0072;
        [DllImport("user32.dll")]
        static extern IntPtr RegisterPowerSettingNotification(IntPtr window,ref Guid setting,uint flags);
        [DllImport("user32.dll")]
        static extern bool UnregisterPowerSettingNotification(IntPtr registration);
        static readonly Guid SessionDisplay=new Guid("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");
        readonly Window owner;
        HwndSource source;
        IntPtr registration;
        volatile bool sessionLocked;
        bool displayOff;
        internal DesktopCover(Window window){
            owner=window;
            owner.SourceInitialized+=Attach;
            Microsoft.Win32.SystemEvents.SessionSwitch+=SessionChanged;
        }
        void Attach(object sender,EventArgs e){
            source=HwndSource.FromHwnd(new WindowInteropHelper(owner).Handle);
            source.AddHook(PowerMessage);
            var setting=SessionDisplay;
            registration=RegisterPowerSettingNotification(source.Handle,ref setting,0);
        }
        IntPtr PowerMessage(IntPtr window,int message,IntPtr code,IntPtr data,ref bool handled){
            const int powerBroadcast=0x218,settingChange=0x8013;
            // POWERBROADCAST_SETTING carries the GUID, byte count and display state.
            if(message==powerBroadcast&&code==(IntPtr)settingChange&&data!=IntPtr.Zero
                &&Marshal.ReadInt32(data,16)==4&&(Guid)Marshal.PtrToStructure(data,typeof(Guid))==SessionDisplay){
                int state=Marshal.ReadInt32(data,20);
                if(state>=0&&state<=2)displayOff=state==0;
            }
            return IntPtr.Zero;
        }
        void SessionChanged(object sender,Microsoft.Win32.SessionSwitchEventArgs e){
            if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLock)sessionLocked=true;
            if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionUnlock)sessionLocked=false;
        }
        internal bool Obscured(){
            int value;
            return sessionLocked||displayOff||(SystemParametersInfo(GetScreenSaverRunning,0,out value,0)&&value!=0);
        }
        public void Dispose(){
            Microsoft.Win32.SystemEvents.SessionSwitch-=SessionChanged;
            owner.SourceInitialized-=Attach;
            if(registration!=IntPtr.Zero)UnregisterPowerSettingNotification(registration);
            if(source!=null&&!source.IsDisposed)source.RemoveHook(PowerMessage);
        }
        internal bool Covered {get;private set;}
        internal static void Layer(Window window,bool covered,double normalOpacity=1){
            // Keep the physical projection available while Windows owns the display.
            if(covered){window.Opacity=0;window.Topmost=false;}
            else{window.Topmost=true;window.Opacity=normalOpacity;}
        }
        internal bool Update(bool covered,Habitat habitat,SharedNest nest,ScreenSense screen,Bird bird){
            if(Covered==covered)return false;
            Covered=covered;
            habitat.SetCovered(covered);
            if(nest!=null)nest.SetCovered(covered);
            if(covered){
                screen.Stop();
                bird.Attention.ScreenUnavailable(bird);
            }
            return true;
        }
    }

    internal sealed class RoomWindow:Window
    {
        [StructLayout(LayoutKind.Sequential)]struct Bounds {internal int Left,Top,Right,Bottom;}
        [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr handle,out Bounds bounds);
        internal static bool Occupies(IntPtr handle,Drawing.Rectangle target){
            Bounds b;return GetWindowRect(handle,out b)&&b.Left==target.Left&&b.Top==target.Top&&
                b.Right==target.Right&&b.Bottom==target.Bottom;
        }
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr handle,int index);
        [DllImport("user32.dll",SetLastError=true)] static extern int SetWindowLongW(IntPtr handle,int index,int style);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr handle,IntPtr after,int x,int y,int width,int height,uint flags);
        public RoomWindow(string title,UIElement scene)
        {
            Title=title;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
            ResizeMode=ResizeMode.NoResize;Topmost=true;ShowActivated=false;ShowInTaskbar=false;
            Left=-32000;Top=-32000;Width=1;Height=1;Content=scene;
            SourceInitialized+=delegate{
                var handle=new WindowInteropHelper(this).Handle;
                if(SetWindowLongW(handle,-20,GetWindowLongW(handle,-20)|0x20|0x08000000)==0)
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            };
        }
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint command);
        // Keep the nest in the topmost group so the desktop remains usable,
        // but below existing overlay windows, including both moving birds.
        internal void BehindOverlays(){
            var handle=new WindowInteropHelper(this).Handle;
            var below=handle;
            for(int i=0;i<256;i++){
                var next=GetWindow(below,2);
                if(next==IntPtr.Zero||next==handle||(GetWindowLongW(next,-20)&8)==0)break;
                below=next;
            }
            if(below!=handle)SetWindowPos(handle,below,0,0,0,0,0x13);
        }
        public void Place(Drawing.Rectangle rectangle)
        {
            var handle=new WindowInteropHelper(this).EnsureHandle();
            if(!Occupies(handle,rectangle))SetWindowPos(handle,IntPtr.Zero,rectangle.X,rectangle.Y,rectangle.Width,rectangle.Height,0x14);
        }
    }
}
