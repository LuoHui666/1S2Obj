using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Trv2Obj
{
    // Vector3类替代Python的mathutils.Vector
    public class Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public Vector3(float[] values)
        {
            if (values.Length >= 3)
            {
                X = values[0];
                Y = values[1];
                Z = values[2];
            }
        }
    }

    // PartObj类
    public class PartObj
    {
        public string Name { get; set; }
        public List<float[]> Vertices { get; set; }
        public List<float[]> Uvs { get; set; }
        public List<int[]> Indices { get; set; }
        public List<int[]> Uvindices { get; set; }
        public List<float[]> Normals { get; set; }
        public List<PartObj> Child { get; set; }
        public float[] Coord { get; set; }
        public Vector3[] ScaleBase { get; set; }
        public float[] ScaleWhat { get; set; }
        public float[] Rotation { get; set; }
        public float[] Bbmax { get; set; }
        public float[] Bbmin { get; set; }
        public int[] Normalindice { get; set; }

        public PartObj()
        {
            Name = "";
            Vertices = new List<float[]>(); //v
            Uvs = new List<float[]>(); //vt
            Indices = new List<int[]>(); //f
            Uvindices = new List<int[]>(); //f vt
            Normals = new List<float[]>(); //vn
            Child = new List<PartObj>();
            Coord = new float[3];
            ScaleBase = new Vector3[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };
            ScaleWhat = new float[3] { 1, 1, 1 };
            Rotation = new float[3];
            Bbmax = new float[3];
            Bbmin = new float[3];
            Normalindice = new int[0];
        }
    }

    public class ImportKart
    {
        // 主程序入口
        public static void Main(string[] args)
        {
            Console.Title = "1S to Obj By LuoHui v1.1.0";
            ReadKart(@"C:\Users\Administrator\Desktop\kartrider\Data\_rhoOut\track\village_C115_jp\track.1s");
            if (args.Length > 0)
            {
                ReadKart(args[0]);
            }
            else
            {
                Console.WriteLine("请提供文件路径作为参数");
            }
        }

        // 主函数：读取kart文件
        public static void ReadKart(string filepath)
        {
            using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader f = new BinaryReader(fs))
            {
                f.BaseStream.Seek(0xC, SeekOrigin.Begin);
                byte[] flag = f.ReadBytes(6);
                if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E) //track
                {
                    f.ReadBytes(0x42);

                }
                else
                {
                    f.BaseStream.Seek(-6, SeekOrigin.Current);
                }

                int numOfObjs = f.ReadInt32();
                List<PartObj> objs = new List<PartObj>();
                for (int i = 0; i < numOfObjs; i++)
                {
                    flag = f.ReadBytes(6);
                    // AA 47 46 04 2A 19
                    if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19) //kart mesh
                    {
                        objs.Add(ReadMesh(f));
                    }
                    // AA 47 3C 03 07 0E
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E) //dummy
                    {
                        objs.Add(ReadDummy(f));
                    }
                    // AA 47 23 05 33 23
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23) //character body
                    {
                        objs.Add(ReadMesh(f, 1));
                        // Character body has additional data after mesh
                        int count = f.ReadInt32();
                        for (int j = 0; j < count; j++)
                        {
                            f.ReadBytes(0x64); // Skip 100 bytes for each additional entry
                        }
                        f.ReadBytes(1); // Skip 1 byte
                    }
                    // AA 47 F8 03 FC 14
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xF8 && flag[3] == 0x03 && flag[4] == 0xFC && flag[5] == 0x14) //track dummy
                    {
                        objs.Add(ReadTrackDummy(f));
                    }
                }
                foreach (PartObj obj in objs)
                {
                    WriteObj(obj, false);
                }
            }
        }

        // 读取dummy对象
        public static PartObj ReadDummy(BinaryReader f)
        {
            Console.WriteLine(f.BaseStream.Position);
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            int namecount = f.ReadInt32();
            string name = Encoding.Unicode.GetString(f.ReadBytes(namecount * 2)).Replace("\0", "");
            obj.Name = name;
            Console.WriteLine(name);

            int numberOfChild = f.ReadInt32();
            for (int i = 0; i < numberOfChild; i++)
            {
                byte[] flag = f.ReadBytes(6);
                if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
                {
                    if (numberOfChild == 1)
                    {
                        obj = ReadMesh(f);
                        obj.Name = name;
                    }
                    else
                    {
                        obj.Child.Add(ReadMesh(f));
                    }
                }
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E)
                {
                    obj.Child.Add(ReadDummy(f));
                }
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
                {
                    if (numberOfChild == 1)
                    {
                        obj = ReadMesh(f, 1);
                        obj.Name = name;
                    }
                    else
                    {
                        obj.Child.Add(ReadMesh(f, 1));
                    }
                }
                //AA 47 00 03 F2 0C CAMREA
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x00 && flag[3] == 0x03 && flag[4] == 0xF2 && flag[5] == 0x0C)
                {
                    //obj.Child.Add(ReadDummy(f));
                    //string CamName = Encoding.Unicode.GetString(f.ReadBytes(namecount * 2)).Replace("\0", "");
                    //暴力跳過 自動進步跳過CAMREA
                    var length = f.BaseStream.Length - f.BaseStream.Position;
                    while (f.BaseStream.Position < length - 1) // -1 避免越界
                    {
                        if (f.ReadByte() == 0xAA)
                        {
                            if (f.ReadByte() == 0x47)
                            {
                                // 回退 2 bytes，讓後面解析能從 0xAA 開始讀
                                f.BaseStream.Seek(-2, SeekOrigin.Current);
                                return obj;
                            }
                            else
                            {
                                f.BaseStream.Seek(-1, SeekOrigin.Current);
                            }
                        }
                    }

                }
                else
                {
                    //暴力跳過
                    var length = f.BaseStream.Length - f.BaseStream.Position;
                    while (f.BaseStream.Position < length - 1) // -1 避免越界
                    {
                        if (f.ReadByte() == 0x00)
                        {
                            if (f.ReadByte() == 0xAA)
                            {
                                if (f.ReadByte() == 0x27)
                                {
                                    obj.Child.Add(ReadTrackMesh(f));
                                    return obj;
                                }
                                else
                                {
                                    f.BaseStream.Seek(-2, SeekOrigin.Current);
                                }
                            }
                            else
                            {
                                f.BaseStream.Seek(-1, SeekOrigin.Current);
                            }
                        }
                    }
                }
            }

            f.ReadBytes(0x20); // 跳过32字节
            f.ReadBytes(4); // 跳过4字节

            // Character format has different coordinate structure
            float z = f.ReadSingle();
            float y = f.ReadSingle() * -1; // Y is inverted
            float x = 0; // X is always 0
            f.ReadBytes(4); // 跳过4字节
            obj.Coord = new float[] { x, y, z };

            // Scale values
            x = f.ReadSingle();
            y = f.ReadSingle();
            z = f.ReadSingle();
            obj.ScaleWhat = new float[] { x, y, z };

            // Bounding box min
            x = f.ReadSingle();
            y = f.ReadSingle();
            z = f.ReadSingle();
            obj.Bbmin = new float[] { x, y, z };

            // Bounding box max
            x = f.ReadSingle();
            y = f.ReadSingle();
            z = f.ReadSingle();
            obj.Bbmax = new float[] { x, y, z };


            f.ReadBytes(0x2E); // 跳过46字节
            return obj;
        }

        public static PartObj ReadTrackDummy(BinaryReader f)
        {
            Console.WriteLine(f.BaseStream.Position);
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            int namecount = f.ReadInt32();
            string name = Encoding.Unicode.GetString(f.ReadBytes(namecount * 2)).Replace("\0", "");
            obj.Name = name;

            int numberOfChild = f.ReadInt32();
            for (int i = 0; i < numberOfChild; i++)
            {
                byte[] flag = f.ReadBytes(6);
                if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
                {
                    if (numberOfChild == 1)
                    {
                        obj = ReadMesh(f);
                        obj.Name = name;
                    }
                    else
                    {
                        obj.Child.Add(ReadMesh(f));
                    }
                }
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E)
                {
                    obj.Child.Add(ReadDummy(f));
                }
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
                {
                    if (numberOfChild == 1)
                    {
                        obj = ReadMesh(f, 1);
                        obj.Name = name;
                    }
                    else
                    {
                        obj.Child.Add(ReadMesh(f, 1));
                    }
                }
                //AA 47 F8 03 FC 14 track.2
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xF8 && flag[3] == 0x03 && flag[4] == 0xFC && flag[5] == 0x14)
                {
                    obj.Child.Add(ReadTrackDummy(f));
                    obj = ReadTrackMesh(f);
                    obj.Name = name;
                }
                //AA 47 00 03 F2 0C CAMREA
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x00 && flag[3] == 0x03 && flag[4] == 0xF2 && flag[5] == 0x0C)
                {
                    //obj.Child.Add(ReadDummy(f));
                    //string CamName = Encoding.Unicode.GetString(f.ReadBytes(namecount * 2)).Replace("\0", "");
                    //暴力跳過 自動進步跳過CAMREA
                    var length = f.BaseStream.Length - f.BaseStream.Position;
                    while (f.BaseStream.Position < length - 1) // -1 避免越界
                    {
                        if (f.ReadByte() == 0xAA)
                        {
                            if (f.ReadByte() == 0x47)
                            {
                                // 回退 2 bytes，讓後面解析能從 0xAA 開始讀
                                f.BaseStream.Seek(-2, SeekOrigin.Current);
                                return obj;
                            }
                            else
                            {
                                f.BaseStream.Seek(-1, SeekOrigin.Current);
                            }
                        }
                    }

                }
            }

            Console.WriteLine(name);
            f.ReadBytes(0x20); // 跳过32字节
            f.ReadBytes(4); // 跳过4字节

            // Character format has different coordinate structure
            float z = f.ReadSingle();
            float y = f.ReadSingle() * -1; // Y is inverted
            float x = 0; // X is always 0
            f.ReadBytes(4); // 跳过4字节
            obj.Coord = new float[] { x, y, z };

            // Scale values
            x = f.ReadSingle();
            y = f.ReadSingle();
            z = f.ReadSingle();
            obj.ScaleWhat = new float[] { x, y, z };

            // Bounding box min
            x = f.ReadSingle();
            y = f.ReadSingle();
            z = f.ReadSingle();
            obj.Bbmin = new float[] { x, y, z };

            // Bounding box max
            x = f.ReadSingle();
            y = f.ReadSingle();
            z = f.ReadSingle();
            obj.Bbmax = new float[] { x, y, z };

            if (true)
            {
                f.ReadBytes(0x2E); // 跳过46字节
                // 暴力跳過更多未知參數到下一個節點 AA 47 3C 03 07 0E //兼容track
                //var length = f.BaseStream.Length - f.BaseStream.Position;
                //while (f.BaseStream.Position < length - 1) // -1 避免越界
                //{
                //    if (f.ReadByte() == 0xAA)
                //    {
                //        if (f.ReadByte() == 0x47)
                //        {
                //            if (f.ReadByte() == 0x3C)
                //            {
                //                if (f.ReadByte() == 0x03)
                //                {
                //                    if (f.ReadByte() == 0x07)
                //                    {
                //                        if (f.ReadByte() == 0x0E)
                //                        {
                //                            // 回退 2 bytes，讓後面解析能從 0xAA 開始讀
                //                            f.BaseStream.Seek(-6, SeekOrigin.Current);
                //                            return obj;
                //                        }
                //                    }
                //                }
                //            }
                //        }
                //    }
                //}

            }
            else
            {
                //嘗試詳細解析
                f.ReadBytes(0x25);
                //if (f.ReadBoolean())
                //{
                //    f.ReadBytes(0x23); //AA 47 2A 05 4B 22 0A 00 00 00
                //}
                if (f.ReadBoolean())
                {
                    f.ReadBytes(0x23); //AA 47 96 04 79 1A 05 00 04 00 00 00
                }
                f.ReadBytes(0x3); //padding?
                if (f.ReadBoolean())
                {
                    f.ReadBytes(0xC); //AA 47 96 04 79 1A
                }
                if (f.ReadBoolean())
                {
                    f.ReadBytes(0x4); //AA 27 00 00
                    name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                    f.ReadBytes(0x22); //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 00 00 00 00 00 00 00 80 3F 00
                }
                if (f.ReadBoolean())
                {
                    f.ReadBytes(0x4); //AA 27 01 00
                    name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                    f.ReadBytes(0xC); //00 00 00 00 00 00 00 00 01 00 00 00
                    name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");

                }
                f.ReadBytes(0x14);// to mesh
            }
            return obj;
        }

        public static PartObj ReadTrackMesh(BinaryReader f)
        {
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            float x, y, z;
            List<float[]> vertices = new List<float[]>();
            List<float[]> normals = new List<float[]>();
            List<float[]> uvs = new List<float[]>();
            List<int[]> faces = new List<int[]>();


            //模型點線面
            long lenSeek = f.BaseStream.Position;//模型Vertices開始位置
            int VertLen = f.ReadInt16();//Vertices 數量
            if (VertLen < 0 | VertLen > int.MaxValue)
            {
                Console.WriteLine($"ERR: VertLen: {VertLen} Pos: {lenSeek}");
            }

            var IsVertice = f.ReadByte(); // 00/01    01 = 有顶点数据
            if (IsVertice == 1)
            {
                for (int i = 0; i < VertLen; i++)
                {
                    //x = f.ReadSingle();
                    //y = f.ReadSingle();
                    //z = f.ReadSingle();
                    vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                }
            }
            else
            {
                Console.WriteLine($"Not Vertice: Index: {lenSeek}");
            }
            var IsNormals = f.ReadByte(); // 00/01    01 = 有Normals
            if (IsNormals == 1)
            {

                for (int i = 0; i < VertLen; i++)
                {
                    normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                }
            }

            long FFSeek = f.BaseStream.Position;//位置
            byte IsUnknow = f.ReadByte(); // 00/01   01的话跟着 FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF
            int FFCount = 0;
            if (IsUnknow == 1)
            {
                //br.ReadBytes(0xC * 2); // FF FF FF FF FF FF FF FF FF FF FF FF 不知道有多少组 肯定是C的倍数
                //暴力跳过
                byte CheckNext = f.ReadByte();
                while (CheckNext == 255)
                {
                    ++FFCount;
                    CheckNext = f.ReadByte();
                }
                //不是255的时候跳过 
                f.ReadBytes(0x1); // 00
            }
            f.ReadBytes(0x2); // 01 00
            long uvSeek = f.BaseStream.Position;//位置
            for (int i = 0; i < VertLen; i++)
            {
                uvs.Add(new float[] { f.ReadSingle(), 1 - f.ReadSingle() });
            }
            f.ReadBytes(1);//unknow 00/01
            long facesSeek = f.BaseStream.Position;

            short FacesLen = f.ReadInt16();
            if (FacesLen <= 0 || FacesLen > short.MaxValue)
            {
                Console.WriteLine($"ERR: FacesLen: {FacesLen} Pos: {facesSeek}");
            }

            // 讀取所有索引
            ushort[] indices = new ushort[FacesLen];
            for (int i = 0; i < FacesLen; i++)
                indices[i] = f.ReadUInt16();


            // ---------------------------
            // 自動判斷算法
            // ---------------------------
            bool useTriangleList = false;

            if (FacesLen % 3 == 0 && FacesLen >= 6) // 至少兩個三角形
            {
                int testTriangles = Math.Min(5, FacesLen / 3); // 前 5 個三角形檢測
                int degenerateCount = 0;

                for (int i = 0; i < testTriangles * 3; i += 3)
                {
                    ushort a = indices[i];
                    ushort b = indices[i + 1];
                    ushort c = indices[i + 2];
                    if (a == b || b == c || a == c)
                        degenerateCount++;
                }

                double degenerateRatio = (double)degenerateCount / testTriangles;
                if (degenerateRatio < 0.5) // 退化三角形少於 50% 就認為可以用 Triangle List
                    useTriangleList = true;
            }

            if (useTriangleList)
            {
                // ---------------------------
                // Triangle List 模式
                // ---------------------------
                for (int i = 0; i < indices.Length; i += 3)
                {
                    ushort a = indices[i];
                    ushort b = indices[i + 1];
                    ushort c = indices[i + 2];

                    if (a != b && b != c && a != c) // 避免退化
                        faces.Add(new int[] { a, b, c });
                }
            }
            else
            {
                // ---------------------------
                // Triangle Strip 模式
                // ---------------------------
                for (int i = 2; i < indices.Length; i++)
                {
                    ushort a, b, c;
                    if (i % 2 == 0)
                    {
                        a = indices[i - 2];
                        b = indices[i - 1];
                        c = indices[i];
                    }
                    else
                    {
                        a = indices[i - 1];
                        b = indices[i - 2];
                        c = indices[i];
                    }

                    if (a != b && b != c && a != c)
                        faces.Add(new int[] { a, b, c });
                }
            }

            obj.Vertices = vertices;
            obj.Normals = normals;
            obj.Uvs = uvs;
            obj.Indices = faces;

            var length = f.BaseStream.Length - f.BaseStream.Position;
            while (f.BaseStream.Position < length - 1) // -1 避免越界
            {
                if (f.ReadByte() == 0xAA)
                {
                    if (f.ReadByte() == 0x47)
                    {
                        if (f.ReadByte() == 0x3C)
                        {
                            if (f.ReadByte() == 0x03)
                            {
                                if (f.ReadByte() == 0x07)
                                {
                                    if (f.ReadByte() == 0x0E)
                                    {
                                        // 回退 2 bytes，讓後面解析能從 0xAA 開始讀
                                        f.BaseStream.Seek(-6, SeekOrigin.Current);
                                        return obj;
                                    }
                                    else
                                    {
                                        f.BaseStream.Seek(-5, SeekOrigin.Current);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            return obj;
        }

        // 读取mesh对象
        public static PartObj ReadMesh(BinaryReader f, int type = 0)
        {
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            int namecount = f.ReadInt32();
            string name = Encoding.Unicode.GetString(f.ReadBytes(namecount * 2)).Replace("\0", "");
            f.ReadBytes(4); // 跳过4字节

            if (type == 1) // Character body format
            {
                // Character body has different header structure
                float scaleX = f.ReadSingle();
                f.ReadBytes(0xC); // 跳过12字节
                float scaleY = f.ReadSingle();
                float rotX = f.ReadSingle();
                float rotY = f.ReadSingle() * -1; // Y rotation is inverted
                float rotZ = f.ReadSingle();
                float scaleZ = f.ReadSingle();
                obj.ScaleWhat = new float[] { scaleX, scaleY, scaleZ };

                // Position
                float x = f.ReadSingle();
                float y = f.ReadSingle();
                float z = f.ReadSingle();
                obj.Coord = new float[] { x, y, z };

                // Scale before (additional scale)
                x = f.ReadSingle();
                y = f.ReadSingle();
                z = f.ReadSingle();
                // Store as additional scale info

                // Bounding box min
                x = f.ReadSingle();
                y = f.ReadSingle();
                z = f.ReadSingle();
                obj.Bbmin = new float[] { x, y, z };

                // Bounding box max
                x = f.ReadSingle();
                y = f.ReadSingle();
                z = f.ReadSingle();
                obj.Bbmax = new float[] { x, y, z };

                f.ReadBytes(0x32); // 跳过50字节
            }
            else // Kart format (type 0)
            {
                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.ScaleWhat = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                f.ReadBytes(0x32); // 跳过50字节
            }

            Console.WriteLine(name);

            byte[] flag = f.ReadBytes(2);
            if (flag[0] == 0xAA && flag[1] == 0x27)
            {
                f.ReadBytes(2); // 跳过2字节

                List<float[]> vertices = new List<float[]>();
                List<float[]> uvs = new List<float[]>();
                List<int[]> indices = new List<int[]>();
                List<int[]> uvindices = new List<int[]>();
                List<float[]> normals = new List<float[]>();
                List<int> normalindices = new List<int>();

                Console.WriteLine($"vertices: {f.BaseStream.Position}");
                int verticescount = f.ReadInt32();

                if (type == 1) // Character body format
                {
                    // Character body has different vertex structure
                    long vertexOffset = f.BaseStream.Position;
                    f.BaseStream.Seek(vertexOffset, SeekOrigin.Begin);

                    for (int i = 0; i < verticescount; i++)
                    {
                        float x = f.ReadSingle();
                        float y = f.ReadSingle();
                        float z = f.ReadSingle();
                        vertices.Add(new float[] { x, y, z });
                        f.ReadBytes(0x18); // Skip 24 bytes after each vertex
                    }

                    f.BaseStream.Seek(vertexOffset + 12, SeekOrigin.Begin);
                    for (int i = 0; i < verticescount; i++)
                    {
                        float x = f.ReadSingle();
                        float y = f.ReadSingle();
                        float z = f.ReadSingle();
                        normals.Add(new float[] { x, y, z });
                        f.ReadBytes(0x18); // Skip 24 bytes after each normal
                    }

                    f.BaseStream.Seek(-12, SeekOrigin.Current); // Go back 12 bytes

                }
                else // Kart format (type 0)
                {
                    for (int i = 0; i < verticescount; i++)
                    {
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }

                    Console.WriteLine($"normals: {f.BaseStream.Position}");
                    int normalcount = f.ReadInt32();
                    for (int i = 0; i < normalcount; i++)
                    {
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }
                }


                Console.WriteLine($"uvs: {f.BaseStream.Position}");
                int uvcount = f.ReadInt32();
                f.ReadBytes(4); // 跳过4字节
                List<int[]> l = new List<int[]>();

                for (int i = 0; i < uvcount; i++)
                {
                    float x = (float)Math.Round(f.ReadSingle(), 4);
                    float y = (float)Math.Round(1 - f.ReadSingle(), 4);
                    uvs.Add(new float[] { x, y });

                    if (type == 1) // Character body format
                    {
                        f.ReadBytes(4); // Skip 4 bytes for character body
                    }
                    else // Kart format
                    {
                        l.Add(new int[] { f.ReadInt16(), f.ReadInt16() });
                    }
                }

                f.BaseStream.Seek(-4, SeekOrigin.Current);

                int structsLength = f.ReadInt32();
                long structsOffset = f.BaseStream.Position;

                f.BaseStream.Seek(structsOffset, SeekOrigin.Begin);
                for (int i = 0; i < structsLength; i++)
                {
                    int one = f.ReadInt16();
                    int two = f.ReadInt16();
                    int three = f.ReadInt16();
                    uvindices.Add(new int[] { one, two, three });
                    f.ReadBytes(14); // 跳过14字节
                }

                f.BaseStream.Seek(structsOffset + 12, SeekOrigin.Begin);
                for (int i = 0; i < structsLength; i++)
                {
                    int one = f.ReadInt16() + 1;
                    int two = f.ReadInt16() + 1;
                    int three = f.ReadInt16() + 1;
                    indices.Add(new int[] { one, two, three });
                    f.ReadBytes(14); // 跳过14字节
                }

                f.BaseStream.Seek(-12, SeekOrigin.Current);

                Console.WriteLine($"end: {f.BaseStream.Position}");

                obj.Name = name;
                obj.Vertices = vertices;
                obj.Uvs = uvs;
                obj.Indices = indices;
                obj.Uvindices = uvindices;
                obj.Normals = normals;
                obj.Normalindice = normalindices.ToArray();
            }
            return obj;
        }

        // 导出OBJ文件
        public static void WriteObj(PartObj obj, bool isChild = false)
        {
            string filename = obj.Name.Replace(" ", "_") + ".obj";
            string filepath = @"C:\Users\Administrator\Desktop\1\" + filename;

            using (StreamWriter writer = new StreamWriter(filepath, false, Encoding.UTF8))
            {
                // 写入对象信息
                WriteObjectInfo(writer, obj, false);
                //子節點合併到父節點
                if (obj.Vertices.Count == 0 && obj.Child.Count > 0)
                {
                    obj.Vertices = new List<float[]>();
                    obj.Normals = new List<float[]>();
                    obj.Uvs = new List<float[]>();
                    obj.Indices = new List<int[]>();

                    foreach (var child in obj.Child)
                    {
                        obj.Vertices.AddRange(child.Vertices);
                        obj.Normals.AddRange(child.Normals);
                        obj.Uvs.AddRange(child.Uvs);
                        obj.Indices.AddRange(child.Indices);
                    }
                }


                // 检查对象类型并写入相应内容
                if (obj.Vertices.Count == 0)
                {
                    // 空对象 - 创建小立方体几何体
                    CreateEmptyDummyGeometry(writer, obj);
                }
                else
                {
                    // Mesh对象 - 写入几何数据（位置已经通过变换应用）
                    writer.WriteLine($"# ===== MESH对象: {obj.Name} =====");
                    writer.WriteLine($"# 类型: 网格对象 (Mesh)");
                    writer.WriteLine($"# 顶点数量: {obj.Vertices.Count}");
                    writer.WriteLine($"# UV坐标数量: {obj.Uvs.Count}");
                    writer.WriteLine($"# 法线数量: {obj.Normals.Count}");
                    writer.WriteLine($"# 面数量: {obj.Indices.Count}");
                    writer.WriteLine($"# 原始位置: ({obj.Coord[0]:F6}, {obj.Coord[1]:F6}, {obj.Coord[2]:F6})");
                    writer.WriteLine($"# 原始缩放: ({obj.ScaleWhat[0]:F6}, {obj.ScaleWhat[1]:F6}, {obj.ScaleWhat[2]:F6})");
                    writer.WriteLine();

                    WriteGeometryData(writer, obj);
                }

                // 递归处理子对象 - 为每个子对象创建独立的OBJ文件
                //foreach (PartObj child in obj.Child)
                //{
                //    WriteObj(child, true);
                //}
            }

            Console.WriteLine($"已导出OBJ文件: {filepath}");
        }

        // 写入对象信息
        private static void WriteObjectInfo(StreamWriter writer, PartObj obj, bool isChild)
        {
            writer.WriteLine($"# OBJ文件由test1S生成");
            writer.WriteLine($"# 对象名称: {obj.Name}");
            writer.WriteLine($"# 顶点数量: {obj.Vertices.Count}");
            writer.WriteLine($"# UV坐标数量: {obj.Uvs.Count}");
            writer.WriteLine($"# 法线数量: {obj.Normals.Count}");
            writer.WriteLine($"# 面数量: {obj.Indices.Count}");
            writer.WriteLine($"# 位置: ({obj.Coord[0]:F6}, {obj.Coord[1]:F6}, {obj.Coord[2]:F6})");
            writer.WriteLine($"# 缩放: ({obj.ScaleWhat[0]:F6}, {obj.ScaleWhat[1]:F6}, {obj.ScaleWhat[2]:F6})");
            writer.WriteLine();
        }

        // 写入几何数据
        private static void WriteGeometryData1(StreamWriter writer, PartObj obj)
        {
            // 写入顶点数据（应用变换）
            foreach (float[] vertex in obj.Vertices)
            {
                float[] transformedVertex = ApplyTransform(vertex, obj);
                writer.WriteLine($"v {transformedVertex[0]:F6} {transformedVertex[1]:F6} {transformedVertex[2]:F6}");
            }
            writer.WriteLine();

            // 写入UV坐标数据
            foreach (float[] uv in obj.Uvs)
            {
                writer.WriteLine($"vt {uv[0]:F6} {uv[1]:F6}");
            }
            writer.WriteLine();

            // 写入法线数据（应用变换）
            foreach (float[] normal in obj.Normals)
            {
                float[] transformedNormal = ApplyNormalTransform(normal, obj);
                writer.WriteLine($"vn {transformedNormal[0]:F6} {transformedNormal[1]:F6} {transformedNormal[2]:F6}");
            }
            writer.WriteLine();

            // 写入面数据
            writer.WriteLine($"g {obj.Name}");
            for (int i = 0; i < obj.Indices.Count; i++)
            {
                int[] vertexIndices = obj.Indices[i];
                int[] uvIndices = obj.Uvindices[i];

                // OBJ格式: f v1/vt1/vn1 v2/vt2/vn2 v3/vt3/vn3
                writer.Write("f ");
                for (int j = 0; j < 3; j++)
                {
                    int vIdx = vertexIndices[j];
                    int vtIdx = uvIndices[j] + 1; // OBJ索引从1开始
                    // 法线索引：如果法线数量足够，使用对应的法线索引，否则使用1
                    int vnIdx = obj.Normals.Count > 0 ? Math.Min(vIdx, obj.Normals.Count) : 1;

                    writer.Write($"{vIdx}/{vtIdx}/{vnIdx}");
                    if (j < 2) writer.Write(" ");
                }
                writer.WriteLine();
            }
            writer.WriteLine();
        }
        private static void WriteGeometryData(StreamWriter writer, PartObj obj)
        {
            // 写入顶点数据（应用变换）
            foreach (float[] vertex in obj.Vertices)
            {
                float[] transformedVertex = ApplyTransform(vertex, obj);
                writer.WriteLine($"v {transformedVertex[0]:F6} {transformedVertex[1]:F6} {transformedVertex[2]:F6}");
            }
            writer.WriteLine();

            // 写入UV坐标数据（如果有）
            if (obj.Uvs != null && obj.Uvs.Count > 0)
            {
                foreach (float[] uv in obj.Uvs)
                {
                    writer.WriteLine($"vt {uv[0]:F6} {uv[1]:F6}");
                }
                writer.WriteLine();
            }

            // 写入法线数据（如果有）
            if (obj.Normals != null && obj.Normals.Count > 0)
            {
                foreach (float[] normal in obj.Normals)
                {
                    float[] transformedNormal = ApplyNormalTransform(normal, obj);
                    writer.WriteLine($"vn {transformedNormal[0]:F6} {transformedNormal[1]:F6} {transformedNormal[2]:F6}");
                }
                writer.WriteLine();
            }

            // 写入面数据
            writer.WriteLine($"g {obj.Name}");

            for (int i = 0; i < obj.Indices.Count; i++)
            {
                int[] vertexIndices = obj.Indices[i];
                int[] uvIndices = (obj.Uvindices != null && obj.Uvindices.Count > i) ? obj.Uvindices[i] : null;

                writer.Write("f ");
                for (int j = 0; j < 3; j++)
                {
                    int vIdx = vertexIndices[j] + 1; // OBJ索引从1开始

                    string faceElement;
                    if (uvIndices != null && uvIndices.Length > j && obj.Uvs.Count > 0)
                    {
                        int vtIdx = uvIndices[j] + 1;
                        int vnIdx = (obj.Normals.Count > 0) ? Math.Min(vIdx, obj.Normals.Count) : 0;

                        if (vnIdx > 0)
                            faceElement = $"{vIdx}/{vtIdx}/{vnIdx}";
                        else
                            faceElement = $"{vIdx}/{vtIdx}";
                    }
                    else
                    {
                        int vnIdx = (obj.Normals.Count > 0) ? Math.Min(vIdx, obj.Normals.Count) : 0;

                        if (vnIdx > 0)
                            faceElement = $"{vIdx}//{vnIdx}";
                        else
                            faceElement = $"{vIdx}/{vIdx}";
                    }

                    writer.Write(faceElement);
                    if (j < 2) writer.Write(" ");
                }
                writer.WriteLine();
            }

            writer.WriteLine();
        }


        // 为空的dummy对象创建小立方体几何体
        private static void CreateEmptyDummyGeometry(StreamWriter writer, PartObj obj)
        {
            writer.WriteLine($"# ===== 空对象: {obj.Name} =====");
            writer.WriteLine($"# 类型: 空对象 - 显示为小立方体");
            writer.WriteLine($"# 位置: ({obj.Coord[0]:F6}, {obj.Coord[1]:F6}, {obj.Coord[2]:F6})");
            writer.WriteLine($"# 缩放: ({obj.ScaleWhat[0]:F6}, {obj.ScaleWhat[1]:F6}, {obj.ScaleWhat[2]:F6})");
            writer.WriteLine();

            // 创建对象的组和对象
            writer.WriteLine($"g {obj.Name}");
            writer.WriteLine($"o {obj.Name}");

            // 创建一个小立方体来代表空对象的位置
            float size = 0.05f; // 立方体大小
            float x = obj.Coord[0];
            float y = obj.Coord[1];
            float z = obj.Coord[2];

            // 创建8个顶点的立方体
            float[][] cubeVertices = new float[][]
            {
                new float[] { x - size, y - size, z - size }, // 0
                new float[] { x + size, y - size, z - size }, // 1
                new float[] { x + size, y + size, z - size }, // 2
                new float[] { x - size, y + size, z - size }, // 3
                new float[] { x - size, y - size, z + size }, // 4
                new float[] { x + size, y - size, z + size }, // 5
                new float[] { x + size, y + size, z + size }, // 6
                new float[] { x - size, y + size, z + size }  // 7
            };

            // 写入顶点
            foreach (float[] vertex in cubeVertices)
            {
                writer.WriteLine($"v {vertex[0]:F6} {vertex[1]:F6} {vertex[2]:F6}");
            }

            // 创建简单的UV坐标
            float[][] cubeUVs = new float[][]
            {
                new float[] { 0.0f, 0.0f },
                new float[] { 1.0f, 0.0f },
                new float[] { 1.0f, 1.0f },
                new float[] { 0.0f, 1.0f }
            };

            foreach (float[] uv in cubeUVs)
            {
                writer.WriteLine($"vt {uv[0]:F6} {uv[1]:F6}");
            }

            // 创建法线
            float[][] cubeNormals = new float[][]
            {
                new float[] { 0.0f, 0.0f, -1.0f }, // 前面
                new float[] { 0.0f, 0.0f, 1.0f },  // 后面
                new float[] { 0.0f, -1.0f, 0.0f }, // 底面
                new float[] { 0.0f, 1.0f, 0.0f },  // 顶面
                new float[] { -1.0f, 0.0f, 0.0f }, // 左面
                new float[] { 1.0f, 0.0f, 0.0f }   // 右面
            };

            foreach (float[] normal in cubeNormals)
            {
                writer.WriteLine($"vn {normal[0]:F6} {normal[1]:F6} {normal[2]:F6}");
            }

            // 创建12个三角形面（立方体的6个面，每个面2个三角形）
            // 使用正确的顶点顺序和法线方向
            string[] cubeFaces = new string[]
            {
                // 前面 (z-) - 逆时针顺序
                "f 1/1/1 2/2/1 3/3/1",
                "f 1/1/1 3/3/1 4/4/1",
                // 后面 (z+) - 顺时针顺序
                "f 5/1/2 7/3/2 6/2/2",
                "f 5/1/2 8/4/2 7/3/2",
                // 底面 (y-) - 逆时针顺序
                "f 1/1/3 5/2/3 2/3/3",
                "f 2/3/3 5/2/3 6/4/3",
                // 顶面 (y+) - 顺时针顺序
                "f 3/1/4 7/3/4 4/2/4",
                "f 4/2/4 7/3/4 8/4/4",
                // 左面 (x-) - 逆时针顺序
                "f 1/1/5 4/2/5 5/3/5",
                "f 5/3/5 4/2/5 8/4/5",
                // 右面 (x+) - 顺时针顺序
                "f 2/1/6 6/2/6 3/3/6",
                "f 3/3/6 6/2/6 7/4/6"
            };

            foreach (string face in cubeFaces)
            {
                writer.WriteLine(face);
            }
            writer.WriteLine();
        }

        // 应用顶点变换
        private static float[] ApplyTransform(float[] vertex, PartObj obj)
        {
            // 1. 应用缩放矩阵变换
            float x = vertex[0] * obj.ScaleBase[0].X + vertex[1] * obj.ScaleBase[0].Y + vertex[2] * obj.ScaleBase[0].Z;
            float y = vertex[0] * obj.ScaleBase[1].X + vertex[1] * obj.ScaleBase[1].Y + vertex[2] * obj.ScaleBase[1].Z;
            float z = vertex[0] * obj.ScaleBase[2].X + vertex[1] * obj.ScaleBase[2].Y + vertex[2] * obj.ScaleBase[2].Z;

            // 2. 应用缩放因子
            x *= obj.ScaleWhat[0];
            y *= obj.ScaleWhat[1];
            z *= obj.ScaleWhat[2];

            // 3. 应用位置偏移
            x += obj.Coord[0];
            y += obj.Coord[1];
            z += obj.Coord[2];

            return new float[] { x, y, z };
        }

        // 应用法线变换（只应用旋转，不应用缩放和位移）
        private static float[] ApplyNormalTransform(float[] normal, PartObj obj)
        {
            // 法线只应用旋转矩阵变换
            float x = normal[0] * obj.ScaleBase[0].X + normal[1] * obj.ScaleBase[0].Y + normal[2] * obj.ScaleBase[0].Z;
            float y = normal[0] * obj.ScaleBase[1].X + normal[1] * obj.ScaleBase[1].Y + normal[2] * obj.ScaleBase[1].Z;
            float z = normal[0] * obj.ScaleBase[2].X + normal[1] * obj.ScaleBase[2].Y + normal[2] * obj.ScaleBase[2].Z;

            // 归一化法线
            float length = (float)Math.Sqrt(x * x + y * y + z * z);
            if (length > 0)
            {
                x /= length;
                y /= length;
                z /= length;
            }

            return new float[] { x, y, z };
        }
    }
}
