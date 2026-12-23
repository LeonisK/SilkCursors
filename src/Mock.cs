using System;
using System.Collections.Generic;
using Microsoft.Win32;
internal static class MockRegistry {
    internal static readonly Store CurrentUser=new Store();
    internal sealed class Store {
        readonly Dictionary<string,Key> map=new Dictionary<string,Key>();
        public Key CreateSubKey(string s){if(!map.ContainsKey(s))map[s]=new Key();return map[s];}
        public Key OpenSubKey(string s,bool writable=false){return map.ContainsKey(s)?map[s]:null;}
        public void DeleteSubKey(string s,bool v){map.Remove(s);}
    }
    internal sealed class Key:IDisposable{
        readonly Dictionary<string,object> values=new Dictionary<string,object>();
        readonly Dictionary<string,RegistryValueKind> kinds=new Dictionary<string,RegistryValueKind>();
        public object GetValue(string s,object fallback=null,RegistryValueOptions opt=RegistryValueOptions.None){
            return values.ContainsKey(s)?values[s]:fallback;
        }
        public RegistryValueKind GetValueKind(string s){return kinds[s];}
        public void SetValue(string s,object v){SetValue(s,v,v is int?RegistryValueKind.DWord:RegistryValueKind.String);}
        public void SetValue(string s,object v,RegistryValueKind k){values[s]=v;kinds[s]=k;}
        public void DeleteValue(string s,bool v){values.Remove(s);kinds.Remove(s);}
        public void Flush(){}
        public void Dispose(){}
    }
}
