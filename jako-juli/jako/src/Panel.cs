using System.Windows;
using System.Windows.Controls;

namespace Tunek
{
    internal sealed class StartupConsent : Window
    {
        readonly CheckBox screen = new CheckBox { Content=new TextBlock{TextWrapping=TextWrapping.Wrap,Width=361,
            Text="Masaüstündeki papağanları görsün. Kuş, tünek, kaplar ve içeriklerinin 3B yüzeylerini bu bilgisayardaki diğer papağanla paylaşsın."}, IsChecked=true };
        readonly CheckBox faces = new CheckBox { Content="Yüzümü bu Windows hesabında hatırlasın." };
        readonly CheckBox speaker = new CheckBox { Content="Sesimi de yüzümle ilişkilendirip hatırlasın.", IsEnabled=false };
        readonly CheckBox visitors = new CheckBox { Content="İzin veren ziyaretçileri de zamanla tanısın.", IsEnabled=false };
        public bool ScreenAllowed {get{return screen.IsChecked==true;}}
        public bool FacesAllowed {get{return faces.IsChecked==true;}}
        public bool SpeakerAllowed {get{return FacesAllowed&&speaker.IsChecked==true;}}
        public bool VisitorsAllowed {get{return FacesAllowed&&visitors.IsChecked==true;}}
        public StartupConsent()
        {
            Title="Jako · Açılış izni";WindowStartupLocation=WindowStartupLocation.CenterScreen;
            SizeToContent=SizeToContent.Height;Width=450;ResizeMode=ResizeMode.NoResize;
            var panel=new StackPanel{Margin=new Thickness(24)};Content=panel;
            panel.Children.Add(new TextBlock{Text="Jako seni görüp duyabilsin mi?",FontSize=22,TextWrapping=TextWrapping.Wrap});
            panel.Children.Add(new TextBlock{Margin=new Thickness(0,12,0,16),TextWrapping=TextWrapping.Wrap,
                Text="Bu oturumda "+CameraSense.CameraLabel+" kamerası ve mikrofon birlikte açılır. İkisi de çalıştığında Jako görünür. Jako kelimeleri duyduğu sırada gördüğü nesnelerle ilişkilendirebilir. Görüntü ve ses cihazında işlenir. Ham kayıt saklanmaz."});
            foreach(var check in new[]{screen,faces,speaker,visitors}){check.Margin=new Thickness(0,4,0,4);panel.Children.Add(check);}
            faces.Checked+=delegate{visitors.IsEnabled=speaker.IsEnabled=true;};
            faces.Unchecked+=delegate{visitors.IsChecked=speaker.IsChecked=false;visitors.IsEnabled=speaker.IsEnabled=false;};
            panel.Children.Add(new TextBlock{Margin=new Thickness(0,8,0,16),TextWrapping=TextWrapping.Wrap,
                Text="İlk tanışmada kamera karşısında yalnız ol. Seçtiğin yüz ve ses özellikleri bu Windows hesabında şifrelenir. Ses belleği yalnızca senin yüz profiline bağlanır. Fotoğraf veya ham ses saklanmaz."});
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            var cancel=new Button{Content="Kapat",Padding=new Thickness(12,5,12,5),IsCancel=true};
            var enter=new Button{Content="Bu oturum için izin ver",Padding=new Thickness(12,5,12,5),Margin=new Thickness(8,0,0,0)};
            enter.Click+=delegate{DialogResult=true;};
            actions.Children.Add(cancel);actions.Children.Add(enter);panel.Children.Add(actions);
        }
    }
}
