using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using System.Windows.Markup;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Text.RegularExpressions;

partial class Companion : Window {
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int i,int v);
 [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h,int a);
 static FrameworkElement Load(string name){
  using(var s=typeof(Companion).Assembly.GetManifestResourceStream(name+".xaml")) return (FrameworkElement)XamlReader.Load(s);
 }
 FrameworkElement panel=Load("Panel"),drop=Load("Drop");
 Canvas sky=new Canvas();
 Window overlay;
 TextBox command;
 TextBlock status,result,mic,glyph;
 ComboBox key;
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
 Stopwatch clock=Stopwatch.StartNew();
 bool esc,held,busy,flying,sent;
 long last=-1000;
 int generation;
 Process bridge;
 SpeechRecognitionEngine speech;
 Button Btn(string n){return (Button)panel.FindName(n);}
 [STAThread] static void Main(){
  var app=new Application();
  using(var wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\FreefallCompanionShow"))
  using(var mutex=new System.Threading.Mutex(false,"Local\\FreefallCompanionPrototype")){
   bool first;
   try{first=mutex.WaitOne(0);}catch(System.Threading.AbandonedMutexException){first=true;}
   if(!first){wake.Set();return;}
   var window=new Companion();
   var waiter=System.Threading.ThreadPool.RegisterWaitForSingleObject(wake,
    (s,t)=>window.Dispatcher.BeginInvoke(new Action(window.ShowPanel)),null,-1,false);
   try{app.Run(window);}finally{waiter.Unregister(null);mutex.ReleaseMutex();}
  }
 }
 public Companion(){
  Title="Freefall · Windows"; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
  AllowsTransparency=true; Background=Brushes.Transparent; Topmost=true; Width=390; SizeToContent=SizeToContent.Height;
  Left=SystemParameters.WorkArea.Right-Width-24; Top=35; Content=panel;
  command=(TextBox)panel.FindName("command"); status=(TextBlock)panel.FindName("status");
  result=(TextBlock)panel.FindName("result"); mic=(TextBlock)panel.FindName("mic");
  glyph=(TextBlock)drop.FindName("glyph"); key=(ComboBox)panel.FindName("key");
  ((DockPanel)panel.FindName("header")).MouseLeftButtonDown+=(s,e)=>{if(!busy) DragMove();};
  Btn("quit").Click+=(s,e)=>Close(); Btn("stop").Click+=(s,e)=>Stop();
  Btn("demo").Click+=async(s,e)=>await Run(false);
  Btn("real").Click+=async(s,e)=>await Run(true);
  Loaded+=(s,e)=>{
   if(overlay!=null)return;
   overlay=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,
    ShowActivated=false,ShowInTaskbar=false,Topmost=true,Left=0,Top=0,Width=SystemParameters.PrimaryScreenWidth,
    Height=SystemParameters.PrimaryScreenHeight,Content=sky,ResizeMode=ResizeMode.NoResize,Owner=this};
   sky.Children.Add(drop); overlay.Show();
   var h=new WindowInteropHelper(overlay).Handle;
   SetWindowLong(h,-20,GetWindowLong(h,-20)|0x8000020); SetWindowDisplayAffinity(h,17);
   SetupDesktop();
   held=GetAsyncKeyState(119+key.SelectedIndex)<0; timer.Tick+=(a,b)=>Tick(); timer.Start(); Tick(); Test();
  };
  Closing+=(s,e)=>{timer.Stop();Stop();CloseDesktop();};
 }
 partial void Test();
 void State(string msg,string mark){
  status.Text=msg;glyph.Text=mark;
  ((FrameworkElement)drop.FindName("voiceMark")).Visibility=mark==""?Visibility.Visible:Visibility.Hidden;
  var path=(System.Windows.Shapes.Path)((Canvas)drop).Children[0];
  if(normal==null) normal=path.Fill;
  path.Fill=mark=="!"?Brushes.Crimson:mark=="Ⅱ"?Brushes.Orange:normal;
 }
 Brush normal;
 void Lock(bool value){
  busy=value;command.IsEnabled=key.IsEnabled=Btn("real").IsEnabled=Btn("demo").IsEnabled=!value;
 }
 void Disconnect(){
  if(bridge!=null){try{bridge.StandardInput.Close();}catch{} bridge=null;}
 }
 void Stop(){
  generation++; Disconnect(); CloseMic(); flying=false;ClearTrail();Lock(false);
  State(sent?"Arrêt · Appui déjà transmis, vérifier l’écran.":"Arrêté · Aucune commande en attente.","Ⅱ");sent=false;
 }
 Point Home(){return overlay.PointFromScreen(panel.PointToScreen(new Point(18,16)));}
 void Place(Point p,double angle=0,double scale=1){
  Canvas.SetLeft(drop,p.X-3);Canvas.SetTop(drop,p.Y-3);
  Matrix m=Matrix.Identity;m.RotateAt(angle,3,3);m.ScaleAt(scale,scale,3,3);drop.RenderTransform=new MatrixTransform(m);
 }
 void Tick(){
  bool down=GetAsyncKeyState(27)<0;
  if(down&&!esc&&(busy||IsActive)) Escape();
  esc=down;
  bool talk=GetAsyncKeyState(119+key.SelectedIndex)<0;
  if(talk&&!held&&!busy&&IsActive&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.None) Listen();
  if(speech!=null&&!transcribing){
   if(!talk||(globalVoice&&!ModifiersDown())) Release();
   else if(clock.ElapsedMilliseconds-openedAt>=30000)Stop();
  }
  held=talk;
  if(!flying&&overlay.IsVisible){
   double b=Math.Sin(clock.Elapsed.TotalSeconds*3);
   Place(Home()+new Vector(0,-1.5*b),0,1+.035*b);
   drop.Opacity=speech!=null?.75+.25*b:1;
  }
 }
 void Escape(){long now=clock.ElapsedMilliseconds;if(now-last<650){Stop();last=-1000;}else last=now;}
 static double Ease(double u){return u<.5?4*u*u*u:1-Math.Pow(2-2*u,3)/2;}
 void ClearTrail(){while(sky.Children.Count>1)sky.Children.RemoveAt(0);}
 async Task Fly(Point end,int id){
  flying=true;Point start=Home();Vector v=end-start;double d=Math.Max(.001,v.Length);
  Vector n=new Vector(-v.Y,v.X)/d;if(n.Y>0||(n.Y==0&&n.X>0))n=-n;
  Vector lift=n*Math.Min(d*.22,110);
  Func<double,Point> curve=t=>start+v*t+lift*(2*t*(1-t));
  double duration=Math.Min(1.2,Math.Max(.55,d/900));
  var watch=Stopwatch.StartNew();
  while(true){
   Check(id);
   double t=watch.Elapsed.TotalSeconds,u=Math.Min(1,t/duration),a=Ease(u);
   ClearTrail();
   if(u>=1){Place(end);break;}
   for(int i=1;i<=12&&i*.022<t;i++){
    Point p=curve(Ease((t-i*.022)/duration));double k=(i-1)/11.0,r=7-6*k;
    var dot=new System.Windows.Shapes.Ellipse{Width=r,Height=r,Fill=Brushes.Coral,Opacity=.45*(1-k)};
    Canvas.SetLeft(dot,p.X-r/2);Canvas.SetTop(dot,p.Y-r/2);sky.Children.Insert(0,dot);
   }
   Vector dir=v+lift*(2-4*a);double angle=Math.Atan2(dir.Y,dir.X)*180/Math.PI+135,w=Math.Sin(Math.PI*u);
   if(angle>180)angle-=360;
   Place(curve(a),Math.Max(-40,Math.Min(40,angle*w)),1+.12*w);
   await Task.Delay(14);
  }
  await Task.Delay(380);Check(id);
 }
 const string phrase="Ouvre la Calculatrice et appuie sur sept";
 static SpeechRecognitionEngine Engine(){
  var fr=new CultureInfo("fr-FR");
  var engine=new SpeechRecognitionEngine(fr);
  var builder=new GrammarBuilder{Culture=fr};
  builder.Append(new Choices(phrase,"Appuie sur sept","Annuler","Ouvre la calculatrice","Appuie sur six","Appuie sur huit"));
  engine.LoadGrammar(new Grammar(builder));return engine;
 }
 void CloseMic(){
  var engine=speech;speech=null;mic.Text="Micro fermé";globalVoice=false;transcribing=false;
  if(engine!=null){try{engine.RecognizeAsyncCancel();engine.Dispose();}catch{}}
 }
 void Listen(){
  openedAt=clock.ElapsedMilliseconds;
  Lock(true);command.Text="";State("Écoute · Relâcher pour transcrire.","");
  try{
   var engine=speech=Engine();string text="";int utterances=0;
   engine.SpeechRecognized+=(s,e)=>{text=++utterances==1&&e.Result.Confidence>=.65f?e.Result.Text:"";};
   engine.SpeechRecognitionRejected+=(s,e)=>{utterances++;text="";};
   engine.RecognizeCompleted+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{
    if(engine!=speech)return;if(e.Error!=null||e.Cancelled)text="";CloseMic();Lock(false);command.Text=text;
    State(Valid(text)?"Transcription · Vérifiez puis autorisez l’appui.":"Demande annulée ou incertaine. Réessayez.",Valid(text)?"":"!");
   }));
   engine.SetInputToDefaultAudioDevice();mic.Text="● Micro ouvert";engine.RecognizeAsync(RecognizeMode.Multiple);
  }catch{CloseMic();Lock(false);State("Micro ou reconnaissance fr-FR indisponible.","!");}
 }
 void Release(){
  transcribing=true;
  try{speech.RecognizeAsyncStop();State("Transcription locale…","");}
  catch{Stop();}
 }
 static bool Valid(string s){return Regex.IsMatch(s.Trim(),@"^(ouvre la calculatrice et )?appuie sur (sept|7)[.!]?$",RegexOptions.IgnoreCase);}
 void Check(int id){if(id!=generation)throw new OperationCanceledException();}
 class Target{
  public int pid,hwnd; public Rect box;public string value;
  public bool Same(Target b){return pid==b.pid&&hwnd==b.hwnd&&box==b.box;}
 }
 static Target Read(){
  var proc=Process.GetProcessesByName("CalculatorApp").Single();
  var windows=AutomationElement.RootElement.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.NameProperty,"Calculatrice"));
  if(windows.Count!=1)throw new Exception();
  var win=windows[0];
  Func<string,AutomationElement> find=name=>win.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,name)).Cast<AutomationElement>().Single();
  var button=find("num7Button").Current;var display=find("CalculatorResults").Current;
  if(button.ProcessId!=proc.Id||display.ProcessId!=proc.Id||button.Name!="Sept"||button.ControlType!=ControlType.Button||button.IsOffscreen||!button.IsEnabled)throw new Exception();
  var match=Regex.Match(display.Name.Trim(),@"^L[’']affichage est ([07])$");
  return new Target{pid=proc.Id,hwnd=win.Current.NativeWindowHandle,box=button.BoundingRectangle,value=match.Groups[1].Value};
 }
 async Task Run(bool active){
  if(busy)return;
  if(!Valid(command.Text)){State("Essayez « Appuie sur sept » ou la phrase complète.","!");return;}
  int id=++generation;Lock(true);sent=false;result.Text="—";
  try{
   if(!active){
    result.Text="0";State("Démo · Vol vers la touche 7.","");
    var seven=(Border)panel.FindName("seven");
    await Fly(overlay.PointFromScreen(seven.PointToScreen(new Point(seven.ActualWidth/2,18))),id);
    result.Text="7";State("Démo terminée · Aucun appui réel.","");
   }else{
    State("Recherche de la Calculatrice…","");
    if(Process.GetProcessesByName("freefall-windows").Length>0)throw new Exception();
    if(Process.GetProcessesByName("CalculatorApp").Length==0){
     Process.Start(Path.Combine(Environment.SystemDirectory,"calc.exe"));await Task.Delay(2200);Check(id);}
    Target target=null;
    for(int i=0;i<20&&target==null;i++){
     await Task.Delay(200);Check(id);
     try{target=await Task.Run(()=>Read());}catch{}
    }
    Check(id);
    if(target==null||target.value!="0"){State("Ouvrez une seule Calculatrice en mode standard, à zéro, sur l’écran principal.","!");return;}
    result.Text="0";State("0 vérifié · Connexion privée à Freefall…","");
    var box=target.box;var point=overlay.PointFromScreen(new Point(box.X+box.Width/2,box.Y+box.Height/2));
    if(!new Rect(0,0,overlay.Width,overlay.Height).Contains(point))throw new Exception();
    var psi=new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Programs\Freefall\brain\python\python.exe"),"-IB bridge.py"){
     WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
    var p=bridge=Process.Start(psi);p.BeginErrorReadLine();
    if(await p.StandardOutput.ReadLineAsync()!="READY")throw new Exception("ready");
    Check(id);State("Touche « Sept » trouvée · Appui en attente.","");
    await Fly(point,id);
    var current=await Task.Run(()=>Read());Check(id);
    if(!target.Same(current)||current.value!="0")throw new Exception("changed");
    await Dispatcher.Yield(DispatcherPriority.Background);Check(id);
    sent=true;p.StandardInput.WriteLine("GO");
    if(await p.StandardOutput.ReadLineAsync()!="SENT")throw new Exception();
    Check(id);State("Un appui transmis · Vérification…","");
    await Task.Delay(850);Check(id);
    var after=await Task.Run(()=>Read());Check(id);
    if(!target.Same(after)||after.value!="7")throw new Exception();
    Disconnect();result.Text="7";sent=false;State("Vérifié · La Calculatrice affiche 7.","✓");
   }
   await Task.Delay(850);
  }catch{if(generation==id)State(sent?"Résultat incertain · Aucun nouvel essai.":"Cible modifiée ou Freefall indisponible. Arrêt.","!");}
  finally{if(generation==id){Disconnect();flying=false;ClearTrail();Lock(false);}}
 }
}


