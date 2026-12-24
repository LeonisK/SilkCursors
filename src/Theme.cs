using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
#if QA
using Registry = MockRegistry;
using RegistryKey = MockRegistry.Key;
#endif
using System.Xml.Linq;
using System.Threading;

sealed class NativeCursor : SafeHandleZeroOrMinusOneIsInvalid {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadImage(IntPtr h,string path,int type,int cx,int cy,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h,out IconInfo ii);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr LoadCursor(IntPtr instance,IntPtr id);
    [DllImport("gdi32.dll",EntryPoint="GetObjectW")]
    static extern int GetBitmapInfo(IntPtr bitmap,int bytes,out BitmapInfo info);
    [StructLayout(LayoutKind.Sequential)]
    struct BitmapInfo {
        public int type,width,height,stride;
        public ushort planes,bitsPerPixel;
        public IntPtr bits;
    }
    public static int ArrowWidth(){
        // LoadCursor returns a shared handle. GetIconInfo creates private bitmap copies.
        IntPtr arrow=LoadCursor(IntPtr.Zero,(IntPtr)systemRoles[0]);
        IconInfo icon;
        if(arrow==IntPtr.Zero||!GetIconInfo(arrow,out icon))return 0;
        try{
            BitmapInfo bitmap;
            return GetBitmapInfo(icon.color,Marshal.SizeOf(typeof(BitmapInfo)),out bitmap)>0?bitmap.width:0;
        }finally{
            if(icon.color!=IntPtr.Zero)DeleteObject(icon.color);
            if(icon.mask!=IntPtr.Zero)DeleteObject(icon.mask);
        }
    }
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr hdc,int x,int y,IntPtr h,int w,int height,int frame,IntPtr brush,int flags);
    [StructLayout(LayoutKind.Sequential)] struct IconInfo {public int icon,x,y;public IntPtr mask,color;}
    public NativeCursor(string path,int size):base(true){
        SetHandle(LoadImage(IntPtr.Zero,path,2,size,size,16));
        if(IsInvalid)throw new Win32Exception(Marshal.GetLastWin32Error(),Path.GetFileName(path)+" "+size+" error "+Marshal.GetLastWin32Error());
    }
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool SetSystemCursor(IntPtr cursor,uint id);
    static readonly uint[] systemRoles={32512,32651,32650,32514,32515,32513,32631,32648,32646,32644,32643,32649,32645,32642,32516,32671};
    public void Install(int role){
        // LoadImage without LR_SHARED gives us a private cursor. On success
        // SetSystemCursor takes ownership, so the safe handle must not free it.
        if(!SetSystemCursor(handle,systemRoles[role]))throw new Win32Exception(Marshal.GetLastWin32Error());
        SetHandleAsInvalid();
    }
    protected override bool ReleaseHandle(){return DestroyCursor(handle);}
#if QA
    public void Check(int size,int frames,System.Drawing.Graphics sheet,int x,int y){
        IconInfo info;
        if(!GetIconInfo(handle,out info))throw new Exception("GetIconInfo");
        try{
            using(var bmp=System.Drawing.Bitmap.FromHbitmap(info.color)){
                if(bmp.Width!=size||bmp.Height!=size||info.x>=size||info.y>=size)
                    throw new Exception("Loaded "+bmp.Width+" expected "+size+" @ "+info.x+","+info.y);
            }
        }finally{DeleteObject(info.color);DeleteObject(info.mask);}
        IntPtr dc=sheet.GetHdc();
        try{for(int f=frames-1;f>=0;f--)
            if(!DrawIconEx(dc,x,y,handle,size,size,f,IntPtr.Zero,3))throw new Exception("DrawIconEx "+f);
        }finally{sheet.ReleaseHdc(dc);}
        if(size==128){
            sheet.DrawEllipse(System.Drawing.Pens.DeepPink,x+info.x-3,y+info.y-3,6,6);
        }
    }
