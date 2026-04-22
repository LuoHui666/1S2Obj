using Aspose.ThreeD.Render;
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
    public class Program
    {
        public class TrackInfo
        {
            public string Name { get; set; }
            public Action<BinaryWriter> Writer { get; set; }
        }
        static void Main(string[] args)
        {
            Console.Title = "Obj21S By LuoHui v1.0.2";
            Console.OutputEncoding = Encoding.UTF8;

            string filepath = "", SavePath = "";
            if (args.Length > 0)
            {
                filepath = args[0];
                SavePath = args[1];
            }
            else
            {
                //filepath = @"C:\Users\Administrator\Desktop\1\1.obj";
                filepath = @"C:\Users\Administrator\Desktop\1\cottonXUN_model.fbx";
                filepath = @"C:\Users\Administrator\Desktop\1\1.fbx";
                SavePath = @"C:\Users\Administrator\Desktop\1\test.1s";
            }
            FbxParser.LoadFbxModels(filepath, SavePath);
            //var objs = ObjParser.LoadObjModels(filepath);
            //ConvertObjToTrack1S(objs, SavePath);
        }

        private static void ConvertObjToKart1S(List<ObjModel> objs, string outputPath, bool isStrip = false)
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                string Hex = "AA 47 49 02 8C 07 00 00 00 00 00 00";
                bw.Write(Str2Hex(Hex)); //ReKart
                short id = 0, MeshId = 0;
                string text;

                //正常模型對象數量處理
                var KartModels = objs.Where(m =>
                    !string.IsNullOrEmpty(m.Name) &&
                    !m.Name.Contains("CollisionBody") &&
                    !m.Name.Contains("ShadowPlane")
                );
                bw.Write((int)KartModels.Count());
                foreach (var obj in KartModels)
                {
                    if (obj.Name == "seat")
                    {
                        bw.Write(Str2Hex("AA 47 46 04 2A 19")); //ReToonRigid
                        bw.Write((short)id++);
                        text = obj.Name;
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        bw.Write((int)0); //no child

                        StructurePRS(obj, bw);

                        //功能區域
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00 00 00 00"));

                        //模型數據
                        WriteMesh(obj, bw,true, MeshId++);
                        
                    }
                    else if (obj.Name == "handle" || obj.Name == "wheel0" || obj.Name == "wheel1" || obj.Name == "wheel2" || obj.Name == "wheel3")
                    {
                        bw.Write(Str2Hex("AA 47 3C 03 07 0E")); //Relement
                        bw.Write((short)id++);
                        text = obj.Name;
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        bw.Write((int)1);
                        //child
                        bw.Write(Str2Hex("ReToonRigid")); //Relement
                        bw.Write((short)id++);
                        text = "";
                        bw.Write((int)text.Length);
                        bw.Write(Encoding.Unicode.GetBytes(text));
                        bw.Write((int)0); //no child


                        //child end

                        //模型的旋轉和坐標
                        Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F";
                        bw.Write(Str2Hex(Hex));

                        //0x18 bbmin bbmax計算
                        var validVertices = obj.Vertices.Where(v => v.Length >= 3).ToArray();
                        var bbmin = new float[3]
                        {
                        validVertices.Min(v => v[0]),
                        validVertices.Min(v => v[1]),
                        validVertices.Min(v => v[2])
                        };

                        var bbmax = new float[3]
                        {
                        validVertices.Max(v => v[0]),
                        validVertices.Max(v => v[1]),
                        validVertices.Max(v => v[2])
                        };

                        // 設定邊界裕量（可根據模型大小調整，例如 10、50、100）
                        float margin = 0.0f;
                        bbmin[0] -= margin;
                        bbmin[1] -= margin;
                        bbmin[2] -= margin;

                        bbmax[0] += margin;
                        bbmax[1] += margin;
                        bbmax[2] += margin;

                        // 寫入
                        foreach (float f in bbmin) bw.Write(f);
                        foreach (float f in bbmax) bw.Write(f);

                        Hex = "00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00";
                        bw.Write(Str2Hex(Hex));
                        //先不加功能
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00 00 00 00"));
                    }
                    else
                    {
                            
                    }


                    

                }
                //group三維
                Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 40 BC 4E BF 64 AD 68 BF 01 CA EF 39 41 BC 4E 3F F9 C7 4C 3F 87 16 50 3F 00 03 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00";
                bw.Write(Str2Hex(Hex));
                //先硬編碼渲染模式
                Hex = "00 00 01 AA 47 4B 05 59 23 0E 00 00 02 00 00 00 01 00 00 00 01 05 00 00 00 7F 00 00 00 00 00 00 00 00";
                bw.Write(Str2Hex(Hex));

                //ReKart結尾 碰撞體+shadow
                bw.Write((int)0);
                Hex = "40 BC 4E BF 64 AD 68 BF 01 CA EF 39 41 BC 4E 3F F9 C7 4C 3F 87 16 50 3F 2A 8B 67 3F 60 76 81 BF 29 8B 67 BF 56 07 67 3F";
                bw.Write(Str2Hex(Hex));

                //最終寫入文件
                File.WriteAllBytes(outputPath, ms.ToArray());
            }
        }
        private static void ConvertObjToTrack1S(List<ObjModel> objs, string outputPath, bool isStrip = false)
        {
            //初始化檢查
            //trackline的xy不能是小於0  不然玩家會穿透模型
            var trackline = objs.FirstOrDefault(o => o.Name.IndexOf("CheckPoint_trackline", StringComparison.OrdinalIgnoreCase) >= 0);
            for (int i = 0; i < trackline.Vertices.Count; i++)
            {
                if (trackline.Vertices[i][0] < 0 || trackline.Vertices[i][0] > 1998 || trackline.Vertices[i][1] < 0 || trackline.Vertices[i][2] > 1998)
                {
                    Console.WriteLine($"trackline point X/Y must in 0~1998 {trackline.Name}: {trackline.Vertices[i][0]}/{trackline.Vertices[i][1]}/{trackline.Vertices[i][2]}");
                    Console.ReadLine();
                }
            }
            //頂點數和面數檢查
            foreach (var obj in objs)
            {
                if (obj.Vertices.Count > 27500)
                {
                    Console.WriteLine($"{obj.Name} 超出頂點數限制 {obj.Vertices.Count}");
                    Console.ReadLine();
                }
                if (obj.Faces.Count > 21981)
                {
                    Console.WriteLine($"{obj.Name} 超出面數限制 {obj.Vertices.Count}");
                    Console.ReadLine();
                }
            }
            //小地圖正方形檢測
            var minimap = objs.FirstOrDefault(o => o.Name.IndexOf("xt_minimap", StringComparison.OrdinalIgnoreCase) >= 0);
            if (minimap != null && minimap.Vertices.Count == 4)
            {
                var v = minimap.Vertices;

                var xs = new[] { v[0][0], v[1][0], v[2][0], v[3][0] };
                var ys = new[] { v[0][1], v[1][1], v[2][1], v[3][1] };

                float xMin = xs.Min(), xMax = xs.Max();
                float yMin = ys.Min(), yMax = ys.Max();

                float width = xMax - xMin;
                float height = yMax - yMin;

                if (Math.Abs(width - height) > 1e-3f)
                {
                    Console.WriteLine($"xt_minimap 不是正方形,不修正可能會偏差");
                    Console.ReadLine();
                }
            }
            //----------------------------------------------------------------

            //開始生成
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                //地圖地形
                string Hex = "AA 47 98 05 F9 28 00 00 00 00 00 00 AA 47 3C 03 07 0E 01 00 0C 00 00 00 72 00 6F 00 6F 00 74 00 52 00 65 00 6C 00 65 00 6D 00 65 00 6E 00 74 00 01 00 00 00 AA 47 3C 03 07 0E 02 00 0A 00 00 00 53 00 63 00 65 00 6E 00 65 00 20 00 52 00 6F 00 6F 00 74 00 01 00 00 00 AA 47 3C 03 07 0E 03 00 08 00 00 00 42 00 79 00 4C 00 75 00 6F 00 48 00 75 00 69 00";
                bw.Write(Str2Hex(Hex)); //固定頭
                short id = 4, MeshId = 0;
                string text;

                //正常模型對象數量處理
                var TrackModels = objs.Where(m =>
                    !string.IsNullOrEmpty(m.Name) &&
                    !m.Name.Contains("CheckPoint") &&
                    !m.Name.Contains("xt_minimap")
                );
                bw.Write((int)TrackModels.Count());
                foreach (var obj in TrackModels)
                {
                    if (isStrip)
                        bw.Write(Str2Hex("AA 47 F8 03 FC 14")); //ReTriStrip
                    else
                        bw.Write(Str2Hex("AA 47 82 03 D4 10")); //ReTriList
                    bw.Write((short)id++);
                    text = obj.Name;
                    bw.Write((int)text.Length);
                    bw.Write(Encoding.Unicode.GetBytes(text));
                    bw.Write((int)0);//no child

                    StructurePRS(obj, bw);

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
                        string[] NoColKeywords = { "TREE", "GRASS","NOCOL" }; //沒碰撞體關鍵字
                        if (!NoColKeywords.Any(keyword =>obj.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            bw.Write(true);
                            bw.Write(Str2Hex("AA 27"));
                            bw.Write((short)MeshId++);


                            // === 根據 obj.Name 決定 road 的 Attributes ===
                            var roadAttributes = new Dictionary<string, string>();
                            string nameUpper = obj.Name.ToUpperInvariant(); // 統一轉大寫方便比對 [rail = "highSpeed"]自動軌道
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

                        }
                        else
                            bw.Write(false);
                        bw.Write(Str2Hex("00 00 00 00 00 00 00 00"));

                    }
                    else
                        bw.Write(false);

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
                        bw.Write(false);

                    // ---- Tangent? ----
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
                        bw.Write(false);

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
                        bw.Write(false);

                    //AA 47 3B 06 E9 30 MorphTontroller
                    bw.Write(false); // 結尾標記

                    // ---- Faces ----
                    if (isStrip)
                    {
                        //沒有合適的功能
                    }
                    else
                    {
                        bw.Write((short)(obj.Faces.Count * 3));
                        foreach (var face in obj.Faces)
                        {
                            // 每個面都是三個頂點索引
                            bw.Write((short)(face.Item1)); // 已經是0基
                            bw.Write((short)(face.Item2));
                            bw.Write((short)(face.Item3));
                        }
                    }

                    Console.WriteLine($"{obj.Name,-8}: Ver: {obj.Vertices.Count,-6} UV: {obj.UVs.Count,-6} Face: {obj.Faces.Count,-6} Texture: {obj.MaterialName}");
                }

                //添加動畫

                //返回三層嵌套
                Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00";
                bw.Write(Str2Hex(Hex));

                //地圖功能
                var trackInfos = new List<TrackInfo>
                {
                    new TrackInfo
                    {
                        Name = "ToRoad",
                        Writer = (writer) =>
                        {
                            //AA 47 49 02 DE 07 ToRoad
                            bw.Write(Str2Hex("AA 47 49 02 DE 07"));
                            bw.Write((short)id++);

                            text = objs.FirstOrDefault(m => m.Name.IndexOf("trackline", StringComparison.OrdinalIgnoreCase) >= 0)
                                                                ?.Name
                                                                ?.Split('_')[0]
                                                            ?? ""; //Road Name: RoadObj01
                            bw.Write((int)text.Length);
                            bw.Write(Encoding.Unicode.GetBytes(text));
                            bw.Write(false);
                            bw.Write(true);//有傳送的時候是true?
                                
                            //檢查點和trackline自動拼接
                            var segments = AutoSplitTrackLineByCheckpoints(objs);

                            // 寫入檢查點數量
                            bw.Write((int)segments.Count);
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
                                var checkpoint = seg.CheckObj;
                                bw.Write((int)checkpoint.Vertices.Count);

                                if (checkpoint.Vertices.Count == 4)
                                {
                                    var v = checkpoint.Vertices;
                                    bw.Write(v[0][0]); bw.Write(v[0][1]); bw.Write(v[0][2]); // 1 → v[0]
                                    bw.Write(v[1][0]); bw.Write(v[1][1]); bw.Write(v[1][2]); // 2 → v[1]
                                    bw.Write(v[2][0]); bw.Write(v[2][1]); bw.Write(v[2][2]); // 3 → v[2]
                                    bw.Write(v[3][0]); bw.Write(v[3][1]); bw.Write(v[3][2]); // 4 → v[3]
                                }
                                else
                                {
                                    // 其他情況：照常順序寫入
                                    foreach (var checkpointVer in checkpoint.Vertices)
                                    {
                                        bw.Write(checkpointVer[0]);
                                        bw.Write(checkpointVer[1]);
                                        bw.Write(checkpointVer[2]);
                                    }
                                }

                                bw.Write(Str2Hex("02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00"));

                                //機關名字 warpnext 傳送 rail滑軌
                                if (CheckPointParts.Length > 3)
                                    text = CheckPointParts[3];
                                else
                                    text = "";
                                bw.Write((int)text.Length);
                                bw.Write(Encoding.Unicode.GetBytes(text));

                                //face索引數量,平面則0
                                if (checkpoint.Faces.Count == 2 && checkpoint.Indices.Count == 6)
                                    bw.Write((int)0);
                                else
                                {
                                    bw.Write((int)(checkpoint.Indices.Count / 3));
                                    foreach (var indice in checkpoint.Indices)
                                        bw.Write((UInt16)indice - 1);
                                }

                                //寫入 TrackLine 頂點數量和頂點
                                var trackPoints = new List<(float x, float y, float z)>();
                                foreach (var p in seg.Points)
                                    trackPoints.Add((p[0], p[1], p[2]));

                                bw.Write(trackPoints.Count);
                                for (int i = 0; i < trackPoints.Count; i++)
                                {
                                    var (x, y, z) = trackPoints[i];
                                    bw.Write(x);
                                    bw.Write(y);
                                    bw.Write(z);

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
                    },
                    new TrackInfo
                    {
                        Name = "ToMinimap",
                        Writer = (writer) =>
                        {
                            //AA 47 8E 03 40 11 ToMinimap  自動讀取xt_minimap.png
                            bw.Write(Str2Hex("AA 47 8E 03 40 11"));
                            bw.Write((short)id++);
                            bw.Write(Str2Hex("00 00 00 00 00")); // unknow

                            var MinimapList = objs.Where(m =>m.Name.Contains("xt_minimap")).ToList();
                            if (MinimapList.Count > 0)
                            {
                                foreach (var Minimap in MinimapList)
                                {
                                    // 4 個頂點
                                    var v0 = Minimap.Vertices[0];
                                    var v1 = Minimap.Vertices[1];
                                    var v2 = Minimap.Vertices[2];
                                    var v3 = Minimap.Vertices[3];

                                    // 1) 中心點 = minimapX, minimapY
                                    float centerX = (v0[0] + v2[0]) * 0.5f;
                                    float centerY = (v0[1] + v1[1]) * 0.5f;

                                    // 2) 邊長（假設 axis-aligned）
                                    float sideX = Math.Abs(v2[0] - v0[0]);
                                    float sideY = Math.Abs(v0[1] - v1[1]);
                                    float side = (sideX + sideY) * 0.5f;

                                    // 3) 反推出 Scale
                                    float scale = 256.0f / side;

                                    // 4) 寫入
                                    bw.Write(centerX);
                                    bw.Write(centerY);
                                    bw.Write(scale);
                                }
                            }
                            else
                            {
                                //還沒minimap就寫入模板
                                Console.WriteLine($"not have \"xt_minimap\" Use Default");
                                bw.Write((float)0); //minimap X
                                bw.Write((float)0); //minimap Y
                                bw.Write((float)0.3); //scale
	                        }
                            bw.Write(Str2Hex("00 01 00 00 00 01 00 00 04 00 00 00")); //minimap 其他參數 每個地圖都一樣
                        }
                    },
                    new TrackInfo
                    {
                        Name = "TrackObject",
                        Writer = (writer) =>
                        {
                            //AA 47 4C 04 53 19 TrackObject
                            bw.Write(Str2Hex("AA 47 4C 04 53 19"));
                            bw.Write((short)id++);

                            text = "track";
                            bw.Write((int)text.Length);
                            bw.Write(Encoding.Unicode.GetBytes(text));
                            if (true)
                            {
                                bw.Write(true);
                                bw.Write(Str2Hex("AA 27"));
                                bw.Write((short)MeshId++);

                                var Property = new PropertyNode
                                {
                                    Name = "property",
                                    Value = "",
                                    Attributes = new Dictionary<string, string>(),
                                    Children = new List<PropertyNode>
                                    {
                                        new PropertyNode
                                        {
                                            Name = "camera",
                                            Value = "",
                                            Attributes = new Dictionary<string, string>
                                            {
                                                { "far", "600" }
                                            },
                                            Children = new List<PropertyNode>()
                                        },
                                        new PropertyNode
                                        {
                                            Name = "fog",
                                            Value = "",
                                            Attributes = new Dictionary<string, string>
                                            {
                                                { "mode", "3" },
                                                { "r", "255" },
                                                { "g", "255" },
                                                { "b", "255" },
                                                { "start", "0.3" },
                                                { "end", "1.0" }
                                            },
                                            Children = new List<PropertyNode>()
                                        },
                                        //new PropertyNode
                                        //{
                                        //    Name = "sun",
                                        //    Desc = "",
                                        //    Attributes = new Dictionary<string, string>
                                        //    {
                                        //        { "x", "0" },
                                        //        { "y", "0" },
                                        //        { "z", "-1" }
                                        //    },
                                        //    Children = new List<PropertyNode>()
                                        //},
                                        new PropertyNode
                                        {
                                            Name = "course", // 軌道設置
                                            Value = "",
                                            Attributes = new Dictionary<string, string>(),
                                            Children = new List<PropertyNode>
                                            {
                                                new PropertyNode
                                                {
                                                    Name = "road",
                                                    Value = "",
                                                    Attributes = new Dictionary<string, string>
                                                    {
                                                        // 自動獲取 RoadObj01名字
                                                        { "name",
                                                            objs.FirstOrDefault(m => m.Name.IndexOf("trackline", StringComparison.OrdinalIgnoreCase) >= 0)
                                                            ?.Name
                                                            ?.Split('_')[0]
                                                            ?? ""
                                                        },
                                                        { "start", objs.FirstOrDefault(m => m.Name.Contains("start"))
                                                            ?.Name
                                                            ?.Split('_')[2]
                                                            ?? "" },
                                                        { "end", objs.FirstOrDefault(m => m.Name.Contains("end") && !string.Equals(m.Name, "end"))
                                                            ?.Name
                                                            ?.Split('_')[2]
                                                            ?? "" },
                                                        { "final", objs.FirstOrDefault(m => m.Name.Contains("end"))
                                                            ?.Name
                                                            ?.Split('_')[2]
                                                            ?? "" }, // 最後一圈可插入自定義終點
                                                        //{ "reverse", "1" }, // 復活車頭方向掉頭
                                                    },
                                                    Children = new List<PropertyNode>()
                                                }
                                            }
                                        }
                                    }
                                };
                                WriteProperty(Property, bw);
                            }
                            else
                            {
                                bw.Write(false);
                            }
                        }
                    },
                    new TrackInfo
                    {
                        Name = "ToItemCube",
                        Writer = (writer) =>
                        {
                            //AA 47 D1 03 B6 14 ToItemCube
                            bw.Write(Str2Hex("AA 47 D1 03 B6 14"));
                            bw.Write((short)id++);

                            if (false)
                            {
                                bw.Write(true);
                                bw.Write(Str2Hex("AA 27"));
                                bw.Write((short)MeshId++);

                                var Property = new PropertyNode();
                                WriteProperty(Property, bw);
                            }
                            else
                            {
                                bw.Write(false);
                            }

                            // ScaleBase (3 Vector3 = 9 floats)
                            bw.Write((float)1); bw.Write((float)0); bw.Write((float)0);
                            bw.Write((float)0); bw.Write((float)1); bw.Write((float)0);
                            bw.Write((float)0); bw.Write((float)0); bw.Write((float)1);

                            // Coord (3 floats)
                            bw.Write((float)0);
                            bw.Write((float)0);
                            bw.Write((float)0);

                            // Scale (3 floats)
                            bw.Write((float)1);
                            bw.Write((float)1);
                            bw.Write((float)1);

                            bw.Write((int)1); //ItemIndex
                        }
                    },
                    new TrackInfo
                    {
                        Name = "ToDummy",
                        Writer = (writer) =>
                        {
                            //AA 47 CF 02 A8 0A ToDummy
                            bw.Write(Str2Hex("AA 47 CF 02 A8 0A"));
                            bw.Write((short)id++);

                            text = "start";
                            bw.Write((int)text.Length);
                            bw.Write(Encoding.Unicode.GetBytes(text));

                            if (true)
                            {
                                bw.Write(true);
                                bw.Write(Str2Hex("AA 27"));
                                bw.Write((short)MeshId++);

                                var Property = new PropertyNode
                                {
                                    Name = "property",
                                    Value = "NiOptimizeKeep",
                                    Attributes = new Dictionary<string, string>(),
                                    Children = new List<PropertyNode>()
                                };
                                WriteProperty(Property, bw);

                                // ScaleBase (3 Vector3 = 9 floats)
                                bw.Write((float)-0.5218871235847473); bw.Write((float)-0.8530145287513733); bw.Write((float)3.982358054432922e-10);
                                bw.Write((float)0.8530145287513733); bw.Write((float)-0.5218871235847473); bw.Write((float)1.6791519286130097e-8);
                                bw.Write((float)-1.4115576263407092e-8); bw.Write((float)9.10297881517863e-9); bw.Write((float)1);

                                // Coord (3 floats)
                                bw.Write((float)172.93115234375);
                                bw.Write((float)333.76776123046875);
                                bw.Write((float)22.955799102783203);

                                // Scale (3 floats)
                                bw.Write((float)1);
                                bw.Write((float)1);
                                bw.Write((float)1);

                            }
                            else
                            {
                                bw.Write(false);
                            }
                        }
                    },
                };

                // 按指定順序寫入 TrackInfos
                var WriteTrackInfos = new[] { "ToRoad", "ToMinimap", "TrackObject" };
                bw.Write((int)WriteTrackInfos.Length);
                foreach (string name in WriteTrackInfos)
                    trackInfos.First(t => t.Name == name).Writer(bw);

                //最終寫入文件
                File.WriteAllBytes(outputPath, ms.ToArray());
            }
        }
        public static void WriteProperty(PropertyNode node, BinaryWriter writer)
        {
            // 写 Name：先写字符数（不是字节数！），再写 UTF-16 字节
            byte[] nameBytes = Encoding.Unicode.GetBytes(node.Name);
            writer.Write(nameBytes.Length / 2); // Unicode 每个字符 2 字节
            writer.Write(nameBytes);

            // 写 Desc：注意你 Parse 时是原始字符串，所以这里也写原始值（不要加引号）
            byte[] descBytes = Encoding.Unicode.GetBytes(node.Value ?? "");
            writer.Write(descBytes.Length / 2);
            writer.Write(descBytes);

            // 写 Attributes 数量
            writer.Write(node.Attributes?.Count ?? 0);
            if (node.Attributes != null)
            {
                foreach (var kvp in node.Attributes)
                {
                    // Key
                    byte[] keyBytes = Encoding.Unicode.GetBytes(kvp.Key ?? "");
                    writer.Write(keyBytes.Length / 2);
                    writer.Write(keyBytes);

                    // Value
                    byte[] valueBytes = Encoding.Unicode.GetBytes(kvp.Value ?? "");
                    writer.Write(valueBytes.Length / 2);
                    writer.Write(valueBytes);
                }
            }

            // 写 Children 数量
            writer.Write(node.Children?.Count ?? 0);
            if (node.Children != null)
                foreach (var child in node.Children)
                    WriteProperty(child, writer); // 递归
        }
        public static byte[] Str2Hex(string hexString)
        {
            return hexString
            .Split(' ', (char)StringSplitOptions.RemoveEmptyEntries)   // 按空格分割
            .Select(b => Convert.ToByte(b, 16))                 // 每個轉成byte
            .ToArray();
        }
        private static void WriteMesh(ObjModel obj, BinaryWriter bw, bool isToonSkinned = false, short MeshId = 0)
        {
            bw.Write(Str2Hex("AA 27"));
            bw.Write((short)MeshId); // Mesh ID

            if (isToonSkinned)
            {
                bw.Write((int)obj.Vertices.Count);
                for (int i = 0; i < obj.Vertices.Count; i++)
                {
                    bw.Write(obj.Vertices[i][0]);
                    bw.Write(obj.Vertices[i][1]);
                    bw.Write(obj.Vertices[i][2]);

                    bw.Write(obj.Normals[i][0]);
                    bw.Write(obj.Normals[i][1]);
                    bw.Write(obj.Normals[i][2]);

                    //01 00 02 00 00 00 00 3F 00 00 00 3F
                    //02 00 03 00 5A E8 FF 3E D3 0B 00 3F
                    //03 00 FF 00 00 00 80 3F 00 00 00 00
                    bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00"));
                }
            }
            else
            {
                // ---- Vertices ----
                bw.Write((int)obj.Vertices.Count);
                foreach (var v in obj.Vertices)
                {
                    bw.Write(v[0]);
                    bw.Write(v[1]);
                    bw.Write(v[2]);
                }

                // ---- Normals ----
                bw.Write((int)obj.Normals.Count);
                foreach (var n in obj.Normals)
                {
                    bw.Write(n[0]);
                    bw.Write(n[1]);
                    bw.Write(n[2]);
                }
            }
            // ---- UV ----
            bw.Write((int)obj.UVs.Count);
            foreach (var uv in obj.UVs)
            {
                bw.Write((short)0); //UvVertexIndex
                bw.Write((short)0); //LogicalIndex    
                bw.Write(uv[0]);
                bw.Write(1 - uv[1]);
            }

            // ---- Faces ----
            bw.Write((int)(obj.Faces.Count / 3));
            foreach (var face in obj.Faces)
            {
                int v1 = face.Item1;
                int v2 = face.Item2;
                int v3 = face.Item3;

                // ===== vt（规则化 or 真正映射）=====
                bw.Write((ushort)v1);
                bw.Write((ushort)v2);
                bw.Write((ushort)v3);

                // ---- topology / edge / strip?? ----
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)0);

                // ===== v =====
                bw.Write((ushort)v1);
                bw.Write((ushort)v2);
                bw.Write((ushort)v3);

                // ===== unknown =====
                bw.Write((ushort)0);
            }

            Console.WriteLine($"{obj.Name,-8}: Ver: {obj.Vertices.Count,-6} UV: {obj.UVs.Count,-6} Face: {obj.Faces.Count,-6} Texture: {obj.MaterialName}");
        }
        public static void StructurePRS(ObjModel obj, BinaryWriter bw)
        {
            //模型的旋轉和坐標
            var Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F";
            bw.Write(Str2Hex(Hex));

            //0x18 bbmin bbmax計算
            var validVertices = obj.Vertices.Where(v => v.Length >= 3).ToArray();
            var bbmin = new float[3]
            {
                validVertices.Min(v => v[0]),
                validVertices.Min(v => v[1]),
                validVertices.Min(v => v[2])
            };

            var bbmax = new float[3]
            {
                validVertices.Max(v => v[0]),
                validVertices.Max(v => v[1]),
                validVertices.Max(v => v[2])
            };

            // 設定邊界裕量（可根據模型大小調整，例如 10、50、100）
            float margin = 0.0f;
            bbmin[0] -= margin;
            bbmin[1] -= margin;
            bbmin[2] -= margin;

            bbmax[0] += margin;
            bbmax[1] += margin;
            bbmax[2] += margin;

            // 寫入
            foreach (float f in bbmin) bw.Write(f);
            foreach (float f in bbmax) bw.Write(f);

            Hex = "00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00";
            bw.Write(Str2Hex(Hex));
        }
        public class TrackSegment
        {
            public string CheckName;        // start, 1, 2, end
            public ObjModel CheckObj;       // 对应的检查点模型（用于读取 id / value）
            public int TrackStartIndex;     // TrackLine 切割起点
            public int TrackEndIndex;       // TrackLine 切割终点
            public List<float[]> Points;    // TrackLine 点列表
        }
        public static List<TrackSegment> AutoSplitTrackLineByCheckpoints(List<ObjModel> objs)
        {
            var track = objs.FirstOrDefault(o => o.Name.IndexOf("CheckPoint_trackline", StringComparison.OrdinalIgnoreCase) >= 0);
            if (track == null)
            {
                Console.WriteLine($"Obj not found: CheckPoint_trackline");
                return null;
            }

            var tlPoints = track.Vertices;

            var cps = objs.Where(o => o.Name.IndexOf("CheckPoint_", StringComparison.OrdinalIgnoreCase) >= 0 && o.Name.IndexOf("CheckPoint_trackline", StringComparison.OrdinalIgnoreCase) < 0).ToList();
            if (cps.Count <= 0)
            {
                Console.WriteLine($"Obj not found: CheckPoint_*");
                return null;
            }

            var cpInfo = new List<(ObjModel cp, float[] pos, int nearestIndex, string ObjName)>();

            // 计算每个CP中心 + TrackLine最近点
            foreach (var cp in cps)
            {
                float[] center = new float[3];
                foreach (var v in cp.Vertices)
                {
                    center[0] += v[0];
                    center[1] += v[1];
                    center[2] += v[2];
                }
                center[0] /= cp.Vertices.Count;
                center[1] /= cp.Vertices.Count;
                center[2] /= cp.Vertices.Count;

                // --- 找 TrackLine 最近點 ---
                int nearest = 0;
                float minDist = float.MaxValue;

                for (int i = 0; i < tlPoints.Count; ++i)
                {
                    var t = tlPoints[i];
                    float dx = t[0] - center[0];
                    float dy = t[1] - center[1];
                    float dz = t[2] - center[2];
                    float dist = dx * dx + dy * dy + dz * dz;

                    if (dist < minDist)
                    {
                        minDist = dist;
                        nearest = i;
                    }
                }
                // --- ✅ 嚴格幾何檢查：最近點是否落在 CheckPoint 四邊形面內---
                if (cp.Vertices.Count == 4)
                {
                    float[] p = tlPoints[nearest];
                    var v0 = cp.Vertices[0];
                    var v1 = cp.Vertices[1];
                    var v2 = cp.Vertices[2];
                    var v3 = cp.Vertices[3];

                    float minX = Math.Min(Math.Min(v0[0], v1[0]), Math.Min(v2[0], v3[0]));
                    float maxX = Math.Max(Math.Max(v0[0], v1[0]), Math.Max(v2[0], v3[0]));
                    float minY = Math.Min(Math.Min(v0[1], v1[1]), Math.Min(v2[1], v3[1]));
                    float maxY = Math.Max(Math.Max(v0[1], v1[1]), Math.Max(v2[1], v3[1]));
                    float minZ = Math.Min(Math.Min(v0[2], v1[2]), Math.Min(v2[2], v3[2]));
                    float maxZ = Math.Max(Math.Max(v0[2], v1[2]), Math.Max(v2[2], v3[2]));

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
                        Console.WriteLine($"'{cp.Name}' 不在TrackLine點上 ({p[0]:F3},{p[1]:F3},{p[2]:F3})");
                        Console.ReadLine();
                    }
                }

                cpInfo.Add((cp, center, nearest, cp.Name));
            }

            // 按所在 trackline index 排序
            cpInfo = cpInfo.OrderBy(c => c.nearestIndex).ToList();

            var results = new List<TrackSegment>();
            int validCount = 0;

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
                    segmentPoints.AddRange(tlPoints.GetRange(startIndex, tlPoints.Count - startIndex));
                    // 從開頭到 endIndex（包含）
                    segmentPoints.AddRange(tlPoints.GetRange(0, endIndex + 1));
                }
                else
                {
                    if (endIndex < startIndex) continue; // 安全檢查
                    int count = endIndex - startIndex + 1;
                    if (count < 2) continue;
                    segmentPoints = tlPoints.GetRange(startIndex, count);
                }

                results.Add(new TrackSegment
                {
                    CheckName = checkName,
                    CheckObj = cpInfo[i].cp,
                    TrackStartIndex = startIndex,
                    TrackEndIndex = endIndex,
                    Points = segmentPoints
                });

                validCount++;
            }

            return results;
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
        public string Value { get; set; }
        public Dictionary<string, string> Attributes { get; set; }
        public List<PropertyNode> Children { get; set; } = new List<PropertyNode>();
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
        public override string ToString()
        {
            return $"{Type}~{Time}~{Value1}~{Value2}~{Value3}~{Value4}~{Value5}~{Value6}";
        }

        // 用于从一行字符串反序列化为 KeyframeDataItem 对象
        public static KeyframeDataItem FromString(string itemString)
        {
            if (string.IsNullOrEmpty(itemString)) return null;

            string[] parts = itemString.Split('~');
            if (parts.Length != 8) // 期望 8 个字段
            {
                Console.WriteLine($"Warning: Invalid KeyframeDataItem format: '{itemString}'. Expected 8 parts.");
                return null; // 或者抛出异常
            }

            try
            {
                string type = parts[0];
                int time = int.Parse(parts[1]);
                float v1 = float.Parse(parts[2]);
                float v2 = float.Parse(parts[3]);
                float v3 = float.Parse(parts[4]);
                float v4 = float.Parse(parts[5]);
                float v5 = float.Parse(parts[6]);
                float v6 = float.Parse(parts[7]);

                return new KeyframeDataItem(type, time, v1, v2, v3, v4, v5, v6);
            }
            catch (FormatException ex)
            {
                Console.WriteLine($"Error parsing KeyframeDataItem from string '{itemString}': {ex.Message}");
                return null; // 或者重新抛出异常
            }
        }
    }
    public class PartObj
    {
        public string Name { get; set; }
        public List<float[]> Vertices { get; set; }
        public List<float[]> Uvs { get; set; }
        public List<int[]> Uvindices { get; set; }
        public List<int[]> Indices { get; set; }
        public List<float[]> Tangent { get; set; }
        public List<int[]> NormalIndices { get; set; }
        public List<PartObj> Child { get; set; }
        public float[] Coord { get; set; }
        public Vector3[] ScaleBase { get; set; }
        public Matrix4 BindPoseMatrix { get; set; }
        public float[] Scale { get; set; }
        public float[] Bbmax { get; set; }
        public float[] Bbmin { get; set; }
        public Dictionary<string, string> Properties { get; set; }

        public List<KeyframeDataItem> keyframeDataList = new List<KeyframeDataItem>();
        public List<VertexWeight> Weights { get; set; }
        public BoneInfo Bones { get; set; }
        public AlphaProperty Alpha { get; set; }
        public class AlphaProperty
        {
            public int Id;
            public bool UseBlend;
            public BlendFactor SourceColorFactor;
            public BlendFactor DestinationColorFactor;
            public bool UseAlpha;
            public CompareFunction AlphaFunction;
            public int AlphaRef;
            public override string ToString()
            {
                return $"AlphaProperty:\r\n" +
                       $"  Id: {Id}\r\n" +
                       $"  UseBlend: {UseBlend}\r\n" +
                       $"  SourceColorFactor: {SourceColorFactor}\r\n" +
                       $"  DestinationColorFactor: {DestinationColorFactor}\r\n" +
                       $"  UseAlpha: {UseAlpha}\r\n" +
                       $"  AlphaFunction: {AlphaFunction}\r\n" +
                       $"  AlphaRef: {AlphaRef}";
            }
            public static AlphaProperty Parse(string text)
            {
                var alpha = new AlphaProperty();

                var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var rawLine in lines)
                {
                    var line = rawLine.Trim();

                    if (line.StartsWith("AlphaProperty"))
                        continue;

                    var parts = line.Split(new[] { ':' }, 2);
                    if (parts.Length != 2)
                        continue;

                    string key = parts[0].Trim();
                    string value = parts[1].Trim();

                    switch (key)
                    {
                        case "Id":
                            alpha.Id = int.Parse(value);
                            break;

                        case "UseBlend":
                            alpha.UseBlend = bool.Parse(value);
                            break;

                        case "SourceColorFactor":
                            alpha.SourceColorFactor =
                                (BlendFactor)Enum.Parse(typeof(BlendFactor), value);
                            break;

                        case "DestinationColorFactor":
                            alpha.DestinationColorFactor =
                                (BlendFactor)Enum.Parse(typeof(BlendFactor), value);
                            break;

                        case "UseAlpha":
                            alpha.UseAlpha = bool.Parse(value);
                            break;

                        case "AlphaFunction":
                            alpha.AlphaFunction =
                                (CompareFunction)Enum.Parse(typeof(CompareFunction), value);
                            break;

                        case "AlphaRef":
                            alpha.AlphaRef = int.Parse(value);
                            break;
                    }
                }

                return alpha;
            }
        }
        public class VertexWeight
        {
            public short BoneIndex1;
            public short BoneIndex2;
            public float Weight1;
            public float Weight2;
        }
        public class BoneInfo
        {
            public short FatherIndex;
            public bool unknow;
            public bool Add2Child;
        }
        public PartObj()
        {
            Name = "";
            Vertices = new List<float[]>(); //v
            Uvs = new List<float[]>(); //vt
            Uvindices = new List<int[]>(); //f vt
            Indices = new List<int[]>(); //f
            Tangent = new List<float[]>(); //vn
            NormalIndices = new List<int[]>();
            Child = new List<PartObj>();
            Coord = new float[3];
            ScaleBase = new Vector3[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };
            Scale = new float[3] { 1, 1, 1 };

            Bbmax = new float[3];
            Bbmin = new float[3];

            Properties = new Dictionary<string, string>();
            keyframeDataList = new List<KeyframeDataItem>();
        }
        public override string ToString()
        {
            var sb = new System.Text.StringBuilder();

            sb.AppendLine("PartObj:");
            sb.AppendLine($"  Name: {Name}");
            sb.AppendLine($"  Vertices: {Vertices?.Count ?? 0}");
            sb.AppendLine($"  UVs: {Uvs?.Count ?? 0}");
            sb.AppendLine($"  Indices: {Indices?.Count ?? 0}");
            sb.AppendLine($"  UV Indices: {Uvindices?.Count ?? 0}");
            sb.AppendLine($"  Normals: {Tangent?.Count ?? 0}");
            sb.AppendLine($"  NormalIndices: {NormalIndices?.Count ?? 0}");
            sb.AppendLine($"  Child Count: {Child?.Count ?? 0}");

            sb.AppendLine($"  Coord: {Coord?[0]}, {Coord?[1]}, {Coord?[2]}");
            sb.AppendLine($"  Scale: {Scale?[0]}, {Scale?[1]}, {Scale?[2]}");

            sb.AppendLine("  ScaleBase:");
            sb.AppendLine($"    [{ScaleBase?[0].X}, {ScaleBase?[0].Y}, {ScaleBase?[0].Z}]");
            sb.AppendLine($"    [{ScaleBase?[1].X}, {ScaleBase?[1].Y}, {ScaleBase?[1].Z}]");
            sb.AppendLine($"    [{ScaleBase?[2].X}, {ScaleBase?[2].Y}, {ScaleBase?[2].Z}]");

            sb.AppendLine($"  BbMin: {Bbmin?[0]}, {Bbmin?[1]}, {Bbmin?[2]}");
            sb.AppendLine($"  BbMax: {Bbmax?[0]}, {Bbmax?[1]}, {Bbmax?[2]}");

            sb.AppendLine($"  Keyframes: {keyframeDataList?.Count ?? 0}");

            sb.AppendLine("  Properties:");
            if (Properties != null && Properties.Count > 0)
                foreach (var kv in Properties)
                    sb.AppendLine($"    {kv.Key}: {kv.Value}");
            else
                sb.AppendLine("    (none)");

            return sb.ToString();
        }
        public Matrix4 GetLocalMatrix()
        {
            // 局部矩陣 = ScaleBase * Scale + Coord
            Matrix4 localMatrix = new Matrix4(
                ScaleBase[0].X, ScaleBase[1].X, ScaleBase[2].X, 0,
                ScaleBase[0].Y, ScaleBase[1].Y, ScaleBase[2].Y, 0,
                ScaleBase[0].Z, ScaleBase[1].Z, ScaleBase[2].Z, 0,
                0, 0, 0, 1
            );

            Matrix4 scaleMatrix = Matrix4.Identity;
            scaleMatrix.m00 = Scale[0];
            scaleMatrix.m11 = Scale[1];
            scaleMatrix.m22 = Scale[2];

            localMatrix = localMatrix * scaleMatrix;

            localMatrix.m30 = Coord[0];
            localMatrix.m31 = Coord[1];
            localMatrix.m32 = Coord[2];

            return localMatrix;
        }
        public int GetMaxTimeRecursive()
        {
            int currentMax = 0;
            if (this.keyframeDataList != null && this.keyframeDataList.Any())
                currentMax = this.keyframeDataList.Max(item => item.Time);

            if (this.Child != null) // 檢查 Child 列表是否為 null
            {
                foreach (var child in this.Child)
                {
                    if (child != null) // 確保 child 物件本身不是 null
                    {
                        int childMaxTime = child.GetMaxTimeRecursive(); // 遞迴取得子樹的最大 Time
                        if (childMaxTime > currentMax)
                            currentMax = childMaxTime; // 更新最大值
                    }
                }
            }
            return currentMax;
        }
        public static PartObj MergeAnimationChildren(List<PartObj> animationParts)
        {
            var mergedAni = new PartObj { Name = "mergeAni" };
            if (animationParts == null || animationParts.Count == 0)
                return mergedAni;

            int childCount = animationParts[0].Child.Count;

            for (int i = 0; i < childCount; i++)
            {
                var mergedChild = new PartObj { Name = animationParts[0].Child[i].Name };

                int timeOffset = 0;
                foreach (var anim in animationParts)
                {
                    var srcChild = anim.Child[i];

                    if (srcChild.keyframeDataList != null && srcChild.keyframeDataList.Count > 0)
                    {
                        int maxTime = 0;
                        foreach (var kf in srcChild.keyframeDataList)
                        {
                            // 创建新 KeyframeDataItem，Time 加上偏移
                            var newKf = new KeyframeDataItem(kf.Type, kf.Time + timeOffset, kf.Value1, kf.Value2, kf.Value3, kf.Value4, kf.Value5, kf.Value6);

                            mergedChild.keyframeDataList.Add(newKf);

                            if (kf.Time > maxTime) maxTime = kf.Time;
                        }

                        // 下一个动画文件的偏移 = 当前最大 Time + 1
                        timeOffset += maxTime + 1;
                    }
                }

                // 添加合并后的子节点
                mergedAni.Child.Add(mergedChild);
            }

            return mergedAni;
        }
    }

}
