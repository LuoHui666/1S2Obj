using Aspose.ThreeD;
using Aspose.ThreeD.Entities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Text.RegularExpressions;

namespace _1S2Obj
{
    public class Import1S
    {
        public static Dictionary<int, string> TextureList = new Dictionary<int, string>();
        public static Dictionary<int, (List<float[]> Vertices, List<float[]> Normals, List<float[]> Uvs, List<int[]> Indices)> ModelList = new Dictionary<int, (List<float[]>, List<float[]>, List<float[]>, List<int[]>)>();
        public static int id = 0;
        [STAThread]
        public static void Main(string[] args)
        {
            Console.Title = "1S to Obj By LuoHui v1.4.0";
            Console.OutputEncoding = Encoding.UTF8;

            //string[] other = { "Relement", "ReBillboard", "ReTriList", "ReTriStrip", "ReCamera", "ReParticleEmitter", "ReToonRigid", "ReToonSkinned", "ReAura", "ReEnchant" };
            //PrintAdler32Results(other);
            //string[] Tontrolle = { "FloatTontroller", "ColorTontroller", "PRSTontroller", "VisTontroller", "MorphTontroller", "IntTontroller", "ParticleTontrolle", "TontrollerGroup" };
            //PrintAdler32Results(Tontrolle);
            //string[] Property = { "AlphaProperty", "BackFaceProperty", "FogProperty", "MtlProperty", "TexProperty", "ToonProperty", "ZBufProperty", "WireProperty" };
            //PrintAdler32Results(Property);
            //string[] TrackObject = { "TrackObject", "ToDummy", "ToBlackPlane", "ToMesh", "ToEventMesh", "ToRoad", "ToMinimap", "ToItemCube", "ToLucci", "ToMovableObject", "TrackContainer" };
            //PrintAdler32Results(TrackObject);
            //string[] test = { "GaugeContainer", "Container", "ReBoss", "ReLampFlare", "ReBalloon", "RePet2", "ReKart", "ReCharacter", "ToLucci", "ToMovableObject", "TrackContainer" };
            //PrintAdler32Results(test);
            //3dmax腳本命令
            //newPoint = point pos:[613.6188,643.3481,266.5069]


            string filepath = "", SavePath = "";
            if (args.Length > 0)
            {
                filepath = args[0];
                SavePath = args[1];
            }
            else
            {
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\village_R022\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\pirate_R05\track.1s"; //bug
                filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\korea_R04\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\ice_D01\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\ice_R07\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\fengshen_P01\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\wkc_D01\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\1\test.1s";
                //filepath = @"C:\Users\Administrator\Desktop\village_R91\track.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\village_L01_02\skydome.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\effect\draft\slipstream_EF.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\character\bazzi\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\flyingPet\puffet3\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\pet\pig1\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\effect\booster\8main\booster.1s";
                SavePath = @"C:\Users\Administrator\Desktop\1\";
            }

            if (string.IsNullOrEmpty(filepath) || !File.Exists(filepath))
            {
                Console.WriteLine("请提供有效的文件路径作为参数");
                Console.ReadLine();
            }

            var partObj = Read1S(filepath);
            _1S2Fbx.FbxExporter.ExportToFbx(partObj, @"C:\Users\Administrator\Desktop\1\test.fbx", filepath);
            Console.ReadLine();
            //打印樹
            if (true)
            {
                Console.WriteLine($"--------PrintTree--------");
                ObjPrinter.PrintObjTree(partObj.Child);
                Console.ReadLine();
            }
            foreach (var obj in partObj.Child)
            {
                OBJExporter.ExportEachChildObj(obj, SavePath, Path.GetFileNameWithoutExtension(filepath), filepath);
            }
            Console.WriteLine($"OBJ: 导出完成！{SavePath}");

            //Console.WriteLine("開始合併obj");
            string saveName = "1merge";
            MergeExportedObjs(SavePath, $"{SavePath}{saveName}.mtl", saveName, 1);
        }
        // 給dll用的
        public static PartObj Convert1SToObj(string filepath)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var partObj = Read1S(filepath);
            return partObj;
        }
        public static PartObj Read1S(string filepath)
        {
            Console.WriteLine($"------------ {filepath} ------------");
            var partObj = new PartObj
            {
                Name = "ObjByLuoHui"
            };
            try
            {
                if (!File.Exists(filepath))
                {
                    Console.WriteLine($"File not found: {filepath}");
                    return null;
                }
                using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader f = new BinaryReader(fs))
                {
                    List<PartObj> objs = new List<PartObj>();
                    objs.Add(AA47Select(f));

                    if (f.BaseStream.Position < f.BaseStream.Length)
                    {
                        var 功能區數量 = f.ReadInt32();
                        for (int i = 0; i < 功能區數量; i++)
                        {
                            Console.WriteLine($"功能區 {i + 1}/{功能區數量}");
                            var 功能對象 = AA47Select(f);
                            objs.Add(功能對象);
                        }
                    }
                    partObj.Child = objs;
                }

                //if (filepath.Contains("track.1s"))
                //    partObj.Child.Add(Read1S(filepath.Replace(Path.GetFileNameWithoutExtension(filepath) + ".1s", "skydome.1s")));
            }
            catch (Exception e)
            {
                Console.WriteLine($"Read1S: {e}");
                Console.WriteLine();
            }
            return partObj;

        }
        private static PartObj AA47Select(BinaryReader f)
        {
            var Mainobj = new PartObj();
            byte[] flag = f.ReadBytes(6);

            //01 00 00 00 AA 47 功能區未知多餘int案例
            if (flag[2] == 0x00 && flag[3] == 0x00 && flag[4] == 0xAA && flag[5] == 0x47)
            {
                Console.WriteLine($"Track未知对象类型: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                f.BaseStream.Seek(-0x2, SeekOrigin.Current);
                flag = f.ReadBytes(6);
            }

            //AA 47 98 05 F9 28 TrackContainer
            if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x98 && flag[3] == 0x05 && flag[4] == 0xF9 && flag[5] == 0x28)
            {
                id = f.ReadInt16();
                Mainobj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                Console.WriteLine($"TrackContainer: {Mainobj.Name} id: {id} Pos: {f.BaseStream.Position} ");
                Mainobj.Name = "TrackContainer";
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Child.Add(AA47Select(f));
            }
            //AA 47 3C 03 07 0E Relement
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E)
            {
                PartObj obj = new PartObj();
                id = f.ReadInt16();
                Console.WriteLine($"Relement: id: {id} Pos: {f.BaseStream.Position}");

                var IsGroup = true;
                obj = StructurePRS(f);
                //天空特殊設置  有一些又不用改 神經
                if (obj.Name != "" && obj.Child.Count == 1 && obj.Child[0].Name == "")
                {
                    IsGroup = false;
                }
                if (obj.Name == "" && obj.Child.Count == 1 && obj.Child[0].Name.Contains("skydome"))
                {
                    IsGroup = false;
                }
                obj = Modelattr(f, obj, IsGroup);

                Mainobj = obj;
                Mainobj.Properties.Add("ID", id.ToString());
                if (!Mainobj.Properties.TryGetValue("TextureName", out string textureName))
                {
                    Mainobj.Properties.Add("TextureName", "skydome");
                }
            }
            //AA 47 F8 03 FC 14 ReTriStrip
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xF8 && flag[3] == 0x03 && flag[4] == 0xFC && flag[5] == 0x14)
            {
                Console.WriteLine($"ReTriStrip: {f.BaseStream.Position}");
                Mainobj = ReadTrackMesh(f, true); //使用 strip
            }
            // AA 47 82 03 D4 10 ReTriList
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x82 && flag[3] == 0x03 && flag[4] == 0xD4 && flag[5] == 0x10)
            {
                Console.WriteLine($"ReTriList: {f.BaseStream.Position}");
                Mainobj = ReadTrackMesh(f);
            }
            //AA 47 8E 03 40 11 ToMinimap
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x8E && flag[3] == 0x03 && flag[4] == 0x40 && flag[5] == 0x11) //ToMinimap
            {
                id = f.ReadInt16();
                //00 00 00 00 00 00 C0 3C 44 FA 3F 1C 44 FD F0 3E 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 38 70 3B 44 07 5C 2F 44 38 F7 48 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 32 F6 BD 43 35 F7 72 44 89 ED 3D 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 97 F0 1D 44 6B 2E 3A 44 21 54 14 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 42 72 80 44 34 FC 74 44 28 9A 04 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //f.ReadBytes(0x1D);
                f.ReadBytes(0x5);

                //小地圖中心 偏移到遊戲地圖中心
                var x = f.ReadSingle(); //x
                var y = f.ReadSingle(); //y
                var Scale = f.ReadSingle(); // 縮放比
                Console.WriteLine($"ToMinimap: {x}/{y}/{Scale} id: {id} Pos: {f.BaseStream.Position} ");

                //計算原尺寸的中心
                float halfSize = 256.0f / Scale * 0.5f;

                // 先定義局部空間頂點（中心在 0,0）
                var localVertices = new List<float[]>
                {
                    new float[] { -halfSize, -halfSize, 0 },
                    new float[] {  halfSize, -halfSize, 0 },
                    new float[] {  halfSize,  halfSize, 0 },
                    new float[] { -halfSize,  halfSize, 0 }
                };

                // 平移到世界位置 (x, y)
                var vertices = new List<float[]>();
                foreach (var v in localVertices)
                {
                    vertices.Add(new float[] { v[0], v[1], v[2] });
                }

                // 對應 UV（假設完整貼圖 [0,1]）
                var uvs = new List<float[]>
                {
                    new float[] { 0, 0 }, // 左下
                    new float[] { 1, 0 }, // 右下
                    new float[] { 1, 1 }, // 右上
                    new float[] { 0, 1 }  // 左上
                };

                // ✅ 這裡直接存 1-based 索引（OBJ 格式）
                var indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, // 第一個三角形（對應 v1, v2, v3）
                    new int[] { 1, 3, 4 }  // 第二個三角形（對應 v1, v3, v4）
                };

                var uvIndices = new List<int[]>
                {
                    new int[] { 0, 1, 2 },
                    new int[] { 0, 2, 3 }
                };

                var normals = new List<float[]>
                {
                    new float[] { 0, 0, 1 },
                    new float[] { 0, 0, 1 }
                };

                // 法線索引也用 1-based（只有一個法線，所以全是 1）
                var normalIndices = new List<int>
                {
                    1, 1
                };

                // 建立 PartObj
                var obj = new PartObj
                {
                    Name = $"xt_minimap",
                    Vertices = vertices,
                    Uvs = uvs,
                    Indices = indices,
                    Uvindices = uvIndices,
                    Normals = normals,
                    Normalindice = normalIndices,
                    Coord = new float[] { x, y, 0 },
                };
                Mainobj = obj;
                Mainobj.Properties.Add("TextureName", "xt_minimap");
                Mainobj.Properties.Add("ID", id.ToString());
                //00 01 00 00 00 01 00 00 04 00 00 00
                f.ReadBytes(0xC);
            }
            //AA 47 49 02 DE 07 ToRoad
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x49 && flag[3] == 0x02 && flag[4] == 0xDE && flag[5] == 0x07) //起點終點檢查點復活點 start / end / rail
            {
                //輸出起點復活點 obj
                id = f.ReadInt16();
                Mainobj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "") + "_CheckPoint"; //RoadObj01
                string TypeName = "";
                PartObj lineObj = new PartObj();
                lineObj.Name = $"{Mainobj.Name}_TrackLine";
                Console.WriteLine($"ToRoad: {Mainobj.Name} id: {id} Pos: {f.BaseStream.Position} ");

                //f.ReadBoolean();
                //f.ReadBoolean();
                Console.WriteLine($"ToRoad: {f.ReadBoolean()} {f.ReadBoolean()}");

                var count1 = f.ReadInt32();
                for (int j = 0; j < count1; j++)
                {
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
                        vertices.Add(new float[] { x, y, z });
                        //Console.WriteLine($"\"{TypeName}\" = v {x} {y} {z}");
                    }

                    //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00
                    //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 02 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00
                    //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00
                    f.ReadBytes(0x10);
                    string EventName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //event:devil / slowRight / slow / 機關
                    var PointZoneCountF = f.ReadInt32();
                    if (PointZoneCountF != 0)
                    {
                        ushort[] indices = new ushort[PointZoneCountF * 3];
                        for (int m = 0; m < PointZoneCountF * 3; m++)
                        {
                            indices[m] = (ushort)(f.ReadUInt16() + 1);
                        }
                        // Triangle List 模式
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
                        faces.Add(new int[] { 1, 2, 3 });
                        faces.Add(new int[] { 2, 4, 3 });
                    }

                    Console.WriteLine($"檢查點: {obj.Name} => \"{TypeName}\" 機關: \"{EventName}\" id: {id} Value: {count1} Pos: {f.BaseStream.Position}");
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
                        lineObj.Vertices.Add(new float[] { LineX, LineY, LineZ });

                        Vector3 bx = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 by = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 bz = Vector3.Cross(bx, by);   // Forward vector
                        double yaw = Math.Atan2(bz.Y, bz.X) * 180.0 / Math.PI;

                        Console.WriteLine($"Track Line Point:{m}: x:{LineX} y:{LineY} z:{LineZ} Yaw:{yaw:F6}°");
                    }
                    //檢查點模型
                    obj.Name = $"{Mainobj.Name}_{TypeName}";
                    if (EventName != "") obj.Name += $"_{EventName}";
                    obj.Vertices = vertices;
                    obj.Indices = faces;
                    obj.Properties.Add("TextureName", "elf_water06"); //手動選個材質方便看
                    Mainobj.Child.Add(obj);
                }
                Mainobj.Child.Add(lineObj);

            }
            //AA 47 CF 02 A8 0A ToDummy
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xCF && flag[3] == 0x02 && flag[4] == 0xA8 && flag[5] == 0x0A)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Name = "ToDummy_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //start
                Console.WriteLine($"ToDummy: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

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
                        Mainobj.Properties.Add("ToDummy", PrintPropertyTree(node));
                    }
                }

                //F9 FF FF 3F FE 3F E8 BA 00 00 00 00 FE 3F E8 3A F9 FF FF 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 21 EE 98 44 53 B6 32 44 62 95 49 42 00 00 80 3F 00 00 80 3F 00 00 80 3F
                //10 FC FF BF B6 96 B3 3C 00 00 00 00 B6 96 B3 BC 10 FC FF BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 2E D0 05 44 45 63 1F 44 CE 85 F9 41 00 00 80 3F 00 00 80 3F 00 00 80 3F
                //0A B2 1C 3D 07 D0 7F BF 00 00 00 00 07 D0 7F 3F 0A B2 1C 3D 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 46 F3 94 44 D0 8C CF 44 D5 0A FA 41 00 00 80 3F 00 00 80 3F 00 00 80 3F

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                //objs.Add(obj);
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 00 03 F2 0C ReCamera
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x00 && flag[3] == 0x03 && flag[4] == 0xF2 && flag[5] == 0x0C)
            {
                id = f.ReadInt16();
                Console.WriteLine($"ReCamera: id: {id} Pos: {f.BaseStream.Position} ");
                Mainobj = StructurePRS(f);
                Mainobj.Name = "ReCamera_" + Mainobj.Name;
                //00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                f.ReadBytes(0x21);
                f.ReadBytes(0x4); //01 00 00 00
                //00 00 00 00 00 00 00 00 00 00 03 00 34 42 00 00 00 80 3F 00 00 00 7A 44 00
                //00 00 00 00 00 00 00 00 00 00 54 6A 8B 42 00 00 00 80 3F 00 00 00 7A 44 00
                //f.ReadBytes(0x19);
                var unknowf1 = f.ReadSingle();
                var b1 = f.ReadBoolean();
                var unknowf2 = f.ReadSingle();
                var b2 = f.ReadBoolean();
                var unknowf3 = f.ReadSingle();
                var b3 = f.ReadBoolean();
                var unknowf4 = f.ReadSingle();
                var b4 = f.ReadBoolean();
                var unknowf5 = f.ReadSingle();
                var b5 = f.ReadBoolean();
                Console.WriteLine($" {unknowf1}/{b1}/{unknowf2}/{b2}/{unknowf3}/{b3}/{unknowf4}/{b4}/{unknowf5}/{b5}");
            }
            //AA 47 4C 04 53 19 TrackObject
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x4C && flag[3] == 0x04 && flag[4] == 0x53 && flag[5] == 0x19)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Name = "TrackObject_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //track
                Console.WriteLine($"TrackObject: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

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
                        Mainobj.Properties.Add("TrackObject", PrintPropertyTree(PropertyList));
                    }
                }
            }
            //AA 47 D1 03 B6 14 ToItemCube
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xD1 && flag[3] == 0x03 && flag[4] == 0xB6 && flag[5] == 0x14)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Name = "ToItemCube_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ic57
                Console.WriteLine($"ToItemCube: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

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
                        Mainobj.Properties.Add("ToItemCube", PrintPropertyTree(node));
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                int ItemIndex = f.ReadInt32();
                Mainobj.Properties.Add("ItemIndex", ItemIndex.ToString());

                //objs.Add(obj);
                Console.WriteLine($"ToItemCube: {Mainobj.Name} ItemIndex: {ItemIndex}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();
            }
            //AA 47 E0 05 61 2E ToMovableObject
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xE0 && flag[3] == 0x05 && flag[4] == 0x61 && flag[5] == 0x2E)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Name = "ToMovableObject_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //mo_enemy11
                Console.WriteLine($"ToMovableObject: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        Console.WriteLine("ToMovableObjectBB: \r\n");
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var node = ParseProperty(f);
                        Console.WriteLine("ToMovableObject: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties.Add("ToMovableObject", PrintPropertyTree(node));
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                //objs.Add(obj);
                Console.WriteLine($"ToMovableObject: {Mainobj.Name}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 90 04 F8 1C ToBlackPlane
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x90 && flag[3] == 0x04 && flag[4] == 0xF8 && flag[5] == 0x1C)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Name = "ToBlackPlane_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                Console.WriteLine($"ToBlackPlane: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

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
                        Mainobj.Properties.Add("ToBlackPlane", PrintPropertyTree(node));
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                f.ReadBoolean();
                f.ReadBoolean();
                f.ReadBoolean();
                f.ReadBoolean();

                //objs.Add(obj);
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 B3 02 8E 0A ToLucci
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xB3 && flag[3] == 0x02 && flag[4] == 0x8E && flag[5] == 0x0A)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Name = "ToLucci_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //lc1110
                Console.WriteLine($"ToLucci: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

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
                        Mainobj.Properties.Add("ToLucci", PrintPropertyTree(node));
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                int index = f.ReadInt32();

                //objs.Add(obj);
                Console.WriteLine($"ToLucci: {Mainobj.Name} Index: {index}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 46 04 2A 19 ReToonRigid
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
            {
                Console.WriteLine($"ReToonRigid: {f.BaseStream.Position}");
                Mainobj = ReadMesh(f);
            }
            //AA 47 23 05 33 23 ReToonSkinned
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
            {
                Console.WriteLine($"ReToonSkinned: {f.BaseStream.Position}");
                Mainobj = ReadMesh(f, true);

                // unknow
                int count = f.ReadInt32();
                for (int j = 0; j < count; j++)
                {
                    f.ReadBytes(0x64);
                }
                f.ReadBytes(1);
            }
            //AA 47 42 04 9F 18 ReBillboard
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x42 && flag[3] == 0x04 && flag[4] == 0x9F && flag[5] == 0x18)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj = StructurePRS(f);
                Mainobj = Modelattr(f, Mainobj);
                int index = f.ReadInt32();
                Mainobj.Properties.Add("ReBillboardIndex", index.ToString());
                Mainobj.Name = "ReBillboard_" + Mainobj.Name;
                Console.WriteLine($"ReBillboard: id: {id} Pos: {f.BaseStream.Position}");

            }
            //AA 47 44 04 6F 18 ReCharacter
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x44 && flag[3] == 0x04 && flag[4] == 0x6F && flag[5] == 0x18)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());

                var obj = StructurePRS(f);
                Mainobj.Name = obj.Name;
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj, false);
                Mainobj.Name = "ReCharacter";

                //給所有面添加默認材質1.png
                Action<PartObj> traverse = null;
                traverse = p =>
                {
                    if (p.Vertices?.Count > 0) p.Properties["TextureName"] = "1";
                    p.Child?.ForEach(traverse);
                };
                traverse(Mainobj);

                var u1 = f.ReadInt32(); //0

                Console.WriteLine($"ReCharacter: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 49 02 8C 07 ReKart
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x49 && flag[3] == 0x02 && flag[4] == 0x8C && flag[5] == 0x07)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());

                var obj = StructurePRS(f);
                Mainobj.Name = obj.Name;
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj, false);
                Mainobj.Name = "ReKart";

                //給所有面添加默認材質1.png
                Action<PartObj> traverse = null;
                traverse = p =>
                {
                    if (p.Vertices?.Count > 0) p.Properties["TextureName"] = "1";
                    p.Child?.ForEach(traverse);
                };
                traverse(Mainobj);

                var u1 = f.ReadInt32(); //0

                //提取碰撞體
                var CollisionBody = new PartObj();
                CollisionBody.Name = "CollisionBody";
                float[] CollisionBody1 = { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                float[] CollisionBody2 = { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                float minX = Math.Min(CollisionBody1[0], CollisionBody2[0]);
                float maxX = Math.Max(CollisionBody1[0], CollisionBody2[0]);
                float minY = Math.Min(CollisionBody1[1], CollisionBody2[1]);
                float maxY = Math.Max(CollisionBody1[1], CollisionBody2[1]);
                float minZ = Math.Min(CollisionBody1[2], CollisionBody2[2]);
                float maxZ = Math.Max(CollisionBody1[2], CollisionBody2[2]);

                CollisionBody.Vertices = new List<float[]>
                {
                    new float[] { minX, minY, minZ }, // 0
                    new float[] { maxX, minY, minZ }, // 1
                    new float[] { maxX, maxY, minZ }, // 2
                    new float[] { minX, maxY, minZ }, // 3
                    new float[] { minX, minY, maxZ }, // 4
                    new float[] { maxX, minY, maxZ }, // 5
                    new float[] { maxX, maxY, maxZ }, // 6
                    new float[] { minX, maxY, maxZ }  // 7
                };

                CollisionBody.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, new int[] { 1, 3, 4 },
                    new int[] { 5, 7, 6 }, new int[] { 5, 8, 7 },
                    new int[] { 1, 4, 8 }, new int[] { 1, 8, 5 },
                    new int[] { 2, 6, 7 }, new int[] { 2, 7, 3 },
                    new int[] { 1, 5, 6 }, new int[] { 1, 6, 2 },
                    new int[] { 4, 3, 7 }, new int[] { 4, 7, 8 }
                };
                Mainobj.Child.Add(CollisionBody);

                //提取陰影平面
                var shadowPlane = new PartObj();
                float xMax = f.ReadSingle(); // F7 = 1.035...
                float yMin = f.ReadSingle(); // F8 = -1.317...
                float xMin = f.ReadSingle(); // F9 = -1.034...
                float yMax = f.ReadSingle(); // F10 = 1.306...
                shadowPlane.Vertices.Add(new float[] { xMin, yMax, 0f });
                shadowPlane.Vertices.Add(new float[] { xMin, yMin, 0f });
                shadowPlane.Vertices.Add(new float[] { xMax, yMax, 0f });
                shadowPlane.Vertices.Add(new float[] { xMax, yMin, 0f });
                shadowPlane.Uvs = new List<float[]>
                {
                    new float[] { 1, 0 }, // 右下
                    new float[] { 1, 1 }, // 右上
                    new float[] { 0, 0 }, // 左下
                    new float[] { 0, 1 }  // 左上
                };

                shadowPlane.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, // 第一個三角形（對應 v1, v2, v3）
                    new int[] { 4, 3, 2 }  // 第二個三角形（對應 v1, v3, v4）
                };

                shadowPlane.Uvindices = new List<int[]>
                {
                    new int[] { 0, 1, 2 },
                    new int[] { 3, 2, 1 }
                };

                shadowPlane.Normals.Add(new float[] { 0, 0, 1 });
                shadowPlane.Normals.Add(new float[] { 0, 0, 1 });
                shadowPlane.Normalindice = new List<int>{1, 1, 1, 1, 1, 1};
                shadowPlane.Name = "ShadowPlane";
                shadowPlane.Properties.Add("TextureName", "shadow");
                Mainobj.Child.Add(shadowPlane);

                Console.WriteLine($"ReKart: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 12 02 6E 07 RePet2
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x12 && flag[3] == 0x02 && flag[4] == 0x6E && flag[5] == 0x07)
            {
                id = f.ReadInt16();
                Mainobj.Properties.Add("ID", id.ToString());

                var obj = StructurePRS(f);
                Mainobj.Name = obj.Name;
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj, false);
                Mainobj.Name = "RePet2";
                var u1 = f.ReadInt32(); //0

                Console.WriteLine($"RePet2: id: {id} Pos: {f.BaseStream.Position}");
            }
            //Property
            //AA 47 81 04 AA 19 FogProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x81 && flag[3] == 0x04 && flag[4] == 0xAA && flag[5] == 0x19)
            {
                id = f.ReadInt16();
                //00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F
                var FogPropertyMode = f.ReadInt32() == 1 ? "enable" : "disable"; //D3DRS_FOGENABLE
                var FogMode = f.ReadInt32(); // Default: 1 FogVertexMode or FogTableMode
                string GetFogMode(int mode) =>
                    mode == 0 ? "D3DFOG_NONE" :
                    mode == 1 ? "D3DFOG_EXP" :
                    mode == 2 ? "D3DFOG_EXP2" :
                    mode == 3 ? "D3DFOG_LINEAR" :
                    $"Unknown({mode})";
                var FogColor = f.ReadInt32(); // 霧的顏色（32-bit ARGB）
                var FogStart = f.ReadSingle(); // 線性霧起始距離（僅 LINEAR 有效）
                var FogEnd = f.ReadSingle(); // 線性霧結束距離（僅 LINEAR 有效）
                var FogDensity = f.ReadSingle(); // 霧密度（僅 EXP / EXP2 有效）
                Console.WriteLine($"FogProperty: id: {id} Pos: {f.BaseStream.Position} value: {FogPropertyMode}/{GetFogMode(FogMode)}/{FogColor}/{FogStart}/{FogEnd}/{FogDensity}");
            }
            //AA 47 92 04 56 1A MtlProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x92 && flag[3] == 0x04 && flag[4] == 0x56 && flag[5] == 0x1A)
            {
                id = f.ReadInt16();
                //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00
                //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00 00
                //02 00 00 00 00 00 00 FF 00 00 00 FF 00 00 00 FF 00 00 80 3F 00 FF FF FF FF 00 00 00
                //00 00 00 00 00 00 00 FF FF FF FF FF E5 E5 E5 FF 00 00 20 41 00 00 00 00 FF 00 00 00
                var u1 = f.ReadInt32();
                var u2 = f.ReadInt32();
                var u3 = f.ReadInt32();
                var u4 = f.ReadSingle();
                var u5 = f.ReadSingle();
                var u6 = f.ReadBoolean();
                var u7 = f.ReadInt32();
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug1");
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug2");
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug3");
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug4");
                }
                Console.WriteLine($"MtlProperty: id: {id} Pos: {f.BaseStream.Position} value: {u1}/{u2}/{u3}/{u4}/{u5}/{u6}/{u7}");
            }
            //AA 47 05 05 9C 1F ToonProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x05 && flag[3] == 0x05 && flag[4] == 0x9C && flag[5] == 0x1F)
            {
                id = f.ReadInt16();
                //01 01 01 00 00 00 04 00 00 00 FF FF FF FF 00 00 80 3F 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 FF 00 00 00 7F

                var u1 = f.ReadByte() == 1 ? "enable":"disable"; //1
                var u2 = f.ReadByte(); //0 啟用輪廓描邊?
                int u3 = f.ReadInt32(); //1 1~3 階光照（1=只有亮/暗兩級）
                int u4 = f.ReadInt32(); //4 描邊粗細（像素單位，4 很常見）
                int u5 = f.ReadInt32(); //-1 可能是舊版顏色，現已被覆蓋
                var u6 = f.ReadSingle(); //1 整體亮度增益（1.0 = 正常）
                var u7 = f.ReadSingle(); //0.015625 輪廓檢測閾值（0.0 = 最敏感）
                var u8 = f.ReadInt32(); //2 先畫背面（描邊），再畫正面
                var u9 = f.ReadInt32(); //flags?
                var ARGB = f.ReadInt32(); //ARGB 0xFF000000 = 黑色描邊
                var u10 = f.ReadSingle(); //透明度?
                Console.WriteLine($"ToonProperty: value: {u1}/{u2}/{u3}/{u4}/{u5}/{u6}/{u7}/{u8}/{u9}/{ARGB}/{u10} id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 FC 04 4B 1F WireProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xFC && flag[3] == 0x04 && flag[4] == 0x4B && flag[5] == 0x1F)
            {
                id = f.ReadInt16();
                var FillMode = f.ReadByte();//00
                string GetFillMode(int mode) =>
                    mode == 0 ? "FillPoint" :
                    mode == 1 ? "Wireframe" :
                    mode == 2 ? "Solid" :
                    $"Unknown({mode})";

                Console.WriteLine($"WireProperty: Id: {id} Mode: {GetFillMode(FillMode)} Pos: {f.BaseStream.Position}");
            }
            //AA 47 DC 04 E9 1D ZBufProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xDC && flag[3] == 0x04 && flag[4] == 0xE9 && flag[5] == 0x1D)
            {
                id = f.ReadInt16();
                //04 00 00 00 00
                //04 00 00 00 01
                var DepthFunction = f.ReadInt32();
                var EnableDepthWrite = f.ReadBoolean();
                string GetDepthFunctionMode(int mode) =>
                    mode == 1 ? "Never" :
                    mode == 2 ? "Less" :
                    mode == 3 ? "Equal" :
                    mode == 4 ? "LessEqual" :
                    mode == 5 ? "Greater" :
                    mode == 6 ? "NotEqual" :
                    mode == 7 ? "GreaterEqual" :
                    mode == 8 ? "Always" :
                    $"Unknown({mode})";
                Console.WriteLine($"ZBufProperty: Id: {id} Value: {GetDepthFunctionMode(DepthFunction)}/{EnableDepthWrite} Pos: {f.BaseStream.Position}");
            }
            //BB 47
            else if (flag[0] == 0xBB && flag[1] == 0x47)
            {
                f.BaseStream.Seek(-0x4,SeekOrigin.Current);
                Console.WriteLine($"複用資源 暫不處理 {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} Pos: {f.BaseStream.Position}");
                id = f.ReadInt16();
            }
            // 未知对象类型，输出警告信息
            else
            {
                Console.WriteLine($"Track未知对象类型: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} Pos: {f.BaseStream.Position - 6}");
                Console.WriteLine();
            }
            return Mainobj;
        }
        private static PartObj Modelattr(BinaryReader f, PartObj obj, bool IsGroup = true)
        {
            try
            {
                //解析類型
                if (IsGroup)
                {
                    Console.WriteLine($"開始解析{obj.Name}屬性 Pos: {f.BaseStream.Position}");
                    f.ReadBytes(0x21);
                    f.ReadByte();//01

                    //AA 47 67 05 0D 25 VisTontroller 控制物件顯示/隱藏、遮擋、事件觸發可視化
                    if (f.ReadBoolean())//0
                    {
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 2A 04 00 00
                        f.ReadBytes(0x20);
                        Console.WriteLine($"VisTontroller: {obj.Name} id: {id} Pos: {f.BaseStream.Position}");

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
                            int BoolKeyDataType = f.ReadInt32();//NoEasing = 3,
                            int count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                f.ReadInt32();//E8 03 00 00
                                f.ReadBoolean();//00 / 01
                            }
                            Console.WriteLine($" BoolKeyDataType: {BoolKeyDataType} count: {count}");

                        }
                    }

                    bool is1 = f.ReadBoolean();
                    //var objAnimation = new StringBuilder();
                    //AA 47 2A 05 4B 22 PRSTontroller 控制物件位置、旋轉、縮放（動畫）
                    if (is1) //1
                    {
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 D0 07 00 00
                        //00 00 00 00 00 00 00 00 00 00 00 00 2D 30 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00
                        var u1 = f.ReadInt32();
                        var _loopCount = f.ReadInt32();
                        var u3 = f.ReadInt32();
                        var u4 = f.ReadInt32();
                        var u5 = f.ReadSingle();
                        var u6 = f.ReadInt32();
                        var startTime = f.ReadInt32();
                        var endTime = f.ReadInt32();
                        Console.WriteLine($"PRSTontrollerHeader: {obj.Name} id: {id} Value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                        obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerHeader_{u1}", _loopCount, u3, u4, u5, u6, startTime, endTime));
                    }
                    bool is2 = f.ReadBoolean();
                    //PRSTontrollerPosition 移動動畫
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
                            case 3: //RawVector3KeyframeData
                                for (int i = 0; i < count; i++)
                                {
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    Console.WriteLine($"PRSTontrollerPosition: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                    obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, 0, 0, 0));
                                }
                                break;
                            case 1: //LinearVector3KeyframeData
                                for (int i = 0; i < count; i++)
                                {
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    Console.WriteLine($"PRSTontrollerPosition: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                    obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, 0, 0, 0));
                                }
                                break;
                            case 0: //CubicVector3KeyframeData
                                for (int i = 0; i < count; i++)
                                {
                                    //00 00 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //9A 02 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                    //35 05 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //f.ReadBytes(0x28);
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    var u1 = f.ReadSingle();
                                    var u2 = f.ReadSingle();
                                    var u3 = f.ReadSingle();
                                    var u4 = f.ReadInt32();
                                    var u5 = f.ReadInt32();
                                    var u6 = f.ReadInt32();
                                    Console.WriteLine($"PRSTontrollerPosition{type}: {obj.Name} Id: {id} x: {x} y:{y} z:{z} value:{u1}/{u2}/{u3}/{u4}/{u5}/{u6} Pos: {f.BaseStream.Position}");
                                    obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, u1, u2, u3));
                                }
                                break;
                            default:
                                Console.WriteLine($"NEW CASE PRSTontrollerPosition??");
                                break;
                        }

                        //Console.WriteLine($"PRSTontroller2.1: {obj.Name} Id: {id} Value: {count} Switch: {type} Pos: {f.BaseStream.Position}");
                    }

                    bool is3 = f.ReadBoolean();
                    //PRSTontroller旋轉動畫
                    if (is3) //3
                    {
                        f.ReadBytes(0x2);//AA 27
                        id = f.ReadInt16();
                        //04 00 00 00 02 00 00 00 00 00 00 00 08 00 00 00 3D 00 00 00 47 00 00 00 FF FF FF FF 00 00 00 00 04 00 00 00 00 00 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 0A 1A 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 15 34 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 2A 68 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 00 00 00 00 04 00 00 00 00 00 00 00 FE FF 7F 33 00 00 00 00 00 00 00 00 0A 1A 00 00 FE FF 7F 33 00 00 00 80 2D E5 90 B4 15 34 00 00 B8 C5 61 B4 2D E5 90 B4 00 00 00 00 2A 68 00 00 B8 C5 61 B4 00 00 00 80 00 00 00 00 00 00 00 00 04 00 00 00 00 00 00 00 4A 7B FB 40 00 00 00 80 59 09 C9 3F 0A 1A 00 00 9E DF 16 41 59 09 C9 3F 08 13 C9 3F 15 34 00 00 98 01 30 41 08 13 C9 3F 44 0E 49 40 2A 68 00 00 90 45 62 41 44 0E 49 40 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00 00 2A 68 00 00 00 00 00 00 00 00 00 00 00 00
                        //04 00 00 00 02 00 00 00 00 00 00 00 3F 00 00 00 00 00 00 00 4E 00 6F 00 64 00 65 00 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 6C 09 C9 40 0A 1A 00 00 DA 0F C9 40 6C 09 C9 40 00 00 00 80 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00 0A 1A 00 00 00 00 00 00 00 00 00 80 00 00 00 00 00 00 00 00 02 00 00 00 00 00 00 00 A1 A5 4E 40 00 00 00 80 00 00 00 00 0A 1A 00 00 A1 A5 4E 40 00 00 00 80 00 00 00 00
                        //04 00 00 00 02 00 00 00 00 00 00 00 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 00 00 00 00
                        //01 00 00 00 D1 00 00 00 00 00 00 00 2E E5 71 3F 63 69 05 3D A6 28 CB 3D 67 D9 9E BE 21 00 00 00
                        int type = f.ReadInt32();
                        switch (type)
                        {
                            case 4: //旋轉動畫關鍵幀 歐拉角
                                {
                                    f.ReadBytes(0x8); //02 00 00 00 00 00 00 00
                                    var keyword = f.ReadBytes(0x10); //關鍵字 浮點數和字符都有可能
                                    Console.WriteLine($"PRSTontrollerAngleKey: \"{Encoding.Unicode.GetString(keyword).Replace("\0", "")}\" \"{BitConverter.ToString(keyword).Replace("-", " ")}\"");
                                    ParseRotateKeyframes("PRSTontrollerAngleAxisX");//CubicFloatKeyframeAxisX
                                    ParseRotateKeyframes("PRSTontrollerAngleAxisY");//CubicFloatKeyframeAxisY
                                    ParseRotateKeyframes("PRSTontrollerAngleAxisZ");//CubicFloatKeyframeAxisZ
                                    void ParseRotateKeyframes(string name)
                                    {
                                        type = f.ReadInt32();
                                        var count = f.ReadInt32();
                                        switch (type)
                                        {
                                            case 0: //CubicIntKeyframeData
                                                for (int i = 0; i < count; i++)
                                                {
                                                    var frame = f.ReadInt32();
                                                    float value = f.ReadSingle();
                                                    float left = f.ReadSingle();
                                                    float right = f.ReadSingle();
                                                    Console.WriteLine($"{name}_{type}: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} left:{left,10:F6} right:{right,10:F6} Pos: {f.BaseStream.Position}");
                                                    obj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, left, right, 0, 0, 0));
                                                }
                                                break;
                                            case 1: //LinearIntKeyframeData
                                                for (int i = 0; i < count; i++)
                                                {
                                                    var frame = f.ReadInt32();
                                                    var value = f.ReadSingle();
                                                    Console.WriteLine($"{name}: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} Pos: {f.BaseStream.Position}");
                                                    obj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, 0, 0, 0, 0, 0));
                                                }
                                                break;
                                            case 2: //RawIntKeyframeData
                                                for (int i = 0; i < count; i++)
                                                {
                                                    var frame = f.ReadInt32();
                                                    var value = f.ReadSingle();
                                                    Console.WriteLine($"{name}: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} Pos: {f.BaseStream.Position}");
                                                    obj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, 0, 0, 0, 0, 0));
                                                }
                                                break;
                                            case 3: //NoEasingIntKeyframeData
                                                for (int i = 0; i < count; i++)
                                                {
                                                    var frame = f.ReadInt32();
                                                    var value = f.ReadSingle();
                                                    Console.WriteLine($"{name}: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} Pos: {f.BaseStream.Position}");
                                                    obj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, 0, 0, 0, 0, 0));
                                                }
                                                break;
                                            default:
                                                Console.WriteLine($"NEW CASE PRSTontrollerAngle??");
                                                Console.ReadLine();
                                                break;
                                        }
                                    } 
                                    
                                    break;
                                }
                            case 1: //旋轉動畫 四元數  0 1 3都是如此
                                {
                                    var count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        var frame = f.ReadInt32();
                                        var x = f.ReadSingle();
                                        var y = f.ReadSingle();
                                        var z = f.ReadSingle();
                                        var w = f.ReadSingle();
                                        Console.WriteLine($"PRSTontrollerAngleQuaternion: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} W:{w,10:F6} Pos: {f.BaseStream.Position}");
                                        obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerAngleQuaternion_{type}", frame, x, y, z, w, 0, 0));
                                    }
                                    break;
                                }
                            default:
                                Console.WriteLine($"!!!NEW CASE PRSTontrollerAngle?? type: {type} Pos: {f.BaseStream.Position}");
                                Console.ReadLine();
                                break;
                        }

                    }
                    //PRSTontrollerScale 縮放動畫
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
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    Console.WriteLine($"PRSTontrollerScale_{type}: {obj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                    obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerScale_{type}", frame, x, y, z, 0, 0, 0));
                                }
                                break;
                            case 0:
                                for (int i = 0; i < count; i++)
                                {
                                    //00 00 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //9A 02 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                    //35 05 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                    //f.ReadBytes(0x28);

                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    var u1 = f.ReadSingle();
                                    var u2 = f.ReadSingle();
                                    var u3 = f.ReadSingle();
                                    var u4 = f.ReadInt32();
                                    var u5 = f.ReadInt32();
                                    var u6 = f.ReadInt32();
                                    Console.WriteLine($"PRSTontrollerScale_{type}: {obj.Name} Id: {id} x: {x} y:{y} z:{z} value:{u1}/{u2}/{u3}/{u4}/{u5}/{u6} Pos: {f.BaseStream.Position}");
                                    obj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerScale_{type}", frame, x, y, z, u1, u2, u3));
                                }
                                break;
                            default:
                                Console.WriteLine($"!!!NEW CASE PRSTontrollerScale?? type: {type} Pos: {f.BaseStream.Position}");
                                Console.ReadLine();
                                break;
                        }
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

                        //var frame = f.ReadInt32();
                        //var x = f.ReadSingle();
                        //var y = f.ReadSingle();
                        //var z = f.ReadSingle();
                        //var u1 = f.ReadSingle();
                        //var u2 = f.ReadSingle();
                        //var u3 = f.ReadSingle();
                        //var u4 = f.ReadInt32();
                        //var u5 = f.ReadInt32();
                        //var u6 = f.ReadInt32();
                    }


                    //00 00 00 00 00 00 00 00 00 00 00 00 2A 68 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                    //00 00 00 00 09 1A 00 00 00 00 00 00 0A 1A 00 00 00 00 00 00 0A 1A 00 00 00 00 00 00 00 00 00 00 00 00
                    //f.ReadBytes(0x7);
                    if (f.ReadBoolean()) //5
                    {
                        //_fogProperty
                        AA47Select(f);
                    }
                    if (f.ReadBoolean()) //6
                    {
                        //_mtlProperty
                        AA47Select(f);
                    }
                    if (f.ReadBoolean()) //7
                    {
                        //_texProperty
                        AA47Select(f);
                    }
                    if (f.ReadBoolean()) //8
                    {
                        //_toonProperty
                        AA47Select(f);
                    }
                    if (f.ReadBoolean()) //9
                    {
                        //_wireProperty
                        AA47Select(f);
                    }
                    if (f.ReadBoolean()) //10
                    {
                        //AA 47 DC 04 E9 1D ZBufProperty
                        AA47Select(f);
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
                            obj.Properties.Add("ToLucci", PrintPropertyTree(PropertyList));
                        }
                        else
                        {
                            Console.WriteLine($"!!!Error PropertyList: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                    }

                    //檢查一下
                    //CheckDataEndCode:
                    //byte[] bytes = f.ReadBytes(0xE);
                    //f.BaseStream.Seek(-0xE, SeekOrigin.Current);
                    //if ((bytes[0] == 0xAA && bytes[1] == 0x47) || (bytes[0] == 0xBB && bytes[1] == 0x27))
                    //{
                    //    Console.WriteLine($"-----Mesh 屬性解析正確 Pos: {f.BaseStream.Position}");
                    //}
                    //else if (bytes[4] == 0xAA && bytes[5] == 0x47)
                    //{
                    //    Console.WriteLine($"-----Mesh 偏移 0x4 Pos: {f.BaseStream.Position}");
                    //    f.ReadBytes(0x4);
                    //}
                    //else if (bytes[8] == 0xAA && bytes[9] == 0x47)
                    //{
                    //    Console.WriteLine($"-----Mesh 偏移 X8 Pos: {f.BaseStream.Position}");
                    //    f.ReadBytes(0x8);
                    //}
                    //else if (bytes[2] == 0x80 && bytes[3] == 0x3F)
                    //{
                    //    //sky應該返回到父級dummy 偷懶了
                    //    Console.WriteLine($"-----Sky 屬性解析正確 Pos: {f.BaseStream.Position}");
                    //}
                    //else
                    //{
                    //    Console.WriteLine($"wtf: {string.Join(" ", bytes.Select(b => b.ToString("X2")))} Pos: {f.BaseStream.Position}");
                    //    Console.WriteLine();
                    //}
                }
                else
                {
                    f.ReadBytes(0x21);
                    var unknow1 = f.ReadInt16();
                    if (f.ReadBoolean()) // 1
                    {
                        Console.WriteLine("DEBUG_1_visTontroller");
                    }
                    if (f.ReadBoolean()) // 2
                    {
                        Console.WriteLine("DEBUG_2_prsTontroller");
                    }
                    //後面可能有13個bool

                    if (f.ReadBoolean()) // 3 AlphaProperty
                    {
                        //AA 47 4B 05 59 23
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
                            string GetBlendArg(int mode) =>
                                mode == 1 ? "Zero" :
                                mode == 2 ? "One" :
                                mode == 3 ? "SourceColor" :
                                mode == 4 ? "InverseSourceColor" :
                                mode == 5 ? "SourceAlpha" :
                                mode == 6 ? "InverseSourceAlpha" :
                                mode == 7 ? "DestinationAlpha" :
                                mode == 8 ? "InverseDestinationAlpha" :
                                mode == 9 ? "DestinationColor" :
                                mode == 10 ? "InverseDestinationColor" :
                                mode == 11 ? "SourceAlphaSaturate" :
                                mode == 12 ? "BothSourceAlpha" :
                                mode == 13 ? "BothInverseSourceAlpha" :
                                mode == 14 ? "BlendFactor" :
                                mode == 15 ? "InverseBlendFactor" :
                                mode == 16 ? "SourceColor2" :
                                mode == 17 ? "InverseSourceColor2" :
                                $"Unknown({mode})";

                            Console.WriteLine($"AlphaProperty: \r\n Name: {obj.Name}\r\n id: {id}\r\n UseBlend: {UseBlend}\r\n SourceColorFactor: {GetBlendArg(SourceColorFactor)}\r\n DestinationColorFactor: {GetBlendArg(SourceColorFactor)}\r\n UseAlpha: {UseAlpha}\r\n AlphaFunction: {AlphaFunction}\r\n AlphaRef: {AlphaRef}");
                        }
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
                            //D3D12_CULL_MODE  不渲染的面
                            string GetCullMode(int mode) =>
                                mode == 1 ? "None" :
                                mode == 2 ? "Front" :
                                mode == 3 ? "Back" :
                                $"Unknown({mode})";
                            int CullMode = f.ReadInt32();
                            Console.WriteLine($"BackFaceProperty: {obj.Name} id: {id} Pos: {f.BaseStream.Position} D3D12_CULL_MODE: {GetCullMode(CullMode)}");
                        }
                    }
                    if (f.ReadBoolean()) // 5
                    {
                        //AA 47 81 04 AA 19 FogProperty
                        AA47Select(f);
                    }
                    if (f.ReadBoolean()) // 6
                    {
                        //AA 47 92 04 56 1A MtlProperty
                        AA47Select(f);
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
                            //Console.WriteLine($"Copy Texture Id: {id} Value: {BitConverter.ToString(f.ReadBytes(0x8))}");
                            //goto CheckDataEndCode; //直接解析結束
                            Console.WriteLine($"Copy Texture Id: {id}");
                        }
                        //AA 47 96 04 79 1A TexProperty
                        else if (type[0] == 0xAA && type[1] == 0x47 && type[2] == 0x96 && type[3] == 0x04 && type[4] == 0x79 && type[5] == 0x1A)
                        {
                            //AA 47 96 04 79 1A 7F 03 01 00 00 00 01 BB 27 C8 00 01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                            id = f.ReadInt16();
                            var D3DTextureOp = f.ReadInt32();
                            string GetTextureOp(int mode) =>
                                mode == 1 ? "Disable" :
                                mode == 2 ? "SelectARG1" :
                                mode == 3 ? "SelectARG2" :
                                mode == 4 ? "Modulate" :
                                mode == 5 ? "Modulate2X" :
                                mode == 6 ? "Modulate4X" :
                                mode == 7 ? "Add" :
                                mode == 8 ? "AddSIGNED" :
                                mode == 9 ? "AddSIGNED2X" :
                                mode == 10 ? "Subtract" :
                                mode == 11 ? "AddSMOOTH" :
                                mode == 12 ? "BlendDiffuseAlpha" :
                                mode == 13 ? "BlendTextureAlpha" :
                                mode == 14 ? "BlendFACTORAlpha" :
                                mode == 15 ? "BlendTextureAlphaPM" :
                                mode == 16 ? "BlendCurrentAlpha" :
                                mode == 17 ? "PreModulate" :
                                mode == 18 ? "ModulateAlphaAddColor" :
                                mode == 19 ? "ModulateColorAddAlpha" :
                                mode == 20 ? "ModulateINVAlphaAddColor" :
                                mode == 21 ? "ModulateINVColorAddAlpha" :
                                mode == 22 ? "BumpENVMAP" :
                                mode == 23 ? "BumpEnvMapluminance" :
                                mode == 24 ? "DotProduct3" :
                                mode == 25 ? "MultiplyAdd" :
                                mode == 26 ? "Lerp" :
                                $"Unknown({mode})";
                            Console.WriteLine($"TexProperty: {obj.Name} id: {id} Pos: {f.BaseStream.Position} D3DTextureOp: {GetTextureOp(D3DTextureOp)}");

                            //有5個bool 並且到00 00 80 3F 結束
                            if (f.ReadBoolean()) //7.0
                            {
                                //AA 27
                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    var MeshId = f.ReadInt16();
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
                                    var MeshId = f.ReadInt16();
                                    var TextureName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ad_ballon
                                    obj.Properties.Add("TextureName", TextureName);
                                    obj.Properties.Add("TextureID", id.ToString());//給BB 27 材質複用
                                    TextureList[MeshId] = TextureName;//給BB 27 材質複用
                                    TextureList[id] = TextureName;//給BB 47 材質複用

                                    Console.WriteLine($"TextureName: {TextureName} Id: {id} Pos: {f.BaseStream.Position} Value: {null}");

                                }
                            }
                            var uMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                            var vMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                            var MinFilter = f.ReadInt32(); // MINFILTER if == 3, MAXANISOTROPY = u9
                            var MagFilter = f.ReadInt32();
                            var MipFilter = f.ReadInt32();
                            var MaxAnisotropy = f.ReadInt32();
                            string GetUVMode(int mode) =>
                                mode == 1 ? "Wrap" :
                                mode == 2 ? "Mirror" :
                                mode == 3 ? "Clamp" :
                                mode == 4 ? "Border" :
                                mode == 5 ? "MirrorOnce" :
                                $"Unknown({mode})";
                            string GetTextureFilter(int mode) =>
                                mode == 0 ? "None" :
                                mode == 1 ? "Point" :
                                mode == 2 ? "Linear" :
                                mode == 3 ? "Anisotropic" :
                                mode == 6 ? "PyramidalQuad" :
                                mode == 7 ? "GaussianQuad" :
                                mode == 8 ? "ConvolutionMono" :
                                $"Unknown({mode})";
                            Console.WriteLine($"TextureMode: {obj.Name} Id: {id} Pos: {f.BaseStream.Position} U: {GetUVMode(uMode)} V: {GetUVMode(vMode)} Filter: {GetTextureFilter(MinFilter)}/{GetTextureFilter(MagFilter)}/{GetTextureFilter(MipFilter)}/{GetTextureFilter(MaxAnisotropy)}");

                            //TextureOffsetXTontroller
                            if (f.ReadBoolean()) //7.1 
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                var u1 = f.ReadInt32();
                                var _loopCount = f.ReadInt32();
                                var u3 = f.ReadInt32();
                                var u4 = f.ReadInt32();
                                var u5 = f.ReadSingle();
                                var u6 = f.ReadInt32();
                                var startTime = f.ReadInt32();
                                var endTime = f.ReadInt32();

                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    //Cubic = 0,
                                    //Linear = 1,
                                    //CubicAlt = 2,
                                    //NoEasing = 3,
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3://NoEasingFloatKeyframe
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 2://CubicAltFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float x1 = f.ReadSingle();
                                                float x2 = f.ReadSingle();
                                                float x3 = f.ReadSingle();
                                            }
                                            break;
                                        case 1://LinearFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 0://CubicFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                //f.ReadBytes(0x10);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float leftSlop = f.ReadSingle();
                                                float rightSlop = f.ReadSingle();
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TextureOffsetXTontroller: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                            }
                            //TextureOffsetYTontroller
                            if (f.ReadBoolean()) //7.2
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                var u1 = f.ReadInt32();
                                var _loopCount = f.ReadInt32();
                                var u3 = f.ReadInt32();
                                var u4 = f.ReadInt32();
                                var u5 = f.ReadInt32();
                                var u6 = f.ReadInt32();
                                var startTime = f.ReadInt32();
                                var endTime = f.ReadInt32();

                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    //Cubic = 0,
                                    //Linear = 1,
                                    //CubicAlt = 2,
                                    //NoEasing = 3,
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3://NoEasingFloatKeyframe
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 2://CubicAltFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float x1 = f.ReadSingle();
                                                float x2 = f.ReadSingle();
                                                float x3 = f.ReadSingle();
                                            }
                                            break;
                                        case 1://LinearFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 0://CubicFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                //f.ReadBytes(0x10);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float leftSlop = f.ReadSingle();
                                                float rightSlop = f.ReadSingle();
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
                                    id = f.ReadInt16();

                                    Console.WriteLine($"error1");

                                }
                                Console.WriteLine($"TextureOffsetYTontroller: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                            }
                            if (f.ReadBoolean()) //7.3
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                var u1 = f.ReadInt32();
                                var _loopCount = f.ReadInt32();
                                var u3 = f.ReadInt32();
                                var u4 = f.ReadInt32();
                                var u5 = f.ReadInt32();
                                var u6 = f.ReadInt32();
                                var startTime = f.ReadInt32();
                                var endTime = f.ReadInt32();

                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3://NoEasingFloatKeyframe
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 2://CubicAltFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float x1 = f.ReadSingle();
                                                float x2 = f.ReadSingle();
                                                float x3 = f.ReadSingle();
                                            }
                                            break;
                                        case 1://LinearFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 0://CubicFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                //f.ReadBytes(0x10);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float leftSlop = f.ReadSingle();
                                                float rightSlop = f.ReadSingle();
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TextureOffsetTontroller1: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                            }
                            if (f.ReadBoolean()) //7.4
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                var u1 = f.ReadInt32();
                                var _loopCount = f.ReadInt32();
                                var u3 = f.ReadInt32();
                                var u4 = f.ReadInt32();
                                var u5 = f.ReadInt32();
                                var u6 = f.ReadInt32();
                                var startTime = f.ReadInt32();
                                var endTime = f.ReadInt32();

                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3://NoEasingFloatKeyframe
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 2://CubicAltFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float x1 = f.ReadSingle();
                                                float x2 = f.ReadSingle();
                                                float x3 = f.ReadSingle();
                                            }
                                            break;
                                        case 1://LinearFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 0://CubicFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                //f.ReadBytes(0x10);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float leftSlop = f.ReadSingle();
                                                float rightSlop = f.ReadSingle();
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TextureOffsetTontroller2: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");

                            }
                            if (f.ReadBoolean()) //7.5
                            {
                                //AA 47 2B 06 FF 2F FloatTontroller
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                                var u1 = f.ReadInt32();
                                var _loopCount = f.ReadInt32();
                                var u3 = f.ReadInt32();
                                var u4 = f.ReadInt32();
                                var u5 = f.ReadInt32();
                                var u6 = f.ReadInt32();
                                var startTime = f.ReadInt32();
                                var endTime = f.ReadInt32();

                                type = f.ReadBytes(0x2);
                                if (type[0] == 0xBB && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                }
                                else if (type[0] == 0xAA && type[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3://NoEasingFloatKeyframe
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 2://CubicAltFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float x1 = f.ReadSingle();
                                                float x2 = f.ReadSingle();
                                                float x3 = f.ReadSingle();
                                            }
                                            break;
                                        case 1://LinearFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 0://CubicFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                //f.ReadBytes(0x10);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float leftSlop = f.ReadSingle();
                                                float rightSlop = f.ReadSingle();
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                                Console.WriteLine($"TextureOffsetTontroller3: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                            }
                            var TextureAlpha = f.ReadSingle();
                            //不正常檢查
                            if (TextureAlpha > 1 || TextureAlpha < -1)
                            {
                                Console.WriteLine($"  00 00 80 3F: {TextureAlpha}");
                            }
                            //AlphaTontroller
                            if (f.ReadBoolean()) // 8 FloatTontroller
                            {
                                //AA 47 2B 06 FF 2F 72 00 00 00 00 00 D8 10 00 7C 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 AA 27 32 00
                                //AA 47 2B 06 FF 2F 18 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 AA 27 09 00
                                //AA 47 2B 06 FF 2F 64 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 29 07 00 00 BB 27 09 00
                                f.ReadBytes(0x6);
                                id = f.ReadInt16();
                                var u1 = f.ReadInt32();
                                var _loopCount = f.ReadInt32();
                                var u3 = f.ReadInt32();
                                var u4 = f.ReadInt32();
                                var u5 = f.ReadInt32();
                                var u6 = f.ReadInt32();
                                var startTime = f.ReadInt32();
                                var endTime = f.ReadInt32();
                                Console.WriteLine($"AlphaTontroller: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos:{f.BaseStream.Position}");

                                //AA 27 / BB 27
                                byte[] check = f.ReadBytes(0x2);
                                if (check[0] == 0xBB && check[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    Console.WriteLine($"MeshName8.BB: {obj.Name} Value: {null} Pos:{f.BaseStream.Position}");
                                }
                                else if (check[0] == 0xAA && check[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                    {
                                        case 3://NoEasingFloatKeyframe
                                            int count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 2://CubicAltFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float x1 = f.ReadSingle();
                                                float x2 = f.ReadSingle();
                                                float x3 = f.ReadSingle();
                                            }
                                            break;
                                        case 1://LinearFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //f.ReadBytes(0x8);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                            }
                                            break;
                                        case 0://CubicFloatKeyframe
                                            count = f.ReadInt32();
                                            for (int i = 0; i < count; i++)
                                            {
                                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                                //f.ReadBytes(0x10);
                                                int time = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float leftSlop = f.ReadSingle();
                                                float rightSlop = f.ReadSingle();
                                            }
                                            break;
                                        default:
                                            Console.WriteLine("!!! new case??");
                                            f.ReadBytes(0x20);
                                            break;
                                    }
                                }
                            }

                            //Property
                            if (f.ReadBoolean()) //9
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
                                    Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                                }
                                else
                                {
                                    Console.WriteLine($"wtf3Name: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                                }
                            }
                        }
                        // AA 47 34 06 67 30 ColorTontroller
                        else if (type[0] == 0xAA && type[1] == 0x47 && type[2] == 0x34 && type[3] == 0x06 && type[4] == 0x67 && type[5] == 0x30)
                        {
                            id = f.ReadInt16();
                            //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 1D 09 00 00
                            var u1 = f.ReadInt32();
                            var _loopCount = f.ReadInt32();
                            var u3 = f.ReadInt32();
                            var u4 = f.ReadInt32();
                            var u5 = f.ReadInt32();
                            var u6 = f.ReadInt32();
                            var startTime = f.ReadInt32();
                            var endTime = f.ReadInt32();

                            Console.WriteLine($"ColorTontroller: {obj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos:{f.BaseStream.Position}");

                            //AA 27 / BB 27
                            var check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                            }
                            else if (check[0] == 0xAA && check[1] == 0x27)
                            {
                                id = f.ReadInt16();
                                switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                                {
                                    case 3://NoEasingFloatKeyframe
                                        int count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //f.ReadBytes(0x8);
                                            int time = f.ReadInt32();
                                            float value = f.ReadSingle();
                                        }
                                        break;
                                    case 2://CubicAltFloatKeyframe
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //f.ReadBytes(0x8);
                                            int time = f.ReadInt32();
                                            float value = f.ReadSingle();
                                            float x1 = f.ReadSingle();
                                            float x2 = f.ReadSingle();
                                            float x3 = f.ReadSingle();
                                        }
                                        break;
                                    case 1://LinearFloatKeyframe
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //f.ReadBytes(0x8);
                                            int time = f.ReadInt32();
                                            float value = f.ReadSingle();
                                        }
                                        break;
                                    case 0://CubicFloatKeyframe
                                        count = f.ReadInt32();
                                        for (int i = 0; i < count; i++)
                                        {
                                            //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                            //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                            //f.ReadBytes(0x10);
                                            int time = f.ReadInt32();
                                            float value = f.ReadSingle();
                                            float leftSlop = f.ReadSingle();
                                            float rightSlop = f.ReadSingle();
                                        }
                                        break;
                                    default:
                                        Console.WriteLine("!!! new case??");
                                        f.ReadBytes(0x20);
                                        break;
                                }

                            }

                            //Property
                            if (f.ReadBoolean()) //9
                            {
                                //AA 27 / BB 27
                                check = f.ReadBytes(0x2);
                                if (check[0] == 0xBB && check[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                }
                                else if (check[0] == 0xAA && check[1] == 0x27)
                                {
                                    id = f.ReadInt16();
                                    var PropertyList = ParseProperty(f);
                                    Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                                }
                                else
                                {
                                    Console.WriteLine($"wtf3Name: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                                }
                            }
                        }
                    }
                    //基本確定結尾 8字節
                    //00 00 00 00 00 00 00 00
                    //00 00 00 00 00 00 FA 45
                    //ToonProperty
                    if (f.ReadBoolean())
                    {
                        AA47Select(f);
                    }
                    //WireProperty
                    if (f.ReadBoolean())
                    {
                        AA47Select(f);
                    }
                    //ZBufProperty
                    if (f.ReadBoolean())
                    {
                        AA47Select(f);
                    }

                    //_additionalProp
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
                            Console.WriteLine($"_additionalProp: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        }
                        else
                        {
                            Console.WriteLine($"_additionalProp: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
                        }
                    }

                    //-----------------------------------------解析結束 已經到達AA 27 模型
                    //檢查是否文件結尾
                    if (f.BaseStream.Position >= f.BaseStream.Length) return obj;
                    if (f.BaseStream.Length - f.BaseStream.Position < 60) return obj;

                    byte[] bytes = f.ReadBytes(0x60);
                    f.BaseStream.Seek(-0x60, SeekOrigin.Current);

                    if ((bytes[4] == 0xAA && bytes[5] == 0x27) || (bytes[4] == 0xBB && bytes[5] == 0x27))
                    {
                        var babo = f.ReadSingle();
                        Console.WriteLine($"-----Mesh 屬性解析正確----27 value: {babo} Pos: {f.BaseStream.Position}");
                    }
                    else if((bytes[0] == 0xAA && bytes[1] == 0x27) || (bytes[0] == 0xBB && bytes[1] == 0x27))
                    {
                        Console.WriteLine($"-----Mesh 屬性解析正確----27 Pos: {f.BaseStream.Position}");
                    }
                    else if((bytes[4] == 0xAA && bytes[5] == 0x47) || (bytes[4] == 0xBB && bytes[5] == 0x47))
                    {
                        var babo = f.ReadSingle();
                        Console.WriteLine($"-----Mesh 屬性解析正確--47 value: {babo} Pos: {f.BaseStream.Position}");
                    }
                    else if ((bytes[0] == 0xAA && bytes[1] == 0x47) || (bytes[0] == 0xBB && bytes[1] == 0x47))
                    {
                        Console.WriteLine($"-----Mesh 屬性解析正確--47 Pos: {f.BaseStream.Position}");
                    }
                    else if (bytes[4] == 0xAA && bytes[5] == 0x27)
                    {
                        var babo = f.ReadSingle();
                        Console.WriteLine($"-----Mesh 偏移 0x4 value: {babo} Pos: {f.BaseStream.Position}");
                        f.ReadBytes(0x4);
                    }
                    else if (bytes[12] == 0xAA && bytes[13] == 0x27)
                    {
                        var babo = f.ReadSingle();
                        var babo2 = f.ReadSingle();
                        Console.WriteLine($"-----Mesh 偏移 X8 value: {babo}/{babo2} Pos: {f.BaseStream.Position}");
                    }
                    //檢查組結尾數據 00 00 80 3F 
                    else if (bytes[93] == 0xEE && bytes[94] == 0xE3 && bytes[95] == 0x6C)
                    {
                        Console.WriteLine($"-----檢查組結尾數據 數據有點不正確 Pos: {f.BaseStream.Position}");
                    }
                    //檢查組結尾數據 00 00 80 3F + 0x4
                    else if (bytes[89] == 0xEE && bytes[90] == 0xE3 && bytes[91] == 0x6C)
                    {
                        Console.WriteLine($"-----檢查組結尾數據 Pos: {f.BaseStream.Position}");
                        //f.BaseStream.Seek(-0x4, SeekOrigin.Current);
                    }
                    else
                    {
                        Console.WriteLine($"-----檢查組數據 crash: {string.Join(" ", bytes.Select(b => b.ToString("X2")))} Pos: {f.BaseStream.Position}");
                        Console.WriteLine();
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                Console.ReadLine();
            }
            return obj;
        }
        public static PartObj ReadMesh(BinaryReader f, bool isToonSkinned = false)
        {
            short id = f.ReadInt16();
            PartObj obj = StructurePRS(f);
            obj = Modelattr(f, obj, false);

            byte[] flag = f.ReadBytes(2);
            if (flag[0] == 0xAA && flag[1] == 0x27)
            {
                id = f.ReadInt16();

                List<float[]> vertices = new List<float[]>();
                List<float[]> uvs = new List<float[]>();
                List<int[]> indices = new List<int[]>();
                List<int[]> uvindices = new List<int[]>();
                List<float[]> normals = new List<float[]>();
                List<int> normalindices = new List<int>();

                int verticescount = f.ReadInt32();
                if (isToonSkinned)
                {
                    // ToonSkinned format
                    for (int i = 0; i < verticescount; i++)
                    {
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });

                        //01 00 02 00 00 00 00 3F 00 00 00 3F
                        //02 00 03 00 5A E8 FF 3E D3 0B 00 3F
                        //03 00 FF 00 00 00 80 3F 00 00 00 00
                        f.ReadBytes(0xC);
                    }
                }
                else
                {
                    for (int i = 0; i < verticescount; i++)
                    {
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }

                    int normalcount = f.ReadInt32();
                    for (int i = 0; i < normalcount; i++)
                    {
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }
                }
                int uvcount = f.ReadInt32();
                for (int i = 0; i < uvcount; i++)
                {
                    short UvVertexIndex = f.ReadInt16();   // index1
                    short LogicalIndex = f.ReadInt16(); // index2
                    float x = f.ReadSingle();
                    float y = 1 - f.ReadSingle();
                    uvs.Add(new float[] { x, y });
                }

                int structsLength = f.ReadInt32();
                for (int i = 0; i < structsLength; i++)
                {
                    // ---- vt ----
                    int vt1 = f.ReadUInt16();
                    int vt2 = f.ReadUInt16();
                    int vt3 = f.ReadUInt16();
                    uvindices.Add(new[] { vt1, vt2, vt3 });

                    // ---- topology / edge / strip?? ----
                    int t1 = f.ReadUInt16();
                    int t2 = f.ReadUInt16();
                    int t3 = f.ReadUInt16();
                    //topology.Add(new[] { t1, t2, t3 });

                    // ---- v ----
                    int v1 = f.ReadUInt16() + 1;
                    int v2 = f.ReadUInt16() + 1;
                    int v3 = f.ReadUInt16() + 1;
                    indices.Add(new[] { v1, v2, v3 });

                    // ---- unknown ----
                    f.ReadUInt16();
                }

                obj.Vertices = vertices;
                obj.Uvs = uvs;
                obj.Indices = indices;
                obj.Uvindices = uvindices;
                obj.Normals = normals;
                obj.Normalindice = normalindices;
            }
            else
            {
                Console.WriteLine($"MESH ERROR:{flag[0]:X2} {flag[1]:X2}");
            }
            return obj;
        }
        public static PartObj ReadTrackMesh(BinaryReader f, bool isStrip = false)
        {
            id = f.ReadInt16();
            short MeshId = 0;
            PartObj obj = StructurePRS(f);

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
            obj = Modelattr(f, obj, false);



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
                if (f.ReadBoolean())
                {
                    //AA 47 3B 06 E9 30 MorphTontroller
                    f.ReadBytes(0x6);
                    id = f.ReadInt16();
                    //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 05 0D 00 00
                    //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 ED 10 00 00
                    f.ReadBytes(0x20);

                    var Check = f.ReadBytes(0x2); // 1
                    if (Check[0] == 0xBB && Check[1] == 0x27)
                    {
                        MeshId = f.ReadInt16();
                    }
                    else if (Check[0] == 0xAA && Check[1] == 0x27)
                    {
                        MeshId = f.ReadInt16();
                        var type = f.ReadInt32();
                        var count = f.ReadInt16();
                        if (f.ReadBoolean())
                        {
                            for (int i = 0; i < count; i++)
                            {
                                //66 EA 0E 40 6E B1 1E 31 00 00 00 00
                                //80 09 3F 40 07 63 EE 31 F6 1A D7 40
                                f.ReadBytes(0xC);
                            }
                        }
                        f.ReadBytes(0x3); //00 00 00
                    }

                    Check = f.ReadBytes(0x2); // 2
                    if (Check[0] == 0xBB && Check[1] == 0x27)
                    {
                        MeshId = f.ReadInt16();
                    }
                    else if (Check[0] == 0xAA && Check[1] == 0x27)
                    {
                        MeshId = f.ReadInt16();
                        var type = f.ReadInt32();
                        var count = f.ReadInt32();
                        for (int i = 0; i < count; i++)
                        {
                            //05 0D 00 00 00 00 00 3F
                            //A2 09 00 00 00 00 80 3F
                            f.ReadBytes(0x8);
                        }

                        count = f.ReadInt16();
                        if (f.ReadBoolean())
                        {
                            for (int i = 0; i < count; i++)
                            {
                                //66 EA 0E 40 6E B1 1E 31 00 00 00 00
                                //48 BF 38 40 48 BF 38 40 F7 1A D7 40
                                f.ReadBytes(0xC);
                            }
                        }
                        f.ReadBytes(0x3); //00 00 00
                    }

                    Check = f.ReadBytes(0x2); // 3
                    if (Check[0] == 0xBB && Check[1] == 0x27)
                    {
                        MeshId = f.ReadInt16();
                    }
                    else if (Check[0] == 0xAA && Check[1] == 0x27)
                    {
                        MeshId = f.ReadInt16();
                        var type = f.ReadInt32();
                        var count = f.ReadInt32();
                        for (int i = 0; i < count; i++)
                        {
                            //05 0D 00 00 00 00 00 3F
                            //A2 09 00 00 00 00 80 3F
                            f.ReadBytes(0x8);
                        }
                        Console.WriteLine($"wtf??: " + f.BaseStream.Position);
                    }
                }
            }
            else
            {
                f.ReadBytes(0x2); // 00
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
        public static PartObj StructurePRS(BinaryReader f)
        {
            var obj = new PartObj();
            obj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");

            var numberOfChild = f.ReadInt16(); //01 00
            var unknow = f.ReadInt16(); //98 00
            for (int z = 0; z < numberOfChild; z++)
            {
                obj.Child.Add(AA47Select(f));
            }

            Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
            obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

            return obj;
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
                            Console.WriteLine($"obj頂點數據異常: {line}");
                            Console.ReadLine();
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
    public class Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X
            );
        }
    }
    public class PropertyNode
    {
        public string Name { get; set; }
        public string Desc { get; set; }
        public List<PropertyNode> Children { get; set; } = new List<PropertyNode>();
        public Dictionary<string, string> Attributes { get; set; }
    }
    public class KeyframeDataItem
    {
        public string Type { get; set; }
        public int Time { get; set; }
        public float Value1 { get; set; }
        public float Value2 { get; set; }
        public float Value3 { get; set; }
        public float Value4 { get; set; }
        public float Value5 { get; set; }
        public float Value6 { get; set; }

        public KeyframeDataItem(string type, int time, float v1, float v2, float v3, float v4, float v5, float v6)
        {
            Type = type;
            Time = time;
            Value1 = v1;
            Value2 = v2;
            Value3 = v3;
            Value4 = v4;
            Value5 = v5;
            Value6 = v6;
        }
    }
    public class PartObj
    {
        public string Name { get; set; }
        public List<float[]> Vertices { get; set; }
        public List<float[]> Uvs { get; set; }
        public List<int[]> Uvindices { get; set; }
        public List<int[]> Indices { get; set; }
        public List<float[]> Normals { get; set; }
        public List<int> Normalindice { get; set; }
        public List<PartObj> Child { get; set; }
        public float[] Coord { get; set; }
        public Vector3[] ScaleBase { get; set; }
        public float[] Scale { get; set; }
        public float[] Bbmax { get; set; }
        public float[] Bbmin { get; set; }
        //鍵值
        public Dictionary<string, string> Properties { get; set; }
        //關鍵幀動畫
        public List<KeyframeDataItem> keyframeDataList = new List<KeyframeDataItem>();

        public PartObj()
        {
            Name = "";
            Vertices = new List<float[]>(); //v
            Uvs = new List<float[]>(); //vt
            Uvindices = new List<int[]>(); //f vt
            Indices = new List<int[]>(); //f
            Normals = new List<float[]>(); //vn
            Normalindice = new List<int>();
            Child = new List<PartObj>();
            Coord = new float[3];
            ScaleBase = new Vector3[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };
            Scale = new float[3] { 1, 1, 1 };

            Bbmax = new float[3];
            Bbmin = new float[3];

            Properties = new Dictionary<string, string>();
            keyframeDataList = new List<KeyframeDataItem>();
        }
    }

}
