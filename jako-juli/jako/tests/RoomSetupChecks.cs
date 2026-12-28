using System;
using System.Windows;
using D=System.Drawing;
using Windows.Media.Capture;

namespace Tunek
{
    public static partial class Checks
    {
        static void RoomSetupChecks(){
            const string iw=@"\\?\USB#VID_1BCF&PID_28C4&MI_00#sample";
            const string creative=@"\\?\USB#VID_041E&PID_4097&MI_00#sample";
            Check(CameraSense.IsRoomCamera("iw 3000",iw)&&!CameraSense.IsRoomCamera("IW 3000",creative)
                &&!CameraSense.IsRoomCamera("Live! Cam Chat HD VF0790",iw)&&!CameraSense.IsRoomCamera("IW 3000",null),
                "Kamera adı ve USB modeli birlikte eşleşir, Creative seçilmez");
            Check(CameraSense.MatchesCamera(null,"IW 3000",iw)&&!CameraSense.MatchesCamera(null,"IW 3000",creative)
                &&CameraSense.MatchesCamera("Example Webcam","example webcam",creative)
                &&!CameraSense.MatchesCamera("Example Webcam","IW 3000",iw)
                &&!CameraSense.MatchesCamera("Example","Example Webcam",creative)
                &&!CameraSense.MatchesCamera("","","id")&&!CameraSense.MatchesCamera("USB","USB",null),
                "Açık kamera tercihi yalnızca tam adla eşleşir, seçim yokken özgün USB denetimi korunur");
            var settings=CameraSense.CameraSettings(iw);
            Check(settings.VideoDeviceId==iw&&settings.SharingMode==MediaCaptureSharingMode.SharedReadOnly
                &&settings.StreamingCaptureMode==StreamingCaptureMode.Video,"Görüntü aygıtı açıkça seçilir, mikrofon bağımsız kalır");
            var left=new D.Rectangle(0,0,1920,1032);var right=new D.Rectangle(1920,0,1920,1032);
            var screens=Habitat.OrderScreens(new[]{right,left},s=>s);
            Check(screens[0]==left&&screens[1]==right&&Habitat.OrderScreens(new[]{left,new D.Rectangle(-1920,0,1920,1032)},s=>s)[0].Left==-1920,
                "Ekranlar Windows numarası değiştiğinde de fiziksel soldan sağa sıralanır");
            Check(Habitat.AvailableSlot(1,1)==0&&Habitat.AvailableSlot(1,2)==1&&Habitat.AvailableSlot(-1,2)==0
                &&Habitat.Fit(screens[new Bird().ScreenSlot],1).Left==1274,"Eski kayıt solda açılır, geçici tek ekran seçimi bozmaz");
            var site=QuietCorner.Site(left,1,false,true);
            var box=new Rect(site.Left,site.Top,site.Width,site.Height);
            var home=new Rect(1230,719,718,475);
            var peer=new NeighbourHabitat{Body=new Rect(932,770,140,172),Left=new Point(807,942),Right=new Point(1217,942)};
            Check(site.Left==7&&site.Bottom==1025&&!QuietCorner.OverlapsHabitat(box,home,peer),
                "Ortak yuva sol altta her iki dalın dışında kalır");
            peer.Fixtures=new[]{new Rect(124,926,62,40)};
            Check(QuietCorner.OverlapsHabitat(box,home,peer)&&QuietCorner.OverlapsHabitat(box,box,null),
                "Yuva konumu doluysa kap ve dal çakışmaları algılanır");
        }
    }
}
