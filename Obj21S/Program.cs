using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Obj21S
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Obj21S By LuoHui v1.0.0";
            Console.OutputEncoding = Encoding.UTF8;
            //test();

            string objFile = @"C:\Users\Administrator\Desktop\1\track_Plane2250784@s0.obj";
            //string objFile = @"C:\Users\Administrator\Desktop\1\track_Object274361468@s1.obj";
            string hexOut = @"C:\Users\Administrator\Desktop\1\test.1s";
            ConvertObjTo1S(objFile, hexOut);
        }
        private static void test()
        {
            byte[] data = new byte[] {
            0x01, 0x00, 0x04, 0x00, 0x05, 0x00, 0x01, 0x00,
            0x05, 0x00, 0x02, 0x00, 0x01, 0x00, 0x02, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x02, 0x00, 0x03, 0x00,
            0x00, 0x00, 0x03, 0x00, 0x06, 0x00, 0x00, 0x00,
            0x06, 0x00, 0x07, 0x00, 0x07, 0x00, 0x06, 0x00,
            0x05, 0x00, 0x07, 0x00, 0x05, 0x00, 0x04, 0x00,
            0x07, 0x00, 0x04, 0x00, 0x08, 0x00, 0x08, 0x00,
            0x04, 0x00, 0x01, 0x00, 0x08, 0x00, 0x01, 0x00,
            0x00, 0x00, 0x08, 0x00, 0x00, 0x00, 0x07, 0x00
        };


            // 計算 short 數量
            int count = data.Length / 2;
            List<ushort> indices = new List<ushort>();
            List<ushort> indices2 = new List<ushort>();

            for (int i = 0; i < count; i++)
            {
                indices.Add(BitConverter.ToUInt16(data, i * 2));
            }

            var count2 = 0;
            for (int i = 0; i < indices.Count; i += 3)
            {
                ushort a = indices[i];
                ushort b = indices[i + 1];
                ushort c = indices[i + 2];

                if (a != b && b != c && a != c)
                {
                    Console.WriteLine($"f {a} {b} {c}");
                    // 添加到新的 indices2
                    indices2.Add(a);
                    indices2.Add(b);
                    indices2.Add(c);
                    //count2++;
                    //if (count2 % 3 == 0)
                    //{
                    //    Console.WriteLine($"f1 {a} {b} {c}");
                    //}
                    //else
                    //{
                    //    Console.WriteLine($"f2 {c} {a} {b}");
                    //}

                }
            }

            // 轉成 byte[]
            List<byte> bytes = new List<byte>();
            foreach (var v in indices2)
                bytes.AddRange(BitConverter.GetBytes(v)); // 小端序

            // 輸出十六進制
            Console.WriteLine(string.Join(" ", bytes.Select(b => b.ToString("X2"))));
            Console.WriteLine();
        }
        public static void ConvertObjTo1S(string objPath, string outputPath)
        {
            if (!File.Exists(objPath))
            {
                Console.WriteLine($"File not found: {objPath}");
                return;
            }
            var vertices = new List<float[]>();
            var uvs = new List<float[]>();
            var indices = new List<int>();

            // -----------------------------
            // 讀取 OBJ
            // -----------------------------
            foreach (var line in File.ReadAllLines(objPath))
            {
                if (line.StartsWith("v ", StringComparison.Ordinal))
                {
                    var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    vertices.Add(new float[]
                    {
                        float.Parse(parts[1], CultureInfo.InvariantCulture),
                        float.Parse(parts[2], CultureInfo.InvariantCulture),
                        float.Parse(parts[3], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("vt ", StringComparison.Ordinal))
                {
                    var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    uvs.Add(new float[]
                    {
                        float.Parse(parts[1], CultureInfo.InvariantCulture),
                        float.Parse(parts[2], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("f ", StringComparison.Ordinal))
                {
                    var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    indices.Add((ushort)(int.Parse(parts[1].Split('/')[0]) - 1));
                    indices.Add((ushort)(int.Parse(parts[2].Split('/')[0]) - 1));
                    indices.Add((ushort)(int.Parse(parts[3].Split('/')[0]) - 1));
                }
            }

            // -----------------------------
            // 寫入二進制文件
            // -----------------------------
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                // -----------------------------
                // Vertices
                // -----------------------------
                bw.Write((short)vertices.Count);
                bw.Write(true);
                foreach (var v in vertices)
                {
                    bw.Write(v[0]);
                    bw.Write(v[1]);
                    bw.Write(v[2]);
                }

                // -----------------------------
                // 假設沒有法線
                // -----------------------------
                bw.Write(false);

                // -----------------------------
                // IsUnknown FF
                // -----------------------------
                bw.Write(false);

                // -----------------------------
                // UV
                // -----------------------------
                bw.Write(uvs.Count > 0);
                if (uvs.Count > 0)
                {
                    bw.Write((byte)0x00);
                    foreach (var uv in uvs)
                    {
                        bw.Write(uv[0]);
                        bw.Write(uv[1]);
                    }
                }
                else
                {
                    bw.Write((byte)0x00);
                }
                bw.Write((byte)0x00);

                // -----------------------------
                // FACE (Triangle Strip)
                // -----------------------------
                //bw.Write((short)indices.Count);
                //foreach (var index in indices)
                //{
                //    bw.Write((short)index);
                //}
                var faces = new List<int[]>
{
   new[]{6,2,5},
    new[]{3,2,6},
    new[]{2,3,1},
    new[]{4,1,3},
    new[]{7,1,4},
    new[]{1,7,8},
    new[]{6,8,7},
    new[]{5,8,6},
    new[]{8,5,9},
    new[]{2,9,5},
    new[]{1,9,2},
    new[]{9,1,8}
};

                var stripBytes = BuildTriangleStrip(faces);
                //bw.Write((short)indices.Count);
                //for (var i = 0; i < indices.Count/3; i +=3)
                //{
                //    bw.Write(indices[i * 3]);
                //    bw.Write(indices[i * 3 + 1]);
                //    bw.Write(indices[i * 3 + 2]);
                //} // s是這個意思
                //bw.Write((short)(stripBytes.Length / 2)); // 写入 ushort 数量
                //bw.Write(stripBytes); // 直接写入整个字节数组


                // -----------------------------
                // 寫入文件
                // -----------------------------
                File.WriteAllBytes(outputPath, ms.ToArray());
                Console.WriteLine($"✅ 生成完成: {outputPath}");
            }
        }
        static List<int> BuildTriangleStrip(List<int[]> faces)
        {
            var strip = new List<int>();
            if (faces.Count == 0)
                return strip;

            var used = new bool[faces.Count];
            var current = faces[0];
            used[0] = true;
            strip.AddRange(current);

            while (true)
            {
                bool found = false;
                for (int i = 0; i < faces.Count; i++)
                {
                    if (used[i]) continue;
                    var next = faces[i];
                    var shared = current.Intersect(next).ToList();
                    if (shared.Count == 2)
                    {
                        // 找出 next 中不共用的頂點
                        int newV = next.First(v => !shared.Contains(v));

                        // 檢查方向是否一致，不一致就反轉
                        int sharedIdx1 = Array.IndexOf(current, shared[0]);
                        int sharedIdx2 = Array.IndexOf(current, shared[1]);
                        if (Math.Abs(sharedIdx1 - sharedIdx2) != 1)
                        {
                            Array.Reverse(next);
                            newV = next.First(v => !shared.Contains(v));
                        }

                        strip.Add(newV);
                        current = next;
                        used[i] = true;
                        found = true;
                        break;
                    }
                }

                if (!found)
                    break;
            }

            return strip;
        }
    }
}
