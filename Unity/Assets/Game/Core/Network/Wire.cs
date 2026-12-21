using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Abyss.Core
{
    // Commands have no field for player identity, damage, ownership, world placement or clock advance.
    public struct ClientOrder
    {
        public int serial,level,ack;
        public float loaded;
        public Intent intent;
    }

    // Explicit, bounded binary protocol. A separate instance is used for each send or receive direction.
    // The returned slice is valid until the next call on that instance.
    public sealed partial class Wire
    {
        public const ushort Protocol=1100;
        public const int Limit=256*1024;
        const int Threshold=1600;
        static readonly UTF8Encoding Utf=new UTF8Encoding(false,true);
        readonly byte[] memory=new byte[Limit],packed=new byte[Limit];
        readonly MemoryStream writer;
        byte[] source;
        int offset,end;
        bool read;
        public Wire()
        {
            writer=new MemoryStream(packed,0,packed.Length,true,true);
            writer.SetLength(0);
        }
        static void Check(bool success)
        {
            if(!success)throw new InvalidDataException("Пакет вне формата игры");
        }
        void Writing()
        {
            read=false;source=memory;offset=0;end=Limit;
        }
        void Reading(ArraySegment<byte> message,int limit=Limit)
        {
            Check(message.Array!=null && message.Count>0 && message.Count<=limit);
            read=true;source=message.Array;offset=message.Offset;end=message.Offset+message.Count;
        }
        ArraySegment<byte> Finish()
        {
            Check(offset<=Limit);
            return new ArraySegment<byte>(memory,0,offset);
        }
        void Complete()=>Check(offset==end);
        void Space(int size)=>Check(size>=0 && offset<=end-size);
        byte Byte(byte value=0)
        {
            Space(1);
            if(!read)memory[offset]=value;
            return source[offset++];
        }
        byte Tag(byte v,byte maximum)
        {
            byte n=Byte(v);Check(n<=maximum);return n;
        }
        void Field(ref bool v)
        {
            if(read)v=Tag(0,1)!=0;
            else Byte((byte)(v?1:0));
        }
        void Unsigned(ref uint value)
        {
            if(!read)
            {
                uint n=value;
                while(n>=128){Byte((byte)((n&127)|128));n>>=7;}
                Byte((byte)n);return;
            }
            uint number=0;
            for(int i=0;i<35;i+=7)
            {
                byte part=Byte();
                if(i==28)Check(part<=15);
                number|=(uint)(part&127)<<i;
                if((part&128)==0){value=number;return;}
            }
            Check(false);
        }
        void Field(ref int v)
        {
            uint a=unchecked((uint)((v<<1)^(v>>31)));
            Unsigned(ref a);
            if(read)v=unchecked((int)(a>>1)^-(int)(a&1));
        }
        void Field(ref long v)
        {
            int low=unchecked((int)v),high=(int)(v>>32);
            Field(ref low);Field(ref high);
            if(read)v=((long)high<<32)|(uint)low;
        }
        void Field(ref float v)
        {
            if(read)
            {
                byte code=Tag(0,3);
                if(code<3){v=code==2?-1:code;return;}
                Space(4);v=BitConverter.ToSingle(source,offset);offset+=4;
                Check(float.IsFinite(v));return;
            }
            if(v==0 || v==1 || v==-1){Byte(v<0?(byte)2:(byte)v);return;}
            Byte(3);Space(4);BitConverter.TryWriteBytes(memory.AsSpan(offset,4),v);offset+=4;
        }
        void Field(ref double v)
        {
            if(read)
            {
                if(Tag(0,1)==0){v=0;return;}
                Space(8);v=BitConverter.ToDouble(source,offset);offset+=8;
                Check(double.IsFinite(v));return;
            }
            if(v==0){Byte(0);return;}
            Byte(1);Space(8);BitConverter.TryWriteBytes(memory.AsSpan(offset,8),v);offset+=8;
        }
        void Field(ref V v)
        {
            Field(ref v.x);Field(ref v.y);Field(ref v.z);
            Check(Math.Abs(v.x)<100000 && Math.Abs(v.y)<100000 && Math.Abs(v.z)<100000);
        }
        int Count(int size,int max)
        {
            Field(ref size);Check(size>=0 && size<=max);return size;
        }
        void String(ref string text,int max)
        {
            int bytes=Count(!read && text!=null?Utf.GetByteCount(text):0,max*4);
            Space(bytes);
            if(read)text=bytes==0?"":Utf.GetString(source,offset,bytes);
            else if(bytes>0)Utf.GetBytes(text,0,text.Length,source,offset);
            offset+=bytes;
            Check(text==null || text.Length<=max);
        }
        void Fixed(ref int[] set,int size)
        {
            if(read)set=new int[size];
            Check(set!=null && set.Length==size);
            for(int i=0;i<size;i++)Field(ref set[i]);
        }
        void Many<T>(List<T> rows,int limit,Action<T> sync) where T:class,new()
        {
            int n=Count(rows.Count,limit);
            for(int i=0;i<n;i++)
            {
                if(read)rows.Add(new T());
                sync(rows[i]);
            }
        }
        bool Exists(bool value)
        {
            Field(ref value);return value;
        }

        public byte[] Join(Profile profile)
        {
            Writing();Greeting(profile);
            return Finish().ToArray();
        }
        public Profile OpenJoin(byte[] data)
        {
            Reading(new ArraySegment<byte>(data),384);
            var p=new Profile();Greeting(p);Complete();return p;
        }
        void Greeting(Profile p)
        {
            int version=Protocol;Field(ref version);Check(version==Protocol);
            String(ref p.id,80);String(ref p.alias,24);Field(ref p.skins);
            SaveIntegrity.Check(p);
            Check(Guid.TryParseExact(p.id,"N",out _));
        }
        public ArraySegment<byte> Order(ClientOrder request)
        {
            Writing();Command(ref request);return Finish();
        }
        public ClientOrder ReadOrder(ArraySegment<byte> data)
        {
            Reading(data,96);
            var order=new ClientOrder();Command(ref order);Complete();return order;
        }
        void Command(ref ClientOrder request)
        {
            Field(ref request.serial);Field(ref request.level);Field(ref request.ack);Field(ref request.loaded);
            Check(request.serial>0 && request.level>=0 && request.ack>=0 && request.loaded>=0 && request.loaded<=1);
            ref Intent i=ref request.intent;
            Field(ref i.forward);Field(ref i.strafe);Field(ref i.yaw);Field(ref i.pitch);
            int held=(int)i.held,down=(int)i.down;Field(ref held);Field(ref down);
            Check(held>=0 && held<16384 && down>=0 && down<16384);
            i.held=(Buttons)held;i.down=(Buttons)down;
            i.choice=(Choice)Tag((byte)i.choice,(byte)Choice.Replace);
            Field(ref i.arg);Field(ref i.arg2);Field(ref i.item);Field(ref i.wheel);
            Check(i.Valid() && i.pitch>=-81.001f && i.pitch<=82.001f &&
                i.arg>=-1 && i.arg<=128 && i.arg2>=-1 && i.arg2<=128 && i.item>=0);
            i.yaw=V.Wrap(i.yaw);
        }
        public ArraySegment<byte> Snapshot(GameState world,int mark,int after,out int plainSize)
        {
            Writing();
            Byte();Field(ref mark);State(world,after);
            var plain=Finish();
            plainSize=plain.Count;
            if(plain.Count<Threshold)return plain;
            writer.Position=0;writer.SetLength(0);
            writer.WriteByte(1);
            // Deflate is a transport optimisation only. The reader always enforces the raw size limit.
            using(var zip=new DeflateStream(writer,CompressionLevel.Fastest,true))zip.Write(memory,1,plain.Count-1);
            int n=(int)writer.Position;
            return n<plain.Count?new ArraySegment<byte>(packed,0,n):plain;
        }
        public GameState OpenSnapshot(ArraySegment<byte> frame,out int mark)
        {
            Reading(frame);
            byte type=Tag(0,1);
            if(type==1)
            {
                using var input=new MemoryStream(source,offset,end-offset,false);
                using var zip=new DeflateStream(input,CompressionMode.Decompress);
                int n=0;
                while(n<memory.Length)
                {
                    int size=zip.Read(memory,n,memory.Length-n);
                    if(size==0)break;
                    n+=size;
                }
                Check(n>0 && n<memory.Length);
                Reading(new ArraySegment<byte>(memory,0,n));
            }
            mark=0;Field(ref mark);Check(mark>0);
            var world=new GameState{game=new SaveGameData{run=new RunState()}};
            State(world,0);
            Complete();
            return world;
        }
    }
}