#endif
}
sealed class Theme : IDisposable {
    public static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SilkCursors");
    readonly string cache;
    readonly Dictionary<string,Cursor> cursors=new Dictionary<string,Cursor>();
    readonly Dictionary<string,BitmapSource> images=new Dictionary<string,BitmapSource>();
    public static Stream Pack(int size=64){
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(size==32?"small.zip":size==48?"medium.zip":"pack.zip");
    }
    public Theme(){
        string id="SilkCursors-"+Guid.NewGuid().ToString("N");
        cache=Path.Combine(Path.GetTempPath(),id);
        try{Directory.CreateDirectory(cache);}
        catch(UnauthorizedAccessException){cache=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,id);Directory.CreateDirectory(cache);}
        try{
        using(var s=Pack())using(var zip=new ZipArchive(s,ZipArchiveMode.Read)){
            for(int k=0;k<SetInfo.Id.Length;k++){
                Directory.CreateDirectory(Path.Combine(cache,SetInfo.Id[k]));
                for(int i=0;i<16;i++){
                    string key=SetInfo.FileName(k,i);
                    using(var reader=zip.GetEntry(key).Open())using(var output=File.Create(Path.Combine(cache,key)))reader.CopyTo(output);
                }
            }
        }
        }catch{Dispose();throw;}
    }
    public string PathOf(int k,int i){return Path.Combine(cache,SetInfo.FileName(k,i));}
    public BitmapSource Art(int k,int i,int frame=0){
        string key=SetInfo.FileName(k,i)+frame;
        if(!images.ContainsKey(key)){
            using(var r=new BinaryReader(File.OpenRead(PathOf(k,i)))){
                if(i==2){
                    r.BaseStream.Position=72;
                    for(int f=0;f<frame;f++){int len=r.ReadInt32();r.BaseStream.Position+=len+4;}
                    r.ReadInt32();
                }
                long p=r.BaseStream.Position;
                r.BaseStream.Position+=18;
                int offset=r.ReadInt32();
                r.BaseStream.Position=p+offset+40;
                int n=i==2?96:256;
                byte[] pixels=new byte[4*n*n];
                for(int j=n-1;j>=0;j--)if(r.Read(pixels,j*4*n,4*n)!=4*n)throw new InvalidDataException();
                var b=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,pixels,n*4);
                b.Freeze();images[key]=b;
            }
        }
        return images[key];
    }
    public Cursor Get(int k,int i,int size){
        string key=SetInfo.FileName(k,i)+size;
        if(!cursors.ContainsKey(key))cursors[key]=CursorInteropHelper.Create(new NativeCursor(PathOf(k,i),size));
        return cursors[key];
    }
    public void Dispose(){
        foreach(var c in cursors.Values)c.Dispose();
        try{
            if(!Directory.Exists(cache)||(File.GetAttributes(cache)&FileAttributes.ReparsePoint)!=0)return;
            for(int k=0;k<SetInfo.Id.Length;k++){
                var d=Path.Combine(cache,SetInfo.Id[k]);
                if(!Directory.Exists(d)||(File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0)continue;
                for(int i=0;i<16;i++)File.Delete(PathOf(k,i));
                if(!Directory.EnumerateFileSystemEntries(d).Any())Directory.Delete(d);
            }
            if(!Directory.EnumerateFileSystemEntries(cache).Any())Directory.Delete(cache);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
}

class Settings {
    const string keyPath=@"Control Panel\Cursors";
    static readonly string[] roles=SetInfo.Role.Concat(new[]{"Person"}).ToArray();
    static readonly string[] keys=roles.Concat(new[]{"","Scheme Source","CursorBaseSize"}).ToArray();
    readonly string root,reg;
    readonly bool test;
    string Backup{get{return Path.Combine(root,"previous.xml");}}
    public bool CanRestore{get{return File.Exists(Backup);}}
    public Settings(){
        root=Theme.Home;reg=keyPath;test=false;
    }
#if QA
    public Settings(string folder){
        test=true;root=folder;reg=@"Software\SilkCursorsTest\"+Path.GetFileName(root);
    }
    public bool SimulateFailure;
#endif
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool SystemParametersInfo(uint action,uint param,IntPtr value,uint options);
    [DllImport("user32.dll")]static extern uint GetDpiForSystem();
    static int DevicePixels(int size){
        uint dpi=96;
        try{dpi=GetDpiForSystem();}catch(EntryPointNotFoundException){}
        return Math.Min(256,Math.Max(32,(int)Math.Round(size*dpi/96.0)));
    }
    void Refresh(XElement to){
#if QA
        if(SimulateFailure){SimulateFailure=false;throw new IOException("Test refresh failure");}
#endif
        if(test)return;
        if(!SystemParametersInfo(0x57,0,IntPtr.Zero,2))throw new Win32Exception(Marshal.GetLastWin32Error());
        // Windows can normalize a freshly loaded scheme to the existing system
        // cursor canvas. Install a correctly sized private handle for each role.
        int z;
        if(!int.TryParse(Field(to,"CursorBaseSize").Value,out z)||!scales.Contains(z))return;
        int n=DevicePixels(z);
        for(int i=0;i<16;i++){
            var file=Field(to,roles[i]).Value;
            if(!Enumerable.Range(0,SetInfo.Id.Length).Any(k=>string.Equals(file,Target(k,i,z),StringComparison.OrdinalIgnoreCase)))continue;
            using(var h=new NativeCursor(file,n))h.Install(i);
        }
    }
    static XElement Row(string name,object v,RegistryValueKind kind){
        var r=new XElement("value",new XAttribute("name",name));
        if(v!=null){
            if(kind!=RegistryValueKind.String&&kind!=RegistryValueKind.ExpandString&&kind!=RegistryValueKind.DWord)
                throw new InvalidDataException("当前鼠标设置的格式无法备份。");
            r.SetAttributeValue("type",kind.ToString());r.Value=v.ToString();
        }
        return r;
    }
    XElement Read(RegistryKey key){
        var xml=new XElement("cursors");
        foreach(string name in keys){
            object v=key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            xml.Add(Row(name,v,v==null?RegistryValueKind.Unknown:key.GetValueKind(name)));
        }
        return xml;
    }
    static XElement Field(XElement doc,string name){
        return doc.Elements("value").Single(r=>(string)r.Attribute("name")==name);
    }
    static bool Same(XElement a,XElement b){
        return (string)a.Attribute("type")== (string)b.Attribute("type") && a.Value==b.Value;
    }
    static void Validate(XElement doc){
        if(doc.Name!="cursors"||!doc.Elements().Select(r=>(string)r.Attribute("name")).SequenceEqual(keys))
            throw new InvalidDataException("指针备份不完整，请保留备份并通过 Windows 鼠标属性检查方案。");
        foreach(var r in doc.Elements()){
            string t=(string)r.Attribute("type");int dummy;
            if(r.Name!="value"||r.HasElements||r.Value.Length>32768||
               !(t=="String"||t=="ExpandString"||(t==null&&r.Value=="")||(t=="DWord"&&int.TryParse(r.Value,out dummy))))
                throw new InvalidDataException("指针备份的内容异常，已取消更改。");
        }
    }
    static void Write(RegistryKey key,XElement before,XElement after){
        Validate(after);
        foreach(var row in after.Elements("value")){
            string name=(string)row.Attribute("name"),type=(string)row.Attribute("type");
            if(Same(Field(before,name),row))continue;
            if(type==null)key.DeleteValue(name,false);
            else{
                var kind=(RegistryValueKind)Enum.Parse(typeof(RegistryValueKind),type);
                key.SetValue(name,kind==RegistryValueKind.DWord?(object)int.Parse(row.Value):row.Value,kind);
            }
        }
        key.Flush();
    }
    static void Plain(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("主题目录包含重定向链接，已停止操作。");
    }
    XElement LoadBackup(){
        Plain(root);Plain(Backup);
        var opts=new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024};
        using(var reader=System.Xml.XmlReader.Create(Backup,opts)){
            var b=XElement.Load(reader);Validate(b);return b;
        }
    }
    void SaveBackup(XElement snapshot){
        Validate(snapshot);
        string temp=Path.Combine(root,"backup-"+Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                snapshot.Save(file);file.Flush(true);
            }
            if(CanRestore){Plain(Backup);File.Replace(temp,Backup,null);}
            else File.Move(temp,Backup);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    static readonly int[] scales={32,48,64};
    string Top(int size){return Path.Combine(root,size==32?"v1S":size==48?"v1M":"v1");}
    string Target(int k,int i,int size=64){return Path.GetFullPath(Path.Combine(Top(size),SetInfo.FileName(k,Math.Min(i,15))));}
    bool Owned(string path){
        return path!=null&&scales.Any(z=>path.StartsWith(Top(z)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase));
    }
    public int Current(out int size){
        size=48;
        using(var key=Registry.CurrentUser.OpenSubKey(reg)){
            if(key==null)return -1;
            foreach(int z in scales)for(int k=0;k<SetInfo.Id.Length;k++){
                if(!SetInfo.Role.Select((name,i)=>string.Equals(key.GetValue(name) as string,Target(k,i,z),StringComparison.OrdinalIgnoreCase)).All(v=>v))continue;
                size=z;return k;
            }
        }
        return -1;
    }
    public bool SizeMatches(int z){
        using(var key=Registry.CurrentUser.OpenSubKey(reg)){
            return key!=null&&object.Equals(key.GetValue("CursorBaseSize",32),z);
        }
    }
    // A scheme reload can shrink the live cursor without changing CursorBaseSize.
    // Reinstall only this program's active scheme, without writing settings or backups.
    public bool RepairSize(int hero,int size,int width){
        if(hero<0||width<=0||width>=DevicePixels(size))return false;
        bool repaired=false;
        Locked(()=>{
            int activeSize;
            if(Current(out activeSize)!=hero||activeSize!=size||!SizeMatches(size)||!CanRestore)return;
            if((string)LoadBackup().Attribute("appliedSize")!=size.ToString())return;
            if(!test){
                int pixels=DevicePixels(size);
                if(NativeCursor.ArrowWidth()!=width)return;
                for(int i=0;i<SetInfo.Role.Length;i++){
                    using(var cursor=new NativeCursor(Target(hero,i,size),pixels))cursor.Install(i);
                }
            }
            repaired=true;
        });
        return repaired;
    }
    static string Title(int k){return "圣巢 · "+SetInfo.Name[k];}
    XElement Scheme(int k,int size,XElement before){
        var x=new XElement("cursors");
        for(int i=0;i<16;i++)x.Add(Row(roles[i],Target(k,i,size),RegistryValueKind.ExpandString));
        x.Add(new XElement(Field(before,"Person")));
        x.Add(Row("",Title(k),RegistryValueKind.String));
        x.Add(Row("Scheme Source",1,RegistryValueKind.DWord));
        x.Add(Row("CursorBaseSize",size,RegistryValueKind.DWord));return x;
    }
    // Restore only fields still in use. Never undo an unrelated theme selected later.
    XElement Merge(XElement current,XElement backup){
        var result=new XElement(current);
        bool active=roles.Any(r=>Owned(Field(current,r).Value));
        bool ownName=Enumerable.Range(0,SetInfo.Id.Length).Any(k=>Field(current,"").Value==Title(k));
        foreach(string name in keys){
            var cur=Field(current,name);
            bool replace=roles.Contains(name)?Owned(cur.Value):(active&&ownName);
            if(name=="Scheme Source")replace=replace&&cur.Value=="1";
            if(name=="CursorBaseSize")replace=active && cur.Value==(string)backup.Attribute("appliedSize");
            if(replace)Field(result,name).ReplaceWith(new XElement(Field(backup,name)));
        }
        return result;
    }
    void Prepare(Theme theme,int k,int size){
        if(k<0||k>=SetInfo.Id.Length||!(new[]{32,48,64}).Contains(size))throw new ArgumentOutOfRangeException();
        foreach(string d in new[]{root,Top(size),Path.GetDirectoryName(Target(k,0,size))}){
            Directory.CreateDirectory(d);Plain(d);
        }
        using(var zip=new ZipArchive(Theme.Pack(size),ZipArchiveMode.Read))
        for(int i=0;i<16;i++){
            string path=Target(k,i,size);
            byte[] data;
            using(var ms=new MemoryStream())using(var input=zip.GetEntry(SetInfo.FileName(k,i)).Open()){
                input.CopyTo(ms);data=ms.ToArray();
            }
            if(File.Exists(path)){
                Plain(path);
                if(new FileInfo(path).Length!=data.Length||!File.ReadAllBytes(path).SequenceEqual(data))
                    throw new IOException("发现内容不同的同名指针文件。为保护原文件，已取消应用。");
            }else {
                string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        file.Write(data,0,data.Length);file.Flush(true);
                    }
                    File.Move(temp,path);
                }finally{if(File.Exists(temp))File.Delete(temp);}
            }
            using(var check=new NativeCursor(path,size)){}
        }
    }
    void Locked(Action action){
        using(var mutex=new Mutex(false,"Local\\SilkCursorsApply")){
            try{if(!mutex.WaitOne(0))throw new IOException("另一个窗口正在更换指针。");}catch(AbandonedMutexException){}
            try{action();}finally{mutex.ReleaseMutex();}
        }
    }
    public void Change(Theme theme,int k,int size){
        Locked(()=>ChangeCore(theme,k,size));
    }
    void ChangeCore(Theme theme,int k,int size){
        using(var key=Registry.CurrentUser.OpenSubKey(reg,true)){
            if(key==null)throw new IOException("未找到当前用户的指针设置。");
            var before=Read(key);
            var old=CanRestore?LoadBackup():null;
            if(old==null&&(k<0||roles.Any(r=>Owned(Field(before,r).Value))))
                throw new IOException("找不到原指针备份，请先在 Windows 鼠标属性中选择可用的方案。");
            var original=old==null?new XElement(before):Merge(before,old);
            if(k<0&&!roles.Any(name=>Owned(Field(before,name).Value))){
                File.Delete(Backup);return;
            }
            var after=k<0?original:Scheme(k,size,before);
            if(k>=0){
                Prepare(theme,k,size);
                original.SetAttributeValue("appliedSize",size);
                SaveBackup(original);
            }
            try{
                Write(key,before,after);
                Refresh(after);
                var actual=Read(key);
                if(keys.Any(name=>!Same(Field(actual,name),Field(after,name))))
                    throw new IOException("Windows 未保存完整的指针方案。");
            }catch{
                Write(key,Read(key),before);
                Refresh(before);
                if(k>=0){if(old==null)File.Delete(Backup);else SaveBackup(old);}
                throw;
            }
            if(k<0)File.Delete(Backup);
        }
    }
    public void Uninstall(){
        if(!Directory.Exists(root))return;
        Locked(()=>{
            Plain(root);
            if(CanRestore)ChangeCore(null,-1,0);
            using(var key=Registry.CurrentUser.OpenSubKey(reg)){
                if(key==null||roles.Any(r=>Owned(key.GetValue(r) as string)))return;
            }
            // Delete only byte-identical resources. Keep every foreign or modified file.
            foreach(int z in scales){
            string top=Top(z);
            if(Directory.Exists(top)){
                Plain(top);
                using(var zip=new ZipArchive(Theme.Pack(z),ZipArchiveMode.Read)){
                    for(int k=0;k<SetInfo.Id.Length;k++){
                        var folder=Path.GetDirectoryName(Target(k,0,z));
                        if(!Directory.Exists(folder))continue;
                        Plain(folder);
                        for(int i=0;i<16;i++){
                            var path=Target(k,i,z);if(!File.Exists(path))continue;
                            Plain(path);var entry=zip.GetEntry(SetInfo.FileName(k,i));
                            if(new FileInfo(path).Length!=entry.Length)continue;
                            using(var ms=new MemoryStream())using(var stream=entry.Open()){
                                stream.CopyTo(ms);if(ms.ToArray().SequenceEqual(File.ReadAllBytes(path)))File.Delete(path);
                            }
                        }
                        if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);
                    }
                }
                if(!Directory.EnumerateFileSystemEntries(top).Any())Directory.Delete(top);
            }
            }
            if(!Directory.EnumerateFileSystemEntries(root).Any())Directory.Delete(root);
        });
    }
