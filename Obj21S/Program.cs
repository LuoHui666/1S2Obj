using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Obj21S
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Obj21S By LuoHui v1.0.0";
            Console.OutputEncoding = Encoding.UTF8;
            test();

            string objFile = @"C:\Users\Administrator\Desktop\1\track_Plane2250784@s0.obj";
            string hexOut = @"C:\Users\Administrator\Desktop\1\test.1s";
            ConvertObjTo1S(objFile, hexOut);
        }

        private static void test()
        {
            byte[] data = new byte[] {
            0x04,0x00,0x04,0x00,0x01,0x00,0x05,0x00,0x01,0x00,0x02,0x00,
            0x00,0x00,0x03,0x00,0x00,0x00,0x06,0x00,0x07,0x00,0x05,0x00,0x07,0x00,
            0x04,0x00,0x08,0x00,0x01,0x00,0x08,0x00,0x00,0x00,0x07,0x00
        };


            // 計算 short 數量
            int count = data.Length / 2;
            ushort[] indices = new ushort[count];

            for (int i = 0; i < count; i++)
            {
                // 每兩個字節解析一次
                indices[i] = BitConverter.ToUInt16(data, i * 2);
            }
            // 產生 triangle strip 面列表
            //for (int i = 0; i + 2 < indices.Length; i++)
            //{
            //    ushort a = indices[i];
            //    ushort b = indices[i + 1];
            //    ushort c = indices[i + 2];

            //    if (i % 2 == 0)
            //    {
            //        Console.WriteLine($"f1 {a} {b} {c}");
            //    }
            //    else
            //    {
            //        Console.WriteLine($"f2 {c} {b} {a}");
            //    }
            //}
            // triangle strip -> f，固定順序滑動窗口
            for (int i = 0; i + 2 < indices.Length; i++)
            {
                ushort a = indices[i];
                ushort c = indices[i + 2];
                ushort b = indices[i + 1];
                Console.WriteLine($"f {c} {b} {a}");
            }
            Console.WriteLine();
        }

        public static void ConvertObjTo1S(string objPath, string outputPath)
        {
            var vertices = new List<float[]>();
            var uvs = new List<float[]>();
            var faces = new List<int[]>();
            var indicesList = new List<int>();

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
                    var tri = new List<int>();
                    foreach (var p in parts.Skip(1))
                    {
                        var seg = p.Split('/');
                        tri.Add(int.Parse(seg[0]) - 1); // 0 基索引
                    }

                    // 如果是三角形，直接加入
                    if (tri.Count == 3)
                        faces.Add(tri.ToArray());
                    // 如果是多邊形，按扇形拆成三角形
                    else if (tri.Count > 3)
                    {
                        for (int i = 1; i < tri.Count - 1; i++)
                            faces.Add(new int[] { tri[0], tri[i], tri[i + 1] });
                    }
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
                // Faces - 直接連續輸出
                // -----------------------------
                bw.Write((short)(faces.Count * 3)); // 所有索引數量
                foreach (var f3 in faces)
                {
                    bw.Write((ushort)f3[0]);
                    bw.Write((ushort)f3[1]);
                    bw.Write((ushort)f3[2]);
                }

                // -----------------------------
                // 寫入文件
                // -----------------------------
                File.WriteAllBytes(outputPath, ms.ToArray());
                Console.WriteLine($"✅ 生成完成: {outputPath}");
            }
        }
    }
}
