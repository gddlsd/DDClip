using System;
using A=System.Windows.Media.Animation;

using NAudio.CoreAudioApi;
using K=System.Windows.Input;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using F=System.Windows.Forms;
using D=System.Drawing;
using R=Microsoft.Win32.Registry;
class DD:Window,F.IWin32Window{
IntPtr F.IWin32Window.Handle{get{return new WindowInteropHelper(this).EnsureHandle();}}
[DllImport("user32")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
[DllImport("user32")]static extern bool UnregisterHotKey(IntPtr h,int id);
[DllImport("user32")]static extern IntPtr GetForegroundWindow();
[DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
[DllImport("user32")]static extern bool GetWindowRect(IntPtr h,out Box b);
[DllImport("user32")]static extern bool SetWindowDisplayAffinity(IntPtr h,uint mode);
struct Box{public int l,t,r,b;}
static string home=AppDomain.CurrentDomain.BaseDirectory,root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"DDClip"),cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DDClip"),cfg=cache+"\\settings";
const int OpenKey=4;
static string[] prefs={"#AE96FF","60","F8","F9","False","True","True","False"};
static void LoadShortcuts(){
if(File.Exists(cfg)){var a=File.ReadAllLines(cfg);if(a.Length==prefs.Length)prefs=a;}
// Older versions stored an unused boolean in slot 4.
bool legacy;
if(string.IsNullOrWhiteSpace(prefs[OpenKey])||bool.TryParse(prefs[OpenKey],out legacy)||prefs[OpenKey]==prefs[2]||prefs[OpenKey]==prefs[3])
prefs[OpenKey]=new[]{"Ctrl+Shift+F8","Ctrl+Shift+F9","Ctrl+Shift+F10"}.First(x=>x!=prefs[2]&&x!=prefs[3]);
}
static System.Threading.Mutex mutex;
[STAThread]static void Main(string[] args){
bool first;mutex=new Mutex(true,"Local\\DDClip_Main",out first);if(!first){MessageBox.Show(L("DDClip уже запущен. Открой его из трея.","DDClip is already running. Open it from the tray."),"DDClip");return;}
try{Directory.CreateDirectory(cache); Directory.CreateDirectory(root);
LoadShortcuts();
var app=new Application();
if(((K.Keyboard.Modifiers&K.ModifierKeys.Shift)!=0||args.Contains("/reset-ui"))&&!args.Contains("/tray")){
string file=Path.Combine(cache,"style9.txt");
if(File.Exists(file)&&MessageBox.Show("Запустить DDClip со стандартным оформлением? Старые настройки интерфейса сохранятся в резервной копии. Клипы и настройки записи останутся на месте.\n\nRestore default appearance and back up the previous settings?","DDClip",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
var old=File.ReadAllLines(file);File.Copy(file,file+"."+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".bak");
var reset=new[]{"#101011","#1E1E1F","#323233","#F3F0ED","#B6B4B2","#C9827C","#150F0E","False","True","85","70","95","","","","100","100"};
foreach(int k in new[]{7,8,9,16})if(old.Length>k)reset[k]=old[k];
File.WriteAllLines(file,reset);}}
var w=new DD();w.Show();if(args.Contains("/tray")){w.Hide();}app.Run();}
catch(Exception e){Diagnostic("UI",e);MessageBox.Show(e.ToString(),"DDClip");}}
System.Threading.Timer monitorUI;
long uiBeat;volatile string uiStep="idle";
void MonitorUI(){
Interlocked.Exchange(ref uiBeat,Stopwatch.GetTimestamp());
monitorUI=new System.Threading.Timer(delegate(object ignored){
long beat=Interlocked.Read(ref uiBeat);
if(beat==0||Stopwatch.GetTimestamp()-beat<5*Stopwatch.Frequency)return;
if(Interlocked.CompareExchange(ref uiBeat,0,beat)==beat)Diagnostic("UI >5s: "+uiStep,null);
},null,2000,2000);}
static void Diagnostic(string context,Exception e){try{File.AppendAllText(Path.Combine(cache,"ui.log"),DateTime.Now.ToString("s")+" "+context+" "+e+Environment.NewLine);}catch{}}
SolidColorBrush accent=new SolidColorBrush(),white=C("#F5F5FA"),muted=C("#AAABBC"),surface=C("#1B1C24");
static SolidColorBrush C(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
TextBlock T(string s,double size,Brush color,bool bold=false){return new TextBlock{Text=s,FontSize=size,Foreground=color,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,3,5,3)};}
StackPanel Row(Panel p){var row=new StackPanel{Orientation=Orientation.Horizontal};p.Children.Add(row);return row;}
StackPanel Card(Panel p,double width){var q=new StackPanel();p.Children.Add(new Border{Background=surface,CornerRadius=new CornerRadius(0),Padding=new Thickness(16),Width=width,Child=q,Margin=new Thickness(5,8,5,8)});return q;}
Button B(Panel p,string s,Action click,bool main=false){
var b=new Button{Content=s,Foreground=main?ink:white,Background=main?accent:controlsColor,Padding=new Thickness(15,10,15,10),FontSize=15,FontWeight=FontWeights.Normal,Margin=new Thickness(4),Cursor=System.Windows.Input.Cursors.Hand};
var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(0));frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));frame.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
var fitText=new FrameworkElementFactory(typeof(Viewbox));fitText.SetValue(Viewbox.StretchDirectionProperty,StretchDirection.DownOnly);fitText.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);fitText.AppendChild(content);frame.AppendChild(fitText);b.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};b.MouseEnter+=delegate{Hover(b,.79);};b.MouseLeave+=delegate{Hover(b,1);};b.Click+=delegate{click();};p.Children.Add(b);return b;}
CheckBox Check(Panel p,string label,int i){var c=new CheckBox{Content=label,Foreground=white,Margin=new Thickness(7,7,9,7),IsChecked=prefs[i]=="True",FontSize=14};p.Children.Add(c);c.Click+=delegate{prefs[i]=c.IsChecked.ToString();Save();};return c;}
void Save(){File.WriteAllLines(cfg,prefs);}
TextBlock state,stats,note;Button record,clip;CheckBox mic,sound;WrapPanel gallery;Window overlay;IntPtr handle;F.NotifyIcon tray;int jobs;bool busy{get{return jobs>0;}set{jobs+=value?1:-1;}}bool quit,manual;DateTime retry;DateTime started,toast;string game="",folder="",title="";int seconds;DispatcherTimer timer=new DispatcherTimer();
[DllImport("dxgi.dll")]static extern int CreateDXGIFactory(ref Guid id,out IntPtr factory);
[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct DisplayInfo{[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public Box rect;public int attached,rotation;public IntPtr monitor;}
delegate int Enumerate(IntPtr obj,uint index,out IntPtr next);
delegate int Describe(IntPtr obj,out DisplayInfo info);
static Delegate Method(IntPtr obj,Type t){return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),7*IntPtr.Size),t);}
static Dictionary<int,Box> bounds=new Dictionary<int,Box>();bool fallback;static Dictionary<int,string> Screens(){
var names=new Dictionary<int,string>();IntPtr factory=IntPtr.Zero,adapter=IntPtr.Zero;
try{Guid id=new Guid("7b7166ec-21c7-44ae-b21a-c9ae321ae369");
Marshal.ThrowExceptionForHR(CreateDXGIFactory(ref id,out factory));
Marshal.ThrowExceptionForHR(((Enumerate)Method(factory,typeof(Enumerate)))(factory,0,out adapter));
for(uint n=0;n<32;n++){IntPtr output;if(((Enumerate)Method(adapter,typeof(Enumerate)))(adapter,n,out output)!=0)break;
try{DisplayInfo info;if(((Describe)Method(output,typeof(Describe)))(output,out info)==0&&info.attached!=0){bounds[(int)n]=info.rect;
names[(int)n]=L("Экран ","Display ")+info.name.Replace(@"\\.\DISPLAY","")+"   ·   "+(info.rect.r-info.rect.l)+" × "+(info.rect.b-info.rect.t)+(info.rect.l==0&&info.rect.t==0?L("   (основной)","   (primary)"):"");}}finally{Marshal.Release(output);}}}
catch{}finally{if(adapter!=IntPtr.Zero)Marshal.Release(adapter);if(factory!=IntPtr.Zero)Marshal.Release(factory);}
if(names.Count==0)names[0]=L("Экран 1","Display 1");return names;}
int videoHeight;
static readonly int[] resolutions={0,480,720,1080,1440,2160};
string FrameSize(string separator){
Box b;if(!bounds.TryGetValue(screen,out b))return "";
int width=b.r-b.l,height=b.b-b.t;
if(width<=0||height<=0)return "";
if(videoHeight>0&&videoHeight<height){
width=Math.Max(2,2*(int)Math.Round(width*(double)videoHeight/(2*height)));
height=videoHeight;
}
return width+separator+height;
}
string ResizeFilter(){
Box b;if(videoHeight==0||!bounds.TryGetValue(screen,out b)||videoHeight>=b.b-b.t||b.r<=b.l)return "";
return " -vf "+Q((fallback?"":"hwdownload,format=bgra,")+"scale="+FrameSize(":")+":flags=bicubic,format=nv12,setsar=1");
}
int screen=0,fps=60,rate=25,progress=0,lastSaved=-1;Stopwatch heartbeat=new Stopwatch();
string options=cache+"\\capture.txt";StackPanel videoOptions;TextBlock location,summary;
void StoreOptions(){File.WriteAllLines(options,new[]{root,screen.ToString(),fps.ToString(),rate.ToString(),videoHeight.ToString()});}
void Options(Panel page){
var displays=Screens();var rates=new[]{10,15,25,40,60,80,100};var frames=new[]{24,30,50,60,90,120,144};
if(File.Exists(options))try{var a=File.ReadAllLines(options);if(Directory.Exists(a[0]))root=a[0];screen=int.Parse(a[1]);fps=int.Parse(a[2]);rate=int.Parse(a[3]);if(a.Length<5||!int.TryParse(a[4],out videoHeight)||!resolutions.Contains(videoHeight))videoHeight=0;}catch{}
if(!displays.ContainsKey(screen))screen=displays.Keys.First();if(!frames.Contains(fps))fps=60;if(!rates.Contains(rate))rate=25;
videoOptions=Card(page,934);var line=Row(videoOptions);
line.Children.Add(T(L("Экран","Display"),14,muted));var monitor=new ComboBox{Width=305,Margin=new Thickness(5),ItemsSource=displays.Values,SelectedItem=displays[screen],Padding=new Thickness(5)};line.Children.Add(monitor);
line.Children.Add(T(L("Кадров/с","FPS"),14,muted));var frequency=new ComboBox{Width=85,Margin=new Thickness(5),ItemsSource=frames,SelectedItem=fps,Padding=new Thickness(5)};line.Children.Add(frequency);
line.Children.Add(T(L("Битрейт","Bitrate"),14,muted));var quality=new ComboBox{Width=210,Margin=new Thickness(5),ItemsSource=rates.Select(x=>x+L(" Мбит/с"," Mbps")+(x==10?L(" · экономное"," · economy"):x==25?L(" · стандарт"," · standard"):x==60?L(" · высокое"," · high"):x==100?L(" · максимум"," · maximum"):"")),SelectedIndex=Array.IndexOf(rates,rate),Padding=new Thickness(5)};line.Children.Add(quality);
var pathRow=Row(videoOptions);
pathRow.Children.Add(T(L("Разрешение","Resolution"),14,muted));
var resolution=new ComboBox{Width=146,Margin=new Thickness(5),Padding=new Thickness(5),ItemsSource=resolutions.Select(h=>h==0?L("Исходное","Original"):h+"p"),SelectedIndex=Array.IndexOf(resolutions,videoHeight)};
resolution.ToolTip=L("Высота кадра без увеличения. Пропорции экрана сохраняются.","Maximum height without upscaling. Keeps the display aspect ratio.");
pathRow.Children.Add(resolution);
var dimensions=T("",14,muted);dimensions.Width=115;pathRow.Children.Add(dimensions);
Action describe=()=>{dimensions.Text=FrameSize(" × ");summary.Text="NVENC  ·  H.264  ·  "+FrameSize("×")+"  ·  "+fps+" FPS   ·   "+rate+L(" Мбит/с"," Mbps");};describe();
SelectionChangedEventHandler change=delegate{screen=displays.Keys.ElementAt(monitor.SelectedIndex);fps=(int)frequency.SelectedItem;rate=rates[quality.SelectedIndex];videoHeight=resolutions[resolution.SelectedIndex];describe();StoreOptions();Restart();};
monitor.SelectionChanged+=change;frequency.SelectionChanged+=change;quality.SelectionChanged+=change;
resolution.SelectionChanged+=change;B(pathRow,L("Выбрать папку","Choose folder"),()=>{using(var dialog=new F.FolderBrowserDialog{Description=L("Куда сохранять клипы и записи DDClip","Choose where to save DDClip videos"),SelectedPath=root}){if(dialog.ShowDialog(this)!=F.DialogResult.OK)return;
try{string test=Path.Combine(dialog.SelectedPath,Guid.NewGuid().ToString("N")+".tmp");using(File.Create(test)){}File.Delete(test);root=dialog.SelectedPath;location.Text=root;location.ToolTip=root;StoreOptions();ResetFilters();Refresh();}catch(Exception e){note.Text=e.Message;}}});
location=T(root,14,white);location.MaxWidth=310;location.TextTrimming=TextTrimming.CharacterEllipsis;location.ToolTip=root;pathRow.Children.Add(location);}
static IEnumerable<FileInfo> Library(string root){
var dirs=new List<string>{root};try{dirs.AddRange(Directory.GetDirectories(root));}catch{}
foreach(var dir in dirs){FileInfo[] list;try{list=new DirectoryInfo(dir).GetFiles("*.mp4");}catch{continue;}foreach(var f in list)if(f.Extension.Equals(".mp4",StringComparison.OrdinalIgnoreCase))yield return f;}}
static double Free(string root){try{return new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace/1073741824d;}catch{return 0;}}
[DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
[DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle(IntPtr h,int index);
[DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr h,int index,int style);
IntPtr hud;
int offset,available;
bool showInClips=File.Exists(Path.Combine(cache,"show-hud"));
void HudVisibility(){if(hud!=IntPtr.Zero)SetWindowDisplayAffinity(hud,showInClips?0u:17u);}
DateTime freshUntil,problemUntil;
int anchor;
readonly string anchorFile=Path.Combine(cache,"overlay-position.txt");
string[] positions{get{return new[]{L("Слева вверху","Top left"),L("Сверху по центру","Top center"),L("Справа вверху","Top right"),L("Слева по центру","Middle left"),L("В центре","Center"),L("Справа по центру","Middle right"),L("Слева внизу","Bottom left"),L("Снизу по центру","Bottom center"),L("Справа внизу","Bottom right")};}}
Button[] spots=new Button[9];TextBlock positionLabel;
void PositionPicker(Panel p){
if(!File.Exists(anchorFile)||!int.TryParse(File.ReadAllText(anchorFile),out anchor)||anchor<0||anchor>8)anchor=0;
var strip=Row(p);strip.Margin=new Thickness(5,9,0,0);
var map=new System.Windows.Controls.Primitives.UniformGrid{Rows=3,Columns=3};
strip.Children.Add(new Border{Width=132,Height=78,CornerRadius=new CornerRadius(0),Background=canvas,BorderBrush=controlsColor,BorderThickness=new Thickness(1),Padding=new Thickness(4),Child=map});
var caption=new StackPanel{Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center};
strip.Children.Add(caption);caption.Children.Add(T(L("Оверлей","Overlay"),14,white,true));positionLabel=T("",13,muted);caption.Children.Add(positionLabel);
for(int i=0;i<9;i++){
int k=i;var button=B(map,"",delegate{anchor=k;File.WriteAllText(anchorFile,anchor.ToString());MarkPosition();if(hud!=IntPtr.Zero)Pin();});
button.ToolTip=positions[k];System.Windows.Automation.AutomationProperties.SetName(button,positions[k]);
button.Margin=new Thickness(2);button.Padding=new Thickness(0);button.FontSize=10;spots[k]=button;}
MarkPosition();}
void MarkPosition(){positionLabel.Text=positions[anchor];for(int i=0;i<9;i++){spots[i].Background=i==anchor?accent:controlsColor;spots[i].Content=i==anchor?"●":"";spots[i].Foreground=ink;}}
static int AlignEdge(int start,int end,int extent,int side){
int room=Math.Max(0,end-start-extent);int pad=Math.Min(18,room/2);return start+(side==0?pad:side==1?room/2:room-pad);}
void Pin(){if(!showHud)return;
if(!overlay.IsVisible)overlay.Show();
Box box,win;
if(!bounds.TryGetValue(screen,out box)){var rect=F.Screen.PrimaryScreen.Bounds;box=new Box{l=rect.Left,t=rect.Top,r=rect.Right,b=rect.Bottom};}
overlay.UpdateLayout();
if(!GetWindowRect(hud,out win))return;
int x=AlignEdge(box.l,box.r,win.r-win.l,anchor%3),y=AlignEdge(box.t,box.b,win.b-win.t,anchor/3);
SetWindowPos(hud,new IntPtr(-1),x,y,0,0,0x0011|0x0040|0x0200);}

static bool enUI;
static string L(string ru,string en){return enUI?en:ru;}
[DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
static void Square(Window w){int v=1;DwmSetWindowAttribute(new WindowInteropHelper(w).Handle,33,ref v,4);v=1;DwmSetWindowAttribute(new WindowInteropHelper(w).Handle,20,ref v,4);}
string themeFile=cache+"\\style9.txt",wall="",fontLatin="",fontRus="";
int opacity=85,shade=70,panels=95;
bool showHud=true;
SolidColorBrush canvas=C("#0D0D0E"),controlsColor=C("#343435"),veil=C("#000000"),ink=C("#100D0D");
SolidColorBrush[] colors;
string[] initial={"#101011","#1E1E1F","#323233","#F3F0ED","#B6B4B2","#C9827C","#150F0E"};
void Palette(string[] values){if(values.Length<colors.Length)return;var parsed=values.Take(colors.Length).Select(v=>C(v).Color).ToArray();for(int i=0;i<colors.Length;i++)colors[i].Color=parsed[i];}
void SaveUI(){
try{
string tmp=themeFile+".new";File.WriteAllLines(tmp,colors.Select(c=>c.Color.ToString()).Concat(new[]{enUI.ToString(),showHud.ToString(),opacity.ToString(),shade.ToString(),panels.ToString(),wall,fontLatin,fontRus,textScale.ToString(),toneVolume.ToString()}));if(File.Exists(themeFile))File.Replace(tmp,themeFile,null);else File.Move(tmp,themeFile);}catch(Exception ex){if(note!=null)note.Text=ex.Message;}}
void LoadUI(){
colors=new[]{canvas,surface,controlsColor,white,muted,accent,ink};Palette(initial);
try{var a=File.ReadAllLines(themeFile);if(a.Length<15)throw new InvalidDataException();Palette(a);enUI=bool.Parse(a[7]);showHud=bool.Parse(a[8]);opacity=int.Parse(a[9]);shade=int.Parse(a[10]);panels=int.Parse(a[11]);wall=a[12];fontLatin=a[13];fontRus=a[14];if(a.Length>15)textScale=Math.Min(110,Math.Max(90,int.Parse(a[15])));if(a.Length>16)toneVolume=Math.Max(0,Math.Min(100,int.Parse(a[16])));opacity=Math.Max(0,Math.Min(100,opacity));shade=Math.Max(0,Math.Min(100,shade));panels=Math.Max(0,Math.Min(100,panels));}catch{Palette(initial);opacity=85;shade=70;panels=95;wall=fontLatin=fontRus="";}
SetFont();}
string Family(string file){try{if(File.Exists(file)){var f=new GlyphTypeface(new Uri(file));return new Uri(file).AbsoluteUri+"#"+f.FamilyNames.Values.First()+", ";}}catch{}return "";}
readonly string[] faces={"Erin Mono","IBM Plex Mono","Play","Russo One","Montserrat Alternates","Cousine","Kurale","Underdog"};
readonly string[] fontFiles={"erin-mono.ttf","Fonts/IBMPlexMono.ttf","Fonts/Play.ttf","Fonts/RussoOne.ttf","Fonts/MontserratAlternates.ttf","Fonts/Cousine.ttf","Kurale-Regular.ttf","Fonts/Underdog.ttf"};
Button[] fontChoices;TextBlock faceName;int textScale=100;
int FaceIndex(string value){return string.IsNullOrEmpty(value)?0:Array.IndexOf(faces,value);}
string Target(string value){
int i=FaceIndex(value);return i>=0?new Uri(new Uri(home),fontFiles[i]).AbsoluteUri+"#"+faces[i]+", ":Family(value);}
string DisplayFace(string value){int i=FaceIndex(value);return i>=0?faces[i]:Path.GetFileNameWithoutExtension(value);}
void SetFont(){
var family=new FontFamily();var backup=Target("")+Target("Kurale")+"Segoe UI";
family.FamilyMaps.Add(new FontFamilyMap{Unicode="2190-2BFF",Target="Segoe UI Symbol, Segoe UI"});
family.FamilyMaps.Add(new FontFamilyMap{Unicode="0400-052F",Scale=textScale/100d,Target=Target(fontRus)+backup});
family.FamilyMaps.Add(new FontFamilyMap{Unicode="0000-10FFFF",Scale=textScale/100d,Target=Target(fontLatin)+backup});
FontFamily=family;
foreach(Window child in OwnedWindows)child.FontFamily=family;
TrayFont();
if(faceName!=null){
faceName.Text=fontLatin==fontRus?DisplayFace(fontLatin):DisplayFace(fontRus)+" / "+DisplayFace(fontLatin);
faceName.ToolTip=faceName.Text;
for(int i=0;i<faces.Length;i++){
bool on=FaceIndex(fontLatin)==i&&FaceIndex(fontRus)==i;
fontChoices[i].Background=on?accent:controlsColor;fontChoices[i].Foreground=on?ink:white;}}
}
void FontPage(Panel page){
var body=Row(page);var left=Card(body,475);var right=Card(body,449);
left.Children.Add(T(L("Шрифт приложения","App typeface"),22,white,true));
left.Children.Add(T(L("Выбери для всех разделов и плеера","Choose for all pages and the player"),14,muted));
var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Rows=4,Margin=new Thickness(0,12,0,9)};left.Children.Add(grid);
fontChoices=new Button[faces.Length];
for(int i=0;i<faces.Length;i++){int index=i;
var btn=B(grid,faces[i],delegate{fontLatin=fontRus=faces[index];SetFont();SaveUI();});
btn.FontFamily=new FontFamily(new Uri(home),Target(faces[i])+"Segoe UI");btn.FontSize=i==4?15:17;btn.Height=52;btn.Padding=new Thickness(3);
fontChoices[i]=btn;}
var sizes=Row(left);sizes.Children.Add(T(L("Размер","Scale"),14,muted));var zoom=new ComboBox{Width=94,Margin=new Thickness(5),ItemsSource=new[]{"90%","95%","100%","105%","110%"},SelectedIndex=(textScale-90)/5};
sizes.Children.Add(zoom);zoom.SelectionChanged+=delegate{if(zoom.SelectedIndex>=0){textScale=90+5*zoom.SelectedIndex;SetFont();SaveUI();}};
B(sizes,L("Сброс","Reset"),delegate{fontLatin=fontRus="";textScale=100;zoom.SelectedIndex=2;SetFont();SaveUI();});
right.Children.Add(T(L("Предпросмотр","Preview"),17,muted));
right.Children.Add(faceName=T("",23,accent,true));faceName.TextTrimming=TextTrimming.CharacterEllipsis;
var sample=new StackPanel{Margin=new Thickness(12)};
right.Children.Add(new Border{Background=canvas,Child=sample,Margin=new Thickness(4,9,4,12)});
sample.Children.Add(T("DDClip",30,white,true));sample.Children.Add(T("Съёмка экрана",19,white));sample.Children.Add(T("Replay   /   Alt + F10",16,white));sample.Children.Add(T("00:01:28    60 FPS    100%",15,muted));
right.Children.Add(T(L("Свой файл  ·  TTF / OTF","Custom file  ·  TTF / OTF"),15,muted));
var custom=Row(right);B(custom,L("Все","Both"),()=>PickFile(3));B(custom,L("Кириллица","Cyrillic"),()=>PickFile(2));B(custom,L("Латиница","Latin"),()=>PickFile(1));SetFont();}
BitmapImage logo;Image backdrop;
void Apply(){
Background=canvas;surface.Opacity=panels/100d;veil.Opacity=string.IsNullOrEmpty(wall)?0:shade/100d;
if(overlay!=null){overlay.Opacity=opacity/100d;Hud();}}
void LoadWallpaper(){
backdrop.Source=null;
if(File.Exists(wall))try{var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=2100;img.UriSource=new Uri(wall);img.EndInit();img.Freeze();backdrop.Source=img;}catch{wall="";}
else wall="";Apply();}
void PickFile(int type){
var d=new Microsoft.Win32.OpenFileDialog{Filter=type==0?"Image|*.png;*.jpg;*.jpeg;*.bmp":"Font|*.ttf;*.otf"};
if(d.ShowDialog(this)!=true)return;
if(type==0){wall=d.FileName;LoadWallpaper();}
else{if(Family(d.FileName)==""){MessageBox.Show(L("Не удалось открыть шрифт","Cannot open font"));return;}if(type!=2)fontLatin=d.FileName;if(type!=1)fontRus=d.FileName;SetFont();}
SaveUI();}
void Percent(Panel box,string title,int value,Action<int> change){
var r=Row(box);var l=T(title,15,white);l.Width=197;r.Children.Add(l);
var cb=new ComboBox{ItemsSource=Enumerable.Range(1,20).Select(i=>i*5+"%"),SelectedItem=value+"%",Width=88,Margin=new Thickness(5),Padding=new Thickness(5)};
cb.SelectionChanged+=delegate{change((cb.SelectedIndex+1)*5);Apply();SaveUI();};r.Children.Add(cb);}
StackPanel recent;StackPanel[] views;Button[] nav;
int current,clipPage;Button prev,next;TextBlock pageText;Border meter;StackPanel[] panes;Button[] sub;int section;
static A.DoubleAnimation Ease(double start,double end,int ms){
return new A.DoubleAnimation(start,end,TimeSpan.FromMilliseconds(ms)){EasingFunction=new A.CubicEase{EasingMode=A.EasingMode.EaseOut},FillBehavior=A.FillBehavior.Stop};}
static void Hover(Button b,double to){
double from=b.Opacity;b.Opacity=to;b.BeginAnimation(OpacityProperty,SystemParameters.ClientAreaAnimation?Ease(from,to,145):null);}
TranslateTransform mainMark,settingsMark;
StackPanel TabBar(Panel host,int width,out TranslateTransform mark){
var grid=new Grid();host.Children.Add(grid);
var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,3)};
grid.Children.Add(row);mark=new TranslateTransform();
grid.Children.Add(new Border{Background=accent,Height=2,Width=width,Margin=new Thickness(4,0,0,0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false,RenderTransform=mark});
return row;}
void Tint(Button button,DependencyProperty prop,SolidColorBrush target,bool motion){
var before=button.GetValue(prop) as SolidColorBrush;
if(!motion||before==null||before.Color==target.Color){button.SetValue(prop,target);return;}
var temp=new SolidColorBrush(target.Color);
var tween=new A.ColorAnimation(before.Color,target.Color,TimeSpan.FromMilliseconds(185)){EasingFunction=new A.QuadraticEase{EasingMode=A.EasingMode.EaseInOut}};
tween.Completed+=delegate{if(button.GetValue(prop)==temp)button.SetValue(prop,target);};
button.SetValue(prop,temp);temp.BeginAnimation(SolidColorBrush.ColorProperty,tween);}
void Activate(StackPanel[] pages,Button[] buttons,int id,int old=-1){
bool motion=old>=0&&old!=id&&IsVisible&&SystemParameters.ClientAreaAnimation;
double delta=id>old?1:-1;
var mark=pages==views?mainMark:settingsMark;
double from=mark.X,to=id*(buttons[id].Width+8);
mark.X=to;mark.BeginAnimation(TranslateTransform.XProperty,motion?Ease(from,to,260):null);
for(int i=0;i<pages.Length;i++){
var page=pages[i];bool active=i==id;
Tint(buttons[i],Control.BackgroundProperty,active?accent:controlsColor,motion);
Tint(buttons[i],Control.ForegroundProperty,active?ink:white,motion);
page.IsHitTestVisible=active;page.IsEnabled=active;
double alpha=page.Opacity;
page.BeginAnimation(OpacityProperty,null);
page.Opacity=1;page.RenderTransform=Transform.Identity;
if(!motion||(!active&&i!=old)){page.Visibility=active?Visibility.Visible:Visibility.Collapsed;continue;}
page.Visibility=Visibility.Visible;
var shift=new TranslateTransform();page.RenderTransform=shift;
shift.BeginAnimation(TranslateTransform.XProperty,active?Ease(delta*17,0,240):Ease(0,-delta*10,115));
var fade=active?Ease(0,1,230):Ease(alpha,0,115);
if(!active){fade.FillBehavior=A.FillBehavior.HoldEnd;fade.Completed+=delegate{if(page.RenderTransform==shift&&!page.IsHitTestVisible){page.Visibility=Visibility.Collapsed;page.BeginAnimation(OpacityProperty,null);}};}
page.BeginAnimation(OpacityProperty,fade);}}
void Navigate(int id){if(current==id)return;int old=current;current=id;Activate(views,nav,id,old);if(id!=2)Refresh();}
void Section(int id){if(section==id)return;int old=section;section=id;Activate(panes,sub,id,old);}
void OpenFolder(){try{Process.Start("explorer.exe",Q(current==1&&gameFolder!=""&&gameFolder!=new DirectoryInfo(root).Name?Path.Combine(root,gameFolder):root));}catch(Exception e){note.Text=e.Message;}}
void SetColor(int i,Color color){colors[i].Color=color;SaveUI();}
void Appearance(Panel p){
var r=Row(p);var a=Card(r,455);var b=Card(r,469);
a.Children.Add(T(L("Цвета интерфейса","Interface colors"),22,white,true));
var labels=enUI?new[]{"Background","Panels","Buttons","Text","Secondary text","Accent","Accent text"}:new[]{L("Фон","Background"),L("Панели","Panels"),L("Кнопки","Buttons"),L("Текст","Text"),L("Вторичный текст","Secondary text"),L("Акцент","Accent"),L("Текст на акценте","Accent text")};
for(int i=0;i<labels.Length;i++){int j=i;var line=Row(a);var swatch=B(line,"",delegate{
using(var d=new F.ColorDialog()){var c=colors[j].Color;d.FullOpen=true;d.Color=D.Color.FromArgb(c.R,c.G,c.B);if(d.ShowDialog(this)==F.DialogResult.OK){SetColor(j,Color.FromRgb(d.Color.R,d.Color.G,d.Color.B));}}});
swatch.Background=colors[i];swatch.Width=60;swatch.Height=25;swatch.ToolTip=labels[i];line.Children.Add(T(labels[i],16,white));}
var reset=Row(a);B(reset,L("Сбросить цвета","Reset colors"),delegate{Palette(initial);SaveUI();});B(reset,L("Светлая тема","Light theme"),delegate{Palette(new[]{"#DCDAD5","#F2F1EE","#D8D5D1","#1C1919","#565151","#9B4743","#FFFFFF"});SaveUI();});
b.Children.Add(T(L("Фоновое изображение","Background image"),22,white,true));var buttons=Row(b);
B(buttons,L("Выбрать файл","Choose file"),()=>PickFile(0));B(buttons,L("Убрать","Clear"),delegate{wall="";LoadWallpaper();SaveUI();});
Percent(b,L("Затемнение фона","Image dimming"),shade,v=>shade=v);Percent(b,L("Видимость панелей","Panel opacity"),panels,v=>panels=v);
B(b,L("Настроить шрифты →","Customize fonts →"),()=>Section(3));}
Border emblem;RotateTransform spin;bool pulse;
Border Symbol(double size,Brush color,bool animate){
var el=new Border{Child=new Image{Source=logo,Opacity=.28,Stretch=Stretch.Uniform},Width=size,Height=size,Background=color,OpacityMask=new ImageBrush(logo){Stretch=Stretch.Uniform},RenderTransformOrigin=new Point(.5,.5)};
if(animate){spin=new RotateTransform();el.RenderTransform=spin;spin.BeginAnimation(RotateTransform.AngleProperty,new System.Windows.Media.Animation.DoubleAnimation(0,360,TimeSpan.FromSeconds(12)){RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever});}
return el;}
void Hud(){
if(overlay==null)return;
if(!showHud){if(overlay.IsVisible)overlay.Hide();return;}
bool live=proc!=null&&progress>offset&&heartbeat.Elapsed.TotalSeconds<2.5;
emblem.Background=manual?Brushes.Red:DateTime.Now<problemUntil||!live?Brushes.Gold:DateTime.Now<toast?Brushes.LightGreen:Brushes.WhiteSmoke;
if(manual!=pulse){pulse=manual;emblem.BeginAnimation(OpacityProperty,manual?new System.Windows.Media.Animation.DoubleAnimation(1,.24,TimeSpan.FromSeconds(1.25)){AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever}:null);}
Pin();}
int consecutiveFailures;
void Recover(){
uiStep="reconnect";Screens();fallback=!fallback&&bounds.ContainsKey(screen);
Stop(true);consecutiveFailures=Math.Min(6,consecutiveFailures+1);retry=DateTime.Now.AddMilliseconds(consecutiveFailures<=2?450:Math.Min(12000,1000*(1<<(consecutiveFailures-3))));
state.Text=L("Восстанавливаю захват…","Restoring capture…");note.Text=L("Сохранено в буфере: ","Buffered: ")+available+L(" с"," s");PendingActions();Hud();}

void ComboStyle(){

var style=new Style(typeof(ComboBox));
style.Setters.Add(new Setter(Control.BackgroundProperty,new System.Windows.Data.Binding{Source=controlsColor,Mode=System.Windows.Data.BindingMode.OneWay}));style.Setters.Add(new Setter(Control.ForegroundProperty,new System.Windows.Data.Binding{Source=white,Mode=System.Windows.Data.BindingMode.OneWay}));
style.Setters.Add(new Setter(Control.FontSizeProperty,14d));
style.Setters.Add(new Setter(Control.TemplateProperty,MenuSkin("ComboBox",
"<Grid><ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}' ClickMode='Press' Background='{TemplateBinding Background}'><ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='{TemplateBinding Background}'/></ControlTemplate></ToggleButton.Template></ToggleButton><ContentPresenter IsHitTestVisible='False' Margin='9,6,24,6' VerticalAlignment='Center' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/><Path IsHitTestVisible='False' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,9,0' Stroke='{TemplateBinding Foreground}' StrokeThickness='1.5' Data='M0,0 L4,4 L8,0'/><Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'><Border Background='{TemplateBinding Background}' MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' MaxHeight='340' BorderBrush='#66787878' BorderThickness='1'><ScrollViewer VerticalScrollBarVisibility='Hidden' CanContentScroll='True'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer></Border></Popup></Grid>")));
Resources[typeof(ComboBox)]=style;
var item=new Style(typeof(ComboBoxItem));item.Setters.Add(new Setter(Control.ForegroundProperty,new System.Windows.Data.Binding{Source=white,Mode=System.Windows.Data.BindingMode.OneWay}));item.Setters.Add(new Setter(Control.TemplateProperty,MenuSkin("ComboBoxItem","<Border Name='panel' Padding='9,5' Background='Transparent'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='panel' Property='Background' Value='#48888888'/></Trigger></ControlTemplate.Triggers>")));
Resources[typeof(ComboBoxItem)]=item;}
int rows=2;
void LayoutSize(){
if(views==null)return;
int r=ActualWidth>0?(int)Math.Max(2,Math.Min(5,Math.Floor((ActualHeight*990/ActualWidth-152)/258))):2;
if(rows!=r){rows=r;clipPage=0;if(current==1)Refresh();}}

[DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr kind,IntPtr icon);
D.Icon smallIcon,largeIcon;
void WindowIcons(IntPtr target){
SendMessage(target,0x80,IntPtr.Zero,smallIcon.Handle);
SendMessage(target,0x80,new IntPtr(1),largeIcon.Handle);}
Image HeaderLogo(){
var img=new Image{Source=logo,Width=45,Height=45,Margin=new Thickness(3),RenderTransformOrigin=new Point(.5,.5),RenderTransform=spin};
RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
return img;}
string toneFile=cache+"\\notification.wav",toneName=cache+"\\notification-name.txt";
TextBlock toneLabel;

bool importing;
void ToneLabel(){
string name="lichess-beep.mp3";
if(File.Exists(toneFile))name=File.Exists(toneName)?File.ReadAllText(toneName):L("Свой звук","Custom sound");
toneLabel.Text=importing?L("Загрузка…","Loading…"):name;toneLabel.ToolTip=name;}
int toneVolume=100;
Slider toneSlider;
WaveOutEvent alert;
AudioFileReader toneReader;
void StopTone(){
var player=alert;alert=null;
if(player!=null){player.Stop();player.Dispose();}
if(toneReader!=null){toneReader.Dispose();toneReader=null;}}
void PlayTone(){
try{
StopTone();if(toneVolume==0)return;
toneReader=new AudioFileReader(File.Exists(toneFile)?toneFile:home+"lichess-beep.wav");
toneReader.Volume=toneVolume/100f;
var output=new WaveOutEvent{DesiredLatency=80};alert=output;
output.PlaybackStopped+=delegate{Dispatcher.BeginInvoke(new Action(delegate{if(alert==output)StopTone();}));};
output.Init(new SampleToWaveProvider16(toneReader));output.Play();}
catch{StopTone();toneLabel.Text=L("Не удалось воспроизвести звук","Playback failed");}}
void ToneControl(Panel box){
var line=new DockPanel{Margin=new Thickness(5,2,5,4)};box.Children.Add(line);
var value=T("",14,white,true);value.Width=50;value.TextAlignment=TextAlignment.Right;DockPanel.SetDock(value,Dock.Right);line.Children.Add(value);
var name=T(L("Громкость","Volume"),14,muted);name.Margin=new Thickness(0,0,9,0);DockPanel.SetDock(name,Dock.Left);line.Children.Add(name);
var bar=new Grid{Height=28};line.Children.Add(bar);
var rail=new Grid{Margin=new Thickness(6,0,6,0),IsHitTestVisible=false};bar.Children.Add(rail);
rail.Children.Add(new Border{Background=muted,Opacity=.28,Height=5});
var fill=new Border{Background=accent,Height=5,HorizontalAlignment=HorizontalAlignment.Left};rail.Children.Add(fill);
var slider=new Slider{Minimum=0,Maximum=100,Value=toneVolume,IsMoveToPointEnabled=true,IsSnapToTickEnabled=true,TickFrequency=1,SmallChange=1,LargeChange=10,Foreground=white,Template=AudioSliderSkin(),Cursor=K.Cursors.Hand};
toneSlider=slider;bar.Children.Add(slider);
System.Windows.Automation.AutomationProperties.SetName(slider,L("Громкость уведомления","Notification volume"));
Action paint=delegate{fill.Width=rail.ActualWidth*slider.Value/100;value.Text=toneVolume+"%";};
slider.ValueChanged+=delegate{toneVolume=(int)Math.Round(slider.Value);if(toneReader!=null)toneReader.Volume=toneVolume/100f;paint();if(!slider.IsMouseCaptureWithin)SaveUI();};
slider.AddHandler(K.Mouse.LostMouseCaptureEvent,new K.MouseEventHandler(delegate{SaveUI();}),true);
rail.SizeChanged+=delegate{paint();};paint();}
async void ChooseTone(){
if(importing)return;
var pick=new Microsoft.Win32.OpenFileDialog{Title=L("Звук сохранения","Save sound"),Filter="Audio|*.mp3;*.wav;*.flac;*.ogg;*.m4a;*.aac;*.opus;*.wma"};
if(pick.ShowDialog(this)!=true)return;
string source=pick.FileName,temp=Path.Combine(cache,Guid.NewGuid().ToString("N")+".wav");importing=true;ToneLabel();
try{
bool ok=await System.Threading.Tasks.Task.Run(()=>ConvertFile("-nostdin -protocol_whitelist file -i "+Q(source)+" -map 0:a:0 -vn -ac 2 -ar 44100 -c:a pcm_s16le "+Q(temp)));
if(!ok||new FileInfo(temp).Length<100)throw new InvalidDataException(L("Не удалось прочитать аудиофайл.","Cannot read the audio file."));
StopTone();if(File.Exists(toneFile))File.Replace(temp,toneFile,null);else File.Move(temp,toneFile);
File.WriteAllText(toneName,Path.GetFileName(source));
}catch(Exception e){MessageBox.Show(this,e.Message,"DDClip");}
finally{importing=false;try{File.Delete(temp);}catch{}ToneLabel();}}
void ToneUI(Panel box){
box.Children.Add(T(L("Звук сохранения","Save sound"),18,white,true));
box.Children.Add(toneLabel=T("",14,muted));toneLabel.TextTrimming=TextTrimming.CharacterEllipsis;ToneLabel();
ToneControl(box);var actions=Row(box);
B(actions,L("Выбрать","Choose"),ChooseTone);
B(actions,L("Слушать","Preview"),PlayTone);
B(actions,L("Сброс","Reset"),delegate{if(importing)return;try{StopTone();File.Delete(toneFile);File.Delete(toneName);ToneLabel();}catch(Exception e){MessageBox.Show(this,e.Message,"DDClip");}});}
void Build(){
CloseQuick();
var background=new Grid();Content=background;backdrop=new Image{Stretch=Stretch.UniformToFill};background.Children.Add(backdrop);background.Children.Add(new Border{Background=veil});
var shell=new StackPanel{Width=960,MinHeight=660,Margin=new Thickness(16),HorizontalAlignment=HorizontalAlignment.Center};var scale=new Viewbox{Stretch=Stretch.Uniform,Child=shell,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};background.Children.Add(scale);
var header=Row(shell);header.Margin=new Thickness(6,0,0,8);header.Children.Add(HeaderLogo());var brand=T(" DDClip",32,white,true);brand.Width=193;header.Children.Add(brand);
var mainTabs=TabBar(header,169,out mainMark);var mainHost=new Grid{ClipToBounds=true};shell.Children.Add(mainHost);views=new[]{new StackPanel(),new StackPanel(),new StackPanel()};nav=new Button[3];var labels=enUI?new[]{"Home","Clips","Settings"}:new[]{L("Главная","Home"),L("Клипы","Clips"),L("Настройки","Settings")};
for(int i=0;i<3;i++){int j=i;nav[i]=B(mainTabs,labels[i],()=>Navigate(j));nav[i].Width=169;mainHost.Children.Add(views[i]);}
BugButton(header);var lang=B(header,enUI?"RU":"EN",delegate{FinishKey();enUI=!enUI;SaveUI();Build();TrayText();});lang.Width=90;lang.ToolTip=L("English","Русский");
var homePage=views[0];var top=Row(homePage);var left=Card(top,590);var right=Card(top,344);
left.Children.Add(T(L("ЗАХВАТ ЭКРАНА","SCREEN CAPTURE"),14,accent,true));
left.Children.Add(state=T(L("Подключение…","Connecting…"),31,white,true));
var track=new Grid{Height=4,Background=controlsColor,Margin=new Thickness(6,9,6,9)};track.Children.Add(meter=new Border{Background=accent,HorizontalAlignment=HorizontalAlignment.Left,Width=0});left.Children.Add(track);
left.Children.Add(summary=T("",16,muted));
var buttons=Row(left);buttons.Margin=new Thickness(0,8,0,4);clip=B(buttons,L("Сохранить клип","Save clip"),SaveClip,true);record=B(buttons,L("Запись","Record"),Record);
left.Children.Add(note=T("",14,muted));note.TextTrimming=TextTrimming.CharacterEllipsis;
right.Children.Add(T(L("УПРАВЛЕНИЕ","CONTROLS"),14,accent,true));
right.Children.Add(keyStatus=T(L("Последнее нажатие   ·   —","Last shortcut   ·   —"),14,muted));keyStatus.TextTrimming=TextTrimming.CharacterEllipsis;
shortcut=T("",16,white,true);shortcut.TextTrimming=TextTrimming.CharacterEllipsis;shortcut.ToolTip=prefs[2]+"   /   "+prefs[3];shortcut.Text=L("Клип ","Clip ")+prefs[2]+L("   Запись ","   Record ")+prefs[3];right.Children.Add(shortcut);
right.Children.Add(health=T("",15,muted));health.TextWrapping=TextWrapping.Wrap;
B(right,L("Открыть папку","Open folder"),OpenFolder);

var latest=Row(homePage);var h=T(L("Последние клипы","Recent clips"),23,white,true);h.Width=754;latest.Children.Add(h);B(latest,L("Все клипы   →","All clips   →"),()=>Navigate(1));recent=Row(homePage);
var library=views[1];Filters(library);var pager=Row(library);pager.Children.Add(stats=T("",15,muted));stats.Width=518;B(pager,L("Папка клипов","Open folder"),OpenFolder);prev=B(pager,"‹",delegate{clipPage--;RenderLibrary();});pager.Children.Add(pageText=T("",16,white,true));pageText.TextAlignment=TextAlignment.Center;pageText.Width=82;next=B(pager,"›",delegate{clipPage++;RenderLibrary();});
gallery=new WrapPanel{Width=950};library.Children.Add(gallery);
var settings=views[2];var bar=TabBar(settings,228,out settingsMark);var subHost=new Grid{ClipToBounds=true};settings.Children.Add(subHost);panes=new[]{new StackPanel(),new StackPanel(),new StackPanel(),new StackPanel()};sub=new Button[4];var titles=enUI?new[]{"Capture & audio","Overlay","Appearance","Fonts"}:new[]{L("Запись и звук","Capture & audio"),L("Оверлей","Overlay"),L("Оформление","Appearance"),"Шрифты"};
for(int i=0;i<4;i++){int k=i;sub[i]=B(bar,titles[i],()=>Section(k));sub[i].Width=228;subHost.Children.Add(panes[i]);}
Options(panes[0]);var setup=Row(panes[0]);var audio=Card(setup,523);var keys=Card(setup,401);
audio.Children.Add(T(L("Звук","Audio"),21,white,true));Devices(audio);
mic=Check(audio,L("Микрофон отдельной дорожкой","Separate microphone track"),5);sound=Check(audio,L("Звук при сохранении","Play sound on save"),6);
mic.Click+=delegate{device.IsEnabled=mic.IsChecked==true;if(proc!=null)UpdateSources();};device.IsEnabled=mic.IsChecked==true;var startup=Check(audio,L("Запускать с Windows в трее","Start with Windows in the tray"),7);startup.Click+=delegate{using(var k=R.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){if(startup.IsChecked==true)k.SetValue("DDClip","\""+home+"DDClip.exe\" /tray");else k.DeleteValue("DDClip",false);}};
keys.Children.Add(T(L("Повтор и клавиши","Replay and shortcuts"),21,white,true));
var row=Row(keys);row.Children.Add(T(L("Повтор","Replay"),14,white));var length=new ComboBox{ItemsSource=new[]{15,30,60,120,180,300},SelectedItem=seconds,Width=65,Margin=new Thickness(6)};length.SelectionChanged+=delegate{seconds=(int)length.SelectedItem;prefs[1]=seconds.ToString();Save();};row.Children.Add(length);row.Children.Add(T(L("сек.","sec."),14,muted));
KeyPicker(Row(keys),2,L("Клип","Clip"));KeyPicker(Row(keys),3,L("Запись","Record"));
KeyPicker(Row(keys),OpenKey,L("Мини-панель","Quick panel"));
ToneUI(keys);var hudRow=Row(panes[1]);var layout=Card(hudRow,456);var preferences=Card(hudRow,468);layout.Children.Add(T(L("Положение на экране","Screen position"),21,white,true));PositionPicker(layout);
var symbol=new Image{Source=logo,Width=90,Height=90};symbol.Margin=new Thickness(10,28,10,24);layout.Children.Add(symbol);
preferences.Children.Add(T(L("Индикатор","Indicator"),21,white,true));var visible=new CheckBox{Content=L("Показывать оверлей","Show overlay"),IsChecked=showHud,Foreground=white,Margin=new Thickness(6,12,6,9),FontSize=16};preferences.Children.Add(visible);
visible.Click+=delegate{showHud=visible.IsChecked==true;Apply();SaveUI();};Percent(preferences,L("Непрозрачность","Opacity"),opacity,v=>opacity=v);
var includeHud=new CheckBox{Content=L("Показывать в клипах и на скриншотах","Include in clips and screenshots"),IsChecked=showInClips,Foreground=white,Margin=new Thickness(5,6,0,6),FontSize=13};preferences.Children.Add(includeHud);
includeHud.Click+=delegate{showInClips=includeHud.IsChecked==true;var setting=Path.Combine(cache,"show-hud");if(showInClips)File.WriteAllText(setting,"1");else File.Delete(setting);HudVisibility();};
foreach(var pair in new[]{Tuple.Create(L("Повтор работает","Replay active"),(Brush)white),Tuple.Create(L("Пауза или подключение","Paused or connecting"),(Brush)Brushes.Gold),Tuple.Create(L("Идёт запись","Recording"),(Brush)Brushes.IndianRed)}){var line=Row(preferences);line.Margin=new Thickness(7,8,0,0);line.Children.Add(Symbol(23,pair.Item2,false));line.Children.Add(T(pair.Item1,15,white));}
Appearance(panes[2]);FontPage(panes[3]);Activate(panes,sub,section);Activate(views,nav,current);LoadWallpaper();Refresh();
}
TextBlock health,shortcut;
D.Text.PrivateFontCollection trayFonts;
D.Font trayTypeface;
void TrayFont(){
if(tray==null)return;
try{
var chosen=enUI?fontLatin:fontRus;int idx=FaceIndex(chosen);
var path=idx<0?chosen:Path.Combine(home,fontFiles[idx]);if(!File.Exists(path))return;
var fonts=new D.Text.PrivateFontCollection();fonts.AddFontFile(path);
var face=new D.Font(fonts.Families[0],10f*textScale/100f);
tray.ContextMenuStrip.Font=face;
if(trayTypeface!=null)trayTypeface.Dispose();if(trayFonts!=null)trayFonts.Dispose();
trayTypeface=face;trayFonts=fonts;
}catch{}}
void TrayText(){TrayFont();var labels=enUI?new[]{"Open","Save clip","Start / stop recording","Exit"}:new[]{L("Открыть","Open"),L("Сохранить клип","Save clip"),L("Запись вкл / выкл","Start / stop recording"),L("Выход","Exit")};for(int i=0;i<4;i++)tray.ContextMenuStrip.Items[i].Text=labels[i];}
DD(){
Title="DDClip 0.25";Width=1100;Height=740;MinWidth=720;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterScreen;smallIcon=new D.Icon(home+"DDClip.ico",F.SystemInformation.SmallIconSize);largeIcon=new D.Icon(home+"DDClip.ico",F.SystemInformation.IconSize);Icon=Imaging.CreateBitmapSourceFromHIcon(largeIcon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());logo=new BitmapImage(new Uri(home+"logo.png"));seconds=int.Parse(prefs[1]);LoadUI();ComboStyle();SizeChanged+=delegate{LayoutSize();};
emblem=Symbol(30,Brushes.WhiteSmoke,true);overlay=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,Topmost=true,Width=46,Height=46,Content=emblem};overlay.SourceInitialized+=delegate{hud=new WindowInteropHelper(overlay).Handle;SetStyle(hud,-20,GetStyle(hud,-20)|0x080000A0);HudVisibility();};
Build();
SourceInitialized+=delegate{Square(this);handle=new WindowInteropHelper(this).Handle;WindowIcons(handle);HwndSource.FromHwnd(handle).AddHook(Hook);Bind();};
tray=new F.NotifyIcon{Icon=smallIcon,Text="DDClip",Visible=true,ContextMenuStrip=new F.ContextMenuStrip()};tray.DoubleClick+=delegate{Open();};tray.ContextMenuStrip.Items.Add(L("Открыть","Open"),null,delegate{Open();});tray.ContextMenuStrip.Items.Add(L("Сохранить клип","Save clip"),null,delegate{SaveClip();});tray.ContextMenuStrip.Items.Add(L("Запись вкл / выкл","Start / stop recording"),null,delegate{Record();});tray.ContextMenuStrip.Items.Add(L("Выход","Exit"),null,delegate{if(busy||manual||exports>0){Open();note.Text=L("Сначала заверши запись и дождись сохранения.","Finish recording and wait for saving to complete.");return;}quit=true;Close();});TrayText();
Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){if(!quit){e.Cancel=true;Hide();return;}if(monitorUI!=null)monitorUI.Dispose();keysTimer.Stop();Unbind();timer.Stop();Stop();StopTone();CloseQuick();tray.Dispose();if(trayTypeface!=null)trayTypeface.Dispose();if(trayFonts!=null)trayFonts.Dispose();overlay.Close();Application.Current.Shutdown();};
keysTimer.Interval=TimeSpan.FromMilliseconds(15);keysTimer.Tick+=delegate{PollKeys();};keysTimer.Start();timer.Interval=TimeSpan.FromMilliseconds(350);timer.Tick+=delegate{Interlocked.Exchange(ref uiBeat,Stopwatch.GetTimestamp());uiStep="capture";try{Tick();UpdateQuick();}finally{uiStep="dispatcher";}};MonitorUI();timer.Start();}

