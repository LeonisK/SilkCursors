using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;

// Compile sprite cells directly into Windows DIB cursors and animated cursor frames.
class Pack {
 const int W=184, H=180;
 static int[] xs={157,412,668,923},ys={337,619,901,1183};
 static string[] atlas={"ef77a6","c6f36e","c5b3ef","652ac7"};
 // Coordinates are relative to the poster, except for centered resizing roles.
 static int[][] hx={
 new[]{92,360,612,867,101,357,590,876,157,412,668,847,157,412,607,846},
 new[]{89,363,609,859,103,348,599,864,157,412,668,859,160,412,592,854},
 new[]{88,355,607,859,101,350,590,867,157,412,668,851,148,412,591,851},
 new[]{85,349,607,865,105,353,590,872,157,412,668,852,157,412,598,845}};
 static int[][] hy={
 new[]{259,277,276,277,565,562,540,559,901,900,901,823,1183,1183,1105,1105},
 new[]{259,277,277,277,559,559,541,559,901,906,901,824,1183,1183,1106,1105},
 new[]{259,277,276,277,559,559,541,557,901,899,901,824,1183,1183,1107,1105},
 new[]{259,277,278,277,559,559,540,559,901,899,901,823,1183,1183,1105,1106}};
 static int Min(Color c){return Math.Min(c.R,Math.Min(c.G,c.B));}
 static int Unmatte(int c, int a){return Math.Max(0,(c-255+a)*255/a);}
 static Bitmap Sprite(Bitmap sheet,int k,int i,int f){
   int x0=xs[i%4]-W/2, y0=ys[i/4]-H/2;
   Bitmap sprite=new Bitmap(W,H);
   bool[,] outside=new bool[W,H];
   Queue<Point> q=new Queue<Point>(); q.Enqueue(new Point(0,0));
   while(q.Count>0){
     Point p=q.Dequeue();int x=p.X,y=p.Y;
     if(x<0||x>=W||y<0||y>=H||outside[x,y]) continue;
     Color c=sheet.GetPixel(x0+x,y0+y);
     if(Min(c)<128)continue;
     outside[x,y]=true;
     q.Enqueue(new Point(x-1,y));q.Enqueue(new Point(x+1,y));q.Enqueue(new Point(x,y-1));q.Enqueue(new Point(x,y+1));
   }
   for(int y=1;y<H-1;y++)for(int x=1;x<W-1;x++){
     if(i==2 && Math.Abs(x+x0-hx[k][i])<=21 && Math.Abs(y+y0-hy[k][i])<=22) continue;
     Color c=sheet.GetPixel(x0+x,y0+y);
     if(outside[x,y]||outside[x-1,y]||outside[x+1,y]||outside[x,y-1]||outside[x,y+1]){
        int a=Math.Min(255,Math.Max(0,(239-Min(c))*255/205));
        if(a==0)continue;
        c=Color.FromArgb(a,Unmatte(c.R,a),Unmatte(c.G,a),Unmatte(c.B,a));
     }
     sprite.SetPixel(x,y,c);
   }
   if(i==2){
     Color tint=Color.FromArgb(new[]{0x28344c,0x9e2637,0x1b1622,0x915325}[k]|unchecked((int)0xff000000));
     using(Graphics g=Graphics.FromImage(sprite)){
       g.SmoothingMode=SmoothingMode.AntiAlias;
       for(int t=0;t<12;t++){
         double ang=(t+f)*Math.PI/6;
         float radius=2.4f+1.4f*t/11;
         using(var b=new SolidBrush(Color.FromArgb(50+18*t,tint)))
           g.FillEllipse(b,hx[k][i]-x0+16*(float)Math.Cos(ang)-radius,hy[k][i]-y0+16*(float)Math.Sin(ang)-radius,radius*2,radius*2);
       }
     }
   }
   return sprite;
 }
 static byte[] Bytes(Action<BinaryWriter> fn){
   using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){fn(w);w.Flush();return ms.ToArray();}
 }
 static int num=6;
 static Bitmap Scale(Bitmap src,int n){
   var bmp=new Bitmap(n,n);
   using(Graphics g=Graphics.FromImage(bmp)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.PixelOffsetMode=PixelOffsetMode.Half;
     int side=(n*num+3)/6;int inset=(n-side)/2;
     g.DrawImage(src,new Rectangle(inset,inset,side,side),0,-2,W,W,GraphicsUnit.Pixel);
   }
   // A fine light keyline keeps the silhouette readable against dark surfaces.
   using(Bitmap copy=(Bitmap)bmp.Clone()){
     for(int y=1;y<n-1;y++)for(int x=1;x<n-1;x++){
       var p=copy.GetPixel(x,y);
       if(p.A==255) continue;
       int m=0;
       for(int yy=-1;yy<=1;yy++)for(int xx=-1;xx<=1;xx++)
         m=Math.Max(m,(int)copy.GetPixel(x+xx,y+yy).A);
       int edge=(int)(m*(255-p.A)/255.0*(n<=48?.55:.8));
       if(edge<1)continue;
       int a=p.A+edge;
       bmp.SetPixel(x,y,Color.FromArgb(a,(p.R*p.A+edge*255)/a,(p.G*p.A+edge*255)/a,(p.B*p.A+edge*255)/a));
     }
   }
   return bmp;
 }
 static byte[] Dib(Bitmap b){
   int n=b.Width,stride=((n+31)/32)*4;
   return Bytes(w=>{
     w.Write(40);w.Write(n);w.Write(n*2);w.Write((short)1);w.Write((short)32);w.Write(0);
     w.Write(n*(n*4+stride));w.Write(new byte[16]);
     byte[] mask=new byte[n*stride];
     for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++){
       Color c=b.GetPixel(x,y);w.Write(c.ToArgb());
       if(c.A==0)mask[(n-1-y)*stride+x/8]|=(byte)(128>>(x%8));
     }
     w.Write(mask);
   });
 }
 static byte[] Cur(Bitmap sprite,int k,int i,bool icon=false){
   int[] sizes=SetInfo.Sizes.Where(n=>i!=2||n<=96).Reverse().ToArray();
   int px=hx[k][i]-xs[i%4]+W/2,py=hy[k][i]-ys[i/4]+W/2;
   return Bytes(w=>{
     w.Write((short)0);w.Write((short)(icon?1:2));w.Write((short)sizes.Length);
     int off=6+16*sizes.Length;
     var data=new List<byte[]>();
     foreach(int n in sizes){
       byte[] dib; using(var b=Scale(sprite,n))dib=Dib(b);
       w.Write((byte)n);w.Write((byte)n);w.Write((short)0);
       int side=(n*num+3)/6;int inset=(n-side)/2;
       w.Write((short)(icon?1:inset+px*side/W));w.Write((short)(icon?32:inset+py*side/W));
       w.Write(dib.Length);w.Write(off);off+=dib.Length;data.Add(dib);
     }
     foreach(var a in data)w.Write(a);
   });
 }
 static void Tag(BinaryWriter w,string tag){w.Write(Encoding.ASCII.GetBytes(tag));}
 static byte[] Ani(List<byte[]> frames){
   int len=4+frames.Sum(a=>a.Length+8);
   return Bytes(w=>{
     Tag(w,"RIFF");w.Write(56+len);Tag(w,"ACONanih");w.Write(36);
     foreach(int v in new[]{36,frames.Count,frames.Count,0,0,32,1,5,1})w.Write(v);
     Tag(w,"LIST");w.Write(len);Tag(w,"fram");
     foreach(var a in frames){Tag(w,"icon");w.Write(a.Length);w.Write(a);}
   });
 }
 public static void Main(string[] args){
   for(num=4;num<=6;num++){
   if(args.Length>1&&num==6)continue;
   string path="build/"+(num==4?"small":num==5?"medium":"pack")+".zip";
   // Only the original four sets have legacy JPG atlases. Retain newer packaged sets.
   using(var original=new ZipArchive(File.OpenRead(path),ZipArchiveMode.Read))
   using(var z=new ZipArchive(File.Create(path+".tmp"),ZipArchiveMode.Create)){
     for(int k=atlas.Length;k<SetInfo.Id.Length;k++){
       for(int i=0;i<SetInfo.Role.Length;i++){
         string name=SetInfo.FileName(k,i);
         using(var input=original.GetEntry(name).Open())
         using(var output=z.CreateEntry(name).Open())input.CopyTo(output);
       }
     }
     for(int k=0;k<atlas.Length;k++)using(var sheet=new Bitmap(Directory.GetFiles(args[0],atlas[k]+"*.jpg").Single())){
       for(int i=0;i<16;i++){
         List<byte[]> parts=new List<byte[]>();
         for(int f=0;f<(i==2?12:1);f++)using(var sprite=Sprite(sheet,k,i,f)){
           parts.Add(Cur(sprite,k,i));
           if(k==0&&i==0&&num==6)File.WriteAllBytes("build/main.ico",Cur(sprite,k,i,true));
         }
         byte[] bytes=i==2?Ani(parts):parts[0];
         using(var s=z.CreateEntry(SetInfo.FileName(k,i)).Open())s.Write(bytes,0,bytes.Length);
       }
       Console.WriteLine(num+" "+SetInfo.Id[k]);
     }
     }
     File.Replace(path+".tmp",path,null);
   }
 }
}
