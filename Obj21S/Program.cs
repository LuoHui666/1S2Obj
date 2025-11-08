using EditorCore.Common;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace Obj21S
{
    internal class Program
    {
        [DllImport("meshoptimizer32.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "meshopt_stripify")]
        private static extern UIntPtr meshopt_stripify(
            [Out] uint[] destination,
            [In] uint[] indices,
            UIntPtr index_count,
            UIntPtr vertex_count,
            uint restart_index);

        public static int Stripify(uint[] indices, int vertexCount, out uint[] outStrip, uint restartIndex = 0xFFFFFFFFu)
        {
            var dest = new uint[indices.Length * 2];
            UIntPtr len = meshopt_stripify(dest, indices, new UIntPtr((uint)indices.Length), new UIntPtr((uint)vertexCount), restartIndex);
            int count = (int)len;
            outStrip = new uint[count];
            Array.Copy(dest, 0, outStrip, 0, count);
            return count;
        }
        static void Main(string[] args)
        {
            Console.Title = "Obj21S By LuoHui v1.0.1";
            Console.OutputEncoding = Encoding.UTF8;

            string objFile = @"C:\Users\Administrator\Desktop\test.obj";
            string hexOut = @"C:\Users\Administrator\Desktop\1\test.1s";

            var objs = ObjParser.LoadObjModels(objFile);

            //foreach (var obj in objs)
            //{
            //    Console.WriteLine($"Name: {obj.Name}");
            //    if (obj.Lines.Count == 0)
            //    {
            //        Console.WriteLine($"Vertices: {obj.Vertices.Count}");
            //        Console.WriteLine($"UV: {obj.UVs.Count}");
            //        Console.WriteLine($"Face: {obj.Faces.Count}");
            //    }
            //    else
            //    {
            //        Console.WriteLine($"Line: {obj.Lines.Count}");
            //    }
            //    Console.WriteLine();
            //}
            //ObjParser.SaveObj($@"C:\Users\Administrator\Desktop\1\", objs);
            ConvertObjTo1S(objs, hexOut);
        }

        public static void ConvertObjTo1S(List<ObjModel> objs, string outputPath, bool isStrip = false)
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                string Hex = "AA 47 98 05 F9 28 00 00 00 00 00 00 AA 47 3C 03 07 0E 01 00 0C 00 00 00 72 00 6F 00 6F 00 74 00 52 00 65 00 6C 00 65 00 6D 00 65 00 6E 00 74 00 01 00 00 00 AA 47 3C 03 07 0E 02 00 0A 00 00 00 53 00 63 00 65 00 6E 00 65 00 20 00 52 00 6F 00 6F 00 74 00 01 00 00 00 AA 47 3C 03 07 0E 03 00 08 00 00 00 42 00 79 00 4C 00 75 00 6F 00 48 00 75 00 69 00";
                bw.Write(Str2Hex(Hex)); //固定頭
                short id = 4, MeshId = 0;
                string text;

                var TrackModels = objs.Where(m =>
                    !string.IsNullOrEmpty(m.Name) &&
                    !m.Name.Contains("CheckPoint")
                );
                //模型對象數量
                bw.Write((int)TrackModels.Count());
                foreach (var obj in TrackModels)
                {
                    if (isStrip)
                    {
                        bw.Write(Str2Hex("AA 47 F8 03 FC 14")); //ReTriStrip
                    }
                    else
                    {
                        bw.Write(Str2Hex("AA 47 82 03 D4 10")); //ReTriList
                    }
                    bw.Write((short)id++);
                    text = obj.Name;
                    bw.Write((int)text.Length);
                    bw.Write(Encoding.Unicode.GetBytes(text));
                    bw.Write((int)0);

                    //模型的旋轉和坐標
                    Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F";
                    bw.Write(Str2Hex(Hex));

                    //0x18 bbmin bbmax計算
                    //Hex = "00 40 1C C6 00 40 1C C6 00 40 1C C6 00 40 1C 46 00 40 1C 46 00 40 1C 46";
                    //bw.Write(Str2Hex(Hex));
                    // 过滤出至少有3个分量的顶点
                    var validVertices = obj.Vertices.Where(v => v.Length >= 3).ToArray();
                    var bbmin = new float[3]
                    {
                        validVertices.Min(v => v[0]),
                        validVertices.Min(v => v[1]),
                        validVertices.Min(v => v[2])
                    };

                    var bbmax = new float[3]
                    {
                        validVertices.Max(v => v[0]),
                        validVertices.Max(v => v[1]),
                        validVertices.Max(v => v[2])
                    };

                    // 写入
                    foreach (float f in bbmin) bw.Write(f);
                    foreach (float f in bbmax) bw.Write(f);


                    Hex = "00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00";
                    bw.Write(Str2Hex(Hex));

                    //未知功能
                    bw.Write(false);
                    bw.Write(false);

                    //AlphaProperty 有奇怪的透明效果
                    if (false)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 4B 05 59 23"));
                        bw.Write((short)id++);
                        //未知參數
                        bw.Write(Str2Hex("01 05 00 00 00 06 00 00 00 00 05 00 00 00 00"));

                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //AA 47 45 06 39 32 BackFaceProperty 是否雙面顯示
                    if (false)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 45 06 39 32"));
                        bw.Write((short)id++);
                        //未知參數
                        bw.Write(Str2Hex("01 00 00 00"));

                    }
                    else
                    {
                        bw.Write(false);
                    }

                    bw.Write(false);
                    bw.Write(false);

                    //AA 47 96 04 79 1A 材質 TexProperty
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 96 04 79 1A"));
                        bw.Write((short)id++);
                        //可能是材質數量
                        bw.Write(Str2Hex("01 00 00 00"));

                        //材質名稱
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 27"));
                        bw.Write((short)MeshId++);

                        text = Path.GetFileNameWithoutExtension(obj.TexturePath); //材質名字不需要格式
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        //03 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 材質普通模式
                        //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 材質wrap模式
                        bw.Write(Str2Hex("01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00"));

                        //臨時
                        //00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00
                        //00 00 00 00 00 00 00 80 3F 00 01 AA 27 01 00 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 01 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                        //01 AA 47 2B 06 FF 2F 4F 01 00 00 00 00 84 1B 5F 7A 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 6E 00 03 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 AA 47 2B 06 FF 2F 50 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 35 05 00 00 AA 27 6F 00 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 85 EB 7F BF 35 05 00 00 00 00 80 BF 85 EB 7F BF 00 00 00 00 01 AA 47 2B 06 FF 2F 51 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 70 00 03 00 00 00 02 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 80 3F 01 AA 47 2B 06 FF 2F 52 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 71 00 03 00 00 00 02 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 80 3F 01 AA 47 2B 06 FF 2F 53 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 72 00 03 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00

                        //FloatTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        // unknow
                        bw.Write(Str2Hex("00 00 80 3F"));
                        //FloatTontroller
                        bw.Write(false);

                        //Property
                        if (true)
                        {
                            bw.Write(true);
                            bw.Write(Str2Hex("AA 27"));
                            bw.Write((short)MeshId++);

                            var Property = new PropertyNode
                            {
                                Name = "property",
                                Desc = "",
                                Attributes = new Dictionary<string, string>(),
                                Children = new List<PropertyNode>
                                {
                                    new PropertyNode
                                    {
                                        Name = "road",
                                        Desc = "",
                                        Attributes = new Dictionary<string, string>
                                        {
                                        },
                                        Children = new List<PropertyNode>()
                                    }
                                }
                            };
                            WriteProperty(Property, bw);

                        }
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00"));

                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //模型數據
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++); // Mesh ID

                    // ---- Vertices ----
                    bw.Write((short)obj.Vertices.Count);
                    bw.Write(true);
                    foreach (var v in obj.Vertices)
                    {
                        bw.Write(v[0]);
                        bw.Write(v[1]);
                        bw.Write(v[2]);
                        //Console.WriteLine($"f {v[0]} {v[1]} {v[2]}");
                    }

                    // ---- Normals ----
                    bw.Write(false); // 可添加優化

                    // ---- FF 區段 ----
                    bw.Write(false);

                    // ---- UV ----
                    bool hasUV = obj.UVs.Count > 0;
                    bw.Write(hasUV);
                    if (hasUV)
                    {
                        bw.Write((byte)0x00);
                        foreach (var uv in obj.UVs)
                        {
                            bw.Write(uv[0]);
                            bw.Write(uv[1]);
                        }
                    }
                    else
                    {
                        bw.Write((byte)0x00);
                    }
                    bw.Write((byte)0x00); // 結尾標記

                    // ---- Faces ----
                    if (isStrip)
                    {
                        uint[] strip;
                        int stripLen = Stripify(obj.Indices.ToArray(), obj.Vertices.Count, out strip);

                        // 寫入 strip 數據
                        bw.Write((short)stripLen);

                        // 同時收集 Hex 輸出
                        List<string> hexList = new List<string>();
                        byte[] lenBytes = BitConverter.GetBytes((short)stripLen);
                        hexList.Add(lenBytes[0].ToString("X2"));
                        hexList.Add(lenBytes[1].ToString("X2"));
                        foreach (var index in strip)
                        {
                            short val = (short)(index - 1); // 回到0基（若reader會+1）
                            bw.Write(val);

                            // 將 short 轉為兩個 byte，小端序 (Little Endian)
                            byte[] bytes = BitConverter.GetBytes(val);
                            hexList.Add(bytes[0].ToString("X2"));
                            hexList.Add(bytes[1].ToString("X2"));
                        }

                        // 打印十六進制結果
                        //string hexOutput = string.Join(" ", hexList);
                        //Console.WriteLine("strip data:");
                        //Console.WriteLine(hexOutput);
                    }
                    else
                    {
                        bw.Write((short)(obj.Faces.Count * 3));
                        foreach (var face in obj.Faces)
                        {
                            // 每個面都是三個頂點索引
                            bw.Write((short)(face.Item1)); // 已經是0基
                            bw.Write((short)(face.Item2));
                            bw.Write((short)(face.Item3));
                        }
                    }
                       
                    Console.WriteLine($"{obj.Name}: Ver: {obj.Vertices.Count}, UV: {obj.UVs.Count}, Face: {obj.Faces.Count} Texture: {obj.MaterialName}");
                }

                //返回三層嵌套
                Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00";
                bw.Write(Str2Hex(Hex));

                //手動解析
                if (false)
                {
                    Hex = "03 00 00 00 AA 47 49 02 DE 07 0B 01 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 00 00 03 00 00 00 05 00 00 00 65 00 6E 00 64 00 30 00 32 00 04 00 00 00 00 80 04 44 64 E6 2F 43 00 00 C6 42 FF FF EA 43 68 E6 2F 43 00 00 C6 42 00 80 04 44 64 E6 2F 43 00 00 F2 42 FF FF EA 43 68 E6 2F 43 00 00 F2 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 FF FF F9 43 66 E6 2F 43 00 00 C8 42 2A 14 C0 35 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 FA 43 00 00 4A 43 00 00 C8 42 2A 14 C0 35 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 05 00 00 00 73 00 74 00 61 00 72 00 74 00 04 00 00 00 00 80 04 44 FE FF 49 43 00 00 C6 42 00 00 EB 43 02 00 4A 43 00 00 C6 42 00 80 04 44 FE FF 49 43 00 00 F2 42 00 00 EB 43 02 00 4A 43 00 00 F2 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 00 00 FA 43 00 00 4A 43 00 00 C8 42 2A 14 C0 35 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 01 00 FA 43 00 40 12 44 00 00 C8 42 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 03 00 00 00 65 00 6E 00 64 00 04 00 00 00 00 80 04 44 00 40 12 44 00 00 C6 42 01 00 EB 43 00 40 12 44 00 00 C6 42 00 80 04 44 00 40 12 44 00 00 F2 42 01 00 EB 43 00 40 12 44 00 00 F2 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 01 00 FA 43 00 40 12 44 00 00 C8 42 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 02 00 FA 43 00 C0 1B 44 00 00 C8 42 2A 14 C0 35 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AA 47 8E 03 40 11 0C 01 00 00 00 00 00 00 00 FA 43 9A B9 C7 43 9A 99 99 3E 00 01 00 00 00 01 00 00 04 00 00 00 AA 47 4C 04 53 19 0D 01 05 00 00 00 74 00 72 00 61 00 63 00 6B 00 01 AA 27 C5 00 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 04 00 00 00 06 00 00 00 63 00 61 00 6D 00 65 00 72 00 61 00 00 00 00 00 01 00 00 00 03 00 00 00 66 00 61 00 72 00 03 00 00 00 38 00 30 00 30 00 00 00 00 00 03 00 00 00 66 00 6F 00 67 00 00 00 00 00 06 00 00 00 04 00 00 00 6D 00 6F 00 64 00 65 00 01 00 00 00 32 00 01 00 00 00 72 00 02 00 00 00 34 00 38 00 01 00 00 00 67 00 02 00 00 00 36 00 31 00 01 00 00 00 62 00 02 00 00 00 36 00 38 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 30 00 2E 00 33 00 03 00 00 00 65 00 6E 00 64 00 03 00 00 00 31 00 2E 00 30 00 00 00 00 00 03 00 00 00 73 00 75 00 6E 00 00 00 00 00 03 00 00 00 01 00 00 00 78 00 01 00 00 00 30 00 01 00 00 00 79 00 01 00 00 00 30 00 01 00 00 00 7A 00 02 00 00 00 2D 00 31 00 00 00 00 00 06 00 00 00 63 00 6F 00 75 00 72 00 73 00 65 00 00 00 00 00 00 00 00 00 01 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 04 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 05 00 00 00 65 00 6E 00 64 00 30 00 32 00 05 00 00 00 66 00 69 00 6E 00 61 00 6C 00 03 00 00 00 65 00 6E 00 64 00 00 00 00 00";
                    bw.Write(Str2Hex(Hex));
                }
                else
                {
                    //11個AA 47
                    bw.Write((int)3);
                    //AA 47 49 02 DE 07 ToRoad
                    bw.Write(Str2Hex("AA 47 49 02 DE 07"));
                    bw.Write((short)id++);

                    text = "RoadObj01"; //Road Name
                    bw.Write((int)text.Length);
                    bw.Write(Encoding.Unicode.GetBytes(text));
                    bw.Write(false);
                    bw.Write(false);

                    //過濾objs
                    var checkpointModels = objs
                        .Where(m => !string.IsNullOrEmpty(m.Name))
                        .Where(m => m.Name.Contains("CheckPoint"))
                        .Where(m => !m.Name.EndsWith("_TrackLine", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    bw.Write((int)checkpointModels.Count()); // 檢查點數量
                    var objByName = objs.ToDictionary(m => m.Name, m => m);
                    foreach (var checkpoint in checkpointModels)
                    {
                        //檢查點名字
                        var name = checkpoint.Name.Split('_');
                        text = name[name.Length - 1];
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));

                        //檢查點模型頂點
                        bw.Write((int)checkpoint.Vertices.Count()); // 檢查點數量
                        foreach (var checkpointVer in checkpoint.Vertices)
                        {
                            bw.Write(checkpointVer[0]);
                            bw.Write(checkpointVer[1]);
                            bw.Write(checkpointVer[2]);
                        }

                        //unknow 0x10
                        bw.Write(Str2Hex("02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00"));


                        text = ""; //event:devil / slowRight / slow / 機關名字
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        //機關數量
                        bw.Write((int)0);


                        // 線的處理
                        string expectedTrackLineName = checkpoint.Name + "_TrackLine";
                        if (!objByName.TryGetValue(expectedTrackLineName, out var trackLineModel))
                        {
                            Console.WriteLine($"TrackLine model not found: {expectedTrackLineName}");
                            bw.Write(0);
                            continue;
                        }

                        var trackPoints = new List<(float x, float y, float z)>();
                        foreach (int[] line in trackLineModel.Lines)
                        {
                            foreach (int localIndex in line)
                            {
                                if (localIndex >= 0 && localIndex < trackLineModel.Vertices.Count)
                                {
                                    float[] v = trackLineModel.Vertices[localIndex];
                                    trackPoints.Add((v[0], v[1], v[2]));
                                }
                                else
                                {
                                    Console.WriteLine($"⚠️ Vertex index out of range: {localIndex}");
                                }
                            }
                        }

                        // 寫入line 並計算方向
                        bw.Write(trackPoints.Count);

                        Vector3 Normalize(Vector3 v)
                        {
                            float len = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
                            if (len < 1e-9f) return new Vector3(0, 0, 0);
                            return new Vector3(v.X / len, v.Y / len, v.Z / len);
                        }

                        for (int i = 0; i < trackPoints.Count; i++)
                        {
                            var (x, y, z) = trackPoints[i];
                            bw.Write(x); bw.Write(y); bw.Write(z);

                            // 計算 track XY 方向（最後一點用前一段）
                            Vector3 forward;
                            if (i < trackPoints.Count - 1)
                            {
                                var next = trackPoints[i + 1];
                                forward = new Vector3(next.x - x, next.y - y, 0); // XY平面
                            }
                            else
                            {
                                var prev = trackPoints[i - 1];
                                forward = new Vector3(x - prev.x, y - prev.y, 0); // XY平面
                            }
                            forward = Normalize(forward);

                            // 旋轉 -90° 適配模型本地 Forward 軸
                            Vector3 rotatedForward = new Vector3(forward.Y, -forward.X, 0);

                            // Up 向量保持 Z 軸
                            Vector3 up = new Vector3(0, 0, 1);

                            // Right = Up × Forward
                            Vector3 right = Vector3.Cross(up, rotatedForward);
                            right = Normalize(right);

                            // Recompute Up = Forward × Right 保證正交
                            Vector3 actualUp = Vector3.Cross(rotatedForward, right);
                            actualUp = Normalize(actualUp);

                            // 寫入 bx (Right) 和 by (Up)
                            bw.Write(right.X); bw.Write(right.Y); bw.Write(right.Z);
                            bw.Write(actualUp.X); bw.Write(actualUp.Y); bw.Write(actualUp.Z);

                            // 計算 yaw/pitch/roll
                            double yaw = Math.Atan2(rotatedForward.Y, rotatedForward.X) * 180.0 / Math.PI;
                            double pitch = 0.0;
                            double roll = 0.0; // 不加90°

                            // optional log
                            Console.WriteLine($"{name[name.Length - 1]} Point:{i}: x:{x} y:{y} z:{z} Yaw:{yaw:F5}° Pitch:{pitch:F5}° Roll:{roll:F5}°");
                        }

                    }
                    //AA 47 8E 03 40 11 ToMinimap  自動讀取xt_minimap.png
                    bw.Write(Str2Hex("AA 47 8E 03 40 11"));
                    bw.Write((short)id++);
                    bw.Write(Str2Hex("00 00 00 00 00")); // unknow
                    bw.Write((float)500); //minimap X
                    bw.Write((float)399.45001220703125); //minimap Y
                    bw.Write(Str2Hex("9A 99 99 3E")); //minimap 改了小地圖位置也會變
                    bw.Write(Str2Hex("00 01 00 00 00 01 00 00 04 00 00 00")); //minimap 其他參數 每個地圖都一樣


                    //AA 47 4C 04 53 19 TrackObject
                    if (true)
                    {
                        bw.Write(Str2Hex("AA 47 4C 04 53 19"));
                        bw.Write((short)id++);

                        text = "track";
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        if (true)
                        {
                            bw.Write(true);
                            bw.Write(Str2Hex("AA 27"));
                            bw.Write((short)MeshId++);

                            var Property = new PropertyNode
                            {
                                Name = "property",
                                Desc = "",
                                Attributes = new Dictionary<string, string>(),
                                Children = new List<PropertyNode>
                                {
                                    new PropertyNode
                                    {
                                        Name = "camera",
                                        Desc = "",
                                        Attributes = new Dictionary<string, string>
                                        {
                                            { "far", "800" }
                                        },
                                        Children = new List<PropertyNode>()
                                    },
                                    new PropertyNode
                                    {
                                        Name = "fog",
                                        Desc = "",
                                        Attributes = new Dictionary<string, string>
                                        {
                                            { "mode", "2" },
                                            { "r", "48" },
                                            { "g", "61" },
                                            { "b", "68" },
                                            { "start", "0.3" },
                                            { "end", "1.0" }
                                        },
                                        Children = new List<PropertyNode>()
                                    },
                                    new PropertyNode
                                    {
                                        Name = "sun",
                                        Desc = "",
                                        Attributes = new Dictionary<string, string>
                                        {
                                            { "x", "0" },
                                            { "y", "0" },
                                            { "z", "-1" }
                                        },
                                        Children = new List<PropertyNode>()
                                    },
                                    new PropertyNode
                                    {
                                        Name = "course",
                                        Desc = "",
                                        Attributes = new Dictionary<string, string>(),
                                        Children = new List<PropertyNode>
                                        {
                                            new PropertyNode
                                            {
                                                Name = "road",
                                                Desc = "",
                                                Attributes = new Dictionary<string, string>
                                                {
                                                    { "name", "RoadObj01" },
                                                    { "start", "start" },
                                                    { "end", "end02" },
                                                    { "final", "end" }
                                                },
                                                Children = new List<PropertyNode>()
                                            }
                                        }
                                    }
                                }
                            };
                            WriteProperty(Property, bw);
                        }
                        else
                        {
                            bw.Write(false);
                        }
                    }



                    //AA 47 D1 03 B6 14 ToItemCube
                    if (false)
                    {
                        bw.Write(Str2Hex("AA 47 D1 03 B6 14"));
                        bw.Write((short)id++);

                        if (false)
                        {
                            bw.Write(true);
                            bw.Write(Str2Hex("AA 27"));
                            bw.Write((short)MeshId++);

                            var Property = new PropertyNode();
                            WriteProperty(Property, bw);
                        }
                        else
                        {
                            bw.Write(false);
                        }

                        //三維位置信息
                        bw.Write(Str2Hex("00 00 80 3F 00 00 00 00 00 00 00 00"));
                        bw.Write(Str2Hex("00 00 00 00 00 00 80 3F 00 00 00 00"));
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 80 3F"));
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00")); //坐標
                        bw.Write(Str2Hex("00 00 80 3F 00 00 80 3F 00 00 80 3F")); //scale
                        bw.Write((int)1); //ItemIndex
                    }


                    //最終寫入文件
                    File.WriteAllBytes(outputPath, ms.ToArray());
                }
            }
        }
        public static void WriteProperty(PropertyNode node, BinaryWriter writer)
        {
            // 写 Name：先写字符数（不是字节数！），再写 UTF-16 字节
            byte[] nameBytes = Encoding.Unicode.GetBytes(node.Name);
            writer.Write(nameBytes.Length / 2); // Unicode 每个字符 2 字节
            writer.Write(nameBytes);

            // 写 Desc：注意你 Parse 时是原始字符串，所以这里也写原始值（不要加引号）
            byte[] descBytes = Encoding.Unicode.GetBytes(node.Desc ?? "");
            writer.Write(descBytes.Length / 2);
            writer.Write(descBytes);

            // 写 Attributes 数量
            writer.Write(node.Attributes?.Count ?? 0);
            if (node.Attributes != null)
            {
                foreach (var kvp in node.Attributes)
                {
                    // Key
                    byte[] keyBytes = Encoding.Unicode.GetBytes(kvp.Key ?? "");
                    writer.Write(keyBytes.Length / 2);
                    writer.Write(keyBytes);

                    // Value
                    byte[] valueBytes = Encoding.Unicode.GetBytes(kvp.Value ?? "");
                    writer.Write(valueBytes.Length / 2);
                    writer.Write(valueBytes);
                }
            }

            // 写 Children 数量
            writer.Write(node.Children?.Count ?? 0);
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    WriteProperty(child, writer); // 递归
                }
            }
        }
        public static byte[] Str2Hex(string hexString)
        {
            return hexString
            .Split(' ', (char)StringSplitOptions.RemoveEmptyEntries)   // 按空格分割
            .Select(b => Convert.ToByte(b, 16))                 // 每個轉成byte
            .ToArray();
        }
    }
}