const string SupportEmail="g1.switchh@gmail.com";
string ReportTemplate(){
return "DDClip 0.25 | "+summary.Text+"\r\n"+
L("Игра и режим окна: \r\nВидеокарта: \r\nКак повторить: \r\nЧто ожидалось: \r\nЧто произошло: \r\nВремя сбоя: ",
"Game and display mode: \r\nGPU: \r\nSteps to reproduce: \r\nExpected: \r\nWhat happened: \r\nTime of issue: ");
}
void ReportBug(){
CloseQuick();
var list=new StackPanel{Width=500,Margin=new Thickness(18)};
var dlg=new Window{Title=L("Сообщить об ошибке","Report a bug"),Owner=this,Icon=Icon,FontFamily=FontFamily,
Background=canvas,Content=new Viewbox{Child=list,StretchDirection=StretchDirection.DownOnly},SizeToContent=SizeToContent.WidthAndHeight,
MaxHeight=SystemParameters.WorkArea.Height*.94,MaxWidth=SystemParameters.WorkArea.Width*.94,
WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
dlg.SourceInitialized+=delegate{Square(dlg);};
list.Children.Add(T(L("Сообщить об ошибке","Report a bug"),22,white,true));
var address=new TextBox{Text=SupportEmail,IsReadOnly=true,FontSize=18,BorderThickness=new Thickness(0),Background=canvas,Foreground=accent,Margin=new Thickness(5)};
list.Children.Add(address);
var explain=T(L("Заполни шаблон и отправь его на почту. Можно приложить фрагмент log.txt или ui.log, если они есть. Удали личные данные из журналов перед отправкой.",
"Fill in the template and email it to me. You can include an excerpt from log.txt or ui.log if available. Remove private details from logs before sharing."),14,muted);
explain.TextWrapping=TextWrapping.Wrap;list.Children.Add(explain);
var report=new TextBox{Text=ReportTemplate(),Height=196,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
Padding=new Thickness(10),Margin=new Thickness(5),Foreground=white,Background=controlsColor,BorderThickness=new Thickness(0),FontSize=15,CaretBrush=white};
list.Children.Add(report);
var status=T(L("Письмо отправляешь ты. Вложения не добавляются автоматически.","You send the email yourself. Files are never attached automatically."),13,muted);
status.TextWrapping=TextWrapping.Wrap;
var buttons=Row(list);
Action<string> copy=value=>{try{Clipboard.SetText(value);status.Text=L("Скопировано","Copied");}
catch{status.Text=L("Выдели текст и скопируй вручную.","Select the text and copy it manually.");}};
B(buttons,L("Копировать адрес","Copy email"),()=>copy(SupportEmail));
B(buttons,L("Копировать текст","Copy text"),()=>copy(report.Text));
B(buttons,L("Журналы","Open logs"),delegate{try{Process.Start("explorer.exe",Q(cache));}catch(Exception e){status.Text=e.Message;}});
foreach(Button b in buttons.Children){b.Width=156;b.Padding=new Thickness(6,9,6,9);}
B(list,L("Открыть в почтовом приложении","Open in email app"),delegate{
try{
var uri="mailto:"+SupportEmail+"?subject=DDClip%200.25%20-%20Bug%20report&body="+Uri.EscapeDataString(report.Text);
if(uri.Length>1900){status.Text=L("Длинное письмо. Скопируй текст и адрес в почту вручную.","Long message. Copy the text and address into your email app.");return;}
Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});
status.Text=L("Если почта не открылась, скопируй адрес и текст вручную.","If your email app didn't open, copy the address and message manually.");
}catch{status.Text=L("Не удалось открыть почту. Скопируй адрес и текст вручную.","Could not open mail. Copy the address and message manually.");}
},true);
list.Children.Add(status);dlg.ShowDialog();
}

