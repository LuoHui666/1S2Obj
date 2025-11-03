using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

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

            var objs = ObjParser.LoadObjModelsCorrect(objFile);
            //ObjParser.SaveObj($@"C:\Users\Administrator\Desktop\1\", objs);

            ConvertObjTo1S(objFile, hexOut);
        }

        public static void ConvertObjTo1S(string objPath, string outputPath)
        {
            if (!File.Exists(objPath))
            {
                Console.WriteLine($"❌ 找不到文件: {objPath}");
                return;
            }

            var vList = new List<float[]>();  // 幾何頂點
            var vtList = new List<float[]>(); // UV座標
            var finalVerts = new List<float[]>(); // 展開後頂點 (x,y,z)
            var finalUvs = new List<float[]>();   // 展開後UV
            var indices = new List<uint>();

            // 用於合併相同(v, vt)組合
            var map = new Dictionary<(int v, int vt), ushort>();
            foreach (var raw in File.ReadAllLines(objPath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;

                if (line.StartsWith("v ", StringComparison.Ordinal))
                {
                    var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    vList.Add(new float[] {
                        float.Parse(p[1], CultureInfo.InvariantCulture),
                        float.Parse(p[2], CultureInfo.InvariantCulture),
                        float.Parse(p[3], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("vt ", StringComparison.Ordinal))
                {
                    var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    vtList.Add(new float[] {
                        float.Parse(p[1], CultureInfo.InvariantCulture),
                        float.Parse(p[2], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("f ", StringComparison.Ordinal))
                {
                    var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Skip(1);

                    foreach (var vert in parts)
                    {
                        var split = vert.Split('/');
                        int vIndex = int.Parse(split[0]) - 1;
                        int vtIndex = split.Length > 1 && !string.IsNullOrEmpty(split[1]) ? int.Parse(split[1]) - 1 : -1;

                        var key = (vIndex, vtIndex);
                        if (!map.TryGetValue(key, out ushort idx))
                        {
                            float[] pos = vList[vIndex];
                            float[] uv = (vtIndex >= 0 && vtIndex < vtList.Count)
                                ? vtList[vtIndex]
                                : new float[] { 0f, 0f };

                            finalVerts.Add(pos);
                            finalUvs.Add(uv);
                            idx = (ushort)(finalVerts.Count); // 1-based
                            map[key] = idx;
                        }

                        indices.Add(idx);
                    }
                }
            }

            // -----------------------------
            // 寫入二進制文件
            // -----------------------------
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                string Hex = "AA 47 98 05 F9 28 00 00 00 00 00 00 AA 47 3C 03 07 0E 01 00 0C 00 00 00 72 00 6F 00 6F 00 74 00 52 00 65 00 6C 00 65 00 6D 00 65 00 6E 00 74 00 01 00 00 00 AA 47 3C 03 07 0E 02 00 0A 00 00 00 53 00 63 00 65 00 6E 00 65 00 20 00 52 00 6F 00 6F 00 74 00 01 00 00 00 AA 47 3C 03 07 0E 03 00 08 00 00 00 42 00 79 00 4C 00 75 00 6F 00 48 00 75 00 69 00";
                bw.Write(Str2Hex(Hex)); //固定頭
                short id = 4 ,MeshId = 0;

                //模型對象數量
                bw.Write((int)1);

                bw.Write(Str2Hex("AA 47 82 03 D4 10")); //ReTriList
                bw.Write((short)id++);
                string text = "TrackName";
                bw.Write((int)text.Length);
                bw.Write(Encoding.Unicode.GetBytes(text));
                bw.Write((int)0);

                //模型的旋轉和坐標
                Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F";
                bw.Write(Str2Hex(Hex));

                //0x18 bbmin bbmax計算
                Hex = "00 00 FA C3 00 00 FA C3 00 00 FA C3 00 00 FA 43 00 00 FA 43 00 00 FA 43";
                bw.Write(Str2Hex(Hex));
                
                Hex = "00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00";
                bw.Write(Str2Hex(Hex));

                //未知功能
                bw.Write(false);
                bw.Write(false);

                if (true)
                {
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 47 4B 05 59 23"));
                    bw.Write((short)id++);
                    //未知參數
                    bw.Write(Str2Hex("01 05 00 00 00 06 00 00 00 00 05 00 00 00 00"));

                }

                //AA 47 45 06 39 32 BackFaceProperty
                bw.Write(false);

                bw.Write(false);
                bw.Write(false);

                //AA 47 96 04 79 1A 材質 TexProperty
                if (true)
                {
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 47 96 04 79 1A"));
                    bw.Write((short)id++);
                    //未知參數
                    bw.Write(Str2Hex("01 00 00 00"));

                    //材質名稱
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++);

                    text = "skydome"; //材質名字不需要格式
                    text = "sand_w"; //材質名字不需要格式
                    bw.Write((int)text.Length);
                    bw.Write(Encoding.Unicode.GetBytes(text));
                    bw.Write(Str2Hex("01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00"));

                    //臨時
                    bw.Write(Str2Hex("00 00 00 00 00 00 00 80 3F 00 01 AA 27 01 00 08 00 00 00 70 00 72 00 6F 00 70 00 65 00 72 00 74 00 79 00 00 00 00 00 00 00 00 00 01 00 00 00 04 00 00 00 72 00 6F 00 61 00 64 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00"));

                }






                //模型數據
                bw.Write(Str2Hex("AA 27"));
                bw.Write((short)MeshId++); // Mesh ID

                // ---- Vertices ----
                bw.Write((short)finalVerts.Count);
                bw.Write(true);
                foreach (var v in finalVerts)
                {
                    bw.Write(v[0]);
                    bw.Write(v[1]);
                    bw.Write(v[2]);
                    //Console.WriteLine($"f {v[0]} {v[1]} {v[2]}");
                }

                // ---- Normals ----
                bw.Write(false); // 無法線

                // ---- FF 區段 ----
                bw.Write(false);

                // ---- UV ----
                bool hasUV = finalUvs.Count > 0;
                bw.Write(hasUV);
                if (hasUV)
                {
                    bw.Write((byte)0x00);
                    foreach (var uv in finalUvs)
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
                //LIST OR STRIP
                if (true)
                {
                    bw.Write((short)indices.Count);
                    foreach (var index in indices)
                        bw.Write((short)(index - 1)); // 回到0基（若你的reader會+1）
                }
                else
                {
                    uint[] strip;
                    int originalStripLen = Stripify(indices.ToArray(), finalVerts.Count, out strip);

                    // 过滤掉 strip restart 标识 (0xFFFFFFFF == 4294967295)
                    var filteredStrip = new List<short>();
                    foreach (uint index in strip)
                    {
                        if (index == 0xFFFFFFFF) // 即 4294967295
                            continue;

                        // 转为 0-based short（假设你的 reader 会 +1 回去）
                        short val = (short)(index - 1);
                        filteredStrip.Add(val);
                    }

                    // 使用过滤后的长度
                    short stripLen = (short)filteredStrip.Count;

                    // 写入新的长度
                    bw.Write(stripLen);

                    // 收集 Hex 输出
                    List<string> hexList = new List<string>();

                    // 长度的两个字节（小端序）
                    byte[] lenBytes = BitConverter.GetBytes(stripLen);
                    hexList.Add(lenBytes[0].ToString("X2")); // 低字节
                    hexList.Add(lenBytes[1].ToString("X2")); // 高字节

                    // 写入并记录每个索引
                    foreach (short val in filteredStrip)
                    {
                        bw.Write(val);
                        byte[] bytes = BitConverter.GetBytes(val);
                        hexList.Add(bytes[0].ToString("X2"));
                        hexList.Add(bytes[1].ToString("X2"));
                    }

                    // 打印十六进制结果
                    string hexOutput = string.Join(" ", hexList);
                    Console.WriteLine("strip data (restart markers removed):");
                    Console.WriteLine(hexOutput);
                }


                File.WriteAllBytes(outputPath, ms.ToArray());
                Console.WriteLine($"頂點數: {finalVerts.Count}, UV數: {finalUvs.Count}, 面索引數: {indices.Count} Done: {outputPath}");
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
