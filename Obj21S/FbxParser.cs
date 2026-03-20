using Aspose.ThreeD;
using Aspose.ThreeD.Deformers;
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

        public static void LoadFbxModels(string fbxPath,string SavePath)
        {
            License license = new License();
            license.SetLicense("Aspose.3Dfor.NET.lic");

            var scenes = new Scene();
            var opt = new FbxLoadOptions() { KeepBuiltinGlobalSettings = true };
            scenes.Open(fbxPath, opt);
            Write1S(scenes, SavePath);
            //var options = new Html5SaveOptions()
            //{
            //    ShowRulers = true,
            //};
            //// save 3D scene as HTML5
            //scenes.Save(@"C:\Users\Administrator\Desktop\1\dizz1.html", options);

        }
        public static void Write1S(Scene scene,string savePath)
        {
            using (var bw = new BinaryWriter(new FileStream(savePath, FileMode.Create,FileAccess.Write)))
            {
                id = 0;
                MeshId = 0;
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
                        var 部件檢查 = new HashSet<string>(StringComparer.OrdinalIgnoreCase){"handle","seat"};
                        if (!childNodesSnapshot.Any(n => 部件檢查.Contains(n?.Name)))
                        {
                            Console.WriteLine($"Not found handle / seat");
                            Console.ReadLine();
                        }
                        var 特殊處理 = new HashSet<string>(StringComparer.OrdinalIgnoreCase){"ShadowPlane", "CollisionBody"};
                        var Nodes = childNodesSnapshot.Where(n => !特殊處理.Contains(n.Name)).OrderBy(n =>
                            string.Equals(n.Name, "seat", StringComparison.OrdinalIgnoreCase) ? 0 :
                            string.Equals(n.Name, "handle", StringComparison.OrdinalIgnoreCase) ? 1 : 
                            string.Equals(n.Name, "wheel0", StringComparison.OrdinalIgnoreCase) ? 2 :
                            string.Equals(n.Name, "wheel1", StringComparison.OrdinalIgnoreCase) ? 3 :
                            string.Equals(n.Name, "wheel2", StringComparison.OrdinalIgnoreCase) ? 4 :
                            string.Equals(n.Name, "wheel3", StringComparison.OrdinalIgnoreCase) ? 5 :
                            string.Equals(n.Name, "lamp0", StringComparison.OrdinalIgnoreCase) ? 6 :
                            string.Equals(n.Name, "lamp1", StringComparison.OrdinalIgnoreCase) ? 7 :8
                        ).ToList();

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
                            }
                        }

                        break;
                    case "ReCharacter":
                        bw.Write(Str2Hex("AA 47 " + Adler32Hex(node.Name)));
                        bw.Write((short)id++);
                        nameBytes = Encoding.Unicode.GetBytes("");
                        bw.Write(nameBytes.Length / 2);
                        bw.Write(nameBytes);

                        var children = node.ChildNodes
                        .OrderBy(n =>
                        {
                            var name = n.Name?.ToLower();
                            if (n.Name == "body") return 0;
                            if (n.Name == "face") return 1;
                            return 2;
                        })
                        .ThenBy(n => n.Name)
                        .ToList();

                        bw.Write((int)children.Count);
                        for (int i = 0; i < children.Count; i++)
                            AA47Select(children[i], bw);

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
                        node.Transform.TransformMatrix.Decompose(out _, out scaling, out _);
                        bw.Write((float)(node.Transform.Scaling.X / scaling.X));
                        bw.Write((float)(node.Transform.Scaling.Y / scaling.Y));
                        bw.Write((float)(node.Transform.Scaling.Z / scaling.Z));

                        bb = new BoundingBox();
                        if (node.Entity is Mesh mesh2)
                            bb = mesh2.GetBoundingBox();
                        else
                            bb = node.GetBoundingBox();
                        bw.Write((float)bb.Minimum.X);
                        bw.Write((float)bb.Maximum.Z * -1);
                        bw.Write((float)bb.Minimum.Y);
                        bw.Write((float)bb.Maximum.X);
                        bw.Write((float)bb.Minimum.Z * -1);
                        bw.Write((float)bb.Maximum.Y);

                        //Modelattr(node, bw);
                        bw.Write(Str2Hex("00 03 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 01 AA 47 4B 05 59 23 10 00 00 02 00 00 00 01 00 00 00 01 05 00 00 00 7F 00 00 00 00 00 00 00 00 00 00 00 00"));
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
                        Console.WriteLine($"\"{node.ParentNode.Name}/{node.Name}\" v: {mesh.ControlPoints.Count} f: {mesh.PolygonCount} uv: {mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault().Data.Count} n: {mesh.VertexElements.OfType<VertexElementNormal>().FirstOrDefault()?.Data?.Count}");
                        switch (TypeName)
                        {
                            case "ReCharacter":
                                if (node.Name == "body")
                                {
                                    WriteReToonSkinned(bw, node, mesh);
                                }
                                //else if (node.ParentNode.Name == "face")
                                //{
                                //    bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReToonRigid")));
                                //    bw.Write((short)id++);
                                //    StructurePRS(node, bw);
                                //    node.Materials.Clear(); //有默認材質
                                //    Modelattr(node, bw);
                                //    bw.Write((float)0);
                                //    WriteMesh(bw, node, mesh);
                                //}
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

        private static void WriteMesh(BinaryWriter bw, Node node, Mesh mesh, bool isToonSkinned = false)
        {
            bw.Write(Str2Hex("AA 27"));
            bw.Write((short)MeshId++);

            if (isToonSkinned)
            {
                //寫權重表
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

                    //蒙皮權重表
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
                //頂點
                bw.Write((int)mesh.ControlPoints.Count);
                foreach (var item in mesh.ControlPoints)
                {
                    bw.Write((float)item.X);
                    bw.Write((float)item.Y);
                    bw.Write((float)item.Z);
                }

                if (mesh.VertexElements.OfType<VertexElementNormal>().FirstOrDefault() == null)
                {
                    bw.Write((int)0);
                }
                else
                {
                    var normal = mesh.VertexElements.OfType<VertexElementNormal>().FirstOrDefault().Data;
                    bw.Write((int)(normal.Count / 3));
                    for (int i = 0; i < normal.Count / 3; i++)
                    {
                        bw.Write(normal[i].X);
                        bw.Write(normal[i].Y);
                        bw.Write(normal[i].Z);
                    }
                }
            }

            var uvData = mesh.VertexElements.OfType<VertexElementUV>().FirstOrDefault().Data;
            bw.Write((int)(uvData.Count));
            for (int i = 0; i < uvData.Count; i++)
            {
                bw.Write((ushort)i);// ControlPointIndex
                bw.Write((ushort)0);// UVIndex
                bw.Write((float)uvData[i].X);
                bw.Write((float)(1 - uvData[i].Y));
            }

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
        }

        private static void WriteReToonSkinned(BinaryWriter bw,Node node,Mesh mesh)
        {
            //寫蒙皮模型
            bw.Write(Str2Hex("AA 47 " + Adler32Hex("ReToonSkinned")));
            bw.Write((short)id++);

            //複製出來再清除
            var BoneList = node.ChildNodes.ToList();
            node.ChildNodes.Clear();
            StructurePRS(node, bw);
            node.Materials.Clear(); //用默認材質
            Modelattr(node, bw);
            bw.Write((float)0);

            //寫mesh
            WriteMesh(bw,node,mesh,true);

            //寫骨骼表
            Node FindNode(Node root, string name)
            {
                if (root.Name == name)
                    return root;
                foreach (var c in root.ChildNodes)
                {
                    var found = FindNode(c, name);
                    if (found != null)
                        return found;
                }
                return null;
            }
            //手動生成骨骼表
            if (false)
            {
                bw.Write(Str2Hex("18 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 B8 35 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 80 BF 00 00 B8 35 00 00 00 00 12 0E 86 BD 00 00 00 00 00 00 00 00 00 00 80 3F D8 1B A3 3E FF 00 01 00 11 00 B0 B5 EF EE 83 AC FF FF 7F 3F D7 1B A3 BE 0C 11 39 36 FF FF 7F BF D3 BB FB A9 11 0E 86 BD FF FF 7F 3F 0C 11 39 36 EF FF B7 35 D8 8E 89 B4 00 00 00 00 00 00 80 3F 00 00 BC B5 00 00 00 00 00 00 BC B5 00 00 B8 35 00 00 80 3F 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 B8 35 00 00 00 00 00 00 01 01 48 6E A9 32 FE BF 50 BA FA FF 7F 3F A6 4C C9 BE 00 44 BC B5 FA FF 7F BF FE BF 50 BA 96 23 85 BD 00 00 80 3F 00 44 BC B5 48 6E A9 32 02 06 D5 B3 FB FF 7F 3F FF BF 50 BA FB 6D BA B5 03 A8 98 3D FF BF 50 3A FB FF 7F 3F 8E 99 8B 36 46 B1 0C B9 21 FC B9 35 0C A3 8B B6 00 00 80 3F 12 63 DE 33 01 00 01 01 48 6E A9 32 FE BF 50 BA FA FF 7F 3F AC CA 0F BF 00 44 BC B5 FA FF 7F BF FE BF 50 BA 3B DD 84 BD 00 00 80 3F 00 44 BC B5 48 6E A9 32 69 29 DC B3 00 00 80 3F 00 00 00 80 00 00 00 00 66 91 2C 3E 00 00 00 00 00 00 80 3F 00 00 00 00 61 B4 0C B9 00 00 00 80 00 00 00 00 00 00 80 3F 66 96 CC AF 02 00 01 01 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 83 E2 7F 3F 28 B9 F5 BC 32 A9 B2 B3 B4 91 2C 3E 28 B9 F5 3C 83 E2 7F 3F 00 00 00 00 43 52 22 B8 32 A9 B2 33 00 00 00 00 00 00 80 3F 1E 25 EC AE 03 00 01 00 00 00 80 33 2E 44 B4 35 FF FF 7F 3F 0D 5C 47 BF 2C 44 BC B5 FE FF 7F BF 2E 44 B4 35 20 0B 89 BD FF FF 7F 3F 2C 44 BC B5 00 00 80 33 C3 C4 18 B4 EC E0 7F 3F 2F 41 FC 3C E1 66 B7 33 D8 1D 47 3D 2F 41 FC BC EC E0 7F 3F 00 00 00 00 A9 70 0D 32 E1 66 B7 B3 00 00 00 00 00 00 80 3F B8 1E 85 28 04 00 01 01 39 29 7D 3F 94 16 B5 35 25 14 18 3E C9 1D 02 BE F4 20 B7 B5 00 00 80 3F 00 40 05 30 11 0E 86 3D 25 14 18 BE B8 17 5A B4 39 29 7D 3F 7E A8 29 BF AC 01 18 3E 5E 3E FC BC 7F 0A 7D 3F E9 E4 64 BD D8 EF 95 BB EE E0 7F BF 64 71 F9 BC BD B3 E6 3A 39 29 7D 3F 00 A0 39 B6 30 14 18 BE 31 18 DF 3C 04 00 01 01 B0 FA 7F 3F 99 40 AC 35 7F 9E 50 3C 71 49 6D BE 2D 44 AC B5 00 00 80 3F 00 00 80 A8 0F 0E 86 3D 7F 9E 50 BC 03 62 8C B2 B0 FA 7F 3F 95 62 33 BF E6 9F 7D 3F 1E 0F AE 33 1A 2C 0B 3E 6F 7D 4A 3E 78 38 AF B3 00 00 80 3F 00 00 00 00 B8 1E 05 B0 1A 2C 0B BE 00 00 00 00 E6 9F 7D 3F 00 00 00 00 06 00 01 01 96 7D 7F 3F 5A F9 7C 3D 8C 38 50 3C D3 85 ED BE 1A F4 7C BD E3 82 7F 3F 20 26 4E BA E2 19 C1 3D 80 9E 50 BC FF FF 8C B2 B0 FA 7F 3F 94 62 33 BF E5 82 7F 3F 02 F8 7C BD 00 00 00 00 94 D0 72 3E 02 F8 7C 3D E5 82 7F 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 8F C2 95 B3 07 00 01 01 96 7D 7F 3F 5A F9 7C 3D 8E 38 50 3C 10 01 27 BF 3A D0 4F 3C B9 5A 50 3A B4 FA 7F BF 7D 67 33 3F B6 FE 7C BD DE 82 7F 3F 80 4C 25 37 52 F5 BF 3D 00 00 80 3F 00 00 00 00 00 00 00 00 A1 F8 40 3E 00 00 00 00 00 BC 50 3A FA FF 7F 3F B8 1E 05 B0 00 00 00 00 FA FF 7F BF 00 BC 50 3A A4 70 8D 33 08 00 01 01 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 C1 65 87 3E 00 00 00 00 FB FF 7F 3F FE BE 50 3A EB 51 F2 31 00 00 00 00 FE BE 50 BA FB FF 7F 3F 14 AE 47 B0 09 00 00 00 3A 29 7D BF B0 D4 B6 B5 25 14 18 3E D5 1D 02 BE 10 DF B8 B5 00 00 80 3F 80 3C 05 30 11 0E 86 3D 25 14 18 BE 39 22 5B B4 3A 29 7D BF 7E A8 29 3F A8 01 18 3E 60 3E FC BC 7E 0A 7D BF EA E4 64 BD D0 C1 95 BB EE E0 7F BF 21 73 F9 3C F2 B8 E6 3A 3A 29 7D BF 00 60 3A B6 20 14 18 BE 2D 18 DF BC 04 00 01 01 B0 FA 7F BF C4 B7 C3 B5 7E 9E 50 3C 7D 49 6D BE D4 BB C3 B5 00 00 80 3F 00 00 80 A8 0E 0E 86 3D 7E 9E 50 BC D5 81 9F B2 B0 FA 7F BF 95 62 33 3F E7 9F 7D 3F 61 B9 AC 33 17 2C 0B BE 6D 7D 4A 3E C9 CB AC B3 00 00 80 3F 00 00 00 00 99 99 F9 31 17 2C 0B 3E 00 00 00 00 E7 9F 7D 3F B8 1E 05 31 0B 00 01 01 99 7D 7F BF 7C F6 7C 3D 8C 38 50 3C D9 85 ED BE 3C F1 7C 3D E6 82 7F 3F 20 26 4E BA E3 19 C1 3D 80 9E 50 BC 01 C0 9E B2 B0 FA 7F BF 94 62 33 3F E5 82 7F 3F 02 F8 7C BD 00 00 00 00 94 D0 72 3E 02 F8 7C 3D E5 82 7F 3F 00 00 00 00 29 DC 38 31 00 00 00 00 00 00 00 00 00 00 80 3F C2 F5 80 33 0C 00 01 01 9B 7D 7F BF 7D F6 7C 3D 8E 38 50 3C 14 01 27 BF 3C D0 4F BC 3A 53 50 3A B6 FA 7F BF 7E 67 33 3F DA FB 7C BD E2 82 7F BF 80 31 26 B7 4D F5 BF BD 00 00 80 3F 00 00 00 00 00 00 00 00 99 F8 40 3E 00 00 00 00 00 BC 50 3A FA FF 7F BF 70 FD 04 32 00 00 00 00 FA FF 7F 3F 00 BC 50 3A 3D 0A 83 B3 0D 00 01 01 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 BB 65 87 3E 00 00 00 00 FB FF 7F 3F FF BF 50 BA 9E 7D FA B0 00 00 00 00 FF BF 50 3A FB FF 7F 3F B8 1E 85 AD 0E 00 00 00 E6 DE 50 3D 8E D7 BE BD 35 8D 7E BF C3 6B 9B 3E 70 2F 21 BB AB E2 7E BF 80 D5 BE 3D 08 90 C1 BD 89 AA 7F BF 40 21 17 BB 6A E6 50 BD 5E 23 1F 3E 52 88 7E BF 2A 75 C0 3D 7E E4 50 BD EF A7 98 BD A4 76 C0 3D C9 DD 7E 3F 34 E2 19 3B 4C 8C 4A 39 0E DF 50 3D FA 17 21 BB 8A AA 7F BF 70 D7 0E 3E 02 00 01 01 05 6A 4F 3D BE AA A8 3D 02 CD 7E BF 3E 17 3C 3E A0 D8 D4 3B 33 21 7F BF 36 35 A8 BD D3 C7 81 BD 8A AA 7F BF 40 21 17 BB 8B E6 50 BD 5F 23 1F 3E 3A 0E 7C 3F 58 10 33 3E 00 00 00 00 11 FF 08 3E 58 10 33 BE 3A 0E 7C 3F 00 00 00 00 8F C2 D6 31 00 00 00 00 00 00 00 00 00 00 80 3F B8 1E 85 32 10 00 01 01 73 FF 7F 33 40 BD 3B 33 FF FF 7F BF 73 53 0A 3E 01 00 B8 35 FE FF 7F BF 40 BD 3B B3 37 09 97 BD FF FF 7F BF 01 00 B8 B5 73 FF 7F 33 CB 74 18 3E 01 CD 7E 3F AC AA A8 BD 26 6A 4F BD 5F A7 4F 3D 2E 35 A8 3D 32 21 7F 3F 22 CD D4 BB 8F 52 20 B2 72 E6 50 3D 64 0A 17 3B 8A AA 7F 3F B8 1E 85 B2 11 00 01 01 00 00 B8 35 00 00 80 BF 00 00 00 00 4D 8C 09 BE 00 00 00 00 00 00 80 B3 00 00 80 3F BF 14 0E 38 00 00 80 BF 00 00 BC B5 EE DE 09 AA CC 74 18 3E 00 00 00 00 00 00 80 BF 06 00 40 B3 54 5C 0A 3E 00 00 80 3F 00 00 00 00 00 00 00 00 C2 1E 78 3D 00 00 00 00 06 00 40 B3 00 00 80 3F 00 00 00 00 12 00 01 01 E4 DE 50 BD A2 D7 BE BD 36 8D 7E BF C2 6B 9B 3E 80 5D 21 3B AD E2 7E BF 80 D5 BE 3D 0B 90 C1 BD 8A AA 7F BF 70 F3 16 3B 8C E6 50 3D 6C 23 1F BE 52 88 7E BF 2A 75 C0 3D AB E4 50 3D EF A7 98 BD CA 76 C0 3D C9 DD 7E 3F 42 85 19 BB 4E 5C 4B 39 AF DE 50 BD E6 74 21 3B 8A AA 7F BF 70 D7 0E BE 02 00 01 01 7C 6A 4F BD AA AA A8 3D 00 CD 7E BF 39 17 3C 3E D0 C1 D4 BB 32 21 7F BF 34 35 A8 BD D3 C7 81 BD 8A AA 7F BF 50 F3 16 3B A4 E6 50 3D 6E 23 1F BE 3A 0E 7C 3F 58 10 33 3E 00 00 00 00 13 FF 08 3E 58 10 33 BE 3A 0E 7C 3F 00 00 00 00 B4 D2 92 32 00 00 00 00 00 00 00 00 00 00 80 3F B8 1E 05 2F 14 00 01 01 73 FF 7F 33 40 BD 3B 33 FF FF 7F BF 74 53 0A 3E 01 00 B8 35 FE FF 7F BF 40 BD 3B B3 39 09 97 BD FF FF 7F BF 01 00 B8 B5 73 FF 7F 33 DA 74 18 BE 00 CD 7E 3F AC AA A8 BD 54 6A 4F 3D 61 A7 4F 3D 2E 35 A8 3D 32 21 7F 3F 42 CD D4 3B 1E AF E1 B0 A0 E6 50 BD 68 0A 17 BB 89 AA 7F 3F B8 1E 85 AE 15 00 01 01 00 00 B8 35 00 00 80 BF 00 00 80 B3 4D 8C 09 BE 00 00 00 B3 00 00 80 B3 00 00 80 3F FB 0F 0E 38 FF FF 7F BF 00 00 B4 B5 04 01 04 AA DA 74 18 BE 00 00 C0 34 FF FF 7F BF 02 00 F0 32 56 5C 0A 3E FF FF 7F 3F 00 00 C0 34 00 00 00 00 BF 1E 78 3D 00 00 00 00 02 00 F0 32 00 00 80 3F 00 00 00 00 16 00 01 01"));
            }
            else
            {
                var bones = node.Scene.Library.OfType<Bone>().ToList();
                var skeletons = node.Scene.Library.OfType<Skeleton>().ToList();
                if (node.ParentNode.Name == "ReCharacter" && skeletons.Count != 24)
                {
                    Console.WriteLine($"角色綁骨數量不是24");
                    Console.ReadLine();
                }

                bw.Write((int)skeletons.Count); //角色必須24個
                for (int i = 0; i < skeletons.Count; i++)
                {
                    var BoneTable = BoneTables.CharAniTable[i];
                    var bone = bones.Where(b => string.Equals(b.Node.Name, BoneTable.Name, StringComparison.OrdinalIgnoreCase)).ToList();
                    var skeleton = skeletons.Where(b => string.Equals(b.ParentNode.Name, BoneTable.Name, StringComparison.OrdinalIgnoreCase)).ToList();
                    Console.WriteLine();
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

            // ===== 对外方法 =====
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
    }
}