// The quick panel and its player must never activate the desktop application.
Window quick,quickPlayer;
TextBlock quickTime,quickInfo,quickNote;
Button quickSave,quickRecord;
Border quickBar;
StackPanel quickClips;
IntPtr NonActivatingHook(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
if(msg==0x21){handled=true;return new IntPtr(3);} // WM_MOUSEACTIVATE -> MA_NOACTIVATE
return IntPtr.Zero;
}
void PrepareFloating(Window window,bool player){
window.WindowStyle=WindowStyle.None;window.ResizeMode=ResizeMode.NoResize;
window.ShowInTaskbar=false;window.ShowActivated=false;window.Topmost=true;
window.Focusable=false;
window.PreviewGotKeyboardFocus+=delegate(object sender,K.KeyboardFocusChangedEventArgs e){e.Handled=true;};
window.WindowStartupLocation=WindowStartupLocation.Manual;
window.SourceInitialized+=delegate{
var h=new WindowInteropHelper(window).Handle;
SetStyle(h,-20,GetStyle(h,-20)|0x08000080); // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
HwndSource.FromHwnd(h).AddHook(NonActivatingHook);
SetWindowDisplayAffinity(h,17);Square(window);
PositionFloating(window,player);
};
}
void PositionFloating(Window window,bool player){
var h=new WindowInteropHelper(window).Handle;
Box area;
if(!bounds.TryGetValue(screen,out area)){
var r=F.Screen.FromHandle(GetForegroundWindow()).Bounds;area=new Box{l=r.Left,r=r.Right,t=r.Top,b=r.Bottom};}
var scale=HwndSource.FromHwnd(h).CompositionTarget.TransformToDevice.M11;
int width=area.r-area.l,height=area.b-area.t;
double size=Math.Min(scale,Math.Min((width-32)/window.Width,(height-32)/window.Height));
int cx=(int)(window.Width*size),cy=(int)(window.Height*size);
SetWindowPos(h,new IntPtr(-1),area.l+(player?(width-cx)/2:0),area.t+(height-cy)/2,cx,cy,0x0210);
}
TranslateTransform quickShift;
bool slidingOut;
int slideRevision;
void SlideQuick(bool opening){
if(quick==null)return;
if(!opening&&quickPlayer!=null){CloseQuick();return;}
int revision=++slideRevision;
slidingOut=!opening;
var panel=(Border)quick.Content;
panel.IsHitTestVisible=opening;
var shift=quickShift;
double start=shift.X;
double finish=opening?0:-404;
shift.BeginAnimation(TranslateTransform.XProperty,null);
shift.X=finish;
if(!SystemParameters.ClientAreaAnimation||Math.Abs(start-finish)<.1){
if(!opening)CloseQuick();
return;
}
var motion=new A.DoubleAnimationUsingKeyFrames{FillBehavior=A.FillBehavior.Stop};
motion.KeyFrames.Add(new A.LinearDoubleKeyFrame(start,A.KeyTime.FromTimeSpan(TimeSpan.Zero)));
Action<double,int,A.EasingMode> point=(value,ms,mode)=>{
motion.KeyFrames.Add(new A.EasingDoubleKeyFrame(value,A.KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)),
new A.CubicEase{EasingMode=mode}));};
if(opening){
point(9,195,A.EasingMode.EaseOut);
point(-3,275,A.EasingMode.EaseInOut);
point(0,355,A.EasingMode.EaseInOut);
}else{
point(Math.Min(10,start+5),50,A.EasingMode.EaseOut);
point(finish,230,A.EasingMode.EaseIn);
motion.Completed+=delegate{if(revision==slideRevision&&slidingOut)CloseQuick();};
}
shift.BeginAnimation(TranslateTransform.XProperty,motion);
}
void DismissQuick(){if(!slidingOut)SlideQuick(false);}

