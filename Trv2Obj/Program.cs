using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Trv2Obj
{
    class Program
    {
        public static string path = @"C:\Users\Administrator\Desktop\kartrider\_rhoOut\village_C106\track.1s";
        public static string Savepath = @"C:\Users\Administrator\Desktop\1\";
        public static int count;
        public static long seek;
        public static StringBuilder sb = new StringBuilder();
        static void Main(string[] args)
        {
            Console.Title = "1S2Obj ByLuoHui v1.0.1";
            Console.WriteLine("Converting...");
            string hex = FileToHex(path);
            //String regular = @"00 [0-9A-Z][0-9A-Z] AA 27"; //map的模型特定標識符
            String regular = @"00 00 AA 27"; //map的模型特定標識符
            Match m = new Regex(regular).Match(hex);

            FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            BinaryReader br = new BinaryReader(fs);

            sb.Append("#Export 1s to obj By LuoHui\r\n");
            while (m.Success)
            {
                seek = Convert.ToInt64(m.Index / 3);
                //Console.WriteLine(seek+0xA + ":" + (m.Index / 3).ToString("X6"));
                ModelData(seek, fs, br);
                //进行下一次匹配.
                m = m.NextMatch();
            }
            //lSLoader(fs,br);

            //WriteFile(sb.ToString());
            fs.Close();
            br.Close();
            string saveName = Savepath + Path.GetFileName(path);
            MergeExportedObjs(Savepath, $"{saveName}.obj", $"{saveName}.mtl", "1s");
            Console.WriteLine("Saved! Models: " + count);
            //合併後刪除其他obj
            var objFiles = Directory.GetFiles(Savepath, "1s_*.obj");
            var mtlFiles = Directory.GetFiles(Savepath, "1s_*.mtl");

            foreach (var file in objFiles)
            {
                if (!file.Equals(saveName, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(file);
                }
            }

            foreach (var file in mtlFiles)
            {
                if (!file.Equals(saveName, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(file);
                }
            }

            /*
            Console.WriteLine("int " + br.ReadInt32());+4
            Console.WriteLine("long " + br.ReadInt64());+8
            Console.WriteLine("short " + br.ReadInt16());+2
            Console.WriteLine("string " + br.ReadString());
            Console.WriteLine("float " + br.ReadSingle());+4
            */
            Console.Read();
        }

        public static void lSLoader(FileStream fs, BinaryReader br)
        {
            Console.WriteLine(fs.Position);
            br.ReadBytes(0xC); //AA 47 98 05 F9 28 00 00 00 00 00 00 track開頭似乎都是這個
            //讀取節點
            br.ReadBytes(0x8); //AA 47 3C 03 07 0E 01 00
            string node1Name = Encoding.Unicode.GetString(br.ReadBytes(br.ReadInt32() * 2));
            int unknow1 = br.ReadInt32(); // 01 00 00 00

            br.ReadBytes(0x8); //AA 47 3C 03 07 0E 02 00
            string node2Name = Encoding.Unicode.GetString(br.ReadBytes(br.ReadInt32() * 2));
            int unknow2 = br.ReadInt32(); // 72 00 00 00

            br.ReadBytes(0x8); //AA 47 3C 03 07 0E 03 00
            string node3Name = Encoding.Unicode.GetString(br.ReadBytes(br.ReadInt32() * 2));
            int unknow3 = br.ReadInt32(); // 01 00 00 00

            br.ReadBytes(0x8); //AA 47 3C 03 07 0E 04 00
            string node4Name = Encoding.Unicode.GetString(br.ReadBytes(br.ReadInt32() * 2));
            int unknow4 = br.ReadInt32(); // 01 00 00 00


            br.ReadBytes(0x5C); //00 EE E3 6C
            br.ReadBytes(0x1D); //應該是結尾

            bool isUnknow1 = br.ReadBoolean();
            if (isUnknow1)
            {
                br.ReadBytes(0x8); //AA 47 96 04 79 1A 05 00 head
                int unknow5 = br.ReadInt32(); // 01 00 00 00
            }

            bool isUnknow2 = br.ReadBoolean();
            if (isUnknow2)
            {
                br.ReadBytes(0x8); //AA 47 96 04 79 1A 05 00 head
                int unknow6 = br.ReadInt32(); // 01 00 00 00
            }

        }

        public static void ModelData(long seek, FileStream fs, BinaryReader br)
        {
            string Vertices = "";
            string UV = "";
            string Faces = "";

            //跳轉位置
            fs.Seek(seek, SeekOrigin.Begin);
            //Console.WriteLine(fs.Position);
            br.ReadBytes(0x1);
            bool IsString = br.ReadBoolean();
            br.ReadBytes(0x2); //AA 27
            short MeshIndex = br.ReadInt16();
            if (IsString)
            {
                string MeshName = Encoding.Unicode.GetString(br.ReadBytes(br.ReadInt32() * 2));
            }
            else
            {
                long lenSeek = fs.Position;//模型Vertices開始位置
                int len = br.ReadInt16();//Vertices 數量
                if (len < 0 | len > int.MaxValue)
                {
                    Console.WriteLine($"ERR: VertLen: {len} Pos: {fs.Position}");
                    return;
                }

                if (Path.GetFileNameWithoutExtension(path) == "model")
                {
                    sb.Append("g name" + count + "\r\ns 1\r\n");
                    for (int i = 0; i < len; i++)
                    {
                        string x = br.ReadSingle().ToString("F4");
                        string y = br.ReadSingle().ToString("F4");
                        string z = br.ReadSingle().ToString("F4");
                        Vertices += $"v {x} {z} {y}\r\n";
                        //还有偏移量 待开发
                    }
                }
                else
                {

                    byte IsVertice = br.ReadByte(); // 00/01    01 = 有顶点数据
                    if (IsVertice == 1)
                    {
                        sb.Append("g name" + count + "\r\ns 1\r\n");
                        for (int i = 0; i < len; i++)
                        {
                            string x = br.ReadSingle().ToString("F4");
                            string y = br.ReadSingle().ToString("F4");
                            string z = br.ReadSingle().ToString("F4");
                            //Vertices += $"v {x} {z} {y}\r\n";
                            Vertices += $"v {x} {y} {z}\r\n";
                        }
                    }
                    IsVertice = br.ReadByte(); // 00/01    01 = 有顶点数据
                    if (IsVertice == 1)
                    {
                        sb.Append("g name" + count + "\r\ns 1\r\n");
                        for (int i = 0; i < len; i++)
                        {
                            string x = br.ReadSingle().ToString("F4");
                            string y = br.ReadSingle().ToString("F4");
                            string z = br.ReadSingle().ToString("F4");
                            //Vertices += $"v {x} {z} {y}\r\n";
                        }
                    }
                }

                long FFSeek = fs.Position;//位置
                byte IsUnknow = br.ReadByte(); // 00/01   01的话跟着 FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF
                int FFCount = 0;
                if (IsUnknow == 1)
                {
                    //br.ReadBytes(0xC * 2); // FF FF FF FF FF FF FF FF FF FF FF FF 不知道有多少组 肯定是C的倍数
                    //暴力跳过
                    byte CheckNext = br.ReadByte();
                    while (CheckNext == 255)
                    {
                        ++FFCount;
                        CheckNext = br.ReadByte();
                    }
                    //不是255的时候跳过 
                    br.ReadBytes(0x1); // 00
                }
                br.ReadBytes(0x2); // 01 00
                long uvSeek = fs.Position;//位置
                for (int i = 0; i < len; i++)
                {
                    UV += "vt " + br.ReadSingle().ToString("F4") + " " + br.ReadSingle().ToString("F4") + "\r\n";
                }
                br.ReadBytes(1);//unknow 00/01
                long facesSeek = fs.Position;

                short FacesLen = br.ReadInt16();
                if (FacesLen <= 0 || FacesLen > short.MaxValue)
                {
                    Console.WriteLine($"ERR: FacesLen: {FacesLen} Pos: {fs.Position} Index: {MeshIndex}");
                    return;
                }

                // 讀取所有索引
                ushort[] indices = new ushort[FacesLen];
                for (int i = 0; i < FacesLen; i++)
                    indices[i] = br.ReadUInt16();

                List<(ushort a, ushort b, ushort c)> faces = new List<(ushort, ushort, ushort)>();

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

                // ---------------------------
                // Triangle List 模式
                // ---------------------------
                if (useTriangleList)
                {
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        ushort a = indices[i];
                        ushort b = indices[i + 1];
                        ushort c = indices[i + 2];

                        if (a != b && b != c && a != c) // 避免退化
                            faces.Add((a, b, c));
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
                            faces.Add((a, b, c));
                    }
                }

                // ---------------------------
                // 輸出 OBJ 格式
                // ---------------------------
                foreach (var (a, b, c) in faces)
                {
                    Faces += $"f {a + 1}/{a + 1} {b + 1}/{b + 1} {c + 1}/{c + 1}\r\n";
                }



                sb.Append("#len:" + len + " Position:" + lenSeek + "\r\n");
                sb.Append(Vertices + "\r\n");
                sb.Append("#FF:" + FFCount + " Position:" + FFSeek + "\r\n");
                sb.Append("#UV len:" + len + " Position:" + uvSeek + "\r\n");
                sb.Append(UV + "\r\n");
                sb.Append("#Faces len:" + FacesLen + " Position:" + facesSeek + "\r\n");
                sb.Append(Faces + "\r\n");

                //Console.WriteLine(sb.ToString());
                WriteFile(sb.ToString());
                sb.Clear();
                ++count;
            }

            
        }
        public static void MergeExportedObjs(string objFolder, string outputObj, string outputMtl, string ansiName)
        {
            var objFiles = Directory.GetFiles(objFolder, "1s_*.obj");
            Array.Sort(objFiles); // 保持順序一致

            var mergedLines = new List<string>();
            var allVertices = new List<string>();
            var allUVs = new List<string>();
            var allFaces = new List<string>();
            var allSplines = new List<string>();

            int vOffset = 0, vtOffset = 0;
            int groupIndex = 0;

            mergedLines.Add($"mtllib {Path.GetFileName(outputMtl)}");

            foreach (var file in objFiles)
            {
                var lines = File.ReadAllLines(file, Encoding.Default);

                var vertices = new List<string>();
                var uvs = new List<string>();
                var faces = new List<string>();
                var splines = new List<string>();
                string currentUsemtl = null;
                string currentGroupName = null;

                foreach (var line in lines)
                {
                    if (line.StartsWith("v "))
                    {
                        vertices.Add(line);
                    }
                    else if (line.StartsWith("vt "))
                    {
                        uvs.Add(line);
                    }
                    else if (line.StartsWith("usemtl "))
                    {
                        currentUsemtl = line;
                    }
                    else if (line.StartsWith("f "))
                    {
                        faces.Add(line);
                    }
                    else if (line.StartsWith("g "))
                    {
                        currentGroupName = line;
                    }
                    else if (line.StartsWith("l "))
                    {
                        // 將 group 名與 l 指令配對儲存
                        if (!string.IsNullOrWhiteSpace(currentGroupName))
                        {
                            splines.Add(currentGroupName);
                            currentGroupName = null;
                        }

                        string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        var adjusted = new List<string> { "l" };
                        for (int i = 1; i < parts.Length; i++)
                        {
                            int index = int.Parse(parts[i]);
                            adjusted.Add((index + vOffset).ToString());
                        }
                        splines.Add(string.Join(" ", adjusted));
                    }
                }

                // 合併當前文件資料
                mergedLines.Add($"g {ansiName}_{groupIndex}");
                if (currentUsemtl != null)
                    mergedLines.Add(currentUsemtl);

                foreach (var face in faces)
                {
                    string adjustedFace = Regex.Replace(face, @"(\d+)/(\d+)", match =>
                    {
                        int v = int.Parse(match.Groups[1].Value) + vOffset;
                        int vt = int.Parse(match.Groups[2].Value) + vtOffset;
                        return v + "/" + vt;
                    });
                    mergedLines.Add(adjustedFace);
                }

                allVertices.AddRange(vertices);
                allUVs.AddRange(uvs);
                allSplines.AddRange(splines);

                vOffset = allVertices.Count;
                vtOffset = allUVs.Count;
                groupIndex++;
            }

            // 插入頂點與UV
            mergedLines.InsertRange(1, allVertices);
            mergedLines.InsertRange(1 + allVertices.Count, allUVs);

            // 插入所有樣條線到末尾
            mergedLines.Add("\r\n# --- Splines ---");
            mergedLines.AddRange(allSplines);

            // 輸出 .obj
            using (var writer = new StreamWriter(outputObj, false, Encoding.Default))
            {
                writer.WriteLine("#Export 1s to obj By LuoHui");
                foreach (var line in mergedLines)
                    writer.WriteLine(line);
            }

            // 合併所有 .mtl
            var mtlFiles = Directory.GetFiles(objFolder, "1s_*.mtl");
            var mtlSet = new HashSet<string>();
            var mergedMtlLines = new List<string>();

            foreach (var mtlFile in mtlFiles)
            {
                var lines = File.ReadAllLines(mtlFile, Encoding.Default);
                var sb = new StringBuilder();

                foreach (var line in lines)
                {
                    if (line.StartsWith("newmtl "))
                    {
                        if (sb.Length > 0)
                        {
                            string blockStr = sb.ToString();
                            if (!mtlSet.Contains(blockStr))
                            {
                                mtlSet.Add(blockStr);
                                mergedMtlLines.Add(blockStr.TrimEnd());
                            }
                            sb.Clear();
                        }
                    }
                    sb.AppendLine(line);
                }

                if (sb.Length > 0)
                {
                    string blockStr = sb.ToString();
                    if (!mtlSet.Contains(blockStr))
                    {
                        mtlSet.Add(blockStr);
                        mergedMtlLines.Add(blockStr.TrimEnd());
                    }
                }
            }

            // 輸出 .mtl
            using (var writer = new StreamWriter(outputMtl, false, Encoding.Default))
            {
                writer.WriteLine("#Export 1s to obj By LuoHui");
                foreach (var line in mergedMtlLines)
                    writer.WriteLine(line);
            }

            Console.WriteLine($"Export successful: {outputObj}");
        }

        public static String FileToHex(String path)
        {
            try
            {
                if (File.Exists(path))
                {
                    FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read);
                    byte[] hexs = new byte[fs.Length];
                    int count = fs.Read(hexs, 0, hexs.Length);

                    StringBuilder builder = new StringBuilder();
                    foreach (byte value in hexs)
                    {
                        String hexVal = Convert.ToString(value, 16).ToUpper();
                        if (hexVal.Length == 1) builder.Append("0");
                        builder.Append(hexVal).Append(" ");
                    }
                    fs.Close();
                    return builder.ToString();
                }
                else
                {
                    Console.WriteLine("Couldn't find file: " + path);
                    return "";
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("File ERR: " + e);
                return "";
            }

        }

        public static void WriteFile(String write)
        {
            try
            {
                FileStream fs = new FileStream(Savepath + "1s_" + count + ".obj", FileMode.Create, FileAccess.Write);
                byte[] data = Encoding.UTF8.GetBytes(write);
                fs.Write(data, 0, data.Length);
                fs.Close();
                //Console.WriteLine("File Saved " + FileSave + FilePath.Split('\\')[FilePath.Split('\\').Length - 1] + "\r\n");
            }
            catch (Exception e)
            {
                Console.WriteLine(e + "\r\n");
            }
        }

    }
}
