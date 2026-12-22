using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

// Only WM_HOTKEY wakes a hidden panel. No keyboard hook or background recording.
partial class Companion {
 const int OpenId = 0x4640, TalkId = 0x4641, HotKeyMessage = 0x0312;
 const uint CtrlAltOnce = 0x4003;
 [DllImport("user32.dll", SetLastError=true)]
 static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
 [DllImport("user32.dll")]
 static extern bool UnregisterHotKey(IntPtr window, int id);
 IntPtr windowHandle;
 HwndSource source;
 Forms.NotifyIcon tray;
 System.Drawing.Icon trayIcon;
 Forms.ContextMenuStrip trayMenu;
 bool openRegistered, voiceRegistered, globalVoice, transcribing, disposed;
 long openedAt;
 static bool ModifiersDown(){return GetAsyncKeyState(17)<0 && GetAsyncKeyState(18)<0;}
 void SetupDesktop(){
  windowHandle=new WindowInteropHelper(this).Handle;
  source=HwndSource.FromHwnd(windowHandle);
  source.AddHook(ReceiveShortcut);
  string shortcut="Ctrl + Alt + F";
  openRegistered=RegisterHotKey(windowHandle,OpenId,CtrlAltOnce,0x46);
  if(!openRegistered){
   shortcut="Ctrl + Maj + F8";
   openRegistered=RegisterHotKey(windowHandle,OpenId,0x4006,0x77);
  }
  ((TextBlock)panel.FindName("openKeys")).Text=openRegistered?shortcut:"Icône près de l’horloge";
  key.SelectionChanged+=(s,e)=>RegisterVoice();
  RegisterVoice();

  using(var stream=typeof(Companion).Assembly.GetManifestResourceStream("Freefall.ico")){
   trayIcon=new System.Drawing.Icon(stream,32,32);
   Icon=Imaging.CreateBitmapSourceFromHIcon(trayIcon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
  }
  trayMenu=new Forms.ContextMenuStrip();
  trayMenu.Items.Add("Afficher Freefall",null,(s,e)=>ShowPanel());
  trayMenu.Items.Add("Arrêter la commande",null,(s,e)=>Stop());
  trayMenu.Items.Add(new Forms.ToolStripSeparator());
  trayMenu.Items.Add("Quitter Freefall",null,(s,e)=>Close());
  tray=new Forms.NotifyIcon{Icon=trayIcon,Text=openRegistered?"Freefall · "+shortcut:"Freefall · Ouvrir",ContextMenuStrip=trayMenu,Visible=true};
  tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)ShowPanel();};
  Btn("hide").Click+=(s,e)=>HidePanel();
 }
 void RegisterVoice(){
  if(voiceRegistered)UnregisterHotKey(windowHandle,TalkId);
  voiceRegistered=RegisterHotKey(windowHandle,TalkId,CtrlAltOnce,(uint)(119+key.SelectedIndex));
  ((TextBlock)panel.FindName("voiceKeys")).Text=voiceRegistered?"Ctrl + Alt +":"Panneau seul";
  ((TextBlock)panel.FindName("voiceLabel")).Text=voiceRegistered?"Parler":"Indisponible";
 }
 IntPtr ReceiveShortcut(IntPtr h,int message,IntPtr id,IntPtr data,ref bool handled){
  if(message!=HotKeyMessage||disposed)return IntPtr.Zero;
  if(id.ToInt32()==OpenId&&openRegistered){
   handled=true;
   if(IsVisible&&IsActive&&!busy)HidePanel();else ShowPanel();
  }else if(id.ToInt32()==TalkId&&voiceRegistered){
   handled=true;
   if(!busy&&ModifiersDown()&&GetAsyncKeyState(119+key.SelectedIndex)<0){
    ShowPanel();
    if(IsVisible&&ModifiersDown()&&GetAsyncKeyState(119+key.SelectedIndex)<0){
     globalVoice=held=true;
     Listen();
    }
   }
  }
  return IntPtr.Zero;
 }
 void ShowPanel(){
  if(disposed||overlay==null)return;
  CaptureTarget();
  if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
  if(!IsVisible)Show();
  var area=SystemParameters.WorkArea;
  if(!busy){
   Left=Math.Max(area.Left,Math.Min(Left,area.Right-Width));
   Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-ActualHeight));
  }
  Activate();
  if(!overlay.IsVisible)overlay.Show();
  if(!timer.IsEnabled){
   held=GetAsyncKeyState(119+key.SelectedIndex)<0;
   esc=GetAsyncKeyState(27)<0;
   timer.Start();
   Place(Home());
  }
  if(!busy){command.Focus();command.SelectAll();}
 }
 void HidePanel(){
  pending=null;if(busy)Stop();
  timer.Stop();overlay.Hide();Hide();
 }
 void CloseDesktop(){
  disposed=true;
  if(openRegistered)UnregisterHotKey(windowHandle,OpenId);
  if(voiceRegistered)UnregisterHotKey(windowHandle,TalkId);
  if(source!=null)source.RemoveHook(ReceiveShortcut);
  if(tray!=null){tray.Visible=false;tray.Dispose();}
  if(trayMenu!=null)trayMenu.Dispose();
  if(trayIcon!=null)trayIcon.Dispose();
 }
}
