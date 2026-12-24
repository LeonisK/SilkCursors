using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows;
class Web {
 [STAThread] public static void Main(){
    var output=new StringBuilder();
    using(var data=new Theme()){
      for(int k=0;k<SetInfo.Id.Length;k++){
        output.Append("[");
        for(int i=0;i<16;i++){
          var bitmap=data.Art(k,i);
          var png=new PngBitmapEncoder();
          png.Frames.Add(BitmapFrame.Create(new TransformedBitmap(bitmap,new ScaleTransform(64.0/bitmap.PixelWidth,64.0/bitmap.PixelHeight))));
          using(var ms=new MemoryStream())using(var r=new BinaryReader(File.OpenRead(data.PathOf(k,i)))){
            png.Save(ms);r.BaseStream.Position=i==2?76:0;
            r.ReadInt32();int count=r.ReadUInt16();int x=0,y=0;
            for(int j=0;j<count;j++){
               int size=r.ReadByte();r.ReadBytes(3);x=r.ReadUInt16();y=r.ReadUInt16();r.ReadBytes(8);if(size==96)break;
            }
            output.Append("['data:image/png;base64,"+Convert.ToBase64String(ms.ToArray())+"',"+Math.Round(x*2.0/3)+","+Math.Round(y*2.0/3)+",'"+SetInfo.Pose[k][i]+"'],");
          }
        }
        output.Append("],");
      }
    }
    File.WriteAllText("release/悬停试用.html",File.ReadAllText("src/demo.html").Replace("/*PACK*/",output.ToString()),new UTF8Encoding(false));
 }
}
