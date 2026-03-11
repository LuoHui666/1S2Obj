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
        public static string TypeName = "";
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
                Node nodess = scene.RootNode.GetChild("ObjByLuoHui");
                if (nodess != null)
                {
                    TypeName = nodess.ChildNodes[0].Name;
                    switch (TypeName)
                    {
                        case "TrackContainer":
                            // 在循環開始前，創建 ChildNodes 的副本
                            var childNodesSnapshot = nodess.ChildNodes.ToList();
                            foreach (var nodes in childNodesSnapshot)
                            {
                                if (nodes.Name == "TrackContainer")
                                    AA47Select(nodes, bw);
                                else
                                    功能區.AddChildNode(nodes);
                            }
                            break;
                        default:
                            AA47Select(nodess.ChildNodes[0], bw);
                            break;
                    }
                }
                else
                {
                    //非標准格式
                    var NewScene = new Scene();
                    var trackContainer = new Node("TrackContainer");
                    scene.RootNode.Name = "rootRelement";
                    trackContainer.AddChildNode(scene.RootNode);
                    NewScene.RootNode.AddChildNode(trackContainer);
                    AA47Select(NewScene.RootNode.ChildNodes[0], bw);
                }

                return;


                //short id = 0, MeshId = 0;
                //string text;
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
                    //text = obj.Name;
                    //bw.Write((int)text.Length);
                    //bw.Write(Encoding.Unicode.GetBytes(text));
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

                        //text = Path.GetFileNameWithoutExtension(obj.TexturePath); //材質名字不需要格式
                        //bw.Write((int)text.Length);
                        //bw.Write(Encoding.Unicode.GetBytes(text));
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
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);
                        nameBytes = Encoding.Unicode.GetBytes("");
                        bw.Write(nameBytes.Length / 2);
                        bw.Write(nameBytes);

                        for (int i = 0; i < node.ChildNodes.Count; i++)
                            AA47Select(node.ChildNodes[i], bw);

                        //寫入功能區
                        bw.Write((int)功能區.ChildNodes.Count);
                        foreach (var 功能 in 功能區.ChildNodes)
                        {
                            if (功能.Name.IndexOf("xt_minimap", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ToMinimap")));
                                bw.Write((short)id++);
                                bw.Write(Str2Hex("00 00 00 00 00")); // unknow

                                var MiniMapMesh = 功能.Entities.OfType<Mesh>().FirstOrDefault();
                                var v0 = MiniMapMesh.ControlPoints[0];
                                var v1 = MiniMapMesh.ControlPoints[1];
                                var v2 = MiniMapMesh.ControlPoints[2];
                                var v3 = MiniMapMesh.ControlPoints[3];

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

                                bw.Write(Str2Hex("00 01 00 00 00 01 00 00 04 00 00 00")); //minimap 其他參數 每個地圖都一樣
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
                                bw.Write(Str2Hex("01 AA 27"));
                                bw.Write((short)MeshId++);

                                string TrackProperty = 功能.GetProperty("UDP3DSMAX").ToString().Remove(0, 20);
                                Program.WriteProperty(ParsePropertyText(TrackProperty), bw);
                            }
                            else
                            {
                                Console.WriteLine($"no {功能.Name}");
                                Console.ReadLine();
                            }
                        }
                        break;
                    case "ReKart":
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);
                        nameBytes = Encoding.Unicode.GetBytes("");
                        bw.Write(nameBytes.Length / 2);
                        bw.Write(nameBytes);

                        var childNodesSnapshot = node.ChildNodes.ToList();
                        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                        {
                            "ShadowPlane",
                            "CollisionBody"
                        };
                        var Nodes = childNodesSnapshot.Where(n => !names.Contains(n.Name)).OrderBy(n => !n.Name.Equals("seat", StringComparison.OrdinalIgnoreCase)).ToList();

                        bw.Write((int)Nodes.Count);
                        for (int i = 0; i < Nodes.Count; i++)
                            AA47Select(Nodes[i], bw);

                        bw.Write((float)node.Transform.TransformMatrix.m00);
                        bw.Write((float)node.Transform.TransformMatrix.m10);
                        bw.Write((float)node.Transform.TransformMatrix.m20);
                        bw.Write((float)node.Transform.TransformMatrix.m01);
                        bw.Write((float)node.Transform.TransformMatrix.m11);
                        bw.Write((float)node.Transform.TransformMatrix.m21);
                        bw.Write((float)node.Transform.TransformMatrix.m02);
                        bw.Write((float)node.Transform.TransformMatrix.m12);
                        bw.Write((float)node.Transform.TransformMatrix.m22);

                        bw.Write((float)node.Transform.Translation.X);
                        bw.Write((float)node.Transform.Translation.Y);
                        bw.Write((float)node.Transform.Translation.Z);
                        node.Transform.TransformMatrix.Decompose(out _, out Aspose.ThreeD.Utilities.Vector3 scaling, out _);
                        bw.Write((float)(node.Transform.Scaling.X / scaling.X));
                        bw.Write((float)(node.Transform.Scaling.Y / scaling.Y));
                        bw.Write((float)(node.Transform.Scaling.Z / scaling.Z));

                        BoundingBox bb = new BoundingBox();
                        if (node.Entity is Mesh mesh)
                            bb = mesh.GetBoundingBox();
                        else
                            bb = node.GetBoundingBox();
                        bw.Write((float)bb.Minimum.X);
                        bw.Write((float)bb.Maximum.Z * -1);
                        bw.Write((float)bb.Minimum.Y);
                        bw.Write((float)bb.Maximum.X);
                        bw.Write((float)bb.Minimum.Z * -1);
                        bw.Write((float)bb.Maximum.Y);

                        Modelattr(node, bw);
                        bw.Write(0);

                        foreach (var item in childNodesSnapshot.Where(n => names.Contains(n.Name)).ToList())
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

                        switch (TypeName)
                        {
                            case "ReKart":
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReToonRigid")));
                                bw.Write((short)id++);
                                StructurePRS(node, bw);
                                node.Materials.Clear(); //rekart有默認材質
                                Modelattr(node, bw);
                                bw.Write((float)0);

                                bw.Write(Str2Hex("AA 27"));
                                bw.Write((short)MeshId++);

                                //頂點
                                bw.Write((int)mesh.ControlPoints.Count);
                                foreach (var item in mesh.ControlPoints)
                                {
                                    bw.Write((float)item.X);
                                    bw.Write((float)item.Y);
                                    bw.Write((float)item.Z);
                                }

                                var normal = mesh.VertexElements.OfType<VertexElementNormal>().FirstOrDefault().Data;
                                bw.Write((int)(normal.Count / 3));
                                for (int i = 0; i < normal.Count / 3; i++)
                                {
                                    bw.Write(normal[i].X);
                                    bw.Write(normal[i].Y);
                                    bw.Write(normal[i].Z);
                                }

                                var uvData = mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault().Data;
                                bw.Write((int)(uvData.Count));
                                for (int i = 0; i < uvData.Count; i++)
                                {
                                    bw.Write((short)0);// ControlPointIndex
                                    bw.Write((short)0);// UVIndex
                                    bw.Write((float)uvData[i].X);
                                    bw.Write((float)(1 - uvData[i].Y));
                                }

                                //if (uvIndices.Count != mesh.PolygonCount * 3)
                                //{
                                //    Console.WriteLine($"wtf321");
                                //    Console.ReadLine();
                                //}

                                var uvIndices = mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault().Indices;
                                int[,] adjacency = BuildTriangleAdjacency(mesh);
                                bw.Write((int)mesh.PolygonCount);
                                for (int i = 0; i < mesh.PolygonCount; i++)
                                {
                                    // uv index
                                    bw.Write((ushort)uvIndices[i * 3 + 0]);
                                    bw.Write((ushort)uvIndices[i * 3 + 1]);
                                    bw.Write((ushort)uvIndices[i * 3 + 2]);

                                    // ---- triangle adjacency table 三角形邻接表 轮廓检测 ----
                                    bw.Write((ushort)(adjacency[i, 0] < 0 ? 0xFFFF : adjacency[i, 0]));
                                    bw.Write((ushort)(adjacency[i, 1] < 0 ? 0xFFFF : adjacency[i, 1]));
                                    bw.Write((ushort)(adjacency[i, 2] < 0 ? 0xFFFF : adjacency[i, 2]));

                                    // vertex index
                                    bw.Write((ushort)mesh.Polygons[i][0]);
                                    bw.Write((ushort)mesh.Polygons[i][1]);
                                    bw.Write((ushort)mesh.Polygons[i][2]);

                                    //unknow
                                    bw.Write((ushort)0);
                                }
                                break;
                            default:
                                //TrackMesh
                                bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReTriList")));
                                bw.Write((short)id++);
                                StructurePRS(node, bw);
                                Modelattr(node, bw);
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
        private static void Modelattr(Node node, BinaryWriter bw)
        {
            Dictionary<string, string> ParseKeyValueBlock(string text)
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
            //property轉鍵值
            var udp = node.GetProperty("UDP3DSMAX");
            var dict = udp != null
                ? ParseKeyValueBlock(udp.ToString())
                : new Dictionary<string, string>();

            bw.Write(Str2Hex("00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01"));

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
            if (node.Materials.Count > 0)
            {
                var mat = node.Materials[0].GetTexture(Material.MapDiffuse) as Texture;
                bw.Write(true);
                bw.Write(Str2Hex("AA 47 " + Adler32Hex("TexProperty")));
                bw.Write((short)id++);
                bw.Write((int)1);

                //使用材質貼圖
                bw.Write(true);
                bw.Write(Str2Hex("AA 27"));
                bw.Write((short)MeshId++);

                string text = Path.GetFileNameWithoutExtension(mat.FileName); //材質名字不需要格式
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
                if (dict.TryGetValue("TextureProperty", out string textureTree))
                {
                    bw.Write(true);
                    bw.Write(Str2Hex("AA 27"));
                    bw.Write((short)MeshId++);

                    //var roadAttributes = new Dictionary<string, string>();
                    //var Property = new PropertyNode
                    //{
                    //    Name = "property",
                    //    Desc = "",
                    //    Attributes = new Dictionary<string, string>(),
                    //    Children = new List<PropertyNode>
                    //        {
                    //            new PropertyNode
                    //            {
                    //                Name = "road", //碰撞體
                    //                Desc = "",
                    //                Attributes = roadAttributes,
                    //                Children = new List<PropertyNode>()
                    //            },
                    //            new PropertyNode
                    //            {
                    //                Name = "shadowed",
                    //                Desc = "",
                    //                Attributes = new Dictionary<string, string>
                    //                {
                    //                    //{ "r", "128" },
                    //                    //{ "g", "128" },
                    //                    //{ "b", "128" },
                    //                },
                    //                Children = new List<PropertyNode>()
                    //            },
                    //            new PropertyNode
                    //            {
                    //                Name = "alphaBias",
                    //                Desc = "",
                    //                Attributes = new Dictionary<string, string>
                    //                {
                    //                    { "val", "9900" },
                    //                },
                    //                Children = new List<PropertyNode>()
                    //            }
                    //        }
                    //};
                    var Property = ParsePropertyText(textureTree);
                    Program.WriteProperty(Property, bw);
                }
                else
                {
                    bw.Write(false);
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
        public static void StructurePRS(Node node, BinaryWriter bw)
        {
            var nameBytes = Encoding.Unicode.GetBytes(node.Name);
            bw.Write(nameBytes.Length / 2);
            bw.Write(nameBytes);

            bw.Write((short)node.ChildNodes.Count);
            bw.Write((short)0);
            foreach (var nodes in node.ChildNodes)
                AA47Select(nodes, bw);

            bw.Write((float)node.Transform.TransformMatrix.m00);
            bw.Write((float)node.Transform.TransformMatrix.m10);
            bw.Write((float)node.Transform.TransformMatrix.m20);
            bw.Write((float)node.Transform.TransformMatrix.m01);
            bw.Write((float)node.Transform.TransformMatrix.m11);
            bw.Write((float)node.Transform.TransformMatrix.m21);
            bw.Write((float)node.Transform.TransformMatrix.m02);
            bw.Write((float)node.Transform.TransformMatrix.m12);
            bw.Write((float)node.Transform.TransformMatrix.m22);

            bw.Write((float)node.Transform.Translation.X);
            bw.Write((float)node.Transform.Translation.Y);
            bw.Write((float)node.Transform.Translation.Z);
            node.Transform.TransformMatrix.Decompose(out _, out Aspose.ThreeD.Utilities.Vector3 scaling, out _);
            bw.Write((float)(node.Transform.Scaling.X / scaling.X));
            bw.Write((float)(node.Transform.Scaling.Y / scaling.Y));
            bw.Write((float)(node.Transform.Scaling.Z / scaling.Z));

            BoundingBox bb = new BoundingBox();
            if (node.Entity is Mesh mesh)
                bb = mesh.GetBoundingBox();
            else
                bb = node.GetBoundingBox();
            bw.Write((float)bb.Minimum.X);
            bw.Write((float)bb.Maximum.Z * -1);
            bw.Write((float)bb.Minimum.Y);
            bw.Write((float)bb.Maximum.X);
            bw.Write((float)bb.Minimum.Z * -1);
            bw.Write((float)bb.Maximum.Y);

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
            //CheckPoint_TrackLine的頂點收集
            var tlPoints = track.Entities.OfType<Line>().FirstOrDefault().ControlPoints;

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
                        Console.WriteLine($"'{cpNode.Name}' 不在TrackLine點上 ({p[0]:F3},{p[1]:F3},{p[2]:F3})");
                        Console.ReadLine();
                    }
                }

                cpInfo.Add((cpNode, center, nearest, cpNode.Name));
            }

            // 按所在 trackline index 排序
            cpInfo = cpInfo.OrderBy(c => c.nearestIndex).ToList();
            var segments = new List<(string CheckName, Node cp,int TrackStartIndex, int TrackEndIndex, List<float[]> Points)>();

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
                    bw.Write((float)cp.X); bw.Write((float)cp.Y); bw.Write((float)cp.Z);
                }
                //unknow
                bw.Write(Str2Hex("02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00"));

                //機關名字 warpnext 傳送 rail滑軌
                if (CheckPointParts.Length > 3)
                    text = CheckPointParts[3];
                else
                    text = "";
                bw.Write((int)text.Length);
                bw.Write(Encoding.Unicode.GetBytes(text));

                //face索引數量,平面則0
                if (checkpoint.PolygonCount == 2)
                    bw.Write((int)0);
                else
                {
                    bw.Write((int)checkpoint.PolygonCount);
                    foreach (var indice in checkpoint.Polygons)
                    {
                        bw.Write((UInt16)indice[0]);
                        bw.Write((UInt16)indice[1]);
                        bw.Write((UInt16)indice[2]);
                    }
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
        public static PropertyNode ParsePropertyText(string text)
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
                        Desc = value,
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
            }

            return root;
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
    }
}
