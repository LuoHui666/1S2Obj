using EditorCore.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Obj21S
{
    internal class Program
    {
        public class TrackInfo
        {
            public string Name { get; set; }
            public Action<BinaryWriter> Writer { get; set; }
        }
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
            //string objFile = @"C:\Users\Administrator\Desktop\1\1merge.obj";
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
                //地圖地形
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
                        bw.Write(Str2Hex("AA 47 F8 03 FC 14")); //ReTriStrip
                    else
                        bw.Write(Str2Hex("AA 47 82 03 D4 10")); //ReTriList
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

                    //AlphaProperty 是否使用透明通道
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 4B 05 59 23"));
                        bw.Write((short)id++);
                        //01 05 00 00 00 06 00 00 00 00 05 00 00 00 00 空氣墻全透明 橙色 / 海浪
                        //00 05 00 00 00 06 00 00 00 01 05 00 00 00 7F 濺起的水花 / 方向圓形路牌 / 柵欄
                        //00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F 旗子背景透明 / 通用數量多
                        bw.Write(Str2Hex("00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F"));

                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //AA 47 45 06 39 32 BackFaceProperty 是否雙面顯示
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 45 06 39 32"));
                        bw.Write((short)id++);
                        //D3D12_CULL_MODE  1 = 繪製所有面 2 = 只繪製背面 3 = 只繪製正面
                        bw.Write((int)2);
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //FogProperty?
                    bw.Write(false);
                    //AA 47 92 04 56 1A MtlProperty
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
                        //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 XYwrap模式
                        //03 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 打豎wrap模式
                        //01 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 打橫wrap模式
                        bw.Write(Str2Hex("01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00"));

                        //FloatTontroller 材質滾動?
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
                                        Attributes = new Dictionary<string, string>(),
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
                    if (obj.Vertices.Count > 0)
                    {
                        bw.Write((short)obj.Vertices.Count);
                        bw.Write(true);
                        foreach (var v in obj.Vertices)
                        {
                            bw.Write(v[0]);
                            bw.Write(v[1]);
                            bw.Write(v[2]);
                            //Console.WriteLine($"f {v[0]} {v[1]} {v[2]}");
                        }
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    // ---- Normals ----
                    if (obj.Normals.Count > 0)
                    {
                        bw.Write(true);
                        foreach (var n in obj.Normals)
                        {
                            bw.Write(n[0]);
                            bw.Write(n[1]);
                            bw.Write(n[2]);
                            //Console.WriteLine($"vn {n[0]} {n[1]} {n[2]}");
                        }
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    // ---- FF 區段 ----
                    bw.Write(false);

                    // ---- UV ----
                    if (obj.UVs.Count > 0)
                    {
                        bw.Write(true);
                        bw.Write(false);
                        foreach (var uv in obj.UVs)
                        {
                            bw.Write(uv[0]);
                            bw.Write(1 - uv[1]);
                        }
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    bw.Write(false); // 結尾標記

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
                       
                    Console.WriteLine($"{obj.Name,-8}: Ver: {obj.Vertices.Count,-6} UV: {obj.UVs.Count,-6} Face: {obj.Faces.Count,-6} Texture: {obj.MaterialName}");
                }

                //返回三層嵌套
                Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00";
                bw.Write(Str2Hex(Hex));

                //地圖功能
                if (false)
                {
                    Hex = "0E 00 00 00 AA 47 49 02 DE 07 31 05 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 38 00 00 00 04 00 00 00 00 00 00 00 04 00 00 00 87 9C 52 44 2E 19 C8 44 1E B3 83 42 87 9C 5E 44 20 18 C8 44 1E B3 83 42 87 9C 52 44 2E 19 C8 44 1E B3 AB 42 87 9C 5E 44 20 18 C8 44 1E B3 AB 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 04 00 00 00 87 9C 58 44 A7 18 C8 44 1E B3 85 42 C1 E1 33 BA FC FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F0 86 58 44 92 9F 8A 44 1E B3 85 42 60 DB 33 BA FC FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F0 86 58 44 92 9F 8A 44 1E B3 85 42 60 DB 33 BA FC FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F EF 80 58 44 A9 0E 73 44 1E B3 85 42 5F D8 33 BA FC FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 09 00 00 00 68 00 69 00 67 00 68 00 73 00 74 00 61 00 72 00 74 00 1C 00 00 00 EF 80 52 44 B7 0F 73 44 1E B3 83 42 EF 80 5E 44 9C 0D 73 44 1E B3 83 42 EF 80 52 44 B7 0F 73 44 1E B3 AB 42 EF 80 5E 44 9C 0D 73 44 1E B3 AB 42 EF 80 5E 44 9C 0D 73 44 1E B3 83 42 EF 80 5E 44 9C 0D 73 44 1E B3 AB 42 81 7E 5E 44 D2 37 65 44 1E B3 83 42 81 7E 5E 44 51 38 65 44 1E B3 AB 42 EF 80 52 44 B7 0F 73 44 1E B3 83 42 EF 80 52 44 B7 0F 73 44 1E B3 AB 42 81 7E 52 44 EE 39 65 44 1E B3 83 42 81 7E 52 44 6C 3A 65 44 1E B3 AB 42 81 7E 5E 44 D2 37 65 44 1E B3 83 42 81 7E 5E 44 51 38 65 44 1E B3 AB 42 F5 75 5E 44 09 8F 34 44 DD D8 8E 42 0D 76 5E 44 80 16 35 44 5B 9F B6 42 81 7E 52 44 EE 39 65 44 1E B3 83 42 81 7E 52 44 6C 3A 65 44 1E B3 AB 42 F5 75 52 44 24 91 34 44 DD D8 8E 42 0D 76 52 44 9C 18 35 44 5B 9F B6 42 F5 75 5E 44 09 8F 34 44 DD D8 8E 42 0D 76 5E 44 81 16 35 44 5A 9F B6 42 B6 70 5E 44 3B 02 08 44 2E B5 A1 42 CA 70 5E 44 03 75 08 44 ED 8B C9 42 F5 75 52 44 24 91 34 44 DD D8 8E 42 0D 76 52 44 9C 18 35 44 5A 9F B6 42 B6 70 52 44 57 04 08 44 2E B5 A1 42 CA 70 52 44 1F 77 08 44 ED 8B C9 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 0C 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 14 00 16 00 17 00 14 00 17 00 15 00 18 00 1A 00 1B 00 18 00 1B 00 19 00 08 00 00 00 EF 80 58 44 A9 0E 73 44 1E B3 85 42 5F D8 33 BA FC FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 81 7E 58 44 E6 38 65 44 1E B3 85 42 2A D3 33 BA FB FF 7F BF 2C 77 CA 39 56 38 8E 34 29 77 CA 39 FF FF 7F 3F 81 7E 58 44 E6 38 65 44 1E B3 85 42 2A D3 33 BA FB FF 7F BF 2F 76 CA 39 A4 37 8E 34 2C 76 CA 39 FF FF 7F 3F CF 78 58 44 B4 CE 44 44 B9 08 88 42 5E B2 33 BA 3A D1 7F BF 21 B2 1A 3D 8D 54 D9 37 1F B2 1A 3D 3E D1 7F 3F F6 75 58 44 DD 96 34 44 FD D5 90 42 C1 D0 32 BA ED 8F 7E BF 59 BF D8 3D B1 40 98 38 56 BF D8 3D F0 8F 7E 3F F6 75 58 44 DD 96 34 44 FD D5 90 42 C0 D0 32 BA EC 8F 7E BF 65 BF D8 3D B9 40 98 38 62 BF D8 3D F0 8F 7E 3F B7 72 58 44 67 A6 1D 44 B5 BD 9E 42 76 F5 DD B9 EE BB 7F BF C6 A1 3A 3D 64 0E 3F 38 C1 A1 3A 3D EF BB 7F 3F B7 70 58 44 06 09 08 44 1E B3 A3 42 B6 1A 33 BA F5 F7 7E BF 64 A6 B7 3D 8F 01 81 38 61 A6 B7 3D F9 F7 7E 3F 07 00 00 00 68 00 69 00 67 00 68 00 65 00 6E 00 64 00 04 00 00 00 B6 70 52 44 57 04 08 44 2E B5 A1 42 B6 70 5E 44 3B 02 08 44 2E B5 A1 42 CA 70 52 44 1F 77 08 44 ED 8B C9 42 CA 70 5E 44 03 75 08 44 ED 8B C9 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 B7 70 58 44 06 09 08 44 1E B3 A3 42 B7 1A 33 BA F6 F7 7E BF 48 A6 B7 3D 7B 01 81 38 45 A6 B7 3D FA F7 7E 3F D8 6D 58 44 D1 CD 07 44 33 B3 A3 42 E8 89 33 BA AE 96 7F BF 00 1B 68 3D FC 0A 23 38 FC 1A 68 3D B2 96 7F 3F 00 00 00 00 04 00 00 00 D7 6D 52 44 3E CB 07 44 06 B4 A1 42 D7 6D 5E 44 22 C9 07 44 06 B4 A1 42 E4 6D 52 44 C6 13 08 44 92 A3 C9 42 E4 6D 5E 44 AB 11 08 44 92 A3 C9 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 05 00 00 00 D8 6D 58 44 D1 CD 07 44 33 B3 A3 42 E8 89 33 BA AE 96 7F BF FF 1A 68 3D FB 0A 23 38 FB 1A 68 3D B2 96 7F 3F 17 68 58 44 69 2B CB 43 1E B3 A3 42 8F CC 30 BA 62 AD 7B BF F9 61 3B 3E 17 A2 03 39 F6 61 3B 3E 66 AD 7B 3F 17 68 58 44 69 2B CB 43 1E B3 A3 42 8E CC 30 BA 62 AD 7B BF 05 62 3B 3E 20 A2 03 39 02 62 3B 3E 65 AD 7B 3F 5F 64 58 44 E4 DA A0 43 07 B9 A7 42 B3 D2 33 BA 01 FF 7F BF 2D 60 B3 3B 98 5C 7C 36 2A 60 B3 3B 05 FF 7F 3F 5D 51 58 44 C0 A3 DE C2 1E B3 A3 42 9E 0C 34 BA FC FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AA 47 49 02 DE 07 32 05 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 39 00 00 01 04 00 00 00 08 00 00 00 69 00 63 00 6F 00 75 00 74 00 65 00 6E 00 64 00 0C 00 00 00 E6 A7 30 44 B1 F1 65 43 1F B3 83 42 FC 1C 2F 44 20 D0 90 43 1F B3 83 42 E6 A7 30 44 B1 F1 65 43 1F B3 AB 42 FC 1C 2F 44 20 D0 90 43 1F B3 AB 42 FC 1C 2F 44 20 D0 90 43 1F B3 83 42 FC 1C 2F 44 20 D0 90 43 1F B3 AB 42 B2 4C 2A 44 E7 66 8F 43 46 B1 83 42 32 4C 2A 44 CA 66 8F 43 46 B1 AB 42 E6 A7 30 44 B1 F1 65 43 1F B3 83 42 E6 A7 30 44 B1 F1 65 43 1F B3 AB 42 A4 FB 2B 44 D7 2E 63 43 45 B1 83 42 24 FB 2B 44 9D 2E 63 43 45 B1 AB 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 9F A0 2F 44 B3 DD 86 43 1F B3 85 42 82 A4 7E BF CE 9E D2 BD AC FE AD 34 49 EF AE 34 FB B8 75 AF 00 00 80 3F 51 DC 2A 44 12 77 85 43 46 B1 85 42 FD 61 7E BF 6E D6 E5 BD 46 D4 CD B9 DA 86 CC B9 8B F2 38 B8 FF FF 7F 3F 00 00 00 00 14 00 00 00 A4 FB 2B 44 D6 2E 63 43 45 B1 83 42 B2 4C 2A 44 E7 66 8F 43 46 B1 83 42 24 FB 2B 44 9C 2E 63 43 45 B1 AB 42 32 4C 2A 44 CA 66 8F 43 46 B1 AB 42 B2 4C 2A 44 E7 66 8F 43 46 B1 83 42 32 4C 2A 44 CA 66 8F 43 46 B1 AB 42 A4 7F 14 44 B6 4C 89 43 F0 7F 83 42 A4 7F 14 44 B6 4C 89 43 F0 7F AB 42 A4 FB 2B 44 D7 2E 63 43 45 B1 83 42 24 FB 2B 44 9D 2E 63 43 45 B1 AB 42 C2 EB 16 44 07 63 57 43 F0 7F 83 42 C2 EB 16 44 07 63 57 43 F0 7F AB 42 9D B0 51 44 5E 0B 08 44 15 AE A1 42 9D B0 51 44 5E 0B 08 44 15 AE C9 42 84 B3 4D 44 8B CF DB 43 1A B3 A1 42 84 B3 4D 44 8B CF DB 43 1A B3 C9 42 9C B0 60 44 56 04 08 44 12 AE A1 42 9C B0 60 44 56 04 08 44 13 AE C9 42 0D 9D 5C 44 07 92 D8 43 17 B3 A1 42 0D 9D 5C 44 07 92 D8 43 17 B3 C9 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 06 00 00 00 51 DC 2A 44 12 77 85 43 46 B1 85 42 FD 61 7E BF 6E D6 E5 BD 46 D4 CD B9 DA 86 CC B9 8B F2 38 B8 FF FF 7F 3F 59 4E 15 44 A0 DC 7E 43 F0 7F 85 42 D2 A3 7C BF 18 5D 25 BE 88 9E AC 34 49 EF AE 34 FB B8 75 AF 00 00 80 3F 59 4E 15 44 A0 DC 7E 43 F0 7F 85 42 D2 A3 7C BF 18 5D 25 BE 88 9E AC 34 49 EF AE 34 FB B8 75 AF 00 00 80 3F 9D B0 56 44 06 09 08 44 14 AE A3 42 A7 10 F0 BA E4 FF 7F BF FB 3A CD 2F 49 EF AE 34 FB B8 75 AF 00 00 80 3F 9D B0 56 44 06 09 08 44 14 AE A3 42 A7 10 F0 BA E4 FF 7F BF FB 3A CD 2F 49 EF AE 34 FB B8 75 AF 00 00 80 3F 07 AC 52 44 0A BB DA 43 19 B3 A3 42 37 34 DD BD 9B 80 7E BF F7 33 16 33 49 EF AE 34 FB B8 75 AF 00 00 80 3F 0A 00 00 00 69 00 63 00 6F 00 75 00 74 00 73 00 74 00 61 00 72 00 74 00 0C 00 00 00 0D 9D 5C 44 07 92 D8 43 17 B3 A1 42 84 B3 4D 44 8B CF DB 43 1A B3 A1 42 0D 9D 5C 44 07 92 D8 43 17 B3 C9 42 84 B3 4D 44 8B CF DB 43 1A B3 C9 42 84 B3 4D 44 8A CF DB 43 1A B3 A1 42 84 B3 4D 44 8A CF DB 43 1A B3 C9 42 5E AE 4C 44 B0 76 CE 43 4D B3 A1 42 51 A7 4C 44 99 30 CE 43 4E AF C9 42 0D 9D 5C 44 08 92 D8 43 17 B3 A1 42 0D 9D 5C 44 08 92 D8 43 17 B3 C9 42 0A 7C 56 44 72 84 CA 43 4B B3 A1 42 FD 74 56 44 5A 3E CA 43 4C AF C9 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 07 AC 52 44 0A BB DA 43 19 B3 A3 42 12 34 DD BD 9B 80 7E BF DE 33 16 33 49 EF AE 34 FB B8 75 AF 00 00 80 3F DA 94 51 44 0F 7A CC 43 19 B3 A3 42 64 F8 49 BE 88 DE 7A BF 05 C9 E4 BC 4F 8F B4 BB B3 49 E0 BC 70 E6 7F 3F 00 00 00 00 16 00 00 00 0A 7C 56 44 71 84 CA 43 4B B3 A1 42 5E AE 4C 44 B0 76 CE 43 4D B3 A1 42 FD 74 56 44 5A 3E CA 43 4C AF C9 42 51 A7 4C 44 9A 30 CE 43 4E AF C9 42 5E AE 4C 44 B0 76 CE 43 4D B3 A1 42 51 A7 4C 44 9A 30 CE 43 4E AF C9 42 5F FE 45 44 36 38 AC 43 52 5B 98 42 28 C7 45 44 27 71 AB 43 C2 32 C0 42 35 1D 3B 44 AD 10 98 43 83 86 8A 42 71 B8 3A 44 D1 8E 97 43 82 59 B2 42 FC 1C 2F 44 20 D0 90 43 1F B3 83 42 FC 1C 2F 44 20 D0 90 43 1F B3 AB 42 0A 7C 56 44 71 84 CA 43 4B B3 A1 42 FD 74 56 44 5A 3E CA 43 4C AF C9 42 93 9C 50 44 46 08 A3 43 32 F5 98 42 43 6C 50 44 57 47 A2 43 C1 D0 C0 42 33 26 45 44 4F 11 86 43 07 A1 8C 42 AE C1 44 44 C9 6D 85 43 6D 6C B4 42 49 8D 35 44 E4 E7 6A 43 1C 24 84 42 47 5F 35 44 DB B4 6A 43 FC 1C AC 42 E6 A7 30 44 B1 F1 65 43 1F B3 83 42 E6 A7 30 44 B1 F1 65 43 1F B3 AB 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 0E 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 0E 00 10 00 11 00 0E 00 11 00 0F 00 10 00 12 00 13 00 10 00 13 00 11 00 12 00 14 00 15 00 12 00 15 00 13 00 08 00 00 00 DA 94 51 44 0F 7A CC 43 19 B3 A3 42 80 F8 49 BE 86 DE 7A BF 35 C9 E4 BC 77 8F B4 BB E2 49 E0 BC 70 E6 7F 3F DD DD 4E 44 F7 45 B9 43 69 45 A0 42 A7 51 B4 BE 74 22 6F BF 02 5A 6E BD 35 91 8A BC 1D 9B 64 BD 75 90 7F 3F 4D 1A 4B 44 F7 A6 A9 43 64 4C 9B 42 E1 37 04 BF C0 27 5A BF E7 10 AC BD 35 98 1A BD 56 59 9A BD C9 16 7F 3F AD EF 45 44 8E 22 9C 43 5F E1 94 42 2C A6 30 BF 55 78 37 BF 98 0C CF BD DE 3D 83 BD 3C 0C A1 BD EF AD 7E 3F 76 00 40 44 CB 43 92 43 1E 86 8E 42 C5 DE 54 BF A2 E3 0B BF 42 7A CC BD EC F9 A1 BD 35 AC 7B BD 7E B6 7E 3F 12 EB 38 44 F8 21 8B 43 D3 D6 88 42 0F 88 6F BF 85 B5 B0 BE 09 8D 96 BD BA 7D 89 BD 45 1F F9 BC C5 4D 7F 3F 57 9C 31 44 4A 60 87 43 66 DC 85 42 12 F6 7C BF 90 01 1C BE 63 9D A1 BC 1D 2B 9E BC 95 F3 8A BB 32 F3 7F 3F 9F A0 2F 44 B3 DD 86 43 1F B3 85 42 82 A4 7E BF D3 9E D2 BD AC FE AD 34 49 EF AE 34 FB B8 75 AF 00 00 80 3F AA 47 49 02 DE 07 33 05 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 34 00 00 01 06 00 00 00 09 00 00 00 69 00 63 00 69 00 6E 00 73 00 74 00 61 00 72 00 74 00 10 00 00 00 05 AB 2E 44 17 39 99 44 3C 66 37 42 B4 EC 30 44 14 18 9E 44 3C 66 37 42 05 AB 2E 44 17 39 99 44 1E B3 83 42 B4 EC 30 44 14 18 9E 44 1E B3 83 42 B4 EC 30 44 14 18 9E 44 3C 66 37 42 B4 EC 30 44 14 18 9E 44 1E B3 83 42 2E B0 42 44 7A B1 9A 44 50 11 4F 42 84 1D 42 44 92 E4 9A 44 51 24 8F 42 25 76 48 44 BB 8B 98 44 AB A1 5D 42 B4 F4 47 44 3F CD 98 44 45 66 96 42 05 AB 2E 44 17 39 99 44 3C 66 37 42 05 AB 2E 44 17 39 99 44 1E B3 83 42 F9 4B 3E 44 31 2A 96 44 00 05 53 42 1F BA 3D 44 96 60 96 44 84 1A 91 42 B5 C9 41 44 89 D2 94 44 A4 0B 5F 42 45 48 41 44 0C 14 95 44 42 1B 97 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 04 00 00 00 DC CB 2F 44 96 A8 9B 44 3C 66 3B 42 9E 65 79 3F 9D 12 67 BE 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 29 8D 38 44 41 60 9A 44 CB 49 43 42 DC A9 6E 3F 18 54 B2 BE F4 12 C8 3D E9 D6 B7 BD 95 33 1F 3D B5 C5 7E 3F 55 5E 40 44 D4 78 98 44 B8 8B 54 42 83 AB 56 3F 64 C4 06 BF 6E B3 0F 3E E9 70 EA BD 6D 14 A7 3D 48 75 7D 3F 74 19 45 44 68 B2 96 44 00 4C 62 42 11 E3 3C 3F 3E D6 28 BF 65 11 13 3E 2B 1A CF BD D0 A5 D1 3D FD 55 7D 3F 00 00 00 00 0C 00 00 00 E3 CA 41 44 84 D9 94 44 83 FF 5E 42 64 68 48 44 61 8A 98 44 B5 98 5D 42 31 C7 41 44 C4 E2 94 44 A5 7E 97 42 B1 64 48 44 A1 93 98 44 3E CB 96 42 25 76 48 44 BB 8B 98 44 AB A1 5D 42 B4 F4 47 44 3F CD 98 44 45 66 96 42 0B E9 51 44 CF 38 92 44 36 A4 79 42 A8 BA 51 44 4F 70 92 44 C7 A4 A4 42 B5 C9 41 44 89 D2 94 44 A4 0B 5F 42 45 48 41 44 0C 14 95 44 42 1B 97 42 6F EE 48 44 63 05 90 44 F8 8B 7A 42 0C C0 48 44 E3 3C 90 44 A8 18 A5 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 03 00 00 00 74 19 45 44 68 B2 96 44 00 4C 62 42 11 E3 3C 3F 3E D6 28 BF 65 11 13 3E 2B 1A CF BD D0 A5 D1 3D FD 55 7D 3F 6C 4E 4A 44 EE C3 93 44 38 67 73 42 E0 48 12 3F AD C0 4F BF 9E E1 F9 3D FC DE 82 BD DF 73 D5 3D 65 14 7E 3F 6C 69 4D 44 DF 21 91 44 90 13 7E 42 6F 9F E0 3E 7C CA 64 BF 5D 24 C0 3D 79 70 14 BD 6A 9B B1 3D E2 DD 7E 3F 00 00 00 00 0C 00 00 00 6B EF 48 44 35 08 90 44 62 87 7A 42 FA E3 51 44 26 3A 92 44 3C A0 79 42 DE E9 48 44 18 16 90 44 30 41 A5 42 6E DE 51 44 08 48 92 44 9D CD A4 42 0B E9 51 44 CF 38 92 44 36 A4 79 42 A8 BA 51 44 4F 70 92 44 C7 A4 A4 42 83 9B 56 44 43 0F 8B 44 51 B3 83 42 81 94 56 44 CA 20 8B 44 52 AF AB 42 6F EE 48 44 63 05 90 44 F8 8B 7A 42 0C C0 48 44 E3 3C 90 44 A8 18 A5 42 26 CD 4C 44 6C 14 8A 44 51 B3 83 42 25 C6 4C 44 F3 25 8A 44 52 AF AB 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 03 00 00 00 6C 69 4D 44 DF 21 91 44 90 13 7E 42 6F 9F E0 3E 7C CA 64 BF 5D 24 C0 3D 79 70 14 BD 6A 9B B1 3D E2 DD 7E 3F 46 99 50 44 7A E4 8C 44 30 3B 84 42 D8 91 89 3E 3B 43 76 BF 5B FC 49 3D 43 72 3A BC 7D B2 44 3D 24 B0 7F 3F FB B3 51 44 B8 92 8A 44 1E B3 85 42 11 98 48 3E 32 F0 7A BF 64 C9 E4 3C 26 57 B3 BB BB 59 E0 3C 70 E6 7F 3F 00 00 00 00 0C 00 00 00 26 CD 4C 44 6C 14 8A 44 51 B3 83 42 83 9B 56 44 43 0F 8B 44 51 B3 83 42 25 C6 4C 44 F3 25 8A 44 52 AF AB 42 81 94 56 44 CA 20 8B 44 52 AF AB 42 83 9B 56 44 43 0F 8B 44 51 B3 83 42 81 94 56 44 CA 20 8B 44 52 AF AB 42 00 BA 5C 44 33 66 87 44 FF AD 83 42 00 BA 5C 44 33 66 87 44 00 AE AB 42 26 CD 4C 44 6C 14 8A 44 51 B3 83 42 25 C6 4C 44 F3 25 8A 44 52 AF AB 42 E6 CF 4D 44 70 99 86 44 FF AD 83 42 E6 CF 4D 44 70 99 86 44 00 AE AB 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 FB B3 51 44 B8 92 8A 44 1E B3 85 42 F4 97 48 3E 33 F0 7A BF 26 C9 E4 3C F6 56 B3 BB 7F 59 E0 3C 70 E6 7F 3F 9A C8 52 44 B1 DD 86 44 FF AD 85 42 2B 69 DA 3D 41 8A 7E BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 07 00 00 00 69 00 63 00 69 00 6E 00 65 00 6E 00 64 00 0C 00 00 00 E6 CF 4D 44 70 99 86 44 FF AD 83 42 00 BA 5C 44 33 66 87 44 FF AD 83 42 E6 CF 4D 44 70 99 86 44 FF AD AB 42 00 BA 5C 44 33 66 87 44 FF AD AB 42 00 BA 5C 44 33 66 87 44 FF AD 83 42 00 BA 5C 44 33 66 87 44 00 AE AB 42 34 5C 64 44 43 21 76 44 FF AD 83 42 34 5C 64 44 43 21 76 44 FF AD AB 42 E6 CF 4D 44 70 99 86 44 FF AD 83 42 E6 CF 4D 44 70 99 86 44 00 AE AB 42 B6 B0 51 44 DC 71 73 44 FF AD 83 42 B6 B0 51 44 DC 71 73 44 FF AD AB 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 9A C8 52 44 B1 DD 86 44 FF AD 85 42 2D 69 DA 3D 41 8A 7E BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AC A3 56 44 14 28 74 44 FF AD 85 42 78 C6 11 3E 86 64 7D BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 14 00 00 00 B6 B0 51 44 DC 71 73 44 FF AD 83 42 34 5C 64 44 43 21 76 44 FF AD 83 42 B6 B0 51 44 DC 71 73 44 FF AD AB 42 34 5C 64 44 43 21 76 44 FF AD AB 42 34 5C 64 44 43 21 76 44 FF AD 83 42 34 5C 64 44 43 21 76 44 FF AD AB 42 D1 C3 65 44 AA 0D 73 44 FF AD 83 42 D1 C3 65 44 AA 0D 73 44 FF AD AB 42 B6 B0 51 44 DC 71 73 44 FF AD 83 42 B6 B0 51 44 DC 71 73 44 FF AD AB 42 D1 C3 51 44 4E 0B 73 44 FF AD 83 42 D1 C3 51 44 4E 0B 73 44 FF AD AB 42 33 6E 17 44 24 2E A4 44 D5 FF 36 42 33 6E 17 44 24 2E A4 44 EB 7F 83 42 B4 EC 30 44 14 18 9E 44 3C 66 37 42 B4 EC 30 44 14 18 9E 44 1E B3 83 42 AC 94 14 44 0A 8C 9B 44 D5 FF 36 42 AC 94 14 44 0A 8C 9B 44 EB 7F 83 42 05 AB 2E 44 17 39 99 44 3C 66 37 42 05 AB 2E 44 17 39 99 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 08 00 00 00 AC A3 56 44 14 28 74 44 FF AD 85 42 78 C6 11 3E 86 64 7D BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D1 C3 56 44 E6 0B 73 44 FF AD 85 42 D4 40 F1 39 FE FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D1 C3 56 44 E6 0B 73 44 FF AD 85 42 D4 40 F1 39 FE FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F E5 4C 50 44 02 DC 6F 44 1E B3 85 42 C9 FF 7F BF 5F 66 27 BB 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F E5 4C 50 44 02 DC 6F 44 1E B3 85 42 C9 FF 7F BF 5E 66 27 BB 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 1C 65 15 44 7F 03 9E 44 D5 FF 3A 42 3E 95 7C 3F EC BF 26 BE 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 1C 65 15 44 7F 03 9E 44 D5 FF 3A 42 3E 95 7C 3F EC BF 26 BE 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F DC CB 2F 44 96 A8 9B 44 3C 66 3B 42 9E 65 79 3F 9C 12 67 BE 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AA 47 49 02 DE 07 34 05 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 00 01 34 00 00 00 00 00 00 00 0C 00 00 00 0C A4 29 43 BD 6F 03 44 77 CC CE 41 1A 48 EB 42 B8 71 03 44 77 CC CE 41 0C A4 29 43 BD 6F 03 44 3C 66 37 42 1A 48 EB 42 B8 71 03 44 3C 66 37 42 1A 48 EB 42 B8 71 03 44 77 CC CE 41 1A 48 EB 42 B8 71 03 44 3C 66 37 42 D7 5E EB 42 96 7D 14 44 77 CC CE 41 D7 5E EB 42 96 7D 14 44 3C 66 37 42 0C A4 29 43 BD 6F 03 44 77 CC CE 41 0C A4 29 43 BD 6F 03 44 3C 66 37 42 6A AF 29 43 4F 7B 14 44 77 CC CE 41 6A AF 29 43 4F 7B 14 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 0C A4 0F 43 BB 70 03 44 77 CC D6 41 85 E0 1B 3A FD FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 6B AF 0F 43 73 7C 14 44 77 CC D6 41 8F 72 33 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 6A AF 29 43 4F 7B 14 44 77 CC CE 41 D7 5E EB 42 96 7D 14 44 77 CC CE 41 6A AF 29 43 4F 7B 14 44 3C 66 37 42 D7 5E EB 42 96 7D 14 44 3C 66 37 42 D7 5E EB 42 96 7D 14 44 77 CC CE 41 D7 5E EB 42 96 7D 14 44 3C 66 37 42 0C 8D EB 42 8F 4B 35 44 77 CC CE 41 0C 8D EB 42 8F 4B 35 44 3C 66 37 42 6A AF 29 43 4F 7B 14 44 77 CC CE 41 6A AF 29 43 4F 7B 14 44 3C 66 37 42 85 C6 29 43 42 49 35 44 77 CC CE 41 85 C6 29 43 42 49 35 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 6B AF 0F 43 73 7C 14 44 77 CC D6 41 32 75 33 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 86 C6 0F 43 68 4A 35 44 77 CC D6 41 02 24 35 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 85 C6 29 43 42 49 35 44 77 CC CE 41 0C 8D EB 42 8F 4B 35 44 77 CC CE 41 85 C6 29 43 42 49 35 44 3C 66 37 42 0C 8D EB 42 8F 4B 35 44 3C 66 37 42 0C 8D EB 42 8F 4B 35 44 77 CC CE 41 0C 8D EB 42 8F 4B 35 44 3C 66 37 42 E4 99 EB 42 1F 56 3E 44 77 CC CE 41 E4 99 EB 42 1F 56 3E 44 3C 66 37 42 85 C6 29 43 42 49 35 44 77 CC CE 41 85 C6 29 43 42 49 35 44 3C 66 37 42 F1 CC 29 43 CB 53 3E 44 77 CC CE 41 F1 CC 29 43 CB 53 3E 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 86 C6 0F 43 68 4A 35 44 77 CC D6 41 02 24 35 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F2 CC 0F 43 F5 54 3E 44 77 CC D6 41 E9 45 37 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 F1 CC 29 43 CB 53 3E 44 77 CC CE 41 E4 99 EB 42 1F 56 3E 44 77 CC CE 41 F1 CC 29 43 CB 53 3E 44 3C 66 37 42 E4 99 EB 42 1F 56 3E 44 3C 66 37 42 E4 99 EB 42 1F 56 3E 44 77 CC CE 41 E4 99 EB 42 1F 56 3E 44 3C 66 37 42 9E 8F FC 42 67 13 49 44 77 CC CE 41 9E 8F FC 42 67 13 49 44 3B 66 37 42 F1 CC 29 43 CB 53 3E 44 77 CC CE 41 F1 CC 29 43 CB 53 3E 44 3C 66 37 42 E2 6D 2D 43 C7 97 43 44 77 CC CE 41 E2 6D 2D 43 C7 97 43 44 3B 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 04 00 00 00 F2 CC 0F 43 F5 54 3E 44 77 CC D6 41 15 43 37 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F EE 45 11 43 96 A5 42 44 77 CC D6 41 9B DC 3A 3E 98 B3 7B 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 10 4B 15 43 8F 05 46 44 77 CC D6 41 8F A0 CB 3E 08 E2 6A 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D8 DA 15 43 97 55 46 44 77 CC D6 41 3B F1 D7 3E EA 1D 68 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 E2 6D 2D 43 C7 97 43 44 77 CC CE 41 9E 8F FC 42 67 13 49 44 77 CC CE 41 E2 6D 2D 43 C7 97 43 44 3C 66 37 42 9E 8F FC 42 67 13 49 44 3C 66 37 42 9E 8F FC 42 67 13 49 44 77 CC CE 41 9E 8F FC 42 67 13 49 44 3C 66 37 42 16 07 1E 43 A9 5D 51 44 77 CC CE 41 16 07 1E 43 A9 5D 51 44 3C 66 37 42 F8 F0 30 43 83 17 53 44 77 CC CE 41 F8 F0 30 43 83 17 53 44 3C 66 37 42 E2 6D 2D 43 C7 97 43 44 77 CC CE 41 E2 6D 2D 43 C7 97 43 44 3C 66 37 42 55 F9 3C 43 D6 71 46 44 77 CC CE 41 55 F9 3C 43 D6 71 46 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 D8 DA 15 43 97 55 46 44 77 CC D6 41 48 F1 D7 3E E7 1D 68 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 71 F2 1B 43 12 C8 48 44 77 CC D6 41 C9 03 22 3F C3 35 46 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 80 23 24 43 FF B3 4A 44 77 CC D6 41 4F F3 4F 3F A1 4E 15 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AF 19 2F 43 38 2A 4C 44 77 CC D6 41 FB EE 6E 3F 09 D0 B7 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 26 F5 36 43 AC C4 4C 44 77 CC D6 41 4F 0D 79 3F 74 F3 6C 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 14 00 00 00 55 F9 3C 43 D6 71 46 44 77 CC CE 41 F8 F0 30 43 83 17 53 44 77 CC CE 41 55 F9 3C 43 D6 71 46 44 3C 66 37 42 F8 F0 30 43 83 17 53 44 3C 66 37 42 FA F0 30 43 83 17 53 44 77 CC CE 41 FA F0 30 43 83 17 53 44 3C 66 37 42 FE DA 4B 43 51 D2 53 44 77 CC CE 41 FE DA 4B 43 51 D2 53 44 3C 66 37 42 54 F9 3C 43 D6 71 46 44 77 CC CE 41 54 F9 3C 43 D6 71 46 44 3C 66 37 42 01 D4 4B 43 51 D2 46 44 77 CC CE 41 01 D4 4B 43 51 D2 46 44 3C 66 37 42 FB DA 4B 43 51 D2 53 44 77 CC CE 41 FB DA 4B 43 51 D2 53 44 3C 66 37 42 3E 4F 90 43 36 D3 53 44 77 CC CE 41 3E 4F 90 43 36 D3 53 44 3C 66 37 42 04 D4 4B 43 51 D2 46 44 77 CC CE 41 04 D4 4B 43 51 D2 46 44 3C 66 37 42 67 52 90 43 36 D3 46 44 77 CC CE 41 67 52 90 43 36 D3 46 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 05 00 00 00 26 F5 36 43 AC C4 4C 44 77 CC D6 41 52 0D 79 3F 35 F3 6C 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 18 2B 47 43 69 4C 4D 44 77 CC D6 41 6C C9 7F 3F 7A 21 27 3D 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 80 D7 4B 43 51 52 4D 44 77 CC D6 41 FE FF 7F 3F EC 8D 09 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 80 D7 4B 43 51 52 4D 44 77 CC D6 41 FE FF 7F 3F C3 15 09 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D3 50 90 43 36 53 4D 44 77 CC D6 41 FE FF 7F 3F 60 B9 F8 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 67 52 90 43 36 D3 46 44 77 CC CE 41 3E 4F 90 43 36 D3 53 44 77 CC CE 41 67 52 90 43 36 D3 46 44 3C 66 37 42 3E 4F 90 43 36 D3 53 44 3C 66 37 42 3E 4F 90 43 36 D3 53 44 77 CC CE 41 3E 4F 90 43 36 D3 53 44 3C 66 37 42 AC B5 A5 43 82 D4 53 44 77 CC CE 41 AC B5 A5 43 82 D4 53 44 3C 66 37 42 67 52 90 43 36 D3 46 44 77 CC CE 41 67 52 90 43 36 D3 46 44 3C 66 37 42 CC B7 A5 43 82 D4 46 44 77 CC CE 41 CC B7 A5 43 82 D4 46 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 D3 50 90 43 36 53 4D 44 77 CC D6 41 FE FF 7F 3F D4 DB F8 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F BC B6 A5 43 82 54 4D 44 77 CC D6 41 FF FF 7F 3F B7 57 A7 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 16 00 00 00 C8 B7 A5 43 82 D4 46 44 77 CC CE 41 AF B5 A5 43 82 D4 53 44 77 CC CE 41 C8 B7 A5 43 82 D4 46 44 3C 66 37 42 AF B5 A5 43 82 D4 53 44 3C 66 37 42 BD B5 A5 43 82 D4 53 44 77 CC CE 41 BD B5 A5 43 82 D4 53 44 3C 66 37 42 21 72 A6 43 92 D4 53 44 77 CC CE 41 21 72 A6 43 92 D4 53 44 3C 66 37 42 BA B7 A5 43 82 D4 46 44 77 CC CE 41 BA B7 A5 43 82 D4 46 44 3C 66 37 42 D1 71 A6 43 91 D4 46 44 77 CC CE 41 D1 71 A6 43 91 D4 46 44 3C 66 37 42 19 72 A6 43 92 D4 53 44 77 CC CE 41 19 72 A6 43 92 D4 53 44 3B 66 37 42 EA DC B9 43 54 CA 56 44 77 CC CE 41 EA DC B9 43 54 CA 56 44 3C 66 37 42 D9 71 A6 43 91 D4 46 44 77 CC CE 41 D9 71 A6 43 91 D4 46 44 3B 66 37 42 56 5E C3 43 82 57 4A 44 77 CC CE 41 56 5E C3 43 82 57 4A 44 3C 66 37 42 0C B1 CA 43 7C E1 4C 44 77 CC CE 41 0C B1 CA 43 7C E1 4C 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 0A 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 12 00 14 00 15 00 12 00 15 00 13 00 07 00 00 00 BC B6 A5 43 82 54 4D 44 77 CC D6 41 FF FF 7F 3F 3C CD 9C 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F9 71 A6 43 91 54 4D 44 77 CC D6 41 00 00 80 3F 50 6C 45 B8 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F9 71 A6 43 91 54 4D 44 77 CC D6 41 00 00 80 3F F1 4B 1C B8 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 01 55 AF 43 F5 AE 4D 44 77 CC D6 41 31 7F 7C 3F F0 D2 28 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F DC 8E B7 43 BD C2 4E 44 77 CC D6 41 4D 37 70 3F 0C 00 B1 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F CA 16 BE 43 9C 53 50 44 77 CC D6 41 E2 A6 5A 3F E5 24 05 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F FA 46 C2 43 E8 D5 51 44 77 CC D6 41 55 24 43 3F 89 B2 25 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 10 00 00 00 0C B1 CA 43 7C E1 4C 44 77 CC CE 41 EA DC B9 43 54 CA 56 44 77 CC CE 41 0C B1 CA 43 7C E1 4C 44 3C 66 37 42 EA DC B9 43 54 CA 56 44 3C 66 37 42 EA DC B9 43 54 CA 56 44 77 CC CE 41 EA DC B9 43 54 CA 56 44 3C 66 37 42 48 5C C1 43 40 9C 5F 44 77 CC CE 41 48 5C C1 43 40 9C 5F 44 3C 66 37 42 A3 79 C1 43 B6 52 61 44 77 CC CE 41 A3 79 C1 43 B6 52 61 44 3C 66 37 42 0B B1 CA 43 7C E1 4C 44 77 CC CE 41 0B B1 CA 43 7C E1 4C 44 3C 66 37 42 C6 FA D8 43 92 12 58 44 77 CC CE 41 C6 FA D8 43 92 12 58 44 3C 66 37 42 A3 79 DB 43 A0 50 61 44 77 CC CE 41 A3 79 DB 43 A0 50 61 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 06 00 00 00 FA 46 C2 43 E8 D5 51 44 77 CC D6 41 56 24 43 3F 88 B2 25 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F EC D9 C6 43 12 3D 54 44 77 CC D6 41 4D C2 1B 3F B0 29 4B 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F C0 64 CA 43 92 23 57 44 77 CC D6 41 97 D8 DC 3E E4 F5 66 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F CB F8 CC 43 4B C1 5A 44 77 CC D6 41 F3 9D 79 3E 09 47 78 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 7E 54 CE 43 75 2A 5F 44 77 CC D6 41 01 0D 8C 3D 96 66 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F A3 79 CE 43 AA 51 61 44 77 CC D6 41 9D 74 24 3A FD FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 A3 79 DB 43 A0 50 61 44 77 CC CE 41 A3 79 C1 43 B6 52 61 44 77 CC CE 41 A3 79 DB 43 A0 50 61 44 3C 66 37 42 A3 79 C1 43 B6 52 61 44 3C 66 37 42 A3 79 C1 43 B6 52 61 44 77 CC CE 41 A3 79 C1 43 B6 52 61 44 3C 66 37 42 80 52 BB 43 A5 2E 6B 44 77 CC CE 41 80 52 BB 43 A5 2E 6B 44 3C 66 37 42 A3 79 DB 43 A0 50 61 44 77 CC CE 41 A3 79 DB 43 A0 50 61 44 3C 66 37 42 C6 AF D4 43 C6 B6 6F 44 77 CC CE 41 C6 AF D4 43 C6 B6 6F 44 3C 66 37 42 9D 34 CE 43 50 1E 74 44 77 CC CE 41 9D 34 CE 43 50 1E 74 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 A3 79 CE 43 AA 51 61 44 77 CC D6 41 4B 70 24 3A FD FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 38 BA CD 43 A0 1A 66 44 77 CC D6 41 95 20 29 BE F1 7B 7C 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 9E A4 CB 43 DB 0E 6A 44 77 CC D6 41 6A 5D B3 BE F0 C6 6F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D8 7A C8 43 A6 42 6D 44 77 CC D6 41 BE 0D 09 BF 08 39 58 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8E C3 C4 43 7A A6 6F 44 77 CC D6 41 76 F9 2F BF 69 ED 39 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 10 00 00 00 9D 34 CE 43 50 1E 74 44 77 CC CE 41 80 52 BB 43 A5 2E 6B 44 77 CC CE 41 9D 34 CE 43 50 1E 74 44 3C 66 37 42 80 52 BB 43 A5 2E 6B 44 3C 66 37 42 81 52 BB 43 A4 2E 6B 44 77 CC CE 41 81 52 BB 43 A4 2E 6B 44 3C 66 37 42 8B F4 A7 43 44 D2 6E 44 77 CC CE 41 8B F4 A7 43 44 D2 6E 44 3B 66 37 42 12 7E A6 43 A5 D4 6E 44 77 CC CE 41 12 7E A6 43 A5 D4 6E 44 3C 66 37 42 9C 34 CE 43 50 1E 74 44 77 CC CE 41 9C 34 CE 43 50 1E 74 44 3C 66 37 42 61 47 B6 43 66 E3 7A 44 77 CC CE 41 61 47 B6 43 66 E3 7A 44 3C 66 37 42 83 82 A6 43 A5 D4 7B 44 77 CC CE 41 83 82 A6 43 A5 D4 7B 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 06 00 00 00 8E C3 C4 43 7A A6 6F 44 77 CC D6 41 80 F9 2F BF 60 ED 39 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 90 4E BF 43 62 F2 71 44 77 CC D6 41 89 D5 54 BF 52 42 0E 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 96 DF B8 43 24 A5 73 44 77 CC D6 41 BD FA 6C BF CB AA C1 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F A8 EF B0 43 70 D4 74 44 77 CC D6 41 78 F5 7A BF B5 36 4A 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F EE 0C A8 43 88 52 75 44 77 CC D6 41 DF EC 7F BF 93 EA C5 3C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 4A 80 A6 43 A5 54 75 44 77 CC D6 41 FC FF 7F BF 22 EC 2E 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 7F 82 A6 43 A5 D4 7B 44 77 CC CE 41 15 7E A6 43 A5 D4 6E 44 77 CC CE 41 7F 82 A6 43 A5 D4 7B 44 3C 66 37 42 15 7E A6 43 A5 D4 6E 44 3C 66 37 42 15 7E A6 43 A5 D4 6E 44 77 CC CE 41 15 7E A6 43 A5 D4 6E 44 3C 66 37 42 0D 7E 97 43 6E D5 6E 44 77 CC CE 41 0D 7E 97 43 6E D5 6E 44 3C 66 37 42 7F 82 A6 43 A5 D4 7B 44 77 CC CE 41 7F 82 A6 43 A5 D4 7B 44 3C 66 37 42 79 82 97 43 6E D5 7B 44 77 CC CE 41 79 82 97 43 6E D5 7B 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 4A 80 A6 43 A5 54 75 44 77 CC D6 41 FC FF 7F BF 01 CB 2D 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 43 80 97 43 6E 55 75 44 77 CC D6 41 FC FF 7F BF 87 1B 2E 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 79 82 97 43 6E D5 7B 44 77 CC CE 41 0D 7E 97 43 6E D5 6E 44 77 CC CE 41 79 82 97 43 6E D5 7B 44 3C 66 37 42 0D 7E 97 43 6E D5 6E 44 3C 66 37 42 0E 7E 97 43 6E D5 6E 44 77 CC CE 41 0E 7E 97 43 6E D5 6E 44 3C 66 37 42 31 4F 7C 43 98 2C 72 44 77 CC CE 41 31 4F 7C 43 98 2C 72 44 3C 66 37 42 24 DD 68 43 74 BB 76 44 77 CC CE 41 24 DD 68 43 74 BB 76 44 3C 66 37 42 78 82 97 43 6E D5 7B 44 77 CC CE 41 78 82 97 43 6E D5 7B 44 3C 66 37 42 B9 6C 89 43 EB 66 7E 44 77 CC CE 41 B9 6C 89 43 EB 66 7E 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 06 00 00 00 43 80 97 43 6E 55 75 44 77 CC D6 41 FC FF 7F BF 80 BA 2D 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F DB 9D 8F 43 BD A9 75 44 77 CC D6 41 9A B4 7B BF E3 C6 3A 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8A D7 88 43 22 AD 76 44 77 CC D6 41 BF 02 6B BF 58 09 CB 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 5A D0 83 43 CF 1C 78 44 77 CC D6 41 CD D9 4D BF 5B 30 18 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 78 58 7F 43 BE 15 7A 44 77 CC D6 41 2B C0 21 BF F6 6C 46 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 4B DB 7D 43 30 91 7A 44 77 CC D6 41 36 09 17 BF BB B2 4E 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 B9 6C 89 43 EB 66 7E 44 77 CC CE 41 24 DD 68 43 74 BB 76 44 77 CC CE 41 B9 6C 89 43 EB 66 7E 44 3C 66 37 42 24 DD 68 43 74 BB 76 44 3C 66 37 42 24 DD 68 43 73 BB 76 44 77 CC CE 41 24 DD 68 43 73 BB 76 44 3C 66 37 42 A4 24 59 43 FC 86 81 44 77 CC CE 41 A4 24 59 43 FC 86 81 44 3B 66 37 42 13 0B 59 43 D0 2C 82 44 77 CC CE 41 13 0B 59 43 D0 2C 82 44 3C 66 37 42 B9 6C 89 43 EC 66 7E 44 77 CC CE 41 B9 6C 89 43 EC 66 7E 44 3C 66 37 42 89 85 86 43 D8 2B 82 44 77 CC CE 41 89 85 86 43 D8 2B 82 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 04 00 00 00 4B DB 7D 43 30 91 7A 44 77 CC D6 41 3B 09 17 BF B8 B2 4E 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 80 F6 77 43 F6 3A 7D 44 77 CC D6 41 91 10 C1 BE 31 1A 6D 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 53 2B 74 43 F6 55 80 44 77 CC D6 41 D8 51 26 BE C7 99 7C 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 13 0B 73 43 54 2C 82 44 77 CC D6 41 56 22 18 3A FD FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 89 85 86 43 D8 2B 82 44 77 CC CE 41 13 0B 59 43 D0 2C 82 44 77 CC CE 41 89 85 86 43 D8 2B 82 44 3C 66 37 42 13 0B 59 43 D0 2C 82 44 3C 66 37 42 13 0B 59 43 D0 2C 82 44 77 CC CE 41 13 0B 59 43 D0 2C 82 44 3C 66 37 42 57 FC 66 43 F8 A1 88 44 77 CC CE 41 57 FC 66 43 F8 A1 88 44 3C 66 37 42 9A B7 6B 43 38 6D 89 44 77 CC CE 41 9A B7 6B 43 38 6D 89 44 3C 66 37 42 89 85 86 43 D8 2B 82 44 77 CC CE 41 89 85 86 43 D8 2B 82 44 3C 66 37 42 0E D3 89 43 58 43 85 44 77 CC CE 41 0E D3 89 43 58 43 85 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 13 0B 73 43 54 2C 82 44 77 CC D6 41 86 22 18 3A FD FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 6E 88 74 43 6D 40 84 44 77 CC D6 41 F5 3D 42 3E 23 5A 7B 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F B4 97 78 43 C2 E7 85 44 77 CC D6 41 EE E4 CE 3E 08 2B 6A 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 08 FC 7E 43 D0 3C 87 44 77 CC D6 41 23 2E 1F 3F 58 7E 48 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F DB AE 7F 43 48 58 87 44 77 CC D6 41 0E FB 23 3F 32 96 44 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 0F D3 89 43 58 43 85 44 77 CC CE 41 99 B7 6B 43 37 6D 89 44 77 CC CE 41 0F D3 89 43 58 43 85 44 3C 66 37 42 99 B7 6B 43 37 6D 89 44 3C 66 37 42 99 B7 6B 43 37 6D 89 44 77 CC CE 41 99 B7 6B 43 37 6D 89 44 3C 66 37 42 4D 5D 8A 43 BD 92 8C 44 77 CC CE 41 4D 5D 8A 43 BD 92 8C 44 3C 66 37 42 58 A4 96 43 0B EB 8C 44 77 CC CE 41 58 A4 96 43 0B EB 8C 44 3C 66 37 42 0F D3 89 43 58 43 85 44 77 CC CE 41 0F D3 89 43 58 43 85 44 3C 66 37 42 FA 9F 96 43 0B 6B 86 44 77 CC CE 41 FA 9F 96 43 0B 6B 86 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 DB AE 7F 43 48 58 87 44 77 CC D6 41 02 FB 23 3F 3D 96 44 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 95 32 84 43 DE 5C 88 44 77 CC D6 41 B3 52 4F 3F 55 2D 16 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 34 BB 89 43 4E 1E 89 44 77 CC D6 41 9E E4 6D 3F 42 22 BD 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F C6 36 90 43 5A 8E 89 44 77 CC D6 41 44 D9 7C 3F 49 2D 20 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 29 A2 96 43 0B AB 89 44 77 CC D6 41 FC FF 7F 3F 4C EA 2B BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 14 00 00 00 F6 9F 96 43 0B 6B 86 44 77 CC CE 41 5C A4 96 43 0B EB 8C 44 77 CC CE 41 F6 9F 96 43 0B 6B 86 44 3C 66 37 42 5C A4 96 43 0B EB 8C 44 3C 66 37 42 55 A4 96 43 0B EB 8C 44 77 CC CE 41 55 A4 96 43 0B EB 8C 44 3C 66 37 42 E2 94 98 43 F5 EA 8C 44 77 CC CE 41 E2 94 98 43 F5 EA 8C 44 3C 66 37 42 FD 9F 96 43 0B 6B 86 44 77 CC CE 41 FD 9F 96 43 0B 6B 86 44 3C 66 37 42 51 90 98 43 F6 6A 86 44 77 CC CE 41 51 90 98 43 F6 6A 86 44 3C 66 37 42 E2 94 98 43 F5 EA 8C 44 77 CC CE 41 E2 94 98 43 F5 EA 8C 44 3C 66 37 42 65 07 A0 43 A0 EA 8C 44 77 CC CE 41 65 07 A0 43 A0 EA 8C 44 3C 66 37 42 51 90 98 43 F6 6A 86 44 77 CC CE 41 51 90 98 43 F6 6A 86 44 3C 66 37 42 E4 02 A0 43 A1 6A 86 44 77 CC CE 41 E4 02 A0 43 A1 6A 86 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 04 00 00 00 29 A2 96 43 0B AB 89 44 77 CC D6 41 FC FF 7F 3F FA 1C 2B BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 99 92 98 43 F5 AA 89 44 77 CC D6 41 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 99 92 98 43 F5 AA 89 44 77 CC D6 41 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 24 05 A0 43 A0 AA 89 44 77 CC D6 41 FC FF 7F 3F 48 5C 31 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 E3 02 A0 43 A1 6A 86 44 77 CC CE 41 66 07 A0 43 A0 EA 8C 44 77 CC CE 41 E3 02 A0 43 A1 6A 86 44 3C 66 37 42 66 07 A0 43 A0 EA 8C 44 3C 66 37 42 66 07 A0 43 A0 EA 8C 44 77 CC CE 41 66 07 A0 43 A0 EA 8C 44 3C 66 37 42 36 07 C8 43 E1 E8 8C 44 3C 66 37 42 36 07 C8 43 E1 E8 8C 44 1E B3 83 42 E3 02 A0 43 A1 6A 86 44 77 CC CE 41 E3 02 A0 43 A1 6A 86 44 3C 66 37 42 B3 02 C8 43 E1 68 86 44 3C 66 37 42 B3 02 C8 43 E1 68 86 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 24 05 A0 43 A0 AA 89 44 77 CC D6 41 FC FF 7F 3F EF CA 31 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F4 04 C8 43 E1 A8 89 44 3C 66 3B 42 FC FF 7F 3F EF CA 31 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 B3 02 C8 43 E1 68 86 44 3C 66 37 42 36 07 C8 43 E1 E8 8C 44 3C 66 37 42 B3 02 C8 43 E1 68 86 44 1E B3 83 42 36 07 C8 43 E1 E8 8C 44 1E B3 83 42 36 07 C8 43 E1 E8 8C 44 3C 66 37 42 36 07 C8 43 E1 E8 8C 44 1E B3 83 42 56 78 DD 43 6A E6 8C 44 3C 66 37 42 56 78 DD 43 6A E6 8C 44 1E B3 83 42 B4 02 C8 43 E1 68 86 44 3C 66 37 42 B4 02 C8 43 E1 68 86 44 1E B3 83 42 CB 73 DD 43 6A 66 86 44 3C 66 37 42 CB 73 DD 43 6A 66 86 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 F4 04 C8 43 E1 A8 89 44 3C 66 3B 42 FC FF 7F 3F CC A8 31 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 10 76 DD 43 6A A6 89 44 3C 66 3B 42 FC FF 7F 3F 21 FE 32 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 CB 73 DD 43 6A 66 86 44 3C 66 37 42 56 78 DD 43 6A E6 8C 44 3C 66 37 42 CB 73 DD 43 6A 66 86 44 1E B3 83 42 56 78 DD 43 6A E6 8C 44 1E B3 83 42 59 78 DD 43 6A E6 8C 44 3C 66 37 42 59 78 DD 43 6A E6 8C 44 1E B3 83 42 ED 59 E6 43 C4 30 8D 44 3C 66 37 42 ED 59 E6 43 C4 30 8D 44 1E B3 83 42 C8 73 DD 43 6A 66 86 44 3C 66 37 42 C8 73 DD 43 6A 66 86 44 1E B3 83 42 28 60 EE 43 FF 01 87 44 3C 66 37 42 28 60 EE 43 FF 01 87 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 03 00 00 00 10 76 DD 43 6A A6 89 44 3C 66 3B 42 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 10 12 E6 43 9E D4 89 44 3C 66 3B 42 B7 C6 7B 3F AD 3E 39 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 0A 5D EA 43 61 19 8A 44 3C 66 3B 42 B9 80 73 3F 78 04 9E 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 12 00 00 00 26 60 EE 43 FF 01 87 44 3C 66 37 42 EF 59 E6 43 C4 30 8D 44 3C 66 37 42 26 60 EE 43 FF 01 87 44 1E B3 83 42 EF 59 E6 43 C4 30 8D 44 1E B3 83 42 F0 59 E6 43 C4 30 8D 44 3C 66 37 42 F0 59 E6 43 C4 30 8D 44 1E B3 83 42 C8 F5 ED 43 5C 96 8F 44 3C 66 37 42 C8 F5 ED 43 5C 96 8F 44 1E B3 83 42 02 7A EE 43 30 27 91 44 3C 66 37 42 02 7A EE 43 30 27 91 44 1E B3 83 42 24 60 EE 43 FE 01 87 44 3C 66 37 42 24 60 EE 43 FE 01 87 44 1E B3 83 42 2D 99 00 44 06 71 8A 44 3C 66 37 42 2D 99 00 44 06 71 8A 44 1E B3 83 42 26 3A 04 44 B4 B6 90 44 3B 66 37 42 26 3A 04 44 B4 B6 90 44 1E B3 83 42 01 3D 04 44 0C 26 91 44 3C 66 37 42 01 3D 04 44 0C 26 91 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 0A 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 0E 00 10 00 11 00 0E 00 11 00 0F 00 07 00 00 00 0A 5D EA 43 61 19 8A 44 3C 66 3B 42 CB 80 73 3F 06 04 9E 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 56 D0 EF 43 CC B6 8A 44 3C 66 3B 42 A5 0B 5B 3F DD 7E 04 3F B7 B1 2A B3 CB 0D 12 33 73 B0 B0 32 00 00 80 3F E4 38 F4 43 05 97 8B 44 3C 66 3B 42 B2 D7 31 3F 2E 24 38 3F 02 B4 3F B3 FB 2C 05 33 79 E4 09 33 00 00 80 3F BE 96 F7 43 01 BA 8C 44 3C 66 3B 42 A5 AD FA 3E B5 37 5F 3F 3F 16 F6 32 A5 F8 70 B2 EE 92 D6 B2 00 00 80 3F F0 E9 F9 43 B8 1F 8E 44 3C 66 3B 42 84 FD 90 3E 52 85 75 3F A8 81 E0 B2 82 4E FE 31 00 51 D7 32 00 00 80 3F 26 43 FB 43 FE F1 8F 44 3C 66 3B 42 DB 03 BC 3D 3F EB 7E 3F 0A 8D 44 33 8A 5A 90 B1 8E B8 43 B3 00 00 80 3F 02 7A FB 43 9E 26 91 44 3C 66 3B 42 25 F8 33 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 01 3D 04 44 0C 26 91 44 3C 66 37 42 02 7A EE 43 30 27 91 44 3C 66 37 42 01 3D 04 44 0C 26 91 44 1E B3 83 42 02 7A EE 43 30 27 91 44 1E B3 83 42 02 7A EE 43 30 27 91 44 3C 66 37 42 02 7A EE 43 30 27 91 44 1E B3 83 42 D2 7C EE 43 0A B9 96 44 3C 66 37 42 D2 7C EE 43 0A B9 96 44 1E B3 83 42 01 3D 04 44 0B 26 91 44 3C 66 37 42 01 3D 04 44 0B 26 91 44 1E B3 83 42 69 3E 04 44 E5 B7 96 44 3C 66 37 42 69 3E 04 44 E5 B7 96 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 02 7A FB 43 9E 26 91 44 3C 66 3B 42 54 31 34 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D2 7C FB 43 78 B8 96 44 3C 66 3B 42 54 31 34 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 69 3E 04 44 E5 B7 96 44 3C 66 37 42 D2 7C EE 43 0A B9 96 44 3C 66 37 42 69 3E 04 44 E5 B7 96 44 1E B3 83 42 D2 7C EE 43 0A B9 96 44 1E B3 83 42 D2 7C EE 43 0A B9 96 44 3C 66 37 42 D2 7C EE 43 0A B9 96 44 1E B3 83 42 52 DC F5 43 37 2A 9D 44 3C 66 37 42 52 DC F5 43 37 2A 9D 44 1E B3 83 42 EE 2F FB 43 71 D9 9E 44 3C 66 37 42 EE 2F FB 43 71 D9 9E 44 1E B3 83 42 69 3E 04 44 E5 B7 96 44 3C 66 37 42 69 3E 04 44 E5 B7 96 44 1E B3 83 42 5E F6 06 44 D6 57 9A 44 3C 66 37 42 5E F6 06 44 D6 57 9A 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 D2 7C FB 43 78 B8 96 44 3C 66 3B 42 5D 56 34 3A FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 02 3F FC 43 97 9A 98 44 3B 66 3B 42 0B C7 4F 3E B6 AC 7A 3F A8 C8 63 33 5B E0 38 B2 A1 0B 5F B3 00 00 80 3F 20 5F FE 43 1C 47 9A 44 3C 66 3B 42 52 79 CD 3E 04 7B 6A 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 95 F0 00 44 0C CD 9B 44 3C 66 3B 42 19 79 17 3F CB 60 4E 3F EE F4 A9 B3 BA 1F 49 33 5A 03 89 33 00 00 80 3F 2A 47 02 44 A3 98 9C 44 3C 66 3B 42 68 7A 31 3F 19 7E 38 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 5E F6 06 44 D6 57 9A 44 3C 66 37 42 EE 2F FB 43 71 D9 9E 44 3C 66 37 42 5E F6 06 44 D6 57 9A 44 1E B3 83 42 EE 2F FB 43 71 D9 9E 44 1E B3 83 42 EE 2F FB 43 71 D9 9E 44 3C 66 37 42 EE 2F FB 43 71 D9 9E 44 1E B3 83 42 1D C4 08 44 3B F2 A1 44 3C 66 37 42 1D C4 08 44 3B F2 A1 44 1E B3 83 42 4B C9 0C 44 1E 26 A2 44 3C 66 37 42 4B C9 0C 44 1E 26 A2 44 1E B3 83 42 5E F6 06 44 D6 57 9A 44 3C 66 37 42 5E F6 06 44 D6 57 9A 44 1E B3 83 42 08 C7 0C 44 1E A6 9B 44 3C 66 37 42 08 C7 0C 44 1E A6 9B 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 2A 47 02 44 A3 98 9C 44 3C 66 3B 42 63 7A 31 3F 1D 7E 38 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F C0 EE 04 44 CD B2 9D 44 3C 66 3B 42 74 13 56 3F 20 62 0C 3F 0F 95 AB 32 A6 7B 8F B2 92 2E 3C B2 00 00 80 3F 49 EF 07 44 38 75 9E 44 3C 66 3B 42 04 0E 70 3F 8B DF B1 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F CB 24 0B 44 66 D9 9E 44 3C 66 3B 42 89 1F 7E 3F 1D 89 F7 3D 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 2A C8 0C 44 1E E6 9E 44 3C 66 3B 42 FC FF 7F 3F 44 66 32 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 07 C7 0C 44 1E A6 9B 44 3C 66 37 42 4D C9 0C 44 1E 26 A2 44 3C 66 37 42 07 C7 0C 44 1E A6 9B 44 1E B3 83 42 4D C9 0C 44 1E 26 A2 44 1E B3 83 42 4D C9 0C 44 1E 26 A2 44 3C 66 37 42 4D C9 0C 44 1E 26 A2 44 1E B3 83 42 EC 73 14 44 72 25 A2 44 3C 66 37 42 EC 73 14 44 72 25 A2 44 1E B3 83 42 07 C7 0C 44 1E A6 9B 44 3C 66 37 42 07 C7 0C 44 1E A6 9B 44 1E B3 83 42 A4 71 14 44 72 A5 9B 44 3C 66 37 42 A4 71 14 44 72 A5 9B 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 2A C8 0C 44 1E E6 9E 44 3C 66 3B 42 FC FF 7F 3F 6F 0F 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F C8 72 14 44 72 E5 9E 44 3C 66 3B 42 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 06 00 00 00 68 00 69 00 67 00 68 00 69 00 6E 00 0C 00 00 00 A4 71 14 44 72 A5 9B 44 3C 66 37 42 EC 73 14 44 72 25 A2 44 3C 66 37 42 A4 71 14 44 72 A5 9B 44 1E B3 83 42 EC 73 14 44 72 25 A2 44 1E B3 83 42 EC 73 14 44 72 25 A2 44 3C 66 37 42 EC 73 14 44 72 25 A2 44 1E B3 83 42 63 12 15 44 64 25 A2 44 3C 66 37 42 63 12 15 44 64 25 A2 44 1E B3 83 42 A4 71 14 44 72 A5 9B 44 3C 66 37 42 A4 71 14 44 72 A5 9B 44 1E B3 83 42 1B 10 15 44 64 A5 9B 44 3C 66 37 42 1B 10 15 44 64 A5 9B 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 C8 72 14 44 72 E5 9E 44 3C 66 3B 42 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 3F 11 15 44 64 E5 9E 44 3C 66 3B 42 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 04 00 00 00 1B 10 15 44 64 A5 9B 44 3C 66 37 42 63 12 15 44 64 25 A2 44 3C 66 37 42 1B 10 15 44 64 A5 9B 44 1E B3 83 42 63 12 15 44 64 25 A2 44 1E B3 83 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 47 00 00 00 3F 11 15 44 64 E5 9E 44 3C 66 3B 42 FC FF 7F 3F EE CA 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 48 03 30 44 40 DE 9E 44 3C 66 3B 42 F6 FF 7F 3F 88 F8 90 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 48 03 30 44 40 DE 9E 44 3C 66 3B 42 F6 FF 7F 3F 88 F8 90 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F B3 1B 81 44 6C D7 9E 44 3C 66 3B 42 FC FF 7F 3F 11 50 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F B3 1B 81 44 6C D7 9E 44 3C 66 3B 42 FC FF 7F 3F 1C 27 33 BA 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F B7 EA 82 44 32 B4 9E 44 B6 14 3D 42 F1 C8 7B 3F 1F 48 2E BE 04 E3 78 3D 56 C1 6B BD 9D 40 C2 3C E5 80 7F 3F 01 42 84 44 FE 50 9E 44 06 0F 41 42 C8 2B 69 3F 46 CA CA BE 01 2B EE 3D 0B 1F C7 BD B0 2B 8B 3D 4A 31 7E 3F BC 3C 85 44 46 BA 9D 44 06 17 46 42 E8 D4 44 3F 29 FC 1E BF 50 CC 1B 3E 79 D2 CE BD 84 A6 EF 3D 65 EC 7C 3F DE 1D 86 44 C0 C0 9C 44 DC ED 4C 42 FB F7 0B 3F 89 48 52 BF 6D 2A 26 3E 4A 27 8E BD 4B 3D 18 3E D5 87 7C 3F 44 C7 86 44 64 68 9B 44 DF 7B 54 42 3C 6E AC 3E 86 26 6E BF ED FB 14 3E 20 B7 0A BD BB DE 11 3E AC 3D 7D 3F DE 47 87 44 B0 6D 99 44 4C 0B 5D 42 C9 9D 2C 3E 18 A3 7A BF 72 E4 E9 3D 7F C9 4D BC 34 E6 E8 3D A7 51 7E 3F C3 85 87 44 E7 70 97 44 C0 86 63 42 1C D6 A3 3D 20 2F 7E BF 0B 24 B4 3D 36 79 E7 BB 15 8F B3 3D FD 01 7F 3F C3 85 87 44 E7 70 97 44 C0 86 63 42 51 D6 A3 3D 1F 2F 7E BF F8 23 B4 3D 1E 79 E7 BB 03 8F B3 3D FD 01 7F 3F CE 8A 87 44 4C 75 95 44 50 78 6A 42 71 8C 56 BD B5 99 7D BF E4 2E 01 3E 98 2E 86 BB ED 93 01 3E A1 F0 7D 3F 3F 3E 87 44 D1 E2 92 44 08 4E 76 42 59 33 2B BE D7 55 79 BF 14 C5 1C 3E 67 A0 04 3C 2B 9D 1D 3E DB F0 7C 3F A2 84 86 44 75 A5 8F 44 DA D3 83 42 9C D3 82 BE 6D D0 73 BF 46 42 2A 3E 7B CE B8 3C E2 0A 2A 3E 31 61 7C 3F A0 F1 84 44 08 A3 8A 44 AF FE 91 42 E3 AF A6 BE 19 72 6E BF A8 8A 26 3E D0 AD 0E 3D 4B EB 23 3E 96 8A 7C 3F 4F 8A 82 44 F0 28 84 44 BC BE A2 42 66 13 B5 BE 22 04 6D BF C4 5D 08 3E 7E 5D 0D 3D 67 76 04 3E FD B1 7D 3F 82 67 80 44 62 FB 7C 44 0E BB AD 42 B2 13 AF BE 0C 7C 6F BF C4 74 B6 3D 4F 09 C0 3C 79 B5 B0 3D 84 F9 7E 3F E6 F6 7D 44 AE DD 74 44 28 75 B2 42 E6 5F A1 BE 0A AA 72 BF 59 12 3D 3D CE AE 3B 3C AB A5 37 3D CA B9 7F 3F E9 C5 7B 44 DE D9 6D 44 E3 DC B3 42 52 A5 8E BE 27 DD 75 BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F E9 C5 7B 44 DE D9 6D 44 E3 DC B3 42 33 A5 8E BE 2B DD 75 BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 30 8C 7A 44 05 81 68 44 B7 1C B4 42 F1 49 34 BE A6 FC 7B BF E2 6E 2A 3C 8F C4 F1 3A 86 BB 27 3C 74 FC 7F 3F BC 94 79 44 F8 22 61 44 FB FC B4 42 81 C2 BA BD FC E3 7E BF 85 74 95 3C 79 7F DC 3A 8A D1 94 3C 18 F5 7F 3F FC 0B 79 44 BD 80 57 44 45 9F B6 42 9C 29 CE BC 3E D9 7F BF EF F6 BF 3C 1D F6 1E 3A 7C E6 BF 3C 01 EE 7F 3F 6E 1A 79 44 2C 00 4A 44 18 56 B9 42 FE 04 E8 3C 46 CF 7F BF 21 4B D6 3C 1E 21 40 BA 99 35 D6 3C 93 E9 7F 3F F7 0A 7A 44 18 38 37 44 FA 3C BD 42 41 FF 87 3D 23 5B 7F BF 15 35 CB 3C AF A4 D8 BA 79 C1 CA 3C D6 EB 7F 3F 85 43 7C 44 F0 0D 19 44 9C 95 C1 42 A9 8D 84 3D 9D 75 7F BF D9 80 B2 3B 4C 63 BC B9 5E 1D B2 3B 07 FF 7F 3F 0B 7B 7C 44 1C 75 15 44 35 A8 C1 42 39 F2 60 3D 14 9D 7F BF 92 2C 3D BA 54 3A 26 38 7C E3 3C BA FC FF 7F 3F 0B 7B 7C 44 1C 75 15 44 35 A8 C1 42 A9 F2 60 3D 14 9D 7F BF DC 29 3D BA F1 37 26 38 C7 E0 3C BA FC FF 7F 3F A1 89 7D 44 27 1F 08 44 4F 7F C1 42 C7 7A DF 3D 7A 78 7E BF 54 5D 16 BB 83 E1 E8 39 7F 12 14 BB D4 FF 7F 3F 57 F4 7E 44 F0 41 FC 43 90 43 C1 42 29 30 33 3E 6A 0C 7C BF 39 3B 62 BB A3 C7 66 3A C2 85 5B BB 9B FF 7F 3F 18 83 80 44 EC 43 E9 43 5F F6 C0 42 CA E3 80 3E D7 C0 77 BF CD 59 8A BB 73 2F AF 3A FF 8F 83 BB 6A FF 7F 3F 74 F3 81 44 DE 49 D6 43 3A 9D C0 42 6D 36 A7 3E C8 F5 71 BF F3 35 92 BB 3B AA D9 3A EB E3 87 BB 59 FF 7F 3F 1D DF 83 44 66 59 C2 43 A6 3D C0 42 A3 F1 C6 3E B7 E1 6B BF 53 CE 89 BB 24 BE E3 3A A6 18 7B BB 6C FF 7F 3F 0F A2 86 44 08 23 AA 43 A5 D3 BF 42 F5 A1 DF 3E 93 49 66 BF 4A 2D 68 BB AC D2 CA 3A C1 DB 50 BB 97 FF 7F 3F 0F A2 86 44 08 23 AA 43 A5 D3 BF 42 1A A2 DF 3E 8A 49 66 BF A6 2B 68 BB 3D D1 CA 3A 47 DA 50 BB 97 FF 7F 3F 75 E2 87 44 E4 E7 A0 43 B9 31 BE 42 3B 6A 02 3F 71 8D 5B BF 0E 24 90 BD 9C 0A 12 3D 59 8E 78 BD 7A 5D 7F 3F 3B BF 89 44 3A 54 95 43 F6 87 B8 42 F6 49 0F 3F FC 88 51 BF F5 9F 04 BE F4 C1 94 3D F2 9C DB BD FF D7 7D 3F 9B 01 8D 44 7C DA 82 43 AB 10 AA 42 81 26 10 3F 1F A4 4E BF AE 60 35 BE 57 76 CE 3D DF 22 15 BE BC F3 7B 3F 10 41 8F 44 06 CF 69 43 B4 06 9E 42 31 E0 F8 3E 89 55 5B BF 34 5A 30 BE 34 26 AD 3D D7 A3 19 BE CC 2C 7C 3F DF 55 90 44 16 1F 58 43 F5 B7 97 42 D8 4C BB 3E 9B A2 6B BF D9 F3 0C BE B3 F8 4E 3D B8 1C 03 BE 2A 90 7D 3F 74 D5 90 44 A2 5E 4B 43 63 A6 94 42 A1 47 5A 3E 62 2C 79 BF 22 93 AD BD 6C 29 93 3C 9D A1 A9 BD 33 14 7F 3F AB 00 91 44 E4 14 3F 43 CB 81 93 42 D2 9C 1D BC EB FC 7F BF A9 16 A2 BA 86 91 47 B7 BD 14 A2 BA F3 FF 7F 3F AB 00 91 44 E4 14 3F 43 CB 81 93 42 F0 A9 1D BC EA FC 7F BF 55 27 A2 BA 0E A6 47 B7 69 25 A2 BA F3 FF 7F 3F 66 DA 90 44 8C C8 38 43 AC 31 92 42 31 CE A7 BE A2 F8 6D BF 50 CA 2C BE FA E8 64 BD DA 09 23 BE 3F 54 7C 3F 1E 5C 90 44 EA 7F 31 43 92 BA 8E 42 C0 F5 15 BF 74 8B 47 BF 3D 54 63 BE 6B 56 08 BE 8B E8 35 BE A4 9C 79 3F CA 81 8F 44 FE E8 2A 43 0E 8B 8A 42 11 4D 4D BF C4 6E 10 BF 8B 10 49 BE 41 50 24 BE 69 C2 E7 BD 3D 04 7B 3F 3A 7E 8E 44 F8 C4 26 43 B9 81 87 42 53 BC 6F BF 61 82 A7 BE 88 7D 01 BE 3B 67 F4 BD 67 53 2B BD E5 F1 7D 3F 9A 54 8D 44 8A CC 24 43 C4 ED 85 42 02 C7 7E BF E6 00 B8 BD BD 55 1C BD 70 B0 1B BD 5A 1E 63 BB 3F D0 7F 3F B0 CC 8C 44 FA 9D 24 43 18 C4 85 42 C1 FF 7F BF 41 52 30 3B 4A 82 05 BA 2A 82 05 BA AF DD B7 35 FE FF 7F 3F B0 CC 8C 44 FA 9D 24 43 18 C4 85 42 C1 FF 7F BF 7E 47 30 3B 04 83 05 BA E4 82 05 BA AF DE B7 35 FE FF 7F 3F E2 28 75 44 42 B3 24 43 1E B3 85 42 D7 FD 7F BF 41 EA 04 BC 7F 4A 78 B9 68 48 78 B9 A0 E9 00 B6 00 00 80 3F E2 28 75 44 42 B3 24 43 1E B3 85 42 D7 FD 7F BF 17 EC 04 BC 3A 79 78 B9 22 77 78 B9 E3 01 01 B6 00 00 80 3F 54 34 6C 44 B2 BF 25 43 27 B1 85 42 8A 46 7F BF 56 F7 99 3D A5 31 FE 37 93 A0 2D 38 22 19 19 39 00 00 80 3F F9 CB 65 44 94 F7 28 43 E8 B2 85 42 B0 9E 7B BF 02 9D 3C 3E 43 F4 71 39 E9 65 8F 39 9C CF 58 39 FF FF 7F 3F 68 DC 60 44 1C 1E 2E 43 D7 B5 85 42 9D 68 71 BF DD 62 AA 3E A5 86 9D 39 3A 86 C9 39 9F 64 43 39 FE FF 7F 3F 1A 72 5D 44 B2 4A 34 43 B3 B7 85 42 89 F1 5D BF CF 29 FF 3E 12 A6 06 39 08 E3 81 39 11 BA 35 39 FF FF 7F 3F A6 DC 5A 44 4C B7 3B 43 19 B7 85 42 24 9C 3E BF 2E E4 2A 3F 63 6C CA B9 AB 0C 3F B9 58 B0 C4 39 FF FF 7F 3F 8E 18 59 44 80 54 43 43 1E B3 85 42 CA 87 1C BF A0 91 4A 3F F4 7D 98 BA 59 7B 3A BA 44 54 71 3A F5 FF 7F 3F 8E 18 59 44 80 54 43 43 1E B3 85 42 D7 87 1C BF 96 91 4A 3F EE 7F 98 BA C5 7D 3A BA 66 57 71 3A F5 FF 7F 3F 91 8F 54 44 5E A6 58 43 46 A6 85 42 9A 21 31 BF 5A D3 38 3F D5 E9 19 BA 80 70 AE B9 55 98 01 3A FD FF 7F 3F 7C DB 50 44 20 3D 66 43 1E A3 85 42 CC 71 49 BF 9A F9 1D 3F 12 F2 8F 32 11 4C F6 38 AB 01 1D 39 00 00 80 3F 88 67 4D 44 3A 40 6F 43 69 A5 85 42 E3 16 63 BF E1 5B EC 3E 8E 6D 0B 3A D6 B1 19 3A BC 36 D6 B7 FD FF 7F 3F CD 0E 4A 44 A0 98 74 43 8C AA 85 42 E4 2A 76 BF E1 88 8C 3E E1 F5 51 3A F5 3B 5B 3A 08 FF 46 37 FA FF 7F 3F CB 53 46 44 B2 53 77 43 66 B0 85 42 CD D3 7E BF AB CB C3 3D 82 2D 22 3A C0 25 25 3A D2 33 B9 38 FD FF 7F 3F F4 5B 42 44 D4 EE 77 43 1E B3 85 42 AC FF 7F BF 80 F0 4F BB 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F4 5B 42 44 D4 EE 77 43 1E B3 85 42 AC FF 7F BF D5 C3 4F BB 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F A7 D3 2F 44 BE DF 77 43 1E B3 85 42 00 00 80 BF A0 18 76 38 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F A7 D3 2F 44 BE DF 77 43 1E B3 85 42 00 00 80 BF 30 63 7C 38 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F A4 F3 14 44 2A F0 77 43 1E B3 85 42 EF FF 7F BF 1A B0 BA 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 07 00 00 00 68 00 69 00 67 00 68 00 6F 00 75 00 74 00 0C 00 00 00 03 F6 14 44 15 F8 88 43 1E B3 83 42 44 F1 14 44 2C F0 5D 43 1E B3 83 42 03 F6 14 44 15 F8 88 43 1E B3 BF 42 44 F1 14 44 2C F0 5D 43 1E B3 BF 42 44 F1 14 44 2C F0 5D 43 1E B3 83 42 44 F1 14 44 2C F0 5D 43 1E B3 BF 42 CE E1 F6 43 DA 26 5E 43 1E B3 83 42 CE E1 F6 43 DA 26 5E 43 1E B3 BF 42 03 F6 14 44 15 F8 88 43 1E B3 83 42 03 F6 14 44 15 F8 88 43 1E B3 BF 42 18 E3 F6 43 6E 13 89 43 1E B3 83 42 18 E3 F6 43 6E 13 89 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 A4 F3 14 44 2A F0 77 43 1E B3 85 42 EF FF 7F BF 95 EA BA 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 72 E2 F6 43 DA 26 78 43 1E B3 85 42 00 00 80 BF D8 ED 4B 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 10 00 00 00 1A E3 F6 43 6E 13 89 43 1E B3 83 42 CC E1 F6 43 DA 26 5E 43 1E B3 83 42 1A E3 F6 43 6E 13 89 43 1E B3 BF 42 CC E1 F6 43 DA 26 5E 43 1E B3 BF 42 CC E1 F6 43 DA 26 5E 43 1E B3 83 42 CC E1 F6 43 DA 26 5E 43 1E B3 BF 42 1A DE EF 43 30 2F 50 43 1E B3 83 42 1A DE EF 43 30 2F 50 43 1E B3 BF 42 18 E3 F6 43 6E 13 89 43 1E B3 83 42 18 E3 F6 43 6E 13 89 43 1E B3 BF 42 09 8D E2 43 E1 67 81 43 1E B3 83 42 09 8D E2 43 E1 67 81 43 1E B3 BF 42 6E 83 D6 43 3A 46 5C 43 1E B3 83 42 6E 83 D6 43 3A 46 5C 43 1E B3 BF 42 1A DE D5 43 6A 3B 50 43 1E B3 83 42 1A DE D5 43 6A 3B 50 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 07 00 00 00 72 E2 F6 43 DA 26 78 43 1E B3 85 42 00 00 80 BF 00 28 4D 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 4C 29 F2 43 CC B9 76 43 1E B3 85 42 F5 49 75 BF 44 8D 92 BE F3 3B C9 B3 83 D0 C0 B3 77 66 E6 B2 00 00 80 3F 64 40 ED 43 90 3E 72 43 1D B3 85 42 10 46 59 BF AA 61 07 BF 69 4C 02 33 DC 2C DD 32 02 D0 89 32 00 00 80 3F E6 99 E8 43 5C 99 6A 43 1E B3 85 42 3A 6E 2F BF CF 70 3A BF B7 D6 80 33 81 94 30 33 8F A9 3B 33 00 00 80 3F 1E 17 E5 43 DC E0 60 43 1E B3 85 42 14 6D F1 BE BC C0 61 BF 9C 40 83 B3 7F 8F F7 B2 34 7D 67 B3 00 00 80 3F 26 3A E3 43 24 D9 56 43 1E B3 85 42 97 B4 55 BE ED 5C 7A BF 54 3A 07 34 D9 C5 E1 32 0D 40 04 34 00 00 80 3F 19 DE E2 43 4E 35 50 43 1E B3 85 42 21 90 70 BA F9 FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 1A DE D5 43 6A 3B 50 43 1E B3 83 42 1A DE EF 43 30 2F 50 43 1E B3 83 42 1A DE D5 43 6A 3B 50 43 1E B3 BF 42 1A DE EF 43 30 2F 50 43 1E B3 BF 42 1A DE EF 43 32 2F 50 43 1E B3 83 42 1A DE EF 43 32 2F 50 43 1E B3 BF 42 39 FE E9 43 F0 84 22 43 1E B3 83 42 39 FE E9 43 F0 84 22 43 1E B3 BF 42 1A DE D5 43 68 3B 50 43 1E B3 83 42 1A DE D5 43 68 3B 50 43 1E B3 BF 42 EC 57 D3 43 9E 0D 3C 43 1E B3 83 42 EC 57 D3 43 9E 0D 3C 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 04 00 00 00 19 DE E2 43 4E 35 50 43 1E B3 85 42 B8 54 70 BA F9 FF 7F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 77 10 E2 43 EC 8A 41 43 1E B3 85 42 5C 06 57 BE D9 4A 7A BF 51 88 EB 33 54 D5 C5 32 FA 47 E6 33 00 00 80 3F 1E CA DF 43 F8 B0 33 43 1E B3 85 42 D9 30 D5 BE 79 C0 68 BF 3B CD D4 34 5D 37 31 34 FC 79 C1 34 00 00 80 3F 13 AB DE 43 48 49 2F 43 1E B3 85 42 37 69 FB BE F2 02 5F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 10 00 00 00 ED 57 D3 43 9E 0D 3C 43 1E B3 83 42 38 FE E9 43 F0 84 22 43 1E B3 83 42 ED 57 D3 43 9E 0D 3C 43 1E B3 BF 42 38 FE E9 43 F0 84 22 43 1E B3 BF 42 39 FE E9 43 F0 84 22 43 1E B3 83 42 39 FE E9 43 F0 84 22 43 1E B3 BF 42 48 98 D8 43 58 47 02 43 1E B3 83 42 48 98 D8 43 58 47 02 43 1E B3 BF 42 37 D7 C4 43 48 7F F4 42 1E B3 83 42 37 D7 C4 43 48 7F F4 42 1E B3 BF 42 EC 57 D3 43 9E 0D 3C 43 1E B3 83 42 EC 57 D3 43 9E 0D 3C 43 1E B3 BF 42 F6 AE C6 43 E0 59 2E 43 1E B3 83 42 F6 AE C6 43 E0 59 2E 43 1E B3 BF 42 7A DA C4 43 A4 3F 2E 43 1E B3 83 42 7A DA C4 43 A4 3F 2E 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 06 00 00 00 13 AB DE 43 48 49 2F 43 1E B3 85 42 43 69 FB BE EE 02 5F BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F BD 16 DB 43 CC 63 25 43 1E B3 85 42 99 6C 2D BF F1 4E 3C BF 40 78 C1 B3 57 10 83 B3 F8 4F 8E B3 00 00 80 3F E0 71 D6 43 E8 85 1D 43 1E B3 85 42 1F 55 56 BF CA FD 0B BF BA 59 56 B4 47 76 33 B4 6F 6E EA B3 00 00 80 3F D5 D9 D0 43 C6 05 18 43 1E B3 85 42 09 46 71 BF 57 26 AB BE 64 8A FE B3 EB E5 EF B3 8F 2C 2A B3 00 00 80 3F 70 E1 C9 43 FC D3 14 43 1E B3 85 42 5E 29 7E BF CB FF F4 BD 72 D3 D9 33 FF 42 D8 33 2F 77 50 32 00 00 80 3F D8 D8 C4 43 A4 3F 14 43 1E B3 85 42 FE FF 7F BF ED 57 00 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 7A DA C4 43 A4 3F 2E 43 1E B3 83 42 37 D7 C4 43 48 7F F4 42 1E B3 83 42 7A DA C4 43 A4 3F 2E 43 1E B3 BF 42 37 D7 C4 43 48 7F F4 42 1E B3 BF 42 36 D7 C4 43 48 7F F4 42 1E B3 83 42 36 D7 C4 43 48 7F F4 42 1E B3 BF 42 18 BF AB 43 24 58 08 43 1E B3 83 42 18 BF AB 43 24 58 08 43 1E B3 BF 42 A1 E1 A3 43 48 8A 16 43 1E B3 83 42 A1 E1 A3 43 48 8A 16 43 1E B3 BF 42 7A DA C4 43 A4 3F 2E 43 1E B3 83 42 7A DA C4 43 A4 3F 2E 43 1E B3 BF 42 B6 D4 B7 43 42 E3 37 43 1E B3 83 42 B6 D4 B7 43 42 E3 37 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 D8 D8 C4 43 A4 3F 14 43 1E B3 85 42 FE FF 7F BF 18 BA 00 3A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F5 04 BD 43 80 BE 15 43 1E B3 85 42 C5 D3 7A BF 77 CF 4C 3E 65 DC A1 B3 21 97 9E B3 CE 7E 81 32 00 00 80 3F 2E A2 B6 43 14 DA 19 43 1D B3 85 42 15 BC 68 BF 02 44 D5 3E 22 9E 25 33 FD 90 16 33 92 F8 89 B2 00 00 80 3F BC 46 B1 43 6E 78 20 43 1E B3 85 42 6D F7 46 BF B9 15 21 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 2C DB AD 43 C6 36 27 43 1E B3 85 42 3C 2C 24 BF 23 6D 44 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 B6 D4 B7 43 44 E3 37 43 1E B3 83 42 A2 E1 A3 43 46 8A 16 43 1E B3 83 42 B6 D4 B7 43 44 E3 37 43 1E B3 BF 42 A2 E1 A3 43 46 8A 16 43 1E B3 BF 42 A2 E1 A3 43 46 8A 16 43 1E B3 83 42 A2 E1 A3 43 46 8A 16 43 1E B3 BF 42 CA 13 9A 43 E2 9D 47 43 1E B3 83 42 CA 13 9A 43 E2 9D 47 43 1E B3 BF 42 26 DE 99 43 22 46 50 43 1E B3 83 42 26 DE 99 43 22 46 50 43 1E B3 BF 42 B6 D4 B7 43 44 E3 37 43 1E B3 83 42 B6 D4 B7 43 44 E3 37 43 1E B3 BF 42 26 DE B3 43 94 4F 50 43 1E B3 83 42 26 DE B3 43 94 4F 50 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 2C DB AD 43 C6 36 27 43 1E B3 85 42 42 2C 24 BF 1D 6D 44 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 42 68 AA 43 C0 CD 31 43 1E B3 85 42 89 52 E5 BE D2 E2 64 3F 32 FA BD B3 0F 2E 2A B3 27 DB A9 33 00 00 80 3F 46 FA A7 43 48 FB 3E 43 1E B3 85 42 62 15 7C BE 26 1F 78 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F0 E5 A6 43 EA 93 4D 43 1E B3 85 42 5B 8C 31 BD 67 C2 7F 3F E0 62 E6 B4 AD C8 9F B2 70 2B E6 34 00 00 80 3F 26 DE A6 43 DA 4A 50 43 1E B3 85 42 2F 11 3A BA FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 12 00 00 00 26 DE B3 43 96 4F 50 43 1E B3 83 42 26 DE 99 43 20 46 50 43 1E B3 83 42 26 DE B3 43 96 4F 50 43 1E B3 BF 42 26 DE 99 43 20 46 50 43 1E B3 BF 42 26 DE 99 43 20 46 50 43 1E B3 83 42 26 DE 99 43 20 46 50 43 1E B3 BF 42 A3 98 A1 43 03 DA 81 43 1E B3 83 42 A3 98 A1 43 03 DA 81 43 1E B3 BF 42 BA 32 B4 43 7D 45 90 43 1E B3 83 42 BA 32 B4 43 7D 45 90 43 1E B3 BF 42 D0 C5 C4 43 67 17 93 43 1E B3 83 42 D0 C5 C4 43 67 17 93 43 1E B3 BF 42 26 DE B3 43 96 4F 50 43 1E B3 83 42 26 DE B3 43 96 4F 50 43 1E B3 BF 42 7E 71 BA 43 C4 07 6D 43 1E B3 83 42 7E 71 BA 43 C4 07 6D 43 1E B3 BF 42 98 EC C4 43 06 2F 72 43 1E B3 83 42 98 EC C4 43 06 2F 72 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 0A 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 0E 00 10 00 11 00 0E 00 11 00 0F 00 08 00 00 00 26 DE A6 43 DA 4A 50 43 1E B3 85 42 35 3B 3A BA FC FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 6A A5 A7 43 30 A2 5E 43 1D B3 85 42 72 E2 55 3E 7A 5A 7A 3F E9 3D 23 34 E9 62 08 B3 27 A4 1F B4 00 00 80 3F 06 E6 A9 43 A6 65 6C 43 1E B3 85 42 27 7D D4 3E 8A E9 68 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 2D AD 43 48 5D 77 43 1E B3 85 42 54 06 1C 3F 76 F5 4A 3F BD 88 31 33 6E 67 D8 B2 1F C0 0C B3 00 00 80 3F 46 65 B1 43 B0 FD 7F 43 1E B3 85 42 4C DD 47 3F 2A F8 1F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8C 3E B6 43 E0 09 83 43 1E B3 85 42 6D A8 66 3F 7F 1B DE 3E BD FE 96 33 35 0C 88 B3 1F 01 03 B3 00 00 80 3F 70 4C BC 43 FD 24 85 43 1E B3 85 42 3B 5B 79 3F B6 C5 67 3E 51 62 04 34 CF F2 00 B4 E9 B5 EF B2 00 00 80 3F 34 D9 C4 43 75 17 86 43 1E B3 85 42 E3 FE 7F 3F 38 EB BE 3B 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 97 EC C4 43 06 2F 72 43 1E B3 83 42 D0 C5 C4 43 67 17 93 43 1E B3 83 42 97 EC C4 43 06 2F 72 43 1E B3 BF 42 D0 C5 C4 43 67 17 93 43 1E B3 BF 42 D0 C5 C4 43 67 17 93 43 1E B3 83 42 D0 C5 C4 43 67 17 93 43 1E B3 BF 42 06 5D C9 43 90 9E 94 43 1E B3 83 42 06 5D C9 43 90 9E 94 43 1E B3 BF 42 97 EC C4 43 06 2F 72 43 1E B3 83 42 97 EC C4 43 06 2F 72 43 1E B3 BF 42 06 DC D9 43 DE 74 80 43 1E B3 83 42 06 DC D9 43 DE 74 80 43 1E B3 BF 42 E2 5A DD 43 FD FE 83 43 1E B3 83 42 E2 5A DD 43 FD FE 83 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 04 00 00 00 34 D9 C4 43 75 17 86 43 1E B3 85 42 E3 FE 7F 3F DC E3 BE 3B 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 66 9F CA 43 81 D5 86 43 1E B3 85 42 C9 38 77 3F 3A ED 84 3E 01 26 70 B4 F0 E9 67 34 41 64 79 33 00 00 80 3F A4 83 CF 43 2A F2 88 43 1E B3 85 42 C1 BD 58 3F 79 3B 08 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F4 5B D3 43 C7 4E 8C 43 1E B3 85 42 04 AD 23 3F 31 D7 44 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 E2 5A DD 43 FE FE 83 43 1E B3 83 42 05 5D C9 43 8F 9E 94 43 1E B3 83 42 E2 5A DD 43 FE FE 83 43 1E B3 BF 42 05 5D C9 43 8F 9E 94 43 1E B3 BF 42 05 5D C9 43 8F 9E 94 43 1E B3 83 42 05 5D C9 43 8F 9E 94 43 1E B3 BF 42 75 47 CA 43 A5 F6 97 43 1E B3 83 42 75 47 CA 43 A5 F6 97 43 1E B3 BF 42 E2 5A DD 43 FE FE 83 43 1E B3 83 42 E2 5A DD 43 FE FE 83 43 1E B3 BF 42 FC 47 E4 43 DB 7C 98 43 1E B3 83 42 FC 47 E4 43 DC 7C 98 43 1E B3 BF 42 2C 34 E4 43 00 F1 99 43 1E B3 83 42 2C 34 E4 43 00 F1 99 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 04 00 00 00 F4 5B D3 43 C7 4E 8C 43 1E B3 85 42 EC AC 23 3F 45 D7 44 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 50 EB D5 43 7D 8D 90 43 1D B3 85 42 DF 04 C5 3E A6 49 6C 3F EA 60 97 34 EA 00 E9 B3 E5 B8 8B B4 00 00 80 3F 98 35 D7 43 8D BC 95 43 1E B3 85 42 7C 1E C5 3D BB CF 7E 3F 4D 88 97 34 DC 5B E9 B2 33 D4 96 B4 00 00 80 3F D0 3D D7 43 D3 F3 98 43 1E B3 85 42 40 CD 9B BD 15 42 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 2C 34 E4 43 01 F1 99 43 1E B3 83 42 75 47 CA 43 A4 F6 97 43 1E B3 83 42 2C 34 E4 43 01 F1 99 43 1E B3 BF 42 75 47 CA 43 A4 F6 97 43 1E B3 BF 42 75 47 CA 43 A2 F6 97 43 1E B3 83 42 75 47 CA 43 A2 F6 97 43 1E B3 BF 42 32 7D C9 43 2F 5E 9A 43 1D B3 83 42 32 7D C9 43 2F 5E 9A 43 1E B3 BF 42 2C 34 E4 43 03 F1 99 43 1E B3 83 42 2C 34 E4 43 03 F1 99 43 1E B3 BF 42 48 11 DF 43 3E DF A8 43 1D B3 83 42 48 11 DF 43 3E DF A8 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 03 00 00 00 D0 3D D7 43 D3 F3 98 43 1E B3 85 42 00 CF 9B BD 11 42 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 4A 0C D6 43 B3 39 9E 43 1E B3 85 42 56 C6 B9 BE C9 8D 6E 3F 93 E8 25 B5 37 CB 70 B4 1D 9A 1A 35 00 00 80 3F 3E 47 D4 43 B6 9E A1 43 1D B3 85 42 62 CF 0E BF FB 76 54 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 48 11 DF 43 3D DF A8 43 1D B3 83 42 32 7D C9 43 30 5E 9A 43 1D B3 83 42 48 11 DF 43 3D DF A8 43 1E B3 BF 42 32 7D C9 43 30 5E 9A 43 1E B3 BF 42 32 7D C9 43 2F 5E 9A 43 1D B3 83 42 32 7D C9 43 2F 5E 9A 43 1E B3 BF 42 1A C4 C4 43 67 41 9C 43 1E B3 83 42 1A C4 C4 43 67 41 9C 43 1E B3 BF 42 48 11 DF 43 3E DF A8 43 1D B3 83 42 48 11 DF 43 3E DF A8 43 1E B3 BF 42 54 8A CD 43 4C 29 B5 43 1E B3 83 42 54 8A CD 43 4C 29 B5 43 1E B3 BF 42 C2 E6 C4 43 50 41 B6 43 1E B3 83 42 C2 E6 C4 43 50 41 B6 43 1E B3 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 3E 47 D4 43 B6 9E A1 43 1D B3 85 42 60 CF 0E BF FC 76 54 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F C4 FD D0 43 E7 3A A5 43 1D B3 85 42 14 68 46 BF 27 C6 21 3F 51 64 C8 34 0F 4F 9B 34 66 44 7D B4 00 00 80 3F 63 84 CC 43 CF D8 A7 43 1E B3 85 42 7F D6 6D BF 42 69 BD 3E CC 92 E2 33 BD 7F D2 33 88 A3 27 B3 00 00 80 3F A4 30 C7 43 0E 21 A9 43 1E B3 85 42 77 9F 7E BF B3 23 D4 3D D8 D1 46 34 0D C0 45 34 80 C1 A4 B2 00 00 80 3F 6E D5 C4 43 5C 41 A9 43 1E B3 85 42 1D FF 7F BF 33 A2 AA 3B 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 04 00 00 00 72 00 76 00 73 00 32 00 0C 00 00 00 C4 E6 C4 43 50 41 B6 43 1E B3 83 42 18 C4 C4 43 67 41 9C 43 1E B3 83 42 C4 E6 C4 43 50 41 B6 43 1E B3 BF 42 18 C4 C4 43 67 41 9C 43 1E B3 BF 42 18 C4 C4 43 67 41 9C 43 1E B3 83 42 18 C4 C4 43 67 41 9C 43 1E B3 BF 42 30 5F C2 43 6D 44 9C 43 85 B8 83 42 BB 70 C2 43 58 44 9C 43 5C B8 BF 42 C4 E6 C4 43 50 41 B6 43 1E B3 83 42 C4 E6 C4 43 50 41 B6 43 1E B3 BF 42 F3 7D C2 43 5A 44 B6 43 85 B8 83 42 7E 8F C2 43 45 44 B6 43 5C B8 BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 6E D5 C4 43 5C 41 A9 43 1E B3 85 42 1C FF 7F BF A0 B0 AA 3B 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 26 6F C2 43 62 44 A9 43 84 B8 85 42 9E FE 7F BF F0 71 97 3B 77 B7 95 3B 0F B7 95 3B 2B 24 B1 B7 51 FF 7F 3F 00 00 00 00 14 00 00 00 F3 7D C2 43 5A 44 B6 43 85 B8 83 42 30 5F C2 43 6D 44 9C 43 85 B8 83 42 7E 8F C2 43 45 44 B6 43 5C B8 BF 42 BB 70 C2 43 58 44 9C 43 5C B8 BF 42 30 5F C2 43 6D 44 9C 43 85 B8 83 42 BB 70 C2 43 58 44 9C 43 5C B8 BF 42 CF 67 AC 43 15 24 9C 43 1E B3 89 42 CF 67 AC 43 15 24 9C 43 1E B3 C5 42 F3 7D C2 43 5A 44 B6 43 85 B8 83 42 7E 8F C2 43 45 44 B6 43 5C B8 BF 42 1E 69 AC 43 16 24 B6 43 1E B3 89 42 1E 69 AC 43 16 24 B6 43 1E B3 C5 42 CF 67 AC 43 15 24 9C 43 1E B3 89 42 CF 67 AC 43 15 24 9C 43 1E B3 C5 42 13 19 93 43 83 28 9C 43 3C 66 4B 42 13 19 93 43 83 28 9C 43 1E B3 A1 42 1E 69 AC 43 16 24 B6 43 1E B3 89 42 1E 69 AC 43 16 24 B6 43 1E B3 C5 42 60 1A 93 43 83 28 B6 43 3C 66 4B 42 60 1A 93 43 83 28 B6 43 1E B3 A1 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 08 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0C 00 0E 00 0F 00 0C 00 0F 00 0D 00 10 00 12 00 13 00 10 00 13 00 11 00 04 00 00 00 26 6F C2 43 62 44 A9 43 84 B8 85 42 9E FE 7F BF F0 71 97 3B 77 B7 95 3B 0F B7 95 3B 2B 24 B1 B7 51 FF 7F 3F 76 68 AC 43 15 24 A9 43 1E B3 8B 42 00 00 80 BF 4C 7D 4E 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 76 68 AC 43 15 24 A9 43 1E B3 8B 42 00 00 80 BF 4C 7D 4E 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F B9 19 93 43 83 28 A9 43 3C 66 4F 42 00 00 80 BF 74 B5 4C 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 60 1A 93 43 83 28 B6 43 3C 66 4B 42 13 19 93 43 83 28 9C 43 3C 66 4B 42 60 1A 93 43 83 28 B6 43 1E B3 A1 42 13 19 93 43 83 28 9C 43 1E B3 A1 42 13 19 93 43 83 28 9C 43 3C 66 4B 42 13 19 93 43 83 28 9C 43 1E B3 A1 42 97 B8 69 43 78 2D 9C 43 40 66 4B 42 01 8E 69 43 7C 2D 9C 43 E3 B2 A1 42 60 1A 93 43 83 28 B6 43 3C 66 4B 42 60 1A 93 43 83 28 B6 43 1E B3 A1 42 31 C2 69 43 78 2D B6 43 40 66 4B 42 9B 97 69 43 7B 2D B6 43 E3 B2 A1 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 B9 19 93 43 83 28 A9 43 3C 66 4F 42 00 00 80 BF 78 B5 4C 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F9 BB 69 43 78 2D A9 43 3C 66 4F 42 FA FE 7F BF 37 17 3D 3A CC B4 B5 BB C9 B4 B5 BB 7C 37 86 36 FE FE 7F 3F 00 00 00 00 0C 00 00 00 31 C2 69 43 78 2D B6 43 40 66 4B 42 97 B8 69 43 78 2D 9C 43 40 66 4B 42 9B 97 69 43 7B 2D B6 43 E3 B2 A1 42 01 8E 69 43 7C 2D 9C 43 E3 B2 A1 42 97 B8 69 43 78 2D 9C 43 40 66 4B 42 01 8E 69 43 7C 2D 9C 43 E3 B2 A1 42 29 03 F7 42 4F 38 9C 43 77 CC CE 41 29 03 F7 42 4F 38 9C 43 3C 66 5F 42 31 C2 69 43 78 2D B6 43 40 66 4B 42 9B 97 69 43 7B 2D B6 43 E3 B2 A1 42 38 0A F7 42 4F 38 B6 43 77 CC CE 41 38 0A F7 42 4F 38 B6 43 3C 66 5F 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 F9 BB 69 43 78 2D A9 43 3C 66 4F 42 FA FE 7F BF 37 17 3D 3A CC B4 B5 BB C9 B4 B5 BB 7C 37 86 36 FE FE 7F 3F B1 06 F7 42 4F 38 A9 43 77 CC D6 41 FF FF 7F BF 07 EB 8A 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 38 0A F7 42 4F 38 B6 43 77 CC CE 41 29 03 F7 42 4F 38 9C 43 77 CC CE 41 38 0A F7 42 4F 38 B6 43 3C 66 5F 42 29 03 F7 42 4F 38 9C 43 3C 66 5F 42 29 03 F7 42 4F 38 9C 43 77 CC CE 41 29 03 F7 42 4F 38 9C 43 3C 66 5F 42 08 33 AA 42 6C 09 A0 43 77 CC CE 41 08 33 AA 42 6C 09 A0 43 3C 66 37 42 38 0A F7 42 4F 38 B6 43 77 CC CE 41 38 0A F7 42 4F 38 B6 43 3C 66 5F 42 73 CA F3 42 92 68 B2 43 77 CC CE 41 73 CA F3 42 92 68 B2 43 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 B1 06 F7 42 4F 38 A9 43 77 CC D6 41 FF FF 7F BF 08 EB 8A 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F BF FE CE 42 FF 38 A9 43 77 CC D6 41 EE E3 34 BF F2 25 35 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 73 CA F3 42 92 68 B2 43 77 CC CE 41 08 33 AA 42 6C 09 A0 43 77 CC CE 41 73 CA F3 42 92 68 B2 43 3C 66 37 42 08 33 AA 42 6C 09 A0 43 3C 66 37 42 08 33 AA 42 6C 09 A0 43 77 CC CE 41 08 33 AA 42 6C 09 A0 43 3C 66 37 42 58 0A 9B 42 55 3A B3 43 77 CC CE 41 58 0A 9B 42 55 3A B3 43 3C 66 37 42 73 CA F3 42 92 68 B2 43 77 CC CE 41 73 CA F3 42 92 68 B2 43 3C 66 37 42 2C 85 01 43 24 38 B3 43 77 CC CE 41 2C 85 01 43 24 38 B3 43 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 BF FE CE 42 FF 38 A9 43 77 CC D6 41 EE E3 34 BF F3 25 35 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 59 0A CF 42 3D 39 B3 43 77 CC D6 41 38 75 AC 39 FF FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 2C 85 01 43 24 38 B3 43 77 CC CE 41 58 0A 9B 42 55 3A B3 43 77 CC CE 41 2C 85 01 43 24 38 B3 43 3C 66 37 42 58 0A 9B 42 55 3A B3 43 3C 66 37 42 58 0A 9B 42 56 3A B3 43 77 CC CE 41 58 0A 9B 42 56 3A B3 43 3C 66 37 42 6E 10 9B 42 CC 90 B7 43 77 CC CE 41 6E 10 9B 42 CC 90 B7 43 3C 66 37 42 2C 85 01 43 23 38 B3 43 77 CC CE 41 2C 85 01 43 23 38 B3 43 3C 66 37 42 32 88 01 43 99 84 B7 43 77 CC CE 41 32 88 01 43 99 84 B7 43 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 59 0A CF 42 3D 39 B3 43 77 CC D6 41 C9 1D AD 39 FF FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 69 10 CF 42 B2 8A B7 43 77 CC D6 41 7E 44 F0 3A E4 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 04 00 00 00 72 00 76 00 73 00 31 00 0C 00 00 00 32 88 01 43 97 84 B7 43 77 CC CE 41 6E 10 9B 42 CE 90 B7 43 77 CC CE 41 32 88 01 43 97 84 B7 43 3C 66 37 42 6E 10 9B 42 CE 90 B7 43 3C 66 37 42 6E 10 9B 42 CE 90 B7 43 77 CC CE 41 6E 10 9B 42 CE 90 B7 43 3C 66 37 42 94 2E 9B 42 F0 E9 CE 43 77 CC CE 41 94 2E 9B 42 F0 E9 CE 43 3C 66 37 42 32 88 01 43 97 84 B7 43 77 CC CE 41 32 88 01 43 97 84 B7 43 3C 66 37 42 3F 97 01 43 19 FB CE 43 77 CC CE 41 3F 97 01 43 19 FB CE 43 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 69 10 CF 42 B2 8A B7 43 77 CC D6 41 73 7A F0 3A E4 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 89 2E CF 42 85 F2 CE 43 77 CC D6 41 0B EE 28 BB C8 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 3F 97 01 43 19 FB CE 43 77 CC CE 41 94 2E 9B 42 F0 E9 CE 43 77 CC CE 41 3F 97 01 43 19 FB CE 43 3C 66 37 42 94 2E 9B 42 F0 E9 CE 43 3C 66 37 42 94 2E 9B 42 F0 E9 CE 43 77 CC CE 41 94 2E 9B 42 F0 E9 CE 43 3C 66 37 42 7C 8D AB 42 56 47 DE 43 77 CC CE 41 7C 8D AB 42 56 47 DE 43 3B 66 37 42 3F 97 01 43 19 FB CE 43 77 CC CE 41 3F 97 01 43 19 FB CE 43 3C 66 37 42 46 67 00 43 52 63 CF 43 77 CC CE 41 46 67 00 43 52 63 CF 43 3B 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 03 00 00 00 89 2E CF 42 85 F2 CE 43 77 CC D6 41 FB EE 28 BB C8 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 25 E3 D2 42 0A F7 D4 43 77 CC D6 41 09 1A 97 3E 08 99 74 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 04 2E D6 42 54 D5 D6 43 77 CC D6 41 BF 9D 12 3F 3A DB 51 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 45 67 00 43 51 63 CF 43 77 CC CE 41 7C 8D AB 42 57 47 DE 43 77 CC CE 41 45 67 00 43 51 63 CF 43 3C 66 37 42 7C 8D AB 42 57 47 DE 43 3C 66 37 42 7A 8D AB 42 56 47 DE 43 77 CC CE 41 7A 8D AB 42 56 47 DE 43 3C 66 37 42 5A 96 EB 42 0D 07 E8 43 77 CC CE 41 5A 96 EB 42 0D 07 E8 43 3C 66 37 42 93 22 F7 42 A1 37 E8 43 77 CC CE 41 93 22 F7 42 A1 37 E8 43 3C 66 37 42 46 67 00 43 52 63 CF 43 77 CC CE 41 46 67 00 43 52 63 CF 43 3C 66 37 42 A0 24 F7 42 A0 37 CE 43 77 CC CE 41 A0 24 F7 42 A0 37 CE 43 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 06 00 08 00 09 00 06 00 09 00 07 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 04 00 00 00 04 2E D6 42 54 D5 D6 43 77 CC D6 41 B6 9D 12 3F 41 DB 51 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D8 E1 E1 42 4F 9F D9 43 77 CC D6 41 07 09 58 3F 5C 59 09 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F7 93 F0 42 A6 11 DB 43 77 CC D6 41 CD F4 7B 3F 49 49 35 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 9A 23 F7 42 A1 37 DB 43 77 CC D6 41 00 00 80 3F E0 74 A1 38 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0E 00 00 00 9B 24 F7 42 A0 37 CE 43 77 CC CE 41 98 22 F7 42 A1 37 E8 43 77 CC CE 41 9B 24 F7 42 A0 37 CE 43 3C 66 37 42 98 22 F7 42 A1 37 E8 43 3C 66 37 42 9A 22 F7 42 A1 37 E8 43 77 CC CE 41 9A 22 F7 42 A1 37 E8 43 3C 66 37 42 E7 2F EB 42 20 21 E5 43 77 CC CE 41 E7 2F EB 42 20 21 E5 43 3C 66 37 42 99 24 F7 42 A0 37 CE 43 77 CC CE 41 99 24 F7 42 A0 37 CE 43 3C 66 37 42 68 66 1D 43 C9 09 D6 43 77 CC CE 41 68 66 1D 43 C9 09 D6 43 3B 66 37 42 B6 97 29 43 2E 49 E5 43 77 CC CE 41 B6 97 29 43 2E 49 E5 43 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 06 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 0A 00 0C 00 0D 00 0A 00 0D 00 0B 00 05 00 00 00 9A 23 F7 42 A1 37 DB 43 77 CC D6 41 00 00 80 3F 38 3C 9D 38 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F C2 85 02 43 2A FF DB 43 77 CC D6 41 4F 0A 6A 3F D3 78 CF 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 2F 79 09 43 B7 6B DE 43 77 CC D6 41 1F 23 34 3F AF E5 35 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 45 07 0E 43 B4 B2 E1 43 77 CC D6 41 9E DE D1 3E 56 81 69 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F D4 97 0F 43 27 35 E5 43 77 CC D6 41 9B 2C C5 BB D0 FE 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 0C 00 00 00 B6 97 29 43 2E 49 E5 43 77 CC CE 41 E7 2F EB 42 21 21 E5 43 77 CC CE 41 B6 97 29 43 2E 49 E5 43 3C 66 37 42 E7 2F EB 42 21 21 E5 43 3C 66 37 42 E7 2F EB 42 20 21 E5 43 77 CC CE 41 E7 2F EB 42 20 21 E5 43 3C 66 37 42 19 41 EB 42 5B 36 FE 43 77 CC CE 41 19 41 EB 42 5B 36 FE 43 3B 66 37 42 B6 97 29 43 2E 49 E5 43 77 CC CE 41 B6 97 29 43 2E 49 E5 43 3C 66 37 42 8C A0 29 43 B2 34 FE 43 77 CC CE 41 8C A0 29 43 B2 34 FE 43 3B 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 D4 97 0F 43 27 35 E5 43 77 CC D6 41 B8 2C C5 BB D0 FE 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8C A0 0F 43 86 35 FE 43 77 CC D6 41 D9 AA 82 39 FF FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 03 00 00 00 65 00 6E 00 64 00 0C 00 00 00 8C A0 29 43 B2 34 FE 43 77 CC CE 41 19 41 EB 42 5B 36 FE 43 77 CC CE 41 8C A0 29 43 B2 34 FE 43 3C 66 37 42 19 41 EB 42 5B 36 FE 43 3C 66 37 42 19 41 EB 42 5C 36 FE 43 77 CC CE 41 19 41 EB 42 5C 36 FE 43 3B 66 37 42 BE 43 EB 42 A8 30 02 44 77 CC CE 41 BE 43 EB 42 A8 30 02 44 3C 66 37 42 8C A0 29 43 B2 34 FE 43 77 CC CE 41 8C A0 29 43 B2 34 FE 43 3B 66 37 42 DE A1 29 43 97 2D 02 44 77 CC CE 41 DE A1 29 43 97 2D 02 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 8C A0 0F 43 86 35 FE 43 77 CC D6 41 1E EF 82 39 FF FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F DE A1 0F 43 20 2F 02 44 77 CC D6 41 33 60 71 3A F9 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 05 00 00 00 73 00 74 00 61 00 72 00 74 00 0C 00 00 00 DE A1 29 43 97 2D 02 44 77 CC CE 41 BE 43 EB 42 A8 30 02 44 77 CC CE 41 DE A1 29 43 97 2D 02 44 3C 66 37 42 BE 43 EB 42 A8 30 02 44 3C 66 37 42 BE 43 EB 42 A8 30 02 44 77 CC CE 41 BE 43 EB 42 A8 30 02 44 3C 66 37 42 1A 48 EB 42 B8 71 03 44 77 CC CE 41 1A 48 EB 42 B8 71 03 44 3C 66 37 42 DE A1 29 43 97 2D 02 44 77 CC CE 41 DE A1 29 43 97 2D 02 44 3C 66 37 42 0C A4 29 43 BD 6F 03 44 77 CC CE 41 0C A4 29 43 BD 6F 03 44 3C 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00 02 00 00 00 DE A1 0F 43 20 2F 02 44 77 CC D6 41 B2 7A 71 3A F9 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 0C A4 0F 43 BB 70 03 44 77 CC D6 41 84 E2 1B 3A FD FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AA 47 49 02 DE 07 35 05 12 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 5F 00 52 00 65 00 76 00 65 00 72 00 73 00 65 00 30 00 32 00 2D 00 00 00 00 00 00 00 AA 47 49 02 DE 07 36 05 0B 00 00 00 52 00 6F 00 61 00 64 00 5F 00 72 00 76 00 73 00 30 00 30 00 2D 00 00 00 00 00 00 00 AA 47 49 02 DE 07 37 05 0E 00 00 00 72 00 76 00 73 00 5F 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 31 00 30 00 2D 00 00 00 07 00 00 00 04 00 00 00 72 00 76 00 73 00 34 00 04 00 00 00 8C 8B BF 43 A5 10 B6 43 FB BE 83 42 5C 69 BF 43 B8 10 97 43 FB BE 83 42 73 A6 BF 43 87 10 B6 43 9B BE BF 42 42 84 BF 43 9A 10 97 43 9B BE BF 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 98 78 BF 43 AF 10 A4 43 F8 BE 85 42 C9 FD 7F BF C6 2B 8D 3B 68 8B E5 3B DB 8A E5 3B A7 2B FD B7 64 FE 7F 3F 76 68 AC 43 27 EF A3 43 33 B3 8B 42 00 00 80 BF 4C 7D 4E 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 04 00 00 00 79 69 AC 43 28 EF B7 43 33 B3 89 42 CF 67 AC 43 27 EF 96 43 33 B3 89 42 79 69 AC 43 28 EF B7 43 33 B3 C5 42 CF 67 AC 43 27 EF 96 43 33 B3 C5 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 76 68 AC 43 27 EF A3 43 33 B3 8B 42 00 00 80 BF 4C 7D 4E 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F B9 19 93 43 95 F3 A3 43 66 66 4F 42 00 00 80 BF 74 B5 4C 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 04 00 00 00 B9 1A 93 43 96 F3 B7 43 66 66 4B 42 13 19 93 43 95 F3 96 43 66 66 4B 42 B9 1A 93 43 96 F3 B7 43 33 B3 A1 42 13 19 93 43 95 F3 96 43 33 B3 A1 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 B9 19 93 43 95 F3 A3 43 66 66 4F 42 00 00 80 BF 78 B5 4C 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F F9 BB 69 43 8A F8 A3 43 66 66 4F 42 FA FE 7F BF 37 17 3D 3A CC B4 B5 BB C9 B4 B5 BB 7C 37 86 36 FE FE 7F 3F 00 00 00 00 04 00 00 00 C7 C4 69 43 8A F8 B7 43 6A 66 4B 42 97 B8 69 43 8A F8 96 43 6A 66 4B 42 31 9A 69 43 8E F8 B7 43 F8 B2 A1 42 01 8E 69 43 8E F8 96 43 F8 B2 A1 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 F9 BB 69 43 8A F8 A3 43 66 66 4F 42 FA FE 7F BF 37 17 3D 3A CC B4 B5 BB C9 B4 B5 BB 7C 37 86 36 FE FE 7F 3F B1 06 F7 42 61 03 A4 43 CC CC D6 41 FF FF 7F BF 07 EB 8A 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 04 00 00 00 93 0B F7 42 61 03 B6 43 CC CC CE 41 29 03 F7 42 61 03 97 43 CC CC CE 41 93 0B F7 42 61 03 B6 43 66 66 5F 42 29 03 F7 42 61 03 97 43 66 66 5F 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 B1 06 F7 42 61 03 A4 43 CC CC D6 41 FF FF 7F BF 08 EB 8A 39 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 22 F4 CD 42 9B EF A8 43 CC CC D6 41 EE E3 34 BF F2 25 35 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 04 00 00 00 07 69 F8 42 F6 88 B3 43 CC CC CE 41 3C 7F A3 42 3F 56 9E 43 CC CC CE 41 07 69 F8 42 F6 88 B3 43 66 66 5F 42 3C 7F A3 42 3F 56 9E 43 66 66 5F 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 04 00 00 00 22 F4 CD 42 9B EF A8 43 CC CC D6 41 EE E3 34 BF F3 25 35 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 57 0A CF 42 63 9B B1 43 CC CC D6 41 99 B1 93 3A F5 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 57 0A CF 42 63 9B B1 43 CC CC D6 41 A2 55 94 3A F5 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F BC 0F CF 42 AD FB B4 43 CC CC D6 41 D1 44 43 3B B6 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 04 00 00 00 72 00 76 00 73 00 33 00 04 00 00 00 D6 87 01 43 C2 F1 B4 43 CC CC CE 41 CA 0F 9B 42 97 05 B5 43 CC CC CE 41 D6 87 01 43 C2 F1 B4 43 66 66 37 42 CA 0F 9B 42 97 05 B5 43 66 66 37 42 02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00 BC 0F CF 42 AD FB B4 43 CC CC D6 41 7B A0 41 3B B7 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 71 10 CF 42 A1 85 B7 43 CC CC D6 41 6B 31 EF 3A E4 FF 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F AA 47 8E 03 40 11 38 05 00 00 00 00 00 ED DF 1D 44 6B 2E 3A 44 21 54 14 3E 00 01 00 00 00 01 00 00 04 00 00 00 AA 47 CF 02 A8 0A 39 05 05 00 00 00 73 00 74 00 61 00 72 00 74 00 01 AA 27 CC 01 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 0E 00 00 00 4E 00 69 00 4F 00 70 00 74 00 69 00 6D 00 69 00 7A 00 65 00 4B 00 65 00 65 00 70 00 00 00 00 00 00 00 00 00 33 FD 7F 3F 3F 6F 17 BC 00 00 00 00 3F 6F 17 3C 33 FD 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F A9 62 0F 43 5C 5C 04 44 81 59 F9 41 00 00 80 3F 00 00 80 3F 00 00 80 3F AA 47 4C 04 53 19 3A 05 05 00 00 00 74 00 72 00 61 00 63 00 6B 00 01 AA 27 CD 01 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 04 00 00 00 06 00 00 00 63 00 61 00 6D 00 65 00 72 00 61 00 00 00 00 00 01 00 00 00 03 00 00 00 66 00 61 00 72 00 03 00 00 00 34 00 30 00 30 00 00 00 00 00 03 00 00 00 66 00 6F 00 67 00 00 00 00 00 06 00 00 00 04 00 00 00 6D 00 6F 00 64 00 65 00 01 00 00 00 33 00 01 00 00 00 72 00 03 00 00 00 31 00 38 00 34 00 01 00 00 00 67 00 03 00 00 00 32 00 32 00 34 00 01 00 00 00 62 00 03 00 00 00 32 00 35 00 35 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 30 00 2E 00 35 00 03 00 00 00 65 00 6E 00 64 00 03 00 00 00 31 00 2E 00 30 00 00 00 00 00 06 00 00 00 63 00 6F 00 75 00 72 00 73 00 65 00 00 00 00 00 00 00 00 00 05 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 06 00 00 00 68 00 69 00 67 00 68 00 69 00 6E 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 34 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 09 00 00 00 69 00 63 00 69 00 6E 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 07 00 00 00 69 00 63 00 69 00 6E 00 65 00 6E 00 64 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 38 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 09 00 00 00 68 00 69 00 67 00 68 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 07 00 00 00 68 00 69 00 67 00 68 00 65 00 6E 00 64 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 39 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 0A 00 00 00 69 00 63 00 6F 00 75 00 74 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 08 00 00 00 69 00 63 00 6F 00 75 00 74 00 65 00 6E 00 64 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 07 00 00 00 68 00 69 00 67 00 68 00 6F 00 75 00 74 00 03 00 00 00 65 00 6E 00 64 00 03 00 00 00 65 00 6E 00 64 00 00 00 00 00 0D 00 00 00 63 00 6F 00 75 00 72 00 73 00 65 00 52 00 65 00 76 00 65 00 72 00 73 00 65 00 00 00 00 00 00 00 00 00 07 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 06 00 00 00 68 00 69 00 67 00 68 00 69 00 6E 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 34 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 09 00 00 00 69 00 63 00 69 00 6E 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 07 00 00 00 69 00 63 00 69 00 6E 00 65 00 6E 00 64 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 38 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 09 00 00 00 68 00 69 00 67 00 68 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 07 00 00 00 68 00 69 00 67 00 68 00 65 00 6E 00 64 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 39 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 0A 00 00 00 69 00 63 00 6F 00 75 00 74 00 73 00 74 00 61 00 72 00 74 00 03 00 00 00 65 00 6E 00 64 00 08 00 00 00 69 00 63 00 6F 00 75 00 74 00 65 00 6E 00 64 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 07 00 00 00 68 00 69 00 67 00 68 00 6F 00 75 00 74 00 03 00 00 00 65 00 6E 00 64 00 04 00 00 00 72 00 76 00 73 00 32 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 0E 00 00 00 72 00 76 00 73 00 5F 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 31 00 30 00 2D 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 04 00 00 00 72 00 76 00 73 00 34 00 03 00 00 00 65 00 6E 00 64 00 04 00 00 00 72 00 76 00 73 00 33 00 00 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 03 00 00 00 04 00 00 00 6E 00 61 00 6D 00 65 00 09 00 00 00 52 00 6F 00 61 00 64 00 4F 00 62 00 6A 00 30 00 31 00 05 00 00 00 73 00 74 00 61 00 72 00 74 00 04 00 00 00 72 00 76 00 73 00 31 00 03 00 00 00 65 00 6E 00 64 00 03 00 00 00 65 00 6E 00 64 00 00 00 00 00 AA 47 CF 02 A8 0A 3B 05 08 00 00 00 73 00 6F 00 75 00 6E 00 64 00 5F 00 58 D6 38 D6 01 AA 27 CE 01 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 01 00 00 00 05 00 00 00 73 00 6F 00 75 00 6E 00 64 00 00 00 00 00 05 00 00 00 08 00 00 00 66 00 69 00 6C 00 65 00 6E 00 61 00 6D 00 65 00 02 00 00 00 58 D6 38 D6 09 00 00 00 6D 00 61 00 78 00 52 00 61 00 64 00 69 00 75 00 73 00 02 00 00 00 37 00 30 00 09 00 00 00 6D 00 69 00 6E 00 52 00 61 00 64 00 69 00 75 00 73 00 05 00 00 00 31 00 31 00 30 00 2E 00 30 00 07 00 00 00 70 00 61 00 6E 00 6E 00 69 00 6E 00 67 00 05 00 00 00 66 00 61 00 6C 00 73 00 65 00 07 00 00 00 73 00 70 00 61 00 63 00 69 00 6E 00 67 00 01 00 00 00 30 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 76 65 0F 43 9F 10 2C 44 5F AC 92 41 00 00 80 3F 00 00 80 3F 00 00 80 3F AA 47 CF 02 A8 0A 3C 05 08 00 00 00 73 00 6F 00 75 00 6E 00 64 00 5F 00 84 BD 18 C2 01 AA 27 CF 01 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 01 00 00 00 05 00 00 00 73 00 6F 00 75 00 6E 00 64 00 00 00 00 00 05 00 00 00 08 00 00 00 66 00 69 00 6C 00 65 00 6E 00 61 00 6D 00 65 00 02 00 00 00 84 BD 18 C2 09 00 00 00 6D 00 61 00 78 00 52 00 61 00 64 00 69 00 75 00 73 00 02 00 00 00 37 00 30 00 09 00 00 00 6D 00 69 00 6E 00 52 00 61 00 64 00 69 00 75 00 73 00 05 00 00 00 31 00 30 00 30 00 2E 00 30 00 07 00 00 00 70 00 61 00 6E 00 6E 00 69 00 6E 00 67 00 04 00 00 00 74 00 72 00 75 00 65 00 07 00 00 00 73 00 70 00 61 00 63 00 69 00 6E 00 67 00 01 00 00 00 30 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 2E 84 58 43 AC F8 7A 44 5F AC 92 41 00 00 80 3F 00 00 80 3F 00 00 80 3F AA 47 CF 02 A8 0A 3D 05 08 00 00 00 73 00 6F 00 75 00 6E 00 64 00 5F 00 14 BC 8C B7 01 AA 27 D0 01 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 01 00 00 00 05 00 00 00 73 00 6F 00 75 00 6E 00 64 00 00 00 00 00 05 00 00 00 08 00 00 00 66 00 69 00 6C 00 65 00 6E 00 61 00 6D 00 65 00 03 00 00 00 7C CE 14 BC 8C B7 09 00 00 00 6D 00 61 00 78 00 52 00 61 00 64 00 69 00 75 00 73 00 02 00 00 00 35 00 30 00 09 00 00 00 6D 00 69 00 6E 00 52 00 61 00 64 00 69 00 75 00 73 00 05 00 00 00 31 00 30 00 30 00 2E 00 30 00 07 00 00 00 70 00 61 00 6E 00 6E 00 69 00 6E 00 67 00 05 00 00 00 66 00 61 00 6C 00 73 00 65 00 07 00 00 00 73 00 70 00 61 00 63 00 69 00 6E 00 67 00 01 00 00 00 30 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 9E 94 58 44 06 C6 60 44 5F AC 92 41 00 00 80 3F 00 00 80 3F 00 00 80 3F AA 47 CF 02 A8 0A 3E 05 0A 00 00 00 73 00 6F 00 75 00 6E 00 64 00 5F 00 14 BC 8C B7 30 00 32 00 01 AA 27 D1 01 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 01 00 00 00 05 00 00 00 73 00 6F 00 75 00 6E 00 64 00 00 00 00 00 05 00 00 00 08 00 00 00 66 00 69 00 6C 00 65 00 6E 00 61 00 6D 00 65 00 03 00 00 00 7C CE 14 BC 8C B7 09 00 00 00 6D 00 61 00 78 00 52 00 61 00 64 00 69 00 75 00 73 00 02 00 00 00 35 00 30 00 09 00 00 00 6D 00 69 00 6E 00 52 00 61 00 64 00 69 00 75 00 73 00 05 00 00 00 31 00 30 00 30 00 2E 00 30 00 07 00 00 00 70 00 61 00 6E 00 6E 00 69 00 6E 00 67 00 05 00 00 00 66 00 61 00 6C 00 73 00 65 00 07 00 00 00 73 00 70 00 61 00 63 00 69 00 6E 00 67 00 01 00 00 00 30 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8E EA 56 44 EC 65 0A 44 5F AC 92 41 00 00 80 3F 00 00 80 3F 00 00 80 3F";
                    bw.Write(Str2Hex(Hex));
                }
                else
                {
                    var trackInfos = new List<TrackInfo> 
                    {
                        new TrackInfo
                        {
                            Name = "ToRoad",
                            Writer = (writer) =>
                            {
                                //AA 47 49 02 DE 07 ToRoad
                                bw.Write(Str2Hex("AA 47 49 02 DE 07"));
                                bw.Write((short)id++);

                                text = "RoadObj01"; //Road Name
                                bw.Write((int)text.Length);
                                bw.Write(Encoding.Unicode.GetBytes(text));
                                bw.Write(false);
                                bw.Write(false);

                                //檢查點和trackline自動拼接
                                // Step 1: 收集所有 _TrackLine 物件
                                var sharedTrackLines = new Dictionary<string, List<Tuple<float, float, float>>>();
                                foreach (var obj in objs)
                                {
                                    if (!string.IsNullOrEmpty(obj.Name) &&
                                        obj.Name.EndsWith("_TrackLine", StringComparison.OrdinalIgnoreCase))
                                    {
                                        string baseName = obj.Name.Substring(0, obj.Name.Length - "_TrackLine".Length);
                                        sharedTrackLines[baseName] = ExtractTrackPoints(obj);
                                    }
                                }

                                // Step 2: 過濾 CheckPoint 主模型（排除 _TrackLine）
                                var checkpointModels = new List<ObjModel>();
                                foreach (var obj in objs)
                                {
                                    if (string.IsNullOrEmpty(obj.Name)) continue;
                                    if (!obj.Name.Contains("CheckPoint")) continue;
                                    if (obj.Name.EndsWith("_TrackLine", StringComparison.OrdinalIgnoreCase)) continue;
                                    checkpointModels.Add(obj);
                                }

                                // 寫入檢查點總數
                                bw.Write(checkpointModels.Count);

                                // Step 3: 處理每個 CheckPoint
                                foreach (var checkpoint in checkpointModels)
                                {
                                    // === 1. 寫入 ID（整個名稱，如 "RoadObj01_CheckPoint_end"）===
                                    string checkpointId = checkpoint.Name.Split('_')[2];
                                    bw.Write(checkpointId.Length);
                                    bw.Write(Encoding.Unicode.GetBytes(checkpointId));

                                    // === 2. 寫入模型頂點（按 f 1 2 4 3 順序）===
                                    int vertexCount = checkpoint.Vertices.Count;
                                    bw.Write(vertexCount);

                                    if (vertexCount == 4)
                                    {
                                        // 自訂順序: 0, 1, 3, 2 （對應 f 1 2 4 3）
                                        int[] order = { 0, 1, 3, 2 };
                                        foreach (int idx in order)
                                        {
                                            var v = checkpoint.Vertices[idx];
                                            bw.Write(v[0]);
                                            bw.Write(v[1]);
                                            bw.Write(v[2]);
                                        }
                                    }
                                    else
                                    {
                                        // 非 4 點的情況：維持原順序
                                        foreach (var v in checkpoint.Vertices)
                                        {
                                            bw.Write(v[0]);
                                            bw.Write(v[1]);
                                            bw.Write(v[2]);
                                        }
                                    }

                                    // === 3. Magic bytes ===
                                    byte[] magic = Str2Hex("02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00");
                                    bw.Write(magic);

                                    // === 4. Event 與 Mechanism（空）===
                                    string eventText = "";
                                    bw.Write(eventText.Length);
                                    if (eventText.Length > 0)
                                        bw.Write(Encoding.Unicode.GetBytes(eventText));
                                    bw.Write(0); // mechanism count

                                    // === 5. 找對應的共用 TrackLine ===
                                    string baseName = GetBaseCheckpointName(checkpoint.Name);
                                    if (!sharedTrackLines.TryGetValue(baseName, out var originalTrack) || originalTrack.Count < 2)
                                    {
                                        Console.WriteLine($"⚠️ TrackLine missing or too short for: {baseName} (from {checkpoint.Name})");
                                        bw.Write(0);
                                        continue;
                                    }

                                    // === 6. 擬合 CheckPoint 平面 ===
                                    if (!TryFitPlaneFromVertices(checkpoint.Vertices, out Vector3 planePoint, out Vector3 planeNormal))
                                    {
                                        Console.WriteLine($"⚠️ Cannot fit plane from vertices of: {checkpoint.Name}");
                                        bw.Write(0);
                                        continue;
                                    }

                                    // === 7. 尋找第一個相交的 TrackLine 線段 ===
                                    bool foundIntersection = false;
                                    Vector3 intersection = new Vector3(0, 0, 0);
                                    int insertIndex = -1;

                                    for (int i = 0; i < originalTrack.Count - 1; i++)
                                    {
                                        var aT = originalTrack[i];
                                        var bT = originalTrack[i + 1];
                                        Vector3 a = new Vector3(aT.Item1, aT.Item2, aT.Item3);
                                        Vector3 b = new Vector3(bT.Item1, bT.Item2, bT.Item3);

                                        if (TryIntersectSegmentWithPlane(a, b, planePoint, planeNormal, out Vector3 hit))
                                        {
                                            intersection = hit;
                                            insertIndex = i + 1;
                                            foundIntersection = true;
                                            break;
                                        }
                                    }

                                    if (!foundIntersection)
                                    {
                                        Console.WriteLine($"⚠️ No intersection found for: {checkpoint.Name}");
                                        bw.Write(0);
                                        continue;
                                    }

                                    // === 8. 構建插入交點後的新 TrackLine ===
                                    var enhancedTrack = new List<Tuple<float, float, float>>(originalTrack);
                                    enhancedTrack.Insert(insertIndex, Tuple.Create(intersection.X, intersection.Y, intersection.Z));

                                    // === 9. 取 2 個點：交點 + 後續第一個「不同」的點 ===
                                    var localTrack = new List<Tuple<float, float, float>>();
                                    localTrack.Add(enhancedTrack[insertIndex]); // 交點

                                    Tuple<float, float, float> intersectionPt = enhancedTrack[insertIndex];
                                    Tuple<float, float, float> nextPt = null;

                                    for (int j = insertIndex + 1; j < enhancedTrack.Count; j++)
                                    {
                                        var candidate = enhancedTrack[j];
                                        if (Math.Abs(candidate.Item1 - intersectionPt.Item1) > 1e-4f ||
                                            Math.Abs(candidate.Item2 - intersectionPt.Item2) > 1e-4f ||
                                            Math.Abs(candidate.Item3 - intersectionPt.Item3) > 1e-4f)
                                        {
                                            nextPt = candidate;
                                            break;
                                        }
                                    }

                                    if (nextPt == null)
                                    {
                                        for (int j = insertIndex - 1; j >= 0; j--)
                                        {
                                            var candidate = enhancedTrack[j];
                                            if (Math.Abs(candidate.Item1 - intersectionPt.Item1) > 1e-4f ||
                                                Math.Abs(candidate.Item2 - intersectionPt.Item2) > 1e-4f ||
                                                Math.Abs(candidate.Item3 - intersectionPt.Item3) > 1e-4f)
                                            {
                                                nextPt = candidate;
                                                break;
                                            }
                                        }
                                    }

                                    if (nextPt != null)
                                    {
                                        localTrack.Add(nextPt);
                                    }
                                    else
                                    {
                                        localTrack.Add(intersectionPt); // fallback
                                    }

                                    // === 10. 寫入這 2 個點（使用局部方向，基於已知索引）===
                                    bw.Write(localTrack.Count); // 應為 2

                                    int[] knownIndices = new int[localTrack.Count];
                                    knownIndices[0] = insertIndex;

                                    if (localTrack.Count > 1)
                                    {
                                        var targetPt = localTrack[1];
                                        int nextIndex = -1;
                                        for (int j = insertIndex + 1; j < enhancedTrack.Count; j++)
                                        {
                                            var candidate = enhancedTrack[j];
                                            if (Math.Abs(candidate.Item1 - targetPt.Item1) <= 1e-5f &&
                                                Math.Abs(candidate.Item2 - targetPt.Item2) <= 1e-5f &&
                                                Math.Abs(candidate.Item3 - targetPt.Item3) <= 1e-5f)
                                            {
                                                nextIndex = j;
                                                break;
                                            }
                                        }
                                        if (nextIndex == -1)
                                        {
                                            for (int j = insertIndex - 1; j >= 0; j--)
                                            {
                                                var candidate = enhancedTrack[j];
                                                if (Math.Abs(candidate.Item1 - targetPt.Item1) <= 1e-5f &&
                                                    Math.Abs(candidate.Item2 - targetPt.Item2) <= 1e-5f &&
                                                    Math.Abs(candidate.Item3 - targetPt.Item3) <= 1e-5f)
                                                {
                                                    nextIndex = j;
                                                    break;
                                                }
                                            }
                                        }
                                        knownIndices[1] = nextIndex >= 0 ? nextIndex : insertIndex;
                                    }

                                    for (int i = 0; i < localTrack.Count; i++)
                                    {
                                        var pt = localTrack[i];
                                        float x = pt.Item1;
                                        float y = pt.Item2;
                                        float z = pt.Item3;
                                        bw.Write(x);
                                        bw.Write(y);
                                        bw.Write(z);

                                        Vector3 forward;
                                        int idx = knownIndices[i];

                                        if (idx >= 0 && idx < enhancedTrack.Count - 1)
                                        {
                                            var next = enhancedTrack[idx + 1];
                                            forward = new Vector3(next.Item1 - x, next.Item2 - y, 0);
                                        }
                                        else if (idx > 0)
                                        {
                                            var prev = enhancedTrack[idx - 1];
                                            forward = new Vector3(x - prev.Item1, y - prev.Item2, 0);
                                        }
                                        else
                                        {
                                            if (localTrack.Count > 1)
                                            {
                                                var other = localTrack[1 - i];
                                                forward = new Vector3(other.Item1 - x, other.Item2 - y, 0);
                                            }
                                            else
                                            {
                                                forward = new Vector3(1, 0, 0);
                                            }
                                        }

                                        // 避免除零並標準化
                                        float lenSq = forward.X * forward.X + forward.Y * forward.Y + forward.Z * forward.Z;
                                        if (lenSq < 1e-8f)
                                        {
                                            forward = new Vector3(1, 0, 0);
                                        }
                                        else
                                        {
                                            float invLen = 1.0f / (float)Math.Sqrt(lenSq);
                                            forward = new Vector3(forward.X * invLen, forward.Y * invLen, forward.Z * invLen);
                                        }

                                        // 計算 right / up（Z-up）
                                        Vector3 upVec = new Vector3(0, 0, 1);
                                        Vector3 right = Vector3.Cross(upVec, forward);
                                        // Normalize right
                                        lenSq = right.X * right.X + right.Y * right.Y + right.Z * right.Z;
                                        if (lenSq > 1e-8f)
                                        {
                                            float inv = 1.0f / (float)Math.Sqrt(lenSq);
                                            right = new Vector3(right.X * inv, right.Y * inv, right.Z * inv);
                                        }
                                        else
                                        {
                                            right = new Vector3(1, 0, 0);
                                        }

                                        Vector3 actualUp = Vector3.Cross(forward, right);
                                        lenSq = actualUp.X * actualUp.X + actualUp.Y * actualUp.Y + actualUp.Z * actualUp.Z;
                                        if (lenSq > 1e-8f)
                                        {
                                            float inv = 1.0f / (float)Math.Sqrt(lenSq);
                                            actualUp = new Vector3(actualUp.X * inv, actualUp.Y * inv, actualUp.Z * inv);
                                        }
                                        else
                                        {
                                            actualUp = new Vector3(0, 0, 1);
                                        }

                                        bw.Write(right.X);
                                        bw.Write(right.Y);
                                        bw.Write(right.Z);
                                        bw.Write(actualUp.X);
                                        bw.Write(actualUp.Y);
                                        bw.Write(actualUp.Z);

                                        double yaw = Math.Atan2(forward.Y, forward.X) * 180.0 / Math.PI;
                                        Console.WriteLine($"{checkpointId,-6} =>{i,-2} x:{x,-8:F4} y:{y,-8:F4} z:{z,-8:F5} Yaw:{yaw:F6}°");
                                    }
                                }
                            }
                        },
                        new TrackInfo
                        {
                            Name = "ToMinimap",
                            Writer = (writer) =>
                            {
                                //AA 47 8E 03 40 11 ToMinimap  自動讀取xt_minimap.png
                                bw.Write(Str2Hex("AA 47 8E 03 40 11"));
                                bw.Write((short)id++);
                                bw.Write(Str2Hex("00 00 00 00 00")); // unknow
                                bw.Write((float)500); //minimap X
                                bw.Write((float)399.45001220703125); //minimap Y
                                bw.Write(Str2Hex("9A 99 99 3E")); //minimap 改了小地圖位置也會變
                                bw.Write(Str2Hex("00 01 00 00 00 01 00 00 04 00 00 00")); //minimap 其他參數 每個地圖都一樣
                            }
                        },
                        new TrackInfo
                        {
                            Name = "TrackObject",
                            Writer = (writer) =>
                            {
                                //AA 47 4C 04 53 19 TrackObject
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
                        },
                        new TrackInfo
                        {
                            Name = "ToItemCube",
                            Writer = (writer) =>
                            {
                                //AA 47 D1 03 B6 14 ToItemCube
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
                        },
                        new TrackInfo
                        {
                            Name = "ToDummy", // 有問題
                            Writer = (writer) =>
                            {
                                //AA 47 CF 02 A8 0A ToDummy
                                bw.Write(Str2Hex("AA 47 CF 02 A8 0A"));
                                bw.Write((short)id++);

                                text = "start";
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
                                        Desc = "NiOptimizeKeep",
                                        Attributes = new Dictionary<string, string>(),
                                        Children = new List<PropertyNode>()
                                    };
                                    WriteProperty(Property, bw);
                                }
                                else
                                {
                                    bw.Write(false);
                                }
                            }
                        },
                    };

                    // 按指定順序寫入 TrackInfos
                    var WriteTrackInfos = new[] { "ToRoad", "ToMinimap","TrackObject",  };
                    bw.Write((int)WriteTrackInfos.Length);
                    foreach (string name in WriteTrackInfos)
                    {
                        trackInfos.First(t => t.Name == name).Writer(bw);
                    }
                    


                }
                //最終寫入文件
                File.WriteAllBytes(outputPath, ms.ToArray());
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
        private static List<Tuple<float, float, float>> ExtractTrackPoints(ObjModel obj)
        {
            var rawPoints = new List<Tuple<float, float, float>>();
            if (obj.Lines == null) return rawPoints;

            foreach (int[] line in obj.Lines)
            {
                if (line == null) continue;
                foreach (int idx in line)
                {
                    if (idx >= 0 && idx < obj.Vertices.Count)
                    {
                        float[] v = obj.Vertices[idx];
                        rawPoints.Add(Tuple.Create(v[0], v[1], v[2]));
                    }
                }
            }

            // 移除連續重複點
            var cleaned = new List<Tuple<float, float, float>>();
            for (int i = 0; i < rawPoints.Count; i++)
            {
                if (i == 0 ||
                    Math.Abs(rawPoints[i].Item1 - rawPoints[i - 1].Item1) > 1e-4f ||
                    Math.Abs(rawPoints[i].Item2 - rawPoints[i - 1].Item2) > 1e-4f ||
                    Math.Abs(rawPoints[i].Item3 - rawPoints[i - 1].Item3) > 1e-4f)
                {
                    cleaned.Add(rawPoints[i]);
                }
            }

            return cleaned.Count > 0 ? cleaned : new List<Tuple<float, float, float>> { rawPoints[0] };
        }

        private static string GetBaseCheckpointName(string name)
        {
            // 移除 _event_xxx, _trigger_xxx 等後綴
            int eventPos = name.IndexOf("_event_");
            if (eventPos > 0)
                name = name.Substring(0, eventPos);

            int lastUnderscore = name.LastIndexOf('_');
            if (lastUnderscore <= 0) return name;
            string suffix = name.Substring(lastUnderscore + 1);
            if (System.Text.RegularExpressions.Regex.IsMatch(suffix, @"^[0-9A-Za-z]+$"))
            {
                return name.Substring(0, lastUnderscore);
            }
            return name;
        }

        private static bool TryFitPlaneFromVertices(List<float[]> vertices, out Vector3 pointOnPlane, out Vector3 normal)
        {
            pointOnPlane = new Vector3(0, 0, 0);
            normal = new Vector3(0, 0, 0);

            if (vertices == null || vertices.Count < 3)
                return false;

            Vector3 p0 = new Vector3(vertices[0]);
            Vector3 p1 = new Vector3(vertices[1]);
            Vector3 p2 = new Vector3(vertices[2]);

            Vector3 edge1 = new Vector3(p1.X - p0.X, p1.Y - p0.Y, p1.Z - p0.Z);
            Vector3 edge2 = new Vector3(p2.X - p0.X, p2.Y - p0.Y, p2.Z - p0.Z);

            normal = Vector3.Cross(edge1, edge2);
            float len = (float)Math.Sqrt(normal.X * normal.X + normal.Y * normal.Y + normal.Z * normal.Z);
            if (len < 1e-6f)
                return false;

            normal = new Vector3(normal.X / len, normal.Y / len, normal.Z / len);
            pointOnPlane = p0;
            return true;
        }

        private static bool TryIntersectSegmentWithPlane(Vector3 a, Vector3 b, Vector3 planePoint, Vector3 planeNormal, out Vector3 intersection)
        {
            intersection = new Vector3(0, 0, 0);
            Vector3 ab = new Vector3(b.X - a.X, b.Y - a.Y, b.Z - a.Z);
            float denom = planeNormal.X * ab.X + planeNormal.Y * ab.Y + planeNormal.Z * ab.Z;

            if (Math.Abs(denom) < 1e-6f)
                return false;

            Vector3 ap = new Vector3(planePoint.X - a.X, planePoint.Y - a.Y, planePoint.Z - a.Z);
            float t = (planeNormal.X * ap.X + planeNormal.Y * ap.Y + planeNormal.Z * ap.Z) / denom;

            if (t >= 0 && t <= 1)
            {
                intersection = new Vector3(
                    a.X + ab.X * t,
                    a.Y + ab.Y * t,
                    a.Z + ab.Z * t
                );
                return true;
            }
            return false;
        }

        private static Vector3 Normalize(Vector3 v)
        {
            float len = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
            if (len < 1e-9f) return new Vector3(0, 0, 0);
            return new Vector3(v.X / len, v.Y / len, v.Z / len);
        }
    }
}
