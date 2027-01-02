using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Tunek
{
    // The window receives a snapshot and one narrow capability for the dishes.
    // It never holds the bird, a sensor or an action/learning callback.
    internal sealed class CareWindow : Window
    {
        readonly Func<CareReading> read;
        readonly Func<CareTask,string> maintain;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly TextBlock[] values=new TextBlock[8], sense=new TextBlock[6], stock=new TextBlock[7];
        readonly ColumnDefinition[] bars=new ColumnDefinition[8];
        readonly Button[] buttons=new Button[7];
        readonly TextBlock name,details,clock,condition,mood,action,warning,feedback,stressChange;
        readonly TextBlock bodyForecast;
        readonly TextBlock level,footContact,faceLearning,voiceLearning,callLearning;
        readonly FrameworkElement callRow;
        readonly ColumnDefinition signal=new ColumnDefinition(),silence=new ColumnDefinition();
        readonly Brush quiet=Ink.Brush("#506960"),alert=Ink.Brush("#98501F");
        DateTime messageUntil;
        static TextBlock Label(string text,double size=13,string color="#193C35",bool bold=false){
            return new TextBlock {Text=text,FontSize=size,Foreground=Ink.Brush(color),
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
        }
        static Border Card(UIElement body,double side=18){
            return new Border {Child=body,Background=Brushes.White,CornerRadius=new CornerRadius(13),
                BorderThickness=new Thickness(1),BorderBrush=Ink.Brush("#DCE6DF"),Padding=new Thickness(side,14,side,15)};
        }
        static DockPanel Pair(TextBlock left,TextBlock right){
            var row=new DockPanel();
            DockPanel.SetDock(right,Dock.Right);row.Children.Add(right);row.Children.Add(left);return row;
        }
        static ControlTemplate ButtonSkin(){
            var skin=new ControlTemplate(typeof(Button));
            var frame=new FrameworkElementFactory(typeof(Border));
            frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
            frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            var title=new FrameworkElementFactory(typeof(ContentPresenter));
            title.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            title.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            frame.AppendChild(title);skin.VisualTree=frame;
            foreach(var p in new[]{UIElement.IsMouseOverProperty,ButtonBase.IsPressedProperty,UIElement.IsEnabledProperty}){
                var t=new Trigger {Property=p,Value=p!=UIElement.IsEnabledProperty};
                bool off=p==UIElement.IsEnabledProperty;
                t.Setters.Add(new Setter(Control.BackgroundProperty,Ink.Brush(off?"#F1F3F2":p==ButtonBase.IsPressedProperty?"#10493E":"#216354")));
                t.Setters.Add(new Setter(Control.ForegroundProperty,off?Ink.Brush("#687D76"):Brushes.White));
                skin.Triggers.Add(t);
            }
            return skin;
        }
        static void Set(TextBlock block,string text){
            if(block.Text==text)return;
            block.Text=text;block.ToolTip=text.Length>25?text:null;
        }
        static DockPanel ReadingRow(string title,TextBlock value,double width){
            var row=new DockPanel {MinHeight=27,Margin=new Thickness(0,3,0,0)};
            var key=Label(title,13,"#526B64");key.Width=width;row.Children.Add(key);
            value.TextWrapping=TextWrapping.Wrap;value.MaxHeight=38;
            row.Children.Add(value);return row;
        }
        internal CareWindow(Func<CareReading> read,Func<CareTask,string> maintain,Action showVision=null){
            this.read=read;this.maintain=maintain;
            Title="Jako · Gözlem ve bakım";FontFamily=new FontFamily("Segoe UI");
            Background=Ink.Brush("#F2F5F1");UseLayoutRounding=true;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Width=Math.Min(954,SystemParameters.WorkArea.Width);Height=Math.Min(778,SystemParameters.WorkArea.Height);
            MinWidth=Math.Min(800,Width);MinHeight=Math.Min(430,Height);
            var surface=new DockPanel {Background=Background};
            var header=new DockPanel();
            using(var badge=JakoIcon.Load(64)){
                var source=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(badge.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();Icon=source;
                header.Children.Add(new Image {Source=source,Width=49,Height=49,Margin=new Thickness(0,0,13,0)});
            }
            var linkStack=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            clock=Label("",14,"#BBE8D1",true);clock.HorizontalAlignment=HorizontalAlignment.Right;
            linkStack.Children.Add(clock);
            if(showVision!=null){
                var line=Label("",14,"#FFFFFF",true);line.Margin=new Thickness(0,4,0,0);
                var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Jako’nun gözünden  ↗")){
                    Foreground=Brushes.White,Cursor=Cursors.Hand};
                System.Windows.Automation.AutomationProperties.SetName(link,"Jako’nun gözünden");
                link.Click+=delegate{showVision();};line.Inlines.Add(link);linkStack.Children.Add(line);
            }
            DockPanel.SetDock(linkStack,Dock.Right);header.Children.Add(linkStack);
            var identity=new StackPanel {Width=235};
            name=Label("",26,"#FFFFFF",true);
            identity.Children.Add(name);
            details=Label("",13,"#D0E8DE");identity.Children.Add(details);header.Children.Add(identity);
            var focus=new StackPanel {VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,14,0)};
            action=Label("",16,"#FFFFFF",true);focus.Children.Add(action);
            sense[0]=Label("",14,"#C9E6D9",true);focus.Children.Add(sense[0]);header.Children.Add(focus);
            var top=new Border {Padding=new Thickness(26,12,28,15),Background=Ink.Brush("#153F37"),Child=header};
            DockPanel.SetDock(top,Dock.Top);surface.Children.Add(top);
            var main=new StackPanel {Margin=new Thickness(18,13,18,10)};
            var panels=new UniformGrid {Columns=2,Rows=1};
            var vision=new StackPanel();vision.Children.Add(Label("Ne görüyor?",18,"#153F37",true));
            var hearing=new StackPanel();level=Label("",12,"#476358",true);
            hearing.Children.Add(Pair(Label("Ne duyuyor?",18,"#153F37",true),level));
            string[] labels={"Dikkati","Kamera","Nesneler","Ekran","Mikrofon","Son sözcükler"};
            for(int i=1;i<sense.Length;i++){
                sense[i]=Label("",13,"#193C35",i==1||i==5);
                var row=ReadingRow(labels[i],sense[i],i<4?82:99);
                if(i<4)vision.Children.Add(row);else {
                    hearing.Children.Add(row);
                    if(i==4){
                        var audio=new Grid {Height=6,Margin=new Thickness(0,6,0,9)};
                        audio.ColumnDefinitions.Add(signal);audio.ColumnDefinitions.Add(silence);
                        var rail=new Border {Background=Ink.Brush("#E8EEEB"),CornerRadius=new CornerRadius(3)};
                        Grid.SetColumnSpan(rail,2);audio.Children.Add(rail);
                        audio.Children.Add(new Border {Background=Ink.Brush("#25846B"),CornerRadius=new CornerRadius(3)});
                        audio.ToolTip="Mikrofonun son ses düzeyi · dijital tam ölçeğe göre";
                        hearing.Children.Add(audio);
                    }
                }
            }
            faceLearning=Label("",12,"#46655A");
            voiceLearning=Label("",12,"#46655A");
            vision.Children.Add(ReadingRow("Yüz belleği",faceLearning,82));
            hearing.Children.Add(ReadingRow("Ses ve yüz",voiceLearning,99));
            callLearning=Label("",12,"#46655A");
            callRow=ReadingRow("Ses dizisi",callLearning,99);
            callRow.Visibility=Visibility.Collapsed;
            hearing.Children.Add(callRow);
            faceLearning.MaxHeight=voiceLearning.MaxHeight=callLearning.MaxHeight=Double.PositiveInfinity;
            var left=Card(vision);left.Margin=new Thickness(0,0,7,0);panels.Children.Add(left);
            var right=Card(hearing);right.Margin=new Thickness(7,0,0,0);panels.Children.Add(right);main.Children.Add(panels);
            var note=Label("Dikkat ve ruh hâli modelin tahminidir. Sözcük tanıma yanılabilir. Son sözcükler en fazla 8 saniye görünür.",12,"#506960");
            note.Margin=new Thickness(4,6,0,9);note.TextWrapping=TextWrapping.Wrap;main.Children.Add(note);
            var body=new StackPanel();
            condition=Label("",13,"#46655A");condition.Margin=new Thickness(0,0,20,0);
            mood=Label("",13,"#46655A",true);
            var rowTitle=Pair(Label("Beden ve ruh hâli",18,"#153F37",true),mood);
            DockPanel.SetDock(condition,Dock.Right);rowTitle.Children.Insert(1,condition);body.Children.Add(rowTitle);
            bodyForecast=Label("",13,"#46655A");
            bodyForecast.TextWrapping=TextWrapping.Wrap;
            bodyForecast.Visibility=Visibility.Collapsed;
            body.Children.Add(bodyForecast);
            var metrics=new UniformGrid {Columns=4,Rows=2,Margin=new Thickness(-9,0,-9,0)};
            string[] names={"Sağlık","Açlık","Susuzluk","Stres","Yorgunluk","Merak","Güven","Sosyal ihtiyaç"};
            for(int i=0;i<8;i++){
                var meter=new StackPanel {Margin=new Thickness(9,10,9,1)};
                values[i]=Label("",13,"#1D473C",true);meter.Children.Add(Pair(Label(names[i]),values[i]));
                var track=new Grid {Height=5,Margin=new Thickness(0,6,0,4)};
                bars[i]=new ColumnDefinition();track.ColumnDefinitions.Add(bars[i]);track.ColumnDefinitions.Add(new ColumnDefinition());
                var rail=new Border {Background=Ink.Brush("#E8EEEB"),CornerRadius=new CornerRadius(3)};
                Grid.SetColumnSpan(rail,2);track.Children.Add(rail);
                track.Children.Add(new Border {Background=Ink.Brush(i>=1&&i<=4?"#BB7644":"#368571"),CornerRadius=new CornerRadius(3)});
                meter.Children.Add(track);metrics.Children.Add(meter);
            }
            body.Children.Add(metrics);
            footContact=Label("",12,"#46655A");footContact.TextWrapping=TextWrapping.Wrap;
            body.Children.Add(footContact);
            stressChange=Label("",12,"#46655A");stressChange.TextWrapping=TextWrapping.Wrap;body.Children.Add(stressChange);
            var summary=Card(body);summary.Margin=new Thickness(0,0,0,12);main.Children.Add(summary);
            var care=new StackPanel();
            warning=Label("",13,"#506960",true);
            care.Children.Add(Pair(Label("Yemlik, su ve temizlik",18,"#153F37",true),warning));
            var skin=ButtonSkin();
            var food=new UniformGrid {Columns=4,Rows=1,Margin=new Thickness(-6,9,-6,12)};
            var room=new UniformGrid {Columns=3,Rows=1,Margin=new Thickness(-6,10,-6,0)};
            string[] dishes={"Pelet","Sebze","Meyve","Ceviz","Toplam yem","Su","Tünek"};
            string[] verbs={"Ekle","Yenile","Yenile","Yenile","Yemi 20 g karışımla değiştir","40 ml suyla tazele","İzleri temizle"};
            string[] hints={"Boş yer kadar, en çok 5 g pelet ekler.","Önceki sebzeyi değiştirir. Diğer gıdalar kalır.",
                "Önceki meyveyi değiştirir. Diğer gıdalar kalır.","Önceki cevizi değiştirir. Diğer gıdalar kalır.",
                "Kalan yemin tümünü 15 g pelet, 4 g sebze ve 1 g meyveyle değiştirir.","Eski suyu boşaltıp taze su koyar.","Yalnızca birikmiş izleri kaldırır."};
            for(int i=0;i<buttons.Length;i++){
                var part=new StackPanel {Margin=new Thickness(6,0,6,0)};
                part.Children.Add(Label(dishes[i],14,"#193C35",true));stock[i]=Label("",12.5,"#506960");
                stock[i].Margin=new Thickness(0,2,0,7);part.Children.Add(stock[i]);
                var item=(CareTask)i;
                var button=new Button {Content=verbs[i],Height=32,FontSize=13,FontWeight=FontWeights.SemiBold,
                    Template=skin,Background=Ink.Brush("#E1F0E9"),Foreground=Ink.Brush("#184E40"),ToolTip=hints[i],
                    Cursor=Cursors.Hand};
                System.Windows.Automation.AutomationProperties.SetName(button,dishes[i]+" · "+verbs[i]);
                button.Click+=delegate{Service(item);};buttons[i]=button;part.Children.Add(button);
                (i<4?food:room).Children.Add(part);
            }
            care.Children.Add(food);care.Children.Add(new Border {Height=1,Background=Ink.Brush("#E1EAE5")});care.Children.Add(room);
            main.Children.Add(Card(care));
            feedback=Label("",12.5,"#32574C",true);feedback.Margin=new Thickness(4,8,0,0);feedback.TextWrapping=TextWrapping.Wrap;main.Children.Add(feedback);
            surface.Children.Add(new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=main});
            Content=surface;
            timer.Interval=TimeSpan.FromMilliseconds(350);timer.Tick+=Refresh;
            IsVisibleChanged+=delegate{UpdateVisibility();};
            StateChanged+=delegate{UpdateVisibility();};
            Closed+=delegate{timer.Stop();timer.Tick-=Refresh;Set(sense[5],"");};
            Refresh(null,EventArgs.Empty);
        }
        void UpdateVisibility(){
            if(IsVisible&&WindowState!=WindowState.Minimized){Refresh(null,EventArgs.Empty);timer.Start();}
            else {timer.Stop();Set(sense[5],"");}
        }
        void Service(CareTask item){
            Set(feedback,maintain(item));messageUntil=DateTime.UtcNow.AddSeconds(6);
            Refresh(null,EventArgs.Empty);
        }
        void Refresh(object sender,EventArgs e){
            var r=read();Set(name,r.Name);Set(details,r.Details);Set(clock,(r.Live?"●  Canlı    ":"Veri bekleniyor    ")+r.Clock);
            Set(condition,r.Condition);Set(mood,"Ruh hâli · "+r.Mood);Set(action,r.Action);
            Set(bodyForecast,r.BodyForecast);
            bodyForecast.Visibility=r.BodyForecast.Length==0?Visibility.Collapsed:Visibility.Visible;
            if(!Equals(action.ToolTip,r.BillDetail))action.ToolTip=r.BillDetail;
            Set(stressChange,r.StressChange);Set(footContact,r.FootContact);
            if(!Equals(footContact.ToolTip,r.FootDetail))footContact.ToolTip=r.FootDetail;
            Set(sense[0],"Dikkati · "+r.Attention);Set(sense[1],r.Camera);Set(sense[2],r.Objects);Set(sense[3],r.Screen);Set(sense[4],r.Audio);
            if(!Equals(sense[2].ToolTip,r.ObjectDetail))sense[2].ToolTip=r.ObjectDetail;
            Set(sense[5],String.IsNullOrEmpty(r.Caption)?"Yakın zamanda sözcük ayırt edilmedi":r.Caption);
            Set(faceLearning,r.FaceLearning);Set(voiceLearning,r.VoiceLearning);
            Set(callLearning,r.CallLearning);
            callRow.Visibility=String.IsNullOrEmpty(r.CallLearning)?Visibility.Collapsed:Visibility.Visible;
            var volume=Math.Max(0,r.SoundLevel);
            signal.Width=new GridLength(volume,GridUnitType.Star);silence.Width=new GridLength(1-volume,GridUnitType.Star);
            Set(level,r.SoundLevel<0?"":(volume==0?"≤ −72":Math.Round((volume-1)*72).ToString())+" dBFS");
            for(int i=0;i<values.Length;i++){
                int n=(int)Math.Round(100*Life.Unit(r.Levels[i]));Set(values[i],"%"+n);
                bars[i].Width=new GridLength(n,GridUnitType.Star);
                ((Grid)bars[i].Parent).ColumnDefinitions[1].Width=new GridLength(100-n,GridUnitType.Star);
            }
            for(int i=0;i<stock.Length;i++){Set(stock[i],r.Dishes[i]);buttons[i].IsEnabled=r.Can[i];}
            for(int i=0;i<r.Portions.Length;i++)if(!Equals(buttons[i].Content,r.Portions[i]))buttons[i].Content=r.Portions[i];
            Set(warning,r.Warning);warning.Foreground=r.Low?alert:quiet;
            if(DateTime.UtcNow>=messageUntil)Set(feedback,"Otomatik dolum yok. Bilgisayar kapalıyken de yalnızca kapta kalanlar kullanılabilir.");
        }
    }
}
