using System;
using System.IO;
using System.Drawing;
class Check {
 [STAThread]public static void Main(){ try{Run();}catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message);Console.WriteLine(e.StackTrace);Environment.ExitCode=1;}} static void Run(){
  using(var theme=new Theme()){
    new Settings(Path.Combine(Environment.CurrentDirectory,"SilkTest-"+Guid.NewGuid().ToString("N"))).Test(theme);
    Console.WriteLine("Apply / switch / restore OK");
    using(var b=new Bitmap(128*8,128*4*((SetInfo.Id.Length+1)/2)))using(var g=Graphics.FromImage(b)){
      g.Clear(Color.FromArgb(56,60,68));
      for(int k=0;k<SetInfo.Id.Length;k++)for(int i=0;i<16;i++){
        int x=(k%2*4+i%4)*128,y=(k/2*4+i/4)*128;
        if((i%4+i/4)%2==0)g.FillRectangle(Brushes.FloralWhite,x,y,128,128);
        foreach(int n in SetInfo.Sizes){
          using(var c=new NativeCursor(theme.PathOf(k,i),n)){
            if(n==128)c.Check(n,i==2?12:1,g,x,y);
            else using(var buf=new Bitmap(n,n))using(var gfx=Graphics.FromImage(buf))c.Check(n,i==2?12:1,gfx,0,0);
          }
        }
        theme.Get(k,i,96);
        for(int j=0;j<(i==2?12:1);j++)theme.Art(k,i,j);
      }
      b.Save("build/check.png",System.Drawing.Imaging.ImageFormat.Png);
    }
    Console.WriteLine((SetInfo.Id.Length*16)+" states x 6 sizes OK");
  }
 }
}
