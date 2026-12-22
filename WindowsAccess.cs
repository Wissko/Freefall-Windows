using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;

sealed class InstalledApp {
 public string Name,Id;
 public override string ToString(){return Name;}
 public static string Words(string s){
  return Regex.Replace(s.ToLowerInvariant().Normalize(NormalizationForm.FormD),@"\p{Mn}","")
   .Normalize(NormalizationForm.FormC).Replace('’','\'');
 }
 public static string Spoken(string s){
  return Regex.Replace(Words(s),@"[^\p{L}\d]+"," ").Trim();
 }
 static bool Eligible(string name){
  return name.Length>1&&name.Length<65&&!Regex.IsMatch(Spoken(name),
    @"\b(uninstall|desinstall\w*|installer|installation|administr\w*|securite|security|password|credential\w*|passe|antivirus|defender|pare feu|firewall|windows tools|powershell|invite de commandes|terminal|regedit|authenticator|freefall|bitlocker|uac|cmd|script|recovery|recuperation|vpn|systeme|keychain|1password|bitwarden|keepass|gestionnaire des taches|remote desktop)\b");
 }
 static dynamic Folder(){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));return shell.NameSpace("shell:AppsFolder");
 }
 public static List<InstalledApp> Catalog(){
  var list=new List<InstalledApp>();
  dynamic folder=Folder();
  foreach(dynamic item in folder.Items()){
   string name=(string)item.Name,id=(string)item.Path;
   if(!String.IsNullOrWhiteSpace(id)&&!String.IsNullOrWhiteSpace(name)&&Eligible(name))
    list.Add(new InstalledApp{Name=name,Id=id});
  }
  return list.OrderBy(x=>x.Name).ToList();
 }
 public void Launch(){
  // Only dispatch the default verb on an entry resolved twice by the Windows shell.
  dynamic folder=Folder();
  foreach(dynamic item in folder.Items()){
   if((string)item.Path==Id&&(string)item.Name==Name&&Eligible(Name)){
    item.InvokeVerb();return;
   }
  }
  throw new InvalidOperationException();
 }
 public string[] Aliases(){
  switch(Spoken(Name)){
   case "bloc notes":return new[]{"bloc notes","le bloc notes","notepad"};
   case "calculatrice":return new[]{"calculatrice","la calculatrice"};
   case "google chrome":return new[]{"chrome","google chrome"};
   case "microsoft edge":return new[]{"edge","microsoft edge"};
   case "explorateur de fichiers":return new[]{"explorateur de fichiers","l explorateur","l explorateur de fichiers"};
   case "horloge":return new[]{"horloge","l horloge"};
   case "parametres":return new[]{"paramètres","les paramètres"};
   default:return new[]{Regex.Replace(Name,@"[^\p{L}\d]+"," ").Trim()};
  }
 }
}
sealed class AppWindow {
 public IntPtr Handle;
 public int Pid,FramePid,Number;
 public string Title,Program;
 public long Started;
 public override string ToString(){return (Number>0?Number+"   ":"")+Program+"  ·  "+Title;}
 delegate bool EnumWindowsProc(IntPtr h,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback,IntPtr data);
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
 [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
 [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr hwnd,out int processId);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,int cmd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr hwnd,IntPtr after,string cls,string name);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,StringBuilder title,int length);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int length);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attribute,out int result,int size);
 [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
 [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr token,int info,out int value,int size,out int returned);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int GetApplicationUserModelId(IntPtr h,ref uint size,StringBuilder result);
 static readonly int Owner=Process.GetCurrentProcess().Id;
 public static bool Unsafe(string text){
  return Regex.IsMatch(InstalledApp.Spoken(text),@"\b(password|passcode|mot de passe|pin|authentifi\w*|authenticat\w*|security|securite|antivirus|defender|identifiant\w*|connexion|sign in|log in|login|credential\w*|administrateur|administrator|controle de compte|elevation|biometri\w*|windows hello|uac|confidentialite|autorisation\w*|unlock|deverrouill\w*|verrouill\w*|verification d identite|bitlocker|banking|banque|paiement|payment|2fa|mfa|code secret|cle d acces)\b");
 }
 public static AppWindow From(IntPtr h){
  try{
   if(h==IntPtr.Zero||!IsWindowVisible(h)||!IsWindowEnabled(h)||GetWindow(h,4)!=IntPtr.Zero)return null;
   int cloak,pid;if(DwmGetWindowAttribute(h,14,out cloak,4)==0&&cloak!=0)return null;
   GetWindowThreadProcessId(h,out pid);if(pid==0||pid==Owner)return null;
   var b=new StringBuilder(512);if(GetClassName(h,b,512)==0||Regex.IsMatch(b.ToString(),@"^(#32770|Progman|WorkerW|Shell_TrayWnd|Windows\.UI\.Core\.CoreWindow)$"))return null;
   int frame=pid;
   if(b.ToString()=="ApplicationFrameWindow"){
    IntPtr child=FindWindowEx(h,IntPtr.Zero,"Windows.UI.Core.CoreWindow",null);
    if(child==IntPtr.Zero||FindWindowEx(h,child,"Windows.UI.Core.CoreWindow",null)!=IntPtr.Zero)return null;
    GetWindowThreadProcessId(child,out pid);
   }
   if(GetWindowText(h,b,512)==0||b.Length>=511||Unsafe(b.ToString()))return null;
   using(var p=Process.GetProcessById(pid)){
    if(Regex.IsMatch(p.ProcessName,@"^(consent|credentialui\w*|securityhealth\w*|logonui|winlogon|taskmgr|regedit|mmc|powershell|cmd|windowsterminal|pwsh|conhost|keepass\w*|bitwarden|1password|systemsettings|msiexec|freefallcompanion|lockapp|smartscreen|useroobebroker|applicationverifier)$",RegexOptions.IgnoreCase))return null;
    IntPtr token;if(!OpenProcessToken(p.Handle,8,out token))return null;
    try{int elevated,bytes;if(!GetTokenInformation(token,20,out elevated,4,out bytes)||elevated!=0)return null;}
    finally{CloseHandle(token);}
    return new AppWindow{Handle=h,Pid=pid,FramePid=frame,Title=b.ToString(),Program=p.ProcessName,Started=p.StartTime.Ticks};
   }
  }catch{return null;}
 }
 public static AppWindow[] All(){
  var list=new List<AppWindow>();
  EnumWindows((h,x)=>{var w=From(h);if(w!=null)list.Add(w);return true;},IntPtr.Zero);
  return list.ToArray();
 }
 public bool Same(AppWindow other){return other!=null&&other.Handle==Handle&&other.Pid==Pid&&other.Started==Started&&other.Title==Title;}
 public void Check(){if(!Same(From(Handle)))throw new InvalidOperationException();}
 public bool Matches(InstalledApp app){
  try{
   using(var p=Process.GetProcessById(Pid)){
    var name=new StringBuilder(512);uint n=512;
    if(GetApplicationUserModelId(p.Handle,ref n,name)==0&&name.ToString()==app.Id)return true;
   }
  }catch{}
  if(Program.Equals(app.Id,StringComparison.OrdinalIgnoreCase))return true;
  if(app.Id=="Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"&&Program=="CalculatorApp")return true;
  return app.Aliases().Any(s=>InstalledApp.Spoken(s)==InstalledApp.Spoken(Program));
 }
 public void Change(int action){
  Check();
  if(action==1){
   if(IsIconic(Handle))ShowWindowAsync(Handle,9);
   SetForegroundWindow(Handle);
  }else if(action==3||action==6||action==9)ShowWindowAsync(Handle,action);
  else throw new InvalidOperationException();
 }
 public bool Verified(int action){
  Check();return action==1?GetForegroundWindow()==Handle:action==6?IsIconic(Handle):action==3?IsZoomed(Handle)&&!IsIconic(Handle):!IsZoomed(Handle)&&!IsIconic(Handle);
 }
}
sealed class VisibleControl {
 public AppWindow Window;
 public int[] Runtime;
 public string Name,Id;
 public Rect Bounds;
 public int Number,Pid;
 public bool PaintZoom{get{return Window.Program.Equals("mspaint",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(InstalledApp.Spoken(Name),"^zoom (avant|arriere)$");}}
 public double? ZoomValue(){
  if(!PaintZoom)return null;
  try{
   var sliders=Root(Window).FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Slider));
   var match=sliders.Cast<AutomationElement>().Single(x=>x.Current.ProcessId==Pid&&!x.Current.IsPassword&&InstalledApp.Spoken(x.Current.Name).Contains("zoom"));
   return ((RangeValuePattern)match.GetCurrentPattern(RangeValuePattern.Pattern)).Current.Value;
  }catch{return null;}
 }
 public override string ToString(){return Number+"   "+Name;}
 static bool Allowed(string name){
  return !String.IsNullOrWhiteSpace(name)&&name.Length<=64&&!name.Any(char.IsControl)&&!AppWindow.Unsafe(name)&&
   !Regex.IsMatch(InstalledApp.Spoken(name),@"\b(delete|supprim\w*|effac\w*|retirer|remove|send|envoy\w*|publier|partager|acheter|payer|pay|buy|install\w*|autoriser|allow|accept\w*|valider|confirmer|signer|desinstall\w*|transfer\w*|fermer|close|quitter|enregistrer|save|reset|reinitialis\w*|execute\w*|run|submit|order|checkout|passer commande|s abonner|abonnement)\b");
 }
 static AutomationElement Root(AppWindow w){
  w.Check();if(AppWindow.IsIconic(w.Handle))throw new InvalidOperationException();
  var root=AutomationElement.FromHandle(w.Handle);
  if(root.Current.ProcessId!=w.FramePid||root.Current.IsPassword||root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsPasswordProperty,true))!=null)
   throw new InvalidOperationException();
  return root;
 }
 static readonly System.Windows.Automation.Condition Roles=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
  new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.TabItem),
  new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem));
 static VisibleControl Describe(AutomationElement el,AppWindow w){
  var c=el.Current;
  if(c.IsPassword||!c.IsEnabled||c.IsOffscreen||c.ProcessId!=w.Pid||!Allowed(c.Name))return null;
  var box=c.BoundingRectangle;
  if(box.IsEmpty||box.Width<4||box.Height<4)return null;
  object pattern;
  if(!el.TryGetCurrentPattern(InvokePattern.Pattern,out pattern)&&!el.TryGetCurrentPattern(SelectionItemPattern.Pattern,out pattern))return null;
  return new VisibleControl{Window=w,Runtime=el.GetRuntimeId(),Id=c.AutomationId,Bounds=box,Name=c.Name,Pid=c.ProcessId};
 }
 public static VisibleControl[] Scan(AppWindow w){
  var root=Root(w);
  var list=new List<VisibleControl>();
  foreach(AutomationElement el in root.FindAll(TreeScope.Descendants,Roles)){
   try{
    var c=Describe(el,w);if(c==null)continue;
    c.Number=list.Count+1;list.Add(c);if(list.Count==50)break;
   }catch(ElementNotAvailableException){}
  }
  w.Check();return list.ToArray();
 }
 public Action Resolve(){
  var root=Root(Window);
  var condition=new AndCondition(Roles,new PropertyCondition(AutomationElement.NameProperty,Name));
  var hits=root.FindAll(TreeScope.Descendants,condition).Cast<AutomationElement>().Where(x=>x.GetRuntimeId().SequenceEqual(Runtime)).ToList();
  if(hits.Count!=1)throw new InvalidOperationException();
  var el=hits[0];var current=Describe(el,Window);
  if(current==null||current.Id!=Id||current.Bounds!=Bounds||current.Name!=Name||current.Pid!=Pid)throw new InvalidOperationException();
  object pattern;
  if(el.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))return ((InvokePattern)pattern).Invoke;
  return ((SelectionItemPattern)el.GetCurrentPattern(SelectionItemPattern.Pattern)).Select;
 }
}
