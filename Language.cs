// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Pingol
{
    internal static partial class Config
    {
        public static string Language="en-US";
    }
    internal static class L
    {
        public static bool Fa=>Config.Language=="fa-IR";
        static readonly Dictionary<string,string> translations=new Dictionary<string,string>();
        static L()
        {
            using(var stream=typeof(L).Assembly.GetManifestResourceStream("Pingol.fa-IR.tsv"))
            using(var reader=new StreamReader(stream))
            {
                string s;
                while((s=reader.ReadLine())!=null)
                {
                    var pair=s.Split('\t');
                    if(pair.Length==2)translations[pair[0]]=pair[1];
                }
            }
        }
        public static string T(string key)
        {
            if(!Fa||string.IsNullOrEmpty(key))return key;
            if(translations.TryGetValue(key,out string result))return result;
            if(key.EndsWith(" ms") && char.IsDigit(key[0]))return key;
            if(key.EndsWith(" packet loss"))return "اتلاف بسته "+key.Split(' ')[0];
            if(key.StartsWith("Last ") && key.EndsWith(" probes"))return key.Split(' ')[1]+" سنجش اخیر";
            if(key.StartsWith("Range "))return "بازهٔ "+key.Substring(6);
            if(key.StartsWith("Version "))return "نسخهٔ "+key.Substring(8);
            return key;
        }
        public static bool Arabic(string text)=>text!=null && text.Any(c=>c>='\u0600'&&c<='\u06ff');
        public static void Mirror(Graphics g,float width){if(Fa){g.TranslateTransform(width,0);g.ScaleTransform(-1,1);}}
        public static bool Unflip(Graphics g,float x,float width)
        {
            if(!Fa)return false;
            using(var matrix=g.Transform)if(matrix.Elements[0]>0)return false;
            g.TranslateTransform(x*2+width,0);g.ScaleTransform(-1,1);return true;
        }
    }

    internal static class Faces
    {
        // GDI+ needs the backing memory to stay live as long as the private faces.
        sealed class Face
        {
            public PrivateFontCollection Set=new PrivateFontCollection();
            public FontFamily Family;
            public FontStyle Style;
            public IntPtr Buffer;
        }
        static readonly Dictionary<string,Face> families=new Dictionary<string,Face>();
        static readonly Dictionary<string,Font> cache=new Dictionary<string,Font>();
        internal static bool AllowPrivate=true;
        static Face Load(string name)
        {
            if(families.TryGetValue(name,out Face face))return face;
            face=new Face();
            byte[] data=null;
            if(name=="Persian" && AllowPrivate)
            {
                foreach(string file in new[]{"YekanBakh-Bold.ttf","IRYekanBold.ttf"})
                {
                    string path=Path.Combine(Path.GetDirectoryName(Config.FileName),"Fonts",file);
                    if(File.Exists(path))try{if(new FileInfo(path).Length<4000000)data=File.ReadAllBytes(path);}catch(Exception){}
                    if(data!=null)break;
                }
            }
            if(data!=null)
            {
                try{Install(face,data);}
                catch(Exception){face.Set.Dispose();if(face.Buffer!=IntPtr.Zero)Marshal.FreeCoTaskMem(face.Buffer);face=new Face();data=null;}
            }
            if(data==null)
            {
                using(var stream=typeof(Faces).Assembly.GetManifestResourceStream("Pingol.Fonts."+(name=="Persian"?"Vazirmatn-Bold":name)+".ttf"))
                using(var br=new BinaryReader(stream))Install(face,br.ReadBytes((int)stream.Length));
            }
            families.Add(name,face);
            return face;
        }
        static void Install(Face face,byte[] data)
        {
            face.Buffer=Marshal.AllocCoTaskMem(data.Length);Marshal.Copy(data,0,face.Buffer,data.Length);
            face.Set.AddMemoryFont(face.Buffer,data.Length);
            face.Family=face.Set.Families.First();
            face.Style=face.Family.IsStyleAvailable(FontStyle.Regular)?FontStyle.Regular:FontStyle.Bold;
        }
        public static Font Get(int px,int weight,bool fa)
        {
            string face=fa?"Persian":weight>=700?"Inter-Bold":weight>=600?"Inter-SemiBold":weight>=500?"Inter-Medium":"Inter-Regular";
            string key=face+px;
            if(cache.TryGetValue(key,out Font font))return font;
            var f=Load(face);
            float size=fa?px*1.10f:px*.96f;
            return cache[key]=new Font(f.Family,size,f.Style,GraphicsUnit.Pixel);
        }
        public static void Close()
        {
            foreach(var font in cache.Values)font.Dispose();
            cache.Clear();
            foreach(var f in families.Values){f.Family.Dispose();f.Set.Dispose();Marshal.FreeCoTaskMem(f.Buffer);}
            families.Clear();
        }
    }
}