Button BugButton(Panel host){
var b=B(host,"",ReportBug);
b.Width=44;b.Height=42;b.Margin=new Thickness(6,4,6,4);b.Padding=new Thickness(8);
b.Background=Brushes.Transparent;
var icon=new System.Windows.Shapes.Path{
Data=Geometry.Parse("M7,2 L9,5 M17,2 L15,5 M3,7 L5,10 M19,10 L21,7 M2,14 L6,14 M18,14 L22,14 M3,21 L6,18 M18,18 L21,21"),
Stroke=C("#F05856"),StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
var g=new Grid{Width=24,Height=24};
g.Children.Add(icon);
g.Children.Add(new System.Windows.Shapes.Path{Fill=icon.Stroke,Data=Geometry.Parse("M7,8 C7,1 17,1 17,8 Z M5,9 H19 V15 C19,19 16,22 13,22 V13 H11 V22 C8,22 5,19 5,15 Z")});
b.Content=g;
var text=L("Сообщить об ошибке","Report a bug");
b.ToolTip=text;ToolTipService.SetInitialShowDelay(b,250);
System.Windows.Automation.AutomationProperties.SetName(b,text);
return b;
}
void CloseQuick(){
slideRevision++;slidingOut=false;quickShift=null;
if(quickPlayer!=null)quickPlayer.Close();
if(quick!=null)quick.Close();
quick=null;quickClips=null;quickTime=quickInfo=quickNote=null;quickRecord=quickSave=null;quickBar=null;
}
void UpdateQuick(){
if(quick==null||!quick.IsVisible)return;
quickTime.Text=manual?L("Запись  ","Recording  ")+(DateTime.Now-started).ToString(@"hh\:mm\:ss"):state.Text;
quickInfo.Text=FrameSize("×")+"   ·   "+fps+" FPS   ·   "+rate+L(" Мбит/с"," Mbps")+
"\n"+L("Микрофон  ","Mic  ")+(mic.IsChecked!=true?L("выкл.","off"):micFeed==null?L("нет сигнала","unavailable"):Db(micLevel))+
(manual?L("    Повтор  ","    Replay  ")+available+"/"+seconds+L(" с"," s"):"");
quickNote.Text=note.Text;
quickBar.Width=322*Math.Min(1d,available/(double)seconds);
quickRecord.Content=(manual?L("Стоп","Stop"):L("Запись","Record"))+"  "+prefs[3];
quickSave.IsEnabled=proc!=null&&!busy;quickRecord.IsEnabled=manual||quickSave.IsEnabled;
}
void FillQuick(){
if(quickClips==null)return;
quickClips.Children.Clear();
if(catalog.Length==0)quickClips.Children.Add(T(L("Пока нет клипов","No clips yet"),15,muted));
foreach(var entry in catalog.Take(3)){
var file=entry;var path=file.FullName;
var b=B(quickClips,"",delegate{
if(!File.Exists(path)){note.Text=L("Файл не найден","File not found");Refresh();return;}
quick.Hide();
try{Play(path,false,true);}
catch(Exception ex){Diagnostic("Quick player",ex);if(quickPlayer!=null)quickPlayer.Close();quick.Show();note.Text=L("Не удалось открыть клип","Could not open clip");UpdateQuick();}
});
b.Focusable=false;b.Padding=new Thickness(6);b.Background=surface;
var row=new StackPanel{Orientation=Orientation.Horizontal};
var image=new Image{Width=98,Height=56,Stretch=Stretch.UniformToFill};
row.Children.Add(image);Preview(path,image,generation);
var desc=new StackPanel{Width=208,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,0,0)};
var label=T(Path.GetFileNameWithoutExtension(path),15,white,true);label.TextTrimming=TextTrimming.CharacterEllipsis;
var detail=T(file.CreationTime.ToString("dd.MM  HH:mm")+"   "+file.Directory.Name,13,muted);
detail.TextTrimming=TextTrimming.CharacterEllipsis;
desc.Children.Add(label);desc.Children.Add(detail);row.Children.Add(desc);b.Content=row;
}
}
void ShowQuick(){
var body=new StackPanel{Width=332};
var head=Row(body);
head.Children.Add(Symbol(28,accent,false));
var name=T(" DDClip",22,white,true);name.Width=130;head.Children.Add(name);
var hot=T(prefs[OpenKey],13,muted);hot.Width=106;hot.TextTrimming=TextTrimming.CharacterEllipsis;head.Children.Add(hot);
var close=B(head,"×",DismissQuick);close.Width=36;close.Padding=new Thickness(4);close.FontSize=20;
body.Children.Add(quickTime=T("",23,white,true));quickTime.TextTrimming=TextTrimming.CharacterEllipsis;
var track=new Grid{Height=4,Background=controlsColor,Margin=new Thickness(5,7,5,8)};
track.Children.Add(quickBar=new Border{Background=accent,Width=0,HorizontalAlignment=HorizontalAlignment.Left});body.Children.Add(track);
body.Children.Add(quickInfo=T("",14,muted));quickInfo.TextTrimming=TextTrimming.CharacterEllipsis;
var row=Row(body);
quickSave=B(row,L("Клип  ","Clip  ")+prefs[2],SaveClip,true);quickRecord=B(row,"",Record);
quickSave.Width=quickRecord.Width=158;
body.Children.Add(quickNote=T("",13,muted));quickNote.TextTrimming=TextTrimming.CharacterEllipsis;quickNote.Height=23;
body.Children.Add(T(L("Последние клипы","Recent clips"),17,accent,true));
quickClips=new StackPanel{Height=230};body.Children.Add(quickClips);
B(body,L("Открыть DDClip","Open DDClip"),Open,true).Focusable=false;
foreach(var control in new[]{close,quickSave,quickRecord})control.Focusable=false;
quickShift=new TranslateTransform(-404,0);
quick=new Window{Width=404,Height=580,WindowStyle=WindowStyle.None,AllowsTransparency=true,FontFamily=FontFamily,Background=Brushes.Transparent,
Content=new Border{Background=canvas,Margin=new Thickness(16,0,16,0),RenderTransform=quickShift,BorderBrush=accent,BorderThickness=new Thickness(3,0,0,0),Padding=new Thickness(16),
Child=new Viewbox{Child=body,StretchDirection=StretchDirection.DownOnly}}};
PrepareFloating(quick,false);FillQuick();quick.Show();UpdateQuick();SlideQuick(true);
}

