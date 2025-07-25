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
        public static string path = @"C:\Users\Administrator\Desktop\kart_\250Classic\model.1s";
        public static string Savepath = @"C:\Users\Administrator\Desktop\1\";
        public static int count;
        public static long seek;
        public static StringBuilder sb = new StringBuilder();
        static void Main(string[] args)
        {
            Console.WriteLine("Converting...");
            string hex = FileToHex(path);
            String regular = @"00 00 00 00 00 00 00 00 00 00 AA 27 [0-9A-Z][0-9A-Z] 00 [0-9A-Z][0-9A-Z] [0-9A-Z][0-9A-Z] [0-9A-Z][0-9A-Z] 00";
            //Console.WriteLine(hex);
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
        public static string ModelData(long seek, FileStream fs, BinaryReader br)
        {
            string Vertices = "";
            string UV = "";
            string Faces = "";
            
            //跳轉位置
            fs.Seek(seek + 0xE, SeekOrigin.Begin);
            long lenSeek = fs.Position;//模型Vertices開始位置
            int len = br.ReadInt16();//Vertices 數量
            if (len < 0 | len > 0xFFFF)
            {
                Console.WriteLine(fs.Position);
                return null;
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

                byte IsVertice = br.ReadByte(); // 00/01    01 = 有顶点数据if (IsVertice == 1)
                {
                    sb.Append("g name" + count + "\r\ns 1\r\n");
                    for (int i = 0; i < len; i++)
                    {
                        string x = br.ReadSingle().ToString("F4");
                        string y = br.ReadSingle().ToString("F4");
                        string z = br.ReadSingle().ToString("F4");
                        Vertices += $"v {x} {z} {y}\r\n";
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

            //for (int i = 0; i < FacesLen; i++)
            //{
            //    Faces += "f  ";
            //    for (int j = 0; j < 3; j++)
            //    {
            //        string face = (br.ReadInt16() + 1).ToString();
            //        Faces += face + "/" + face;
            //        if (j!=2)
            //        {
            //            Faces += " ";
            //        }
            //        else
            //        {
            //            Faces += "\r\n";
            //        }
            //        //Console.WriteLine("Faces " + br.ReadInt16());
            //    }
            //}
            if (FacesLen < 0 | FacesLen > 0xFFFF)
            {
                Console.WriteLine($"ERR: FacesLen: {FacesLen} {fs.Position}");
                return null;
            }

            byte[] data = br.ReadBytes(FacesLen*2);
            List<int> indices = new List<int>();
            // 解析字节数据为顶点索引
            for (int i = 0; i < data.Length - 1; i += 2)
            {
                int index = (data[i + 1] << 8) | data[i]; // 合并每两个字节
                indices.Add(index);
            }
            // 生成 TStrip 面
            for (int i = 0; i < indices.Count - 2; i++)
            {
                // 使用每一对共享顶点和一个新的顶点构建三角形
                if (i % 2 == 0)
                {
                    // 顺序构建（正序）
                    //Console.WriteLine($"f {indices[i]} {indices[i + 1]} {indices[i + 2]}");
                    Faces += $"f {indices[i] + 1}/{indices[i] + 1} {indices[i + 1] + 1}/{indices[i + 1] + 1} {indices[i + 2] + 1}/{indices[i + 2] + 1}\r\n";
            }
                else
                {
                    // 反向构建（逆序）
                    //Console.WriteLine($"f {indices[i + 1]} {indices[i]} {indices[i + 2]}");
                    Faces += $"f {indices[i + 1] + 1}/{indices[i + 1] + 1} {indices[i] + 1}/{indices[i] + 1} {indices[i + 2] + 1}/{indices[i + 2] + 1}\r\n";
                }
            }

            sb.Append("#len:" + len + " Position:" + lenSeek + "\r\n");
            sb.Append(Vertices+"\r\n");
            sb.Append("#FF:" + FFCount + " Position:" + FFSeek + "\r\n");
            sb.Append("#UV len:" + len + " Position:" + uvSeek + "\r\n");
            sb.Append(UV + "\r\n");
            sb.Append("#Faces len:" + FacesLen + " Position:" + facesSeek + "\r\n");
            sb.Append(Faces + "\r\n");

            //Console.WriteLine(sb.ToString());
            WriteFile(sb.ToString());
            sb.Clear();
            ++count;
            return null;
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
