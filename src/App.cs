using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Automation;
using System.Windows.Markup;
using System.IO;
using Microsoft.Win32;
using System.Linq;
using Path=System.IO.Path;
using Brush=System.Windows.Media.Brush;

[assembly:System.Reflection.AssemblyTitle("圣巢指针")]
[assembly:System.Reflection.AssemblyDescription("空洞骑士 × 丝之歌 · 桌面鼠标指针")]
[assembly:System.Reflection.AssemblyProduct("圣巢指针")]
[assembly:System.Reflection.AssemblyVersion("1.2.1.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.2.1.0")]

class Studio:Window {
    readonly Theme theme;
    readonly Settings settings=new Settings();
    readonly Canvas page=new Canvas{Width=996,Height=736};
    readonly Brush paper=B("#F9F7F2"),ink=B("#242731"),muted=B("#6E6D70"),line=B("#E4E1DB"),white=Brushes.White;
    readonly Brush[] tints={B("#DFE8F3"),B("#F8DEDB"),B("#F6E9C7"),B("#F1E1D2"),B("#DFEDEE"),B("#F7DDE3"),B("#FFE9CE")};
    readonly Brush[] accents={B("#3B5377"),B("#A9313C"),B("#79551C"),B("#814724"),B("#255461"),B("#922640"),B("#924817")};
    int hero,pose,chosen=48,live=-1,liveSize,frame;
    double dpi=1;
    readonly Border[] tabs=new Border[SetInfo.Id.Length],tiles=new Border[16],sizes=new Border[3];
    readonly Image[] pictures=new Image[16];
    readonly TextBlock[] titles=new TextBlock[SetInfo.Id.Length],subtitles=new TextBlock[SetInfo.Id.Length],sizeTexts=new TextBlock[3];
    readonly int[] options={32,48,64};
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(83)};
    Button restore,apply;
    Border scene;
    Image large;
    TextBlock caption,subtitle,status,number,sizeHint;
    readonly Button[] scaleButtons=new Button[3];
    static Brush B(string hex){var b=(Brush)new BrushConverter().ConvertFromString(hex);b.Freeze();return b;}
    static T Add<T>(Canvas parent,T c,double x,double y,double w,double h) where T:FrameworkElement {
        c.Width=w;c.Height=h;Canvas.SetLeft(c,x);Canvas.SetTop(c,y);parent.Children.Add(c);return c;
    }
    TextBlock Text(Canvas p,string text,double x,double y,double w,double h,double px,Brush brush,bool bold=false,bool center=false){
        var t=new TextBlock{Text=text,FontSize=px,Foreground=brush,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,
            TextAlignment=center?TextAlignment.Center:TextAlignment.Left,VerticalAlignment=VerticalAlignment.Center,
            IsHitTestVisible=false};
        Add(p,new Border{Child=t,IsHitTestVisible=false},x,y,w,h);return t;
    }
    Border Round(Canvas p,double x,double y,double w,double h,Brush bg,Brush stroke,double r,double thickness=1){
        return Add(p,new Border{CornerRadius=new CornerRadius(r),Background=bg,BorderBrush=stroke,BorderThickness=new Thickness(thickness)},x,y,w,h);
    }
    Image Pic(Canvas p,int k,int i,double x,double y,double n){
        var im=Add(p,new Image{Source=theme.Art(k,i),IsHitTestVisible=false},x,y,n,n);
        RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.HighQuality);return im;
    }
    readonly ControlTemplate template=(ControlTemplate)XamlReader.Parse(
       "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='Transparent'><ContentPresenter/></Border></ControlTemplate>");
    Button Hit(Canvas p,string name,double x,double y,double w,double h,Action click,Border feedback=null){
        var b=Add(p,new Button{Template=template,Cursor=Cursors.Hand,Focusable=true,Background=Brushes.Transparent},x,y,w,h);
        AutomationProperties.SetName(b,name);b.Click+=(s,e)=>click();
        if(feedback!=null){
            b.MouseEnter+=(s,e)=>feedback.Opacity=.83;
            b.MouseLeave+=(s,e)=>feedback.Opacity=1;
            b.IsEnabledChanged+=(s,e)=>feedback.Opacity=b.IsEnabled?1:.42;
        }
        return b;
    }
    Button ActionButton(string title,int x,int y,int w,int h,Brush bg,Brush fg,Action callback){
        var box=Round(page,x,y,w,h,bg,bg==white?line:bg,11);
        var label=Text(page,title,x,y-1,w,h,h>40?16:13,fg,true,true);
        var b=Hit(page,title,x,y,w,h,callback,box);
        b.IsEnabledChanged+=(s,e)=>label.Opacity=b.IsEnabled?1:.45;
        return b;
    }
    public Studio(Theme data){
        theme=data;Title="圣巢指针  ·  空洞骑士 × 丝之歌   v1.2.1";Background=paper;
        FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");WindowStartupLocation=WindowStartupLocation.CenterScreen;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
        var area=SystemParameters.WorkArea;
        Width=Math.Min(1012,area.Width*.94);Height=Math.Min(777,area.Height*.94);
        MinWidth=Math.Min(Width,700);MinHeight=Math.Min(Height,550);
        Content=new Viewbox{Child=page,Stretch=Stretch.Uniform};
        page.Background=paper;
        live=settings.Current(out liveSize);
        if(live>=0){hero=live;if(options.Contains(liveSize))chosen=liveSize;}
        Header();Characters();Board();Side();
        SelectHero(hero);
        SourceInitialized+=(s,e)=>{var source=System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);if(source!=null && source.CompositionTarget!=null)dpi=source.CompositionTarget.TransformToDevice.M11;UpdateCursors();};
        timer.Tick+=(s,e)=>{
            frame=(frame+1)%12;
            pictures[2].Source=theme.Art(hero,2,frame);
            if(pose==2)large.Source=pictures[2].Source;
        };
        IsVisibleChanged+=(s,e)=>timer.IsEnabled=IsVisible;
        var monitor=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
        monitor.Tick+=(s,e)=>CheckDesktopSize();
        Loaded+=(s,e)=>{if(IsVisible){CheckDesktopSize();monitor.Start();}};
        Closed+=(s,e)=>{monitor.Stop();timer.Stop();};
    }
    int previousWidth;
    void CheckDesktopSize(){
        try{
            int size;
            int active=settings.Current(out size);
            if(active!=live||size!=liveSize){
                live=active;
                liveSize=size;
                previousWidth=0;
                UpdateStatus();
            }
            if(live<0)return;
            int width=NativeCursor.ArrowWidth();
            // Ignore transient cursor changes while another application has control.
            if(width==previousWidth && settings.RepairSize(live,liveSize,width)){
                previousWidth=0;
                UpdateStatus();
            }else previousWidth=width;
        }catch(Exception ex){
            if(!(ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.ComponentModel.Win32Exception || ex is System.Xml.XmlException ||
                ex is InvalidDataException || ex is System.Security.SecurityException))throw;
            previousWidth=0;
            apply.IsEnabled=true;
            status.Text="无法自动恢复大小，请重新应用指针";
        }
    }
    void Header(){
        Pic(page,0,0,24,15,47);
        Text(page,"圣巢指针",80,13,175,46,28,ink,true);
        Text(page,"空洞骑士  ×  丝之歌",216,21,270,33,14,muted);
        ActionButton("导出指针包",727,22,109,36,white,ink,Export);
        restore=ActionButton("恢复原指针",846,22,120,36,white,ink,()=>Change(-1));
    }
    void Characters(){
        for(int k=0;k<SetInfo.Id.Length;k++){
            int j=k,x=30+135*k;
            tabs[k]=Round(page,x,82,126,83,white,line,16);
            Pic(page,k,11,x+4,98,48);
            titles[k]=Text(page,SetInfo.Name[k],x+52,99,73,30,16,ink,true);
            subtitles[k]=Text(page,SetInfo.Id[k].ToUpperInvariant(),x+53,128,72,22,10,muted,true);
            var b=Hit(page,SetInfo.Name[k],x,82,126,83,()=>SelectHero(j),tabs[k]);
            b.MouseEnter+=(s,e)=>tabs[j].BorderBrush=accents[j];
            b.MouseLeave+=(s,e)=>tabs[j].BorderBrush=hero==j?accents[j]:line;
        }
    }
    readonly Button[] trials=new Button[16];
    void Board(){
        Text(page,"指针状态",31,182,130,35,19,ink,true);
        Text(page,"把鼠标移到任意格子，试试不同姿势",176,183,429,34,13,muted,false,false).TextAlignment=TextAlignment.Right;
        for(int i=0;i<16;i++){
            int j=i,x=30+i%4*146,y=229+i/4*121;
            tiles[i]=Round(page,x,y,137,112,white,line,12);
            pictures[i]=Pic(page,hero,i,x+31,y+5,75);
            Text(page,SetInfo.Label[i],x,y+79,137,25,13,ink,true,true);
            var b=trials[i]=Hit(page,SetInfo.Label[i],x,y,137,112,()=>ShowPose(j));
            b.MouseEnter+=(s,e)=>ShowPose(j);
            b.GotKeyboardFocus+=(s,e)=>ShowPose(j);
        }
    }
    void Side(){
        int x=628,w=338;
        Round(page,x,187,w,517,white,line,19);
        scene=Round(page,x+12,199,w-24,286,tints[hero],Brushes.Transparent,13);
        for(int i=0;i<2;i++){
            double d=180+i*24;
            Add(page,new Ellipse{Stroke=B("#99FFFFFF"),StrokeThickness=1.2,IsHitTestVisible=false},797-d/2,311-d/2,d,d);
        }
        number=Text(page,"",x+29,211,96,24,12,ink,true);
        foreach(var pt in new[]{new Point(693,352),new Point(877,258),new Point(899,385),new Point(684,283)}){
            Text(page,"✦",pt.X,pt.Y,24,24,pt.X>880?19:14,white,true,true).FontFamily=new FontFamily("Segoe UI Symbol");
        }
        large=Pic(page,hero,0,701,215,192);
        caption=Text(page,"",x,417,w,33,20,ink,true,true);
        subtitle=Text(page,"",x,449,w,23,13,ink,false,true);
        Text(page,"指针大小",x+22,499,160,28,15,ink,true);
        sizeHint=Text(page,"",x+112,499,203,28,12,muted);
        sizeHint.TextAlignment=TextAlignment.Right;
        string[] labels={"小","中","大"};
        for(int z=0;z<3;z++){
            int j=z,xx=x+22+100*z;
            sizes[z]=Round(page,xx,538,94,37,paper,line,9);
            sizeTexts[z]=Text(page,labels[z],xx,537,94,37,14,ink,true,true);
            scaleButtons[z]=Hit(page,labels[z],xx,538,94,37,()=>ChooseSize(options[j]),sizes[z]);
        }
        apply=ActionButton("应用到桌面",x+22,593,294,51,ink,white,()=>Change(hero));
        status=Text(page,"",x+5,652,w-10,32,12,muted,false,true);
    }
    void ShowPose(int id){
        pose=id;
        for(int i=0;i<16;i++){
            tiles[i].Background=i==pose?tints[hero]:white;
            tiles[i].BorderBrush=i==pose?accents[hero]:line;
            tiles[i].BorderThickness=new Thickness(i==pose?1.8:1);
        }
        large.Source=pictures[pose].Source;
        SetTrialCursor();
        caption.Text=SetInfo.Pose[hero][pose];
        number.Text=(pose+1).ToString("00")+"  /  16";
        subtitle.Text=SetInfo.Name[hero]+"  ·  "+SetInfo.Label[pose];
        subtitle.Foreground=number.Foreground=accents[hero];
    }
    void SelectHero(int k){
        hero=k;
        for(int i=0;i<SetInfo.Id.Length;i++){
            tabs[i].BorderBrush=i==hero?accents[i]:line;
            tabs[i].BorderThickness=new Thickness(i==hero?2:1);
            tabs[i].Background=i==hero?tints[i]:white;
            titles[i].Foreground=i==hero?accents[i]:ink;
            subtitles[i].Foreground=i==hero?accents[i]:muted;
        }
        for(int i=0;i<16;i++)pictures[i].Source=theme.Art(hero,i);
        scene.Background=tints[hero];
        ShowPose(pose);UpdateCursors();UpdateStatus();
    }
    void ChooseSize(int size){
        chosen=size;
        live=settings.Current(out liveSize);
        UpdateCursors();
        UpdateStatus();
        if(live==hero)Change(hero);
    }
    void SetTrialCursor(){
        if(scene==null||trials[pose]==null)return;
        scene.Cursor=trials[pose].Cursor;
        foreach(var btn in scaleButtons)if(btn!=null)btn.Cursor=scene.Cursor;
        Mouse.UpdateCursor();
    }
    void UpdateCursors(){
        // The pack contains a 2/3, 5/6 or full-size drawing within its transparent square.
        double art=chosen==32?2.0/3:chosen==48?5.0/6:1.0;
        double visible=chosen*art;
        int px=Math.Max(20,Math.Min(256,(int)Math.Round(visible*dpi)));
        double side=visible*3;
        large.RenderTransformOrigin=new Point(.5,.5);
        large.RenderTransform=new ScaleTransform(side/192,side/192);
        for(int i=0;i<16;i++){
            trials[i].Cursor=theme.Get(hero,i,px);
            double tile=chosen==32?39:chosen==48?58:76;
            pictures[i].RenderTransformOrigin=new Point(.5,.5);
            pictures[i].RenderTransform=new ScaleTransform(tile/75,tile/75);
        }
        SetTrialCursor();
        for(int i=0;i<3;i++){
            sizes[i].Background=options[i]==chosen?tints[hero]:white;
            sizes[i].BorderBrush=options[i]==chosen?accents[hero]:line;
            sizeTexts[i].Foreground=options[i]==chosen?accents[hero]:muted;
        }
    }
    void UpdateStatus(){
        restore.IsEnabled=settings.CanRestore;
        apply.IsEnabled=live!=hero||chosen!=liveSize||!settings.SizeMatches(chosen);
        sizeHint.Text=live==hero?"点击大小立即更新桌面":"点击大小预览，应用后生效";
        sizeHint.Foreground=accents[hero];
        status.Text=apply.IsEnabled?"点击应用会更换并备份系统指针和大小":"桌面正在使用  ·  "+SetInfo.Name[live]+"  ·  "+(liveSize==32?"小":liveSize==48?"中":"大");
    }
    void Change(int k){
        try{
            settings.Change(theme,k,chosen);
            live=settings.Current(out liveSize);UpdateStatus();
            if(k<0)status.Text="已恢复到应用前的指针设置";
        }catch(UnauthorizedAccessException){MessageBox.Show(this,"Windows 限制了此程序更改当前账户的指针。可先点“导出指针包”，解压后在鼠标属性中选择指针文件。请保留现有的系统防护设置。","未获写入权限",MessageBoxButton.OK,MessageBoxImage.Information);}
        catch(System.Security.SecurityException){MessageBox.Show(this,"请使用安装包安装后从开始菜单启动。当前环境不允许写入指针设置。","未获写入权限");}
        catch(Exception e){MessageBox.Show(this,e.Message,"未能更换指针",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void Export(){
        var file=new SaveFileDialog{FileName="圣巢指针-七套原生指针.zip",Filter="ZIP 文件|*.zip"};
        if(file.ShowDialog(this)==true)try{
            using(var data=Theme.Pack(chosen))using(var output=File.Create(file.FileName))data.CopyTo(output);
            status.Text="已按所选大小导出七套指针，共 112 个文件";
        }catch(Exception e){MessageBox.Show(this,e.Message,"导出失败");}
    }
    void Snapshot(string suffix=""){
        page.Measure(new Size(996,736));page.Arrange(new Rect(0,0,996,736));page.UpdateLayout();
        var capture=new RenderTargetBitmap(996,736,96,96,PixelFormats.Pbgra32);
        capture.Render(page);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(capture));
        using(var f=File.Create("build/preview-"+hero+suffix+".png"))png.Save(f);
    }
    [STAThread]public static int Main(string[] args){
        if(args.Length==1&&args[0]=="--restore-on-uninstall"){
            try{new Settings().Uninstall();return 0;}catch{return 1;}
        }
        bool qa=args.Contains("--preview");
        try{
            using(var data=new Theme()){
                var app=new Application();var view=new Studio(data);
                if(qa){
                    new System.Windows.Interop.WindowInteropHelper(view).EnsureHandle();
                    foreach(int z in view.options){
                        view.chosen=z;view.UpdateCursors();view.UpdateStatus();view.Snapshot("-"+z);
                    }
                    for(int i=0;i<SetInfo.Id.Length;i++){
                        view.SelectHero(i);
                        for(int j=0;j<16;j++)view.trials[j].RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseEnterEvent});
                        if(view.pose!=15)throw new Exception("Hover failed");view.ShowPose(new[]{0,11,12,11,0,9,2}[i]);view.Snapshot();
                    }
                }else app.Run(view);
            }
            return 0;
        }catch(Exception e){
            if(qa)File.WriteAllText("build/error.txt",e.ToString());
            else MessageBox.Show(e.Message,"圣巢指针",MessageBoxButton.OK,MessageBoxImage.Error);
            return 1;
        }
    }
}
