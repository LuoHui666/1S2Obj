﻿﻿﻿using Aspose.ThreeD;
using Aspose.ThreeD.Animation;
using Aspose.ThreeD.Deformers;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Formats;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Obj21S
{
    public static class FbxParser
    {
        public static int id = 0, MeshId = 0;
        public static string TypeName = "";
        public static string _SavePath = "";

        //寫側模板複用表：payload bytes 完全相同即視為同一模板，第二個以後改寫 BB 47 / BB 27 引用。
        //與讀側 CopyList / CopyChildList 對齊，鍵以模板型別（控制器/屬性名）做命名空間隔離。
        private static Dictionary<string, short> ObjectTemplateIds;
        private static Dictionary<string, short> ChildTemplateIds;

        private static void ResetTemplateTables()
        {
            ObjectTemplateIds = new Dictionary<string, short>();
            ChildTemplateIds = new Dictionary<string, short>();
        }

        private static byte[] SerializeTemplate(Action<BinaryWriter> writePayload)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                writePayload(w);
                w.Flush();
                return ms.ToArray();
            }
        }

        private static string TemplateKey(string typeName, byte[] payload)
        {
            var sb = new StringBuilder(typeName.Length + payload.Length * 2 + 1);
            sb.Append(typeName).Append('|');
            for (int i = 0; i < payload.Length; i++)
                sb.Append(payload[i].ToString("X2"));
            return sb.ToString();
        }

        //物件級複用：命中既有模板寫 BB 47 + 既有 id，否則寫 AA 47 + 新 id + payload
        private static void WriteObjectTemplate(string typeName, byte[] payload, BinaryWriter bw)
        {
            short templateId;
            if (ObjectTemplateIds.TryGetValue(TemplateKey(typeName, payload), out templateId))
            {
                bw.Write(Str2Hex("BB 47"));
                bw.Write(templateId);
                return;
            }
            templateId = (short)id++;
            ObjectTemplateIds[TemplateKey(typeName, payload)] = templateId;
            bw.Write(Str2Hex("AA 47 " + Adler32Hex(typeName)));
            bw.Write(templateId);
            bw.Write(payload);
        }

        //子值級複用：命中既有模板寫 BB 27 + 既有 id，否則寫 AA 27 + 新 id + payload
        private static void WriteChildTemplate(string typeName, byte[] payload, BinaryWriter bw)
        {
            short templateId;
            if (ChildTemplateIds.TryGetValue(TemplateKey(typeName, payload), out templateId))
            {
                bw.Write(Str2Hex("BB 27"));
                bw.Write(templateId);
                return;
            }
            templateId = (short)MeshId++;
            ChildTemplateIds[TemplateKey(typeName, payload)] = templateId;
            bw.Write(Str2Hex("AA 27"));
            bw.Write(templateId);
            bw.Write(payload);
        }
        public static string[] CharAniMatrix = new string[]
        {
            "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00",
            "11 00 B0 B5 EF EE 83 AC FF FF 7F 3F D7 1B A3 BE 0C 11 39 36 FF FF 7F BF D3 BB FB A9 11 0E 86 BD FF FF 7F 3F 0C 11 39 36 EF FF B7 35 D8 8E 89 B4",
            "48 6E A9 32 FE BF 50 BA FA FF 7F 3F A6 4C C9 BE 00 44 BC B5 FA FF 7F BF FE BF 50 BA 96 23 85 BD 00 00 80 3F 00 44 BC B5 48 6E A9 32 02 06 D5 B3",
            "48 6E A9 32 FE BF 50 BA FA FF 7F 3F AC CA 0F BF 00 44 BC B5 FA FF 7F BF FE BF 50 BA 3B DD 84 BD 00 00 80 3F 00 44 BC B5 48 6E A9 32 69 29 DC B3",
            "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00",
            "00 00 80 33 2E 44 B4 35 FF FF 7F 3F 0D 5C 47 BF 2C 44 BC B5 FE FF 7F BF 2E 44 B4 35 20 0B 89 BD FF FF 7F 3F 2C 44 BC B5 00 00 80 33 C3 C4 18 B4",
            "39 29 7D 3F 94 16 B5 35 25 14 18 3E C9 1D 02 BE F4 20 B7 B5 00 00 80 3F 00 40 05 30 11 0E 86 3D 25 14 18 BE B8 17 5A B4 39 29 7D 3F 7E A8 29 BF",
            "B0 FA 7F 3F 99 40 AC 35 7F 9E 50 3C 71 49 6D BE 2D 44 AC B5 00 00 80 3F 00 00 80 A8 0F 0E 86 3D 7F 9E 50 BC 03 62 8C B2 B0 FA 7F 3F 95 62 33 BF",
            "96 7D 7F 3F 5A F9 7C 3D 8C 38 50 3C D3 85 ED BE 1A F4 7C BD E3 82 7F 3F 20 26 4E BA E2 19 C1 3D 80 9E 50 BC FF FF 8C B2 B0 FA 7F 3F 94 62 33 BF",
            "96 7D 7F 3F 5A F9 7C 3D 8E 38 50 3C 10 01 27 BF 3A D0 4F 3C B9 5A 50 3A B4 FA 7F BF 7D 67 33 3F B6 FE 7C BD DE 82 7F 3F 80 4C 25 37 52 F5 BF 3D",
            "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00",
            "3A 29 7D BF B0 D4 B6 B5 25 14 18 3E D5 1D 02 BE 10 DF B8 B5 00 00 80 3F 80 3C 05 30 11 0E 86 3D 25 14 18 BE 39 22 5B B4 3A 29 7D BF 7E A8 29 3F",
            "B0 FA 7F BF C4 B7 C3 B5 7E 9E 50 3C 7D 49 6D BE D4 BB C3 B5 00 00 80 3F 00 00 80 A8 0E 0E 86 3D 7E 9E 50 BC D5 81 9F B2 B0 FA 7F BF 95 62 33 3F",
            "99 7D 7F BF 7C F6 7C 3D 8C 38 50 3C D9 85 ED BE 3C F1 7C 3D E6 82 7F 3F 20 26 4E BA E3 19 C1 3D 80 9E 50 BC 01 C0 9E B2 B0 FA 7F BF 94 62 33 3F",
            "9B 7D 7F BF 7D F6 7C 3D 8E 38 50 3C 14 01 27 BF 3C D0 4F BC 3A 53 50 3A B6 FA 7F BF 7E 67 33 3F DA FB 7C BD E2 82 7F BF 80 31 26 B7 4D F5 BF BD",
            "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00",
            "E6 DE 50 3D 8E D7 BE BD 35 8D 7E BF C3 6B 9B 3E 70 2F 21 BB AB E2 7E BF 80 D5 BE 3D 08 90 C1 BD 89 AA 7F BF 40 21 17 BB 6A E6 50 BD 5E 23 1F 3E",
            "05 6A 4F 3D BE AA A8 3D 02 CD 7E BF 3E 17 3C 3E A0 D8 D4 3B 33 21 7F BF 36 35 A8 BD D3 C7 81 BD 8A AA 7F BF 40 21 17 BB 8B E6 50 BD 5F 23 1F 3E",
            "73 FF 7F 33 40 BD 3B 33 FF FF 7F BF 73 53 0A 3E 01 00 B8 35 FE FF 7F BF 40 BD 3B B3 37 09 97 BD FF FF 7F BF 01 00 B8 B5 73 FF 7F 33 CB 74 18 3E",
            "00 00 B8 35 00 00 80 BF 00 00 00 00 4D 8C 09 BE 00 00 00 00 00 00 80 B3 00 00 80 3F BF 14 0E 38 00 00 80 BF 00 00 BC B5 EE DE 09 AA CC 74 18 3E",
            "E4 DE 50 BD A2 D7 BE BD 36 8D 7E BF C2 6B 9B 3E 80 5D 21 3B AD E2 7E BF 80 D5 BE 3D 0B 90 C1 BD 8A AA 7F BF 70 F3 16 3B 8C E6 50 3D 6C 23 1F BE",
            "7C 6A 4F BD AA AA A8 3D 00 CD 7E BF 39 17 3C 3E D0 C1 D4 BB 32 21 7F BF 34 35 A8 BD D3 C7 81 BD 8A AA 7F BF 50 F3 16 3B A4 E6 50 3D 6E 23 1F BE",
            "73 FF 7F 33 40 BD 3B 33 FF FF 7F BF 74 53 0A 3E 01 00 B8 35 FE FF 7F BF 40 BD 3B B3 39 09 97 BD FF FF 7F BF 01 00 B8 B5 73 FF 7F 33 DA 74 18 BE",
            "00 00 B8 35 00 00 80 BF 00 00 80 B3 4D 8C 09 BE 00 00 00 B3 00 00 80 B3 00 00 80 3F FB 0F 0E 38 FF FF 7F BF 00 00 B4 B5 04 01 04 AA DA 74 18 BE",
        };
        public static string[] KartAniTable = new string[]
        {
                "mod0",
                "mod1","mod1a","mod1a1","mod1a2","mod1a3","mod1a4",
                "mod1b","mod1b1","mod1b2","mod1b3","mod1b4",
                "mod1c","mod1c1","mod1c2",
                "mod1d","mod1d1","mod1d2",

                "mod2",
                "mod2a","mod2a1","mod2a2","mod2a3","mod2a4",
                "mod2b","mod2b1","mod2b2","mod2b3","mod2b4",
                "mod2c","mod2c1","mod2c2",
                "mod2d","mod2d1","mod2d2",

                "mod3",
                "mod3a","mod3a1",
                "mod3b","mod3b1",

                "mod4",
                "mod4a","mod4a1",
                "mod4b","mod4b1",

                "mod5",
                "mod5a","mod5a1",
                "mod5b","mod5b1",

                "mod6",
                "mod6a","mod6a1",
                "mod6b","mod6b1"
        };

        public static void LoadFbxModels(string fbxPath, string SavePath)
        {
            _SavePath = SavePath;
            License license = new License();
            license.SetLicense("Aspose.3Dfor.NET.lic");

            var scenes = new Scene();
            var opt = new FbxLoadOptions() { KeepBuiltinGlobalSettings = true };
            scenes.Open(fbxPath, opt);
            Write1S(scenes, SavePath);
            Console.WriteLine($"Done: {SavePath}");
        }
        public static void Write1S(Scene scene, string savePath)
        {
            using (var bw = new BinaryWriter(new FileStream(savePath, FileMode.Create, FileAccess.Write)))
            {
                id = 0;
                MeshId = 0;
                ResetTemplateTables();
                Node nodess = scene.RootNode.ChildNodes
                    .FirstOrDefault(n => string.Equals(n.Name, "ObjByLuoHui", StringComparison.OrdinalIgnoreCase));
                if (nodess != null)
                {
                    //檢查transform是否被修改
                    CheckTransformModify(nodess);

                    //根對象有矩陣變換問題要修復
                    var pos = nodess.Transform.Translation;
                    nodess.Transform.TransformMatrix = Matrix4.Translate(pos);

                    var childNodes = nodess.ChildNodes
                        .OrderByDescending(n => string.Equals(n.Name, "TrackContainer", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    TypeName = childNodes[0].Name;
                    AA47Select(childNodes[0], bw);
                }
                else
                {
                    //非我的標准格式
                    var FileName = Path.GetFileNameWithoutExtension(savePath);
                    Node Container;
                    if (FileName == "track")
                    {
                        scene.RootNode.Name = "rootRelement";
                        Container = new Node("TrackContainer");
                        Container.AddChildNode(scene.RootNode);
                        AA47Select(Container, bw);
                    }
                    else if (FileName == "model")
                    {
                        Container = new Node("ReKart");
                        Container.AddChildNode(scene.RootNode);
                        AA47Select(Container, bw);
                    }
                    else
                    {
                        Container = new Node("Relement");
                        Container.AddChildNode(scene.RootNode);
                        AA47Select(Container, bw);
                    }
                }
            }
        }
        private static void CheckTransformModify(Node node, bool IsCheckUV = false)
        {
            //檢查是否為默認uv
            if (IsCheckUV)
            {
                var mesh = node.Entities.OfType<Mesh>().FirstOrDefault();
                var uv = mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault();
                if (uv != null)
                {
                    float minU = float.MaxValue;
                    float minV = float.MaxValue;

                    float maxU = float.MinValue;
                    float maxV = float.MinValue;

                    foreach (var p in uv.Data)
                    {
                        float u = (float)p.X;
                        float v = (float)p.Y;

                        if (u < minU) minU = u;
                        if (v < minV) minV = v;

                        if (u > maxU) maxU = u;
                        if (v > maxV) maxV = v;
                    }

                    if (Math.Abs(minU) > 0.001f || Math.Abs(minV) > 0.001f)
                    {
                        Console.WriteLine($"{node.Name}: 的uv禁止修改移動,請恢復默認uv");
                        Console.ReadLine();
                    }

                    if (Math.Abs((maxU - minU) - 1.0f) > 0.05f || Math.Abs((maxV - minV) - 1.0f) > 0.05f)
                    {
                        Console.WriteLine($"{node.Name}: 的uv禁止修改縮放,請恢復默認uv");
                        Console.ReadLine();
                    }

                    bool UVrotated = false;
                    if (uv.Data.Count >= 2)
                    {
                        var p0 = uv.Data[0];
                        var p1 = uv.Data[1];

                        float dx = (float)(p1.X - p0.X);
                        float dy = (float)(p1.Y - p0.Y);

                        // 原始UV應該沿U方向
                        UVrotated = Math.Abs(dy) > Math.Abs(dx);
                    }
                    if (UVrotated)
                    {
                        Console.WriteLine($"{node.Name}: 的uv禁止修改旋轉,請恢復默認uv");
                        Console.ReadLine();
                    }
                }
            }
            else
            {

                var t = node.Transform.Translation;
                var r = node.Transform.EulerAngles;
                var s = node.Transform.Scaling;

                bool moved =
                    Math.Abs(t.X) > 0.001 ||
                    Math.Abs(t.Y) > 0.001 ||
                    Math.Abs(t.Z) > 0.001;

                bool rotated =
                    Math.Abs(r.X) > 0.001 ||
                    Math.Abs(r.Y) > 0.001 ||
                    Math.Abs(r.Z) > 0.001;

                bool scaled =
                    Math.Abs(s.X - 1.0) > 0.001 ||
                    Math.Abs(s.Y - 1.0) > 0.001 ||
                    Math.Abs(s.Z - 1.0) > 0.001;

                if (moved || rotated || scaled)
                {
                    Console.WriteLine($"{node.Name}: 禁止修改移動旋轉縮放，需要恢復默認");
                    Console.WriteLine($"T=({t.X:F3},{t.Y:F3},{t.Z:F3})");
                    Console.WriteLine($"R=({r.X:F3},{r.Y:F3},{r.Z:F3})");
                    Console.WriteLine($"S=({s.X:F3},{s.Y:F3},{s.Z:F3})");
                    Console.ReadLine();
                }
            }
        }

        private static void AA47Select(Node node, BinaryWriter bw)
        {
            byte[] nameBytes;
            if (node.Entity == null || node.Material == null)
            {
                //Dummy / Empty / Helper
                switch (node.Name)
                {
                    case "TrackContainer":
                        var trackNodes = node.ParentNode.ChildNodes
                            .Where(n => n.Name == "TrackContainer")
                            .ToList()[0].ChildNodes;

                        var otherNodes = node.ParentNode.ChildNodes
                            .Where(n => n.Name != "TrackContainer")
                            .ToList();

                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);
                        node.Name = "";
                        nameBytes = Encoding.Unicode.GetBytes(node.Name);
                        bw.Write(nameBytes.Length / 2);
                        bw.Write(nameBytes);

                        for (int i = 0; i < trackNodes.Count; i++)
                        {
                            trackNodes[i].Transform.TransformMatrix = trackNodes[i].EvaluateGlobalTransform(false);
                            AA47Select(trackNodes[i], bw);
                        }

                        //寫入功能區
                        bw.Write((int)otherNodes.Count);
                        foreach (var 功能 in otherNodes)
                        {
                            var udp = 功能.GetProperty("UDP3DSMAX");
                            var dict = udp != null
                            ? ParseKeyValueBlock(udp.ToString())
                            : new Dictionary<string, string>();

                            if (功能.Name.IndexOf("xt_minimap", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                //檢查transform是否被修改
                                var r = 功能.Transform.EulerAngles;
                                if (Math.Abs(r.X) > 0.001 || Math.Abs(r.Y) > 0.001 || Math.Abs(r.Z) > 0.001)
                                {
                                    Console.WriteLine($"xt_minimap小地圖禁止使用旋轉,把旋轉恢復成 0,0,0 目前是:{r.X},{r.Y},{r.Z}");
                                    Console.ReadLine();
                                }
                                //檢查uv是否被修改
                                CheckTransformModify(功能, true);

                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToMinimap")));
                                bw.Write((short)id++);
                                nameBytes = Encoding.Unicode.GetBytes("");
                                bw.Write(nameBytes.Length / 2);
                                bw.Write(nameBytes);

                                bw.Write(false); // aa 27?

                                var MiniMapMesh = 功能.Entities.OfType<Mesh>().FirstOrDefault();
                                //烘焙頂點
                                Matrix4 globalMatrix = 功能.EvaluateGlobalTransform(false);
                                var cps = MiniMapMesh.ControlPoints;

                                // BoundingBox
                                float minX = float.MaxValue;
                                float minY = float.MaxValue;

                                float maxX = float.MinValue;
                                float maxY = float.MinValue;

                                // 烘焙頂點 + 統計範圍
                                for (int i = 0; i < cps.Count; i++)
                                {
                                    var p = cps[i];

                                    Vector4 local = new Vector4((float)p.X, (float)p.Y, (float)p.Z, 1);
                                    Vector4 world = globalMatrix * local;
                                    cps[i] = new Vector4(world.X, world.Y, world.Z, 1);

                                    // 更新 BoundingBox
                                    if (world.X < minX) minX = (float)world.X;
                                    if (world.Y < minY) minY = (float)world.Y;

                                    if (world.X > maxX) maxX = (float)world.X;
                                    if (world.Y > maxY) maxY = (float)world.Y;
                                }
                                float width = maxX - minX;
                                float height = maxY - minY;

                                int ImageSize = 256;
                                if (dict.TryGetValue("ImageSize", out var value) && int.TryParse(value, out var size))
                                    ImageSize = size;
                                float scale = ImageSize / Math.Max(width, height);

                                float centerX = (minX + maxX) * 0.5f;
                                float centerY = (minY + maxY) * 0.5f;

                                bw.Write(centerX);
                                bw.Write(centerY);
                                bw.Write(scale);

                                bw.Write(ImageSize); //imageWidth
                                bw.Write(ImageSize); //imageHeight
                                bw.Write((int)4); //bytesPerPixel
                            }
                            else if (功能.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToRoad")));
                                bw.Write((short)id++);

                                var CheckPointName = 功能.Name.Split('_')[0];
                                bw.Write((int)CheckPointName.Length);
                                bw.Write(Encoding.Unicode.GetBytes(CheckPointName));
                                bw.Write(false);
                                bw.Write(true);//有傳送的時候是true?

                                AutoSplitTrackLineByCheckpoints(功能, bw);
                            }
                            else if (功能.Name.IndexOf("TrackObject_track", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("TrackObject")));
                                bw.Write((short)id++);

                                nameBytes = Encoding.Unicode.GetBytes("track");
                                bw.Write(nameBytes.Length / 2); // Unicode 每个字符 2 字节
                                bw.Write(nameBytes);

                                if (dict.TryGetValue("TrackObjectProperty", out var value))
                                {
                                    bw.Write(true);
                                    bw.Write(Str2Hex("AA 27"));
                                    bw.Write((short)MeshId++);

                                    Program.WriteProperty(ParsePropertyText(value), bw);
                                }
                                else
                                {
                                    bw.Write(false);
                                }

                            }
                            else if (功能.Name.StartsWith("ToDummy_"))
                            {
                                var NameList = 功能.Name.Split('_');
                                if (NameList.Length > 1)
                                {
                                    bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToDummy")));
                                    bw.Write((short)id++);

                                    var ToDummyName = NameList[1];
                                    if (NameList.Length > 2)
                                        for (int i = 0; i < NameList.Length - 2; i++)
                                            ToDummyName += $"_{NameList[i + 2]}";
                                    nameBytes = Encoding.Unicode.GetBytes(ToDummyName);
                                    bw.Write(nameBytes.Length / 2);
                                    bw.Write(nameBytes);

                                    if (dict.TryGetValue("ToDummyProperty", out var value))
                                    {
                                        bw.Write(true);
                                        bw.Write(Str2Hex("AA 27"));
                                        bw.Write((short)MeshId++);

                                        Program.WriteProperty(ParsePropertyText(value), bw);
                                    }
                                    else
                                    {
                                        bw.Write(false);
                                    }

                                    var global = 功能.EvaluateGlobalTransform(false);
                                    bw.Write((float)global.m00);
                                    bw.Write((float)global.m10);
                                    bw.Write((float)global.m20);
                                    bw.Write((float)global.m01);
                                    bw.Write((float)global.m11);
                                    bw.Write((float)global.m21);
                                    bw.Write((float)global.m02);
                                    bw.Write((float)global.m12);
                                    bw.Write((float)global.m22);

                                    bw.Write((float)global.m30);
                                    bw.Write((float)global.m31);
                                    bw.Write((float)global.m32);
                                    //縮放融合到矩陣了 這個外部縮放默認
                                    bw.Write((float)1);
                                    bw.Write((float)1);
                                    bw.Write((float)1);

                                }
                                else
                                {
                                    Console.WriteLine($"{功能.Name}: 名字不符合 ToDummy_Name_Name");
                                    Console.ReadLine();
                                }

                            }
                            else if (功能.Name.StartsWith("ToMovableObject_"))
                            {
                                var NameList = 功能.Name.Split('_');
                                if (NameList.Length > 1)
                                {
                                    bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToMovableObject")));
                                    bw.Write((short)id++);

                                    var ObjName = NameList[1];
                                    if (NameList.Length > 2)
                                        for (int i = 0; i < NameList.Length - 2; i++)
                                            ObjName += $"_{NameList[i + 2]}";
                                    nameBytes = Encoding.Unicode.GetBytes(ObjName);
                                    bw.Write(nameBytes.Length / 2);
                                    bw.Write(nameBytes);

                                    if (dict.TryGetValue("ToMovableObjectProperty", out var value))
                                    {
                                        bw.Write(true);
                                        bw.Write(Str2Hex("AA 27"));
                                        bw.Write((short)MeshId++);

                                        Program.WriteProperty(ParsePropertyText(value), bw);
                                    }
                                    else
                                    {
                                        bw.Write(false);
                                    }

                                    //容器自有世界變換的回填，三個來源依序嘗試：
                                    // 1) 容器節點在 FBX 裡被移動過（全域變換明顯非單位矩陣）→ 以它為準，
                                    //    這樣在 Max 裡拖動 ToMovableObject 才會生效；
                                    // 2) 導出端以 UDP 屬性帶出的容器自身變換（見 FBXExporter）——
                                    //    容器節點平時被固定成單位矩陣，這份 side-channel 才是它真正的
                                    //    Coord，少了它回寫 1s 時碰撞體位置就會變成 0；
                                    // 3) 相容舊 FBX：取子節點(occurrence)的世界變換（舊行為）。
                                    var containerGlobal = 功能.EvaluateGlobalTransform(false);
                                    if (!IsIdentityTransform(containerGlobal))
                                    {
                                        WriteGlobalTransform(containerGlobal, bw);
                                    }
                                    else if (!TryWriteContainerTransform(dict, bw))
                                    {
                                        // 3) 相容「舊 FBX」（沒有 side-channel，例如使用者手上的 1.fbx）：
                                        //    Aspose 的 EvaluateGlobalTransform(false) 取的就是該節點自身的
                                        //    局部矩陣（不含祖先），對 ToMovableObject 而言即為其世界變換，
                                        //    與 child.Transform.TransformMatrix 等價（已 A/B 實測）。
                                        var fallback = 功能.ChildNodes.Count > 0
                                            ? 功能.ChildNodes[0].EvaluateGlobalTransform(false)
                                            : containerGlobal;
                                        WriteGlobalTransform(fallback, bw);
                                    }

                                    //嵌套 object（object occurrence，類別為 Relement）— 即子節點。
                                    //導出端已把容器設為單位矩陣，子節點自身存的就是世界變換與世界空間
                                    //動畫，故這裡直接按局部矩陣寫出即為世界座標，無需再做父子換算。
                                    if (功能.ChildNodes.Count > 0)
                                    {
                                        AA47Select(功能.ChildNodes[0], bw);
                                    }
                                    else
                                    {
                                        Console.WriteLine($"{功能.Name}: 缺少嵌套 object 子節點");
                                        Console.ReadLine();
                                    }

                                    //instanceOrdinal (u32)
                                    uint ordinal = 0;
                                    if (dict.TryGetValue("ToMovableObjectOrdinalProperty", out var ordinalValue))
                                        uint.TryParse(ordinalValue, out ordinal);
                                    bw.Write(ordinal);
                                }
                                else
                                {
                                    Console.WriteLine($"{功能.Name}: 名字不符合 ToMovableObject_Name");
                                    Console.ReadLine();
                                }

                            }
                            else if (功能.Name.StartsWith("ToItemCube_"))
                            {
                                var NameList = 功能.Name.Split('_');
                                if (NameList.Length > 2 && int.TryParse(NameList[2], out int ItemIndex))
                                {
                                    bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToItemCube")));
                                    bw.Write((short)id++);

                                    nameBytes = Encoding.Unicode.GetBytes(NameList[1]);
                                    bw.Write(nameBytes.Length / 2);
                                    bw.Write(nameBytes);

                                    if (dict.TryGetValue("ToItemCubeProperty", out var value))
                                    {
                                        bw.Write(true);
                                        bw.Write(Str2Hex("AA 27"));
                                        bw.Write((short)MeshId++);
                                        Program.WriteProperty(ParsePropertyText(value), bw);
                                    }
                                    else
                                    {
                                        bw.Write(false);
                                    }

                                    var global = 功能.EvaluateGlobalTransform(false);
                                    bw.Write((float)global.m00);
                                    bw.Write((float)global.m10);
                                    bw.Write((float)global.m20);
                                    bw.Write((float)global.m01);
                                    bw.Write((float)global.m11);
                                    bw.Write((float)global.m21);
                                    bw.Write((float)global.m02);
                                    bw.Write((float)global.m12);
                                    bw.Write((float)global.m22);

                                    bw.Write((float)global.m30);
                                    bw.Write((float)global.m31);
                                    bw.Write((float)global.m32);
                                    //縮放融合到矩陣了 這個外部縮放默認
                                    bw.Write((float)1);
                                    bw.Write((float)1);
                                    bw.Write((float)1);

                                    bw.Write((int)ItemIndex);
                                }
                                else
                                {
                                    Console.WriteLine($"{功能.Name}: 名字不符合 ToItemCube_Name_ID");
                                    Console.ReadLine();
                                }

                            }
                            else if (功能.Name.StartsWith("ToBlackPlane_"))
                            {
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToBlackPlane")));
                                bw.Write((short)id++);

                                var Name = 功能.Name.Split('_')[1];
                                nameBytes = Encoding.Unicode.GetBytes(Name);
                                bw.Write(nameBytes.Length / 2);
                                bw.Write(nameBytes);

                                if (dict.TryGetValue("ToBlackPlaneProperty", out var value))
                                {
                                    bw.Write(true);
                                    bw.Write(Str2Hex("AA 27"));
                                    bw.Write((short)MeshId++);

                                    Program.WriteProperty(ParsePropertyText(value), bw);
                                }
                                else
                                {
                                    bw.Write(false);
                                }

                                var Mesh = 功能.Entities.OfType<Mesh>().FirstOrDefault();
                                //必須是平面4個頂點
                                if (Mesh.ControlPoints.Count != 4)
                                {
                                    Console.WriteLine($"ToBlackPlane:{功能.Name} 不是平面?? Ver:{Mesh.ControlPoints.Count}");
                                    Console.ReadLine();
                                }
                                //.1s 的 ToBlackPlane 沒有任何節點變換欄位——這 4 個頂點存的就是「世界座標」
                                //（官方地圖的 BP 節點本來就是單位矩陣，所以頂點＝世界座標）。
                                //因此必須把節點自身的（全域）變換烘進頂點再寫出，做法與 xt_minimap 一致。
                                //否則在 Max 裡被搬動／合併過的 BP 只會寫回網格本地座標，遊戲裡就停在
                                //原圖位置、法線也少了一個旋轉。
                                Matrix4 bpGlobal = 功能.EvaluateGlobalTransform(false);
                                for (int i = 0; i < Mesh.ControlPoints.Count; i++)
                                {
                                    var cp = Mesh.ControlPoints[i];
                                    Vector4 world = bpGlobal * new Vector4((float)cp.X, (float)cp.Y, (float)cp.Z, 1);
                                    bw.Write((float)world.X);
                                    bw.Write((float)world.Y);
                                    bw.Write((float)world.Z);
                                }
                                //法線：w=0 只取線性部分（旋轉／縮放），不含平移；寫出前正規化
                                var NormalData = 功能.Entities.OfType<Mesh>().FirstOrDefault()?.VertexElements.OfType<VertexElementNormal>().FirstOrDefault()?.Data;
                                Vector4 normalIn = NormalData != null
                                    ? new Vector4((float)NormalData[0].X, (float)NormalData[0].Y, (float)NormalData[0].Z, 0)
                                    : new Vector4(0, 1, 0, 0);
                                Vector4 nrm = bpGlobal * normalIn;
                                double nrmLen = Math.Sqrt(nrm.X * nrm.X + nrm.Y * nrm.Y + nrm.Z * nrm.Z);
                                if (nrmLen > 1e-9)
                                    nrm = new Vector4(nrm.X / nrmLen, nrm.Y / nrmLen, nrm.Z / nrmLen, 0);
                                bw.Write((float)nrm.X);
                                bw.Write((float)nrm.Y);
                                bw.Write((float)nrm.Z);

                                if (dict.TryGetValue("ToBlackPlaneProperty2", out value))
                                {
                                    var PropertyList = value.ToString().Split('/');
                                    bw.Write((byte)byte.Parse(PropertyList[0]));
                                    bw.Write((byte)byte.Parse(PropertyList[1]));
                                    bw.Write((byte)byte.Parse(PropertyList[2]));
                                    bw.Write((byte)byte.Parse(PropertyList[3]));
                                }
                                else
                                {
                                    Console.WriteLine($"ToBlackPlane 沒有ToBlackPlaneProperty2? {node.Name}");
                                    Console.ReadLine();
                                }

                            }
                            else
                            {
                                Console.WriteLine($"no handle {功能.Name}");
                                //隨便佔位
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToRoad")));
                                bw.Write((short)id++);

                                var CheckPointName = 功能.Name;
                                bw.Write((int)CheckPointName.Length);
                                bw.Write(Encoding.Unicode.GetBytes(CheckPointName));
                                bw.Write(false);
                                bw.Write(true);//有傳送的時候是true?
                                bw.Write((int)0);
                            }
                        }
                        break;
                    case "ReKart":
                        //動畫處理和生成
                        KartAniMaker(node);
                        ClearNodeAnimations(node);
                        
                        //模型處理
                        var childNodesSnapshot = node.ChildNodes.ToList();
                        var 部件檢查 = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "handle", "seat" };
                        if (!childNodesSnapshot.Any(n => 部件檢查.Contains(n?.Name)))
                        {
                            Console.WriteLine($"Not found handle / seat");
                            Console.ReadLine();
                        }
                        var 特殊處理 = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "CollisionBody", "ShadowPlane" };
                        var OrderNode = childNodesSnapshot.Where(n => !特殊處理.Contains(n.Name)).OrderBy(n =>
                            string.Equals(n.Name, "seat", StringComparison.OrdinalIgnoreCase) ? 0 :
                            string.Equals(n.Name, "handle", StringComparison.OrdinalIgnoreCase) ? 1 :
                            string.Equals(n.Name, "wheel0", StringComparison.OrdinalIgnoreCase) ? 2 :
                            string.Equals(n.Name, "wheel1", StringComparison.OrdinalIgnoreCase) ? 3 :
                            string.Equals(n.Name, "wheel2", StringComparison.OrdinalIgnoreCase) ? 4 :
                            string.Equals(n.Name, "wheel3", StringComparison.OrdinalIgnoreCase) ? 5 : 6
                        ).ToList();

                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);

                        node.Name = "";
                        StructurePRS(node, bw, OrderNode);
                        Modelattr(node, bw);
                        bw.Write(0);

                        var 不存在的元素 = 特殊處理.Except(childNodesSnapshot.Select(n => n.Name));
                        if (不存在的元素.Any())
                            foreach (var item in 不存在的元素)
                                Console.WriteLine($"找不到: {item}");

                        foreach (var item in childNodesSnapshot.Where(n => 特殊處理.Contains(n.Name)).ToList())
                        {
                            switch (item.Name)
                            {
                                case "CollisionBody":
                                    var bbox = item.GetBoundingBox();
                                    bw.Write((float)bbox.Minimum.X);
                                    bw.Write((float)bbox.Maximum.Z * -1);
                                    bw.Write((float)bbox.Minimum.Y);

                                    bw.Write((float)bbox.Maximum.X);
                                    bw.Write((float)bbox.Minimum.Z * -1);
                                    bw.Write((float)bbox.Maximum.Y);
                                    //Console.WriteLine($"newPoint = point pos:[ {bbox.Minimum.X},{bbox.Maximum.Z * -1},{bbox.Minimum.Y}]");
                                    //Console.WriteLine($"newPoint = point pos:[ {bbox.Maximum.X},{bbox.Minimum.Z * -1},{bbox.Maximum.Y}]");
                                    break;
                                case "ShadowPlane":
                                    var ShadowPlaneMesh = item.Entity as Mesh;

                                    float xMin = float.MaxValue;
                                    float xMax = float.MinValue;
                                    float yMin = float.MaxValue;
                                    float yMax = float.MinValue;

                                    foreach (var v in ShadowPlaneMesh.ControlPoints)
                                    {
                                        xMin = Math.Min(xMin, (float)v.X);
                                        xMax = Math.Max(xMax, (float)v.X);
                                        yMin = Math.Min(yMin, (float)v.Y);
                                        yMax = Math.Max(yMax, (float)v.Y);
                                    }

                                    bw.Write(xMax);
                                    bw.Write(yMin);
                                    bw.Write(xMin);
                                    bw.Write(yMax);
                                    break;
                                default:
                                    break;
                            }
                        }

                        break;
                    case "ReCharacter":
                        var faceDummy = node.GetChild("body")?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild("face");
                        if (faceDummy != null)
                            node.AddChildNode(faceDummy);
                        var eyebrow = node.GetChild("body")?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild("eyebrow");
                        if (eyebrow != null)
                            node.AddChildNode(faceDummy);
                        OrderNode = node.ChildNodes
                            .OrderBy(n =>
                            {
                                var name = n.Name?.ToLower();
                                if (n.Name == "body") return 0;
                                if (n.Name == "face") return 1;
                                return 2;
                            })
                            .ThenBy(n => n.Name)
                            .ToList();

                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);

                        node.Name = "";
                        StructurePRS(node, bw, OrderNode);
                        Modelattr(node, bw);
                        bw.Write((int)0);//unknow
                        break;
                    case "KartSequence":
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);

                        bw.Write((int)0); // startFrame
                        bw.Write((int)0); // endFrame
                        bw.Write((int)0); // ReFrame

                        for (int i = 0; i < KartAniTable.Length; i++)
                        {
                            var childNode = node.ChildNodes
                                .FirstOrDefault(c => string.Equals(c.Name, KartAniTable[i], StringComparison.OrdinalIgnoreCase));
                            var kfDataStr = childNode?.GetProperty("KeyframeData")?.ToString();

                            // --- PRS ---
                            if (!string.IsNullOrEmpty(kfDataStr))
                            {
                                var kfItems = kfDataStr.Split('\n')
                                    .Select(KeyframeDataItem.FromString)
                                    .Where(k => k != null)
                                    .ToList();
                                if (kfItems.Count > 0)
                                {
                                    int minTime = kfItems.Min(k => k.Time);
                                    int maxTime = kfItems.Max(k => k.Time);

                                    bw.Write(Str2Hex("AA 47 " + Adler32Hex("PRSTontroller")));
                                    bw.Write((short)id++);
                                    bw.Write((int)0); bw.Write((int)0);
                                    bw.Write((int)0); bw.Write((int)0);
                                    bw.Write((float)1);
                                    bw.Write((int)0);
                                    bw.Write((int)minTime);
                                    bw.Write((int)maxTime);

                                    // T (Position)
                                    var posKfs = kfItems.Where(k => k.Type == "T").ToList();
                                    if (posKfs.Count > 0)
                                    {
                                        bw.Write(true);
                                        bw.Write(Str2Hex("AA 27"));
                                        bw.Write((short)MeshId++);
                                        bw.Write((int)posKfs[0].Value6); // Linear
                                        bw.Write((int)posKfs.Count);
                                        foreach (var kf in posKfs)
                                        {
                                            bw.Write(kf.Time);
                                            bw.Write((float)kf.Value1);
                                            bw.Write((float)kf.Value2);
                                            bw.Write((float)kf.Value3);
                                        }
                                    }
                                    else { bw.Write(false); }

                                    // R (Rotation)
                                    var rotX = kfItems.Where(k => k.Type == "R_X").ToList();
                                    var rotY = kfItems.Where(k => k.Type == "R_Y").ToList();
                                    var rotZ = kfItems.Where(k => k.Type == "R_Z").ToList();
                                    if (rotX.Count > 0 || rotY.Count > 0 || rotZ.Count > 0)
                                    {
                                        bw.Write(true);
                                        bw.Write(Str2Hex("AA 27"));
                                        bw.Write((short)MeshId++);
                                        bw.Write((int)4); // Euler
                                        bw.Write(Str2Hex("02 00 00 00 00 00 00 00"));
                                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00"));

                                        WriteRotationScalar(rotX);
                                        WriteRotationScalar(rotY);
                                        WriteRotationScalar(rotZ);

                                        void WriteRotationScalar(List<KeyframeDataItem> keys)
                                        {
                                            bw.Write((int)0);
                                            bw.Write((int)keys.Count);
                                            for (int ki = 0; ki < keys.Count; ki++)
                                            {
                                                float value = (float)(keys[ki].Value1 * (Math.PI / 180.0));

                                                // 原生 type4 的切線是 Hermite 絕對切線（與 value 同單位），
                                                // 不乘段長、也不是每毫秒速率。等速旋轉時，某一鍵的
                                                // 出切線等於「下一段數值差」、入切線等於「上一段數值差」，
                                                // 這樣每段 Hermite 會退化為線性等速。
                                                // 原本一律寫 0，等於每段都緩入緩出（「轉一下、停一下」）。
                                                // 首鍵入切線與末鍵出切線寫 0，與原版一致。
                                                float incoming = 0f;
                                                float outgoing = 0f;
                                                if (ki > 0)
                                                    incoming = value - (float)(keys[ki - 1].Value1 * (Math.PI / 180.0));
                                                if (ki < keys.Count - 1)
                                                    outgoing = (float)(keys[ki + 1].Value1 * (Math.PI / 180.0)) - value;

                                                bw.Write(keys[ki].Time);
                                                bw.Write(value);
                                                bw.Write(incoming);
                                                bw.Write(outgoing);
                                            }
                                        }
                                    }
                                    else { bw.Write(false); }

                                    // S (Scale)
                                    var scaleKfs = kfItems.Where(k => k.Type == "S").ToList();
                                    if (scaleKfs.Count > 0)
                                    {
                                        bw.Write(true);
                                        bw.Write(Str2Hex("AA 27"));
                                        bw.Write((short)MeshId++);
                                        bw.Write((int)scaleKfs[0].Value6);
                                        bw.Write((int)scaleKfs.Count);
                                        foreach (var kf in scaleKfs)
                                        {
                                            bw.Write(kf.Time);
                                            bw.Write((float)kf.Value1);
                                            bw.Write((float)kf.Value2);
                                            bw.Write((float)kf.Value3);
                                        }
                                    }
                                    else { bw.Write(false); }

                                    // Footer
                                    bw.Write((int)minTime); bw.Write((int)maxTime);
                                    bw.Write((int)minTime); bw.Write((int)maxTime);
                                    bw.Write((int)minTime); bw.Write((int)maxTime);
                                    goto WriteVIS;
                                }
                                else
                                {
                                    // 無 keyframe data，寫入空的 PRSTontroller
                                    goto WriteEmptyPRS;
                                }
                            }
                            else
                            {
                                // 無 childNode，寫入空的 PRSTontroller
                                goto WriteEmptyPRS;
                            }
                        WriteEmptyPRS:
                            {
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("PRSTontroller")));
                                bw.Write((short)id++);
                                bw.Write((int)0); bw.Write((int)0);
                                bw.Write((int)0); bw.Write((int)0);
                                bw.Write((float)1);
                                bw.Write((int)0); bw.Write((int)0);
                                bw.Write((int)0);
                                bw.Write(false); // T
                                bw.Write(false); // R
                                bw.Write(false); // S
                                bw.Write((int)0); bw.Write((int)0);
                                bw.Write((int)0); bw.Write((int)0);
                                bw.Write((int)0); bw.Write((int)0);
                            }
                        WriteVIS:

                            // --- VIS ---
                            bw.Write(Str2Hex("AA 47 " + Adler32Hex("VisTontroller")));
                            bw.Write((short)id++);
                            bw.Write((int)0); bw.Write((int)0);
                            bw.Write((int)0); bw.Write((int)0);
                            bw.Write((float)1);
                            bw.Write((int)0);
                            bw.Write((int)0); bw.Write((int)0);
                            bw.Write(Str2Hex("AA 27"));
                            bw.Write((short)MeshId++);
                            bw.Write((int)3); // NoEasingFloatKeyframe
                            bw.Write((int)1); // count
                            bw.Write((int)0); // time
                            bw.Write(true);   // always visible
                        }
                        break;
                    default: //dummy
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex("Relement")));
                        bw.Write((short)id++);
                        StructurePRS(node, bw);
                        Modelattr(node, bw);
                        break;
                }
            }
            else
            {
                //Mesh / Camera / Geometry
                switch (node.Entity)
                {
                    case Mesh mesh:
                        //"ReCharacter/body" v: 7584 f: 12471 極限?
                        Console.WriteLine($"\"{node.ParentNode.Name}/{node.Name}\" v: {mesh.ControlPoints.Count} f: {mesh.PolygonCount} uv: {mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault()?.Data.Count} n: {mesh.VertexElements.OfType<VertexElementNormal>()?.FirstOrDefault()?.Data.Count}");
                        switch (TypeName)
                        {
                            case "ReCharacter":
                                if (node.Name == "body")
                                {
                                    WriteReToonSkinned(bw, node, mesh);
                                }
                                else
                                {
                                    bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReToonRigid")));
                                    bw.Write((short)id++);
                                    StructurePRS(node, bw);
                                    node.Materials.Clear(); //有默認材質
                                    Modelattr(node, bw);
                                    bw.Write((float)0);
                                    WriteMesh(bw, node, mesh);
                                }
                                break;
                            case "ReKart":
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReToonRigid")));
                                bw.Write((short)id++);
                                StructurePRS(node, bw);
                                node.Materials.Clear(); //有默認材質
                                Modelattr(node, bw);
                                bw.Write((float)0);

                                WriteMesh(bw, node, mesh);
                                break;
                            default:
                                //TrackContainer
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReTriList")));
                                bw.Write((short)id++);
                                StructurePRS(node, bw);
                                Modelattr(node, bw);
                                bw.Write(GetAlphaBias(node));//alphaBias（舊稱 sortDepthBias）

                                bw.Write(Str2Hex("AA 27"));
                                bw.Write((short)MeshId++);

                                //頂點
                                if (mesh.ControlPoints.Count > 0)
                                {
                                    bw.Write((short)mesh.ControlPoints.Count);
                                    bw.Write(true);
                                    foreach (var item in mesh.ControlPoints)
                                    {
                                        bw.Write((float)item.X);
                                        bw.Write((float)item.Y);
                                        bw.Write((float)item.Z);
                                    }
                                }
                                else
                                    bw.Write(false);

                                //HasNormal
                                bw.Write(false);

                                //hasVertexAux
                                if (false)
                                {
                                    bw.Write(true);
                                    foreach (var item in mesh.ControlPoints)
                                    {
                                        bw.Write(Str2Hex("FF FF FF 80"));
                                    }
                                }
                                else
                                {
                                    bw.Write(false);
                                }

                                //UV
                                var uvElements = mesh.VertexElements.OfType<VertexElementUV>().ToList();
                                bw.Write((short)uvElements.Count); // UV Channel 數量
                                bool flipV = ShouldFlipUV(node);
                                foreach (var uvElement in uvElements)
                                {
                                    FVector4[] vertexUVs = new FVector4[mesh.ControlPoints.Count];

                                    bool[] assigned = new bool[mesh.ControlPoints.Count];

                                    int polygonVertexIndex = 0;

                                    foreach (var poly in mesh.Polygons)
                                    {
                                        foreach (int cpIndex in poly)
                                        {
                                            if (polygonVertexIndex >= uvElement.Indices.Count)
                                                break;

                                            int uvIndex = uvElement.Indices[polygonVertexIndex];

                                            if (uvIndex >= 0 && uvIndex < uvElement.Data.Count)
                                            {
                                                if (!assigned[cpIndex])
                                                {
                                                    vertexUVs[cpIndex] = uvElement.Data[uvIndex];
                                                    assigned[cpIndex] = true;
                                                }
                                            }

                                            polygonVertexIndex++;
                                        }
                                    }

                                    // 輸出 Vertex UV
                                    for (int i = 0; i < vertexUVs.Length; i++)
                                    {
                                        var uv = vertexUVs[i];

                                        bw.Write(uv.X);
                                        bw.Write(flipV ? 1 - uv.Y : uv.Y);
                                    }
                                }

                                //AA 47 3B 06 E9 30 MorphTontroller
                                bw.Write(false);

                                //面
                                if (mesh.Polygons != null)
                                {
                                    bw.Write((short)(mesh.PolygonCount * 3));
                                    foreach (var face in mesh.Polygons)
                                    {
                                        bw.Write((short)face[0]);
                                        bw.Write((short)face[1]);
                                        bw.Write((short)face[2]);
                                    }
                                }
                                break;
                        }
                        break;
                    case Camera cam:
                        Console.WriteLine($"{node.Name} -> Camera need delete");
                        Console.ReadLine();
                        break;
                    case Line line:
                        Console.WriteLine($"{node.Name} -> Line need delete");
                        Console.ReadLine();
                        break;
                    default:
                        Console.WriteLine($"{node.Name} -> {node.Entity} wtf???");
                        Console.ReadLine();
                        break;
                }
            }
        }

        private static void KartAniMaker(Node node)
        {
            var Mainobj = new PartObj() { Name = "KartAni" };
            foreach (var KartAni in KartAniTable)
            {
                var AniNode = node.Scene.RootNode.SelectSingleObject(KartAni) as Node;
                if (AniNode != null)
                {
                    var BindPointsDict = GetBindPointsFor(AniNode.Transform).ToDictionary(bp => bp.Name.Trim(), bp => bp);
                    if (BindPointsDict.Count > 0)
                    {
                        var AniObj = new PartObj() { Name = KartAni };
                        //移動動畫序列
                        if (BindPointsDict.TryGetValue("T", out var BindT))
                        {
                            var XSeq = BindT.GetKeyframeSequence("X")?.ToList();
                            var YSeq = BindT.GetKeyframeSequence("Y")?.ToList();
                            var ZSeq = BindT.GetKeyframeSequence("Z")?.ToList();
                            if (XSeq.Count != YSeq.Count || XSeq.Count != ZSeq.Count || YSeq.Count != ZSeq.Count)
                            {
                                Console.WriteLine("動畫序列數量不一致");
                                Console.ReadLine();
                            }

                            for (int i = 0; i < XSeq.Count; i++)
                                AniObj.keyframeDataList.Add(new KeyframeDataItem($"T", (int)Math.Round(XSeq[i].Time * 1000), XSeq[i].Value, YSeq[i].Value, ZSeq[i].Value, 0, 0, (int)XSeq[i].Interpolation));
                        }

                        //旋轉動畫序列
                        if (BindPointsDict.TryGetValue("R", out var BindR))
                        {
                            var XSeq = BindR.GetKeyframeSequence("X")?.ToList();
                            var YSeq = BindR.GetKeyframeSequence("Y")?.ToList();
                            var ZSeq = BindR.GetKeyframeSequence("Z")?.ToList();
                            if (XSeq.Count > 1)
                                foreach (var xx in XSeq)
                                    AniObj.keyframeDataList.Add(new KeyframeDataItem($"R_X", (int)Math.Round(xx.Time * 1000), xx.Value, 0, 0, 0, 0, (int)xx.Interpolation));

                            if (YSeq.Count > 1)
                                foreach (var xx in YSeq)
                                    AniObj.keyframeDataList.Add(new KeyframeDataItem($"R_Y", (int)Math.Round(xx.Time * 1000), xx.Value, 0, 0, 0, 0, (int)xx.Interpolation));

                            if (ZSeq.Count > 1)
                                foreach (var xx in ZSeq)
                                    AniObj.keyframeDataList.Add(new KeyframeDataItem($"R_Z", (int)Math.Round(xx.Time * 1000), xx.Value, 0, 0, 0, 0, (int)xx.Interpolation));
                        }


                        //縮放動畫序列
                        if (BindPointsDict.TryGetValue("S", out var BindS))
                        {
                            var XSeq = BindS.GetKeyframeSequence("X")?.ToList();
                            var YSeq = BindS.GetKeyframeSequence("Y")?.ToList();
                            var ZSeq = BindS.GetKeyframeSequence("Z")?.ToList();

                            if (XSeq.Count != YSeq.Count || XSeq.Count != ZSeq.Count || YSeq.Count != ZSeq.Count)
                            {
                                Console.WriteLine("動畫序列數量不一致");
                                Console.ReadLine();
                            }

                            for (int i = 0; i < XSeq.Count; i++)
                                AniObj.keyframeDataList.Add(new KeyframeDataItem($"S", (int)Math.Round(XSeq[i].Time * 1000), XSeq[i].Value, YSeq[i].Value, ZSeq[i].Value, 0, 0, (int)XSeq[i].Interpolation));
                        }

                        //for (int i = 0; i < AniObj.keyframeDataList.Count; i++)
                        //{
                        //    Console.WriteLine($"{AniObj.keyframeDataList[i].ToString()}");
                        //}
                        Mainobj.Child.Add(AniObj);
                    }
                }
            }

            // 合併所有 AniObj 的 keyframe，按全局時間線拆分
            var allKfs = Mainobj.Child
                .SelectMany(ani => ani.keyframeDataList)
                .ToList();

            var splitAniNode = new Node("KartAni_Split");
            if (allKfs.Count > 0)
            {
                var segmentGroups = new List<List<KeyframeDataItem>>();
                // 取所有 distinct 時間點排序
                var times = allKfs.Select(kf => kf.Time).Distinct().OrderBy(t => t).ToList();
                int gapThreshold = 1000; //超出這個才拆分

                int maxGap = 0;
                for (int t = 1; t < times.Count; t++)
                {
                    int gap = times[t] - times[t - 1];
                    if (gap > maxGap) maxGap = gap;
                }
                Console.WriteLine($"時間線範圍 {times[0]} - {times[times.Count - 1]}, 最大間隔 {maxGap}, 當前閾值 {gapThreshold}");

                var splitPoints = new List<int> { 0 };
                for (int t = 1; t < times.Count; t++)
                {
                    if (times[t] - times[t - 1] > gapThreshold)
                    {
                        Console.WriteLine($"  Clip: {times[t - 1]} -> {times[t]} (間隔 {times[t] - times[t - 1]})");
                        splitPoints.Add(t);
                    }
                }
                splitPoints.Add(times.Count);

                // 時間範圍查找表
                var timeRanges = new List<(int startTime, int endTime)>();
                for (int s = 0; s < splitPoints.Count - 1; s++)
                    timeRanges.Add((times[splitPoints[s]], times[splitPoints[s + 1] - 1]));

                for (int s = 0; s < timeRanges.Count; s++)
                    segmentGroups.Add(new List<KeyframeDataItem>());

                foreach (var kf in allKfs)
                {
                    for (int s = 0; s < timeRanges.Count; s++)
                    {
                        if (kf.Time >= timeRanges[s].startTime && kf.Time <= timeRanges[s].endTime)
                        {
                            segmentGroups[s].Add(kf);
                            break;
                        }
                    }
                }

                for (int s = 0; s < segmentGroups.Count; s++)
                {
                    int segMax = segmentGroups[s].Max(kf => kf.Time);
                    int segMin = segmentGroups[s].Min(kf => kf.Time);
                    int minFrame = (int)Math.Round(segMin / 1000.0 * 30);
                    int maxFrame = (int)Math.Round(segMax / 1000.0 * 30);
                    Console.WriteLine($"  f{s:D2}: Time:{timeRanges[s].startTime}-{timeRanges[s].endTime} Frame: {minFrame}-{maxFrame}");
                }

                for (int s = 0; s < segmentGroups.Count; s++)
                {
                    if (segmentGroups[s].Count == 0) continue;
                    int baseTime = segmentGroups[s].Min(kf => kf.Time);
                    var segNode = new Node("KartSequence");

                    foreach (var AniObj in Mainobj.Child)
                    {
                        var filteredKfs = AniObj.keyframeDataList
                            .Where(kf => kf.Time >= timeRanges[s].startTime && kf.Time <= timeRanges[s].endTime)
                            .ToList();
                        if (filteredKfs.Count == 0) continue;

                        var modNode = new Node(AniObj.Name);
                        var kfLines = new List<string>();
                        foreach (var kf in filteredKfs)
                        {
                            var adjustedKf = new KeyframeDataItem(
                                kf.Type, kf.Time - baseTime,
                                kf.Value1, kf.Value2, kf.Value3,
                                kf.Value4, kf.Value5, kf.Value6);
                            kfLines.Add(adjustedKf.ToString());
                        }
                        modNode.SetProperty("KeyframeData", string.Join("\n", kfLines));
                        foreach (var kv in AniObj.Properties)
                            modNode.SetProperty(kv.Key, kv.Value);

                        segNode.AddChildNode(modNode);
                    }

                    splitAniNode.AddChildNode(segNode);
                }

            }

            var SavePath = Path.GetDirectoryName(_SavePath);
            if (splitAniNode.ChildNodes.Count == 7)
            {
                //完美拆成7個動畫
                for (int i = 0; i < splitAniNode.ChildNodes.Count; i++)
                    using (var bw = new BinaryWriter(new FileStream(Path.Combine(SavePath, $"f{i:D2}.1s"), FileMode.Create, FileAccess.Write)))
                        AA47Select(splitAniNode.ChildNodes[i], bw);
            }
            else
            {
                foreach (var segObj in splitAniNode.ChildNodes)
                    Console.WriteLine($"{segObj.Name}");

                // 只拆出1段: f00-f03 空動畫, f04 順序播放, f05 最後一幀定格, f06 倒放
                var srcSeg = splitAniNode.ChildNodes[0];
                var resultSegs = new Node[7];

                // f00-f03: 空 KartSequence
                for (int i = 0; i < 4; i++)
                    resultSegs[i] = new Node("KartSequence");

                // f04: 原始動畫 (順序播放)
                srcSeg.Name = "KartSequence";
                resultSegs[4] = srcSeg;

                // f05: 最後一幀定格
                {
                    var f05Node = new Node("KartSequence");
                    foreach (var modNode in srcSeg.ChildNodes)
                    {
                        var kfStr = modNode.GetProperty("KeyframeData")?.ToString();
                        if (string.IsNullOrEmpty(kfStr)) continue;
                        var kfs = kfStr.Split('\n')
                            .Select(KeyframeDataItem.FromString)
                            .Where(k => k != null)
                            .ToList();
                        if (kfs.Count == 0) continue;

                        int maxTime = kfs.Max(k => k.Time);
                        var lastKfs = kfs.Where(k => k.Time == maxTime).ToList();

                        var f05Mod = new Node(modNode.Name);
                        f05Mod.Entity = new Mesh();
                        var lines = new List<string>();
                        foreach (var kf in lastKfs)
                        {
                            var newKf = new KeyframeDataItem(kf.Type, 0,
                                kf.Value1, kf.Value2, kf.Value3,
                                kf.Value4, kf.Value5, kf.Value6);
                            lines.Add(newKf.ToString());
                        }
                        f05Mod.SetProperty("KeyframeData", string.Join("\n", lines));
                        foreach (var kv in modNode.Properties)
                        {
                            if (kv.Name == "KeyframeData") continue;
                            f05Mod.SetProperty(kv.Name, kv.Value);
                        }
                        f05Node.AddChildNode(f05Mod);
                    }
                    resultSegs[5] = f05Node;
                }

                // f06: 倒放
                {
                    var f06Node = new Node("KartSequence");
                    foreach (var modNode in srcSeg.ChildNodes)
                    {
                        var kfStr = modNode.GetProperty("KeyframeData")?.ToString();
                        if (string.IsNullOrEmpty(kfStr)) continue;
                        var kfs = kfStr.Split('\n')
                            .Select(KeyframeDataItem.FromString)
                            .Where(k => k != null)
                            .ToList();
                        if (kfs.Count == 0) continue;

                        int maxTime = kfs.Max(k => k.Time);
                        var reversed = kfs.OrderByDescending(k => k.Time).ToList();

                        var f06Mod = new Node(modNode.Name);
                        f06Mod.Entity = new Mesh();
                        var lines = new List<string>();
                        foreach (var kf in reversed)
                        {
                            var rKf = new KeyframeDataItem(kf.Type, maxTime - kf.Time,
                                kf.Value1, kf.Value2, kf.Value3,
                                kf.Value4, kf.Value5, kf.Value6);
                            lines.Add(rKf.ToString());
                        }
                        f06Mod.SetProperty("KeyframeData", string.Join("\n", lines));
                        foreach (var kv in modNode.Properties)
                        {
                            if (kv.Name == "KeyframeData") continue;
                            f06Mod.SetProperty(kv.Name, kv.Value);
                        }
                        f06Node.AddChildNode(f06Mod);
                    }
                    resultSegs[6] = f06Node;
                }

                for (int i = 0; i < resultSegs.Length; i++)
                    using (var bw = new BinaryWriter(new FileStream(Path.Combine(SavePath, $"f{i:D2}.1s"), FileMode.Create, FileAccess.Write)))
                        AA47Select(resultSegs[i], bw);
            }
            //else
            //{
            //    foreach (var segObj in splitAniNode.ChildNodes)
            //        Console.WriteLine($"{segObj.Name}");
            //    Console.WriteLine($"動畫數量: {splitAniNode.ChildNodes.Count} 不正常");
            //    Console.ReadLine();
            //}
        }

        private static void WriteMesh(BinaryWriter bw, Node node, Mesh mesh, bool isToonSkinned = false)
        {
            bw.Write(Str2Hex("AA 27"));
            bw.Write((short)MeshId++);

            //property轉鍵值
            var udp = node.GetProperty("UDP3DSMAX");
            var dict = udp != null ? ParseKeyValueBlock(udp.ToString()) : new Dictionary<string, string>();

            // 描邊顯示模式：wiremode=wire 厚描邊，wiremode=nowire 去描邊，默認淡描邊。
            dict.TryGetValue("wiremode", out var wireMode);
            bool showWireframe = string.Equals(wireMode?.Trim(), "wire", StringComparison.OrdinalIgnoreCase);
            bool showBorder = !string.Equals(wireMode?.Trim(), "nowire", StringComparison.OrdinalIgnoreCase);
            bool flags = showWireframe || !showBorder;
            bool outlineFlags = showWireframe;
            bool splitOutlineTopology = flags;
            var triangleIndices = new int[mesh.PolygonCount, 3];
            var rigidNormalIndices = new int[mesh.PolygonCount, 3];

            if (isToonSkinned)
            {
                //獲取權重表
                var vertexWeights = new Dictionary<int, List<(int boneIndex, double weight)>>();
                foreach (var deformer in mesh.Deformers)
                {
                    if (deformer is SkinDeformer skin)
                    {
                        foreach (var bone in skin.Bones)
                        {
                            if (!BoneTables.TryGetIndex(bone.Node.Name, out var boneIndex))
                                continue;

                            for (int vIndex = 0; vIndex < mesh.ControlPoints.Count; vIndex++)
                            {
                                double w = bone.GetWeight(vIndex);

                                if (w <= 0) continue;

                                if (!vertexWeights.ContainsKey(vIndex))
                                    vertexWeights[vIndex] = new List<(int, double)>();

                                vertexWeights[vIndex].Add((boneIndex, w));
                            }
                        }
                    }
                }

                bw.Write((int)mesh.ControlPoints.Count);
                for (int i = 0; i < mesh.ControlPoints.Count; i++)
                {
                    //頂點
                    bw.Write((float)mesh.ControlPoints[i].X);
                    bw.Write((float)mesh.ControlPoints[i].Y);
                    bw.Write((float)mesh.ControlPoints[i].Z);

                    //Tangent?
                    bw.Write((float)0);
                    bw.Write((float)0);
                    bw.Write((float)0);

                    //寫蒙皮權重表
                    short bone1 = 255;
                    short bone2 = 255;
                    float weight1 = 0;
                    float weight2 = 0;

                    if (vertexWeights.TryGetValue(i, out var list))
                    {
                        var top = list
                            .OrderByDescending(x => x.weight)
                            .Take(2)
                            .ToList();

                        if (top.Count > 0)
                        {
                            bone1 = (short)top[0].boneIndex;
                            weight1 = (float)top[0].weight;
                        }

                        if (top.Count > 1)
                        {
                            bone2 = (short)top[1].boneIndex;
                            weight2 = (float)top[1].weight;
                        }

                        float sum = weight1 + weight2;
                        if (sum > 0)
                        {
                            weight1 /= sum;
                            weight2 /= sum;
                        }
                    }

                    bw.Write(bone1);
                    bw.Write(bone2);
                    bw.Write(weight1);
                    bw.Write(weight2);
                }
            }
            else
            {
                var normalElement = mesh.VertexElements.OfType<VertexElementNormal>().FirstOrDefault();
                var normals = new List<FVector4>();
                var normalMap = new Dictionary<Tuple<float, float, float>, int>();
                var splitVertices = new List<Vector4>();
                var splitVertexMap = new Dictionary<Tuple<int, int>, int>();
                int normalPolygonVertexIndex = 0;

                for (int polygonIndex = 0; polygonIndex < mesh.PolygonCount; polygonIndex++)
                {
                    var polygon = mesh.Polygons[polygonIndex];
                    if (polygon.Length != 3)
                        throw new InvalidDataException("1S 剛性網格只支持三角形，請先將模型三角化。");

                    for (int cornerIndex = 0; cornerIndex < 3; cornerIndex++, normalPolygonVertexIndex++)
                    {
                        int controlPointIndex = polygon[cornerIndex];
                        var normal = GetMappedNormal(normalElement, controlPointIndex, polygonIndex, normalPolygonVertexIndex);
                        var normalKey = Tuple.Create(normal.X, normal.Y, normal.Z);
                        int normalIndex;
                        if (!normalMap.TryGetValue(normalKey, out normalIndex))
                        {
                            normalIndex = normals.Count;
                            normalMap.Add(normalKey, normalIndex);
                            normals.Add(normal);
                        }

                        var splitVertexKey = Tuple.Create(controlPointIndex, splitOutlineTopology ? normalIndex : -1);
                        int splitVertexIndex;
                        if (!splitVertexMap.TryGetValue(splitVertexKey, out splitVertexIndex))
                        {
                            splitVertexIndex = splitVertices.Count;
                            splitVertexMap.Add(splitVertexKey, splitVertexIndex);
                            splitVertices.Add(mesh.ControlPoints[controlPointIndex]);
                        }
                        triangleIndices[polygonIndex, cornerIndex] = splitVertexIndex;
                        rigidNormalIndices[polygonIndex, cornerIndex] = normalIndex;
                    }
                }

                if (splitVertices.Count > ushort.MaxValue || normals.Count > ushort.MaxValue)
                    throw new InvalidDataException("網格數據超過 1S UInt16 索引上限。");

                bw.Write(splitVertices.Count);
                foreach (var item in splitVertices)
                {
                    bw.Write((float)item.X);
                    bw.Write((float)item.Y);
                    bw.Write((float)item.Z);
                }

                bw.Write(normals.Count);
                foreach (var normal in normals)
                {
                    bw.Write(normal.X);
                    bw.Write(normal.Y);
                    bw.Write(normal.Z);
                }
            }

            var uvElement = mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault();
            bool flipV = ShouldFlipUV(node);
            var vertexAttributes = new List<(ushort ControlPoint, ushort Normal, float U, float V)>();
            var attributeIndices = new int[mesh.PolygonCount, 3];
            var attributeMap = new Dictionary<(ushort ControlPoint, ushort Normal, float U, float V), int>();
            int uvPolygonVertexIndex = 0;

            for (int polygonIndex = 0; polygonIndex < mesh.PolygonCount; polygonIndex++)
            {
                var polygon = mesh.Polygons[polygonIndex];
                for (int cornerIndex = 0; cornerIndex < polygon.Length; cornerIndex++, uvPolygonVertexIndex++)
                {
                    int controlPointIndex = isToonSkinned ? polygon[cornerIndex] : triangleIndices[polygonIndex, cornerIndex];
                    int normalIndex = isToonSkinned ? polygon[cornerIndex] : rigidNormalIndices[polygonIndex, cornerIndex];
                    int sourceControlPointIndex = polygon[cornerIndex];
                    int mappedIndex = uvElement == null ? -1 :
                        uvElement.MappingMode == MappingMode.ControlPoint ? sourceControlPointIndex :
                        uvElement.MappingMode == MappingMode.PolygonVertex ? uvPolygonVertexIndex :
                        uvElement.MappingMode == MappingMode.Polygon ? polygonIndex : 0;

                    if (mappedIndex >= 0 && uvElement.ReferenceMode != ReferenceMode.Direct)
                    {
                        if (mappedIndex >= uvElement.Indices.Count)
                            mappedIndex = -1;
                        else
                            mappedIndex = uvElement.Indices[mappedIndex];
                    }

                    float u = 0f;
                    float v = 0f;
                    if (mappedIndex >= 0 && mappedIndex < uvElement.Data.Count)
                    {
                        u = uvElement.Data[mappedIndex].X;
                        v = flipV ? 1 - uvElement.Data[mappedIndex].Y : uvElement.Data[mappedIndex].Y;
                    }

                    var attribute = ((ushort)controlPointIndex, (ushort)normalIndex, u, v);
                    if (!attributeMap.TryGetValue(attribute, out int attributeIndex))
                    {
                        attributeIndex = vertexAttributes.Count;
                        attributeMap.Add(attribute, attributeIndex);
                        vertexAttributes.Add(attribute);
                    }
                    attributeIndices[polygonIndex, cornerIndex] = attributeIndex;
                }
            }

            bw.Write(vertexAttributes.Count);
            foreach (var attribute in vertexAttributes)
            {
                bw.Write(attribute.ControlPoint);
                bw.Write(attribute.Normal);
                bw.Write(attribute.U);
                bw.Write(attribute.V);
            }

            if (mesh.PolygonCount == 0)
            {
                bw.Write((int)0);
            }
            else
            {
                int[,] adjacency = isToonSkinned ? BuildTriangleAdjacency(mesh) : BuildTriangleAdjacency(triangleIndices);
                bw.Write((int)mesh.PolygonCount);
                for (int i = 0; i < mesh.PolygonCount; i++)
                {
                    // 複合頂點屬性索引
                    bw.Write((ushort)attributeIndices[i, 0]);
                    bw.Write((ushort)attributeIndices[i, 1]);
                    bw.Write((ushort)attributeIndices[i, 2]);

                    // ---- triangle adjacency table 三角形邻接表 轮廓检测 ----
                    bw.Write((ushort)(adjacency[i, 0] < 0 ? 0xFFFF : adjacency[i, 0]));
                    bw.Write((ushort)(adjacency[i, 1] < 0 ? 0xFFFF : adjacency[i, 1]));
                    bw.Write((ushort)(adjacency[i, 2] < 0 ? 0xFFFF : adjacency[i, 2]));

                    // vertex index
                    bw.Write((ushort)(isToonSkinned ? mesh.Polygons[i][0] : triangleIndices[i, 0]));
                    bw.Write((ushort)(isToonSkinned ? mesh.Polygons[i][1] : triangleIndices[i, 1]));
                    bw.Write((ushort)(isToonSkinned ? mesh.Polygons[i][2] : triangleIndices[i, 2]));

                    //描邊
                    bw.Write(isToonSkinned ? false : flags);
                    bw.Write(isToonSkinned ? false : outlineFlags);
                }
            }
        }

        private static FVector4 GetMappedNormal(VertexElementNormal element, int controlPointIndex, int polygonIndex, int polygonVertexIndex)
        {
            if (element == null || element.Data.Count == 0)
                return new FVector4(0, 1, 0);

            int index = element.MappingMode == MappingMode.ControlPoint ? controlPointIndex :
                element.MappingMode == MappingMode.PolygonVertex ? polygonVertexIndex :
                element.MappingMode == MappingMode.Polygon ? polygonIndex : 0;
            if (element.ReferenceMode != ReferenceMode.Direct)
                index = index >= 0 && index < element.Indices.Count ? element.Indices[index] : -1;
            if (index < 0 || index >= element.Data.Count)
                return new FVector4(0, 1, 0);

            var value = element.Data[index];
            float length = (float)Math.Sqrt(value.X * value.X + value.Y * value.Y + value.Z * value.Z);
            return length > 0
                ? new FVector4(value.X / length, value.Y / length, value.Z / length)
                : new FVector4(0, 1, 0);
        }

        private static FVector4 GetMappedUV(VertexElementUV element, int controlPointIndex, int polygonIndex, int polygonVertexIndex)
        {
            if (element == null || element.Data.Count == 0)
                return new FVector4(0, 0, 0);

            int index = element.MappingMode == MappingMode.ControlPoint ? controlPointIndex :
                element.MappingMode == MappingMode.PolygonVertex ? polygonVertexIndex :
                element.MappingMode == MappingMode.Polygon ? polygonIndex : 0;
            if (element.ReferenceMode != ReferenceMode.Direct)
                index = index >= 0 && index < element.Indices.Count ? element.Indices[index] : -1;
            return index >= 0 && index < element.Data.Count ? element.Data[index] : new FVector4(0, 0, 0);
        }

        private static int[,] BuildTriangleAdjacency(int[,] triangleIndices)
        {
            int triangleCount = triangleIndices.GetLength(0);
            var adjacency = new int[triangleCount, 3];
            var edgeMap = new Dictionary<Edge, Tuple<int, int>>();
            for (int triangleIndex = 0; triangleIndex < triangleCount; triangleIndex++)
            {
                for (int edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                {
                    adjacency[triangleIndex, edgeIndex] = -1;
                    var edge = new Edge(
                        triangleIndices[triangleIndex, edgeIndex],
                        triangleIndices[triangleIndex, (edgeIndex + 1) % 3]);
                    Tuple<int, int> other;
                    if (edgeMap.TryGetValue(edge, out other))
                    {
                        adjacency[triangleIndex, edgeIndex] = other.Item1;
                        adjacency[other.Item1, other.Item2] = triangleIndex;
                    }
                    else
                    {
                        edgeMap.Add(edge, Tuple.Create(triangleIndex, edgeIndex));
                    }
                }
            }
            return adjacency;
        }

        private static void WriteReToonSkinned(BinaryWriter bw, Node node, Mesh mesh)
        {
            //寫蒙皮模型
            bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReToonSkinned")));
            bw.Write((short)id++);

            //複製出來再清除
            //var BoneList = node.ChildNodes.ToList();
            node.ChildNodes.Clear();
            StructurePRS(node, bw);
            node.Materials.Clear(); //用默認材質
            Modelattr(node, bw);
            bw.Write((float)0);

            //寫mesh
            WriteMesh(bw, node, mesh, true);

            //手動生成骨骼表
            if (false)
            {
                bw.Write(Str2Hex("18 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 B8 35 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 80 BF 00 00 B8 35 00 00 00 00 12 0E 86 BD 00 00 00 00 00 00 00 00 00 00 80 3F D8 1B A3 3E FF 00 01 00 11 00 B0 B5 EF EE 83 AC FF FF 7F 3F D7 1B A3 BE 0C 11 39 36 FF FF 7F BF D3 BB FB A9 11 0E 86 BD FF FF 7F 3F 0C 11 39 36 EF FF B7 35 D8 8E 89 B4 00 00 00 00 00 00 80 3F 00 00 BC B5 00 00 00 00 00 00 BC B5 00 00 B8 35 00 00 80 3F 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 B8 35 00 00 00 00 00 00 01 01 48 6E A9 32 FE BF 50 BA FA FF 7F 3F A6 4C C9 BE 00 44 BC B5 FA FF 7F BF FE BF 50 BA 96 23 85 BD 00 00 80 3F 00 44 BC B5 48 6E A9 32 02 06 D5 B3 FB FF 7F 3F FF BF 50 BA FB 6D BA B5 03 A8 98 3D FF BF 50 3A FB FF 7F 3F 8E 99 8B 36 46 B1 0C B9 21 FC B9 35 0C A3 8B B6 00 00 80 3F 12 63 DE 33 01 00 01 01 48 6E A9 32 FE BF 50 BA FA FF 7F 3F AC CA 0F BF 00 44 BC B5 FA FF 7F BF FE BF 50 BA 3B DD 84 BD 00 00 80 3F 00 44 BC B5 48 6E A9 32 69 29 DC B3 00 00 80 3F 00 00 00 80 00 00 00 00 66 91 2C 3E 00 00 00 00 00 00 80 3F 00 00 00 00 61 B4 0C B9 00 00 00 80 00 00 00 00 00 00 80 3F 66 96 CC AF 02 00 01 01 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 83 E2 7F 3F 28 B9 F5 BC 32 A9 B2 B3 B4 91 2C 3E 28 B9 F5 3C 83 E2 7F 3F 00 00 00 00 43 52 22 B8 32 A9 B2 33 00 00 00 00 00 00 80 3F 1E 25 EC AE 03 00 01 00 00 00 80 33 2E 44 B4 35 FF FF 7F 3F 0D 5C 47 BF 2C 44 BC B5 FE FF 7F BF 2E 44 B4 35 20 0B 89 BD FF FF 7F 3F 2C 44 BC B5 00 00 80 33 C3 C4 18 B4 EC E0 7F 3F 2F 41 FC 3C E1 66 B7 33 D8 1D 47 3D 2F 41 FC BC EC E0 7F 3F 00 00 00 00 A9 70 0D 32 E1 66 B7 B3 00 00 00 00 00 00 80 3F B8 1E 85 28 04 00 01 01 39 29 7D 3F 94 16 B5 35 25 14 18 3E C9 1D 02 BE F4 20 B7 B5 00 00 80 3F 00 40 05 30 11 0E 86 3D 25 14 18 BE B8 17 5A B4 39 29 7D 3F 7E A8 29 BF AC 01 18 3E 5E 3E FC BC 7F 0A 7D 3F E9 E4 64 BD D8 EF 95 BB EE E0 7F BF 64 71 F9 BC BD B3 E6 3A 39 29 7D 3F 00 A0 39 B6 30 14 18 BE 31 18 DF 3C 04 00 01 01 B0 FA 7F 3F 99 40 AC 35 7F 9E 50 3C 71 49 6D BE 2D 44 AC B5 00 00 80 3F 00 00 80 A8 0F 0E 86 3D 7F 9E 50 BC 03 62 8C B2 B0 FA 7F 3F 95 62 33 BF E6 9F 7D 3F 1E 0F AE 33 1A 2C 0B 3E 6F 7D 4A 3E 78 38 AF B3 00 00 80 3F 00 00 00 00 B8 1E 05 B0 1A 2C 0B BE 00 00 00 00 E6 9F 7D 3F 00 00 00 00 06 00 01 01 96 7D 7F 3F 5A F9 7C 3D 8C 38 50 3C D3 85 ED BE 1A F4 7C BD E3 82 7F 3F 20 26 4E BA E2 19 C1 3D 80 9E 50 BC FF FF 8C B2 B0 FA 7F 3F 94 62 33 BF E5 82 7F 3F 02 F8 7C BD 00 00 00 00 94 D0 72 3E 02 F8 7C 3D E5 82 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8F C2 95 B3 07 00 01 01 96 7D 7F 3F 5A F9 7C 3D 8E 38 50 3C 10 01 27 BF 3A D0 4F 3C B9 5A 50 3A B4 FA 7F BF 7D 67 33 3F B6 FE 7C BD DE 82 7F 3F 80 4C 25 37 52 F5 BF 3D 00 00 80 3F 00 00 00 00 00 00 00 00 A1 F8 40 3E 00 00 00 00 00 BC 50 3A FA FF 7F 3F B8 1E 05 B0 00 00 00 00 FA FF 7F BF 00 BC 50 3A A4 70 8D 33 08 00 01 01 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 C1 65 87 3E 00 00 00 00 FB FF 7F 3F FE BE 50 3A EB 51 F2 31 00 00 00 00 FE BE 50 BA FB FF 7F 3F 14 AE 47 B0 09 00 00 00 3A 29 7D BF B0 D4 B6 B5 25 14 18 3E D5 1D 02 BE 10 DF B8 B5 00 00 80 3F 80 3C 05 30 11 0E 86 3D 25 14 18 BE 39 22 5B B4 3A 29 7D BF 7E A8 29 3F A8 01 18 3E 60 3E FC BC 7E 0A 7D BF EA E4 64 BD D0 C1 95 BB EE E0 7F BF 21 73 F9 3C F2 B8 E6 3A 3A 29 7D BF 00 60 3A B6 20 14 18 BE 2D 18 DF BC 04 00 01 01 B0 FA 7F BF C4 B7 C3 B5 7E 9E 50 3C 7D 49 6D BE D4 BB C3 B5 00 00 80 3F 00 00 80 A8 0E 0E 86 3D 7E 9E 50 BC D5 81 9F B2 B0 FA 7F BF 95 62 33 3F E7 9F 7D 3F 61 B9 AC 33 17 2C 0B BE 6D 7D 4A 3E C9 CB AC B3 00 00 80 3F 00 00 00 00 99 99 F9 31 17 2C 0B 3E 00 00 00 00 E7 9F 7D 3F B8 1E 05 31 0B 00 01 01 99 7D 7F BF 7C F6 7C 3D 8C 38 50 3C D9 85 ED BE 3C F1 7C 3D E6 82 7F 3F 20 26 4E BA E3 19 C1 3D 80 9E 50 BC 01 C0 9E B2 B0 FA 7F BF 94 62 33 3F E5 82 7F 3F 02 F8 7C BD 00 00 00 00 94 D0 72 3E 02 F8 7C 3D E5 82 7F 3F 00 00 00 00 29 DC 38 31 00 00 00 00 00 00 00 00 00 00 80 3F C2 F5 80 33 0C 00 01 01 9B 7D 7F BF 7D F6 7C 3D 8E 38 50 3C 14 01 27 BF 3C D0 4F BC 3A 53 50 3A B6 FA 7F BF 7E 67 33 3F DA FB 7C BD E2 82 7F BF 80 31 26 B7 4D F5 BF BD 00 00 80 3F 00 00 00 00 00 00 00 00 99 F8 40 3E 00 00 00 00 00 BC 50 3A FA FF 7F BF 70 FD 04 32 00 00 00 00 FA FF 7F 3F 00 BC 50 3A 3D 0A 83 B3 0D 00 01 01 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 BB 65 87 3E 00 00 00 00 FB FF 7F 3F FF BF 50 BA 9E 7D FA B0 00 00 00 00 FF BF 50 3A FB FF 7F 3F B8 1E 85 AD 0E 00 00 00 E6 DE 50 3D 8E D7 BE BD 35 8D 7E BF C3 6B 9B 3E 70 2F 21 BB AB E2 7E BF 80 D5 BE 3D 08 90 C1 BD 89 AA 7F BF 40 21 17 BB 6A E6 50 BD 5E 23 1F 3E 52 88 7E BF 2A 75 C0 3D 7E E4 50 BD EF A7 98 BD A4 76 C0 3D C9 DD 7E 3F 34 E2 19 3B 4C 8C 4A 39 0E DF 50 3D FA 17 21 BB 8A AA 7F BF 70 D7 0E 3E 02 00 01 01 05 6A 4F 3D BE AA A8 3D 02 CD 7E BF 3E 17 3C 3E A0 D8 D4 3B 33 21 7F BF 36 35 A8 BD D3 C7 81 BD 8A AA 7F BF 40 21 17 BB 8B E6 50 BD 5F 23 1F 3E 3A 0E 7C 3F 58 10 33 3E 00 00 00 00 11 FF 08 3E 58 10 33 BE 3A 0E 7C 3F 00 00 00 00 8F C2 D6 31 00 00 00 00 00 00 00 00 00 00 80 3F B8 1E 85 32 10 00 01 01 73 FF 7F 33 40 BD 3B 33 FF FF 7F BF 73 53 0A 3E 01 00 B8 35 FE FF 7F BF 40 BD 3B B3 37 09 97 BD FF FF 7F BF 01 00 B8 B5 73 FF 7F 33 CB 74 18 3E 01 CD 7E 3F AC AA A8 BD 26 6A 4F BD 5F A7 4F 3D 2E 35 A8 3D 32 21 7F 3F 22 CD D4 BB 8F 52 20 B2 72 E6 50 3D 64 0A 17 3B 8A AA 7F 3F B8 1E 85 B2 11 00 01 01 00 00 B8 35 00 00 80 BF 00 00 00 00 4D 8C 09 BE 00 00 00 00 00 00 80 B3 00 00 80 3F BF 14 0E 38 00 00 80 BF 00 00 BC B5 EE DE 09 AA CC 74 18 3E 00 00 00 00 00 00 80 BF 06 00 40 B3 54 5C 0A 3E 00 00 80 3F 00 00 00 00 00 00 00 00 C2 1E 78 3D 00 00 00 00 06 00 40 B3 00 00 80 3F 00 00 00 00 12 00 01 01 E4 DE 50 BD A2 D7 BE BD 36 8D 7E BF C2 6B 9B 3E 80 5D 21 3B AD E2 7E BF 80 D5 BE 3D 0B 90 C1 BD 8A AA 7F BF 70 F3 16 3B 8C E6 50 3D 6C 23 1F BE 52 88 7E BF 2A 75 C0 3D AB E4 50 3D EF A7 98 BD CA 76 C0 3D C9 DD 7E 3F 42 85 19 BB 4E 5C 4B 39 AF DE 50 BD E6 74 21 3B 8A AA 7F BF 70 D7 0E BE 02 00 01 01 7C 6A 4F BD AA AA A8 3D 00 CD 7E BF 39 17 3C 3E D0 C1 D4 BB 32 21 7F BF 34 35 A8 BD D3 C7 81 BD 8A AA 7F BF 50 F3 16 3B A4 E6 50 3D 6E 23 1F BE 3A 0E 7C 3F 58 10 33 3E 00 00 00 00 13 FF 08 3E 58 10 33 BE 3A 0E 7C 3F 00 00 00 00 B4 D2 92 32 00 00 00 00 00 00 00 00 00 00 80 3F B8 1E 05 2F 14 00 01 01 73 FF 7F 33 40 BD 3B 33 FF FF 7F BF 74 53 0A 3E 01 00 B8 35 FE FF 7F BF 40 BD 3B B3 39 09 97 BD FF FF 7F BF 01 00 B8 B5 73 FF 7F 33 DA 74 18 BE 00 CD 7E 3F AC AA A8 BD 54 6A 4F 3D 61 A7 4F 3D 2E 35 A8 3D 32 21 7F 3F 42 CD D4 3B 1E AF E1 B0 A0 E6 50 BD 68 0A 17 BB 89 AA 7F 3F B8 1E 85 AE 15 00 01 01 00 00 B8 35 00 00 80 BF 00 00 80 B3 4D 8C 09 BE 00 00 00 B3 00 00 80 B3 00 00 80 3F FB 0F 0E 38 FF FF 7F BF 00 00 B4 B5 04 01 04 AA DA 74 18 BE 00 00 C0 34 FF FF 7F BF 02 00 F0 32 56 5C 0A 3E FF FF 7F 3F 00 00 C0 34 00 00 00 00 BF 1E 78 3D 00 00 00 00 02 00 F0 32 00 00 80 3F 00 00 00 00 16 00 01 01"));
            }
            else
            {
                var bones = node.Scene.Library.OfType<Bone>().ToList();
                var skeletons = node.Scene.Library.OfType<Skeleton>().ToList();
                var BoneCount = 24;
                if (TypeName == "ReCharacter") //角色必須24個
                    BoneCount = 24;
                else if (TypeName == "RePet2")
                    BoneCount = 30;

                bw.Write((int)BoneCount);
                for (int i = 0; i < BoneCount; i++)
                {
                    var BoneTable = BoneTables.CharAniTable[i];
                    var bone = bones.Where(b => string.Equals(b.Node.Name, BoneTable.Name, StringComparison.OrdinalIgnoreCase)).ToList();
                    var skeleton = skeletons.Where(b => string.Equals(b.ParentNode.Name, BoneTable.Name, StringComparison.OrdinalIgnoreCase)).ToList();
                    //if (bone.Count > 0)
                    //{
                    //    //有骨骼
                    //    Console.WriteLine(BoneTable.Name);
                    //    Console.WriteLine(bone[0].Transform.ToString());
                    //    // basisX
                    //    bw.Write((float)bone[0].BoneTransform.m00);
                    //    bw.Write((float)bone[0].BoneTransform.m10);
                    //    bw.Write((float)bone[0].BoneTransform.m20);
                    //    bw.Write((float)bone[0].BoneTransform.m30);

                    //    // basisY
                    //    bw.Write((float)bone[0].BoneTransform.m01);
                    //    bw.Write((float)bone[0].BoneTransform.m11);
                    //    bw.Write((float)bone[0].BoneTransform.m21);
                    //    bw.Write((float)bone[0].BoneTransform.m32);

                    //    // basisZ
                    //    bw.Write((float)bone[0].BoneTransform.m02);
                    //    bw.Write((float)bone[0].BoneTransform.m12);
                    //    bw.Write((float)bone[0].BoneTransform.m22);
                    //    bw.Write((float)bone[0].BoneTransform.m31);
                    //}
                    //else
                    //{
                    //    //沒骨骼
                    //    bw.Write(Str2Hex(CharAniMatrix[i]));
                    //}
                    bw.Write(Str2Hex(CharAniMatrix[i]));

                    Matrix4 localMatrix = skeleton[0].ParentNode.Transform.TransformMatrix;
                    // 写入 Row 0 (basisX) - 对 Y 分量取反
                    bw.Write((float)localMatrix.m00);         // X轴 X分量
                    bw.Write((float)localMatrix.m01);        // X轴 Y分量 -> 取反
                    bw.Write((float)localMatrix.m02);         // X轴 Z分量
                    bw.Write((float)localMatrix.m30);         // posX2 (平移X)

                    // 写入 Row 1 (basisY) - 对 X 分量取反
                    bw.Write((float)localMatrix.m10);        // Y轴 X分量 -> 取反
                    bw.Write((float)localMatrix.m11);         // Y轴 Y分量
                    bw.Write((float)localMatrix.m12);         // Y轴 Z分量
                    bw.Write((float)localMatrix.m31);         // posY2 (平移Y)

                    // 写入 Row 2 (basisZ) - 保持不变
                    bw.Write((float)localMatrix.m20);         // Z轴 X分量
                    bw.Write((float)localMatrix.m21);         // Z轴 Y分量
                    bw.Write((float)localMatrix.m22);         // Z轴 Z分量
                    bw.Write((float)localMatrix.m32);         // posZ2 (平移Z)

                    bw.Write(BoneTable.ParentIndex);
                    bw.Write(BoneTable.Flag1);
                    bw.Write(BoneTable.Flag2);
                }
            }

            bw.Write(false);
        }

        private static void Modelattr(Node node, BinaryWriter bw)
        {
            //property轉鍵值
            var udp = node.GetProperty("UDP3DSMAX");
            var dict = udp != null ? ParseKeyValueBlock(udp.ToString()) : new Dictionary<string, string>();

            bw.Write(Str2Hex("00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01"));

            Texture mat = null;
            if (node.Materials != null && node.Materials.Count > 0)
            {
                var material = node.Materials[0];

                // 傳統材質
                mat = material.GetTexture(Material.MapDiffuse) as Texture;

                // ShaderMaterial / Physical Material
                if (mat == null)
                {
                    foreach (var slot in material)
                    {
                        if (slot?.Texture is Texture t &&
                            slot.SlotName.IndexOf(
                                "base_color",
                                StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            mat = t;
                            break;
                        }
                    }
                }

                // 還找不到就取第一張貼圖
                if (mat == null)
                {
                    foreach (var slot in material)
                    {
                        if (slot?.Texture is Texture t)
                        {
                            mat = t;
                            break;
                        }
                    }
                }
            }

            //AA 47 67 05 0D 25 VisTontroller 控制物件顯示/隱藏、遮擋、事件觸發可視化
            bw.Write(false);

            //AA 47 2A 05 4B 22 PRSTontroller
            var AniNode = node.Scene?.RootNode.SelectSingleObject(node.Name) as Node;
            bool IsValidTRSAnimation(Node node2)
            {
                var entity = node2.Entity;
                bool isDummy = entity == null || entity.GetType().Name == "NullNode";
                if (!isDummy)
                    return false;

                bool hasValidChannel = false;
                foreach (var bp in GetBindPointsFor(node2.Transform))
                {
                    foreach (var ch in bp.Channels)
                    {
                        var seq = ch.KeyframeSequence;
                        if (seq == null || seq.Count() < 2)
                            return false;
                        hasValidChannel = true;
                    }
                }
                return hasValidChannel;
            }
            if (IsValidTRSAnimation(node))
            {
                var minTime = 0;
                var maxTime = 0;
                foreach (var bindPoint in GetBindPointsFor(AniNode.Transform))
                {
                    foreach (var ch in bindPoint.Channels)
                    {
                        var seq = ch.KeyframeSequence;
                        if (seq == null || seq.Count() == 0)
                            continue;

                        foreach (var kf in seq)
                        {
                            int time = (int)Math.Round(kf.Time * 1000);
                            if (time < minTime) minTime = time;
                            if (time > maxTime) maxTime = time;
                        }
                    }
                }

                bw.Write(true);
                bw.Write(Str2Hex("AA 47 " + Adler32Hex("PRSTontroller")));
                bw.Write((short)id++);

                //動畫序列header
                bw.Write((int)0);
                bw.Write((int)0);
                bw.Write((int)0); //StartAngle?
                bw.Write((int)0); //EndAngle?
                bw.Write((float)1);
                bw.Write((int)0);
                bw.Write((int)minTime); //startTime
                bw.Write((int)maxTime); //endTime

                var BindPointsDict = GetBindPointsFor(AniNode.Transform).ToDictionary(bp => bp.Name.Trim(), bp => bp);

                //移動動畫序列
                if (BindPointsDict.TryGetValue("T", out var BindT))
                {
                    var XSeq = BindT.GetKeyframeSequence("X")?.ToList();
                    var YSeq = BindT.GetKeyframeSequence("Y")?.ToList();
                    var ZSeq = BindT.GetKeyframeSequence("Z")?.ToList();
                    var sequences = new[] { XSeq, YSeq, ZSeq };
                    // 位置格式要求 XYZ 共用同一时间轴，以关键帧最多的轴为准。
                    // 不合并三轴时间，避免 FBX 浮点时间误差产生额外帧。
                    var referenceSequence = sequences
                        .Where(sequence => sequence != null && sequence.Count > 0)
                        .OrderByDescending(sequence => sequence.Count)
                        .First();
                    var frameTimes = referenceSequence
                        .Select(keyframe => (int)Math.Round(keyframe.Time * 1000))
                        .ToList();

                    Func<int, int, float> sampleValue = (axis, time) =>
                    {
                        var sequence = sequences[axis];
                        if (sequence == null || sequence.Count == 0)
                            return 0f;

                        int nextIndex = sequence.FindIndex(keyframe =>
                            (int)Math.Round(keyframe.Time * 1000) >= time);
                        if (nextIndex < 0)
                            return (float)sequence[sequence.Count - 1].Value;

                        int nextTime = (int)Math.Round(sequence[nextIndex].Time * 1000);
                        if (nextTime == time || nextIndex == 0)
                            return (float)sequence[nextIndex].Value;

                        var previous = sequence[nextIndex - 1];
                        var next = sequence[nextIndex];
                        int previousTime = (int)Math.Round(previous.Time * 1000);
                        if (nextTime == previousTime)
                            return (float)next.Value;

                        float factor = (float)(time - previousTime) / (nextTime - previousTime);
                        return (float)(previous.Value + (next.Value - previous.Value) * factor);
                    };

                    if (XSeq.Count != YSeq.Count || XSeq.Count != ZSeq.Count ||
                        !XSeq.Select(k => (int)Math.Round(k.Time * 1000)).SequenceEqual(
                            YSeq.Select(k => (int)Math.Round(k.Time * 1000))) ||
                        !XSeq.Select(k => (int)Math.Round(k.Time * 1000)).SequenceEqual(
                            ZSeq.Select(k => (int)Math.Round(k.Time * 1000))))
                        Console.WriteLine($"動畫序列不同步，已按時間補幀：X={XSeq.Count}, Y={YSeq.Count}, Z={ZSeq.Count}, 輸出={frameTimes.Count}");

                    bw.Write(true);
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++);
                    //暫時用Linear
                    bw.Write((int)1);
                    bw.Write(frameTimes.Count);
                    foreach (int time in frameTimes)
                    {
                        bw.Write(time);
                        bw.Write(sampleValue(0, time));
                        bw.Write(sampleValue(1, time));
                        bw.Write(sampleValue(2, time));
                    }
                }
                else
                {
                    bw.Write(false);
                }

                //旋轉動畫序列
                if (BindPointsDict.TryGetValue("R", out var BindR))
                {
                    var XSeq = BindR.GetKeyframeSequence("X")?.ToList();
                    var YSeq = BindR.GetKeyframeSequence("Y")?.ToList();
                    var ZSeq = BindR.GetKeyframeSequence("Z")?.ToList();
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++);
                    //暫時用歐拉角
                    bw.Write((int)4);
                    bw.Write(Str2Hex("02 00 00 00 00 00 00 00"));
                    bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00"));//關鍵字

                    // XYZ 順序寫入。type4 的 scalar 軌道必須使用 keyType 0，
                    // 因為 KartSim 對 type4 僅接受 scalar keyType 0 或 3。
                    WriteRotationScalar(XSeq);
                    WriteRotationScalar(YSeq);
                    WriteRotationScalar(ZSeq);

                    void WriteRotationScalar(List<KeyFrame> sequence)
                    {
                        bw.Write((int)0);
                        bw.Write((int)sequence.Count);
                        for (int i = 0; i < sequence.Count; i++)
                        {
                            float angleValue = (float)(sequence[i].Value * (Math.PI / 180.0));

                            // 原生 type4 的切線是 Hermite 絕對切線（與 value 同單位），
                            // 不乘段長、也不是每毫秒速率。等速旋轉時，某一鍵的
                            // 出切線等於「下一段數值差」、入切線等於「上一段數值差」，
                            // 這樣每段 Hermite 會退化為線性等速。
                            // 原本寫的是 (next - previous) / timeDelta（每毫秒斜率），
                            // 量級只有正確值的 1/段長，且入/出寫同值，導致每段
                            // 變成「慢起、加速、慢停」。
                            // 首鍵入切線與末鍵出切線寫 0，與原版一致。
                            float incoming = 0f;
                            float outgoing = 0f;
                            if (i > 0)
                            {
                                float previousValue = (float)(sequence[i - 1].Value * (Math.PI / 180.0));
                                incoming = angleValue - previousValue;
                            }
                            if (i < sequence.Count - 1)
                            {
                                float nextValue = (float)(sequence[i + 1].Value * (Math.PI / 180.0));
                                outgoing = nextValue - angleValue;
                            }

                            bw.Write((int)Math.Round(sequence[i].Time * 1000));
                            bw.Write(angleValue);
                            bw.Write(incoming);
                            bw.Write(outgoing);
                        }
                    }

                }
                else
                {
                    bw.Write(false);
                }


                //縮放動畫序列
                if (BindPointsDict.TryGetValue("S", out var BindS))
                {
                    var XSeq = BindS.GetKeyframeSequence("X")?.ToList();
                    var YSeq = BindS.GetKeyframeSequence("Y")?.ToList();
                    var ZSeq = BindS.GetKeyframeSequence("Z")?.ToList();

                    if (XSeq.Count != YSeq.Count || XSeq.Count != ZSeq.Count || YSeq.Count != ZSeq.Count)
                    {
                        Console.WriteLine("動畫序列數量不一致");
                        Console.ReadLine();
                    }

                    bw.Write(true);
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++);
                    //暫時用Linear
                    bw.Write((int)1);
                    bw.Write((int)XSeq.Count);//xyz數量都一致
                    for (int i = 0; i < XSeq.Count; i++)
                    {
                        bw.Write((int)Math.Round(XSeq[i].Time * 1000));
                        bw.Write((float)XSeq[i].Value);
                        bw.Write((float)YSeq[i].Value);
                        bw.Write((float)ZSeq[i].Value);
                    }
                }
                else
                {
                    bw.Write(false);
                }

                //動畫序列foot
                bw.Write((int)minTime); //StartPosition
                bw.Write((int)maxTime); //EndPosition
                bw.Write((int)minTime); //StartAngleFoot
                bw.Write((int)maxTime); //EndAngleFoot
                bw.Write((int)minTime); //StartScale
                bw.Write((int)maxTime); //EndScale
                Console.WriteLine($"{AniNode.Name} Added Animation");
            }
            else
            {
                bw.Write(false);
            }

            //預留?
            bw.Write(false);
            //AA 47 4B 05 59 23 AlphaProperty
            if (dict.TryGetValue("AlphaProperty", out var value))
            {
                //01 05 00 00 00 06 00 00 00 00 05 00 00 00 00 空氣墻全透明 橙色 / 海浪
                //00 05 00 00 00 06 00 00 00 01 05 00 00 00 7F 濺起的水花 / 方向圓形路牌 / 柵欄
                //00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F 旗子背景透明 / 通用數量多
                bw.Write(true);
                var Alpha = PartObj.AlphaProperty.Parse(value);
                var alphaPayload = SerializeTemplate(w =>
                {
                    w.Write(Alpha.UseBlend ? (byte)1 : (byte)0);
                    w.Write((int)Alpha.SourceColorFactor);
                    w.Write((int)Alpha.DestinationColorFactor);
                    w.Write(Alpha.UseAlpha ? (byte)1 : (byte)0);
                    w.Write((int)Alpha.AlphaFunction);
                    w.Write((byte)Alpha.AlphaRef);
                });
                WriteObjectTemplate("AlphaProperty", alphaPayload, bw);
            }
            else if (node.Name.Contains("_hidden"))
            {
                bw.Write(true);
                WriteObjectTemplate("AlphaProperty", Str2Hex("01 05 00 00 00 06 00 00 00 00 05 00 00 00 00"), bw);
                mat = new Texture();
                mat.FileName = "transparency";
            }
            else if (true) //兜底透明處理
            {
                bw.Write(true);
                WriteObjectTemplate("AlphaProperty", Str2Hex("00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F"), bw);
            }
            else
                bw.Write(false);
            //AA 47 45 06 39 32 BackFaceProperty
            if (dict.TryGetValue("BackFaceProperty", out value))
            {
                bw.Write(true);
                int GetCullMode(string mode) =>
                    mode == "None" ? 1 :
                    mode == "Front" ? 2 :
                    mode == "Back" ? 3 : 0; // 默認值
                WriteObjectTemplate("BackFaceProperty", SerializeTemplate(w => w.Write((int)GetCullMode(value))), bw);
            }
            else if (node.Name.Contains("_backface"))
            {
                bw.Write(true);
                WriteObjectTemplate("BackFaceProperty", SerializeTemplate(w => w.Write((int)1)), bw); //兩面都顯示
            }
            else
                bw.Write(false);
            //AA 47 81 04 AA 19 FogProperty
            bw.Write(false);
            //AA 47 92 04 56 1A MtlProperty
            bw.Write(false);
            //TexProperty / ColorTontroller 
            if (mat != null)
            {
                bw.Write(true);
                bw.Write(Str2Hex("AA 47 " + Adler32Hex("TexProperty")));
                bw.Write((short)id++);
                if (dict.TryGetValue("TexPropertyD3DTextureOp", out value))
                    bw.Write((int)int.Parse(value));
                else
                    bw.Write((int)1);

                //使用材質貼圖
                bw.Write(true);

                string text = Path.GetFileNameWithoutExtension(mat.FileName); //材質名字不需要格式
                var textureNamePayload = SerializeTemplate(w =>
                {
                    w.Write((int)text.Length);
                    w.Write(Encoding.Unicode.GetBytes(text));
                });
                WriteChildTemplate("TextureName", textureNamePayload, bw);
                bw.Write((int)mat.WrapModeU + 1);
                bw.Write((int)mat.WrapModeV + 1);
                int MinFilter = 2;
                //Console.WriteLine(mat.MinFilter);
                bw.Write(MinFilter);
                int MagFilter = 2;
                //Console.WriteLine(mat.MagFilter);
                bw.Write(MagFilter);
                int MipFilter = 2;
                //Console.WriteLine(mat.MipFilter);
                bw.Write(MipFilter);
                int MaxAnisotropy = 1;
                bw.Write(MaxAnisotropy);

                //有限使用我規定的UVTontrollerProperty
                if (dict.TryGetValue("UVTontrollerProperty", out value))
                {
                    //UVTontrollerProperty= 0/0/1/1/0  //簡單生成法  單位秒
                    var UVFloats = value.Split('/').Select(s => float.TryParse(s.Trim(), out float f) ? f : 0f).ToArray();
                    if (UVFloats.Length != 5)
                    {
                        Console.WriteLine($"{node.Name}: UVFloats 格式異常 要求: UVTontrollerProperty= 0/0/1/1/0  目前: UVTontrollerProperty= {value}");
                        Console.ReadLine();
                    }
                    float[] defaults = { 0f, 0f, 1f, 1f, 0f };
                    string[] uvValueNames =
                    {
                        "diffuseMap.coords.U_Offset",
                        "diffuseMap.coords.V_Offset",
                        "diffuseMap.coords.U_Tiling",
                        "diffuseMap.coords.V_Tiling",
                        "diffuseMap.coords.W_Angle"
                    };
                     for (int i = 0; i < UVFloats.Length; i++)
                     {
                         float uvFloat = UVFloats[i];
                         float baseVal = defaults[i];
                         bool hasAnim = uvFloat != baseVal;
                         int endTime = hasAnim ? 6666 : 0;
                         // 如果沒動畫，兩帧都用 baseVal 在 time=0
                         float frame1Time = hasAnim ? endTime : 0;
                         float frame1Val = hasAnim ? uvFloat : baseVal;

                         bw.Write(true);
                         bw.Write(Str2Hex("AA 47 " + Adler32Hex("FloatTontroller")));
                         bw.Write((short)id++);
                         bw.Write((int)0); bw.Write((int)0);
                         bw.Write((int)0); bw.Write((int)0);
                         bw.Write((float)1);
                         bw.Write((int)0);
                         bw.Write((int)0); // startTime
                         bw.Write((int)endTime);

                         var kfPayload = SerializeTemplate(w =>
                         {
                             w.Write((int)0); // Linear
                             w.Write((int)2); // 2 keyframes
                             // Frame 0
                             w.Write((int)0); w.Write(baseVal); w.Write((float)0); w.Write(frame1Val - baseVal);
                             // Frame 1
                             w.Write((int)frame1Time); w.Write(frame1Val); w.Write(frame1Val); w.Write((float)0);
                         });
                         WriteChildTemplate("keyframeDataList:" + uvValueNames[i], kfPayload, bw);
                     }
                }
                else
                {
                    WriteFloatTontroller("FloatTontrollerProperty_diffuseMap.coords.U_Offset", bw);
                    WriteFloatTontroller("FloatTontrollerProperty_diffuseMap.coords.V_Offset", bw);
                    WriteFloatTontroller("FloatTontrollerProperty_diffuseMap.coords.U_Tiling", bw);
                    WriteFloatTontroller("FloatTontrollerProperty_diffuseMap.coords.V_Tiling", bw);
                    WriteFloatTontroller("FloatTontrollerProperty_diffuseMap.coords.W_Angle", bw);

                    void WriteFloatTontroller(string propKey, BinaryWriter w)
                    {
                        if (dict.TryGetValue(propKey, out var v))
                        {
                            Console.WriteLine($"{node.Name} 添加uv動畫: {propKey}");
                            var frames = ParsePropertyText(v).Attributes;
                            var kfs = frames.Values
                                .Select(KeyframeDataItem.FromString)
                                .Where(k => k != null)
                                .OrderBy(k => k.Time)
                                .ToList();
                            if (kfs.Count > 0)
                            {
                                int ftype = (int)kfs[0].Value6; // 0=Linear, 3=Bezier
                                int sTime = kfs.Min(k => k.Time);
                                int eTime = kfs.Max(k => k.Time);

                                w.Write(true);
                                w.Write(Str2Hex("AA 47 " + Adler32Hex("FloatTontroller")));
                                w.Write((short)id++);
                                w.Write((int)0); 
                                w.Write((int)0);
                                w.Write((int)0); 
                                w.Write((int)0);
                                w.Write((float)1);
                                w.Write((int)0);
                                w.Write(sTime);
                                w.Write(eTime);

                                var kfPayload = SerializeTemplate(p =>
                                {
                                    p.Write(ftype);
                                    p.Write(kfs.Count);
                                    foreach (var kf in kfs)
                                    {
                                        p.Write(kf.Time);
                                        p.Write(kf.Value1);
                                        if (ftype == 0) // Linear
                                        {
                                            p.Write(kf.Value2);
                                            p.Write(kf.Value3);
                                        }
                                    }
                                });
                                WriteChildTemplate("keyframeDataList:" + propKey, kfPayload, w);
                                return;
                            }
                        }
                        w.Write(false);
                    }
                }


                //TextureAlpha
                string[] possibleNames = { "opacity", "transparency", "alpha", "TransparencyFactor", "Alpha", "Opacity" };

                object opacityValue = null;
                foreach (var name in possibleNames)
                {
                    opacityValue = mat.GetProperty(name);
                    if (opacityValue != null)
                        break;
                }

                if (opacityValue is double dVal)
                    bw.Write((float)dVal);
                else
                    bw.Write((float)1);

                //AlphaTontroller
                bw.Write(false);

                //交互Property
                /*
                 TextureProperty=- property : ""
                  - road : ""
                    [movable = "true"]
                    [surface = "DF3.0"]

                "DF3.0" 變速  3.0減速   0.5加速  1.0基準?
                "DJ-20/-50/40" 紅色彈簧 當前位置開始偏移 XYZ
                "BS1.0" 綠色加速器 
                "JM2.0/0.2" /紅色彈簧 高度/偏移
                "slip" 打滑
                "리셋" 復位
                "MRx+" 反重力
                "bcharge" 自動集氣
                "retire" 無碰撞體?
                "pit" 未知?

                //踩到的音效 DataRaw\sound\fx\
                            if (nameUpper.Contains("나무") || nameUpper.Contains("WOOD"))
                                roadAttributes["sound"] = "나무다리";
                            else if (nameUpper.Contains("돌") || nameUpper.Contains("STONE"))
                                roadAttributes["sound"] = nameUpper.Contains("다리") ? "돌다리" : "돌바닥";
                            else if (nameUpper.Contains("눈") || nameUpper.Contains("SNOW"))
                                roadAttributes["sound"] = "눈바닥";
                            else if (nameUpper.Contains("모래") || nameUpper.Contains("SAND"))
                                roadAttributes["sound"] = "모래바닥";
                            else if (nameUpper.Contains("물") || nameUpper.Contains("WATER"))
                                roadAttributes["sound"] = "물밟기";
                            else if (nameUpper.Contains("SLIDE"))
                                roadAttributes["sound"] = "미끄러운바닥";
                            else if (nameUpper.Contains("얼음") || nameUpper.Contains("ICE"))
                                roadAttributes["sound"] = "얼음다리";
                            else if (nameUpper.Contains("부스터") || nameUpper.Contains("BOOST"))
                                roadAttributes["sound"] = "부스터존";
                            else if (nameUpper.Contains("수풀") || nameUpper.Contains("GRASS"))
                                roadAttributes["sound"] = "수풀바닥";
                            else if (nameUpper.Contains("강철") || nameUpper.Contains("철") || nameUpper.Contains("METAL"))
                            {
                                // 金屬類：優先用更精確的
                                if (nameUpper.Contains("철길"))
                                    roadAttributes["sound"] = nameUpper.Contains("다리") ? "철길다리" : "철길바닥";
                                else if (nameUpper.Contains("다리"))
                                    roadAttributes["sound"] = "강철다리";
                                else
                                    roadAttributes["sound"] = "철바닥";
                            }

                            // 3. 可移動物件？
                            //if (nameUpper.Contains("MOVABLE") || nameUpper.Contains("MOVE"))
                            //{
                            //    roadAttributes["movable"] = "true";
                            //}

                            var Property = new PropertyNode
                            {
                                Name = "property",
                                Value = "",
                                Attributes = new Dictionary<string, string>(),
                                Children = new List<PropertyNode>
                                {
                                    new PropertyNode
                                    {
                                        Name = "road", //碰撞體
                                        Value = "",
                                        Attributes = roadAttributes,
                                        Children = new List<PropertyNode>()
                                    },
                                    //new PropertyNode
                                    //{
                                    //    Name = "shadowed",
                                    //    Desc = "",
                                    //    Attributes = new Dictionary<string, string>
                                    //    {
                                    //        //{ "r", "128" },
                                    //        //{ "g", "128" },
                                    //        //{ "b", "128" },
                                    //    },
                                    //    Children = new List<PropertyNode>()
                                    //},
                                    //new PropertyNode
                                    //{
                                    //    Name = "alphaBias",
                                    //    Desc = "",
                                    //    Attributes = new Dictionary<string, string>
                                    //    {
                                    //        { "val", "9900" },
                                    //    },
                                    //    Children = new List<PropertyNode>()
                                    //}
                                }
                            };
                            WriteProperty(Property, bw);
                 * */
                if (dict.TryGetValue("TextureProperty", out string textureTree))
                {
                    bw.Write(true);
                    var Property = ParsePropertyText(textureTree);
                    var texPropPayload = SerializeTemplate(w => Program.WriteProperty(Property, w));
                    WriteChildTemplate("TextureProperty", texPropPayload, bw);
                }
                else if (node.Name.Contains("_col"))//名字關鍵字也可以添加碰撞
                {
                    //根據名字來判斷添加碰撞體
                    bw.Write(true);
                    textureTree = "- property : \"\"\r\n  - road : \"\"\r\n";
                    var Property = ParsePropertyText(textureTree);
                    var texPropPayload = SerializeTemplate(w => Program.WriteProperty(Property, w));
                    WriteChildTemplate("TextureProperty", texPropPayload, bw);
                }
                //string[] NoColKeywords = { "TREE", "GRASS","NOCOL" }; //沒碰撞體關鍵字
                //else if (true)//某遊戲關鍵字 !node.Name.Contains("_nocol")
                //{
                //    //根據名字來判斷添加碰撞體
                //    bw.Write(true);
                //    bw.Write(Str2Hex("AA 27"));
                //    bw.Write((short)MeshId++);
                //    textureTree = "- property : \"\"\r\n  - road : \"\"\r\n";
                //    var Property = ParsePropertyText(textureTree);
                //    Program.WriteProperty(Property, bw);
                //}
                else
                {
                    bw.Write(false);
                }
            }
            else
                bw.Write(false);
            //ToonProperty
            bw.Write(false);
            //WireProperty
            bw.Write(false);
            //ZBufProperty
            if (dict.TryGetValue("ZBufProperty", out value))
            {
                bw.Write(true);
                int zDepth = int.Parse(value.Split('/')[0]);
                byte zWrite = (byte)int.Parse(value.Split('/')[1]);
                WriteObjectTemplate("ZBufProperty", SerializeTemplate(w =>
                {
                    w.Write(zDepth);
                    w.Write(zWrite);
                }), bw);
            }
            else
                bw.Write(false);
            //_additionalProp
            // 節點自有的附加屬性樹（碰撞標記 ob / press 就在這裡）。導出端以
            // "AdditionalProperty" 這個 UDP 鍵帶出，這裡必須原樣回填；以前一律寫 false，
            // 於是 Relement 的 ob 標記在回寫 1s 時被抹掉，遊戲端就找不到碰撞三角。
            if (dict.TryGetValue("AdditionalProperty", out value))
            {
                bw.Write(true);
                bw.Write(Str2Hex("AA 27"));
                bw.Write((short)MeshId++);
                Program.WriteProperty(ParsePropertyText(value), bw);
            }
            else
            {
                bw.Write(false);
            }
        }
        public static void StructurePRS(Node node, BinaryWriter bw, List<Node> OrderNode = null)
        {
            var nameBytes = Encoding.Unicode.GetBytes(node.Name);
            bw.Write(nameBytes.Length / 2);
            bw.Write(nameBytes);

            if (OrderNode != null)
            {
                bw.Write((short)OrderNode.Count);
                bw.Write((short)0);
                foreach (var nodes in OrderNode)
                    AA47Select(nodes, bw);
            }
            else
            {
                bw.Write((short)node.ChildNodes.Count);
                bw.Write((short)0);
                foreach (var nodes in node.ChildNodes)
                    AA47Select(nodes, bw);
            }

            var m = node.Transform.TransformMatrix;
            //.1s 的 basis 三行就是本地矩陣 W 的三行，W 與 Aspose 矩陣互為轉置：
            //  W row0 = (m00, m10, m20), W row1 = (m01, m11, m21), W row2 = (m02, m12, m22)
            double c00 = m.m00, c01 = m.m10, c02 = m.m20;
            double c10 = m.m01, c11 = m.m11, c12 = m.m21;
            double c20 = m.m02, c21 = m.m12, c22 = m.m22;
            double Len(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);
            double Dot(double ax, double ay, double az, double bx, double by, double bz) =>
                ax * bx + ay * by + az * bz;
            //遊戲還原規則是 M[row][col] = basis[row][col] * scale[col]（即 M = basis · diag(scale)），
            //所以第 col 個縮放必須取「本地矩陣第 col 條行軸」的長度，也就是 W 的第 col 個
            //行向量 (c0col, c1col, c2col) 的長度；basis 再對每一行逐分量除掉對應的縮放。
            //先前誤把 W 的「每一行」長度當成縮放，遇到 90° 倍數旋轉（三軸只是互換或反向）時，
            //縮放就被放到錯的軸上（三軸縮放不同才看得出來）。
            var sx = Len(c00, c10, c20);
            var sy = Len(c01, c11, c21);
            var sz = Len(c02, c12, c22);
            //縮放必須拆到外部 scale：PRSTontroller 的縮放動畫是乘在 basis 每一列上的，
            //留在矩陣裡會與動畫縮放相乘(或連同 basis 被旋轉動畫替換而丟失)。
            //僅當三列接近正交(無 shear)時才拆，否則拆解會丟失剪切，維持融合寫法。
            const double eps = 1e-4;
            bool canExtract = sx > eps && sy > eps && sz > eps
                && Math.Abs(Dot(c00, c10, c20, c01, c11, c21)) <= eps * sx * sy
                && Math.Abs(Dot(c00, c10, c20, c02, c12, c22)) <= eps * sx * sz
                && Math.Abs(Dot(c01, c11, c21, c02, c12, c22)) <= eps * sy * sz;
            double b00, b01, b02, b10, b11, b12, b20, b21, b22;
            double outSx, outSy, outSz;
            if (canExtract)
            {
                b00 = c00 / sx; b01 = c01 / sy; b02 = c02 / sz;
                b10 = c10 / sx; b11 = c11 / sy; b12 = c12 / sz;
                b20 = c20 / sx; b21 = c21 / sy; b22 = c22 / sz;
                outSx = sx;
                outSy = sy;
                outSz = sz;
            }
            else
            {
                b00 = c00; b01 = c01; b02 = c02;
                b10 = c10; b11 = c11; b12 = c12;
                b20 = c20; b21 = c21; b22 = c22;
                outSx = 1;
                outSy = 1;
                outSz = 1;
            }

            bw.Write((float)b00);
            bw.Write((float)b01);
            bw.Write((float)b02);
            bw.Write((float)b10);
            bw.Write((float)b11);
            bw.Write((float)b12);
            bw.Write((float)b20);
            bw.Write((float)b21);
            bw.Write((float)b22);

            bw.Write((float)node.Transform.Translation.X);
            bw.Write((float)node.Transform.Translation.Y);
            bw.Write((float)node.Transform.Translation.Z);
            bw.Write((float)outSx);
            bw.Write((float)outSy);
            bw.Write((float)outSz);

            var bb = node.GetBoundingBox();
            if (node.Entity is Mesh mesh)
                bb = mesh.GetBoundingBox();
            bw.Write((float)bb.Minimum.X);
            bw.Write((float)bb.Minimum.Y);
            bw.Write((float)bb.Minimum.Z);
            bw.Write((float)bb.Maximum.X);
            bw.Write((float)bb.Maximum.Y);
            bw.Write((float)bb.Maximum.Z);

        }
        public static string Adler32Hex(string s)
        {
            uint Adler32(string input)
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
            uint adler = Adler32(s);
            byte[] leBytes = BitConverter.GetBytes(adler);
            if (!BitConverter.IsLittleEndian)
                Array.Reverse(leBytes); // 确保是小端序

            string hexStr = string.Join(" ", leBytes.Select(b => $"{b:X2}"));
            return hexStr;
        }
        public static byte[] Str2Hex(string hexString)
        {
            return hexString
            .Split(' ', (char)StringSplitOptions.RemoveEmptyEntries)   // 按空格分割
            .Select(b => Convert.ToByte(b, 16))                 // 每個轉成byte
            .ToArray();
        }
        public static void AutoSplitTrackLineByCheckpoints(Node node, BinaryWriter bw)
        {
            var track = node.ChildNodes.FirstOrDefault(o => o.Name.IndexOf("CheckPoint_TrackLine", StringComparison.OrdinalIgnoreCase) >= 0);
            if (track == null)
            {
                Console.WriteLine($"Obj not found: CheckPoint_TrackLine");
                Console.ReadLine();
            }

            //使用了矩陣來適配軸的問題
            var tlPoints = track.Entities.OfType<Line>().FirstOrDefault()?.ControlPoints;
            if (tlPoints == null)
            {
                bw.Write((int)0);
                return;
            }
            // 烘焙頂點
            Matrix4 globalMatrix = track.EvaluateGlobalTransform(false);
            for (int i = 0; i < tlPoints.Count; i++)
            {
                var p = tlPoints[i];

                Vector4 local = new Vector4(
                    (float)p.X,
                    (float)p.Y,
                    (float)p.Z,
                    1);

                Vector4 world = globalMatrix * local;

                tlPoints[i] = new Vector4(
                    world.X,
                    world.Y,
                    world.Z,
                    1);
            }
            track.Transform.TransformMatrix = Matrix4.Identity;

            //CheckPoint_檢查點的頂點收集
            var cpNodes = node.ChildNodes.Where(o => o.Name.IndexOf("CheckPoint_", StringComparison.OrdinalIgnoreCase) >= 0 && o.Name.IndexOf("CheckPoint_trackline", StringComparison.OrdinalIgnoreCase) < 0).ToList();
            if (cpNodes.Count <= 0)
            {
                Console.WriteLine($"Obj not found: CheckPoint_*");
                Console.ReadLine();
            }
            var cpInfo = new List<(Node cp, float[] pos, int nearestIndex, string ObjName)>();

            // 计算每个CP中心 + TrackLine最近点
            foreach (var cpNode in cpNodes)
            {
                float[] center = new float[3];
                var cpVertices = cpNode.Entities.OfType<Mesh>().FirstOrDefault().ControlPoints;

                //烘焙頂點
                globalMatrix = cpNode.EvaluateGlobalTransform(false);
                for (int i = 0; i < cpVertices.Count; i++)
                {
                    var p = cpVertices[i];

                    Vector4 local = new Vector4(
                        (float)p.X,
                        (float)p.Y,
                        (float)p.Z,
                        1);

                    Vector4 world = globalMatrix * local;

                    cpVertices[i] = new Vector4(
                        world.X,
                        world.Y,
                        world.Z,
                        1);
                }
                cpNode.Transform.TransformMatrix = Matrix4.Identity;

                //適配中心軸
                foreach (var v in cpVertices)
                {
                    center[0] += (float)v.X;
                    center[1] += (float)v.Y;
                    center[2] += (float)v.Z;
                }
                center[0] /= cpVertices.Count;
                center[1] /= cpVertices.Count;
                center[2] /= cpVertices.Count;

                // --- 找 TrackLine 最近點 ---
                int nearest = 0;
                float minDist = float.MaxValue;

                for (int i = 0; i < tlPoints.Count; ++i)
                {
                    var t = tlPoints[i];
                    float dx = (float)t.X - center[0];
                    float dy = (float)t.Y - center[1];
                    float dz = (float)t.Z - center[2];
                    float dist = dx * dx + dy * dy + dz * dz;

                    if (dist < minDist)
                    {
                        minDist = dist;
                        nearest = i;
                    }
                }
                // --- ✅ 嚴格幾何檢查：最近點是否落在 CheckPoint 四邊形面內---
                if (cpVertices.Count == 4)
                {
                    var pVector = tlPoints[nearest]; // pVector 是 Vector3 (或 Vector4) 類型
                    float[] p = new float[] { (float)pVector.X, (float)pVector.Y, (float)pVector.Z }; // 手動轉換為 float[]
                    var v0 = cpVertices[0];
                    var v1 = cpVertices[1];
                    var v2 = cpVertices[2];
                    var v3 = cpVertices[3];

                    float minX = Math.Min(Math.Min((float)v0.X, (float)v1.X), Math.Min((float)v2.X, (float)v3.X));
                    float maxX = Math.Max(Math.Max((float)v0.X, (float)v1.X), Math.Max((float)v2.X, (float)v3.X));
                    float minY = Math.Min(Math.Min((float)v0.Y, (float)v1.Y), Math.Min((float)v2.Y, (float)v3.Y));
                    float maxY = Math.Max(Math.Max((float)v0.Y, (float)v1.Y), Math.Max((float)v2.Y, (float)v3.Y));
                    float minZ = Math.Min(Math.Min((float)v0.Z, (float)v1.Z), Math.Min((float)v2.Z, (float)v3.Z));
                    float maxZ = Math.Max(Math.Max((float)v0.Z, (float)v1.Z), Math.Max((float)v2.Z, (float)v3.Z));

                    // ✅ 關鍵：放寬容差到 （0.01 米）
                    const float axisTol = 0.01f;

                    bool isXFixed = (maxX - minX) <= axisTol;
                    bool isYFixed = (maxY - minY) <= axisTol;
                    bool isZFixed = (maxZ - minZ) <= axisTol;

                    bool valid = false;

                    if (isYFixed)
                    {
                        // Y 固定 → CheckPoint 在 XZ 平面（最常見的賽道拱門）
                        if (p[0] >= minX && p[0] <= maxX &&
                            p[2] >= minZ && p[2] <= maxZ)
                        {
                            valid = true;
                        }
                    }
                    else if (isXFixed)
                    {
                        if (p[1] >= minY && p[1] <= maxY &&
                            p[2] >= minZ && p[2] <= maxZ)
                        {
                            valid = true;
                        }
                    }
                    else if (isZFixed)
                    {
                        if (p[0] >= minX && p[0] <= maxX &&
                            p[1] >= minY && p[1] <= maxY)
                        {
                            valid = true;
                        }
                    }
                    else
                    {
                        // 🛑 真正非軸對齊（極少見）：可選擇放寬為 3D AABB 或報錯
                        // 這裡保守起見，用 3D 包圍盒（最寬鬆）
                        if (p[0] >= minX && p[0] <= maxX &&
                            p[1] >= minY && p[1] <= maxY &&
                            p[2] >= minZ && p[2] <= maxZ)
                        {
                            valid = true;
                        }
                    }

                    if (!valid)
                    {
                        Console.WriteLine($"{cpNode.Name}: {minX}  {maxX}  {minY}  {maxY}  {minZ}  {maxZ} 不在TrackLine點上 ({p[0]:F3},{p[1]:F3},{p[2]:F3})");
                        Console.ReadLine();
                    }
                }

                cpInfo.Add((cpNode, center, nearest, cpNode.Name));
            }

            // 按所在 trackline index 排序
            cpInfo = cpInfo.OrderBy(c => c.nearestIndex).ToList();
            var segments = new List<(string CheckName, Node cp, int TrackStartIndex, int TrackEndIndex, List<float[]> Points)>();

            for (int i = 0; i < cpInfo.Count; i++)
            {
                int startIndex = cpInfo[i].nearestIndex;
                int endIndex;

                // 最後一段要連回第一段的起點（閉環）
                if (i == cpInfo.Count - 1)
                    endIndex = cpInfo[0].nearestIndex; // 連回 start 的位置
                else
                    endIndex = cpInfo[i + 1].nearestIndex;

                string checkName = cpInfo[i].ObjName;
                string[] parts = checkName.Split(new string[] { "_CheckPoint_" }, 2, StringSplitOptions.None);

                //string prefix = parts[0]; // "RoadObj001"
                //string suffix = parts.Length > 1 ? parts[1] : ""; // "4"（或 "lifein_warpnext"）

                List<float[]> segmentPoints = new List<float[]>();

                // 處理閉環（end 跨越數組末尾）
                if (i == cpInfo.Count - 1 && endIndex <= startIndex)
                {
                    // 從 startIndex 到結尾
                    segmentPoints.AddRange(tlPoints.Skip(startIndex).Take(tlPoints.Count - startIndex).Select(v => new float[] { (float)v.X, (float)v.Y, (float)v.Z }).ToList()); // ✅ 使用 LINQ + 轉換
                    // 從開頭到 endIndex（包含）
                    segmentPoints.AddRange(tlPoints.Skip(0).Take(endIndex + 1).Select(v => new float[] { (float)v.X, (float)v.Y, (float)v.Z }).ToList()); // ✅ 使用 LINQ + 轉換
                }
                else
                {
                    if (endIndex < startIndex) continue; // 安全檢查
                    int count = endIndex - startIndex + 1;
                    if (count < 2) continue;
                    segmentPoints = tlPoints.Skip(startIndex).Take(count).Select(v => new float[] { (float)v.X, (float)v.Y, (float)v.Z }).ToList(); // ✅ 使用 LINQ + 轉換
                }
                segments.Add((checkName, cpInfo[i].cp, startIndex, endIndex, segmentPoints));
            }

            // 寫入檢查點數量
            bw.Write((int)segments.Count);
            string text = "";
            foreach (var seg in segments)
            {
                //傳送檢查點名字 lifein/lifeup  liftin01/liftup01  liftin02/liftup02
                string[] CheckPointParts = seg.CheckName.Split('_');
                if (CheckPointParts.Length > 2)
                    text = CheckPointParts[2];
                else
                    text = seg.CheckName;
                bw.Write((int)text.Length);
                bw.Write(Encoding.Unicode.GetBytes(text));

                //寫入檢查點模型頂點（原 CheckObj 的 Vertices）
                var checkpoint = seg.cp.Entities.OfType<Mesh>().FirstOrDefault();
                bw.Write((int)checkpoint.ControlPoints.Count);
                foreach (var cp in checkpoint.ControlPoints)
                {
                    bw.Write((float)cp.X); 
                    bw.Write((float)cp.Y); 
                    bw.Write((float)cp.Z);
                }

                //平面檢查點索引 開頭2個是平面 其他是高墻
                bw.Write((int)2);
                if (checkpoint.Polygons.Count == 1)
                {
                    //可能是四角面，拆成兩個三角形 0,1,2 和 0,2,3
                    bw.Write((UInt16)checkpoint.Polygons[0][0]);
                    bw.Write((UInt16)checkpoint.Polygons[0][1]);
                    bw.Write((UInt16)checkpoint.Polygons[0][2]);
                    bw.Write((UInt16)checkpoint.Polygons[0][0]);
                    bw.Write((UInt16)checkpoint.Polygons[0][2]);
                    bw.Write((UInt16)checkpoint.Polygons[0][3]);
                }
                else
                {
                    for (int i = 0; i < 2; i++)
                    {
                        bw.Write((UInt16)checkpoint.Polygons[i][0]);
                        bw.Write((UInt16)checkpoint.Polygons[i][1]);
                        bw.Write((UInt16)checkpoint.Polygons[i][2]);
                    }
                }

                //機關名字 warpnext 傳送 rail滑軌
                if (CheckPointParts.Length > 3)
                    text = CheckPointParts[3];
                else
                    text = "";
                bw.Write((int)text.Length);
                bw.Write(Encoding.Unicode.GetBytes(text));

                //高墻檢查點索引
                int WallFaceCount = checkpoint.PolygonCount - 2;
                bw.Write((int)WallFaceCount);
                for (int i = 0; i < WallFaceCount; i++)
                {
                    bw.Write((UInt16)checkpoint.Polygons[i + 2][0]);
                    bw.Write((UInt16)checkpoint.Polygons[i + 2][1]);
                    bw.Write((UInt16)checkpoint.Polygons[i + 2][2]);
                }

                //寫入 TrackLine 頂點數量和頂點
                var trackPoints = new List<(float x, float y, float z)>();
                foreach (var p in seg.Points)
                    trackPoints.Add((p[0], p[1], p[2]));

                bw.Write(trackPoints.Count);
                for (int i = 0; i < trackPoints.Count; i++)
                {
                    var (x, y, z) = trackPoints[i];
                    bw.Write((float)x);
                    bw.Write((float)y);
                    bw.Write((float)z);

                    Vector3 Normalize(Vector3 v)
                    {
                        float len = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
                        if (len < 1e-9f) return new Vector3(0, 0, 0);
                        return new Vector3(v.X / len, v.Y / len, v.Z / len);
                    }
                    // forward 計算（XYZ方向）
                    Vector3 forward;
                    if (i < trackPoints.Count - 1)
                    {
                        var next = trackPoints[i + 1];
                        forward = new Vector3(next.x - x, next.y - y, 0);
                    }
                    else
                    {
                        var prev = trackPoints[i - 1];
                        forward = new Vector3(x - prev.x, y - prev.y, 0);
                    }
                    forward = Normalize(forward);

                    // 旋轉 -90°（你的原規則）
                    Vector3 rotatedForward = new Vector3(forward.Y, -forward.X, 0);

                    // Right = Up × Forward
                    Vector3 right = Vector3.Cross(new Vector3(0, 0, 1), rotatedForward);
                    right = Normalize(right);

                    // Recompute Up = Forward × Right
                    Vector3 actualUp = Vector3.Cross(rotatedForward, right);
                    actualUp = Normalize(actualUp);
                    bw.Write(right.X); bw.Write(right.Y); bw.Write(right.Z);
                    bw.Write(actualUp.X); bw.Write(actualUp.Y); bw.Write(actualUp.Z);
                    double yaw = Math.Atan2(rotatedForward.Y, rotatedForward.X) * 180.0 / Math.PI;

                    Console.WriteLine($"{seg.CheckName,-8} Point:{i,-3}: x:{x,-9} y:{y,-9} z:{z,-9} Yaw:{yaw:F2}°");
                }
            }
        }
        public static PropertyNode ParsePropertyText(string text, string GetProperty = "")
        {
            string ParseQuotedValue(string raw)
            {
                raw = raw.Trim();

                if (raw.Length >= 2 && raw.StartsWith("\"") && raw.EndsWith("\""))
                {
                    // 去掉外层引号
                    string inner = raw.Substring(1, raw.Length - 2);

                    // 处理转义字符
                    inner = inner.Replace("\\\"", "\"");
                    inner = inner.Replace("\\\\", "\\");

                    return inner;
                }

                return raw;
            }

            if (string.IsNullOrWhiteSpace(text))
                return null;

            var lines = text
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            // 如果指定了要获取的属性名
            if (!string.IsNullOrEmpty(GetProperty))
            {
                // 查找形如 "PropertyName=value" 或 "PropertyName=..." 的行
                int startLineIndex = -1;
                string propertyPrefix = GetProperty + "=";

                for (int i = 0; i < lines.Count; i++)
                {
                    var trimmedLine = lines[i].Trim();
                    if (trimmedLine.StartsWith(propertyPrefix))
                    {
                        startLineIndex = i;
                        break;
                    }
                }

                if (startLineIndex != -1)
                {
                    // 找到匹配行后，收集所有属于这个属性的行
                    var propertyLines = new List<string>();

                    // 处理起始行：提取等号后的内容
                    string startLineContent = lines[startLineIndex].Trim();
                    int equalsIndex = startLineContent.IndexOf('=');
                    if (equalsIndex != -1)
                    {
                        string valuePart = startLineContent.Substring(equalsIndex + 1).Trim();
                        if (!string.IsNullOrEmpty(valuePart))
                        {
                            propertyLines.Add(valuePart);
                        }
                    }

                    // 检查后续行是否有相同或更大的缩进（表示属于这个属性的子内容）
                    for (int i = startLineIndex + 1; i < lines.Count; i++)
                    {
                        string currentLine = lines[i];

                        // 计算当前行的缩进
                        int currentIndent = currentLine.TakeWhile(c => c == ' ').Count() / 2;

                        // 判断是否是新的顶级属性定义（以字母或-开头且缩进为0）
                        bool isNewProperty = currentLine.Trim().Length > 0 &&
                                           (char.IsLetter(currentLine.Trim()[0]) || currentLine.Trim().StartsWith("-")) &&
                                           currentIndent == 0;

                        if (isNewProperty)
                        {
                            break; // 遇到新的顶级属性定义，结束收集
                        }

                        // 如果不是新的顶级属性定义，那么这行属于当前属性
                        propertyLines.Add(lines[i]);
                    }

                    // 使用收集到的属性行进行解析
                    lines = propertyLines;
                }
                else
                {
                    // 如果没找到指定的属性，返回null
                    return null;
                }
            }

            Stack<(PropertyNode node, int indent)> stack = new Stack<(PropertyNode node, int indent)>();
            PropertyNode root = null;

            foreach (var rawLine in lines)
            {
                int spaceCount = rawLine.TakeWhile(c => c == ' ').Count();
                int indent = spaceCount / 2;
                string line = rawLine.Trim();

                // 1️⃣ 节点
                if (line.StartsWith("- "))
                {
                    // 解析 name : value
                    string content = line.Substring(2);
                    int splitIndex = content.IndexOf(':');

                    string name = content.Substring(0, splitIndex).Trim();
                    string rawValue = content.Substring(splitIndex + 1).Trim();
                    string value = ParseQuotedValue(rawValue);

                    var node = new PropertyNode
                    {
                        Name = name,
                        Value = value,
                        Attributes = new Dictionary<string, string>(),
                        Children = new List<PropertyNode>()
                    };

                    if (stack.Count == 0)
                    {
                        root = node;
                        stack.Push((node, indent));
                        continue;
                    }

                    // 回退到正确层级
                    while (stack.Count > 0 && stack.Peek().indent >= indent)
                        stack.Pop();

                    if (stack.Count > 0)
                        stack.Peek().node.Children.Add(node);

                    stack.Push((node, indent));
                }

                // 2️⃣ 属性
                else if (line.StartsWith("["))
                {
                    var current = stack.Peek().node;

                    string content = line.Trim('[', ']');
                    int splitIndex = content.IndexOf('=');

                    string key = content.Substring(0, splitIndex).Trim();
                    string rawValue = content.Substring(splitIndex + 1).Trim();
                    string value = ParseQuotedValue(rawValue);

                    current.Attributes[key] = value;
                }
                else
                {
                    root = new PropertyNode
                    {
                        Name = GetProperty,
                        Value = rawLine,
                        Attributes = new Dictionary<string, string>(),
                        Children = new List<PropertyNode>()
                    };
                }
            }

            return root;
        }
        //網格的 alphaBias（f32，緊接在屬性插槽之後）。官方檔案每個網格的這個值都等於
        //TextureProperty 屬性樹裡 alphaBias 節點的 val（例：`- alphaBias : ""` / `[val = "20000"]`），
        //沒有這個節點的是 0。以前一律寫 0：屬性樹有值、f32 卻是 0 的半透明網格（護欄等）
        //在遊戲裡會隨視角消失；把 f32 補成屬性樹的值後正常（遊戲內實測）。
        private static float GetAlphaBias(Node node)
        {
            var udp = node.GetProperty("UDP3DSMAX");
            if (udp == null)
                return 0f;
            var dict = ParseKeyValueBlock(udp.ToString());
            if (!dict.TryGetValue("TextureProperty", out var tree))
                return 0f;

            PropertyNode Find(PropertyNode p)
            {
                if (p == null)
                    return null;
                if (string.Equals(p.Name, "alphaBias", StringComparison.OrdinalIgnoreCase))
                    return p;
                foreach (var child in p.Children)
                {
                    var hit = Find(child);
                    if (hit != null)
                        return hit;
                }
                return null;
            }

            var alphaBias = Find(ParsePropertyText(tree));
            if (alphaBias != null && alphaBias.Attributes.TryGetValue("val", out var val) &&
                float.TryParse(val, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var bias))
                return bias;
            return 0f;
        }
        // 與反向工具 1S2Obj 的 flipV 對稱：反向匯出時
        // flipV = !keyframeDataList.Any(x => x.Type.Contains("diffuseMap.coords"))，
        // 因此正向匯入時必須反過來——有 coords UV 動畫的 mesh 不翻 V，其餘翻 V。
        private static bool ShouldFlipUV(Node node)
        {
            var udp = node.GetProperty("UDP3DSMAX");
            var dict = udp != null ? ParseKeyValueBlock(udp.ToString()) : new Dictionary<string, string>();
            return !dict.Keys.Any(k => k.Contains("diffuseMap.coords"));
        }

        /// <summary>
        /// 寫出 ToMovableObject 容器自有世界變換。導出端（FBXExporter）把容器節點固定成單位矩陣
        /// （避免父子疊乘二次施加），容器自身那份世界變換改以 UDP 屬性帶出，順序為
        /// ScaleBase 9 + Coord 3 + Scale 3。沒有這份資料（舊 FBX）時回傳 false。
        /// </summary>
        static bool TryWriteContainerTransform(Dictionary<string, string> dict, BinaryWriter bw)
        {
            if (dict == null
                || !dict.TryGetValue("ToMovableObjectTransformProperty", out var text)
                || string.IsNullOrWhiteSpace(text))
                return false;

            var tokens = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length != 15)
                return false;

            var values = new float[15];
            for (int i = 0; i < 15; i++)
            {
                if (!float.TryParse(tokens[i], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out values[i]))
                    return false;
            }

            foreach (var v in values)
                bw.Write(v);
            return true;
        }

        /// <summary>把世界變換寫成 1s 的 basis(9) + Coord(3) + Scale(3) 結構。</summary>
        static void WriteGlobalTransform(Matrix4 global, BinaryWriter bw)
        {
            bw.Write((float)global.m00);
            bw.Write((float)global.m10);
            bw.Write((float)global.m20);
            bw.Write((float)global.m01);
            bw.Write((float)global.m11);
            bw.Write((float)global.m21);
            bw.Write((float)global.m02);
            bw.Write((float)global.m12);
            bw.Write((float)global.m22);

            bw.Write((float)global.m30);
            bw.Write((float)global.m31);
            bw.Write((float)global.m32);
            //縮放融合到矩陣了 這個外部縮放默認
            bw.Write((float)1);
            bw.Write((float)1);
            bw.Write((float)1);
        }

        /// <summary>
        /// 變換是否(近似)為單位矩陣。平移量超過 1 單位、或旋轉/縮放明顯偏離，才算「被移動過」，
        /// 以免浮點雜訊讓沒動過的容器被誤判。
        /// </summary>
        static bool IsIdentityTransform(Matrix4 m)
        {
            const double eps = 1e-3;
            return Math.Abs(m.m00 - 1) < eps && Math.Abs(m.m11 - 1) < eps && Math.Abs(m.m22 - 1) < eps
                && Math.Abs(m.m01) < eps && Math.Abs(m.m02) < eps
                && Math.Abs(m.m10) < eps && Math.Abs(m.m12) < eps
                && Math.Abs(m.m20) < eps && Math.Abs(m.m21) < eps
                && Math.Abs(m.m30) < 1.0 && Math.Abs(m.m31) < 1.0 && Math.Abs(m.m32) < 1.0;
        }

        static Dictionary<string, string> ParseKeyValueBlock(string text)
        {
            var result = new Dictionary<string, string>();
            if (string.IsNullOrWhiteSpace(text))
                return result;

            string currentKey = null;
            StringBuilder currentValue = new StringBuilder();

            var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            foreach (var rawLine in lines)
            {
                if (string.IsNullOrWhiteSpace(rawLine))
                    continue;

                bool isNewKey = !rawLine.StartsWith(" ") && rawLine.Contains("=");
                if (isNewKey)
                {
                    // 保存上一组
                    if (currentKey != null)
                        result[currentKey] = currentValue.ToString().TrimEnd();

                    int index = rawLine.IndexOf('=');
                    currentKey = rawLine.Substring(0, index).Trim();
                    string valuePart = rawLine.Substring(index + 1);

                    currentValue.Clear();
                    currentValue.AppendLine(valuePart);
                }
                else
                {
                    currentValue.AppendLine(rawLine);
                }
            }

            // 最后一组
            if (currentKey != null)
                result[currentKey] = currentValue.ToString().TrimEnd();

            return result;
        }
        static int[,] BuildTriangleAdjacency(Aspose.ThreeD.Entities.Mesh mesh)
        {
            int triCount = mesh.PolygonCount;

            int[,] adjacency = new int[triCount, 3];

            for (int i = 0; i < triCount; i++)
            {
                adjacency[i, 0] = -1;
                adjacency[i, 1] = -1;
                adjacency[i, 2] = -1;
            }

            var edgeMap = new Dictionary<Edge, Tuple<int, int>>();

            for (int i = 0; i < triCount; i++)
            {
                int v0 = mesh.Polygons[i][0];
                int v1 = mesh.Polygons[i][1];
                int v2 = mesh.Polygons[i][2];

                Edge[] edges =
                {
                    new Edge(v0, v1),
                    new Edge(v1, v2),
                    new Edge(v2, v0)
                };

                for (int e = 0; e < 3; e++)
                {
                    Tuple<int, int> other;

                    if (edgeMap.TryGetValue(edges[e], out other))
                    {
                        int otherTri = other.Item1;
                        int otherEdge = other.Item2;

                        adjacency[i, e] = otherTri;
                        adjacency[otherTri, otherEdge] = i;
                    }
                    else
                    {
                        edgeMap[edges[e]] = Tuple.Create(i, e);
                    }
                }
            }

            return adjacency;
        }
        struct Edge : IEquatable<Edge>
        {
            public int A;
            public int B;

            public Edge(int a, int b)
            {
                if (a < b)
                {
                    A = a;
                    B = b;
                }
                else
                {
                    A = b;
                    B = a;
                }
            }

            public bool Equals(Edge other)
            {
                return A == other.A && B == other.B;
            }

            public override bool Equals(object obj)
            {
                if (obj is Edge)
                    return Equals((Edge)obj);
                return false;
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return (A * 397) ^ B;
                }
            }
        }
        private class BoneTables
        {
            public string Name;
            public short ParentIndex;
            public bool Flag1;
            public bool Flag2;

            public BoneTables(string name, short parentIndex, bool flag1, bool flag2)
            {
                Name = name;
                ParentIndex = parentIndex;
                Flag1 = flag1;
                Flag2 = flag2;
            }
            // ===== 骨骼表是固定的 =====
            public static readonly BoneTables[] CharAniTable = new BoneTables[]
            {
                new BoneTables("0_CharAni", 255, true, false),
                new BoneTables("1_Root", 0, true, true),
                new BoneTables("2_Hips", 1, true, true),
                new BoneTables("3_Spine", 2, true, true),
                new BoneTables("4_Spine1", 3, true, false),
                new BoneTables("5_Head", 4, true, true),
                new BoneTables("6_LeftShoulder", 4, true, true),
                new BoneTables("7_LeftArm", 6, true, true),
                new BoneTables("8_LeftForeArm", 7, true, true),
                new BoneTables("9_LeftHand", 8, true, true),
                new BoneTables("10_LeftFinger", 9, false, false),
                new BoneTables("11_RightShoulder", 4, true, true),
                new BoneTables("12_RightArm", 11, true, true),
                new BoneTables("13_RightForeArm", 12, true, true),
                new BoneTables("14_RightHand", 13, true, true),
                new BoneTables("15_RightFinger", 14, false, false),
                new BoneTables("16_LeftUpLeg", 2, true, true),
                new BoneTables("17_LeftLeg", 16, true, true),
                new BoneTables("18_LeftFoot", 17, true, true),
                new BoneTables("19_LeftToe", 18, true, true),
                new BoneTables("20_RightUpLeg", 2, true, true),
                new BoneTables("21_RightLeg", 20, true, true),
                new BoneTables("22_RightFoot", 21, true, true),
                new BoneTables("23_RightToe", 22, true, true),
            };
            private static readonly Dictionary<string, short> NameToIndex =
                CharAniTable
                .Select((b, i) => new { b.Name, Index = (short)i })
                .ToDictionary(
                    x => x.Name,
                    x => x.Index,
                    StringComparer.OrdinalIgnoreCase
                );

            public static bool TryGetIndex(string name, out short index)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    index = -1;
                    return false;
                }

                return NameToIndex.TryGetValue(name.Trim(), out index);
            }
        }
        private static void ClearNodeAnimations(Node node)
        {
            ClearObjectAnimations(node.Transform);
            ClearObjectAnimations(node);
            if (node.Entity != null)
                ClearObjectAnimations(node.Entity);

            foreach (var child in node.ChildNodes)
                ClearNodeAnimations(child);
        }

        private static void ClearObjectAnimations(A3DObject obj)
        {
            foreach (var prop in obj.Properties)
                foreach (var bp in prop.BindPoints)
                    bp.ResetChannels();
        }

        /// <summary>
        /// Gets all bind points from specified object
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        private static IEnumerable<BindPoint> GetBindPointsFor(A3DObject obj)
        {
            foreach (var prop in obj.Properties)
                foreach (var bp in prop.BindPoints)
                    yield return bp;
        }
    }
}