void Open(){
CloseQuick();
if(!IsVisible)Show();
if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
Activate();
}
ComboBox device;TextBlock levels;volatile float systemLevel,micLevel;
volatile ISampleProvider systemFeed,micFeed;
volatile bool lostAudio,lostMic;
string endpoint="",micId="",selected="",deviceFile=cache+"\\microphone.txt";
int deviceTick;
bool loadingMics;
void Devices(Panel p){
p.Children.Add(T(L("Микрофон  ·  устройство ввода","Microphone  ·  input device"),13,muted));
device=new ComboBox{Margin=new Thickness(5),Padding=new Thickness(6),MaxWidth=478};p.Children.Add(device);
if(File.Exists(deviceFile))selected=File.ReadAllText(deviceFile);
LoadMics();
device.DropDownOpened+=delegate{LoadMics();};
device.SelectionChanged+=delegate{if(loadingMics||device.SelectedItem==null)return;selected=(string)((ComboBoxItem)device.SelectedItem).Tag;File.WriteAllText(deviceFile,selected);if(proc!=null)UpdateSources();};
p.Children.Add(levels=T("",14,accent));}
int micListRequest;
void LoadMics(){
int id=++micListRequest;var box=device;
if(box.Items.Count==0)PopulateMics(box,new List<KeyValuePair<string,string>>());
ThreadPool.QueueUserWorkItem(delegate{
var devices=new List<KeyValuePair<string,string>>();
try{using(var en=new MMDeviceEnumerator())foreach(var d in en.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active)){
using(d)devices.Add(new KeyValuePair<string,string>(d.ID,d.FriendlyName));}}
catch(Exception e){Diagnostic("Microphones",e);return;}
Dispatcher.BeginInvoke(new Action(delegate{
if(!quit&&box==device&&id==micListRequest)PopulateMics(box,devices);}));});}
void PopulateMics(ComboBox box,List<KeyValuePair<string,string>> devices){
loadingMics=true;
try{
box.Items.Clear();box.Items.Add(new ComboBoxItem{Content=L("По умолчанию в Windows","Windows default"),Tag=""});
foreach(var d in devices)box.Items.Add(new ComboBoxItem{Content=d.Value,Tag=d.Key});
var chosen=box.Items.Cast<ComboBoxItem>().FirstOrDefault(d=>(string)d.Tag==selected);
if(chosen==null){chosen=new ComboBoxItem{Content=L("Микрофон недоступен — выбери другой","Microphone unavailable — choose another"),Tag=selected};box.Items.Add(chosen);}
box.SelectedItem=chosen;}finally{loadingMics=false;}}
void CloseSystem(){systemFeed=null;var old=loop;loop=null;endpoint="";systemLevel=0;if(old!=null)try{old.Dispose();}catch{}}
void CloseMic(){micFeed=null;var old=input;input=null;micId="";micLevel=0;if(old!=null)try{old.Dispose();}catch{}}
readonly AutoResetEvent audioSignal=new AutoResetEvent(false);
Thread audioThread;
sealed class AudioRequest{public bool enabled,microphone;public string id;}
volatile AudioRequest audioRequest;
void RequestAudio(bool on){
audioRequest=new AudioRequest{enabled=on,microphone=on&&mic.IsChecked==true,id=selected};
if(audioThread==null){
if(!on)return;
audioThread=new Thread(AudioLoop){IsBackground=true,Name="DDClip audio devices"};
audioThread.SetApartmentState(ApartmentState.MTA);audioThread.Start();}
audioSignal.Set();}
void AudioLoop(){
while(true){
audioSignal.WaitOne();var request=audioRequest;
if(!request.enabled){CloseSystem();CloseMic();continue;}
try{SyncDevices(request.microphone,request.id);}catch(Exception e){CloseSystem();CloseMic();Diagnostic("Audio",e);}}}
void UpdateSources(){RequestAudio(true);}
void SyncDevices(bool enabled,string selected){
using(var en=new MMDeviceEnumerator()){
try{
using(var output=en.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia)){
if(lostAudio||loop==null||endpoint!=output.ID){
CloseSystem();lostAudio=false;endpoint=output.ID;
loop=new WasapiLoopbackCapture(output);
loop.RecordingStopped+=(sender,e)=>{if(sender==loop)lostAudio=true;};
var provider=Audio(loop);loop.StartRecording();systemFeed=provider;}}}
catch{CloseSystem();}
if(!enabled){CloseMic();return;}
try{
using(var source=selected==""?en.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Multimedia):en.GetDevice(selected)){
if(source.State!=DeviceState.Active){CloseMic();return;}
if(lostMic||input==null||micId!=source.ID){
CloseMic();lostMic=false;micId=source.ID;
input=new WasapiCapture(source);
input.RecordingStopped+=(sender,e)=>{if(sender==input)lostMic=true;};
var provider=Audio(input);
if(provider.WaveFormat.Channels==2)provider=new StereoToMonoSampleProvider(provider);
else if(provider.WaveFormat.Channels>2)provider=new MultiplexingSampleProvider(new[]{provider},1);
input.StartRecording();micFeed=provider;}}}
catch{CloseMic();}}}
void Restart(){consecutiveFailures=0;fallback=false;Stop();retry=DateTime.MinValue;Tick();}
int editing;Button pending;
void Unbind(){for(int j=2;j<=OpenKey;j++)UnregisterHotKey(handle,j);}
bool Register(int i,string value){
var parts=value.Split('+');uint mod=0x4000;
foreach(var k in parts.Take(parts.Length-1))mod|=(uint)(k=="Ctrl"?2:k=="Shift"?4:k=="Alt"?1:8);
K.Key key;if(!Enum.TryParse(parts.Last(),out key))return false;
vkCode[i]=K.KeyInterop.VirtualKeyFromKey(key);modifiers[i]=(int)(mod&15);held[i]=Down(vkCode[i]);return registered[i]=RegisterHotKey(handle,i,mod,(uint)vkCode[i]);}
void Bind(){Unbind();for(int i=2;i<=OpenKey;i++)if(!Register(i,prefs[i]))keyStatus.Text=prefs[i]+L(" занята · резервное распознавание"," in use · fallback enabled");}
void FinishKey(){if(editing==0)return;pending.Content=prefs[editing];editing=0;Bind();}
void KeyPicker(Panel p,int i,string label){
var t=T(label,14,muted);t.Width=137;p.Children.Add(t);Button b=null;
b=B(p,prefs[i],()=>{FinishKey();Unbind();pending=b;editing=i;b.Content=L("Нажми клавиши…","Press keys…");b.Focus();});b.Width=211;
b.LostKeyboardFocus+=delegate{if(editing==i)FinishKey();};Deactivated+=delegate{FinishKey();};
b.PreviewKeyDown+=(o,e)=>{if(editing!=i)return;e.Handled=true;var key=e.Key==K.Key.System?e.SystemKey:e.Key;
if(key==K.Key.Escape){FinishKey();return;}
int vk=K.KeyInterop.VirtualKeyFromKey(key);if(vk==0||vk==91||vk==92||(vk>=160&&vk<=165)||e.IsRepeat)return;
var mods=K.Keyboard.Modifiers;string value=((mods&K.ModifierKeys.Control)!=0?"Ctrl+":"")+((mods&K.ModifierKeys.Alt)!=0?"Alt+":"")+((mods&K.ModifierKeys.Shift)!=0?"Shift+":"")+((mods&K.ModifierKeys.Windows)!=0?"Win+":"")+key;
if(Enumerable.Range(2,OpenKey-1).Any(id=>id!=i&&prefs[id]==value)||!Register(i,value)){b.Content=L("Занято · Esc — отмена","In use · Esc to cancel");note.Text=L("Сочетание занято. Попробуй другое или нажми Esc.","Shortcut in use. Try another or press Esc.");return;}
prefs[i]=value;Save();note.Text=L("Сохранено — ","Saved — ")+value;FinishKey();};}
[DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
static bool Down(int key){return key!=0&&(GetAsyncKeyState(key)&0x8000)!=0;}
readonly int[] vkCode=new int[OpenKey+1],modifiers=new int[OpenKey+1];
readonly bool[] held=new bool[OpenKey+1],registered=new bool[OpenKey+1];
readonly long[] fired=Enumerable.Repeat(-1000L,OpenKey+1).ToArray();
readonly Stopwatch clockKeys=Stopwatch.StartNew();
readonly DispatcherTimer keysTimer=new DispatcherTimer(DispatcherPriority.Input);
TextBlock keyStatus;
void Hot(int i){
if(editing!=0||quit||i<2||i>OpenKey)return;
if(i==OpenKey){
if(!IsEnabled)return;
bool hide=quick!=null&&!slidingOut;
keyStatus.Text=prefs[i]+"   ·   "+DateTime.Now.ToString("HH:mm:ss")+"   ·   "+(hide?L("Панель скрыта","Panel hidden"):L("Мини-панель","Quick panel"));
if(hide)DismissQuick();else if(quick!=null)SlideQuick(true);else ShowQuick();
return;
}
if(clockKeys.ElapsedMilliseconds-fired[i]<350)return;
fired[i]=clockKeys.ElapsedMilliseconds;
keyStatus.Text=prefs[i]+"   ·   "+DateTime.Now.ToString("HH:mm:ss")+"   ·   "+(i==2?L("Клип","Clip"):L("Запись","Record"));
if(i==2)SaveClip();else Record();}
void PollKeys(){
if(editing!=0)return;
for(int i=2;i<=OpenKey;i++){
// Registered tray shortcuts use WM_HOTKEY with MOD_NOREPEAT. Poll only as a fallback.
if(i==OpenKey&&registered[i])continue;
bool now=Down(vkCode[i]);if(now&&!held[i]){
int mods=(Down(18)?1:0)|(Down(17)?2:0)|(Down(16)?4:0)|((Down(91)||Down(92))?8:0);
if(mods==modifiers[i])Hot(i);}
held[i]=now;}}
IntPtr Hook(IntPtr h,int msg,IntPtr id,IntPtr l,ref bool done){
if(msg==786&&editing==0){Hot(id.ToInt32());done=true;}
if(msg==126){modeChange=DateTime.UtcNow.AddMilliseconds(450);}
return IntPtr.Zero;}
DateTime modeChange,waiting;bool queueRecord;
volatile Process broken;
void PendingActions(){
if(queueRecord&&proc!=null&&!busy&&progress>=1){queueRecord=false;ToggleRecord();return;}
if(waiting==DateTime.MinValue)return;
if(DateTime.UtcNow>waiting){waiting=DateTime.MinValue;problemUntil=DateTime.Now.AddSeconds(3);note.Text=L("Не удалось сохранить клип — захват ещё недоступен.","Could not save clip. Capture unavailable.");return;}
if(!busy&&available>0&&progress-1!=lastSaved&&DateTime.UtcNow<=freshUntil){
waiting=DateTime.MinValue;Export(false);}}

string Game(){var h=GetForegroundWindow();Box b;int pid;GetWindowThreadProcessId(h,out pid);var s=F.Screen.FromHandle(h).Bounds;
if(!GetWindowRect(h,out b)||b.l>s.Left||b.t>s.Top||b.r<s.Right||b.b<s.Bottom)return "";
try{string n;using(var active=Process.GetProcessById(pid))n=active.ProcessName;return new[]{"explorer","DDClip","chrome","msedge","firefox","ApplicationFrameHost","ShellExperienceHost"}.Contains(n,StringComparer.OrdinalIgnoreCase)?"":n;}catch{return "";}}
Process proc;WasapiLoopbackCapture loop;WasapiCapture input;Thread pump,writer;volatile bool end;int begin;DateTime epoch;
Process Run(string args,bool pipe=false){var p=new Process{StartInfo=new ProcessStartInfo(home+"ffmpeg.exe","-hide_banner -loglevel error -y "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=pipe,RedirectStandardError=true}};p.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(pipe&&e.Data!=null&&(e.Data.Contains("AcquireNextFrame failed")||e.Data.Contains("ReleaseFrame failed")||e.Data.Contains("Error during demuxing")))broken=p;if(e.Data!=null)try{File.AppendAllText(cache+"\\log.txt",e.Data+Environment.NewLine);}catch{}};p.Start();p.BeginErrorReadLine();return p;}
static string Q(string s){return "\""+s+"\"";}
bool ConvertFile(string args){using(var p=Run(args)){p.WaitForExit();return p.ExitCode==0;}}
static ISampleProvider Audio(IWaveIn source){var f=source.WaveFormat;var queue=new BufferedWaveProvider(f){DiscardOnBufferOverflow=true,BufferDuration=TimeSpan.FromMilliseconds(2000)};
source.DataAvailable+=delegate(object sender,WaveInEventArgs e){queue.AddSamples(e.Buffer,0,e.BytesRecorded);};
ISampleProvider a=queue.ToSampleProvider();if(f.SampleRate!=48000)a=new WdlResamplingSampleProvider(a,48000);return a;}
void Start(){
try{
if(folder==""){folder=Path.Combine(cache,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);}
UpdateSources();
offset=progress;heartbeat.Restart();string source="-f lavfi -i "+Q("ddagrab=output_idx="+screen+":framerate="+fps+":draw_mouse=1");
if(fallback){var box=bounds[screen];source="-f gdigrab -framerate "+fps+" -offset_x "+box.l+" -offset_y "+box.t+" -video_size "+(box.r-box.l)+"x"+(box.b-box.t)+" -i desktop";}
proc=Run(source+" -probesize 32 -analyzeduration 0 -f f32le -ar 48000 -ac 3 -i pipe:0 -filter_complex "+Q("[1:a]pan=stereo|c0=c0|c1=c1[pc];[1:a]pan=mono|c0=c2[mic]")+" -map 0:v -map [pc] -map [mic]"+ResizeFilter()+" -c:v h264_nvenc -preset p4 -fps_mode:v cfr -r:v "+fps+" -b:v "+rate+"M -g "+fps+" -bf 0 -c:a aac -b:a 160k -f segment -segment_start_number "+offset+" -segment_time 1 -reset_timestamps 1 -segment_format mpegts "+Q(folder+"\\%08d.ts"),true);
end=false;var stream=proc.StandardInput.BaseStream;epoch=DateTime.Now;
var blocks=new System.Collections.Concurrent.BlockingCollection<byte[]>(150);
var owner=proc;
writer=new Thread(delegate(){try{foreach(var block in blocks.GetConsumingEnumerable()){if(end)break;stream.Write(block,0,block.Length);}}catch{if(!end)broken=owner;}finally{try{stream.Close();}catch{}}});
writer.IsBackground=true;writer.Start();
pump=new Thread(delegate(){try{float[] x=new float[1920],y=new float[960],z=new float[2880];byte[] bytes=new byte[11520];var clock=Stopwatch.StartNew();long next=140;
while(!end){long wait=next-clock.ElapsedMilliseconds;if(wait>0)Thread.Sleep((int)wait);next+=20;
var sys=systemFeed;var voice=micFeed;int n=sys==null?2:sys.WaveFormat.Channels;if(x.Length!=960*n)x=new float[960*n];if(sys!=null)sys.Read(x,0,x.Length);else Array.Clear(x,0,x.Length);if(voice!=null)voice.Read(y,0,960);else Array.Clear(y,0,960);for(int i=0;i<960;i++){z[i*3]=x[n*i];z[i*3+1]=x[n*i+Math.Min(n-1,1)];z[i*3+2]=y[i];}systemLevel=Math.Max(systemLevel*.90f,x.Max(v=>Math.Abs(v)));micLevel=Math.Max(micLevel*.90f,y.Max(v=>Math.Abs(v)));Buffer.BlockCopy(z,0,bytes,0,bytes.Length);if(!blocks.TryAdd((byte[])bytes.Clone())){broken=owner;break;}}}catch{if(!end)broken=owner;}finally{blocks.CompleteAdding();}});pump.IsBackground=true;pump.Priority=ThreadPriority.AboveNormal;pump.Start();note.Text=(fallback?L("Резервный захват. ","Backup capture. "):L("Запись экрана активна. ","Screen capture active. "))+prefs[2]+L(" — клип, "," — clip, ")+prefs[3]+L(" — запись."," — record.");
}catch(Exception e){Fail(e.Message);}}
void Fail(string s){Stop(true);retry=DateTime.Now.AddSeconds(5);note.Text=s+L(" Повтор через 5 с."," Retrying in 5 s.");Hud();}
void Stop(bool keep=false){end=true;systemLevel=micLevel=0;if(proc!=null){try{if(!proc.HasExited)proc.Kill();proc.WaitForExit(1500);}catch{}if(pump!=null)pump.Join(500);if(writer!=null)writer.Join(500);proc.Dispose();proc=null;}RequestAudio(false);
if(keep&&Directory.Exists(folder)){
var parts=Parts();
int count=parts.Length;
if(count>0&&Num(parts[count-1])>=offset){count--;try{File.Delete(parts[count]);}catch{}}
offset=progress=count==0?0:Num(parts[count-1])+1;
available=Math.Min(seconds,count);
}else{Clean(folder);folder="";offset=progress=available=0;lastSaved=-1;freshUntil=DateTime.MinValue;}}
static void Clean(string dir){if(dir==""||!Directory.Exists(dir))return;try{foreach(var f in Directory.GetFiles(dir,"*.ts"))File.Delete(f);Directory.Delete(dir);}catch{}}
string[] Parts(){return Directory.GetFiles(folder,"*.ts").OrderBy(x=>x).ToArray();}
int Num(string path){return int.Parse(Path.GetFileNameWithoutExtension(path));}
void Tick(){
game=Game();
if(modeChange!=DateTime.MinValue&&DateTime.UtcNow>=modeChange){
modeChange=DateTime.MinValue;Screens();if(quick!=null)PositionFloating(quick,false);if(quickPlayer!=null)PositionFloating(quickPlayer,true);}

if(proc!=null&&(proc.HasExited||broken==proc)){Recover();return;}
if(proc!=null&&++deviceTick%2==0)UpdateSources();
if(proc==null&&DateTime.Now>=retry){uiStep="encoder";Start();}
if(proc!=null){uiStep="buffer";var files=Parts();int latest=files.Length==0?-1:Num(files.Last());
if(latest>progress){progress=latest;if(progress-offset>=3)consecutiveFailures=0;heartbeat.Restart();freshUntil=DateTime.UtcNow.AddSeconds(8);}
available=Math.Min(seconds,files.Count(f=>Num(f)<progress));if(heartbeat.Elapsed.TotalSeconds>(progress<=offset?6:3)){Recover();return;}
foreach(var f in files.Take(Math.Max(0,files.Length-seconds-3)))if(!manual||Num(f)<begin)try{File.Delete(f);}catch{}}
uiStep="controls";meter.Width=546*Math.Min(1d,available/(double)seconds);record.Content=manual?L("Остановить","Stop"):L("Запись","Record");levels.Text=L("Система Windows   ","Windows audio   ")+(systemFeed==null?"—":Db(systemLevel))+L("       Микрофон   ","       Microphone   ")+(mic.IsChecked!=true?L("выкл.","off"):micFeed==null?L("недоступен","unavailable"):Db(micLevel));
PendingActions();clip.IsEnabled=record.IsEnabled=proc!=null&&!busy;device.IsEnabled=mic.IsChecked==true;videoOptions.IsEnabled=!manual&&!busy;
var elapsed=(DateTime.Now-started).ToString(@"hh\:mm\:ss");
health.Text=levels.Text.Replace(L("       Микрофон","       Microphone"),L("\nМикрофон","\nMicrophone"));shortcut.Text=L("Клип ","Clip ")+prefs[2]+L("   Запись ","   Record ")+prefs[3];state.Text=manual?L("Запись   ","Recording   ")+elapsed:proc!=null?(available<1?L("Заполняю буфер…","Buffering…"):L("Повтор   ·   ","Replay   ·   ")+available+" / "+seconds+L(" с"," s")):L("Перезапуск повтора…","Restarting replay…");
Hud();}
static string Db(float val){return val<.0001?"—":Math.Round(20*Math.Log10(val))+L(" дБ"," dB");}
void SaveClip(){toast=problemUntil=DateTime.MinValue;waiting=DateTime.UtcNow.AddSeconds(15);note.Text=L("Принято. Жду готовый фрагмент…","Waiting for the next segment…");Tick();}
void Record(){if(busy||(!manual&&(proc==null||proc.HasExited||broken==proc))){queueRecord=!queueRecord;note.Text=queueRecord?L("Команда записи в очереди","Recording command queued"):L("Команда отменена","Command canceled");return;}ToggleRecord();}
void ToggleRecord(){if(manual){manual=false;Export(true);Tick();return;}game=Game();if(proc==null)return;
manual=true;started=DateTime.Now;title=game;begin=progress;Tick();}
[DllImport("kernel32",CharSet=CharSet.Unicode)]static extern bool CreateHardLink(string dest,string src,IntPtr zero);
void Export(bool full){
var all=Parts();var files=all.Where(x=>Num(x)<progress&&(!full||Num(x)>=begin)).ToArray();if(!full)files=files.Skip(Math.Max(0,files.Length-seconds)).ToArray();
if(files.Length==0){note.Text=L("Буфер ещё пуст. Подожди пару секунд.","Buffer empty. Wait a few seconds.");return;}
int endId=Num(files.Last());
if(!full&&(endId==lastSaved||DateTime.UtcNow>freshUntil)){note.Text=L("Жду новый фрагмент. Старый повторно не сохранён.","Waiting for new footage.");return;}
string name=full?title:game;if(name=="")name=L("Рабочий стол","Desktop");
string dir=Path.Combine(root,name),tmp=Path.Combine(cache,Guid.NewGuid().ToString("N"));busy=true;note.Text=L("Сохраняю…","Saving…");
try{Directory.CreateDirectory(dir);Directory.CreateDirectory(tmp);foreach(var f in files){string dest=Path.Combine(tmp,Path.GetFileName(f));if(!CreateHardLink(dest,f,IntPtr.Zero))File.Copy(f,dest);}
File.WriteAllLines(tmp+"\\list.txt",files.Select(f=>"file '"+Path.GetFileName(f)+"'\nduration 1.0"));
}catch(Exception e){busy=false;note.Text=e.Message;return;}
int outputFps=fps;string session=folder;if(!full)lastSaved=endId;string path=Path.Combine(dir,(full?L("Запись ","Recording "):L("Клип ","Clip "))+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff")+".mp4");
ThreadPool.QueueUserWorkItem(delegate{
bool ok=false;try{ok=ConvertFile("-f concat -safe 0 -i "+Q(tmp+"\\list.txt")+" -map 0:v -map 0:a -c copy -bsf:v setts=ts=N*90000/"+outputFps+":duration=90000/"+outputFps+":time_base=1/90000 -video_track_timescale 90000 -bsf:a aac_adtstoasc,setts=ts=N*1920:duration=1920:time_base=1/90000 -metadata:s:a:0 title=PC -metadata:s:a:1 title=Mic "+Q(path));if(ok){File.Delete(tmp+"\\list.txt");Clean(tmp);}}catch{}
Dispatcher.BeginInvoke(new Action(delegate{busy=false;if(!ok&&!full&&session==folder)lastSaved=-1;if(ok){toast=DateTime.Now.AddSeconds(3);if(sound.IsChecked==true)PlayTone();note.Text=L("Сохранено в папку «","Saved to «")+name+"»";Refresh();}else{problemUntil=DateTime.Now.AddSeconds(3);note.Text=L("Ошибка сборки. Фрагменты в ","Could not assemble clips. Files in ")+tmp;}}));});}

readonly Dictionary<string,BitmapSource> thumbs=new Dictionary<string,BitmapSource>();
readonly SemaphoreSlim previewSlots=new SemaphoreSlim(2);
int generation;
async void Preview(string file,Image target,int id){
BitmapSource cached;
if(thumbs.TryGetValue(file,out cached)){target.Source=cached;return;}
await previewSlots.WaitAsync();
try{
if(id!=generation)return;
var result=await System.Threading.Tasks.Task.Run(()=> {
using(var p=new Process{StartInfo=new ProcessStartInfo(home+"ffmpeg.exe","-v error -nostdin -threads 2 -i "+Q(file)+" -an -frames:v 1 -vf scale=480:-2 -f image2pipe -vcodec png pipe:1"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}})
using(var output=new MemoryStream()){
p.Start();p.StandardOutput.BaseStream.CopyTo(output);p.WaitForExit();
if(output.Length==0)return null;output.Position=0;
var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=output;image.EndInit();image.Freeze();return image;}});
if(result!=null&&id==generation){thumbs[file]=result;target.Source=result;}
}catch{}finally{previewSlots.Release();}}
void RemoveClip(string path){
if(!File.Exists(path)){Refresh();return;}
if(MessageBox.Show(this,L("Удалить «","Delete «")+Path.GetFileName(path)+L("»?\nЕсли диск поддерживает корзину, файл попадёт в неё.","»?\nThe file will go to the Recycle Bin if supported."),L("Удаление клипа","Delete clip"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
try{
Recycle(path);
if(!File.Exists(path)){thumbs.Remove(path);Refresh();}
}catch(OperationCanceledException){}catch(Exception e){MessageBox.Show(this,e.Message,L("Не удалось удалить клип","Cannot delete clip"));}}
static void Recycle(string path){
Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,Microsoft.VisualBasic.FileIO.UIOption.AllDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);}
void Reveal(string path){
if(!File.Exists(path)){Refresh();note.Text=L("Клип перемещён или удалён.","Clip moved or deleted.");return;}
try{Process.Start("explorer.exe","/select,"+Q(path));}catch(Exception e){note.Text=e.Message;}}
static ControlTemplate MenuSkin(string type,string body){
return (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='"+type+"'>"+body+"</ControlTemplate>");}
static readonly ControlTemplate popupSkin=MenuSkin("ContextMenu",
"<Border CornerRadius='0' Background='#22232D' BorderBrush='#414251' BorderThickness='1' Padding='5' SnapsToDevicePixels='True'><StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/></Border>");
static readonly ControlTemplate actionSkin=MenuSkin("MenuItem",
"<Border Name='bg' Background='Transparent' CornerRadius='0' Padding='12,9' SnapsToDevicePixels='True'><StackPanel Orientation='Horizontal'><TextBlock FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' Text='{TemplateBinding Tag}' FontSize='16' Width='27' VerticalAlignment='Center' Foreground='{TemplateBinding Foreground}'/><ContentPresenter ContentSource='Header' VerticalAlignment='Center'/></StackPanel></Border>"+
"<ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='bg' Property='Background' Value='#383A4A'/></Trigger></ControlTemplate.Triggers>");
void ClipCard(FileInfo file,Panel target){
var item=Card(target,304);var path=file.FullName;
var photo=new Grid{Height=120,ClipToBounds=true,Background=canvas};item.Children.Add(photo);
var preview=new Image{Height=120,Stretch=Stretch.UniformToFill};photo.Children.Add(preview);Preview(path,preview,generation);
var heading=new DockPanel{LastChildFill=true,Margin=new Thickness(0,4,0,0)};item.Children.Add(heading);
var menu=new ContextMenu{Template=popupSkin,Background=Brushes.Transparent,HasDropShadow=false,MinWidth=206,FontFamily=FontFamily,FontSize=14};
var open=new MenuItem{Template=actionSkin,Header=L("Показать в папке","Show in folder"),Tag="\uE8B7",Foreground=white};
open.Click+=delegate{Reveal(path);};
var remove=new MenuItem{Template=actionSkin,Header=L("Удалить клип","Delete clip"),Tag="\uE74D",Foreground=C("#FF9199")};
remove.Click+=delegate{RemoveClip(path);};var rename=new MenuItem{Template=actionSkin,Header=L("Переименовать","Rename"),Tag="\uE8AC",Foreground=white};
rename.Click+=delegate{RenameClip(path);};
var cut=new MenuItem{Template=actionSkin,Header=L("Обрезать","Trim"),Tag="\uE8C6",Foreground=white};
cut.Click+=delegate{Play(path,true);};
menu.Items.Add(cut);menu.Items.Add(rename);menu.Items.Add(open);menu.Items.Add(remove);
var dots=B(heading,"⋯",delegate{menu.IsOpen=true;});dots.FontSize=21;dots.Padding=new Thickness(5,0,5,3);dots.Width=36;dots.Height=29;dots.ToolTip=L("Действия с клипом","Clip actions");DockPanel.SetDock(dots,Dock.Right);
menu.VerticalOffset=4;menu.PlacementTarget=dots;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
item.ContextMenu=menu;
var title=T(file.Directory.Name,16,white,true);title.TextTrimming=TextTrimming.CharacterEllipsis;title.ToolTip=path;heading.Children.Add(title);
string name=Path.GetFileNameWithoutExtension(path);
bool generated=System.Text.RegularExpressions.Regex.IsMatch(name,@"^(Клип|Запись|Clip|Recording) \d{4}-\d\d-\d\d \d\d-\d\d-\d\d-\d{3}$");
var play=B(item,"",()=>Play(path));
var label=T("▶    "+(generated?file.CreationTime.ToString("dd.MM.yyyy    HH:mm:ss"):name),15,white);
label.Margin=new Thickness(0);label.MaxWidth=230;label.TextTrimming=TextTrimming.CharacterEllipsis;play.Content=label;play.ToolTip=file.Name;photo.Cursor=System.Windows.Input.Cursors.Hand;photo.MouseLeftButtonUp+=delegate{Play(path);};}
ComboBox games,ordering;
TextBox search;
string gameFolder="",query="";
int order;
bool filtering;
FileInfo[] catalog=new FileInfo[0];
double diskFree;
TextBox InputBox(string value){
return new TextBox{Text=value,FontSize=15,Background=controlsColor,Foreground=white,CaretBrush=white,BorderThickness=new Thickness(0),Padding=new Thickness(9,7,9,7),VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(4)};
}
void Filters(StackPanel library){
var line=Row(library);
line.Children.Add(T(L("Игра","Game"),14,muted));
games=new ComboBox{Width=235,Margin=new Thickness(4),Padding=new Thickness(6),IsTextSearchEnabled=true};line.Children.Add(games);
line.Children.Add(T(L("Поиск","Search"),14,muted));
search=InputBox(query);search.Width=231;search.ToolTip=L("Название файла или игры","Filename or game");line.Children.Add(search);
ordering=new ComboBox{Width=194,Margin=new Thickness(4),Padding=new Thickness(6),ItemsSource=new[]{L("Сначала новые","Newest first"),L("Сначала старые","Oldest first"),L("По названию","Name"),L("Сначала большие","Largest first")},SelectedIndex=order};line.Children.Add(ordering);
B(line,L("Сбросить","Reset"),()=>ResetFilters());
games.SelectionChanged+=delegate{if(filtering||games.SelectedIndex<0)return;gameFolder=games.SelectedIndex==0?"":(string)games.SelectedItem;Refilter();};
ordering.SelectionChanged+=delegate{if(!filtering&&ordering.SelectedIndex>=0){order=ordering.SelectedIndex;Refilter();}};
search.TextChanged+=delegate{if(!filtering){query=search.Text;Refilter();}};
search.PreviewKeyDown+=(o,e)=>{if(e.Key==K.Key.Escape){search.Clear();e.Handled=true;}};
}
void ResetFilters(){
filtering=true;gameFolder=query="";order=0;search.Clear();ordering.SelectedIndex=0;if(games.Items.Count>0)games.SelectedIndex=0;filtering=false;Refilter();
}
void Refilter(){clipPage=0;if(current==1)RenderLibrary();}
void Refresh(){
int request=++scanId;string path=root;ThreadPool.QueueUserWorkItem(delegate{FileInfo[] files;double free;
try{
files=Library(path).OrderByDescending(x=>x.CreationTime).ToArray();free=Free(path);
}catch(Exception ex){Dispatcher.BeginInvoke(new Action(delegate{if(request==scanId)stats.Text=ex.Message;}));return;}
Dispatcher.BeginInvoke(new Action(delegate{if(request!=scanId||quit)return;
catalog=files;diskFree=free;
var folders=files.Select(f=>f.Directory.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToList();
int selected=folders.IndexOf(gameFolder)+1;
if(selected==0)gameFolder="";
folders.Insert(0,L("Все игры","All games"));
filtering=true;games.ItemsSource=folders;games.SelectedIndex=selected;filtering=false;
RenderLibrary();
}));});}
int scanId;
void RenderLibrary(){
generation++;FillQuick();
if(current!=1){
recent.Children.Clear();
if(catalog.Length==0){var blank=Card(recent,934);blank.Children.Add(T(L("Здесь появятся последние клипы","Recent clips will appear here"),17,muted));}
foreach(var old in thumbs.Keys.Except(catalog.Take(3).Select(f=>f.FullName)).ToArray())thumbs.Remove(old);
foreach(var f in catalog.Take(3))ClipCard(f,recent);
return;
}
gallery.Children.Clear();
string term=query.Trim();
IEnumerable<FileInfo> matches=catalog;
if(gameFolder!="")matches=matches.Where(f=>f.Directory.Name.Equals(gameFolder,StringComparison.OrdinalIgnoreCase));
if(term!="")matches=matches.Where(f=>f.Name.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0||f.Directory.Name.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0);
if(order==1)matches=matches.Reverse();
if(order==2)matches=matches.OrderBy(f=>f.Name,StringComparer.CurrentCultureIgnoreCase);
if(order==3)matches=matches.OrderByDescending(f=>f.Length);
var files=matches.ToArray();
int pageSize=3*rows;int count=Math.Max(1,(files.Length+pageSize-1)/pageSize);clipPage=Math.Max(0,Math.Min(clipPage,count-1));prev.IsEnabled=clipPage>0;next.IsEnabled=clipPage+1<count;pageText.Text=(clipPage+1)+" / "+count;
var visible=files.Skip(clipPage*pageSize).Take(pageSize).ToArray();
foreach(var old in thumbs.Keys.Except(visible.Concat(catalog.Take(3)).Select(f=>f.FullName)).ToArray())thumbs.Remove(old);
stats.Text=string.Format(L("Найдено {0} из {1}    ·    {2:0.0} ГБ    ·    {3:0.0} ГБ свободно","Showing {0} of {1}    ·    {2:0.0} GB    ·    {3:0.0} GB free"),files.Length,catalog.Length,files.Sum(f=>f.Length)/1073741824d,diskFree);
if(files.Length==0){var empty=Card(gallery,934);empty.Children.Add(T(catalog.Length==0?L("Пока нет клипов","No clips yet"):L("Ничего не найдено","No matches"),18,white,true));empty.Children.Add(T(catalog.Length==0?L("Сохрани первый клип горячей клавишей.","Use your shortcut to save a clip."):L("Выбери другую игру или сбрось фильтры.","Try a different game or reset the filters."),14,muted));}
foreach(var f in visible)ClipCard(f,gallery);
}

static string ClipDestination(string source,string input){
string name=input.Trim();
if(name.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4).Trim();
if(name.Length==0||name.EndsWith(".")||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
System.Text.RegularExpressions.Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
throw new ArgumentException(L("Недопустимое имя файла.","Invalid filename."));
return Path.Combine(Path.GetDirectoryName(source),name+".mp4");
}
static string RenameFile(string source,string input){
string target=ClipDestination(source,input);
if(source!=target)File.Move(source,target);
return target;
}
string NameDialog(Window owner,string path,bool cut){
var box=new StackPanel{Margin=new Thickness(16)};
var dlg=new Window{Icon=Icon,Owner=owner,Title=cut?L("Сохранить фрагмент","Save selection"):L("Переименовать клип","Rename clip"),Background=canvas,FontFamily=FontFamily,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=500,SizeToContent=SizeToContent.Height,Content=box};
dlg.SourceInitialized+=delegate{Square(dlg);};
box.Children.Add(T(cut?L("Копия MP4 · оригинал останется в папке","MP4 copy · original will be kept"):L("Новое имя файла MP4","New MP4 filename"),16,white,true));
var input=InputBox(Path.GetFileNameWithoutExtension(path)+(cut?L(" — фрагмент"," — cut"):""));input.MaxLength=240;box.Children.Add(input);
var error=T("",14,C("#FF9199"));error.TextWrapping=TextWrapping.Wrap;box.Children.Add(error);
var actions=Row(box);actions.HorizontalAlignment=HorizontalAlignment.Right;
string result=null;
B(actions,L("Отмена","Cancel"),()=>dlg.Close()).IsCancel=true;
B(actions,L("Сохранить","Save"),()=>{
try{
var dest=ClipDestination(path,input.Text);
if(File.Exists(dest)&&(cut||!string.Equals(path,dest,StringComparison.OrdinalIgnoreCase)))throw new IOException(L("Такой файл уже есть. Измени имя.","Filename already exists."));
if(!cut)dest=RenameFile(path,input.Text);
result=dest;dlg.DialogResult=true;
}catch(Exception ex){error.Text=ex.Message;}
},true).IsDefault=true;
dlg.Loaded+=delegate{input.Focus();input.SelectAll();};dlg.ShowDialog();return result;
}
void RenameClip(string path){
var dest=NameDialog(this,path,false);
if(dest==null||dest==path)return;
thumbs.Remove(path);search.Clear();Refresh();
}
static string DecimalTime(double value){return value.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture);}
void CutFile(string path,string dest,double start,double finish){
if(start<0||finish-start<.1)throw new ArgumentException(L("Выдели не менее 0,1 с.","Select at least 0.1 seconds."));
string temp=Path.Combine(Path.GetDirectoryName(dest),".ddclip-"+Guid.NewGuid().ToString("N")+".tmp");
try{
string args="-nostdin -ss "+DecimalTime(start)+" -i "+Q(path)+" -t "+DecimalTime(finish-start)+" -map 0:v:0 -map 0:a? -map_chapters -1 ";
string tail=" -c:a aac -b:a 160k -movflags +faststart -f mp4 "+Q(temp);
if(!ConvertFile(args+"-c:v h264_nvenc -preset p4 -rc vbr -cq 18 -b:v 0"+tail)&&
!ConvertFile(args+"-c:v libx264 -threads 4 -preset veryfast -crf 18"+tail))
throw new IOException(L("Ошибка экспорта. Проверь место на диске и журнал log.txt.","Export failed. Check free space and log.txt."));
if(new FileInfo(temp).Length<256)throw new IOException(L("Пустой фрагмент.","Empty selection."));
File.Move(temp,dest);
}finally{try{File.Delete(temp);}catch{}}
}
static string Stamp(double pos){return TimeSpan.FromSeconds(pos).ToString(@"hh\:mm\:ss\.fff");}

sealed class ClipMix:ISampleProvider,IDisposable{
readonly object gate=new object();
readonly MediaFoundationReader[] files=new MediaFoundationReader[2];
readonly ISampleProvider[] sources=new ISampleProvider[2];
float[] pc=new float[0],micSamples=new float[0];
public volatile float SystemGain=1,MicGain=1;
float lastSystem=1,lastMic=1,limit=1;
long frames;
public WaveFormat WaveFormat{get;private set;}
public double Position{get{return Interlocked.Read(ref frames)/48000d;}}
public ClipMix(string[] paths){
WaveFormat=NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(48000,2);
try{for(int i=0;i<2;i++){
files[i]=new MediaFoundationReader(paths[i]);
ISampleProvider s=files[i].ToSampleProvider();
if(s.WaveFormat.SampleRate!=48000)s=new WdlResamplingSampleProvider(s,48000);
if(s.WaveFormat.Channels==1)s=new MonoToStereoSampleProvider(s);
if(s.WaveFormat.Channels!=2)throw new NotSupportedException();
sources[i]=s;}}catch{Dispose();throw;}}
public void Seek(double time){lock(gate){foreach(var f in files)f.CurrentTime=TimeSpan.FromSeconds(time);
Interlocked.Exchange(ref frames,(long)(time*48000));lastSystem=SystemGain;lastMic=MicGain;limit=1;}}
public int Read(float[] dst,int start,int count){lock(gate){
if(pc.Length<count){pc=new float[count];micSamples=new float[count];}
int a=sources[0].Read(pc,0,count),b=sources[1].Read(micSamples,0,count);
int length=Math.Max(a,b);
if(a<length)Array.Clear(pc,a,length-a);if(b<length)Array.Clear(micSamples,b,length-b);
float targetA=SystemGain,targetB=MicGain;
for(int n=0;n<length;n+=2){
float f=Math.Min(1,(n+2)/480f);float gainA=lastSystem+(targetA-lastSystem)*f,gainB=lastMic+(targetB-lastMic)*f;
float l=pc[n]*gainA+micSamples[n]*gainB,r=pc[n+1]*gainA+micSamples[n+1]*gainB;
float peak=Math.Max(Math.Abs(l),Math.Abs(r));float ceiling=peak>1?1/peak:1;
limit=Math.Min(ceiling,limit+(1-limit)*.00025f);
dst[start+n]=l*limit;dst[start+n+1]=r*limit;}
lastSystem=targetA;lastMic=targetB;Interlocked.Add(ref frames,length/2);
return length;}}
public void Dispose(){lock(gate){foreach(var f in files)if(f!=null)f.Dispose();}}
}
static ControlTemplate AudioSliderSkin(){return MenuSkin("Slider","<Grid Background='Transparent'><Track Name='PART_Track' Focusable='False'><Track.DecreaseRepeatButton><RepeatButton Opacity='0' Focusable='False' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton><Track.Thumb><Thumb Width='12' Height='16' Background='{TemplateBinding Foreground}'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='{TemplateBinding Background}'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Opacity='0' Focusable='False' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton></Track></Grid>");}
void GainSlider(Panel parent,string title,Action<float> apply){
var col=new StackPanel{Width=282,Margin=new Thickness(10,0,10,0)};parent.Children.Add(col);
var header=Row(col);var label=T(title,15,white,true);label.Width=175;header.Children.Add(label);
var slider=new Slider{Minimum=0,Maximum=200,Value=100,SmallChange=1,LargeChange=10,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Height=28};
var value=B(header,"100%",()=>slider.Value=100);value.Width=78;value.Padding=new Thickness(0,4,0,4);value.ToolTip=L("Вернуть 100%","Reset to 100%");
Brush boost=C("#F4AC52");
var bar=new Grid{Margin=new Thickness(5,0,5,0)};col.Children.Add(bar);
var rail=new Grid{Margin=new Thickness(6,0,6,0),IsHitTestVisible=false};
bar.Children.Add(rail);rail.ColumnDefinitions.Add(new ColumnDefinition());rail.ColumnDefinitions.Add(new ColumnDefinition());
var low=new Border{Height=5,Background=accent,HorizontalAlignment=HorizontalAlignment.Left};
var high=new Border{Height=5,Background=boost,HorizontalAlignment=HorizontalAlignment.Left};
var baseRail=new Border{Height=5,Background=muted,Opacity=.28};Grid.SetColumnSpan(baseRail,2);rail.Children.Add(baseRail);
var extra=new Border{Height=5,Background=boost,Opacity=.22};Grid.SetColumn(extra,1);rail.Children.Add(extra);
Grid.SetColumn(high,1);rail.Children.Add(low);rail.Children.Add(high);
bar.Children.Add(new Border{Background=white,Width=2,Height=24,IsHitTestVisible=false,ToolTip="100%"});
slider.Template=AudioSliderSkin();
bar.Children.Add(slider);
var ticks=new Grid{Margin=new Thickness(6,0,6,0)};col.Children.Add(ticks);
foreach(var s in new[]{"0","100%","200%"}){var mark=T(s,12,s=="200%"?boost:muted);mark.Margin=new Thickness(0);mark.HorizontalAlignment=s=="0"?HorizontalAlignment.Left:s=="100%"?HorizontalAlignment.Center:HorizontalAlignment.Right;ticks.Children.Add(mark);}
Action paint=delegate{double v=slider.Value,half=rail.ActualWidth/2;low.Width=half*Math.Min(1,v/100);high.Width=half*Math.Max(0,v/100-1);
value.Content=Math.Round(v)+"%";slider.Foreground=v>100?boost:white;value.Foreground=v>100?C("#17110A"):white;value.Background=v>100?boost:controlsColor;};
slider.ValueChanged+=delegate{paint();apply((float)slider.Value/100);};rail.SizeChanged+=delegate{paint();};paint();}
[DllImport("gdi32.dll")]static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
[DllImport("gdi32.dll")]static extern int CombineRgn(IntPtr dest,IntPtr a,IntPtr b,int mode);
[DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
[DllImport("user32.dll")]static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool repaint);
static IntPtr PlayerRegion(FrameworkElement el,Box win){
var a=el.PointToScreen(new Point(0,0));var b=el.PointToScreen(new Point(el.ActualWidth,el.ActualHeight));
return CreateRectRgn((int)Math.Round(a.X)-win.l,(int)Math.Round(a.Y)-win.t,(int)Math.Round(b.X)-win.l,(int)Math.Round(b.Y)-win.t);
}
[StructLayout(LayoutKind.Sequential)]struct AccentPolicy{public int state,flags,color,animation;}
[StructLayout(LayoutKind.Sequential)]struct CompositionData{public int attribute;public IntPtr data;public int size;}
[DllImport("user32.dll")]static extern bool SetWindowCompositionAttribute(IntPtr hwnd,ref CompositionData data);
static bool BlurBehind(IntPtr hwnd){
var policy=new AccentPolicy{state=3,color=0x22141010};
var data=new CompositionData{attribute=19,size=Marshal.SizeOf(policy)};
data.data=Marshal.AllocHGlobal(data.size);
try{Marshal.StructureToPtr(policy,data.data,false);return SetWindowCompositionAttribute(hwnd,ref data);}
catch(EntryPointNotFoundException){return false;}
finally{Marshal.FreeHGlobal(data.data);}
}
static Window BlurLayer(Window player,D.Rectangle area){
var layer=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=new SolidColorBrush(Color.FromArgb(14,0,0,0)),Owner=player,ShowActivated=false,ShowInTaskbar=false,Focusable=false,Width=1,Height=1};
var h=new WindowInteropHelper(layer).EnsureHandle();
SetStyle(h,-20,GetStyle(h,-20)|0x080000A0);
SetWindowPos(h,IntPtr.Zero,area.Left,area.Top,area.Width,area.Height,0x14);
Square(layer);BlurBehind(h);return layer;
}
[DllImport("gdi32.dll")]static extern int OffsetRgn(IntPtr region,int x,int y);
[DllImport("gdi32.dll")]static extern int GetRegionData(IntPtr region,int size,IntPtr data);
// The compositor can blur the entire bounding box of a shaped window.
// Give each exposed rectangle its own surface, never spanning the video.
static List<D.Rectangle> Margins(D.Rectangle area,Box player,IntPtr panel){
var result=new List<D.Rectangle>();
var outer=CreateRectRgn(0,0,area.Width,area.Height);
if(outer==IntPtr.Zero)return result;
try{
OffsetRgn(panel,player.l-area.Left,player.t-area.Top);
if(CombineRgn(outer,outer,panel,4)==0)return result;
int size=GetRegionData(outer,0,IntPtr.Zero);
if(size<32||size>1024)return result;
IntPtr data=Marshal.AllocHGlobal(size);
try{
if(GetRegionData(outer,size,data)!=size)return result;
int count=Marshal.ReadInt32(data,8);
if(count>12||count>(size-32)/16)return result;
for(int i=0;i<count;i++){
var rect=(Box)Marshal.PtrToStructure(IntPtr.Add(data,32+16*i),typeof(Box));
if(rect.r>rect.l&&rect.b>rect.t)result.Add(new D.Rectangle(area.Left+rect.l,area.Top+rect.t,rect.r-rect.l,rect.b-rect.t));
}
}finally{Marshal.FreeHGlobal(data);}
}finally{OffsetRgn(panel,area.Left-player.l,area.Top-player.t);DeleteObject(outer);}
return result;
}
void ExpandButton(Window w,DockPanel bar,MediaElement video,StackPanel controls,StackPanel transport,TextBlock hint,Action<bool> editMode){
var layers=new Dictionary<D.Rectangle,Window>();
Action clear=()=>{foreach(var bg in layers.Values)bg.Close();layers.Clear();};
w.Closing+=delegate{clear();};
Box original=new Box();bool expanded=false,wasMaximized=false;
Action<bool> front=on=>SetWindowPos(new WindowInteropHelper(w).Handle,new IntPtr(on?-1:-2),0,0,0,0,0x13);
w.Activated+=delegate{if(expanded)front(true);};
w.Deactivated+=delegate{if(expanded)front(false);};
// Clip the native window itself so video playback keeps its normal rendering path.
Action mask=()=>{
if(!expanded||!w.IsVisible||w.WindowState!=WindowState.Normal||!controls.IsLoaded||controls.ActualHeight<=0)return;
var hwnd=new WindowInteropHelper(w).Handle;Box win;if(!GetWindowRect(hwnd,out win))return;
IntPtr panel=PlayerRegion(controls,win),frame=IntPtr.Zero;
try{
if(panel==IntPtr.Zero)return;
if(video.NaturalVideoWidth>0&&video.ActualWidth>0&&video.ActualHeight>0){
frame=PlayerRegion(video,win);
if(frame==IntPtr.Zero||CombineRgn(panel,panel,frame,2)==0)return;
}
var margins=frame==IntPtr.Zero?new List<D.Rectangle>():Margins(F.Screen.FromHandle(hwnd).WorkingArea,win,panel);
if(SetWindowRgn(hwnd,panel,true)==0){clear();return;}
panel=IntPtr.Zero;
try{
foreach(var old in layers.Keys.Except(margins).ToArray()){layers[old].Close();layers.Remove(old);}
bool added=false;
foreach(var rect in margins){
if(layers.ContainsKey(rect))continue;
var layer=BlurLayer(w,rect);layers.Add(rect,layer);layer.Show();added=true;
Box actual;
if(!GetWindowRect(new WindowInteropHelper(layer).Handle,out actual)||actual.l<rect.Left||actual.r>rect.Right||actual.t<rect.Top||actual.b>rect.Bottom){
layer.Close();layers.Remove(rect);
}
}
if(added&&w.IsActive)SetWindowPos(hwnd,new IntPtr(-1),0,0,0,0,0x13);
}catch(Exception ex){clear();Diagnostic("Player background",ex);}
}finally{if(panel!=IntPtr.Zero)DeleteObject(panel);if(frame!=IntPtr.Zero)DeleteObject(frame);}
};
bool pending=false;
Action schedule=()=>{if(!expanded||pending)return;pending=true;w.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{pending=false;mask();}));};
video.SizeChanged+=delegate{schedule();};video.MediaOpened+=delegate{schedule();};
controls.SizeChanged+=delegate{schedule();};w.SizeChanged+=delegate{schedule();};w.StateChanged+=delegate{schedule();};w.LocationChanged+=delegate{schedule();};
var close=B(bar,"×",()=>w.Close());DockPanel.SetDock(close,Dock.Right);
close.Width=34;close.Height=32;close.FontFamily=new FontFamily("Segoe UI");close.FontSize=21;close.Padding=new Thickness(0);close.ToolTip=L("Закрыть","Close");
var button=B(bar,"",delegate{});
DockPanel.SetDock(button,Dock.Right);
button.Width=38;button.Height=32;button.Padding=new Thickness(0);button.Margin=new Thickness(8,0,4,0);
var icon=new System.Windows.Shapes.Path{Stroke=white,StrokeThickness=1.6,Width=18,Height=16,Stretch=Stretch.Fill};
button.Content=icon;
Action update=()=>{
editMode(expanded);
controls.Orientation=expanded?Orientation.Horizontal:Orientation.Vertical;
controls.Width=expanded?1240:760;
transport.Width=expanded?504:760;
transport.VerticalAlignment=VerticalAlignment.Center;
hint.Visibility=expanded?Visibility.Collapsed:Visibility.Visible;
((DockPanel)w.Content).Margin=new Thickness(expanded?0:16);
close.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
icon.Data=Geometry.Parse(expanded?"M6,0 V5 H0 M12,0 V5 H18 M0,11 H6 V16 M18,11 H12 V16":"M0,6 V0 H6 M12,0 H18 V6 M0,10 V16 H6 M12,16 H18 V10");
button.ToolTip=expanded?L("Вернуть размер (Esc)","Restore size (Esc)"):L("Развернуть с отступами (F11)","Expand with margins (F11)");
System.Windows.Automation.AutomationProperties.SetName(button,button.ToolTip.ToString());
};update();
Action toggle=()=>{
var handle=new WindowInteropHelper(w).Handle;
var area=F.Screen.FromHandle(handle).WorkingArea;
bool maximized=w.WindowState==WindowState.Maximized;
w.WindowState=WindowState.Normal;
if(expanded){
expanded=false;front(false);clear();SetWindowRgn(handle,IntPtr.Zero,true);
w.WindowStyle=WindowStyle.SingleBorderWindow;w.ResizeMode=ResizeMode.CanResize;
SetWindowPos(handle,IntPtr.Zero,original.l,original.t,original.r-original.l,original.b-original.t,0x14);
if(wasMaximized)w.WindowState=WindowState.Maximized;
}else{
if(!GetWindowRect(handle,out original))return;
wasMaximized=maximized;
w.ResizeMode=ResizeMode.NoResize;w.WindowStyle=WindowStyle.None;
int gap=Math.Max(8,Math.Min(area.Width,area.Height)/90);
expanded=SetWindowPos(handle,IntPtr.Zero,area.Left+gap,area.Top+gap,area.Width-2*gap,area.Height-2*gap,0x14);
if(!expanded){w.WindowStyle=WindowStyle.SingleBorderWindow;w.ResizeMode=ResizeMode.CanResize;}
}
update();schedule();
};
button.Click+=delegate{toggle();};
w.PreviewKeyDown+=(o,e)=>{if(e.Key==K.Key.F11||(expanded&&e.Key==K.Key.Escape)){e.Handled=true;if(!e.IsRepeat)toggle();}};
}
int exports;
void Play(string path,bool edit=false,bool floating=false){
var p=new DockPanel{Margin=new Thickness(16)};var w=new Window{Icon=Icon,Title=Path.GetFileName(path),Width=920,Height=580,MinWidth=650,MinHeight=390,FontFamily=FontFamily,Background=canvas,Content=p,Owner=floating?null:this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
var controls=new StackPanel{Width=760};var fit=new Viewbox{Child=controls,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};DockPanel.SetDock(fit,Dock.Bottom);p.Children.Add(fit);
var v=new MediaElement{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Stretch=Stretch.Uniform,LoadedBehavior=MediaState.Manual,IsMuted=true,Volume=0,ScrubbingEnabled=true};p.Children.Add(v);
var seek=new Slider{Maximum=1,Margin=new Thickness(8),IsMoveToPointEnabled=true,IsEnabled=false};var transport=new StackPanel();controls.Children.Add(transport);var timeline=new DockPanel();transport.Children.Add(timeline);
var row=Row(transport);var clock=T(L("Подготовка дорожек…","Loading tracks…"),14,white);row.Children.Add(clock);
var r=Row(controls);bool playing=false,update=false,ready=false,drag=false,closed=false,resume=false;
ClipMix mix=null;WaveOutEvent output=null;float[] gains={1f,1f};
var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
string tmp=Path.Combine(cache,Guid.NewGuid().ToString("N"));string[] tracks={tmp+"-pc.m4a",tmp+"-mic.m4a"};
Action cleanup=()=>{foreach(var f in tracks)try{File.Delete(f);}catch{}};
Action<bool> run=go=>{playing=go;if(go){v.Play();v.Position=TimeSpan.FromSeconds(seek.Value);if(output!=null)output.Play();}else{v.Pause();if(output!=null)output.Pause();}};
Action<double> jump=pos=>{update=true;seek.Value=pos;update=false;var at=TimeSpan.FromSeconds(pos);v.Position=at;if(mix!=null)mix.Seek(pos);};
var button=B(r,L("Смотреть","Play"),()=>{if(ready)run(!playing);},true);button.Width=116;button.IsEnabled=false;
var hint=T(L("    100% — исходный звук   ·   Выше 100% — усиление","    100% original   ·   Above 100% boosted"),13,muted);row.Children.Add(hint);
double first=0,last=0;
bool previewing=false,saving=false;
var editPanel=new StackPanel{Width=760,Background=surface};
var editFit=new Viewbox{Child=editPanel,StretchDirection=StretchDirection.DownOnly,Visibility=edit?Visibility.Visible:Visibility.Collapsed};
DockPanel.SetDock(editFit,Dock.Bottom);p.Children.Insert(0,editFit);
var trimButtons=Row(editPanel);trimButtons.HorizontalAlignment=HorizontalAlignment.Center;
var info=T("",14,white);info.HorizontalAlignment=HorizontalAlignment.Center;
var rail=new Grid{Height=4,Background=controlsColor,Margin=new Thickness(10,6,10,3)};
for(int i=0;i<3;i++)rail.ColumnDefinitions.Add(new ColumnDefinition());
var range=new Border{Background=accent};Grid.SetColumn(range,1);rail.Children.Add(range);
editPanel.Children.Add(rail);editPanel.Children.Add(info);
Action paintRange=()=>{
rail.ColumnDefinitions[0].Width=new GridLength(first,GridUnitType.Star);
rail.ColumnDefinitions[1].Width=new GridLength(Math.Max(0,last-first),GridUnitType.Star);
rail.ColumnDefinitions[2].Width=new GridLength(Math.Max(0,seek.Maximum-last),GridUnitType.Star);
info.Text=Stamp(first)+"   —   "+Stamp(last)+"      ·      "+L("Длительность  ","Duration  ")+Stamp(last-first);
};

Action<bool> mark=start=>{
if(playing)run(false);previewing=false;
double pos=seek.Value;
if((start?last-pos:pos-first)<.1){info.Text=L("Начало должно быть раньше конца минимум на 0,1 с.","Start must precede end by at least 0.1 s.");return;}
if(start)first=pos;else last=pos;
paintRange();
};
B(trimButtons,L("Начало здесь","Set start"),()=>mark(true));
B(trimButtons,L("Конец здесь","Set end"),()=>mark(false));
B(trimButtons,L("Просмотр","Preview"),()=>{if(playing)run(false);jump(first);previewing=true;run(true);});
B(trimButtons,L("Сброс","Reset"),()=>{previewing=false;first=0;last=seek.Maximum;paintRange();});
var saveCut=B(trimButtons,L("Сохранить копию","Save copy"),delegate{},true);
trimButtons.IsEnabled=false;
saveCut.Click+=async delegate{
if(saving||!ready)return;
run(false);previewing=false;
var dest=NameDialog(w,path,true);if(dest==null)return;
exports++;saving=true;trimButtons.IsEnabled=false;info.Text=L("Сохраняю фрагмент…","Saving selection…");
try{
await System.Threading.Tasks.Task.Run(()=>CutFile(path,dest,first,last));
info.Text=L("Сохранено  ·  ","Saved  ·  ")+Path.GetFileName(dest);
info.ToolTip=dest;clipPage=0;if(query!=""&&Path.GetFileName(dest).IndexOf(query,StringComparison.CurrentCultureIgnoreCase)<0)search.Clear();Refresh();
}catch(Exception ex){info.Text=L("Не удалось сохранить копию","Could not save copy");MessageBox.Show(w,ex.Message,"DDClip");}
finally{exports--;saving=false;trimButtons.IsEnabled=true;}
};
w.Closing+=(o,e)=>{if(saving){e.Cancel=true;info.Text=L("Дождись завершения экспорта…","Wait for export to finish…");}};
var trim=B(timeline,"",()=>{if(saving)return;edit=!edit;editFit.Visibility=edit?Visibility.Visible:Visibility.Collapsed;if(edit&&ready){run(false);paintRange();}});
trim.Content=new TextBlock{Text="\uE8C6",FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),FontSize=16};
trim.ToolTip=L("Обрезать клип","Trim clip");trim.Padding=new Thickness(0);trim.Width=38;trim.Height=32;DockPanel.SetDock(trim,Dock.Right);

if(floating){
quickPlayer=w;w.MinWidth=w.MinHeight=0;PrepareFloating(w,true);
trim.Visibility=Visibility.Collapsed;
var back=B(timeline,L("Назад","Back"),delegate{w.Close();if(quick!=null){quick.Show();UpdateQuick();}});
back.Focusable=false;back.Padding=new Thickness(10,4,10,4);DockPanel.SetDock(back,Dock.Right);
var dismiss=B(timeline,"×",CloseQuick);dismiss.Focusable=false;dismiss.Padding=new Thickness(8,3,8,3);DockPanel.SetDock(dismiss,Dock.Right);
w.Closed+=delegate{quickPlayer=null;};
}else ExpandButton(w,timeline,v,controls,transport,hint,expanded=>{
trim.Visibility=expanded?Visibility.Collapsed:Visibility.Visible;
editFit.Visibility=edit&&!expanded?Visibility.Visible:Visibility.Collapsed;
});timeline.Children.Add(seek);
GainSlider(r,L("Система","System"),x=>{gains[0]=x;if(mix!=null)mix.SystemGain=x;});
GainSlider(r,L("Микрофон","Microphone"),x=>{gains[1]=x;if(mix!=null)mix.MicGain=x;});
Action refresh=()=>{if(edit){clock.Text=Stamp(seek.Value)+"   /   "+Stamp(seek.Maximum);return;}clock.Text=TimeSpan.FromSeconds(seek.Value).ToString(@"hh\:mm\:ss")+"   /   "+TimeSpan.FromSeconds(seek.Maximum).ToString(@"hh\:mm\:ss");};
t.Tick+=delegate{if(!ready||drag)return;if(previewing&&playing&&v.Position.TotalSeconds>=last){run(false);previewing=false;jump(first);}button.Content=playing?L("Пауза","Pause"):L("Смотреть","Play");if(playing){update=true;seek.Value=Math.Min(seek.Maximum,v.Position.TotalSeconds);update=false;}refresh();
if(playing&&mix!=null&&Math.Abs(v.Position.TotalSeconds-mix.Position+.06)>.32&&v.Position.TotalSeconds<seek.Maximum-.35){mix.Seek(v.Position.TotalSeconds);if(output.PlaybackState==PlaybackState.Stopped)output.Play();}};
seek.PreviewMouseLeftButtonDown+=delegate{if(!ready)return;previewing=false;drag=true;resume=playing;run(false);};
Action release=()=>{if(!drag)return;drag=false;jump(seek.Value);if(resume)run(true);};
w.AddHandler(K.Mouse.PreviewMouseUpEvent,new K.MouseButtonEventHandler((o,e)=>release()),true);
w.Deactivated+=delegate{release();};
seek.ValueChanged+=delegate{if(ready&&!update){refresh();if(!drag)jump(seek.Value);}};
v.MediaEnded+=delegate{if(!drag){run(false);jump(previewing?first:0);previewing=false;}};

Action loaded=()=>{if(closed)return;if(!v.NaturalDuration.HasTimeSpan){clock.Text=L("Не удалось определить длительность","Duration unavailable");return;}seek.Maximum=v.NaturalDuration.TimeSpan.TotalSeconds;if(seek.Maximum<=0)return;ready=seek.IsEnabled=button.IsEnabled=trimButtons.IsEnabled=true;last=seek.Maximum;paintRange();jump(0);run(!edit);t.Start();};
v.MediaOpened+=delegate{loaded();};v.MediaFailed+=delegate{clock.Text=L("Ошибка открытия видео","Cannot open video");};
w.Closed+=delegate{closed=true;t.Stop();v.Close();if(output!=null){output.Stop();output.Dispose();}if(mix!=null)mix.Dispose();cleanup();};
w.SourceInitialized+=delegate{Square(w);WindowIcons(new WindowInteropHelper(w).Handle);};w.Show();ThreadPool.QueueUserWorkItem(delegate{bool ok=false;try{ok=ConvertFile("-i "+Q(path)+" -map 0:a:0 -c:a copy "+Q(tracks[0])+" -map 0:a:1 -c:a copy "+Q(tracks[1]));}catch{}
Dispatcher.BeginInvoke(new Action(delegate{if(closed){cleanup();return;}if(!ok){
v.IsMuted=false;v.Volume=1;hint.Text=L("Обычный звук","Media audio");r.Children.RemoveRange(1,r.Children.Count-1);
var volume=new Slider{Minimum=0,Maximum=1,Value=1,Width=260,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8)};
volume.ValueChanged+=delegate{v.Volume=volume.Value;};r.Children.Add(volume);v.Source=new Uri(path);v.Pause();return;}
try{mix=new ClipMix(tracks){SystemGain=gains[0],MicGain=gains[1]};output=new WaveOutEvent{DesiredLatency=80,NumberOfBuffers=3};output.Init(new SampleToWaveProvider16(mix));v.Source=new Uri(path);v.Pause();}
catch(Exception e){clock.Text=L("Ошибка звука: ","Audio error: ")+e.Message;}}));});}
}



