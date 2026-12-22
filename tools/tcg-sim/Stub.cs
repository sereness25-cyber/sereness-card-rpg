using System;using System.IO;using System.Linq;
namespace UnityEngine{
public static class Random{static System.Random r=new System.Random(1);public static float value=>(float)r.NextDouble();public static int Range(int a,int b)=>r.Next(a,b);}
public static class Mathf{public static int RoundToInt(float f)=>(int)Math.Round(f);public static int Max(int a,int b)=>Math.Max(a,b);public static int Min(int a,int b)=>Math.Min(a,b);public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);public static float Clamp01(float v)=>Math.Clamp(v,0,1);public static int Clamp(int v,int a,int b)=>Math.Clamp(v,a,b);}
public struct Color{public static Color white=>new Color(1,1,1);public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}}
public class Object{}
public class TextAsset:Object{public string name,text;}
public static class Resources{public static T[] LoadAll<T>(string p) where T:class{var d="/home/user/sereness-card-rpg/data";return Directory.GetFiles(d,"*.json").Select(f=>new TextAsset{name=Path.GetFileNameWithoutExtension(f),text=File.ReadAllText(f)} as T).ToArray();}}
public static class Debug{public static void Log(object o){}public static void LogWarning(object o){}}
}
