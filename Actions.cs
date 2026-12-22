using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;

partial class Companion {
 ComboBox devices,windows,buttons,programs;
 ProgressBar level;
 List<InstalledApp> catalog=new List<InstalledApp>();
 VisibleControl[] controls=new VisibleControl[0];
 bool syncing;
 static readonly string[] numbers=("zéro un deux trois quatre cinq six sept huit neuf dix onze douze treize quatorze quinze seize dix-sept dix-huit dix-neuf vingt vingt-et-un vingt-deux vingt-trois vingt-quatre vingt-cinq vingt-six vingt-sept vingt-huit vingt-neuf trente trente-et-un trente-deux trente-trois trente-quatre trente-cinq trente-six trente-sept trente-huit trente-neuf quarante quarante-et-un quarante-deux quarante-trois quarante-quatre quarante-cinq quarante-six quarante-sept quarante-huit quarante-neuf cinquante").Split(' ');
 static readonly Dictionary<string,int> sizes=new Dictionary<string,int>{
  {"agrandis la fenetre",3},{"agrandis",3},{"reduis la fenetre",6},{"reduis",6},
  {"restaure la fenetre",9},{"restaure",9},{"affiche la fenetre",1},{"revient a la fenetre",1},{"reviens a la fenetre",1}};
 AppWindow WindowTarget{get{return windows.SelectedItem as AppWindow;}}
 static string Words(string s){return InstalledApp.Spoken(s);}
 void SetupActions(){
  windows=(ComboBox)panel.FindName("windows");buttons=(ComboBox)panel.FindName("buttons");
  programs=(ComboBox)panel.FindName("programs");devices=(ComboBox)panel.FindName("devices");
  level=(ProgressBar)panel.FindName("level");
  devices.ItemsSource=Microphone.Devices();devices.SelectedIndex=0;
  try{catalog=InstalledApp.Catalog();}catch{State("Menu Démarrer indisponible. Choisissez une fenêtre.","!");}
  programs.ItemsSource=catalog;
  ((TextBlock)panel.FindName("catalog")).Text=catalog.Count+" applications";
  programs.SelectionChanged+=(s,e)=>{var app=programs.SelectedItem as InstalledApp;if(app!=null&&!busy){command.Text="Ouvre "+app.Name;command.Focus();}};
  windows.SelectionChanged+=(s,e)=>{
   if(!busy&&FindControl(Words(command.Text))!=null)command.Clear();
   controls=new VisibleControl[0];buttons.ItemsSource=controls;pending=null;
   if(!busy&&WindowTarget!=null)State("Cible · "+WindowTarget.Program+"\nDites « Agrandis la fenêtre » ou « Montre les boutons ».","");};
  windows.DropDownOpened+=(s,e)=>RefreshWindows(IntPtr.Zero);
  buttons.SelectionChanged+=(s,e)=>{var c=buttons.SelectedItem as VisibleControl;if(c!=null&&!busy&&!syncing)command.Text="Bouton "+c.Number;};
  Btn("scan").Click+=async(s,e)=>await ScanButtons();
  Btn("meter").Click+=(s,e)=>TestLevel();
  Btn("speak").PreviewMouseLeftButtonDown+=(s,e)=>{
   if(!busy&&Btn("speak").CaptureMouse()){e.Handled=true;byMouse=true;Listen();}
  };
  Btn("speak").PreviewMouseLeftButtonUp+=(s,e)=>{if(byMouse){e.Handled=true;Release();}};
  Btn("speak").LostMouseCapture+=(s,e)=>{if(byMouse&&record!=null)Stop();};
  command.TextChanged+=(s,e)=>{pending=null;if(!busy){
   var app=programs.SelectedItem as InstalledApp;
   if(app!=null&&FindApp(Words(command.Text))!=app)programs.SelectedIndex=-1;
   result.Text="";PreviewAction();}};
  Btn("real").Click+=async(s,e)=>await Execute();
 }
 void RefreshWindows(IntPtr preferred){
  if(windows==null||busy)return;
  var old=WindowTarget;
  var all=AppWindow.All();
  for(int i=0;i<all.Length;i++)all[i].Number=i+1;
  var next=preferred==IntPtr.Zero?all.FirstOrDefault(x=>x.Same(old)):all.FirstOrDefault(x=>x.Handle==preferred);
  if(old!=null&&old.Same(next)&&preferred!=IntPtr.Zero)return;
  windows.ItemsSource=all;windows.SelectedItem=next;
 }
 void CaptureTarget(){
  var h=AppWindow.GetForegroundWindow();
  if(h!=windowHandle&&h!=IntPtr.Zero&&!busy)RefreshWindows(h);
 }
 IEnumerable<string> Phrases(){
  yield return phrase;yield return "Appuie sur sept";yield return "Annuler";yield return "Arrêter";
  yield return "Confirmer";yield return "Montre les boutons";yield return "Liste les boutons";
  yield return "Liste les fenêtres";yield return "Montre les fenêtres";
  for(int i=1;i<=Math.Min(windows.Items.Count,50);i++)yield return "Fenêtre "+numbers[i];
  yield return "Agrandis la fenêtre";yield return "Réduis la fenêtre";yield return "Restaure la fenêtre";yield return "Affiche la fenêtre";
  foreach(var app in catalog)foreach(string s in app.Aliases())
   if(s.Length>1){yield return "Ouvre "+s;yield return "Lance "+s;}
  foreach(var c in controls){
   yield return "Bouton "+numbers[c.Number];
   string n=Regex.Replace(c.Name,@"[^\p{L}\d]+"," ").Trim();
   if(n.Length>1&&n.Length<46)yield return "Clique sur "+n;
  }
 }
 InstalledApp FindApp(string words){
  var m=Regex.Match(words,@"^(ouvre|lance) (.+)$");if(!m.Success)return null;
  var hits=catalog.Where(a=>a.Aliases().Any(s=>Words(s)==m.Groups[2].Value)).ToArray();
  return hits.Length==1?hits[0]:null;
 }
 VisibleControl FindControl(string words){
  if(words.StartsWith("bouton ")){
   string n=words.Substring(7);return controls.FirstOrDefault(c=>n==c.Number.ToString()||n==Words(numbers[c.Number]));
  }
  if(!words.StartsWith("clique sur "))return null;
  var hits=controls.Where(c=>Words(c.Name)==words.Substring(11)).ToArray();return hits.Length==1?hits[0]:null;
 }
 bool ScanRequest(string words){return words=="montre les boutons"||words=="liste les boutons";}
 bool WindowList(string words){return words=="montre les fenetres"||words=="liste les fenetres";}
 AppWindow NumberedWindow(string words){
  if(!words.StartsWith("fenetre "))return null;
  for(int i=1;i<=Math.Min(windows.Items.Count,50);i++)
   if(words.Substring(8)==i.ToString()||words.Substring(8)==Words(numbers[i]))return windows.Items[i-1] as AppWindow;
  return null;
 }
 void ListWindows(){
  pending=null;windows.IsDropDownOpen=true;
  State("Dites « Fenêtre deux » pour sélectionner la deuxième fenêtre.","");
 }
 bool PreviewAction(){
  string words=Words(command.Text);var c=FindControl(words);var a=FindApp(words);
  string target=WindowTarget==null?"aucune":WindowTarget.Program;
  syncing=true;buttons.SelectedItem=c;syncing=false;
  if(WindowList(words)){State("Afficher les fenêtres disponibles sur ce bureau.","");return false;}
  if(NumberedWindow(words)!=null){State("Sélectionner la fenêtre · "+NumberedWindow(words).Program,"");return false;}
  if(c!=null){
   bool zoom=c.PaintZoom;
   State("Appui · "+target+" · "+c.Number+" · "+c.Name+(zoom?"":"\nCliquez sur « Autoriser l’action » pour cet appui."),"Ⅱ");return zoom;
  }
  if(Valid(command.Text)){State("Calculatrice · Un appui sur 7 à confirmer.","Ⅱ");return true;}
  if(a!=null){
   bool simple=Regex.IsMatch(Words(a.Name),@"^(calculatrice|bloc notes|paint|horloge|photos|explorateur de fichiers|google chrome|microsoft edge|word|excel|spotify)$");
   State("Ouverture · "+a.Name+(simple?"":"\nCliquez sur « Autoriser l’action » pour ouvrir."),"Ⅱ");return simple;
  }
  if(sizes.ContainsKey(words)||ScanRequest(words)){
   State(WindowTarget==null?"Choisissez d’abord une fenêtre cible.":"Fenêtre · "+target+" · "+command.Text,"Ⅱ");return WindowTarget!=null;
  }
  State(words==""?"Dites « Ouvre la calculatrice » ou choisissez une application.":"Commande inconnue ou ambiguë. Choisissez une application ou un bouton numéroté.","");return false;
 }
 async Task ScanButtons(){
  if(busy)return;
  var w=WindowTarget;if(w==null){State("Choisissez une fenêtre visible dans la liste.","!");return;}
  if(FindControl(Words(command.Text))!=null)command.Clear();
  int id=++generation;Lock(true);pending=null;result.Text="";
  controls=new VisibleControl[0];buttons.ItemsSource=controls;
  State("Lecture des boutons visibles · "+w.Program,"");
  try{
   var task=Task.Run(()=>VisibleControl.Scan(w));
   if(await Task.WhenAny(task,Task.Delay(5000))!=task)throw new TimeoutException();
   var list=await task;Check(id);w.Check();
   controls=list;buttons.ItemsSource=list;
   if(list.Length==0){State("Aucun bouton compatible. Essayez une autre fenêtre.","!");return;}
   State(list.Length+" cibles · Dites « Bouton un » ou « Clique sur "+list[0].Name+" ».","");
   buttons.IsDropDownOpen=false;
  }catch{if(generation==id)State("Cible protégée, modifiée ou indisponible. Restaurez la fenêtre avant la lecture.","!");}
  finally{if(id==generation){Lock(false);if(controls.Length>0)buttons.IsDropDownOpen=true;}}
 }
 async Task Execute(){
  if(busy)return;
  pending=null;
  var text=command.Text;string words=Words(text);int change;
  if(WindowList(words)){ListWindows();return;}
  var numbered=NumberedWindow(words);
  if(numbered!=null){
   windows.IsDropDownOpen=false;
   if(!numbered.Same(AppWindow.From(numbered.Handle))){State("La fenêtre a changé. Redemandez la liste.","!");return;}
   windows.SelectedItem=numbered;
   command.Text="Affiche la fenêtre";PreviewAction();return;
  }
  if(Valid(text)){await Run(true);return;}
  if(ScanRequest(words)){await ScanButtons();return;}
  var app=FindApp(words);var control=FindControl(words);var w=WindowTarget;
  if(app==null&&(w==null||(!sizes.ContainsKey(words)&&control==null))){PreviewAction();return;}
  int id=++generation;Lock(true);sent=false;result.Text="";
  try{
   State("Action en attente · "+(app!=null?app.Name:w.Program),"Ⅱ");
   await Task.Delay(550);Check(id);
   if(app!=null){
    var before=AppWindow.All();
    var existing=before.Where(x=>x.Matches(app)).ToArray();
    if(existing.Length>1){State("Plusieurs fenêtres. Sélectionnez-en une et dites « Affiche la fenêtre ».","Ⅱ");return;}
    if(existing.Length==1){
     var active=existing[0];active.Change(1);sent=true;
     await Task.Delay(500);Check(id);active.Check();
     windows.ItemsSource=existing;windows.SelectedItem=active;
     if(active.Verified(1))State("Au premier plan · "+app.Name,"✓");
     else State(app.Name+" est déjà ouverte. Windows a conservé le premier plan.","Ⅱ");
     return;
    }
    Check(id);app.Launch();sent=true;
    State("Ouverture demandée · "+app.Name,"");
    for(int i=0;i<40;i++){
     await Task.Delay(200);Check(id);
     var found=AppWindow.From(AppWindow.GetForegroundWindow());
     if(found!=null&&found.Matches(app)){
      windows.ItemsSource=new[]{found};windows.SelectedItem=found;
      State("Au premier plan · "+app.Name,"✓");return;
     }
     if(i%5==4){
      var opened=AppWindow.All().Where(x=>x.Matches(app)&&!before.Any(old=>old.Handle==x.Handle)).ToArray();
      if(opened.Length==1){
       windows.ItemsSource=opened;windows.SelectedItem=opened[0];
       State("Fenêtre ouverte · "+app.Name,"✓");return;
      }
     }
    }
    State("Ouverture demandée · Fenêtre non vérifiée. Aucun nouvel essai.","Ⅱ");return;
   }
   if(sizes.TryGetValue(words,out change)){
    w.Change(change);sent=true;await Task.Delay(550);Check(id);
    if(!w.Verified(change))throw new InvalidOperationException();
    State("Vérifié · "+text+" · "+w.Program,"✓");return;
   }
   if(control==null||!w.Same(control.Window))throw new InvalidOperationException();
   w.Check();w.Change(1);await Task.Delay(350);Check(id);
   if(!w.Verified(1)){State("Activez la fenêtre cible, rappelez Freefall puis réessayez.","!");return;}
   var box=control.Bounds;var pt=overlay.PointFromScreen(new Point(box.X+box.Width/2,box.Y+box.Height/2));
   if(!new Rect(0,0,overlay.Width,overlay.Height).Contains(pt)||new Rect(Left,Top,ActualWidth,ActualHeight).Contains(pt)){
    State("Cible masquée. Déplacez le panneau ou placez la fenêtre sur l’écran principal.","!");return;
   }
   var beforeZoom=await Task.Run(()=>control.ZoomValue());Check(id);
   State("Cible · "+control.Name,"");await Fly(pt,id);
   var action=await Task.Run(()=>control.Resolve());Check(id);
   await Dispatcher.Yield(DispatcherPriority.Background);Check(id);
   if(!w.Verified(1))throw new InvalidOperationException();
   sent=true;controls=new VisibleControl[0];buttons.ItemsSource=controls;
   await Task.Run(()=>{if(!w.Verified(1)||System.Threading.Volatile.Read(ref generation)!=id)throw new OperationCanceledException();action();});
   Check(id);State("Appui transmis · "+control.Name+". Vérifiez le résultat dans l’application.","");
   await Task.Delay(650);Check(id);
   if(beforeZoom.HasValue){
    var zoom=await Task.Run(()=>control.ZoomValue());Check(id);
    if(zoom.HasValue&&(Words(control.Name)=="zoom avant"?zoom>beforeZoom:zoom<beforeZoom))
     State("Zoom vérifié dans Paint · "+beforeZoom+" % → "+zoom+" %","✓");
    else State("Zoom non vérifié. Aucun nouvel essai.","Ⅱ");
   }
  }catch{if(generation==id)State(sent?"Résultat incertain. Aucun nouvel essai.":"Cible modifiée, protégée ou introuvable. Action interrompue.","!");}
  finally{if(generation==id){sent=false;flying=false;ClearTrail();Lock(false);}}
 }
}
