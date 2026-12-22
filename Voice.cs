using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

partial class Companion {
 Microphone record;
 bool byMouse,meterOnly;
 string pending;
 long deadline;
 void CloseMic(){
  var m=record;record=null;if(m!=null)m.Dispose();
  byMouse=false;globalVoice=false;transcribing=false;meterOnly=false;
  Btn("speak").ReleaseMouseCapture();Btn("speak").Content="Maintenir pour parler";
  mic.Text="Micro fermé";mic.Foreground=Brushes.DimGray;level.Value=0;
 }
 void TestLevel(){
  if(busy)return;
  pending=null;Lock(true);++generation;result.Text="";
  try{
   meterOnly=true;
   record=new Microphone(devices.SelectedIndex-1,3);
   openedAt=clock.ElapsedMilliseconds;
   mic.Text="● Micro ouvert";mic.Foreground=Brushes.OrangeRed;
   State("Test de niveau · Parlez pendant 3 secondes. Aucune transcription.","");
  }catch{CloseMic();Lock(false);State("Micro indisponible. Vérifiez le périphérique et les autorisations.","!");}
 }
 void FinishLevel(){
  int peak=record.Peak;
  CloseMic();Lock(false);
  if(peak==0){State("Micro fermé · Aucun signal mesuré.","!");return;}
  string db=(20*Math.Log10(peak/32768.0)).ToString("F1");
  State("Micro fermé · Crête "+db+" dBFS · "+(peak>=32760?"Saturation possible":peak<328?"Son faible":"Signal détecté")+". Aucune transcription.","");
 }
 void Listen(){
  if(busy)return;
  openedAt=clock.ElapsedMilliseconds;
  Lock(true);++generation;result.Text="";
  try{
   record=new Microphone(devices.SelectedIndex-1);
   mic.Text="● Micro ouvert";mic.Foreground=Brushes.OrangeRed;
   Btn("speak").Content="Relâcher pour transcrire";
   State("Écoute · 15 secondes maximum. Relâchez pour terminer.","");
  }catch{CloseMic();Lock(false);pending=null;State("Micro indisponible. Vérifiez le périphérique et l’accès au microphone dans Windows.","!");}
 }
 async void Release(){
  if(record==null||transcribing)return;
  int id=generation;transcribing=true;
  var m=record;record=null;
  try{
   var data=m.Finish();CloseMic();transcribing=true;
   if(data.Length<8000||m.Peak<90){
    Array.Clear(data,0,data.Length);pending=null;command.Clear();
    State("Son trop faible ou trop court. Vérifiez le micro sélectionné.","!");return;
   }
   State("Micro fermé · Transcription locale…","");
   var vocabulary=Phrases().ToArray();
   var text=await Task.Run(()=>FrenchSpeech.Decode(data,vocabulary));Check(id);
   transcribing=false;Lock(false);await ReceiveText(text);
  }catch{if(generation==id){pending=null;command.Clear();State("Transcription indisponible. Vérifiez le moteur vocal Windows fr-FR.","!");}}
  finally{if(generation==id){CloseMic();Lock(false);}}
 }
 async Task ReceiveText(string text){
  string words=Words(text);
  if(words=="annuler"||words=="arreter"){pending=null;command.Clear();Stop();return;}
  if(words=="confirmer"){
   bool ok=pending!=null&&pending==command.Text&&clock.ElapsedMilliseconds<=deadline;
   pending=null;
   if(ok)await Execute();else State("Aucune commande vocale confirmable. Vérifiez la cible dans le panneau.","!");
   return;
  }
  pending=null;command.Text=text;
  if(text==""){State("Phrase incertaine. Réessayez en une seule phrase.","!");return;}
  if(WindowList(words)){ListWindows();return;}
  if(NumberedWindow(words)!=null){
   await Execute();
   if(command.Text!="Affiche la fenêtre")return;
   text=command.Text;
  }
  if(PreviewAction()){
   pending=text;deadline=clock.ElapsedMilliseconds+25000;
   status.Text+="\nDites « Confirmer » dans les 25 s ou cliquez sur Autoriser.";
  }
 }
}
