using Aspose.ThreeD;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Formats;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Obj21S
{
    public static class FbxParser
    {
        public static int id = 0,MeshId = 0;
        public static Node 功能區 = new Node();
        public static void LoadFbxModels(string fbxPath)
        {
            License license = new License();
            license.SetLicense("Aspose.3Dfor.NET.lic");

            var scenes = new Scene();
            var opt = new FbxLoadOptions() { KeepBuiltinGlobalSettings = true };
            scenes.Open(fbxPath, opt);
            Write1S(scenes, @"C:\Users\Administrator\Desktop\1\test2.1s");
            Console.ReadLine();
        }
        public static void Write1S(Scene scene,string savePath)
        {
            using (var bw = new BinaryWriter(new FileStream(savePath, FileMode.Create,FileAccess.Write)))
            {
                Node node = scene.RootNode.GetChild("ObjByLuoHui");
                if (node != null)
                {
                    AA47Select(node, bw);
                }
                else
                {
                    var NewScene = new Scene();
                    var trackContainer = new Node("TrackContainer");
                    scene.RootNode.Name = "rootRelement";
                    trackContainer.AddChildNode(scene.RootNode);
                    NewScene.RootNode.AddChildNode(trackContainer);
                    AA47Select(NewScene.RootNode.ChildNodes[0], bw);
                }

                //寫入功能區
                bw.Write((int)功能區.ChildNodes.Count);
                foreach (var 功能 in 功能區.ChildNodes)
                {
                    if (功能.Name.IndexOf("xt_minimap", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        //Console.WriteLine(功能.Name);
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToMinimap")));
                        bw.Write((short)id++);
                        bw.Write(Str2Hex("00 00 00 00 00")); // unknow

                        var mesh = 功能.Entities.OfType<Mesh>().FirstOrDefault();
                        var v0 = mesh.ControlPoints[0];
                        var v1 = mesh.ControlPoints[1];
                        var v2 = mesh.ControlPoints[2];
                        var v3 = mesh.ControlPoints[3];

                        // 1) 中心點 = minimapX, minimapY
                        float centerX = (float)(v0.X + v2.X) * 0.5f;
                        float centerY = (float)(v0.Y + v1.Y) * 0.5f;

                        // 2) 邊長（假設 axis-aligned）
                        float sideX = (float)Math.Abs(v2.X - v0.X);
                        float sideY = (float)Math.Abs(v0.Y - v1.Y);
                        float side = (sideX + sideY) * 0.5f;

                        // 3) 反推出 Scale
                        float scale = 256.0f / side;

                        // 4) 寫入
                        bw.Write(centerX);
                        bw.Write(centerY);
                        bw.Write(scale);
                    }
                    else if (功能.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Console.WriteLine("還沒寫CheckPoint");
                    }
                }
                return;


                //short id = 0, MeshId = 0;
                string text;
                var objs = new List<ObjModel>();
                //正常模型對象數量處理
                var TrackModels = objs.Where(m =>
                    !string.IsNullOrEmpty(m.Name) &&
                    !m.Name.Contains("CheckPoint") &&
                    !m.Name.Contains("xt_minimap")
                );
                bw.Write((int)TrackModels.Count());
                foreach (var obj in TrackModels)
                {
                    bw.Write(Str2Hex("AA 47 82 03 D4 10")); //ReTriList
                    bw.Write((short)id++);
                    text = obj.Name;
                    bw.Write((int)text.Length);
                    bw.Write(Encoding.Unicode.GetBytes(text));
                    bw.Write((int)0);//no child

                    Program.StructurePRS(obj, bw);

                    //模型功能
                    //VisTontroller
                    bw.Write(false);
                    //PRSTontroller
                    bw.Write(false);

                    //AlphaProperty 是否使用透明通道
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 4B 05 59 23"));
                        bw.Write((short)id++);
                        //01 05 00 00 00 06 00 00 00 00 05 00 00 00 00 空氣墻全透明 橙色 / 海浪
                        //00 05 00 00 00 06 00 00 00 01 05 00 00 00 7F 濺起的水花 / 方向圓形路牌 / 柵欄
                        //00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F 旗子背景透明 / 通用數量多
                        bool UseBlend = false; //是否啟用混合（透明物體）
                        int SourceColorFactor = 1; //源顏色因子
                        int DestinationColorFactor = 3; //目標顏色因子
                        bool UseAlpha = true; //啟用透明
                        int AlphaFunction = 5; //透明度測試函數
                        byte AlphaRef = 127; //透明度
                        //bw.Write(Str2Hex("00 01 00 00 00 03 00 00 00 01 05 00 00 00 7F"));
                        if (obj.Name.ToLower().Contains("_alpha"))
                        {
                            UseBlend = true;
                            SourceColorFactor = 5;
                            DestinationColorFactor = 6;
                            UseAlpha = false;
                            AlphaFunction = 5;
                            AlphaRef = 0;
                        }
                        bw.Write(UseBlend);
                        bw.Write(SourceColorFactor);
                        bw.Write(DestinationColorFactor);
                        bw.Write(UseAlpha);
                        bw.Write(AlphaFunction);
                        bw.Write(AlphaRef);
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //AA 47 45 06 39 32 BackFaceProperty 是否雙面顯示
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 45 06 39 32"));
                        bw.Write((short)id++);
                        //D3D12_CULL_MODE  不渲染的面
                        //string GetCullMode(int mode) =>
                        //    mode == 1 ? "None" :
                        //    mode == 2 ? "Front" :
                        //    mode == 3 ? "Back" :
                        //    $"Unknown({mode})";
                        bw.Write((int)1);
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //FogProperty
                    bw.Write(false);
                    //AA 47 92 04 56 1A MtlProperty
                    bw.Write(false);

                    //AA 47 96 04 79 1A 材質 TexProperty
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 47 96 04 79 1A"));
                        bw.Write((short)id++);
                        //string GetTextureOp(int mode) =>
                        //        mode == 1 ? "Disable" :
                        //        mode == 2 ? "SelectARG1" :
                        //        mode == 3 ? "SelectARG2" :
                        //        mode == 4 ? "Modulate" :
                        //        mode == 5 ? "Modulate2X" :
                        //        mode == 6 ? "Modulate4X" :
                        //        mode == 7 ? "Add" :
                        //        mode == 8 ? "AddSIGNED" :
                        //        mode == 9 ? "AddSIGNED2X" :
                        //        mode == 10 ? "Subtract" :
                        //        mode == 11 ? "AddSMOOTH" :
                        //        mode == 12 ? "BlendDiffuseAlpha" :
                        //        mode == 13 ? "BlendTextureAlpha" :
                        //        mode == 14 ? "BlendFACTORAlpha" :
                        //        mode == 15 ? "BlendTextureAlphaPM" :
                        //        mode == 16 ? "BlendCurrentAlpha" :
                        //        mode == 17 ? "PreModulate" :
                        //        mode == 18 ? "ModulateAlphaAddColor" :
                        //        mode == 19 ? "ModulateColorAddAlpha" :
                        //        mode == 20 ? "ModulateINVAlphaAddColor" :
                        //        mode == 21 ? "ModulateINVColorAddAlpha" :
                        //        mode == 22 ? "BumpENVMAP" :
                        //        mode == 23 ? "BumpEnvMapluminance" :
                        //        mode == 24 ? "DotProduct3" :
                        //        mode == 25 ? "MultiplyAdd" :
                        //        mode == 26 ? "Lerp" :
                        //        $"Unknown({mode})";
                        bw.Write((int)1);

                        //使用材質貼圖
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 27"));
                        bw.Write((short)MeshId++);

                        text = Path.GetFileNameWithoutExtension(obj.TexturePath); //材質名字不需要格式
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        int uMode = 1; // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                        bw.Write(uMode);
                        int vMode = 1; // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                        bw.Write(vMode);
                        int MinFilter = 2; // MINFILTER if == 3, MAXANISOTROPY = u9
                        bw.Write(MinFilter);
                        int MagFilter = 2;
                        bw.Write(MagFilter);
                        int MipFilter = 2;
                        bw.Write(MipFilter);
                        int MaxAnisotropy = 1;
                        bw.Write(MaxAnisotropy);

                        //TextureOffsetXTontroller 材質滾動
                        bw.Write(false);
                        //TextureOffsetYTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        //FloatTontroller
                        bw.Write(false);
                        //TextureAlpha
                        bw.Write((float)1);
                        //AlphaTontroller
                        bw.Write(false);

                        //Property
                        string[] NoColKeywords = { "TREE", "GRASS", "NOCOL" }; //沒碰撞體關鍵字
                        if (!NoColKeywords.Any(keyword => obj.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            bw.Write(true);
                            bw.Write(Str2Hex("AA 27"));
                            bw.Write((short)MeshId++);


                            // === 根據 obj.Name 決定 road 的 Attributes ===
                            var roadAttributes = new Dictionary<string, string>();
                            string nameUpper = obj.Name.ToUpperInvariant(); // 統一轉大寫方便比對
                            // 1. 表面類型 (surface)
                            if (nameUpper.Contains("_DF"))
                            {
                                //變速  3.0減速   0.5加速  1.0基準?
                                var match = Regex.Match(obj.Name, @"_DF([0-9_]+)", RegexOptions.IgnoreCase);
                                if (match.Success)
                                {
                                    string paramPart = match.Groups[1].Value; // 例如 "3_0", "0_5", "1"
                                                                              // 把底線換回小數點（只在數字間）
                                    string restored = paramPart.Replace('_', '.');
                                    if (float.TryParse(restored, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                                    {
                                        roadAttributes["surface"] = $"DF{restored}";
                                    }
                                    else
                                    {
                                        roadAttributes["surface"] = "DF1.0";
                                    }
                                }
                            }
                            else if (nameUpper.Contains("_DJ"))
                            {
                                //紅色彈簧 方向/速度/高度
                                var match = Regex.Match(obj.Name, @"_DJ(-?[0-9_]+)_(-?[0-9_]+)_(-?[0-9_]+)", RegexOptions.IgnoreCase);
                                if (match.Success)
                                {
                                    string p1 = match.Groups[1].Value.Replace('_', '.');
                                    string p2 = match.Groups[2].Value.Replace('_', '.');
                                    string p3 = match.Groups[3].Value.Replace('_', '.');

                                    bool valid = float.TryParse(p1, NumberStyles.Float, CultureInfo.InvariantCulture, out _) &&
                                                 float.TryParse(p2, NumberStyles.Float, CultureInfo.InvariantCulture, out _) &&
                                                 float.TryParse(p3, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

                                    if (valid)
                                    {
                                        roadAttributes["surface"] = $"DJ{p1}/{p2}/{p3}";
                                    }
                                    else
                                    {
                                        roadAttributes["surface"] = "DJ-20/-50/40";
                                    }
                                }
                            }
                            else if (nameUpper.Contains("_BS"))
                            {
                                //綠色加速
                                var match = Regex.Match(obj.Name, @"_BS([0-9_]+)", RegexOptions.IgnoreCase);
                                if (match.Success)
                                {
                                    string restored = match.Groups[1].Value.Replace('_', '.');
                                    if (float.TryParse(restored, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                                    {
                                        roadAttributes["surface"] = $"BS{restored}";
                                    }
                                    else
                                    {
                                        roadAttributes["surface"] = "BS1.0";
                                    }
                                }
                            }
                            else if (nameUpper.Contains("_JM"))
                            {
                                //紅色彈簧 JM 速度/高度
                                var match = Regex.Match(obj.Name, @"_JM([0-9_]+)_([0-9_]+)", RegexOptions.IgnoreCase);
                                if (match.Success)
                                {
                                    string p1 = match.Groups[1].Value.Replace('_', '.');
                                    string p2 = match.Groups[2].Value.Replace('_', '.');

                                    bool valid = float.TryParse(p1, NumberStyles.Float, CultureInfo.InvariantCulture, out _) &&
                                                 float.TryParse(p2, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

                                    if (valid)
                                    {
                                        roadAttributes["surface"] = $"JM{p1}/{p2}";
                                    }
                                    else
                                    {
                                        roadAttributes["surface"] = "JM2.0/0.2";
                                    }
                                }
                            }
                            else if (nameUpper.Contains("_SLIP"))
                            {
                                //滑行
                                roadAttributes["surface"] = "slip";
                            }
                            else if (nameUpper.Contains("_RESET") || nameUpper.Contains("_리셋"))
                            {
                                //復位
                                roadAttributes["surface"] = "리셋";
                            }
                            else if (nameUpper.Contains("_MRX"))
                            {
                                //反重力
                                roadAttributes["surface"] = "MRx+";
                            }
                            else if (nameUpper.Contains("_BCHARGE"))
                            {
                                //自動集氣
                                roadAttributes["surface"] = "bcharge";
                            }
                            else if (nameUpper.Contains("_RETIRE"))
                            {
                                //穿透
                                roadAttributes["surface"] = "retire";
                            }
                            else if (nameUpper.Contains("_PIT"))
                            {
                                //???
                                roadAttributes["surface"] = "pit";
                            }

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
                                Desc = "",
                                Attributes = new Dictionary<string, string>(),
                                Children = new List<PropertyNode>
                                {
                                    new PropertyNode
                                    {
                                        Name = "road", //碰撞體
                                        Desc = "",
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
                            Program.WriteProperty(Property, bw);

                        }
                        else
                        {
                            bw.Write(false);
                        }
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00"));

                    }
                    else
                    {
                        bw.Write(false);
                    }

                    //模型數據
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++); // Mesh ID

                    // ---- Vertices ----
                    if (obj.Vertices.Count > 0)
                    {
                        bw.Write((short)obj.Vertices.Count);
                        bw.Write(true);
                        foreach (var v in obj.Vertices)
                        {
                            bw.Write(v[0]);
                            bw.Write(v[1]);
                            bw.Write(v[2]);
                            //Console.WriteLine($"f {v[0]} {v[1]} {v[2]}");
                        }
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    // ---- Normals ----
                    if (obj.Normals.Count > 0)
                    {
                        bw.Write(true);
                        foreach (var n in obj.Normals)
                        {
                            bw.Write(n[0]);
                            bw.Write(n[1]);
                            bw.Write(n[2]);
                        }
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    // ---- FF 區段 ----
                    bw.Write(false);

                    // ---- UV ----
                    if (obj.UVs.Count > 0)
                    {
                        bw.Write(true);
                        bw.Write(false);
                        foreach (var uv in obj.UVs)
                        {
                            bw.Write(uv[0]);
                            bw.Write(1 - uv[1]);
                        }
                    }
                    else
                    {
                        bw.Write(false);
                    }

                    bw.Write(false); // 結尾標記

                    // ---- Faces ----
                    bw.Write((short)(obj.Faces.Count * 3));
                    foreach (var face in obj.Faces)
                    {
                        // 每個面都是三個頂點索引
                        bw.Write((short)(face.Item1)); // 已經是0基
                        bw.Write((short)(face.Item2));
                        bw.Write((short)(face.Item3));
                    }

                    Console.WriteLine($"{obj.Name,-8}: Ver: {obj.Vertices.Count,-6} UV: {obj.UVs.Count,-6} Face: {obj.Faces.Count,-6} Texture: {obj.MaterialName}");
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
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex("TrackContainer")));
                        bw.Write((short)id++);
                        nameBytes = Encoding.Unicode.GetBytes("");
                        bw.Write(nameBytes.Length / 2);
                        bw.Write(nameBytes);

                        for (int i = 0; i < node.ChildNodes.Count; i++)
                            AA47Select(node.ChildNodes[i], bw);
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
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReTriList")));
                        bw.Write((short)id++);
                        StructurePRS(node, bw);
                        Modelattr(node, bw, false);
                        if (mesh.Name != "face")
                            bw.Write((float)1);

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

                        //Tangent?
                        bw.Write(false);

                        //FF 區段
                        bw.Write(false);

                        //UV
                        var uvElement = mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault();
                        if (uvElement != null && uvElement.Data.Count != mesh.ControlPoints.Count)
                        {
                            Console.WriteLine($"wtfuv: {uvElement.Data.Count} / {mesh.ControlPoints.Count}");
                        }
                        if (uvElement != null)
                        {
                            bw.Write(true);
                            bw.Write(false);
                            foreach (var item in uvElement.Data)
                            {
                                bw.Write(item.X);
                                bw.Write(1 - item.Y);
                            }
                        }
                        else
                            bw.Write(false);

                        //AA 47 3B 06 E9 30 MorphTontroller
                        bw.Write(false); // 結尾標記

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
                    case Camera cam:
                        Console.WriteLine($"{node.Name} -> Camera");
                        Console.ReadLine();
                        break;
                    default:
                        Console.WriteLine($"{node.Name} -> {node.Entity} wtf???");
                        Console.ReadLine();
                        break;
                }
            }
        }

        private static void Modelattr(Node node, BinaryWriter bw, bool IsGroup = true)
        {
            bw.Write(Str2Hex("00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01"));
            string text;
            if (IsGroup)
            {
                //AA 47 67 05 0D 25 VisTontroller
                bw.Write(false);
                //AA 47 2A 05 4B 22 PRSTontroller
                bw.Write(false);
                //PRSTontrollerPosition
                bw.Write(false);
                //PRSTontroller旋轉動畫
                bw.Write(false);
                //PRSTontrollerScale
                bw.Write(false);
                //fogProperty
                bw.Write(false);
                //mtlProperty
                bw.Write(false);
                //texProperty
                bw.Write(false);
                //toonProperty
                bw.Write(false);
                //wireProperty
                bw.Write(false);
                //ZBufProperty
                bw.Write(false);
                //Group Property
                bw.Write(false);
            }
            else
            {
                bw.Write(false);
                bw.Write(false);
                bw.Write(false);
                //AA 47 4B 05 59 23 AlphaProperty
                bw.Write(false);
                //AA 47 45 06 39 32 BackFaceProperty
                bw.Write(false);
                //AA 47 81 04 AA 19 FogProperty
                bw.Write(false);
                //AA 47 92 04 56 1A MtlProperty
                bw.Write(false);
                //TexProperty / ColorTontroller 
                var mat = node.Materials[0].GetTexture(Material.MapDiffuse) as Texture;
                if (mat != null)
                {
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 47 " + Adler32Hex("TexProperty")));
                    bw.Write((short)id++);
                    bw.Write((int)1);

                    //使用材質貼圖
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++);

                    text = Path.GetFileNameWithoutExtension(mat.FileName); //材質名字不需要格式
                    bw.Write((int)text.Length);
                    bw.Write(Encoding.Unicode.GetBytes(text));
                    bw.Write((int)mat.WrapModeU + 1);
                    bw.Write((int)mat.WrapModeV + 1);
                    int MinFilter = 2; // MINFILTER if == 3, MAXANISOTROPY = u9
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

                    //TextureOffsetU_Offset 材質滾動
                    bw.Write(false);
                    //TextureOffsetV_Offset
                    bw.Write(false);
                    //TextureOffsetU_Tiling
                    bw.Write(false);
                    //TextureOffsetV_Tiling
                    bw.Write(false);
                    //TextureOffsetAngle
                    bw.Write(false);
                    //TextureAlpha
                    string[] possibleNames = { "opacity", "transparency", "alpha", "TransparencyFactor", "Alpha", "Opacity" };

                    object opacityValue = null;
                    string foundName = null;

                    foreach (var name in possibleNames)
                    {
                        opacityValue = mat.GetProperty(name);
                        if (opacityValue != null)
                        {
                            foundName = name;
                            break;
                        }
                    }

                    if (opacityValue != null && foundName != null)
                        if (opacityValue is double dVal)
                            bw.Write((float)dVal);
                    else
                        bw.Write((float)1);

                    //AlphaTontroller
                    bw.Write(false);

                    //Property
                    string[] NoColKeywords = { "TREE", "GRASS", "NOCOL" }; //沒碰撞體關鍵字
                    if (true)
                    {
                        bw.Write(true);
                        bw.Write(Str2Hex("AA 27"));
                        bw.Write((short)MeshId++);


                        // === 根據 obj.Name 決定 road 的 Attributes ===
                        var roadAttributes = new Dictionary<string, string>();
                        var Property = new PropertyNode
                        {
                            Name = "property",
                            Desc = "",
                            Attributes = new Dictionary<string, string>(),
                            Children = new List<PropertyNode>
                                {
                                    new PropertyNode
                                    {
                                        Name = "road", //碰撞體
                                        Desc = "",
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
                        Program.WriteProperty(Property, bw);
                    }
                }
                else
                {
                    bw.Write(false);
                }
                //ToonProperty
                bw.Write(false);
                //WireProperty
                bw.Write(false);
                //ZBufProperty
                bw.Write(false);
                //_additionalProp
                bw.Write(false);
            }
        }
        public static void StructurePRS(Node node, BinaryWriter bw)
        {
            var nameBytes = Encoding.Unicode.GetBytes(node.Name);
            bw.Write(nameBytes.Length / 2);
            bw.Write(nameBytes);

            //過濾功能
            var filteredNodes = node.ChildNodes
                .Cast<Node>()  // 如果 ChildNodes 是非泛型 IList，需要 Cast
                .Where(n =>
                    n.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) < 0 &&
                    n.Name.IndexOf("xt_minimap", StringComparison.OrdinalIgnoreCase) < 0
                )
                .ToList(); // 如果需要 List<Node>
            bw.Write((short)filteredNodes.Count);
            bw.Write((short)0);
            foreach (var nodes in filteredNodes)
                AA47Select(nodes, bw);

            //匹配功能
            var matchedNodes = node.ChildNodes
                .Cast<Node>() // 如果 ChildNodes 是非泛型 IList，需要 Cast
                .Where(n =>
                    n.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.Name.IndexOf("xt_minimap", StringComparison.OrdinalIgnoreCase) >= 0
                )
                .Reverse() // 可选，反转顺序
                .ToList(); // List<Node>
            foreach (var nodes in matchedNodes)
                功能區.AddChildNode(nodes);

            //Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            //Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            //Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            //obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
            bw.Write((float)node.Transform.TransformMatrix.m00);
            bw.Write((float)node.Transform.TransformMatrix.m10);
            bw.Write((float)node.Transform.TransformMatrix.m20);
            bw.Write((float)node.Transform.TransformMatrix.m01);
            bw.Write((float)node.Transform.TransformMatrix.m11);
            bw.Write((float)node.Transform.TransformMatrix.m21);
            bw.Write((float)node.Transform.TransformMatrix.m02);
            bw.Write((float)node.Transform.TransformMatrix.m12);
            bw.Write((float)node.Transform.TransformMatrix.m22);

            //obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            bw.Write((float)node.Transform.Translation.X);
            bw.Write((float)node.Transform.Translation.Y);
            bw.Write((float)node.Transform.Translation.Z);
            //obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            node.Transform.TransformMatrix.Decompose(out _, out Aspose.ThreeD.Utilities.Vector3 scaling, out _);
            bw.Write((float)(node.Transform.Scaling.X / scaling.X));
            bw.Write((float)(node.Transform.Scaling.Y / scaling.Y));
            bw.Write((float)(node.Transform.Scaling.Z / scaling.Z));
            //obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            //obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            BoundingBox bb = node.GetBoundingBox();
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
    }
}
