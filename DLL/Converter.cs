using EditorCore.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace _1S2Obj
{
    public static class Converter
    {
        public static List<PartObj> objs = new List<PartObj>();
        public static Dictionary<int, string> TextureList = new Dictionary<int, string>();
        public static Dictionary<int, (List<float[]> Vertices, List<float[]> Normals, List<float[]> Uvs, List<int[]> Indices)> ModelList = new Dictionary<int, (List<float[]>, List<float[]>, List<float[]>, List<int[]>)>();

        static void Main(string[] args)
        {
            var ss = Convert1SToObj(@"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\village_I11\track.1s");
            Console.WriteLine();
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

            // ✅ 返回 JSON 給 Java
            return partObj;
        }
        public static void ReadTrack(string filepath, string SavePath)
        {
            if (!File.Exists(filepath))
            {
                Console.WriteLine($"File not found: {filepath}");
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
                    //AA 47 3C 03 07 0E Dummy
                    f.ReadBytes(0x6);
                    objs.Add(ReadDummy(f, false));
                }
                else if (Path.GetFileNameWithoutExtension(filepath) == "skydome")
                {
                    //AA 47 3C 03 07 0E Dummy
                    //f.ReadBytes(0x6);
                    //f.ReadInt16(); //id
                    //f.BaseStream.Seek(0x18, SeekOrigin.Current); //sky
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
                        objs.Add(ReadTrackMesh(f, true)); //使用 strip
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
                        //00 00 00 00 00 EA 95 02 44 33 12 A0 43 9A 99 99 3E 00 01 00 00 00 01 00 00 04 00 00 00
                        //f.ReadBytes(0x1D);
                        f.ReadBytes(0x5);

                        var obj = new PartObj();
                        obj.Name = "xt_minimap";
                        //小地圖中心 偏移到遊戲地圖中心
                        var x = f.ReadSingle();
                        var y = f.ReadSingle();
                        var Scale = f.ReadSingle(); // 0.30000001192092896 / 0.2174481600522995 縮放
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
                                vertices.Add(new float[] { x, y, z });
                                //Console.WriteLine($"\"{TypeName}\" = v {x} {y} {z}");
                            }

                            //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00
                            //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 02 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00
                            //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00
                            f.ReadBytes(0x10);
                            string EventName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //event:devil / slowRight / slow / 機關
                            var PointZoneCountF = f.ReadInt32();
                            ushort[] indices = new ushort[PointZoneCountF * 3];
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
                                for (int m = 0; m < PointZoneCountF * 3; m++)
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
                                    //for (int m = 2; m < indices.Length; m++)
                                    //{
                                    //    ushort a, b, c;
                                    //    if (m % 2 == 0)
                                    //    {
                                    //        a = indices[m - 2];
                                    //        b = indices[m - 1];
                                    //        c = indices[m];
                                    //    }
                                    //    else
                                    //    {
                                    //        a = indices[m - 1];
                                    //        b = indices[m - 2];
                                    //        c = indices[m];
                                    //    }

                                    //    if (a != b && b != c && a != c)
                                    //        faces.Add(new int[] { a, b, c });
                                    //}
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
                        Console.WriteLine($"ToDummy: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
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
                                Console.WriteLine(PrintPropertyTree(node));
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

                    }
                    //AA 47 4C 04 53 19 TrackObject
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x4C && flag[3] == 0x04 && flag[4] == 0x53 && flag[5] == 0x19)
                    {
                        Console.WriteLine($"TrackObject: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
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
                                Console.WriteLine($"TrackObject Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                            }
                        }
                    }
                    //AA 47 D1 03 B6 14 ToItemCube
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xD1 && flag[3] == 0x03 && flag[4] == 0xB6 && flag[5] == 0x14)
                    {
                        Console.WriteLine($"ToItemCube: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //track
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
                                Console.WriteLine(PrintPropertyTree(node));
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

                    }
                    //AA 47 E0 05 61 2E ToMovableObject
                    else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xE0 && flag[3] == 0x05 && flag[4] == 0x61 && flag[5] == 0x2E)
                    {
                        Console.WriteLine($"ToMovableObject: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                        //break;
                        var id = f.ReadInt16();
                        string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //track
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
                                Console.WriteLine(PrintPropertyTree(node));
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
        public static PartObj ReadDummy(BinaryReader f, bool isCharacterFormat = false)
        {
            PartObj obj = new PartObj();
            var pos = f.BaseStream.Position;
            short id = f.ReadInt16();
            obj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            var IsGroup = true;

            var numberOfChild = f.ReadInt16(); //01 00
            var unknow = f.ReadInt16(); //98 00
            Console.Write($"-{obj.Name} Child: {numberOfChild} id: {id}");
            for (int z = 0; z < numberOfChild; z++)
            {
                byte[] flag = f.ReadBytes(6);
                // AA 47 46 04 2A 19 ReToonRigid
                if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
                {
                    Console.WriteLine(" Type: ReToonRigid");
                    if (numberOfChild == 1)
                    {
                        obj = ReadMesh(f, false, isCharacterFormat);
                    }
                    else
                    {
                        obj.Child.Add(ReadMesh(f, false, isCharacterFormat));
                    }
                }
                // AA 47 23 05 33 23 ReToonSkinned
                else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
                {
                    Console.WriteLine(" Type: ReToonSkinned");
                    if (numberOfChild == 1)
                    {
                        obj = ReadMesh(f, true, isCharacterFormat);
                    }
                    else
                    {
                        obj.Child.Add(ReadMesh(f, true, isCharacterFormat));
                    }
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
                    Console.WriteLine(" Type: ReCamera");
                    obj.Child.Add(ReadCamera(f));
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
                        //AA 47 67 05 0D 25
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
                    }

                    bool is1 = f.ReadBoolean();
                    if (is1) //1
                    {
                        //AA 47 2A 05 4B 22 模型動畫
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 D0 07 00 00
                        //00 00 00 00 00 00 00 00 00 00 00 00 2D 30 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00
                        byte[] value = f.ReadBytes(0x20);
                        Console.WriteLine($"動畫組參數1.1: {obj.Name} id: {id} Value: {BitConverter.ToString(value)} Pos: {f.BaseStream.Position}");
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

                        Console.WriteLine($"動畫組參數2.1: {obj.Name} Id: {id} Value: {count} Pos: {f.BaseStream.Position}");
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
                                        f.ReadBytes(0x10);
                                    }
                                    Console.WriteLine($"動畫組參數3.4.1: {obj.Name} Id: {id} Value: {count} Pos: {f.BaseStream.Position}");
                                    f.ReadBytes(0x4);// 00 00 00 00
                                    count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        f.ReadBytes(0x10);
                                    }
                                    Console.WriteLine($"動畫組參數3.4.2: {obj.Name} Id: {id} Value: {count} Pos: {f.BaseStream.Position}");
                                    f.ReadBytes(0x4);// 00 00 00 00
                                    count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        f.ReadBytes(0x10);
                                    }
                                    Console.WriteLine($"動畫組參數3.4.3: {obj.Name} Id: {id} Value: {count} Pos: {f.BaseStream.Position}");
                                    break;
                                }
                            case 1:
                                {
                                    var count = f.ReadInt32();
                                    for (int i = 0; i < count; i++)
                                    {
                                        f.ReadBytes(0x14);
                                    }
                                    Console.WriteLine($"動畫組參數3.1.1: {obj.Name} Id: {id} Value: {count} Pos: {f.BaseStream.Position}");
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
                        //AA 47 DC 04 E9 1D
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        var value = f.ReadBytes(0x5); //04 00 00 00 00
                        Console.WriteLine($"組參數10.1: {obj.Name} Id: {id} Value: {BitConverter.ToString(value)} Pos: {f.BaseStream.Position}");
                    }
                    if (f.ReadBoolean()) //11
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
                        Console.WriteLine($"Name1: {obj.Name} id: {id} Pos: {f.BaseStream.Position} Value: 0xF");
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
                            Console.WriteLine($"Name2: {obj.Name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x4))}");
                        }
                    }
                    if (f.ReadBoolean()) // 5
                    {
                        Console.WriteLine("DEBUG_3");
                    }
                    if (f.ReadBoolean()) // 6
                    {
                        Console.WriteLine("DEBUG_4");
                        //AA 47 92 04 56 1A MtlProperty
                        f.ReadBytes(0x6);
                        id = f.ReadInt16();
                        //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00
                        //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00 00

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
                            Console.WriteLine($"MeshName8: {obj.Name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");

                            //AA 27 / BB 27
                            byte[] check = f.ReadBytes(0x2);
                            if (check[0] == 0xBB && check[1] == 0x27)
                            {
                                MeshId = f.ReadInt16();
                                Console.WriteLine($"MeshName8.BB: {obj.Name} Id: {MeshId} Value: {null} Pos:{f.BaseStream.Position}");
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
                                Console.WriteLine($"MeshName8.AA: {obj.Name} Id: {MeshId} Value: {count} Pos:{f.BaseStream.Position}");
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

                                //property父級
                                //var PropertyName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //property
                                //var PropertyDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //LastPose = undefined / NiOptimizeKeep
                                //f.ReadBytes(0x4);//00 00 00 00 / padding?
                                //obj.Properties.Add(PropertyName, PropertyDesc);
                                //int Property子級GroupCount = f.ReadInt32(); 
                                //for (int i = 0; i < Property子級GroupCount; i++)
                                //{
                                //    var PropertyGroupName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //road / alphaBias / camera
                                //    var PropertyGroupDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                                //    f.ReadBytes(0x4);//00 00 00 00 / padding?
                                //    obj.Properties.Add(PropertyGroupName, PropertyGroupDesc);
                                //    int Property孫級GroupCount = f.ReadInt32();
                                //    for (int j = 0; j < Property孫級GroupCount; j++)
                                //    {
                                //        var ChildName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //dust / sound / surface
                                //        var ChildDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //desertdust / 모래바닥
                                //    }
                                //}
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
                            //AA 47 FC 04 4B 1F
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();
                            f.ReadBytes(0x1);//00
                        }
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
                            //AA 47 DC 04 E9 1D
                            f.ReadBytes(0x4);
                            id = f.ReadInt16();
                            //f.ReadBytes(0x5);//04 00 00 00 00 00 00 00 00 00
                            f.ReadBytes(0x1);//04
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
        public static PartObj ReadTrackMesh(BinaryReader f, bool isStrip = false)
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
                    Console.WriteLine($"Name1: {name} id: {id} Pos: {f.BaseStream.Position} Value: 0xF");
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
                        Console.WriteLine($"Name2: {name} id: {id} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(f.ReadBytes(0x4))}");
                    }
                }
                if (f.ReadBoolean()) // 5
                {
                    Console.WriteLine("DEBUG_3");
                }
                if (f.ReadBoolean()) // 6
                {
                    Console.WriteLine("DEBUG_4");
                    //AA 47 92 04 56 1A MtlProperty
                    f.ReadBytes(0x6);
                    id = f.ReadInt16();
                    //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00
                    //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00 00 00 00 00 00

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
                            //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 00 00 00 00 00 00 00 80 3F
                            //03 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                            //01 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00 01 AA 47 2B 06 FF 2F 01 01
                            byte[] MeshValue = f.ReadBytes(0x18);
                            Console.WriteLine($"MeshName1: {name} Id: {id} MeshId: {MeshId} Pos: {f.BaseStream.Position} Value: {BitConverter.ToString(MeshValue)}");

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
                            f.ReadBytes(0x4);// 00 00 00 00 / 03 00 00 00
                            int count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                //29 07 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                //F2 04 00 00 00 00 80 3F 00 00 00 00 00 00 00 00
                                f.ReadBytes(0x10);
                            }
                            Console.WriteLine($"MeshName8.AA: {name} Id: {MeshId} Value: {count} Pos:{f.BaseStream.Position}");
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

                            //property父級
                            //var PropertyName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //property
                            //var PropertyDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //LastPose = undefined / NiOptimizeKeep
                            //f.ReadBytes(0x4);//00 00 00 00 / padding?
                            //obj.Properties.Add(PropertyName, PropertyDesc);
                            //int Property子級GroupCount = f.ReadInt32(); 
                            //for (int i = 0; i < Property子級GroupCount; i++)
                            //{
                            //    var PropertyGroupName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //road / alphaBias / camera
                            //    var PropertyGroupDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                            //    f.ReadBytes(0x4);//00 00 00 00 / padding?
                            //    obj.Properties.Add(PropertyGroupName, PropertyGroupDesc);
                            //    int Property孫級GroupCount = f.ReadInt32();
                            //    for (int j = 0; j < Property孫級GroupCount; j++)
                            //    {
                            //        var ChildName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //dust / sound / surface
                            //        var ChildDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //desertdust / 모래바닥
                            //    }
                            //}
                        }
                        else
                        {
                            Console.WriteLine($"wtf3Name: {name} Id: {id} Value: {null} Pos:{f.BaseStream.Position}");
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
                if (f.ReadInt16() != 0)
                {
                    Console.WriteLine("!!?? new case??");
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
                        //AA 47 DC 04 E9 1D
                        f.ReadBytes(0x4);
                        id = f.ReadInt16();
                        f.ReadBytes(0x5);//04 00 00 00 00 00 00 00 00 00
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
                    //uvs.Add(new float[] { f.ReadSingle(), 1 - f.ReadSingle() });
                    uvs.Add(new float[] { f.ReadSingle(), f.ReadSingle() });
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
        public static PropertyNode ParseProperty(BinaryReader f)
        {
            //只處理三層屬性的嘗試
            string PropertyName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //property / branch
            string PropertyDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            PropertyNode node = new PropertyNode { Name = $"\"{PropertyName}\"", Desc = $"\"{PropertyDesc}\"" };
            //Console.WriteLine($"Property: {node.Name} / {node.Desc}");// debug

            f.ReadInt32(); //padding?
            int groupCount = f.ReadInt32();
            for (int i = 0; i < groupCount; i++)
            {
                var pos = f.BaseStream.Position;
                PropertyName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); // road / sound /course
                PropertyDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                PropertyNode nodefather = new PropertyNode { Name = $"\"{PropertyName}\"", Desc = $"\"{PropertyDesc}\"" };
                //Console.WriteLine($"Property: {nodefather.Name} / {nodefather.Desc}");// debug
                if (PropertyName == "course")
                {
                    f.BaseStream.Seek(pos, SeekOrigin.Begin);
                    node.Children.Add(ParseProperty(f));
                }
                else
                {
                    int ChildCount = f.ReadInt32();
                    for (int j = 0; j < ChildCount; j++)
                    {
                        PropertyName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); // surface = (DF/BS) slip(打滑) AC B9 4B C1(復活)
                        PropertyDesc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); // 
                        PropertyNode nodechild = new PropertyNode { Name = $"\"{PropertyName}\"", Desc = $"\"{PropertyDesc}\"" };
                        //Console.WriteLine($"Property: {nodechild.Name} / {nodechild.Desc}");// debug
                        nodefather.Children.Add(nodechild);
                    }
                    f.ReadInt32(); //padding?
                    node.Children.Add(nodefather);
                }
            }
            //f.ReadInt32(); //padding?

            return node;
        }
        public static PartObj ReadMesh(BinaryReader f, bool isbody = false, bool isCharacterFormat = false)
        {
            PartObj obj = new PartObj();
            short id = f.ReadInt16();
            string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");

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
                f.ReadBytes(0x32); // 跳过50字节
            }

            Console.WriteLine(name);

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

                Console.WriteLine($"vertices: {f.BaseStream.Position}");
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

                    Console.WriteLine($"normals: {f.BaseStream.Position}");
                    int normalcount = f.ReadInt32();
                    for (int i = 0; i < normalcount; i++)
                    {
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                    }
                }


                Console.WriteLine($"uvs: {f.BaseStream.Position}");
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

                Console.WriteLine($"end: {f.BaseStream.Position}");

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
        public static PartObj ReadCamera(BinaryReader f)
        {
            PartObj obj = new PartObj();

            short id = f.ReadInt16();
            string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            Console.WriteLine($"Name: {name} id: {id} Pos: {f.BaseStream.Position}");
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
            f.ReadBytes(0x21);
            f.ReadBytes(0x4); //01 00 00 00
            f.ReadBytes(0x19);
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
    }

}
