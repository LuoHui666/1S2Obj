using EditorCore.Common;
using HelixToolkit.Wpf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Trv2Obj;

namespace _1S2Obj
{
    public class ImportKart
    {
        public static List<PartObj> objs = new List<PartObj>();
        public static Dictionary<int, string> TextureList = new Dictionary<int, string>();
        public static Dictionary<int, (List<float[]> Vertices, List<float[]> Normals, List<float[]> Uvs, List<int[]> Indices)> ModelList= new Dictionary<int, (List<float[]>, List<float[]>, List<float[]>, List<int[]>)>();
        [STAThread]
        public static void Main(string[] args)
        {
            Console.Title = "1S to Obj By LuoHui v1.3.5";
            Console.OutputEncoding = Encoding.UTF8;

            //string[] other = { "Relement", "ReBillboard", "ReTriList", "ReTriStrip", "ReCamera", "ReParticleEmitter", "ReToonRigid", "ReToonSkinned" , "ReAura", "ReEnchant" };
            //PrintAdler32Results(other);
            //string[] Tontrolle = { "FloatTontroller", "ColorTontroller", "PRSTontroller", "VisTontroller", "MorphTontroller", "IntTontroller", "ParticleTontrolle", "TontrollerGroup" };
            //PrintAdler32Results(Tontrolle);
            //string[] Property = { "AlphaProperty", "BackFaceProperty", "FogProperty", "MtlProperty", "TexProperty", "ToonProperty", "ZBufProperty", "WireProperty" };
            //PrintAdler32Results(Property);
            //string[] TrackObject = { "TrackObject", "ToDummy", "ToBlackPlane", "ToMesh", "ToEventMesh", "ToRoad", "ToMinimap", "ToItemCube" , "ToLucci", "ToMovableObject", "TrackContainer" };
            //PrintAdler32Results(TrackObject);


            string filepath = "",SavePath = "";
            if (args.Length > 0)
            {
                filepath = args[0];
                SavePath = args[1];
            }
            else
            {
                // 默认测试文件路径
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\abyss_I03\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\village_R01\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kartrider\Data\_rhoOut\character\bazzi\model.1s";
                filepath = @"C:\Users\Administrator\Desktop\kartrider\DataRaw\kart_\beatX\model.1s";
                SavePath = @"C:\Users\Administrator\Desktop\1\";
            }

            if (string.IsNullOrEmpty(filepath) || !File.Exists(filepath))
            {
                Console.WriteLine("请提供有效的文件路径作为参数");
                return;
            }

            // 自动检测文件类型
            FileType fileType = DetectFileType(filepath);
            switch (fileType)
            {
                case FileType.Kart:
                    ReadTrack(filepath, SavePath);
                    //ReadKart(filepath, SavePath);
                    break;
                case FileType.Character:
                    ReadCharacter(filepath, SavePath);
                    break;
                case FileType.Track:
                    //支持track / skydome / track_rvs反向地圖
                    Console.WriteLine($"Loading skydome.1s");
                    ReadTrack(filepath.Replace(Path.GetFileNameWithoutExtension(filepath) + ".1s", "skydome.1s"), SavePath);
                    Console.WriteLine($"Loading track.1s");
                    ReadTrack(filepath, SavePath);
                    break;
                case FileType.Unknown:
                    ReadTrack(filepath, SavePath);
                    break;
                default:
                    Console.WriteLine($"未知文件类型: {fileType}");
                    //ReadKart(filepath);
                    break;
            }

            // 创建根 PartObj 整合所有子对象
            var partObj = new PartObj();
            partObj.Name = "ObjByLuoHui";
            partObj.Child = objs;

            // 自己寫的wpf預覽
            //var app = new Application();
            //var window = new _1SEditor.MainWindow(partObj, filepath);
            //app.Run(window); // 进入 WPF 消息循环

            //打印樹
            ObjPrinter.PrintObjTree(objs);
            foreach (var obj in objs)
            {
                OBJExporter.ExportEachChildObj(obj, SavePath, Path.GetFileNameWithoutExtension(filepath), filepath);
            }
            Console.WriteLine($"OBJ: 导出完成！{SavePath}");

            //Console.WriteLine("開始合併obj");
            MergeExportedObjs(SavePath, $"{SavePath}1merge.mtl", "1merge", 1);

            // 使用 EditorCore 编辑器
            //var firstForm = new EditorForm(args, partObj);
            //Application.Run(firstForm); // 启动 Windows Forms 应用程序
        }

