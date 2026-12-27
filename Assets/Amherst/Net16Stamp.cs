// Which build this is, for Coop16Hash: a hash of the game's own scripts, so two games match when their
// code does, on any system. Builds carry it as a file (Assets/Editor/Coop16Stamp.cs); no Git anywhere.
using System;
using System.IO;
namespace Amherst.Net16 {
    public static class Net16Stamp {
        public const string Name="coop16-stamp.txt";
        /// <summary>The same for the same .cs files on any system: names with /, line ends left out.</summary>
        public static string Of(string folder){
            var files=Directory.GetFiles(folder,"*.cs",SearchOption.AllDirectories);
            var names=new string[files.Length];
            for(int i=0;i<files.Length;i++)names[i]=files[i].Substring(folder.Length).Replace('\\','/').TrimStart('/');
            Array.Sort(names,files,StringComparer.Ordinal);
            ulong h=14695981039346656037UL;
            void Mix(string s){foreach(char c in s)if(c!='\r')h=unchecked((h^c)*1099511628211UL);}
            for(int i=0;i<files.Length;i++){
                // Unity compiles nothing hidden, such as the ._ files a Mac leaves on some disks.
                if(names[i].StartsWith(".")||names[i].Contains("/."))continue;
                Mix(names[i]);Mix("\n");Mix(File.ReadAllText(files[i]));
            }
            return h.ToString("x16");
        }
    }
}
