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
            List<ushort> indices = new List<ushort>();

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
                var stripBytes = ConvertTriangleListToStripBytes(indices);
                bw.Write((short)(stripBytes.Length / 2)); // 写入 ushort 数量
                bw.Write(stripBytes); // 直接写入整个字节数组


                // -----------------------------
                // 寫入文件
                // -----------------------------
                File.WriteAllBytes(outputPath, ms.ToArray());
                Console.WriteLine($"✅ 生成完成: {outputPath}");
            }
        }
        private class Triangle
        {
            public ushort A, B, C;
            public bool Used;

            public Triangle(ushort a, ushort b, ushort c)
            {
                A = a; B = b; C = c;
            }

            public void Reorient(ushort e0, ushort e1)
            {
                if (A == e0 && B == e1) { }
                else if (B == e0 && C == e1) { (A, B, C) = (B, C, A); }
                else if (C == e0 && A == e1) { (A, B, C) = (C, A, B); }
                else if (A == e1 && B == e0) { (A, B, C) = (B, A, C); }
                else if (B == e1 && C == e0) { (A, B, C) = (C, B, A); }
                else if (C == e1 && A == e0) { (A, B, C) = (A, C, B); }
                else
                    throw new InvalidOperationException($"Edge ({e0},{e1}) not in triangle ({A},{B},{C})");
            }
        }

        public static byte[] ConvertTriangleListToStripBytes(List<ushort> triangleList)
        {
            if (triangleList == null || triangleList.Count == 0 || triangleList.Count % 3 != 0)
                return Array.Empty<byte>();

            int n = triangleList.Count / 3;
            var tris = new List<Triangle>();
            for (int i = 0; i < n; i++)
            {
                tris.Add(new Triangle(
                    triangleList[i * 3],
                    triangleList[i * 3 + 1],
                    triangleList[i * 3 + 2]));
            }

            var strip = new List<ushort>();
            var used = new bool[n];

            // Start with first triangle
            var first = tris[0];
            used[0] = true;

            // Initialize strip: [B, B, A, C]
            strip.Add(first.B);
            strip.Add(first.B);
            strip.Add(first.A);
            strip.Add(first.C);

            ushort prevB = first.B;
            ushort prevC = first.C;

            for (int count = 1; count < n; count++)
            {
                Triangle nextTri = null;
                int nextIndex = -1;

                for (int i = 0; i < n; i++)
                {
                    if (used[i]) continue;
                    var t = tris[i];
                    var edges = new (ushort, ushort)[3]
                    {
                (t.A, t.B), (t.B, t.C), (t.C, t.A)
                    };
                    if (edges.Any(e => (e.Item1 == prevB && e.Item2 == prevC) ||
                                       (e.Item1 == prevC && e.Item2 == prevB)))
                    {
                        nextTri = t;
                        nextIndex = i;
                        break;
                    }
                }

                if (nextTri == null)
                    throw new InvalidOperationException("Mesh is not stripifiable in single strip");

                // Reorient so that shared edge is (prevB, prevC) → becomes (A,B)
                nextTri.Reorient(prevB, prevC);

                // New vertex is C
                strip.Add(nextTri.C);

                // Update shared edge for next triangle: (B, C)
                prevB = nextTri.B;
                prevC = nextTri.C;

                used[nextIndex] = true;
            }

            // Convert to bytes (little-endian)
            var bytes = new byte[strip.Count * 2];
            for (int i = 0; i < strip.Count; i++)
            {
                bytes[i * 2] = (byte)(strip[i] & 0xFF);
                bytes[i * 2 + 1] = (byte)(strip[i] >> 8);
            }
            return bytes;
        }
    }
}