        public static PartObj Convert1SToObj(string filepath)
        {
            Console.OutputEncoding = Encoding.UTF8;
            ReadTrack(filepath, "");

            var partObj = new PartObj
            {
                Name = "ObjByLuoHui",
                Child = objs
            };
            return partObj;
        }
        public static void MergeExportedObjs(string objFolder = ".", string outputMtl = "", string ansiName = "", int objCount = 1)
        {
            var objFiles = Directory.GetFiles(objFolder, "*.obj");
            Array.Sort(objFiles);

            var allVertices = new List<string>();
            var allUVs = new List<string>();
            var allGroupInfo = new List<(string groupName, string usemtl, List<string> faces, List<string> lines, string sourceFile)>();

            int vOffset = 0, vtOffset = 0;

            // 第一步：收集所有顶点、UV和组信息
            foreach (var file in objFiles)
            {
                var lines = File.ReadAllLines(file, Encoding.UTF8);

                var vertices = new List<string>();
                var uvs = new List<string>();
                var normals = new List<string>();
                var faceLines = new List<string>();
                var lineLines = new List<string>();
                var groupName = "";
                var currentUsemtl = "";

                foreach (var line in lines)
                {
                    if (line.StartsWith("v "))
                    {
                        if (!line.Contains("NaN") && !line.Contains("Inf") && !line.Contains("nan"))
                        {
                            vertices.Add(line);
                        }
                        else
                        {
                            Console.WriteLine("WTF");
                        }
                    }
                    else if (line.StartsWith("vt "))
                    {
                        uvs.Add(line);
                    }
                    else if (line.StartsWith("vn "))
                    {
                        normals.Add(line);
                    }
                    else if (line.StartsWith("g "))
                    {
                        // 保存前一个组的信息
                        if (faceLines.Count > 0 || lineLines.Count > 0)
                        {
                            allGroupInfo.Add((groupName, currentUsemtl, new List<string>(faceLines), new List<string>(lineLines), Path.GetFileName(file)));
                            faceLines.Clear();
                            lineLines.Clear();
                        }
                        groupName = line.Substring(2).Trim();
                    }
                    else if (line.StartsWith("usemtl "))
                    {
                        currentUsemtl = line;
                    }
                    else if (line.StartsWith("f "))
                    {
                        string adjustedFace = "f";
                        var parts = line.Substring(2).Trim().Split(' ');

                        foreach (var part in parts)
                        {
                            if (part.Contains("/"))
                            {
                                var sub = part.Split('/');
                                string vStr = sub[0];
                                string vtStr = sub.Length > 1 && sub[1] != "" ? sub[1] : null;

                                int v = int.Parse(vStr) + vOffset;
                                if (vtStr != null)
                                {
                                    int vt = int.Parse(vtStr) + vtOffset;
                                    adjustedFace += $" {v}/{vt}";
                                }
                                else
                                {
                                    adjustedFace += $" {v}";
                                }
                            }
                            else
                            {
                                int v = int.Parse(part) + vOffset;
                                adjustedFace += $" {v}";
                            }
                        }
                        faceLines.Add(adjustedFace);
                    }
                    else if (line.StartsWith("l "))
                    {
                        //Console.WriteLine(file);
                        string adjustedLine = Regex.Replace(line, @"\d+", match =>
                        {
                            int v = int.Parse(match.Value) + vOffset;
                            return v.ToString();
                        });
                        lineLines.Add(adjustedLine);
                    }
                }

                // 保存最后一个组的信息
                if (faceLines.Count > 0 || lineLines.Count > 0)
                {
                    allGroupInfo.Add((groupName, currentUsemtl, new List<string>(faceLines), new List<string>(lineLines), Path.GetFileName(file)));
                }

                allVertices.AddRange(vertices);
                allUVs.AddRange(uvs);
                vOffset = allVertices.Count;
                vtOffset = allUVs.Count;
            }

            // 第二步：解决 g 冲突，为每个组生成唯一名称
            var uniqueGroups = new List<(string uniqueGroupName, string usemtl, List<string> faces, List<string> lines)>();
            var groupNameCounter = new Dictionary<string, int>();

            foreach (var info in allGroupInfo)
            {
                string baseGroupName = info.groupName;
                string uniqueGroupName = baseGroupName;

                // 如果组名已存在，添加计数器后缀
                if (groupNameCounter.ContainsKey(baseGroupName))
                {
                    groupNameCounter[baseGroupName]++;
                    uniqueGroupName = $"{baseGroupName}_{groupNameCounter[baseGroupName]}";
                }
                else
                {
                    groupNameCounter[baseGroupName] = 0;
                }

                uniqueGroups.Add((uniqueGroupName, info.usemtl, info.faces, info.lines));
            }

            // 第三步：计算实际需要生成的文件数量
            int totalGroups = uniqueGroups.Count;
            int actualObjCount = Math.Min(objCount, totalGroups); // 确保不超过实际组数

            if (actualObjCount <= 0)
            {
                actualObjCount = 1; // 至少生成一个文件
            }

            int groupsPerFile = (int)Math.Ceiling((double)totalGroups / actualObjCount);

            //Console.WriteLine($"[INFO] 总共有 {totalGroups} 个独立组，将生成 {actualObjCount} 个 .obj 文件，每个文件约 {groupsPerFile} 个组");
            Console.WriteLine($"[INFO] ObjGroupCount : {totalGroups}");

            // 第四步：生成输出文件
            for (int i = 0; i < actualObjCount; i++)
            {
                string outputObj;
                if (actualObjCount == 1)
                {
                    outputObj = $"{objFolder}{ansiName}.obj";
                }
                else
                {
                    outputObj = $"{objFolder}{ansiName}_{i}.obj";
                }

                var mergedLines = new List<string>();
                mergedLines.Add($"mtllib {Path.GetFileName(outputMtl)}");

                // 添加所有顶点和UV（所有文件共享）
                mergedLines.AddRange(allVertices);
                mergedLines.AddRange(allUVs);

                // 计算当前文件应包含的组范围
                int start = i * groupsPerFile;
                int end = Math.Min((i + 1) * groupsPerFile, totalGroups);

                // 添加当前文件包含的组
                for (int g = start; g < end; g++)
                {
                    var info = uniqueGroups[g];
                    mergedLines.Add($"g {info.uniqueGroupName}");
                    if (!string.IsNullOrEmpty(info.usemtl))
                        mergedLines.Add(info.usemtl);
                    mergedLines.AddRange(info.faces);
                    mergedLines.AddRange(info.lines);
                }

                // 写入文件
                using (var writer = new StreamWriter(outputObj, false, Encoding.UTF8))
                {
                    writer.WriteLine("#Export kartrider.1s to obj By LuoHui");
                    foreach (var line in mergedLines)
                        writer.WriteLine(line);
                }

                Console.WriteLine($"[INFO] Saved {outputObj}");
            }

            // 第五步：合并 MTL 文件
            var mtlFiles = Directory.GetFiles(objFolder, "*.mtl");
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
                            if (mtlSet.Add(blockStr))
                                mergedMtlLines.Add(blockStr.TrimEnd());
                            sb.Clear();
                        }
                    }
                    sb.AppendLine(line);
                }

                if (sb.Length > 0)
                {
                    string blockStr = sb.ToString();
                    if (mtlSet.Add(blockStr))
                        mergedMtlLines.Add(blockStr.TrimEnd());
                }
            }

            using (var writer = new StreamWriter(outputMtl, false, Encoding.UTF8))
            {
                writer.WriteLine("#Export kartrider.1s to obj By LuoHui");
                foreach (var line in mergedMtlLines)
                    writer.WriteLine(line);
            }

            //Console.WriteLine($"[INFO] 合并完成！总共生成了 {actualObjCount} 个 .obj 文件，包含 {totalGroups} 个独立组");
        }
        // 文件类型枚举
        public enum FileType
        {
            Unknown,
            Kart,
            Character,
            Track,
            Effect
        }

        // 检测文件类型
        public static FileType DetectFileType(string filepath)
        {
            try
            {
                using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader f = new BinaryReader(fs))
                {
                    // 检查文件头标识
                    byte[] firstFlag = f.ReadBytes(6);

                    // AA 47 49 02 8C 07 Kart
                    if (firstFlag[0] == 0xAA && firstFlag[1] == 0x47 && firstFlag[2] == 0x49 && firstFlag[3] == 0x02 && firstFlag[4] == 0x8C && firstFlag[5] == 0x07)
                    {
                        return FileType.Kart;
                    }
                    // AA 47 12 02 6E 07 Flying Pet
                    if (firstFlag[0] == 0xAA && firstFlag[1] == 0x47 && firstFlag[2] == 0x12 && firstFlag[3] == 0x02 && firstFlag[4] == 0x6E && firstFlag[5] == 0x07)
                    {
                        return FileType.Character;
                    }
                    // AA 47 3C 03 07 0E Relement
                    // AA 47 44 04 6F 18 Char
                    if (firstFlag[0] == 0xAA && firstFlag[1] == 0x47 && firstFlag[2] == 0x44 && firstFlag[3] == 0x04 && firstFlag[4] == 0x6F && firstFlag[5] == 0x18)
                    {
                        return FileType.Character;
                    }
                    // AA 47 B7 04 BB 1D Char Animation
                    // AA 47 CB 04 8A 1E Kart Animation
                    // AA 47 98 05 F9 28 TrackContainer
                    if (firstFlag[0] == 0xAA && firstFlag[1] == 0x47 && firstFlag[2] == 0x98 && firstFlag[3] == 0x05 && firstFlag[4] == 0xF9 && firstFlag[5] == 0x28)
                    {
                        return FileType.Track;
                    }


                    return FileType.Unknown;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检测文件类型时出错: {ex.Message}");
                return FileType.Unknown;
            }
        }

        // 读取Character文件的主函数
        public static void ReadCharacter(string filepath, string SavePath)
        {
            using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader f = new BinaryReader(fs))
            {
                f.BaseStream.Seek(0xC, SeekOrigin.Begin);
                int numOfObjs = f.ReadInt32();
                List<PartObj> objs = new List<PartObj>();
                
                for (int i = 0; i < numOfObjs; i++)
                {
                    var pos = f.BaseStream.Position;
                    byte[] flag = f.ReadBytes(6);
                    // AA 47 46 04 2A 19 ReToonRigid
                    if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
                    {
                        // Character face mesh
                        objs.Add(ReadMesh(f, false, true));
                    }
                    // AA 47 3C 03 07 0E Relement
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E)
                    {
                        // Dummy object
                        objs.Add(ReadDummy(f, true));
                    }
                    // AA 47 23 05 33 23 ReToonSkinned
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
                    {
                        // Character body mesh
                        objs.Add(ReadMesh(f, true, true));
                        
                        // Character body has additional data after mesh
                        int count = f.ReadInt32();
                        for (int j = 0; j < count; j++)
                        {
                            f.ReadBytes(0x64); // Skip 100 bytes for each additional entry
                        }
                        f.ReadBytes(1); // Skip 1 byte
                    }
                    else
                    {
                        // 未知对象类型，输出警告信息
                        Console.WriteLine($"Char未知对象类型: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        return;
                    }
                }
                
                foreach (PartObj obj in objs)
                {
                    WriteObj(obj, false, filepath , SavePath, "Character");
                }
            }
        }

        // 主函数：读取kart文件
        public static void ReadKart(string filepath, string SavePath)
        {
            using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader f = new BinaryReader(fs))
            {
                f.BaseStream.Seek(0xC, SeekOrigin.Begin);
                int numOfObjs = f.ReadInt32();
                List<PartObj> objs = new List<PartObj>();
                for (int i = 0; i < numOfObjs; i++)
                {
                    byte[] flag = f.ReadBytes(6);
                    // AA 47 3C 03 07 0E Relement
                    if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E) //dummy組
                    {
                        objs.Add(ReadDummy(f, false)); // isCharacterFormat=false for kart files
                    }
                    // AA 47 46 04 2A 19 ReToonRigid
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19) //dummy組的mesh
                    {
                        objs.Add(ReadMesh(f, false, false)); // isbody=false, isCharacterFormat=false for kart files
                    }
                    else
                    {
                        // 未知对象类型，输出警告信息
                        Console.WriteLine($"Kart未知对象类型: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        return;
                    }
                }
                foreach (PartObj obj in objs)
                {
                    WriteObj(obj, false, filepath , SavePath , "Kart");
                }
            }
        }
        
        public static void ReadTrack(string filepath, string SavePath)
        {
            if (!File.Exists(filepath))
            {
                Console.WriteLine($"File not found: {filepath}");
                return;
            }
            using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader f = new BinaryReader(fs))
            {
                //List<PartObj> objs = new List<PartObj>(); //轉成共享函數 方便查找id
                //主節點開始
                f.BaseStream.Seek(0x6, SeekOrigin.Begin); //AA 47 98 05 F9 28 dummy type
                f.ReadInt16(); //id
                Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //dummy name

                if (Path.GetFileNameWithoutExtension(filepath).Contains("track"))
                {
                    //f.ReadBytes(0x48); // 基本固定的組名
                    //AA 47 3C 03 07 0E Relement
                    f.ReadBytes(0x6);
                    objs.Add(ReadDummy(f, false));
                }
                else if (Path.GetFileNameWithoutExtension(filepath) == "skydome")
                {
                    //AA 47 3C 03 07 0E Relement
                    //f.ReadBytes(0x6);
                    //f.ReadInt16(); //id
                    //f.BaseStream.Seek(0x18, SeekOrigin.Current); //sky
                }
                else if (Path.GetFileNameWithoutExtension(filepath) == "model")
                {
                    //AA 47 3C 03 07 0E Relement
                    
                }
                else
                {
                    Console.WriteLine($"wtf file?? {filepath}");
                    return;
                }

                int numOfObjs = f.ReadInt32();
                for (int i = 0; i < numOfObjs; i++)
                {
                    byte[] flag = f.ReadBytes(6);
                    //檢查指針是否到最後
                    if (f.BaseStream.Length <= f.BaseStream.Position)
                    {
                        //Console.WriteLine();
                        break;
                    }
                    // AA 47 3C 03 07 0E Relement
                    if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E) //Relement dummy 
                    {
                        objs.Add(ReadDummy(f, false)); // isCharacterFormat=false for kart files
                    }
                    // AA 47 F8 03 FC 14
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xF8 && flag[3] == 0x03 && flag[4] == 0xFC && flag[5] == 0x14) //ReTriStrip
                    {
                        objs.Add(ReadTrackMesh(f , true)); //使用 strip
                    }
                    // AA 47 82 03 D4 10
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x82 && flag[3] == 0x03 && flag[4] == 0xD4 && flag[5] == 0x10) //ReTriList
                    {
                        objs.Add(ReadTrackMesh(f));
                    }
                    //AA 47 8E 03 40 11
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x8E && flag[3] == 0x03 && flag[4] == 0x40 && flag[5] == 0x11) //ToMinimap
                    {
                        var id = f.ReadInt16();
                        //00 00 00 00 00 00 C0 3C 44 FA 3F 1C 44 FD F0 3E 3E 00 01 00 00 00 01 00 00 04 00 00 00
                        //00 00 00 00 00 38 70 3B 44 07 5C 2F 44 38 F7 48 3E 00 01 00 00 00 01 00 00 04 00 00 00
                        //00 00 00 00 00 32 F6 BD 43 35 F7 72 44 89 ED 3D 3E 00 01 00 00 00 01 00 00 04 00 00 00
                        //00 00 00 00 00 97 F0 1D 44 6B 2E 3A 44 21 54 14 3E 00 01 00 00 00 01 00 00 04 00 00 00
                        //00 00 00 00 00 42 72 80 44 34 FC 74 44 28 9A 04 3E 00 01 00 00 00 01 00 00 04 00 00 00
                        //f.ReadBytes(0x1D);
                        f.ReadBytes(0x5);

                        var obj = new PartObj();
                        obj.Name = "xt_minimap";
                        //小地圖中心 偏移到遊戲地圖中心
                        var x = f.ReadSingle();
                        var y = f.ReadSingle();
                        var Scale = f.ReadSingle(); // 0.30000001192092896 / 0.2174481600522995 / 0.1448521763086319 可能是旋轉或者縮放
                        obj.Properties.Add("xt_minimap", $"{x}/{y}/{Scale}");
                        //00 01 00 00 00 01 00 00 04 00 00 00
                        f.ReadBytes(0xC);
                        //objs.Add(obj);

                    }
                    //AA 47 49 02 DE 07 ToRoad
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x49 && flag[3] == 0x02 && flag[4] == 0xDE && flag[5] == 0x07) //起點終點檢查點復活點 start / end / rail
                    {
                        //Console.WriteLine($"track動畫 未開發解析: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //RoadObj01
                        string TypeName = "";


                        f.ReadBoolean();
                        f.ReadBoolean();
                        var count1 = f.ReadInt32();
                        for (int j = 0; j < count1; j++)
                        {
                            //輸出起點復活點 obj
                            var obj = new PartObj();
                            List<float[]> vertices = new List<float[]>();
                            List<int[]> faces = new List<int[]>();

                            TypeName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //end2 / ed02 / st02
                            if (TypeName == "") TypeName = j.ToString();
                            var PointZoneCountV = f.ReadInt32();
                            for (int l = 0; l < PointZoneCountV; l++)
                            {
                                //復活點起點區域的頂點座標
                                var x = f.ReadSingle();
                                var y = f.ReadSingle();
                                var z = f.ReadSingle();
                                vertices.Add(new float[] { x,y,z });
                                //Console.WriteLine($"\"{TypeName}\" = v {x} {y} {z}");
                            }

                            //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00
                            //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 02 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00
                            //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00
                            f.ReadBytes(0x10);
                            string EventName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //event:devil / slowRight / slow / 機關
                            var PointZoneCountF = f.ReadInt32();
                            ushort[] indices = new ushort[PointZoneCountF*3];
                            double degenerateRatio = -1;
                            if (PointZoneCountF != 0)
                            {
                                //for (int o = 0; o < PointZoneCountF; o++)
                                //{
                                //    //復活點起點區域的面索引
                                //    var f1 = f.ReadInt16();
                                //    var f2 = f.ReadInt16();
                                //    var f3 = f.ReadInt16();
                                //    faces.Add(new int[] { f1, f2, f3 });
                                //    Console.WriteLine($"\"{TypeName}\" = f {f1} {f2} {f3} P: {f.BaseStream.Position}");
                                //}
                                for (int m = 0; m < PointZoneCountF*3; m++)
                                {
                                    indices[m] = (ushort)(f.ReadUInt16() + 1);
                                    //Console.WriteLine(indices[m]);
                                }
                                // ---------------------------
                                // 自動判斷算法
                                // ---------------------------
                                bool useTriangleList = false;
                                if (PointZoneCountF >= 2) // 至少兩個三角形
                                {
                                    //int testTriangles = Math.Min(5, FacesLen / 3); // 前 5 個三角形檢測
                                    int testTriangles = PointZoneCountF / 3; //檢測整個 mesh 的退化比例
                                    int degenerateCount = 0;

                                    for (int m = 0; m < testTriangles * 3; m += 3)
                                    {
                                        ushort a = indices[m];
                                        ushort b = indices[m + 1];
                                        ushort c = indices[m + 2];
                                        if (a == b || b == c || a == c)
                                            degenerateCount++;
                                    }

                                    degenerateRatio = (double)degenerateCount / testTriangles;
                                    if (degenerateRatio < 0.09) // 退化三角形少於 9% 就認為可以用 Triangle List
                                        useTriangleList = true;
                                }

                                if (useTriangleList)
                                {
                                    // ---------------------------
                                    // Triangle List 模式
                                    // ---------------------------
                                    for (int m = 0; m < indices.Length; m += 3)
                                    {
                                        ushort a = indices[m];
                                        ushort b = indices[m + 1];
                                        ushort c = indices[m + 2];

                                        if (a != b && b != c && a != c) // 避免退化
                                            faces.Add(new int[] { a, b, c });
                                    }
                                }
                                else
                                {
                                    // ---------------------------
                                    // Triangle Strip 模式
                                    // ---------------------------
                                    for (int m = 2; m < indices.Length; m++)
                                    {
                                        ushort a, b, c;
                                        if (indices[m] == 0xFFFF) continue; // skip restart marker

                                        if (m % 2 == 0)
                                        {
                                            a = indices[m - 2];
                                            b = indices[m - 1];
                                            c = indices[m];
                                        }
                                        else
                                        {
                                            a = indices[m - 1];
                                            b = indices[m - 2];
                                            c = indices[m];
                                        }

                                        if (a != b && b != c && a != c && a != 0xFFFF && b != 0xFFFF && c != 0xFFFF)
                                            faces.Add(new int[] { a, b, c });
                                    }
                                }
                            }
                            else
                            {
                                //Console.WriteLine(PointZoneCountV);
                                //faces.Add(new int[] { 1, 2, 3, 4 });
                                faces.Add(new int[] { 1, 2, 4, 3 });
                            }

                            Console.WriteLine($"檢查點: {name} => \"{TypeName}\" 機關: \"{EventName}\" 退化: {PointZoneCountF} => {degenerateRatio} id: {id} Value: {count1} Pos: {f.BaseStream.Position}");
                            var count3 = f.ReadInt32();
                            var TrackLinePoints = new List<float[]> { };
                            for (int m = 0; m < count3; m++)
                            {
                                //00 40 83 44 00 A0 8C 44 00 00 70 43 00 00 80 3F 28 19 C9 36 A2 90 4A B6 A2 90 4A 36 45 51 11 2D 00 00 80 3F
                                //F1 20 A3 43 00 01 16 43 F6 28 51 42 2B 51 64 3F 78 94 E7 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F
                                //13 E0 A3 43 E4 C2 16 43 F6 28 51 42 2A 4E 64 3F 52 A0 E7 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F
                                //f.ReadBytes(0x24); 
                                var LineX = f.ReadSingle();
                                var LineY = f.ReadSingle();
                                var LineZ = f.ReadSingle();
                                TrackLinePoints.Add(new float[] { LineX, LineY, LineZ });

                                Vector3 bx = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                                Vector3 by = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                                Vector3 bz = Vector3.Cross(bx, by);
                                // 旋轉矩陣元素
                                double r11 = bx.X, r12 = by.X, r13 = bz.X;
                                double r21 = bx.Y, r22 = by.Y, r23 = bz.Y;
                                double r31 = bx.Z, r32 = by.Z, r33 = bz.Z;

                                // 提取 Euler 角 ZXY
                                double yaw = Math.Atan2(r21, r11) * 180.0 / Math.PI;
                                double pitch = Math.Asin(-r31) * 180.0 / Math.PI;
                                double roll = Math.Atan2(r32, r33) * 180.0 / Math.PI;

                                Console.WriteLine($"Track Line Point:{m}: x:{LineX} y:{LineY} z:{LineZ} Yaw:{yaw:F5}° Pitch:{pitch:F5}° Roll:{roll:F5}°");
                            }
                            //檢查點模型
                            obj.Name = $"{name}_CheckPoint_{TypeName}";
                            if (EventName != "") obj.Name += $"_{EventName}";
                            obj.Vertices = vertices;
                            obj.Indices = faces;
                            obj.Properties.Add("TextureName", "elf_water06"); //手動選個材質方便看
                            objs.Add(obj);

                            //Track路線模型
                            PartObj lineObj = new PartObj();
                            // 添加所有頂點
                            foreach (var p in TrackLinePoints)
                                lineObj.Vertices.Add(new float[] { p[0], p[1], p[2] });

                            lineObj.Name = $"{name}_CheckPoint_{TypeName}_TrackLine";
                            if (EventName != "") lineObj.Name += $"_{EventName}";
                            objs.Add(lineObj);
                        }

                    }
                    //AA 47 CF 02 A8 0A ToDummy
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xCF && flag[3] == 0x02 && flag[4] == 0xA8 && flag[5] == 0x0A)
                    {
                        //Console.WriteLine($"ToDummy: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //start
                        var obj = new PartObj();

                        if (f.ReadBoolean())
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 F9 FF FF 3F FE 3F E8 BA 00 00 00 00 FE 3F E8 3A F9 FF FF 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 21 EE 98 44 53 B6 32 44 62 95 49 42 00 00 80 3F 00 00 80 3F 00 00 80 3F
                                var node = ParseProperty(f);
                                Console.WriteLine("ToDummy: \r\n" + PrintPropertyTree(node));
                                obj.Properties.Add("ToDummy", PrintPropertyTree(node));
                            }
                        }

                        //F9 FF FF 3F FE 3F E8 BA 00 00 00 00 FE 3F E8 3A F9 FF FF 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 21 EE 98 44 53 B6 32 44 62 95 49 42 00 00 80 3F 00 00 80 3F 00 00 80 3F
                        //10 FC FF BF B6 96 B3 3C 00 00 00 00 B6 96 B3 BC 10 FC FF BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 2E D0 05 44 45 63 1F 44 CE 85 F9 41 00 00 80 3F 00 00 80 3F 00 00 80 3F
                        //0A B2 1C 3D 07 D0 7F BF 00 00 00 00 07 D0 7F 3F 0A B2 1C 3D 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 46 F3 94 44 D0 8C CF 44 D5 0A FA 41 00 00 80 3F 00 00 80 3F 00 00 80 3F

                        obj.Name = name;
                        Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                        obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                        obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                        //objs.Add(obj);
                        Console.WriteLine($"ToDummy: {obj.Name}");
                        Console.WriteLine($"Coordinates: X={obj.Coord[0]}, Y={obj.Coord[1]}, Z={obj.Coord[2]}");
                        Console.WriteLine($"Scales: X={obj.Scale[0]}, Y={obj.Scale[1]}, Z={obj.Scale[2]}");
                        Console.WriteLine();

                    }
                    //AA 47 4C 04 53 19 TrackObject
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x4C && flag[3] == 0x04 && flag[4] == 0x53 && flag[5] == 0x19)
                    {
                        //Console.WriteLine($"TrackObject: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //track

                        if (f.ReadBoolean())
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                var PropertyList = ParseProperty(f);
                                Console.WriteLine("TrackObject: \r\n" + PrintPropertyTree(PropertyList));
                            }
                        }
                    }
                    //AA 47 D1 03 B6 14 ToItemCube
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xD1 && flag[3] == 0x03 && flag[4] == 0xB6 && flag[5] == 0x14)
                    {
                        //Console.WriteLine($"ToItemCube: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ic57
                        var obj = new PartObj();

                        if (f.ReadBoolean())
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                var node = ParseProperty(f);
                                Console.WriteLine("ToItemCube: \r\n" + PrintPropertyTree(node));
                                obj.Properties.Add("ToItemCube", PrintPropertyTree(node));
                            }
                        }

                        obj.Name = name;
                        Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                        obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                        obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                        int ItemIndex = f.ReadInt32();
                        obj.Properties.Add("ItemIndex", ItemIndex.ToString());

                        //objs.Add(obj);
                        Console.WriteLine($"ToItemCube: {obj.Name} ItemIndex: {ItemIndex}");
                        Console.WriteLine($"Coordinates: X={obj.Coord[0]}, Y={obj.Coord[1]}, Z={obj.Coord[2]}");
                        Console.WriteLine($"Scales: X={obj.Scale[0]}, Y={obj.Scale[1]}, Z={obj.Scale[2]}");
                        Console.WriteLine();
                    }
                    //AA 47 E0 05 61 2E ToMovableObject
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xE0 && flag[3] == 0x05 && flag[4] == 0x61 && flag[5] == 0x2E)
                    {
                        //Console.WriteLine($"ToMovableObject: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //mo_enemy11
                        var obj = new PartObj();

                        if (f.ReadBoolean())
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                var node = ParseProperty(f);
                                Console.WriteLine("ToMovableObject: \r\n" + PrintPropertyTree(node));
                                obj.Properties.Add("ToMovableObject", PrintPropertyTree(node));
                            }
                        }

                        obj.Name = name;
                        Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                        obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                        obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                        //objs.Add(obj);
                        Console.WriteLine($"ToMovableObject: {obj.Name}");
                        Console.WriteLine($"Coordinates: X={obj.Coord[0]}, Y={obj.Coord[1]}, Z={obj.Coord[2]}");
                        Console.WriteLine($"Scales: X={obj.Scale[0]}, Y={obj.Scale[1]}, Z={obj.Scale[2]}");
                        Console.WriteLine();

                    }
                    //AA 47 90 04 F8 1C ToBlackPlane
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x90 && flag[3] == 0x04 && flag[4] == 0xF8 && flag[5] == 0x1C)
                    {
                        Console.WriteLine($"ToBlackPlane: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                        var obj = new PartObj();

                        if (f.ReadBoolean())
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                var node = ParseProperty(f);
                                Console.WriteLine("ToBlackPlane: \r\n" + PrintPropertyTree(node));
                                obj.Properties.Add("ToBlackPlane", PrintPropertyTree(node));
                            }
                        }

                        obj.Name = name;
                        Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                        obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                        obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                        f.ReadBoolean();
                        f.ReadBoolean();
                        f.ReadBoolean();
                        f.ReadBoolean();

                        //objs.Add(obj);
                        Console.WriteLine($"ToBlackPlane: {obj.Name}");
                        Console.WriteLine($"Coordinates: X={obj.Coord[0]}, Y={obj.Coord[1]}, Z={obj.Coord[2]}");
                        Console.WriteLine($"Scales: X={obj.Scale[0]}, Y={obj.Scale[1]}, Z={obj.Scale[2]}");
                        Console.WriteLine();

                    }
                    //AA 47 B3 02 8E 0A  ToLucci
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xB3 && flag[3] == 0x02 && flag[4] == 0x8E && flag[5] == 0x0A)
                    {
                        Console.WriteLine($"ToLucci: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //lc1110
                        var obj = new PartObj();

                        if (f.ReadBoolean())
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                var node = ParseProperty(f);
                                Console.WriteLine("ToLucci: \r\n" + PrintPropertyTree(node));
                                obj.Properties.Add("ToLucci", PrintPropertyTree(node));
                            }
                        }

                        obj.Name = name;
                        Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                        obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                        obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                        int index = f.ReadInt32();

                        //objs.Add(obj);
                        Console.WriteLine($"ToLucci: {obj.Name} Index: {index}");
                        Console.WriteLine($"Coordinates: X={obj.Coord[0]}, Y={obj.Coord[1]}, Z={obj.Coord[2]}");
                        Console.WriteLine($"Scales: X={obj.Scale[0]}, Y={obj.Scale[1]}, Z={obj.Scale[2]}");
                        Console.WriteLine();

                    }
                    // AA 47 46 04 2A 19 ReToonRigid
                    else if(flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
                    {
                        Console.WriteLine($"ReToonRigid: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        objs.Add(ReadMesh(f, false));
                    }
                    // AA 47 23 05 33 23 ReToonSkinned
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
                    {
                        Console.WriteLine($"ReToonSkinned: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        var obj = new PartObj();
                        obj.Child.Add(ReadMesh(f, false));
                    }
                    else
                    {
                        // 未知对象类型，输出警告信息
                        Console.WriteLine($"Track未知对象类型: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        break;
                    }
                }
            }
        }
        // 读取dummy对象 - 兼容Kart和Character格式
        public static PartObj ReadDummy(BinaryReader f, bool isCharacterFormat = false)
        {
            PartObj obj = new PartObj();
            var pos = f.BaseStream.Position;
            short id = f.ReadInt16();
            obj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            var IsGroup = true;

            var numberOfChild = f.ReadInt16(); //01 00
            var unknow = f.ReadInt16(); //98 00
            Console.Write($"Relement: {obj.Name} Child: {numberOfChild} id: {id}");
            for (int z = 0; z < numberOfChild; z++)
            {
                byte[] flag = f.ReadBytes(6);
                // AA 47 46 04 2A 19 ReToonRigid
                if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
                {
                    Console.WriteLine(" Type: ReToonRigid");
                    obj.Child.Add(ReadMesh(f, false));
                }
                // AA 47 23 05 33 23 ReToonSkinned
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
                {
                    Console.WriteLine(" Type: ReToonSkinned");
                    obj.Child.Add(ReadMesh(f, true, isCharacterFormat));
                }
                // AA 47 3C 03 07 0E Relement
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E) //dummy
                {
                    Console.WriteLine(" Type: Relement");
                    obj.Child.Add(ReadDummy(f, isCharacterFormat));
                }
                //AA 47 00 03 F2 0C ReCamera
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x00 && flag[3] == 0x03 && flag[4] == 0xF2 && flag[5] == 0x0C)
                {
                    PartObj camera = new PartObj();
                    id = f.ReadInt16();
                    string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                    Console.WriteLine($" Type: ReCamera: {name} id: {id} Pos: {f.BaseStream.Position}");
                    f.ReadBytes(0x4); // 跳过4字节
                    Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    camera.Name = name;
                    camera.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                    camera.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                    camera.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                    camera.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                    camera.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                    //00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                    f.ReadBytes(0x21);
                    f.ReadBytes(0x4); //01 00 00 00
                    //00 00 00 00 00 00 00 00 00 00 03 00 34 42 00 00 00 80 3F 00 00 00 7A 44 00
                    //00 00 00 00 00 00 00 00 00 00 54 6A 8B 42 00 00 00 80 3F 00 00 00 7A 44 00
                    //f.ReadBytes(0x19);
                    var unknowf1 = f.ReadSingle();
                    f.ReadBoolean();
                    var unknowf2 = f.ReadSingle();
                    f.ReadBoolean();
                    var unknowf3 = f.ReadSingle();
                    f.ReadBoolean();
                    var unknowf4 = f.ReadSingle();
                    f.ReadBoolean();
                    var unknowf5 = f.ReadSingle();
                    f.ReadBoolean();
                }
                //AA 47 F8 03 FC 14 ReTriStrip
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xF8 && flag[3] == 0x03 && flag[4] == 0xFC && flag[5] == 0x14)
                {
                    Console.WriteLine(" Type: ReTriStrip");
                    obj.Child.Add(ReadTrackMesh(f, true));
                }
                //AA 47 82 03 D4 10 ReTriList
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x82 && flag[3] == 0x03 && flag[4] == 0xD4 && flag[5] == 0x10)
                {
                    Console.WriteLine(" Type: ReTriList");
                    var GeomObj = ReadTrackMesh(f);
                    if (GeomObj.Name == "")
                    {
                        IsGroup = false;
                    }
                    obj.Child.Add(GeomObj);
                }
                //AA 47 42 04 9F 18 ReBillboard
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x42 && flag[3] == 0x04 && flag[4] == 0x9F && flag[5] == 0x18)
                {
                    Console.WriteLine(" Type: ReBillboard");
                    obj.Child.Add(ReadDummy(f));
                    f.ReadInt32(); // 04 00 00 00 廣告牌數量??
                }
                //AA 47 02 04 A2 15 airrider
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x02 && flag[3] == 0x04 && flag[4] == 0xA2 && flag[5] == 0x15)
                {
                    Console.WriteLine(" Type: airrider unknow?");
                    id = f.ReadInt16();
                    f.ReadBytes(0xAE);
                }
                else
                {
                    // 未知对象类型，输出警告信息
                    Console.WriteLine($"未知对象类型Dummy: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                    return obj;
                }
            }

            if (isCharacterFormat)
            {
                // Character格式的坐标和变换处理
                f.ReadBytes(0x20); // 跳过32字节
                f.ReadBytes(4); // 跳过4字节

                float z = f.ReadSingle();
                float y = f.ReadSingle() * -1; // Y is inverted
                float x = 0; // X is always 0
                f.ReadBytes(4); // 跳过4字节
                obj.Coord = new float[] { x, y, z };
                obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                f.ReadBytes(0x2E); // 跳过46字节
            }
            else
            {
                // Kart格式的坐标和变换处理（原有逻辑）
                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                //解析類型
                if (IsGroup)
                {
                    Console.WriteLine($"開始解析{obj.Name}屬性 Pos: {f.BaseStream.Position}");
                    f.ReadBytes(0x21);
                    f.ReadByte();//01

                    if (f.ReadBoolean())//0
                    {
                        //AA 47 67 05 0D 25 VisTontroller 控制物件顯示/隱藏、遮擋、事件觸發可視化
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 2A 04 00 00
                        f.ReadBytes(0x20);

                        //AA 27 / BB 27
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                            //03 00 00 00 05 00 00 00 00 00 00 00 01 4D 01 00 00 01 9A 02 00 00 00 E8 03 00 00 00 2A 04 00 00 01
                            //03 00 00 00 01 00 00 00 00 00 00 00 01
                            f.ReadInt32();//03 00 00 00
                            int count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                f.ReadInt32();//E8 03 00 00
                                f.ReadBoolean();//00 / 01
                            }

                        }
                        Console.WriteLine($"VisTontroller: {obj.Name} id: {id} Value: {BitConverter.ToString(check)} Pos: {f.BaseStream.Position}");
                    }

                    bool is1 = f.ReadBoolean();
                    if (is1) //1
                    {
                        //AA 47 2A 05 4B 22 PRSTontroller 控制物件位置、旋轉、縮放（動畫）
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 D0 07 00 00
                        //00 00 00 00 00 00 00 00 00 00 00 00 2D 30 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00
                        byte[] value = f.ReadBytes(0x20);
                        Console.WriteLine($"PRSTontrollerHeader: {obj.Name} id: {id} Value: {BitConverter.ToString(value).Replace("-", " ")} Pos: {f.BaseStream.Position}");
                    }
                    bool is2 = f.ReadBoolean();
                    if (is2) //2
                    {
                        f.ReadBytes(0x2);//AA 27
                        id = f.ReadInt16();
                        //01 00 00 00 03 00 00 00 00 00 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41 E8 03 00 00 13 72 94 43 02 91 A4 42 41 FF BA 41 D0 07 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41 00 00 00 00 00 00 D0 07 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                        //01 00 00 00 02 00 00 00 00 00 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41 09 1A 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41
                        var type = f.ReadInt32();//01 00 00 00 / 00 00 00 00
                        var count = f.ReadInt32();
                        switch (type)
                        {
                            case 1:
                                for (int i = 0; i < count; i++)
                                {
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    Console.WriteLine($"PRSTontrollerPosition: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                }
                                break;
                            case 0:
                                for (int i = 0; i < count; i++)
                                {
                                    //00 00 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //9A 02 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                    //35 05 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //f.ReadBytes(0x28);
                                    Console.WriteLine($"PRSTontrollerPosition2: {obj.Name} Id: {id} Value: {BitConverter.ToString(f.ReadBytes(0x28)).Replace("-", " ")} Pos: {f.BaseStream.Position}");
                                }
                                break;
                            default:
                                Console.WriteLine("!!! case error!!");
                                break;
                        }
                        
                        //Console.WriteLine($"PRSTontroller2.1: {obj.Name} Id: {id} Value: {count} Switch: {type} Pos: {f.BaseStream.Position}");
                    }

                    // 7個bool?
                    bool is3 = f.ReadBoolean();
                    if (is3) //3
                    {
                        f.ReadBytes(0x2);//AA 27
                        id = f.ReadInt16();
                        //04 00 00 00 02 00 00 00 00 00 00 00 08 00 00 00 3D 00 00 00 47 00 00 00 FF FF FF FF 00 00 00 00 04 00 00 00 00 00 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 0A 1A 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 15 34 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 2A 68 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 00 00 00 00 04 00 00 00 00 00 00 00 FE FF 7F 33 00 00 00 00 00 00 00 00 0A 1A 00 00 FE FF 7F 33 00 00 00 80 2D E5 90 B4 15 34 00 00 B8 C5 61 B4 2D E5 90 B4 00 00 00 00 2A 68 00 00 B8 C5 61 B4 00 00 00 80 00 00 00 00 00 00 00 00 04 00 00 00 00 00 00 00 4A 7B FB 40 00 00 00 80 59 09 C9 3F 0A 1A 00 00 9E DF 16 41 59 09 C9 3F 08 13 C9 3F 15 34 00 00 98 01 30 41 08 13 C9 3F 44 0E 49 40 2A 68 00 00 90 45 62 41 44 0E 49 40 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00 00 2A 68 00 00 00 00 00 00 00 00 00 00 00 00
                        //04 00 00 00 02 00 00 00 00 00 00 00 3F 00 00 00 00 00 00 00 4E 00 6F 00 64 00 65 00 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 6C 09 C9 40 0A 1A 00 00 DA 0F C9 40 6C 09 C9 40 00 00 00 80 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00 0A 1A 00 00 00 00 00 00 00 00 00 80 00 00 00 00 00 00 00 00 02 00 00 00 00 00 00 00 A1 A5 4E 40 00 00 00 80 00 00 00 00 0A 1A 00 00 A1 A5 4E 40 00 00 00 80 00 00 00 00
                        //04 00 00 00 02 00 00 00 00 00 00 00 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 00 00 00 00
                        //01 00 00 00 D1 00 00 00 00 00 00 00 2E E5 71 3F 63 69 05 3D A6 28 CB 3D 67 D9 9E BE 21 00 00 00
                        int type = f.ReadInt32();
                        byte[] temp = new byte[] { };
                        switch (type)
                        {
                            case 4:
                                {
                                    f.ReadBytes(0x8); //02 00 00 00 00 00 00 00
                                    string word = Encoding.Unicode.GetString(f.ReadBytes(0x10)).Replace("\0", "");
                                    f.ReadBytes(0x4);// 00 00 00 00
                                    var count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        var frame = f.ReadInt32();
                                        var x = f.ReadSingle();
                                        var y = f.ReadSingle();
                                        var z = f.ReadSingle();

                                        // 弧度轉角度（可能部分軸不動，所以單軸顯示）
                                        var degX = x * (180f / Math.PI);
                                        var degY = y * (180f / Math.PI);
                                        var degZ = z * (180f / Math.PI);

                                        Console.WriteLine(
                                            $"PRSTontrollerRotation: {obj.Name,-10} Id: {id,-3} " +
                                            $"Frame: {frame,-6} " +
                                            $"X:{x,10:F6}({degX,6:F2}°) " +
                                            $"Y:{y,10:F6}({degY,6:F2}°) " +
                                            $"Z:{z,10:F6}({degZ,6:F2}°) " +
                                            $"Pos:{f.BaseStream.Position}");
                                    }
                                    f.ReadBytes(0x4);// 00 00 00 00
                                    count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        var frame = f.ReadInt32();
                                        var x = f.ReadSingle();
                                        var y = f.ReadSingle();
                                        var z = f.ReadSingle();
                                        Console.WriteLine($"PRSTontrollerUnknow:   {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                    }
                                    f.ReadBytes(0x4);// 00 00 00 00
                                    count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        var frame = f.ReadInt32();
                                        var x = f.ReadSingle();
                                        var y = f.ReadSingle();
                                        var z = f.ReadSingle();
                                        //控制局部自旋角度（螺旋槳、輪子）
                                        Console.WriteLine($"PRSTontrollerAngle:    {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                    }
                                    break;
                                }
                            case 1:
                                {
                                    var count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        var frame = f.ReadInt32();
                                        var x = f.ReadSingle();
                                        var y = f.ReadSingle();
                                        var z = f.ReadSingle();
                                        var w = f.ReadSingle();
                                        Console.WriteLine($"PRSTontroller3.1.1: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} ?:{w,10:F6} Pos: {f.BaseStream.Position}");
                                    }
                                    break;
                                }
                            default:
                                Console.WriteLine("!!!組參數?: case error!");
                                break;
                        }

                    }

                    if (f.ReadBoolean()) //4
                    {
                        f.ReadBytes(0x2);//AA 27
                        id = f.ReadInt16();
                        var type = f.ReadInt32();// 00 00 00 00
                        var count = f.ReadInt32();
                        switch (type)
                        {
                            case 1:
                                for (int i = 0; i < count; i++)
                                {
                                    //00 00 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41
                                    //00 00 00 00 CC A0 D3 C2 25 99 5F C2 80 1C 5A 40
                                    //D0 07 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41
                                    //00 00 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41
                                    //09 1A 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41
                                    f.ReadBytes(0x10);
                                }
                                break;
                            case 0:
                                for (int i = 0; i < count; i++)
                                {
                                    //00 00 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //9A 02 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                    //35 05 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    f.ReadBytes(0x28);
                                }
                                break;
                            default:
                                Console.WriteLine("!!! case error!!");
                                break;
                        }
                        Console.WriteLine($"組參數4.1: {obj.Name} Id: {id} Value: {count} Pos: {f.BaseStream.Position}");
                    }

                    //if (is3)
                    if (is1)
                    {
                        //00 00 00 00 00 00 00 00 00 00 00 00 35 05 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                        //00 00 00 00 9C 47 00 00 00 00 00 00 9C 47 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                        //00 00 00 00 09 1A 00 00 00 00 00 00 0A 1A 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                        //DC 02 00 00 00 00 00 00 DD 02 00 00 00 00 00 00 DD 02 00 00 00 00 00 00
                        //00 00 00 00 40 03 00 00 00 00 00 00 41 03 00 00 00 00 00 00 41 03 00 00
                        //00 00 00 00 40 03 00 00 00 00 00 00 41 03 00 00 00 00 00 00 41 03 00 00 00 00 00
                        //00 00 00 00 21 16 00 00 00 00 00 00 22 16 00 00 00 00 00 00 00 00 00 00 00 00 00
                        //00 00 00 00 04 0D 00 00 00 00 00 00 05 0D 00 00 00 00 00 00 05 0D 00 00 00 00 00
                        //00 00 00 00 A0 0F 00 00 00 00 00 00 A0 0F 00 00 00 00 00 00 A0 0F 00 00 00 00 00
                        //00 00 00 00 19 41 00 00 00 00 00 00 1A 41 00 00 00 00 00 00 1A 41 00 00 00 00 00
                        //00 00 00 00 00 00 00 00 00 00 00 00 81 22 00 00 00 00 00 00 00 00 00 00 00 00 00
                        f.ReadBytes(0x1B); //unknow
                        Console.WriteLine($"組參數0x1B: {obj.Name} Id: {id} Value: {null} Pos: {f.BaseStream.Position}");
                    }


                    //00 00 00 00 00 00 00 00 00 00 00 00 2A 68 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                    //00 00 00 00 09 1A 00 00 00 00 00 00 0A 1A 00 00 00 00 00 00 0A 1A 00 00 00 00 00 00 00 00 00 00 00 00
                    //f.ReadBytes(0x7);
                    if (f.ReadBoolean()) //5
                    {

                    }
                    if (f.ReadBoolean()) //6
                    {

                    }
                    if (f.ReadBoolean()) //7
                    {

                    }
                    if (f.ReadBoolean()) //8
                    {

                    }
                    if (f.ReadBoolean()) //9
                    {

                    }
                    if (f.ReadBoolean()) //10
                    {
                        //AA 47 DC 04 E9 1D ZBufProperty
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //04 00 00 00 00
                        //04 00 00 00 01
                        var unknow1 = f.ReadInt32();
                        var unknow2 = f.ReadBoolean();
                        Console.WriteLine($"ZBufProperty10: {obj.Name} Id: {id} Value: {unknow1} Is?: {unknow2} Pos: {f.BaseStream.Position}");
                    }
                    if (f.ReadBoolean()) //11
                    {
                        //AA 27 / BB 27
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                            //01 00 00 00
                            var unknow1 = f.ReadInt32();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                            var PropertyList = ParseProperty(f);
                            Console.WriteLine($"{obj.Name} Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        }
                        else
                        {
                            Console.WriteLine($"!!!Error PropertyList: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                    }
                    
                }
                else
                {
                    short MeshId = 0;
                    f.ReadBytes(0x21);
                    var unknow1 = f.ReadInt16();
                    if (f.ReadBoolean()) // 1
                    {
                        Console.WriteLine("DEBUG_1");
                    }
                    if (f.ReadBoolean()) // 2
                    {
                        Console.WriteLine("DEBUG_2");
                    }
                    //後面可能有13個bool

                    if (f.ReadBoolean()) // 3 AlphaProperty
                    {
                        //01 05 00 00 00 06 00 00 00 00 05 00 00 00 00 空氣墻全透明 橙色 / 海浪
                        //00 05 00 00 00 06 00 00 00 01 05 00 00 00 7F 濺起的水花 / 方向圓形路牌 / 柵欄
                        //00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F 旗子背景透明 / 通用數量多
                        byte[] type = f.ReadBytes(0x2);
                        if (type[0] == 0xBB && type[1] == 0x47)
                        {
                            id = f.ReadInt16();
                        }
                        else if (type[0] == 0xAA && type[1] == 0x47)
                        {
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();
                            bool UseBlend = f.ReadBoolean(); //是否啟用混合（透明物體）
                            int SourceColorFactor = f.ReadInt32(); //源顏色因子
                            int DestinationColorFactor = f.ReadInt32(); //目標顏色因子
                            bool UseAlpha = f.ReadBoolean(); //啟用透明
                            int AlphaFunction = f.ReadInt32(); //透明度測試函數
                            byte AlphaRef = f.ReadByte(); //透明度
                            Console.WriteLine($"AlphaProperty: UseBlend: {UseBlend} SourceColorFactor: {SourceColorFactor} DestinationColorFactor: {DestinationColorFactor} UseAlpha: {UseAlpha} AlphaFunction: {AlphaFunction} AlphaRef: {AlphaRef}");
                        }
                        Console.WriteLine($"AlphaProperty: {obj.Name} id: {id} Pos: {f.BaseStream.Position}");
                    }
                    if (f.ReadBoolean()) // 4 BackFaceProperty
                    {
                        //AA 47 45 06 39 32 83 00 01 00 00 00
                        byte[] type = f.ReadBytes(0x2);
                        if (type[0] == 0xBB && type[1] == 0x47)
                        {
                            f.ReadInt16();
                        }
                        else if (type[0] == 0xAA && type[1] == 0x47)
                        {
                            //AA 47 45 06 39 32
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();
                            //D3D12_CULL_MODE  1 = 繪製所有面 2 = 只繪製背面 3 = 只繪製正面
                            int value = f.ReadInt32();
                            Console.WriteLine($"BackFaceProperty: {obj.Name} id: {id} Pos: {f.BaseStream.Position} D3D12_CULL_MODE: {value}");
                        }
                    }
                    if (f.ReadBoolean()) // 5
                    {
                        //FogProperty
                        Console.WriteLine("DEBUG_3");
                    }
                    if (f.ReadBoolean()) // 6
                    {
                        //AA 47 92 04 56 1A MtlProperty
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00
                        //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00 00

                        Console.WriteLine($"MtlProperty: {obj.Name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x1C))}");
                    }

                    if (f.ReadBoolean()) // 7 材質相關 TexProperty
                    {
                        byte[] type = f.ReadBytes(0x2);
                        if (type[0] == 0xBB && type[1] == 0x47)
                        {
                            //f.ReadBytes(0x1A);
                            id = f.ReadInt16(); //材質模塊複用id
                                                //obj.Properties.Add("TextureName", TextureList[id]);//給BB 47 材質複用
                                                //先尋找模板id 再通過該模板獲取材質
                            if (TextureList.TryGetValue(id, out string textureName))
                            {
                                obj.Properties.Add("TextureName", textureName);
                            }
                            Console.WriteLine($"Copy Texture Id: {id} Value: {BitConverter.ToString(f.ReadBytes(0x8))}");
                            goto CheckDataEndCode; //直接解析結束
                        }
                        else if (type[0] == 0xAA && type[1] == 0x47)
                        {
                            //AA 47 96 04 79 1A 7F 03 01 00 00 00 01 BB 27 C8 00 01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();

                            Console.WriteLine($"Name3: {obj.Name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x4))}");

                            //有5個bool 並且到00 00 80 3F 結束
                            if (f.ReadBoolean()) //7.0
                            {
                                //AA 27
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    obj.Properties.Add("TextureName", TextureList[MeshId]);//給BB 27 材質複用
                                                                                           //給BB 47 材質複用
                                    if (!TextureList.ContainsKey(id) && TextureList.TryGetValue(MeshId, out string textureName))
                                    {
                                        TextureList.Add(id, textureName);
                                    }
                                    Console.WriteLine($"Copy Texture Id: {id}");
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    var TextureName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ad_ballon
                                    obj.Properties.Add("TextureName", TextureName);
                                    obj.Properties.Add("TextureID", MeshId.ToString());//給BB 27 材質複用
                                    TextureList[MeshId] = TextureName;//給BB 27 材質複用
                                    TextureList[id] = TextureName;//給BB 47 材質複用

                                    Console.WriteLine($"TextureName: {TextureName} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} Value: {null}");

                                }
                                //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 00 00 00 00 00 00 00 80 3F
                                //03 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                                //01 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 01 AA 47 2B 06 FF 2F 01 01
                                byte[] MeshValue = f.ReadBytes(0x18);
                                Console.WriteLine($"TexProperty1: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(MeshValue)}");

                            }
                            if (f.ReadBoolean()) //7.1
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                //00 00 00 00 84 1B 2A 4B 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00
                                f.ReadBytes(0x20);
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3:
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                f.ReadBytes(0x8);
                                            }
                                            break;
                                        case 0:
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                f.ReadBytes(0x10);
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TexProperty2: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                            }
                            if (f.ReadBoolean()) //7.2
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                f.ReadBytes(0x20);
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3:
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                f.ReadBytes(0x8);
                                            }
                                            break;
                                        case 0:
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                f.ReadBytes(0x10);
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                else if (type[0] == 0xAA && type[1] == 0x47)
                                {
                                    //AA 47 2B 06 FF 2F FloatTontroller
                                    f.ReadBytes(0x4);
                                    MeshId = f.ReadInt16();

                                    Console.WriteLine($"error1");

                                }
                                Console.WriteLine($"TexProperty3: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                            }
                            if (f.ReadBoolean()) //7.3
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                f.ReadBytes(0x20);
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3:
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                f.ReadBytes(0x8);
                                            }
                                            break;
                                        case 0:
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                f.ReadBytes(0x10);
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TexProperty4: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                            }
                            if (f.ReadBoolean()) //7.4
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                f.ReadBytes(0x20);
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3:
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                f.ReadBytes(0x8);
                                            }
                                            break;
                                        case 0:
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                f.ReadBytes(0x10);
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TexProperty5: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");

                            }
                            if (f.ReadBoolean()) //7.5
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                f.ReadBytes(0x20);
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    MeshId = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3:
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                f.ReadBytes(0x8);
                                            }
                                            break;
                                        case 0:
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                f.ReadBytes(0x10);
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TexProperty6: {obj.Name} Id: {id} MeshId: {MeshId} Value: {null}");
                            }
                            //00 00 80 3F /00 00 00 3F結尾 / 00 00 00 00??
                            //type = f.ReadBytes(0x4);
                            //if (type[0] == 0x0 && type[1] == 0x0 && type[3] == 0x3F)
                            //{

                            //}
                            //else if (type[0] == 0x0 && type[1] == 0x0 && type[2] == 0x0 && type[3] == 0x0)
                            //{
                            //    //type = f.ReadBytes(0x3);
                            //    //if (type[0] == 0x1 && type[1] == 0xAA && type[2] == 0x47)
                            //    //{

                            //    //}
                            //    Console.WriteLine($"   00 00 80 3F / 00 00 00 3F / 00 00 00 00????");
                            //}
                            //else
                            //{
                            //    Console.WriteLine($"bool error!! Pos:{f.BaseStream.Position}");
                            //}
                            var checkFloat = f.ReadSingle();
                            if (checkFloat > 1 || checkFloat < -1)
                            {
                                //不正常
                                Console.WriteLine($"  00 00 80 3F: {checkFloat}");
                            }
                            else
                            {
                                //正常
                                //Console.WriteLine($"  00 00 80 3F: {checkFloat}");
                            }
                        }

                        if (f.ReadBoolean()) // 8 FloatTontroller
                        {
                            //AA 47 2B 06 FF 2F 72 00 00 00 00 00 D8 10 00 7C 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 32 00
                            //AA 47 2B 06 FF 2F 18 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 AA 27 09 00
                            //AA 47 2B 06 FF 2F 64 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 BB 27 09 00
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            f.ReadBytes(0x20);
                            //Console.WriteLine($"MeshName8: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");

                            //AA 27 / BB 27
                            byte[] check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                //Console.WriteLine($"MeshName8.BB: {obj.Name} Id: {MeshId} Value: {null} Pos:{f.BaseStream.Position}");
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                f.ReadBytes(0x4);// 00 00 00 00 / 03 00 00 00
                                int count = f.ReadInt32();
                                for (int i = 0; i < count; i++)
                                {
                                    //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                    //29 07 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                    //F2 04 00 00 00 00 80 3F 00 00 00 00 00 00 00 00
                                    f.ReadBytes(0x10);
                                }
                                //Console.WriteLine($"MeshName8.AA: {obj.Name} Id: {MeshId} Value: {count} Pos:{f.BaseStream.Position}");
                            }

                            Console.WriteLine($"Dummy.FloatTontroller: {obj.Name} Id: {MeshId} Value: {BitConverter.ToString(check)} Pos:{f.BaseStream.Position}");

                        }
                        if (f.ReadBoolean()) //9
                        {
                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                var PropertyList = ParseProperty(f);
                                Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                            }
                            else
                            {
                                Console.WriteLine($"wtf3Name: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                            }
                        }
                        else
                        {
                            //基本確定結尾 8字節
                            //00 00 00 00 00 00 00 00
                            //00 00 00 00 00 00 FA 45
                            //f.ReadBytes(0x8);
                        }
                    }
                    //基本確定結尾 8字節
                    //00 00 00 00 00 00 00 00
                    //00 00 00 00 00 00 FA 45
                    if (f.ReadBoolean())
                    {
                        //AA 47 05 05 9C 1F ToonProperty?
                        Console.WriteLine("DEBUG_5");
                    }
                    if (f.ReadBoolean())
                    {
                        //AA 47 / BB 47
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x47)
                        {
                            id = f.ReadInt16();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x47)
                        {
                            //AA 47 FC 04 4B 1F WireProperty
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();
                            f.ReadBytes(0x1);//00
                        }
                        Console.WriteLine($"WireProperty: {obj.Name} Id: {id} Pos: {f.BaseStream.Position}");
                    }
                    //f.ReadBytes(0x6);
                    if (f.ReadBoolean())
                    {
                        //AA 47 / BB 47
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x47)
                        {
                            id = f.ReadInt16();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x47)
                        {
                            //AA 47 DC 04 E9 1D ZBufProperty
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();
                            //f.ReadBytes(0x5);//04 00 00 00 00 00 00 00 00 00
                            f.ReadBytes(0x1);//04
                            Console.WriteLine($"ZBufProperty10: {obj.Name} Id: {id} Pos: {f.BaseStream.Position}");
                        }
                        else
                        {
                            Console.WriteLine($"wtf4Name: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                    }

                    //00 00 00 00 00
                    //00 00 00 7A 45
                    f.ReadBytes(0x5);

                //-----------------------------------------解析結束 已經到達AA 27
                //檢查一下
                CheckDataEndCode:
                    byte[] bytes = f.ReadBytes(0xE);
                    f.BaseStream.Seek(-0xE, SeekOrigin.Current);
                    if ((bytes[0] == 0xAA && bytes[1] == 0x47) || (bytes[0] == 0xBB && bytes[1] == 0x27))
                    {
                        Console.WriteLine($"-----Mesh 屬性解析正確 Pos: {f.BaseStream.Position}");
                    }
                    else if (bytes[4] == 0xAA && bytes[5] == 0x47)
                    {
                        Console.WriteLine($"-----Mesh 偏移 0x4 Pos: {f.BaseStream.Position}");
                        f.ReadBytes(0x4);
                    }
                    else if (bytes[8] == 0xAA && bytes[9] == 0x47)
                    {
                        Console.WriteLine($"-----Mesh 偏移 X8 Pos: {f.BaseStream.Position}");
                        f.ReadBytes(0x8);
                    }
                    else if (bytes[2] == 0x80 && bytes[3] == 0x3F)
                    {
                        //sky應該返回到父級dummy 偷懶了
                        Console.WriteLine($"-----Sky 屬性解析正確 Pos: {f.BaseStream.Position}");
                    }
                    else
                    {
                        Console.WriteLine($"wtf: {string.Join(" ", bytes.Select(b => b.ToString("X2")))} Pos: {f.BaseStream.Position}");
                        Console.WriteLine();
                    }
                }
            }
            
            return obj;
        }
        
        public static PartObj ReadTrackMesh(BinaryReader f , bool isStrip = false)
        {
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            short MeshId = 0;
            string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            Console.WriteLine($"----Obj: {name} id: {id} Pos: {f.BaseStream.Position}");
            f.ReadBytes(0x4); // 跳过4字节
            Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            obj.Name = name;
            obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
            obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

            //是否嘗試手動解析 要命
            if (false)
            {
                f.ReadBytes(0x21);//00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                while (true)
                {
                    //自動跳過未知參數
                    byte[][] patterns = new byte[][]
                    {
                        new byte[] { 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0xAA, 0x27 }, // 标准对象标志 00 00 00 00 00 00 00 00 AA 27
                        new byte[] { 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0xBB, 0x27  },// 不含模型的例外?? 00 00 00 00 BB 27
                    };
                    bool MoveSeekTo = SeekToPattern(f, patterns);
                    if (!MoveSeekTo)
                    {
                        Console.WriteLine("MoveSeekTo Failed: ReadTrackMesh2");
                    }
                    else
                    {
                        f.BaseStream.Seek(-0x8, SeekOrigin.Current);
                        //00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 跳過匹配這個
                        byte[] bytes = f.ReadBytes(0x4);
                        if (bytes[0] == 0x0 && bytes[1] == 0x0 && bytes[2] == 0x80 && bytes[3] == 0x3F)
                        {
                            f.ReadBytes(0xD);//移動到這裡繼續匹配下一個
                            Console.WriteLine($"SeekToPattern: Pass:{f.BaseStream.Position}");
                        }
                        else
                        {
                            f.BaseStream.Seek(0xC, SeekOrigin.Current);
                            Console.WriteLine($"SeekToPattern: {f.BaseStream.Position}");
                            break;
                        }
                    }
                }

            }
            else
            {
                f.ReadBytes(0x21);
                var unknow1 = f.ReadInt16();
                if (f.ReadBoolean()) // 1
                {
                    Console.WriteLine("DEBUG_1");
                }
                if (f.ReadBoolean()) // 2
                {
                    Console.WriteLine("DEBUG_2");
                }
                //後面可能有13個bool

                if (f.ReadBoolean()) // 3 AlphaProperty
                {
                    //AA 47 4B 05 59 23 10 00 00 05 00 00 00 06 00 00 00 01 05 00 00 00 7F
                    //AA 47 4B 05 59 23 10 00 00 02 00 00 00 01 00 00 00 01 05 00 00 00 7F
                    //AA 47 4B 05 59 23 2D 00 00 05 00 00 00 06 00 00 00 01 05 00 00 00 82
                    //BB 47 64 08
                    byte[] type = f.ReadBytes(0x2);
                    if (type[0] == 0xBB && type[1] == 0x47)
                    {
                        id = f.ReadInt16();
                    }
                    else if (type[0] == 0xAA && type[1] == 0x47)
                    {
                        f.ReadBytes(0x4);
                        id = f.ReadInt16();
                        f.ReadBytes(0xF);
                    }
                    Console.WriteLine($"AlphaProperty: {name} id: {id} Pos: {f.BaseStream.Position} Value: 0xF");
                }
                if (f.ReadBoolean()) // 4 BackFaceProperty
                {
                    //AA 47 45 06 39 32 83 00 01 00 00 00
                    byte[] type = f.ReadBytes(0x2);
                    if (type[0] == 0xBB && type[1] == 0x47)
                    {
                        f.ReadInt16();
                    }
                    else if (type[0] == 0xAA && type[1] == 0x47)
                    {
                        //AA 47 45 06 39 32
                        f.ReadBytes(0x4);
                        id = f.ReadInt16();
                        Console.WriteLine($"BackFaceProperty: {name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x4))}");
                    }
                }
                if (f.ReadBoolean()) // 5
                {
                    //FogProperty?
                    Console.WriteLine("DEBUG_3");
                }
                if (f.ReadBoolean()) // 6
                {
                    //AA 47 92 04 56 1A MtlProperty
                    f.ReadBytes(0x6);
                    id = f.ReadInt16();
                    //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00
                    //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00 00
                    //02 00 00 00 00 00 00 FF 00 00 00 FF 00 00 00 FF 00 00 80 3F 00 FF FF FF FF 00 00 00

                    //f.ReadBytes(0x1C);
                    Console.WriteLine($"MtlProperty: {obj.Name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x1C))}");
                }
                
                if (f.ReadBoolean()) // 7 材質相關 TexProperty / ColorTontroller 
                {
                    byte[] type = f.ReadBytes(0x6);
                    if (type[0] == 0xBB && type[1] == 0x47)
                    {
                        f.BaseStream.Seek(-0x4, SeekOrigin.Current);
                        id = f.ReadInt16(); //材質模塊複用id
                        //obj.Properties.Add("TextureName", TextureList[id]);//給BB 47 材質複用
                        //先尋找模板id 再通過該模板獲取材質
                        if (TextureList.TryGetValue(id, out string textureName))
                        {
                            obj.Properties.Add("TextureName", textureName);
                        }
                        Console.WriteLine($"Copy Texture Id: {id} Value: {BitConverter.ToString(f.ReadBytes(0x8))}");
                        goto CheckDataEndCode; //直接解析結束
                    }
                    //AA 47 96 04 79 1A TexProperty
                    else if (type[0] == 0xAA && type[1] == 0x47 && type[2] == 0x96 && type[3] == 0x04 && type[4] == 0x79 && type[5] == 0x1A)
                    {
                        //AA 47 96 04 79 1A 7F 03 01 00 00 00 01 BB 27 C8 00 01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                        id = f.ReadInt16();

                        Console.WriteLine($"Name3: {name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x4))}");

                        //有5個bool 並且到00 00 80 3F 結束
                        if (f.ReadBoolean()) //7.0
                        {
                            //AA 27
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                obj.Properties.Add("TextureName", TextureList[MeshId]);//給BB 27 材質複用
                                //給BB 47 材質複用
                                if (!TextureList.ContainsKey(id) && TextureList.TryGetValue(MeshId, out string textureName))
                                {
                                    TextureList.Add(id, textureName);
                                }
                                Console.WriteLine($"Copy Texture Id: {id}");
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                var TextureName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ad_ballon
                                obj.Properties.Add("TextureName", TextureName);
                                obj.Properties.Add("TextureID", MeshId.ToString());//給BB 27 材質複用
                                TextureList[MeshId] = TextureName;//給BB 27 材質複用
                                TextureList[id] = TextureName;//給BB 47 材質複用

                                Console.WriteLine($"TextureName: {TextureName} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} Value: {null}");

                            }
                            //03 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 材質普通模式
                            //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 XYwrap模式
                            //03 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 打豎wrap模式
                            //01 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 打橫wrap模式
                            var uMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp
                            var vMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp
                            var filterMode = f.ReadInt32(); //猜的
                            var anisoLevel = f.ReadInt32();
                            var mipBias = f.ReadInt32();
                            var flags = f.ReadInt32();
                            string GetWrapMode(int mode) =>
                                mode == 1 ? "Wrap" :
                                mode == 2 ? "Mirror" :
                                mode == 3 ? "Clamp" :
                                mode == 4 ? "Border" :
                                mode == 5 ? "MirrorOnce" : $"Unknown({mode})";
                            Console.WriteLine($"MeshName1: {name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} U: {GetWrapMode(uMode)} V: {GetWrapMode(vMode)} ?: {filterMode}/{anisoLevel}/{mipBias}/{flags}");

                        }
                        if (f.ReadBoolean()) //7.1 
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName2: {name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                        }
                        if (f.ReadBoolean()) //7.2
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            else if (type[0] == 0xAA && type[1] == 0x47)
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x4);
                                MeshId = f.ReadInt16();

                                Console.WriteLine($"error1");

                            }
                            Console.WriteLine($"MeshName3: {name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                        }
                        if (f.ReadBoolean()) //7.3
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName4: {name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                        }
                        if (f.ReadBoolean()) //7.4
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName5: {name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");

                        }
                        if (f.ReadBoolean()) //7.5
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName6: {name} Id: {id} MeshId: {MeshId} Value: {null}");
                        }
                        //00 00 80 3F /00 00 00 3F結尾 / 00 00 00 00??
                        //type = f.ReadBytes(0x4);
                        //if (type[0] == 0x0 && type[1] == 0x0 && type[3] == 0x3F)
                        //{

                        //}
                        //else if (type[0] == 0x0 && type[1] == 0x0 && type[2] == 0x0 && type[3] == 0x0)
                        //{
                        //    //type = f.ReadBytes(0x3);
                        //    //if (type[0] == 0x1 && type[1] == 0xAA && type[2] == 0x47)
                        //    //{

                        //    //}
                        //    Console.WriteLine($"   00 00 80 3F / 00 00 00 3F / 00 00 00 00????");
                        //}
                        //else
                        //{
                        //    Console.WriteLine($"bool error!! Pos:{f.BaseStream.Position}");
                        //}
                        var checkFloat = f.ReadSingle();
                        if (checkFloat > 1 || checkFloat < -1)
                        {
                            //不正常
                            Console.WriteLine($"  00 00 80 3F: {checkFloat}");
                        }
                        else
                        {
                            //正常
                            //Console.WriteLine($"  00 00 80 3F: {checkFloat}");
                        }

                        if (f.ReadBoolean()) // 8 FloatTontroller
                        {
                            //AA 47 2B 06 FF 2F 72 00 00 00 00 00 D8 10 00 7C 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 32 00
                            //AA 47 2B 06 FF 2F 18 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 AA 27 09 00
                            //AA 47 2B 06 FF 2F 64 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 BB 27 09 00
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            f.ReadBytes(0x20);
                            Console.WriteLine($"MeshName8: {name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");

                            //AA 27 / BB 27
                            byte[] check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                Console.WriteLine($"MeshName8.BB: {name} Id: {MeshId} Value: {null} Pos:{f.BaseStream.Position}");
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                int count = 0;
                                switch (f.ReadInt32())// 00 00 00 00 / 03 00 00 
                                {
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //29 07 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //F2 04 00 00 00 00 80 3F 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    case 3:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //4D 01 00 00 00 00 00 00
                                            //6E 01 00 00 00 00 80 3F
                                            //90 01 00 00 00 00 00 00
                                            //20 03 00 00 00 00 00 00
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        break;

                                }
                                Console.WriteLine($"FloatTontroller.8: {name} Id: {MeshId} Value: {count} Pos:{f.BaseStream.Position}");
                            }


                        }
                    }
                    // AA 47 34 06 67 30 ColorTontroller
                    else if (type[0] == 0xAA && type[1] == 0x47 && type[2] == 0x34 && type[3] == 0x06 && type[4] == 0x67 && type[5] == 0x30)
                    {
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 1D 09 00 00
                        f.ReadBytes(0x20);

                        //AA 27 / BB 27
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                            switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }

                        }


                    }
                    if (f.ReadBoolean()) //9
                    {
                        //AA 27 / BB 27
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                            var PropertyList = ParseProperty(f);
                            Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        }
                        else
                        {
                            Console.WriteLine($"wtf3Name: {name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                    }
                }
                //基本確定結尾 8字節
                //00 00 00 00 00 00 00 00
                //00 00 00 00 00 00 FA 45

                if (f.ReadBoolean())
                {
                    //AA 47 05 05 9C 1F ToonProperty
                    f.ReadBytes(0x6);
                    id = f.ReadInt16();
                    //01 01 01 00 00 00 04 00 00 00 FF FF FF FF 00 00 80 3F 00 00 00 3C 02 00 00 00 00 00 00 00 00 00 00 FF 00 00 00 7F
                    f.ReadBoolean();
                    f.ReadBoolean();
                    f.ReadInt32();
                    f.ReadInt32();
                    f.ReadBytes(0x1C);
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"Debug5: {f.BaseStream.Position}");
                }
                //f.ReadBytes(0x6);
                if (f.ReadBoolean())
                {
                    //AA 47 / BB 47
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x47)
                    {
                        id = f.ReadInt16();
                    }
                    else if (check[0] == 0xAA && check[1] == 0x47)
                    {
                        //AA 47 DC 04 E9 1D ZBufProperty
                        f.ReadBytes(0x4);
                        id = f.ReadInt16();
                        f.ReadBytes(0x5);//04 00 00 00 00 00 00 00 00 00
                        Console.WriteLine($"ZBufProperty10: {obj.Name} Id: {id} Pos: {f.BaseStream.Position}");
                    }
                    else
                    {
                        Console.WriteLine($"wtf4Name: {name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                    }
                }
                //00 00 00 00 00
                //00 00 00 7A 45
                f.ReadBytes(0x5);

                //-----------------------------------------解析結束 已經到達AA 27 模型
                //檢查一下
                CheckDataEndCode:
                byte[] bytes = f.ReadBytes(0xE);
                f.BaseStream.Seek(-0xE, SeekOrigin.Current);
                if ((bytes[0] == 0xAA && bytes[1] == 0x27) || (bytes[0] == 0xBB && bytes[1] == 0x27))
                {
                    Console.WriteLine($"-----Mesh 屬性解析正確 Pos: {f.BaseStream.Position}");
                }
                else if (bytes[4] == 0xAA && bytes[5] == 0x27)
                {
                    Console.WriteLine($"-----Mesh 偏移 0x4 Pos: {f.BaseStream.Position}");
                    f.ReadBytes(0x4);
                }
                else if (bytes[8] == 0xAA && bytes[9] == 0x27)
                {
                    Console.WriteLine($"-----Mesh 偏移 X8 Pos: {f.BaseStream.Position}");
                    f.ReadBytes(0x8);
                }
                else
                {
                    Console.WriteLine($"wtf: {string.Join(" ", bytes.Select(b => b.ToString("X2")))} Pos: {f.BaseStream.Position}");
                    Console.WriteLine();
                }
            }

            

            //AA 27 01 00 到達模型開始位置
            var flag = f.ReadBytes(0x2);
            MeshId = f.ReadInt16();
            if (flag[0] == 0xBB && flag[1] == 0x27)
            {
                Console.WriteLine($"---MeshName: Obj MeshId:{MeshId} Copy Mesh!");
                obj.Vertices = ModelList[MeshId].Vertices;
                obj.Normals = ModelList[MeshId].Normals;
                obj.Uvs = ModelList[MeshId].Uvs;
                obj.Indices = ModelList[MeshId].Indices;
                return obj;
            }
            obj.Properties.Add("ModelID", MeshId.ToString());//給BB 27 材質複用


            // 移除未使用的变量声明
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

            var HasVertice = f.ReadBoolean();
            if (HasVertice)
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
            var HasNormals = f.ReadBoolean();
            if (HasNormals)
            {
                for (int i = 0; i < VertLen; i++)
                {
                    normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                }
            }

            long FFSeek = f.BaseStream.Position;//位置
            var IsUnknow = f.ReadBoolean(); // 00/01   01的话跟着 FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF
            int FFCount = 0;
            if (IsUnknow)
            {
                //br.ReadBytes(0xC * 2); // FF FF FF FF FF FF FF FF FF FF FF FF 不知道有多少组 肯定是C的倍数
                //暴力跳过
                byte CheckNext = f.ReadByte();
                //while (CheckNext == 255)
                while (CheckNext != 0x1)
                {
                    ++FFCount;
                    CheckNext = f.ReadByte();
                }
                //不是FF的时候 
                //f.ReadBytes(0x1); // 00
                f.BaseStream.Seek(-0x1, SeekOrigin.Current);
                Console.WriteLine("-----Mesh has FF");
            }
            //f.ReadBytes(0x2); // 01 00
            var HasUV = f.ReadBoolean();
            if (HasUV)
            {
                f.ReadBytes(0x1); // 00
                long uvSeek = f.BaseStream.Position;//位置
                for (int i = 0; i < VertLen; i++)
                {
                    uvs.Add(new float[] { f.ReadSingle(), 1 - f.ReadSingle() });
                    //uvs.Add(new float[] { f.ReadSingle(), f.ReadSingle() });
                }
                f.ReadBytes(1);//unknow 00/01
            }
            else
            {
                f.ReadBytes(0x2); // 00 00
            }

            long facesSeek = f.BaseStream.Position;
            short FacesLen = f.ReadInt16();
            if (FacesLen <= 0 || FacesLen > short.MaxValue)
            {
                Console.WriteLine($"ERR: FacesLen: {FacesLen} Pos: {facesSeek}");
            }

            // 讀取所有索引（并转换为1基）
            ushort[] indices = new ushort[FacesLen];
            for (int i = 0; i < FacesLen; i++)
                indices[i] = (ushort)(f.ReadUInt16() + 1);

            // ---------------------------
            // 自動判斷算法
            // ---------------------------
            //bool useTriangleList = false;

            //if (FacesLen % 3 == 0 && FacesLen >= 6) // 至少兩個三角形
            //{
            //    //int testTriangles = Math.Min(5, FacesLen / 3); // 前 5 個三角形檢測
            //    int testTriangles = FacesLen / 3; //檢測整個 mesh 的退化比例
            //    int degenerateCount = 0;

            //    for (int i = 0; i < testTriangles * 3; i += 3)
            //    {
            //        ushort a = indices[i];
            //        ushort b = indices[i + 1];
            //        ushort c = indices[i + 2];
            //        if (a == b || b == c || a == c)
            //            degenerateCount++;
            //    }

            //    double degenerateRatio = (double)degenerateCount / testTriangles;
            //    if (degenerateRatio < 0.09) // 退化三角形少於 9% 就認為可以用 Triangle List
            //        useTriangleList = true;
            //}

            var count2 = 0;
            if (!isStrip)
            {
                // ---------------------------
                // Triangle List 模式
                // ---------------------------
                ushort a, b, c;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    a = indices[i];
                    b = indices[i + 1];
                    c = indices[i + 2];

                    if (a != b && b != c && a != c)
                    {
                        //model research 格式
                        if (false)
                        {
                            count2++;
                            if (count2 % 3 == 0)
                            {
                                faces.Add(new int[] { a, b, c });
                            }
                            else
                            {
                                faces.Add(new int[] { c, a, b });
                            }
                        }
                        else
                        {
                            faces.Add(new int[] { a, b, c });
                        }

                    }
                }
            }
            else
            {
                // ---------------------------
                // Triangle Strip 模式
                // ---------------------------
                ushort a, b, c;
                for (int i = 2; i < indices.Length; i++)
                {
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
                    {

                        //model research 格式
                        if (false)
                        {
                            count2++;
                            if (count2 % 3 == 0)
                            {
                                faces.Add(new int[] { a, b, c });
                            }
                            else
                            {
                                faces.Add(new int[] { c, a, b });
                            }
                        }
                        else
                        {
                            faces.Add(new int[] { a, b, c });
                        }

                    }
                }
            }

            obj.Vertices = vertices;
            obj.Normals = normals;
            obj.Uvs = uvs;
            obj.Indices = faces;
            Console.WriteLine($"---MeshName: Obj Id: {id} MeshId: {MeshId} VertLen: {VertLen} FacesLen: {FacesLen} Pos: {f.BaseStream.Position}");
            //模型數據單獨存儲
            ModelList[MeshId] = (vertices, normals, uvs, faces);
            return obj;
        }
        public static string PrintPropertyTree(PropertyNode node, int indent = 0)
        {
            if (node == null) return "";

            StringBuilder sb = new StringBuilder();
            string prefix = new string(' ', indent * 2);

            // 主节点行
            sb.AppendLine($"{prefix}- {node.Name} : {node.Desc}");

            // 显示 Attributes（如果有）
            if (node.Attributes?.Count > 0)
            {
                foreach (var attr in node.Attributes)
                {
                    sb.AppendLine($"{prefix}  [{attr.Key} = \"{attr.Value}\"]");
                }
            }

            // 递归子节点
            if (node.Children?.Count > 0)
            {
                foreach (var child in node.Children)
                {
                    sb.Append(PrintPropertyTree(child, indent + 1));
                }
            }

            return sb.ToString();
        }
        /// <summary>
        /// ReadBML
        /// </summary>
        /// <param name="f"></param>
        /// <returns></returns>
        public static PropertyNode ParseProperty(BinaryReader f)
        {
            string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            string desc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");

            int attrCount = f.ReadInt32();
            var attributes = new Dictionary<string, string>();
            for (int i = 0; i < attrCount; i++)
            {
                string key = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                string value = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                attributes[key] = value;
            }

            int childCount = f.ReadInt32();
            var children = new List<PropertyNode>();
            for (int i = 0; i < childCount; i++)
            {
                children.Add(ParseProperty(f));
            }

            return new PropertyNode
            {
                Name = name,
                Desc = $"\"{desc}\"",
                Attributes = attributes,
                Children = children
            };
        }

        // 通用的模式匹配方法
        private static bool SeekToPattern(BinaryReader f, byte[][] patterns)
        {
            const int bufferSize = 1024;
            byte[] buffer = new byte[bufferSize];
            long startPosition = f.BaseStream.Position;
            long maxPatternLength = patterns.Max(p => p.Length);
            
            while (f.BaseStream.Position < f.BaseStream.Length)
            {
                // 读取缓冲区
                long currentPos = f.BaseStream.Position;
                long remainingBytes = f.BaseStream.Length - currentPos;
                int bytesToRead = (int)Math.Min(bufferSize, remainingBytes);
                int bytesRead = f.Read(buffer, 0, bytesToRead);
                
                if (bytesRead == 0) break;

                // 在缓冲区中查找模式
                for (int i = 0; i <= bytesRead - maxPatternLength; i++)
                {
                    foreach (var pattern in patterns)
                    {
                        if (i + pattern.Length <= bytesRead && MatchPattern(buffer, i, pattern))
                        {
                            // 找到匹配，定位到模式开始位置
                            f.BaseStream.Seek(currentPos + i, SeekOrigin.Begin);
                            return true;
                        }
                    }
                }

                // 检查是否已经到达文件末尾
                if (f.BaseStream.Position >= f.BaseStream.Length)
                {
                    break;
                }

                // 回退一些字节以避免跨缓冲区边界的模式被遗漏
                // 确保不会回退到起始位置之前，避免无限循环
                long backtrackAmount = Math.Min(maxPatternLength - 1, f.BaseStream.Position - startPosition);
                if (backtrackAmount > 0)
                {
                    f.BaseStream.Seek(-backtrackAmount, SeekOrigin.Current);
                }
                else
                {
                    // 如果无法回退，说明已经到达搜索区域的末尾
                    break;
                }
            }

            return false; // 未找到任何模式
        }

        // 检查缓冲区中指定位置是否匹配模式
        private static bool MatchPattern(byte[] buffer, int startIndex, byte[] pattern)
        {
            if (startIndex + pattern.Length > buffer.Length)
                return false;

            for (int i = 0; i < pattern.Length; i++)
            {
                if (buffer[startIndex + i] != pattern[i])
                    return false;
            }
            return true;
        }
        
        // 读取mesh对象 - 兼容Kart和Character格式
        public static PartObj ReadMesh(BinaryReader f, bool isbody = false, bool isCharacterFormat = false)
        {
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            obj.Name = name;
            
            f.ReadBytes(4); // 跳过4字节

            if (isCharacterFormat && !isbody) // Character non-body format
            {
                // Character non-body format - matches Python character processing
                float scaleX = f.ReadSingle();
                f.ReadBytes(0xC); // 跳过12字节
                float scaleY = f.ReadSingle();
                float rotX = f.ReadSingle();
                float rotY = f.ReadSingle() * -1; // Y rotation is inverted
                float rotZ = f.ReadSingle();
                float scaleZ = f.ReadSingle();
                obj.Scale = new float[] { scaleX, scaleY, scaleZ };
                obj.Rotation = new float[] { rotX, rotY, rotZ };

                // Position
                float x = f.ReadSingle();
                float y = f.ReadSingle();
                float z = f.ReadSingle();
                obj.Coord = new float[] { x, y, z };

                // Scale before (additional scale)
                x = f.ReadSingle();
                y = f.ReadSingle();
                z = f.ReadSingle();
                obj.ScaleBefore = new float[] { x, y, z };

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
            else if (isbody && isCharacterFormat) // Character body format
            {
                // Character body has different header structure - matches Import_Charater.py
                float scaleX = f.ReadSingle();
                f.ReadBytes(0xC); // 跳过12字节
                float scaleY = f.ReadSingle();
                float rotX = f.ReadSingle();
                float rotY = f.ReadSingle() * -1; // Y rotation is inverted
                float rotZ = f.ReadSingle();
                float scaleZ = f.ReadSingle();
                
                // Store scale and rotation like Python script
                obj.Scale = new float[] { scaleX, scaleY, scaleZ };
                obj.Rotation = new float[] { rotX, rotY, rotZ };

                // Position
                float x = f.ReadSingle();
                float y = f.ReadSingle();
                float z = f.ReadSingle();
                obj.Coord = new float[] { x, y, z };

                // Scale before (additional scale)
                x = f.ReadSingle();
                y = f.ReadSingle();
                z = f.ReadSingle();
                obj.ScaleBefore = new float[] { x, y, z };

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
            else // Kart format
            {
                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                f.ReadBytes(0x23);

                f.ReadBoolean();
                f.ReadBoolean();
                f.ReadBoolean();
                f.ReadBoolean();
                f.ReadBoolean();
                f.ReadBoolean();
                if (f.ReadBoolean()) // 7 材質相關 TexProperty
                {
                    short MeshId = 0;
                    byte[] type = f.ReadBytes(0x2);
                    if (type[0] == 0xBB && type[1] == 0x47)
                    {
                        //f.ReadBytes(0x1A);
                        id = f.ReadInt16(); //材質模塊複用id
                                            //obj.Properties.Add("TextureName", TextureList[id]);//給BB 47 材質複用
                                            //先尋找模板id 再通過該模板獲取材質
                        if (TextureList.TryGetValue(id, out string textureName))
                        {
                            obj.Properties.Add("TextureName", textureName);
                        }
                        Console.WriteLine($"Copy Texture Id: {id} Value: {BitConverter.ToString(f.ReadBytes(0x8))}");
                    }
                    else if (type[0] == 0xAA && type[1] == 0x47)
                    {
                        //AA 47 96 04 79 1A 7F 03 01 00 00 00 01 BB 27 C8 00 01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                        f.ReadBytes(0x4);
                        id = f.ReadInt16();

                        Console.WriteLine($"MeshName: {obj.Name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x4))}");

                        //有5個bool 並且到00 00 80 3F 結束
                        if (f.ReadBoolean()) //7.0
                        {
                            //AA 27
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                obj.Properties.Add("TextureName", TextureList[MeshId]);//給BB 27 材質複用
                                                                                       //給BB 47 材質複用
                                if (!TextureList.ContainsKey(id) && TextureList.TryGetValue(MeshId, out string textureName))
                                {
                                    TextureList.Add(id, textureName);
                                }
                                Console.WriteLine($"Copy Texture Id: {id}");
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                var TextureName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ad_ballon
                                obj.Properties.Add("TextureName", TextureName);
                                obj.Properties.Add("TextureID", MeshId.ToString());//給BB 27 材質複用
                                TextureList[MeshId] = TextureName;//給BB 27 材質複用
                                TextureList[id] = TextureName;//給BB 47 材質複用

                                Console.WriteLine($"TextureName: {TextureName} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} Value: {null}");

                            }
                            //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 00 00 00 00 00 00 00 80 3F
                            //03 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                            //01 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 01 AA 47 2B 06 FF 2F 01 01
                            byte[] MeshValue = f.ReadBytes(0x18);
                            Console.WriteLine($"MeshName1: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(MeshValue)}");

                        }
                        if (f.ReadBoolean()) //7.1
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName2: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                        }
                        if (f.ReadBoolean()) //7.2
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            else if (type[0] == 0xAA && type[1] == 0x47)
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x4);
                                MeshId = f.ReadInt16();

                                Console.WriteLine($"error1");

                            }
                            Console.WriteLine($"MeshName3: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                        }
                        if (f.ReadBoolean()) //7.3
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName4: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");
                        }
                        if (f.ReadBoolean()) //7.4
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName5: {obj.Name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position}");

                        }
                        if (f.ReadBoolean()) //7.5
                        {
                            //AA 47 2B 06 FF 2F FloatTontroller
                            f.ReadBytes(0x6);
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                            f.ReadBytes(0x20);
                            type = f.ReadBytes(0x2);
                            if (type[0] == 0xBB && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                            }
                            else if (type[0] == 0xAA && type[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3:
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            f.ReadBytes(0x8);
                                        }
                                        break;
                                    case 0:
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            f.ReadBytes(0x10);
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }
                            }
                            Console.WriteLine($"MeshName6: {obj.Name} Id: {id} MeshId: {MeshId} Value: {null}");
                        }
                        //00 00 80 3F /00 00 00 3F結尾 / 00 00 00 00??
                        //type = f.ReadBytes(0x4);
                        //if (type[0] == 0x0 && type[1] == 0x0 && type[3] == 0x3F)
                        //{

                        //}
                        //else if (type[0] == 0x0 && type[1] == 0x0 && type[2] == 0x0 && type[3] == 0x0)
                        //{
                        //    //type = f.ReadBytes(0x3);
                        //    //if (type[0] == 0x1 && type[1] == 0xAA && type[2] == 0x47)
                        //    //{

                        //    //}
                        //    Console.WriteLine($"   00 00 80 3F / 00 00 00 3F / 00 00 00 00????");
                        //}
                        //else
                        //{
                        //    Console.WriteLine($"bool error!! Pos:{f.BaseStream.Position}");
                        //}
                        var checkFloat = f.ReadSingle();
                        if (checkFloat > 1 || checkFloat < -1)
                        {
                            //不正常
                            Console.WriteLine($"  00 00 80 3F: {checkFloat}");
                        }
                        else
                        {
                            //正常
                            //Console.WriteLine($"  00 00 80 3F: {checkFloat}");
                        }
                    }

                    if (f.ReadBoolean()) // 8 FloatTontroller
                    {
                        //AA 47 2B 06 FF 2F 72 00 00 00 00 00 D8 10 00 7C 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 32 00
                        //AA 47 2B 06 FF 2F 18 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 AA 27 09 00
                        //AA 47 2B 06 FF 2F 64 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 BB 27 09 00
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        f.ReadBytes(0x20);
                        //Console.WriteLine($"MeshName8: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");

                        //AA 27 / BB 27
                        byte[] check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                            //Console.WriteLine($"MeshName8.BB: {obj.Name} Id: {MeshId} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                        else if (check[0] == 0xAA && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                            switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                            {
                                case 3:
                                    int count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        f.ReadBytes(0x8);
                                    }
                                    break;
                                case 0:
                                    count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                        //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                        f.ReadBytes(0x10);
                                    }
                                    break;
                                default:
                                    Console.WriteLine("!!! new case??");
                                    f.ReadBytes(0x20);
                                    break;
                            }
                        }
                        Console.WriteLine($"FloatTontroller8: {obj.Name} Id: {MeshId} Value: {BitConverter.ToString(check)} Pos:{f.BaseStream.Position}");


                    }
                    if (f.ReadBoolean()) //9
                    {
                        //AA 27 / BB 27
                        var check = f.ReadBytes(0x2);
                        if (check[0] == 0xBB && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                        }
                        else if (check[0] == 0xAA && check[1] == 0x27)
                        {
                            MeshId = f.ReadInt16();
                            var PropertyList = ParseProperty(f);
                            Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        }
                        else
                        {
                            Console.WriteLine($"wtf3Name: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                    }
                    else
                    {
                        //基本確定結尾 8字節
                        //00 00 00 00 00 00 00 00
                        //00 00 00 00 00 00 FA 45
                        //f.ReadBytes(0x8);
                    }
                }
                if (f.ReadBoolean())
                {
                    //AA 47 05 05 9C 1F ToonProperty
                    f.ReadBytes(0x6);
                    id = f.ReadInt16();
                    //01 01 01 00 00 00 04 00 00 00 FF FF FF FF 00 00 80 3F 00 00 00 3C 02 00 00 00 00 00 00 00 00 00 00 FF 00 00 00 7F
                    f.ReadBoolean();
                    f.ReadBoolean();
                    f.ReadInt32();
                    f.ReadInt32();
                    f.ReadBytes(0x1C);
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"Debug5: {f.BaseStream.Position}");
                }
                //f.ReadBytes(0x6);
                if (f.ReadBoolean())
                {
                    //AA 47 / BB 47
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x47)
                    {
                        id = f.ReadInt16();
                    }
                    else if (check[0] == 0xAA && check[1] == 0x47)
                    {
                        //AA 47 DC 04 E9 1D ZBufProperty
                        f.ReadBytes(0x4);
                        id = f.ReadInt16();
                        f.ReadBytes(0x5);//04 00 00 00 00 00 00 00 00 00
                        Console.WriteLine($"ZBufProperty10: {obj.Name} Id: {id} Pos: {f.BaseStream.Position}");
                    }
                    else
                    {
                        Console.WriteLine($"wtf4Name: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                    }
                }
                //00 00 00 00 00
                //00 00 00 7A 45
                f.ReadBytes(0x5);
            }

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

                //Console.WriteLine($"vertices: {f.BaseStream.Position}");
                int verticescount = f.ReadInt32();

                if (isbody && isCharacterFormat) // Character body format
                {
                    // Character body has different vertex structure - matches Python isbody=True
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

                    // Normals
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
                else if (isCharacterFormat && !isbody) // Character non-body format
                {
                    // Character non-body format - matches Python isbody=False
                    for (int i = 0; i < verticescount; i++)
                    {
                        float x = f.ReadSingle();
                        float y = f.ReadSingle();
                        float z = f.ReadSingle();
                        vertices.Add(new float[] { x, y, z });
                    }

                    int normalcount = f.ReadInt32();
                    for (int i = 0; i < normalcount; i++)
                    {
                        float x = f.ReadSingle();
                        float y = f.ReadSingle();
                        float z = f.ReadSingle();
                        normals.Add(new float[] { x, y, z });
                    }
                }
                else // Kart format
                {
                    for (int i = 0; i < verticescount; i++)
                    {
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }

                    //Console.WriteLine($"normals: {f.BaseStream.Position}");
                    int normalcount = f.ReadInt32();
                    for (int i = 0; i < normalcount; i++)
                    {
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }
                }


                //Console.WriteLine($"uvs: {f.BaseStream.Position}");
                int uvcount = f.ReadInt32();
                f.ReadBytes(4); // 跳过4字节
                List<int[]> l = new List<int[]>();

                for (int i = 0; i < uvcount; i++)
                {
                    float x = (float)Math.Round(f.ReadSingle(), 4);
                    float y = (float)Math.Round(1 - f.ReadSingle(), 4);
                    uvs.Add(new float[] { x, y });

                    if (isCharacterFormat) // Character format (both body and non-body)
                    {
                        f.ReadBytes(4); // Skip 4 bytes for character format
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

                //Console.WriteLine($"end: {f.BaseStream.Position}");

                obj.Name = name;
                obj.Vertices = vertices;
                obj.Uvs = uvs;
                obj.Indices = indices;
                obj.Uvindices = uvindices;
                obj.Normals = normals;
                obj.Normalindice = normalindices;
            }
            return obj;
        }
        // 导出OBJ文件
        public static void WriteObj(PartObj obj, bool isChild = false, string sourceFilePath = "" , string SavePath = @"C:\Users\Administrator\Desktop\1" , string type = "default")
        {
            string filename = $"{type}_{obj.Name.Replace(" ", "_")}.obj";
            string filepath = $@"{SavePath}\{filename}";

            // 创建MTL文件
            string mtlFilename = $"{type}_{Path.GetFileName(sourceFilePath)}.mtl";
            string mtlFilepath = $@"{SavePath}\{mtlFilename}";

            List<string> DelFiles = new List<string>();

            using (StreamWriter writer = new StreamWriter(filepath, false, Encoding.UTF8))
            {
                // 写入对象信息
                //WriteObjectInfo(writer, obj, false);
                //子節點合併到父節點
                if (obj.Vertices.Count == 0 && obj.Child.Count > 0)
                {
                    var mergedVertices = new List<float[]>();
                    var mergedNormals = new List<float[]>();
                    var mergedUvs = new List<float[]>();
                    var mergedIndices = new List<int[]>();
                    var mergedUvindices = new List<int[]>();

                    int vertexBase = 0;
                    int uvBase = 0;
                    int normalBase = 0;

                    foreach (var child in obj.Child)
                    {
                        // 应用子对象的变换，然后再应用父对象的变换
                        foreach (var vertex in child.Vertices)
                        {
                            // 先应用子对象的变换
                            float[] childTransformed = ApplyTransform(vertex, child);
                            // 再应用父对象的变换（相对变换）
                            float[] finalVertex = ApplyParentTransform(childTransformed, obj);
                            mergedVertices.Add(finalVertex);
                        }

                        // 法线也需要累积变换
                        foreach (var normal in child.Normals)
                        {
                            float[] childTransformed = ApplyNormalTransform(normal, child);
                            float[] finalNormal = ApplyParentNormalTransform(childTransformed, obj);
                            mergedNormals.Add(finalNormal);
                        }

                        // UV坐标不需要变换
                        mergedUvs.AddRange(child.Uvs);

                        // 顶点索引（1基），需要按基数偏移
                        if (child.Indices != null)
                        {
                            foreach (var tri in child.Indices)
                            {
                                mergedIndices.Add(new int[] { tri[0] + vertexBase, tri[1] + vertexBase, tri[2] + vertexBase });
                            }
                        }

                        // UV 索引（0基），写出时会 +1，这里先做基数偏移
                        if (child.Uvindices != null && child.Uvindices.Count > 0)
                        {
                            foreach (var tri in child.Uvindices)
                            {
                                mergedUvindices.Add(new int[] { tri[0] + uvBase, tri[1] + uvBase, tri[2] + uvBase });
                            }
                        }

                        vertexBase += child.Vertices?.Count ?? 0;
                        normalBase += child.Normals?.Count ?? 0;
                        uvBase += child.Uvs?.Count ?? 0;
                    }

                    obj.Vertices = mergedVertices;
                    obj.Normals = mergedNormals;
                    obj.Uvs = mergedUvs;
                    obj.Indices = mergedIndices;
                    obj.Uvindices = mergedUvindices;
                    
                    // 标记这个对象的顶点已经应用了变换，避免重复变换
                    obj.IsTransformApplied = true;
                }

                // 检查对象类型并写入相应内容
                if (obj.Vertices.Count == 0)
                {
                    // 空对象 - 创建小立方体几何体
                    //CreateEmptyDummyGeometry(writer, obj); //用不到就不创建了
                    DelFiles.Add(filepath);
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
                    writer.WriteLine($"# 原始缩放: ({obj.Scale[0]:F6}, {obj.Scale[1]:F6}, {obj.Scale[2]:F6})");
                    writer.WriteLine($"mtllib {mtlFilename}");
                    writer.WriteLine();

                    switch (type)
                    {
                        case "Track":
                            Console.WriteLine("Track mtl");
                            WriteGeometryData(writer, obj);
                            break;
                        case "Character":
                            if (File.Exists($@"{Path.GetDirectoryName(sourceFilePath)}\1.png")) File.Copy($@"{Path.GetDirectoryName(sourceFilePath)}\1.png", $@"{SavePath}\char_1.png", true);
                            if (File.Exists($@"{Path.GetDirectoryName(sourceFilePath)}\f00_1.png")) File.Copy($@"{Path.GetDirectoryName(sourceFilePath)}\f00_1.png", $@"{SavePath}\char_f00_1.png", true);
                            //只導出name是 body和face
                            if (obj.Name == "body" || obj.Name == "face")
                            {
                                WriteGeometryData(writer, obj);
                                CreateMtlFile(mtlFilepath, obj.Name, type);
                            }
                            break;
                        case "Kart":
                            if (File.Exists($@"{Path.GetDirectoryName(sourceFilePath)}\1.png")) File.Copy($@"{Path.GetDirectoryName(sourceFilePath)}\1.png", $@"{SavePath}\kart_1.png" , true);
                            if (obj.Name == "seat" || obj.Name == "handle" || obj.Name == "wheel0" || obj.Name == "wheel1" || obj.Name == "wheel2" || obj.Name == "wheel3" || obj.Name == "lamp0" || obj.Name == "lamp1")
                            {
                                WriteGeometryData(writer, obj);
                                CreateMtlFile(mtlFilepath, obj.Name, type);
                            }
                            break;
                        default:
                            Console.WriteLine($"WriteObj: Unknow type: {type}");
                            break;
                    }
                }

                // 递归处理子对象 - 为每个子对象创建独立的OBJ文件
                //foreach (PartObj child in obj.Child)
                //{
                //    WriteObj(child, true);
                //}
            }

            foreach (var DelFile in DelFiles)
            {
                File.Delete(DelFile);
            }

        }

        // 创建MTL材质文件
        private static void CreateMtlFile(string mtlFilepath, string materialName, string type)
        {
            using (StreamWriter writer = new StreamWriter(mtlFilepath, true, Encoding.UTF8))
            {
                writer.WriteLine($"# ===== Mtl对象: {type}_{materialName} =====");

                string cleanMaterialName = materialName.Replace(" ", "_") + "_material";
                writer.WriteLine($"newmtl {cleanMaterialName}");
                //writer.WriteLine("# 材质属性");
                //writer.WriteLine("Ka 1.000000 1.000000 1.000000"); // 环境光反射
                //writer.WriteLine("Kd 0.800000 0.800000 0.800000"); // 漫反射
                //writer.WriteLine("Ks 0.500000 0.500000 0.500000"); // 镜面反射
                //writer.WriteLine("Ns 96.078431"); // 镜面反射指数
                //writer.WriteLine("Ni 1.000000"); // 折射率
                //writer.WriteLine("d 1.000000"); // 透明度
                //writer.WriteLine("illum 2"); // 光照模型

                switch (type)
                {
                    case "Character":
                        if (materialName == "face")
                        {
                            writer.WriteLine("map_Kd char_f00_1.png"); // 漫反射贴图
                            writer.WriteLine("map_Ka char_f00_1.png"); // 环境光贴图
                        }
                        else
                        {
                            writer.WriteLine("map_Kd char_1.png"); // 漫反射贴图
                            writer.WriteLine("map_Ka char_1.png"); // 环境光贴图
                        }
                        break;
                    case "Kart":
                        writer.WriteLine("map_Kd kart_1.png"); // 漫反射贴图
                        writer.WriteLine("map_Ka kart_1.png"); // 环境光贴图
                        break;
                    default:
                        break;
                }

                writer.WriteLine();
            }

            Console.WriteLine($"已创建MTL文件: {mtlFilepath}");
        }

        private static void WriteGeometryData(StreamWriter writer, PartObj obj)
        {
            // 写入顶点数据
            foreach (float[] vertex in obj.Vertices)
            {
                if (obj.IsTransformApplied)
                {
                    // 顶点已经应用了变换（来自子对象合并），直接输出
                    writer.WriteLine($"v {vertex[0]:F6} {vertex[1]:F6} {vertex[2]:F6}");
                }
                else
                {
                    // 应用变换以获得正确位置
                    float[] transformedVertex = ApplyTransform(vertex, obj);
                    writer.WriteLine($"v {transformedVertex[0]:F6} {transformedVertex[1]:F6} {transformedVertex[2]:F6}");
                }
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
                    if (obj.IsTransformApplied)
                    {
                        // 法线已经应用了变换，直接输出
                        writer.WriteLine($"vn {normal[0]:F6} {normal[1]:F6} {normal[2]:F6}");
                    }
                    else
                    {
                        // 应用法线变换
                        float[] transformedNormal = ApplyNormalTransform(normal, obj);
                        writer.WriteLine($"vn {transformedNormal[0]:F6} {transformedNormal[1]:F6} {transformedNormal[2]:F6}");
                    }
                }
                writer.WriteLine();
            }

            // 写入面数据
            writer.WriteLine($"g {obj.Name}");
            writer.WriteLine($"usemtl {obj.Name.Replace(" ", "_")}_material");

            for (int i = 0; i < obj.Indices.Count; i++)
            {
                int[] vertexIndices = obj.Indices[i];
                int[] uvIndices = (obj.Uvindices != null && obj.Uvindices.Count > i) ? obj.Uvindices[i] : null;

                writer.Write("f ");
                for (int j = 0; j < 3; j++)
                {
                    int vIdx = vertexIndices[j]; // 现已保证为1基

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
            writer.WriteLine($"# 缩放: ({obj.Scale[0]:F6}, {obj.Scale[1]:F6}, {obj.Scale[2]:F6})");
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

        // 应用顶点变换 - 支持Kart和Character格式
        private static float[] ApplyTransform(float[] vertex, PartObj obj)
        {
            float x = vertex[0];
            float y = vertex[1]; 
            float z = vertex[2];

            // 检查是否是Character格式（有Scale属性且非空）还是Kart格式（有ScaleBase矩阵）
            if (obj.Scale != null && obj.Scale.Length == 3 && 
                (obj.ScaleBase == null || obj.ScaleBase.All(v => v.X == 0 && v.Y == 0 && v.Z == 0) ||
                 (obj.ScaleBase[0].X == 1 && obj.ScaleBase[0].Y == 0 && obj.ScaleBase[0].Z == 0 &&
                  obj.ScaleBase[1].X == 0 && obj.ScaleBase[1].Y == 1 && obj.ScaleBase[1].Z == 0 &&
                  obj.ScaleBase[2].X == 0 && obj.ScaleBase[2].Y == 0 && obj.ScaleBase[2].Z == 1)))
            {
                // Character格式：简单的缩放 + 位移
                // 1. 应用缩放
                x *= obj.Scale[0];
                y *= obj.Scale[1];
                z *= obj.Scale[2];

                // 2. 应用位置偏移
                x += obj.Coord[0];
                y += obj.Coord[1];
                z += obj.Coord[2];
            }
            else if (obj.ScaleBase != null && obj.ScaleBase.Length == 3)
            {
                // Kart格式：矩阵变换 + 缩放 + 位移
                // 1. 应用缩放矩阵变换
                float newX = vertex[0] * obj.ScaleBase[0].X + vertex[1] * obj.ScaleBase[0].Y + vertex[2] * obj.ScaleBase[0].Z;
                float newY = vertex[0] * obj.ScaleBase[1].X + vertex[1] * obj.ScaleBase[1].Y + vertex[2] * obj.ScaleBase[1].Z;
                float newZ = vertex[0] * obj.ScaleBase[2].X + vertex[1] * obj.ScaleBase[2].Y + vertex[2] * obj.ScaleBase[2].Z;

                // 2. 应用缩放因子
                x = newX * obj.Scale[0];
                y = newY * obj.Scale[1];
                z = newZ * obj.Scale[2];

                // 3. 应用位置偏移
                x += obj.Coord[0];
                y += obj.Coord[1];
                z += obj.Coord[2];
            }
            else
            {
                // 回退到简单的缩放和位移
                if (obj.Scale != null && obj.Scale.Length == 3)
                {
                    x *= obj.Scale[0];
                    y *= obj.Scale[1];
                    z *= obj.Scale[2];
                }
                
                if (obj.Coord != null && obj.Coord.Length == 3)
                {
                    x += obj.Coord[0];
                    y += obj.Coord[1];
                    z += obj.Coord[2];
                }
            }

            return new float[] { x, y, z };
        }

        // 应用法线变换（只应用旋转，不应用缩放和位移）
        private static float[] ApplyNormalTransform(float[] normal, PartObj obj)
        {
            float x = normal[0];
            float y = normal[1];
            float z = normal[2];

            // 检查是否是Character格式还是Kart格式
            if (obj.Scale != null && obj.Scale.Length == 3 && 
                (obj.ScaleBase == null || obj.ScaleBase.All(v => v.X == 0 && v.Y == 0 && v.Z == 0) ||
                 (obj.ScaleBase[0].X == 1 && obj.ScaleBase[0].Y == 0 && obj.ScaleBase[0].Z == 0 &&
                  obj.ScaleBase[1].X == 0 && obj.ScaleBase[1].Y == 1 && obj.ScaleBase[1].Z == 0 &&
                  obj.ScaleBase[2].X == 0 && obj.ScaleBase[2].Y == 0 && obj.ScaleBase[2].Z == 1)))
            {
                // Character格式：法线通常不需要变换，保持原样
                // Python脚本中Character格式不对法线做特殊处理
            }
            else if (obj.ScaleBase != null && obj.ScaleBase.Length == 3)
            {
                // Kart格式：应用旋转矩阵变换
                float newX = normal[0] * obj.ScaleBase[0].X + normal[1] * obj.ScaleBase[0].Y + normal[2] * obj.ScaleBase[0].Z;
                float newY = normal[0] * obj.ScaleBase[1].X + normal[1] * obj.ScaleBase[1].Y + normal[2] * obj.ScaleBase[1].Z;
                float newZ = normal[0] * obj.ScaleBase[2].X + normal[1] * obj.ScaleBase[2].Y + normal[2] * obj.ScaleBase[2].Z;
                
                x = newX;
                y = newY;
                z = newZ;
            }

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

        // 应用父对象的变换到已经变换过的子对象顶点
        private static float[] ApplyParentTransform(float[] transformedVertex, PartObj parentObj)
        {
            float x = transformedVertex[0];
            float y = transformedVertex[1];
            float z = transformedVertex[2];

            // 检查父对象的变换类型
            if (parentObj.Scale != null && parentObj.Scale.Length == 3 && 
                (parentObj.ScaleBase == null || parentObj.ScaleBase.All(v => v.X == 0 && v.Y == 0 && v.Z == 0) ||
                 (parentObj.ScaleBase[0].X == 1 && parentObj.ScaleBase[0].Y == 0 && parentObj.ScaleBase[0].Z == 0 &&
                  parentObj.ScaleBase[1].X == 0 && parentObj.ScaleBase[1].Y == 1 && parentObj.ScaleBase[1].Z == 0 &&
                  parentObj.ScaleBase[2].X == 0 && parentObj.ScaleBase[2].Y == 0 && parentObj.ScaleBase[2].Z == 1)))
            {
                // Character格式：简单的缩放 + 位移
                x *= parentObj.Scale[0];
                y *= parentObj.Scale[1];
                z *= parentObj.Scale[2];

                x += parentObj.Coord[0];
                y += parentObj.Coord[1];
                z += parentObj.Coord[2];
            }
            else if (parentObj.ScaleBase != null && parentObj.ScaleBase.Length == 3)
            {
                // Kart格式：矩阵变换 + 缩放 + 位移
                float newX = x * parentObj.ScaleBase[0].X + y * parentObj.ScaleBase[0].Y + z * parentObj.ScaleBase[0].Z;
                float newY = x * parentObj.ScaleBase[1].X + y * parentObj.ScaleBase[1].Y + z * parentObj.ScaleBase[1].Z;
                float newZ = x * parentObj.ScaleBase[2].X + y * parentObj.ScaleBase[2].Y + z * parentObj.ScaleBase[2].Z;

                x = newX * parentObj.Scale[0];
                y = newY * parentObj.Scale[1];
                z = newZ * parentObj.Scale[2];

                x += parentObj.Coord[0];
                y += parentObj.Coord[1];
                z += parentObj.Coord[2];
            }
            else
            {
                // 回退处理
                if (parentObj.Scale != null && parentObj.Scale.Length == 3)
                {
                    x *= parentObj.Scale[0];
                    y *= parentObj.Scale[1];
                    z *= parentObj.Scale[2];
                }
                
                if (parentObj.Coord != null && parentObj.Coord.Length == 3)
                {
                    x += parentObj.Coord[0];
                    y += parentObj.Coord[1];
                    z += parentObj.Coord[2];
                }
            }

            return new float[] { x, y, z };
        }

        // 应用父对象的法线变换到已经变换过的子对象法线
        private static float[] ApplyParentNormalTransform(float[] transformedNormal, PartObj parentObj)
        {
            float x = transformedNormal[0];
            float y = transformedNormal[1];
            float z = transformedNormal[2];

            // 检查父对象的变换类型
            if (parentObj.Scale != null && parentObj.Scale.Length == 3 && 
                (parentObj.ScaleBase == null || parentObj.ScaleBase.All(v => v.X == 0 && v.Y == 0 && v.Z == 0) ||
                 (parentObj.ScaleBase[0].X == 1 && parentObj.ScaleBase[0].Y == 0 && parentObj.ScaleBase[0].Z == 0 &&
                  parentObj.ScaleBase[1].X == 0 && parentObj.ScaleBase[1].Y == 1 && parentObj.ScaleBase[1].Z == 0 &&
                  parentObj.ScaleBase[2].X == 0 && parentObj.ScaleBase[2].Y == 0 && parentObj.ScaleBase[2].Z == 1)))
            {
                // Character格式：法线通常不需要额外变换
                // 保持原样
            }
            else if (parentObj.ScaleBase != null && parentObj.ScaleBase.Length == 3)
            {
                // Kart格式：应用旋转矩阵变换
                float newX = x * parentObj.ScaleBase[0].X + y * parentObj.ScaleBase[0].Y + z * parentObj.ScaleBase[0].Z;
                float newY = x * parentObj.ScaleBase[1].X + y * parentObj.ScaleBase[1].Y + z * parentObj.ScaleBase[1].Z;
                float newZ = x * parentObj.ScaleBase[2].X + y * parentObj.ScaleBase[2].Y + z * parentObj.ScaleBase[2].Z;

                x = newX;
                y = newY;
                z = newZ;
            }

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

        /// <summary>
        /// 它是一種用於檢查數據完整性的快速哈希演算法，比 CRC32 簡單，常見於像是 zlib、PNG 等壓縮格式中。
        /// ToRoad取字节，然后用这个二进制就是49 02 DE 07
        /// </summary>
        /// <param name="src"></param>
        /// <returns></returns>
        public static uint Adler32(string input)
        {
            const uint MOD = 65521;
            uint a = 0; // ⚠️ 关键：从 0 开始
            uint b = 0;
            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(input);

            foreach (byte c in bytes)
            {
                a = (a + c) % MOD;
                b = (b + a) % MOD;
            }

            return (b << 16) | a;
        }
        public static void PrintAdler32Results(params string[] inputs)
        {
            foreach (string s in inputs)
            {
                uint adler = Adler32(s);
                // 转为小端字节（x86/x64 默认就是小端，但显式处理更安全）
                byte[] leBytes = BitConverter.GetBytes(adler);
                if (!BitConverter.IsLittleEndian)
                    Array.Reverse(leBytes); // 确保是小端序

                string hexStr = string.Join(" ", leBytes.Select(b => $"{b:X2}"));
                Console.WriteLine($"{s} = {hexStr}");
            }
        }
    }
    public static class ObjPrinter
    {
        public static void PrintObjTree(List<PartObj> objs, int depth = 0)
        {
            foreach (var obj in objs)
            {
                PrintObj(obj, depth);
            }
        }

        private static void PrintObj(PartObj obj, int depth)
        {
            string indent = new string(' ', depth * 2);
            Console.WriteLine($"{indent}Name: {obj.Name}");

            // 打印各种数组（只有非空时才显示）
            PrintFloatArray2D("Vertices", obj.Vertices, depth + 1);
            PrintFloatArray2D("Uvs", obj.Uvs, depth + 1);
            //PrintIntArray2D("Indices", obj.Indices, depth + 1);
            //PrintIntArray2D("Uvindices", obj.Uvindices, depth + 1);
            PrintFloatArray2D("Normals", obj.Normals, depth + 1);
            //PrintIntArray("Normalindice", obj.Normalindice, depth + 1);
            PrintFloatArray("Coord", obj.Coord, depth + 1);

            PrintVector3Array("ScaleBase", obj.ScaleBase, depth + 1);
            PrintFloatArray("Scale", obj.Scale, depth + 1);
            PrintFloatArray("Rotation", obj.Rotation, depth + 1);
            PrintFloatArray("ScaleBefore", obj.ScaleBefore, depth + 1);

            PrintFloatArray("Bbmax", obj.Bbmax, depth + 1);
            PrintFloatArray("Bbmin", obj.Bbmin, depth + 1);

            if (obj.Child != null && obj.Child.Count > 0)
            {
                Console.WriteLine($"{new string(' ', (depth + 1) * 2)}Child[{obj.Child.Count}]");
                PrintObjTree(obj.Child, depth + 2); // 增加更多缩进以体现层级
            }
        }

        // List<float[]> → 如 Vertices, Uvs, Normals
        private static void PrintFloatArray2D(string name, List<float[]> array, int depth)
        {
            if (array == null || array.Count == 0) return;
            string indent = new string(' ', depth * 2);

            if (name == "Vertices" || name == "Uvs" || name == "Indices" || name == "Uvindices" || name == "Normals" || name == "Normalindice")
            {
                Console.WriteLine($"{indent}{name}: {array.Count}");
            }
            else
            {
                var values = string.Join(" / ", array.ConvertAll(vec => string.Join(",", vec)));
                Console.WriteLine($"{indent}{name}: {values}");
            }
        }
        // float[] → 如 Coord, Scale, Rotation 等
        private static void PrintFloatArray(string name, float[] array, int depth)
        {
            if (array == null || array.Length == 0) return;
            string indent = new string(' ', depth * 2);
            var values = string.Join(",", array);
            Console.WriteLine($"{indent}{name}: {values}");
        }

        // Vector3[] → ScaleBase
        private static void PrintVector3Array(string name, Vector3[] array, int depth)
        {
            if (array == null || array.Length == 0) return;
            string indent = new string(' ', depth * 2);
            var values = string.Join(" / ", Array.ConvertAll(array, v => $"{v.X},{v.Y},{v.Z}"));
            Console.WriteLine($"{indent}{name}: {values}");
        }
    }
}