#if QA
    public void Test(Theme t){
        if(!test)throw new InvalidOperationException();
        try{
            XElement snapshot;
            using(var key=Registry.CurrentUser.CreateSubKey(reg)){
                key.SetValue("Arrow",@"%SystemRoot%\Cursors\aero_arrow.cur",RegistryValueKind.ExpandString);
                key.SetValue("","原始方案");key.SetValue("CursorBaseSize",32);key.SetValue("Help","");
                snapshot=Read(key);
            }
            foreach(int z in scales)for(int k=0;k<SetInfo.Id.Length;k++){
                Change(t,k,z);
                int n;if(Current(out n)!=k||n!=z||!SizeMatches(z))throw new Exception("Test failed");
                if(z==64){
                    var saved=LoadBackup();
                    if(!RepairSize(k,z,32)||RepairSize(k,z,256)||RepairSize(k,z,0)||
                       RepairSize((k+1)%SetInfo.Id.Length,z,32)||!XNode.DeepEquals(saved,LoadBackup()))
                        throw new Exception("Size recovery failed");
                    using(var changed=Registry.CurrentUser.OpenSubKey(reg,true)){
                        changed.SetValue("CursorBaseSize",32);
                        if(RepairSize(k,z,32))throw new Exception("External size override");
                        changed.SetValue("CursorBaseSize",z);
                    }
                }
                using(var key=Registry.CurrentUser.OpenSubKey(reg))
                  for(int i=0;i<16;i++)if((string)key.GetValue(SetInfo.Role[i])!=Target(k,i,z))throw new Exception(SetInfo.Role[i]);
            }
            Change(t,-1,0);
            using(var key=Registry.CurrentUser.OpenSubKey(reg))if(!XNode.DeepEquals(snapshot,Read(key))||CanRestore)throw new Exception("Restore failed");
            SimulateFailure=true;
            try{Change(t,0,64);throw new Exception("Failure not injected");}catch(IOException){}
            using(var key=Registry.CurrentUser.OpenSubKey(reg))if(!XNode.DeepEquals(snapshot,Read(key))||CanRestore)throw new Exception("Rollback failed");
            Change(t,0,64);
            using(var key=Registry.CurrentUser.OpenSubKey(reg,true)){
               key.SetValue("Hand","custom.cur");key.SetValue("CursorBaseSize",80);
            }
            Change(t,2,32);
            var note=Path.Combine(root,"v1","Knight","keep-me.txt");File.WriteAllText(note,"my document");
            Uninstall();
            using(var key=Registry.CurrentUser.OpenSubKey(reg)){
              if((string)key.GetValue("Hand")!="custom.cur"||(int)key.GetValue("CursorBaseSize")!=80||CanRestore||
                 !Same(Field(snapshot,"Arrow"),Field(Read(key),"Arrow"))||!File.Exists(note)||File.Exists(Target(0,0)))throw new Exception("Selective restore failed");
            }
            Console.WriteLine("Fault rollback, selective restore, leave foreign files OK");
        }finally{Registry.CurrentUser.DeleteSubKey(reg,false);if(Directory.Exists(root))Directory.Delete(root,true);}
    }
#endif
}
