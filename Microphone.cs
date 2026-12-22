using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Globalization;
using System.Speech.Recognition;
using System.Speech.AudioFormat;

// PCM16 mono in 50 ms blocks. No temporary file or network service.
sealed class Microphone : IDisposable {
 [StructLayout(LayoutKind.Sequential, Pack=2)]
 struct WaveFormat {
  public ushort tag, channels;
  public uint rate, bytesPerSecond;
  public ushort align,bits,extra;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Caps {
  public ushort manufacturer,product;
  public uint version;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
  public uint formats;
  public ushort channels,reserved;
 }
 [StructLayout(LayoutKind.Sequential)]
 struct Header {
  public IntPtr data;
  public uint length,recorded;
  public IntPtr user;
  public uint flags,loops;
  public IntPtr next,reserved;
 }
 [DllImport("winmm.dll")] static extern uint waveInGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)] static extern uint waveInGetDevCaps(UIntPtr device,out Caps caps,uint size);
 [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr h,int device,ref WaveFormat fmt,IntPtr callback,IntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr h,IntPtr p,uint size);
 [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr h,IntPtr p,uint size);
 [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr h,IntPtr p,uint size);
 [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr h);
 [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr h);
 [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr h);
 const int Block=1600;
 static readonly int Size=Marshal.SizeOf(typeof(Header));
 IntPtr handle,headers,pcm;
 int prepared,scanned;
 public int Peak {get;private set;}
 public int Blocks {get{return scanned;}}
 public static string[] Devices(){
  var names=new List<string>{"Micro par défaut"};
  for(uint i=0;i<waveInGetNumDevs();i++){
   Caps c;names.Add(waveInGetDevCaps((UIntPtr)i,out c,(uint)Marshal.SizeOf(typeof(Caps)))==0?c.name:"Indisponible");
  }
  return names.ToArray();
 }
 static void Check(uint code){if(code!=0)throw new IOException("Entrée audio indisponible ("+code+").");}
 IntPtr At(int n){return IntPtr.Add(headers,n*Size);}
 public Microphone(int device,int seconds=15){
  if(seconds<1||seconds>15)throw new ArgumentOutOfRangeException("seconds");
  int count=seconds*20;
  var fmt=new WaveFormat{tag=1,channels=1,rate=16000,bytesPerSecond=32000,align=2,bits=16};
  Check(waveInOpen(out handle,device,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
  try{
   pcm=Marshal.AllocHGlobal(Block*count);
   headers=Marshal.AllocHGlobal(Size*count);
   for(int i=0;i<count;i++){
    var header=new Header{data=IntPtr.Add(pcm,i*Block),length=Block};
    Marshal.StructureToPtr(header,At(i),false);
    Check(waveInPrepareHeader(handle,At(i),(uint)Size));prepared++;
    Check(waveInAddBuffer(handle,At(i),(uint)Size));
   }
   Check(waveInStart(handle));
  }catch{Dispose();throw;}
 }
 public int Level(){
  int peak=0;
  while(handle!=IntPtr.Zero&&scanned<prepared){
   var header=(Header)Marshal.PtrToStructure(At(scanned),typeof(Header));
   if((header.flags&1)==0||header.recorded==0)break;
   for(int j=0;j+1<Math.Min(Block,header.recorded);j+=2)
    peak=Math.Max(peak,Math.Abs((int)Marshal.ReadInt16(header.data,j)));
   scanned++;
  }
  Peak=Math.Max(peak,Peak);
  return peak;
 }
 public byte[] Finish(){
  try{
   Check(waveInReset(handle));Level();
   int bytes=0;
   for(int i=0;i<prepared;i++){
    var h=(Header)Marshal.PtrToStructure(At(i),typeof(Header));
    bytes+=(int)Math.Min((uint)Block,h.recorded);if(h.recorded<Block)break;
   }
   var data=new byte[bytes];if(bytes>0)Marshal.Copy(pcm,data,0,bytes);
   return data;
  }finally{Dispose();}
 }
 public void Dispose(){
  if(handle==IntPtr.Zero)return;
  waveInReset(handle);
  for(int i=0;i<prepared;i++)waveInUnprepareHeader(handle,At(i),(uint)Size);
  if(waveInClose(handle)!=0)return;
  handle=IntPtr.Zero;
  if(headers!=IntPtr.Zero)Marshal.FreeHGlobal(headers);
  if(pcm!=IntPtr.Zero)Marshal.FreeHGlobal(pcm);
 }
}
static class FrenchSpeech {
 public static SpeechRecognitionEngine Engine(string[] commands){
  var fr=new CultureInfo("fr-FR");
  var engine=new SpeechRecognitionEngine(fr);
  try{
   var builder=new GrammarBuilder{Culture=fr};
   builder.Append(new Choices(commands.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()));
   engine.LoadGrammar(new Grammar(builder));return engine;
  }catch{engine.Dispose();throw;}
 }
 public static string Decode(byte[] pcm,string[] commands){
  try{
   if(pcm.Length<8000)return "";
   using(var stream=new MemoryStream(pcm))
   using(var engine=Engine(commands)){
    engine.SetInputToAudioStream(stream,new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
    var r=engine.Recognize();
    if(r==null||r.Confidence<.58f)return "";
    if(engine.Recognize()!=null)return "";
    return r.Text;
   }
  }finally{Array.Clear(pcm,0,pcm.Length);}
 }
}
