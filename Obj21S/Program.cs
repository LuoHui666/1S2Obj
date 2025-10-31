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
                // ---- Vertices ----
                bw.Write((short)finalVerts.Count);
                bw.Write(true);
                foreach (var v in finalVerts)
                {
                    bw.Write(v[0]);
                    bw.Write(v[1]);
                    bw.Write(v[2]);
                    Console.WriteLine($"f {v[0]} {v[1]} {v[2]}");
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
                    int stripLen = Stripify(indices.ToArray(), finalVerts.Count, out strip);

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
                    string hexOutput = string.Join(" ", hexList);
                    Console.WriteLine("strip data:");
                    Console.WriteLine(hexOutput);
                }


                File.WriteAllBytes(outputPath, ms.ToArray());
                Console.WriteLine($"頂點數: {finalVerts.Count}, UV數: {finalUvs.Count}, 面索引數: {indices.Count} Done: {outputPath}");
            }
        }
    }
}
