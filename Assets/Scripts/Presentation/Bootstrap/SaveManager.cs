using System;
using System.IO;
using System.Text;
using Overload.Core;
using UnityEngine;

namespace Overload.Presentation
{
    public sealed class SaveManager
    {
        public const string FileName="overload_save_v1.json";
        public readonly string FilePath;
        public string Backup {get; private set;}
        public SaveManager(string directory=null)
        {
            FilePath=Path.Combine(directory ?? Application.persistentDataPath,FileName);
        }

        public SaveData Load()
        {
            if(File.Exists(FilePath))
            {
                string text=File.ReadAllText(FilePath,Encoding.UTF8).Trim();
                SaveData data=null;
                try
                {
                    if(text.StartsWith("{") && text.EndsWith("}") && text.Contains("\"schemaVersion\""))
                        data=JsonUtility.FromJson<SaveData>(text);
                }
                catch(ArgumentException) { }
                if(data!=null && data.Valid())
                {
                    // Legacy v1 saves predate audio. A saved zero is intentional silence.
                    if(!text.Contains("\"sfxPercent\""))
                    {
                        var defaults=new SaveData();
                        data.sfxPercent=defaults.sfxPercent;
                        data.musicPercent=defaults.musicPercent;
                        data.shake=defaults.shake;
                    }
                    return data;
                }
                Backup=FilePath+".bak";
                if(File.Exists(Backup)) Backup=FilePath+"."+Guid.NewGuid().ToString("N")+".bak";
                File.Move(FilePath,Backup);
            }
            var initial=new SaveData();
            Write(initial);
            return initial;
        }

        public void Write(SaveData data)
        {
            if(!data.Valid()) throw new InvalidDataException("Invalid profile");
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(data,true));
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    stream.Write(bytes,0,bytes.Length);
                    stream.Flush(true);
                }
                if(File.Exists(FilePath)) File.Replace(temp,FilePath,null);
                else File.Move(temp,FilePath);
            }
            finally
            {
                if(File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
