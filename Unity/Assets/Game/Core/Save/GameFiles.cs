using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using Newtonsoft.Json;

namespace Abyss.Core
{
    public enum FileStatus { Empty, Current, Recovered, Damaged, Newer }
    public sealed class Stored<T> where T:class
    {
        public readonly T value;
        public readonly FileStatus status;
        public readonly string error;
        public bool Available=>value!=null;
        public bool Present=>status!=FileStatus.Empty;
        public Stored(T value,FileStatus status,string error=null)
        {
            this.value=value;this.status=status;this.error=error;
        }
    }

    // Only completed base operations reach this layer. The expedition, input and transient actors never do.
    public sealed class GameFiles
    {
        const int Limit=8*1024*1024;
        const int Format=1;
        public const int Slots=3;
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        static readonly JsonSerializerSettings Options=new JsonSerializerSettings {
            MaxDepth=30,TypeNameHandling=TypeNameHandling.None,MetadataPropertyHandling=MetadataPropertyHandling.Ignore,
            ObjectCreationHandling=ObjectCreationHandling.Replace,CheckAdditionalContent=true,
            Culture=CultureInfo.InvariantCulture,DateParseHandling=DateParseHandling.None};
        readonly Rules rules;
        public readonly string root;
        public GameFiles(string folder,Rules table)
        {
            if(string.IsNullOrWhiteSpace(folder))throw new ArgumentException("Нужна папка сохранений");
            root=Path.GetFullPath(folder);rules=table;
        }
        public string ProfilePath=>Path.Combine(root,"Player.profile");
        public string OptionsPath=>Path.Combine(root,"Player.settings");
        public string SlotPath(int i)
        {
            if(i<0 || i>=Slots)throw new ArgumentOutOfRangeException(nameof(i));
            return Path.Combine(root,"Run-"+(i+1)+".save");
        }
        public FileStream OwnSlot(int slot)
        {
            Directory.CreateDirectory(root);
            return new FileStream(SlotPath(slot)+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        }
        public static string CopyOf(string path)=>path+".bak";
        static string Stamp(byte[] payload)
        {
            // Adler-32 catches accidental truncation or changes. It is not used as authentication.
            uint a=1,b=0;
            foreach(byte x in payload){a=(a+x)%65521;b=(b+a)%65521;}
            return ((b<<16)|a).ToString("X8",CultureInfo.InvariantCulture);
        }
        static Stored<T> Parse<T>(string path,string kind,Action<T> verify) where T:class
        {
            if(!File.Exists(path))return new Stored<T>(null,FileStatus.Empty);
            try
            {
                string line;byte[] content;
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
                {
                    if(file.Length>Limit || file.Length<12)throw new InvalidDataException("Размер файла");
                    var header=new StringBuilder(80);
                    while(true)
                    {
                        int c=file.ReadByte();
                        if(c==10)break;
                        if(c<32 || c>126 || header.Length>=80)throw new InvalidDataException("Заголовок");
                        header.Append((char)c);
                    }
                    line=header.ToString();
                    content=new byte[file.Length-file.Position];
                    int p=0;
                    while(p<content.Length)
                    {
                        int n=file.Read(content,p,content.Length-p);
                        if(n<=0)throw new EndOfStreamException();
                        p+=n;
                    }
                }
                var words=line.Split(' ');
                if(words.Length!=4 || words[0]!="ABYSS" || words[2]!=kind ||
                    !int.TryParse(words[1],out int version) || version<1)throw new InvalidDataException("Тип файла");
                if(version>Format)return new Stored<T>(null,FileStatus.Newer,"Требуется более новая версия игры");
                if(words[3]!=Stamp(content))throw new InvalidDataException("Контрольная сумма");
                var value=JsonConvert.DeserializeObject<T>(Utf8.GetString(content),Options);
                if(value is SaveGameData run && run.version>SaveGameData.Version)
                    return new Stored<T>(null,FileStatus.Newer,"Версия сохранения новее игры");
                if(value==null)throw new InvalidDataException("Файл пуст");
                verify(value);
                return new Stored<T>(value,FileStatus.Current);
            }
            catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException ||
                e is ArgumentException || e is InvalidDataException || e is FormatException || e is OverflowException)
            {
                return new Stored<T>(null,FileStatus.Damaged,e.Message);
            }
        }
        static Stored<T> Load<T>(string path,string kind,Action<T> verify) where T:class
        {
            var primary=Parse(path,kind,verify);
            if(primary.Available || primary.status==FileStatus.Newer)return primary;
            var backup=Parse(CopyOf(path),kind,verify);
            if(backup.Available)return new Stored<T>(backup.value,FileStatus.Recovered,primary.error);
            return primary.Present?primary:backup;
        }
        static void Flush(string path,byte[] content,string kind)
        {
            byte[] header=Encoding.ASCII.GetBytes("ABYSS "+Format+" "+kind+" "+Stamp(content)+"\n");
            if(header.Length+content.Length>Limit)throw new InvalidDataException("Слишком большой объём данных");
            using var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough);
            f.Write(header,0,header.Length);
            f.Write(content,0,content.Length);
            f.Flush(true);
        }
        static void Swap(string draft,string path,string backup=null)
        {
            if(File.Exists(path))File.Replace(draft,path,backup,true);
            else File.Move(draft,path);
        }
        string ArchivePath(string path)
        {
            var history=Path.Combine(root,"Archive",DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff",CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(history);
            return Path.Combine(history,Path.GetFileName(path));
        }
        void Store<T>(string path,string kind,T record,Action<T> verify,bool replace=false) where T:class
        {
            verify(record);
            var bytes=Utf8.GetBytes(JsonConvert.SerializeObject(record,Formatting.None,Options));
            Directory.CreateDirectory(root);
            string staging=path+"."+Guid.NewGuid().ToString("N")+".pending";
            try
            {
                Flush(staging,bytes,kind);
                var proof=Parse(staging,kind,verify);
                if(!proof.Available)throw new InvalidDataException("Не удалось проверить запись. "+proof.error);
                var existing=Parse(path,kind,verify);
                if(existing.status==FileStatus.Newer && !replace)throw new InvalidDataException(existing.error);
                string copy=CopyOf(path);
                if(replace || existing.status==FileStatus.Damaged)
                {
                    var history=ArchivePath(path);
                    if(File.Exists(path))File.Copy(path,history);
                    if(File.Exists(copy))File.Copy(copy,CopyOf(history));
                }
                // Rotate only a verified file into the backup. A corrupt primary can never bury the last good copy.
                bool rotate=!replace && existing.Available;
                Swap(staging,path,rotate?copy:null);
                if(!rotate && (replace || !Parse(copy,kind,verify).Available))
                {
                    Flush(staging,bytes,kind);
                    Swap(staging,copy);
                }
            }
            finally
            {
                if(File.Exists(staging))File.Delete(staging);
            }
        }
        void ValidRun(SaveGameData data)=>SaveIntegrity.Check(data,rules);
        public Stored<SaveGameData> Open(int slot)=>Load<SaveGameData>(SlotPath(slot),"RUN",ValidRun);
        public Stored<Profile> ReadProfile()=>Load<Profile>(ProfilePath,"PROFILE",SaveIntegrity.Check);
        public Stored<PlayerSettings> ReadOptions()=>Load<PlayerSettings>(OptionsPath,"OPTIONS",SaveIntegrity.Check);
        public Stored<SaveGameData>[] All()=>Enumerable.Range(0,Slots).Select(Open).ToArray();
        public static int Latest(Stored<SaveGameData>[] slots)
        {
            int best=-1;
            for(int i=0;i<slots.Length;i++)
                if(slots[i].Available && (best<0 || slots[i].value.savedUtc>slots[best].value.savedUtc))best=i;
            return best;
        }
        public void Write(int slot,SaveGameData data,bool replace=false)=>Store(SlotPath(slot),"RUN",data,ValidRun,replace);
        public void Write(Profile owner)=>Store(ProfilePath,"PROFILE",owner,SaveIntegrity.Check);
        public void Write(PlayerSettings options)=>Store(OptionsPath,"OPTIONS",options,SaveIntegrity.Check);
        // The menu confirms deletion. Both files leave the active slot and can still be recovered from Archive.
        public void Retire(int slot)
        {
            using var lease=OwnSlot(slot);
            string path=SlotPath(slot),copy=CopyOf(path);
            if(!File.Exists(path) && !File.Exists(copy))return;
            string dest=ArchivePath(path);
            if(File.Exists(copy))File.Move(copy,CopyOf(dest));
            try {if(File.Exists(path))File.Move(path,dest);}
            catch
            {
                if(File.Exists(CopyOf(dest)) && !File.Exists(copy))File.Move(CopyOf(dest),copy);
                throw;
            }
        }
    }
}
