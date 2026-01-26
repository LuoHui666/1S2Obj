using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Obj21S
{
    internal class Program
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

            string objFile = @"C:\Users\Administrator\Desktop\test.obj";
            objFile = @"C:\Users\Administrator\Desktop\王者峡谷MAP0\MAP0.obj";
            //objFile = @"C:\Users\Administrator\Desktop\122\8.obj";
            //objFile = @"C:\Users\Administrator\Desktop\ae86.obj";
            string outputPath = @"C:\Users\Administrator\Desktop\1\test.1s";

            var objs = ObjParser.LoadObjModels(objFile);
            //ConvertObjToKart1S(objs, outputPath);
            ConvertObjToTrack1S(objs, outputPath);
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
                            else if (nameUpper.Contains("_RESET") || nameUpper.Contains("_리셋") || nameUpper.Contains("_WATER"))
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
                            WriteProperty(Property, bw);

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

                //逆向終點柱子模型添加動畫
                //TrackModels = objs.Where(m =>
                //    !string.IsNullOrEmpty(m.Name) &&
                //    m.Name.IndexOf("rev", StringComparison.OrdinalIgnoreCase) >= 0 &&
                //    m.Name.IndexOf("geom", StringComparison.OrdinalIgnoreCase) >= 0
                //);
                //foreach (var obj in TrackModels)
                //{
                //    //創建組
                //    Hex = "AA 47 3C 03 07 0E";
                //    bw.Write(Str2Hex(Hex));
                //    bw.Write((short)id++);
                //    text = Regex.Replace(obj.Name, "geom", "", RegexOptions.IgnoreCase);
                //    bw.Write((int)text.Length);
                //    bw.Write(Encoding.Unicode.GetBytes(text));
                //    bw.Write((int)1);//子數量

                //    if (isStrip)
                //        bw.Write(Str2Hex("AA 47 F8 03 FC 14")); //ReTriStrip
                //    else
                //        bw.Write(Str2Hex("AA 47 82 03 D4 10")); //ReTriList
                //    bw.Write((short)id++);
                //    text = obj.Name;
                //    bw.Write((int)text.Length);
                //    bw.Write(Encoding.Unicode.GetBytes(text));
                //    bw.Write((int)0);

                //    //模型的旋轉和坐標
                //    Hex = "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F 00 00 80 3F";
                //    bw.Write(Str2Hex(Hex));

                //    //0x18 bbmin bbmax計算
                //    var validVertices = obj.Vertices.Where(v => v.Length >= 3).ToArray();
                //    var bbmin = new float[3]
                //    {
                //        validVertices.Min(v => v[0]),
                //        validVertices.Min(v => v[1]),
                //        validVertices.Min(v => v[2])
                //    };

                //    var bbmax = new float[3]
                //    {
                //        validVertices.Max(v => v[0]),
                //        validVertices.Max(v => v[1]),
                //        validVertices.Max(v => v[2])
                //    };

                //    // 設定邊界裕量（可根據模型大小調整，例如 10、50、100）
                //    float margin = 0.0f;
                //    bbmin[0] -= margin;
                //    bbmin[1] -= margin;
                //    bbmin[2] -= margin;

                //    bbmax[0] += margin;
                //    bbmax[1] += margin;
                //    bbmax[2] += margin;

                //    // 寫入
                //    foreach (float f in bbmin) bw.Write(f);
                //    foreach (float f in bbmax) bw.Write(f);

                //    bw.Write(Str2Hex("00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 01 AA 47 2A 05 4B 22"));
                //    bw.Write((short)id++);
                //    bw.Write(Str2Hex("00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 1C 0D 00 00 00 01 AA 27"));
                //    bw.Write((short)id++);
                //    bw.Write(Str2Hex("04 00 00 00 02 00 00 00 00 00 00 00 BC 56 0B 42 00 00 00 00 00 00 80 BF A2 D7 04 B6 00 00 00 00 03 00 00 00 00 00 00 00 4A 70 8A 26 00 00 00 80 00 00 00 00 82 06 00 00 4A 70 8A 26 00 00 00 80 00 00 00 00 1C 0D 00 00 4A 70 8A 26 00 00 00 80 00 00 00 00 00 00 00 00 03 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00 82 06 00 00 00 00 00 00 00 00 00 80 00 00 00 00 05 0D 00 00 00 00 00 00 00 00 00 80 00 00 00 00 00 00 00 00 03 00 00 00 00 00 00 00 48 97 06 C0 00 00 00 80 1E F6 48 40 82 06 00 00 24 F1 84 3F 1E F6 48 40 BA 1C 49 40 05 0D 00 00 37 C4 85 40 BA 1C 49 40 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00 00 1C 0D 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00"));
                //}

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

                            //傳送檢查點名字 lifein/lifeup  liftin01/liftup01  liftin02/liftup02
                            //機關名字 warpnext 傳送 rail滑軌

                            text = objs.FirstOrDefault(m => m.Name.IndexOf("trackline", StringComparison.OrdinalIgnoreCase) >= 0)
                                                                ?.Name
                                                                ?.Split('_')[0]
                                                            ?? ""; //Road Name: RoadObj01
                            bw.Write((int)text.Length);
                            bw.Write(Encoding.Unicode.GetBytes(text));
                            bw.Write(false);
                            bw.Write(false);
                                
                            //檢查點和trackline自動拼接
                            // ----------------------------------------------
                            // ✔ 用 AutoSplitTrackLineByCheckpoints 来取代原逻辑
                            // ----------------------------------------------
                            var segments = AutoSplitTrackLineByCheckpoints(objs);

                            // 寫入檢查點數量
                            bw.Write((int)segments.Count);

                            //-----------------------------------------------
                            // ✔ 建立 objByName 方便查找 CheckObj 原始資料
                            //-----------------------------------------------
                            var objByName = objs.ToDictionary(m => m.Name, m => m);

                            foreach (var seg in segments)
                            {
                                var checkpoint = seg.CheckObj;

                                //------------------------------------------------------
                                // ① 檢查點名字（使用 seg.CheckName: start/1/2/.../end）
                                //------------------------------------------------------
                                text = seg.CheckName;
                                bw.Write((int)text.Length);
                                bw.Write(Encoding.Unicode.GetBytes(text));

                                //------------------------------------------------------
                                // ② 寫入檢查點模型頂點（原 CheckObj 的 Vertices）
                                //------------------------------------------------------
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

                                //------------------------------------------------------
                                // ③ 寫入你的未知 0x10 區塊
                                //------------------------------------------------------
                                bw.Write(Str2Hex("02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00"));

                                //------------------------------------------------------
                                // ④ event（你目前留空）
                                //------------------------------------------------------
                                text = ""; // 保留你的格式
                                bw.Write((int)text.Length);
                                bw.Write(Encoding.Unicode.GetBytes(text));

                                //機關數量（你原本寫0）
                                bw.Write((int)0);

                                //------------------------------------------------------
                                // ⑤ TrackLine 來源：用 seg.Points 替換原本讀自 TrackLine obj
                                //------------------------------------------------------

                                var trackPoints = new List<(float x, float y, float z)>();
                                foreach (var p in seg.Points)
                                    trackPoints.Add((p[0], p[1], p[2]));

                                //------------------------------------------------------
                                // ⑥ 寫入 TrackLine 數量
                                //------------------------------------------------------
                                bw.Write(trackPoints.Count);

                                //------------------------------------------------------
                                // ✔ 方向計算（完全用你的原算法）
                                //------------------------------------------------------
                                Vector3 Normalize(Vector3 v)
                                {
                                    float len = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
                                    if (len < 1e-9f) return new Vector3(0, 0, 0);
                                    return new Vector3(v.X / len, v.Y / len, v.Z / len);
                                }

                                for (int i = 0; i < trackPoints.Count; i++)
                                {
                                    var (x, y, z) = trackPoints[i];

                                    //---------------------------------------------------
                                    // 寫入座標
                                    //---------------------------------------------------
                                    bw.Write(x);
                                    bw.Write(y);
                                    bw.Write(z);

                                    //---------------------------------------------------
                                    // forward 計算（XYZ方向）
                                    //---------------------------------------------------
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

                                    // Up = Z
                                    Vector3 up = new Vector3(0, 0, 1);

                                    // Right = Up × Forward
                                    Vector3 right = Vector3.Cross(up, rotatedForward);
                                    right = Normalize(right);

                                    // Recompute Up = Forward × Right
                                    Vector3 actualUp = Vector3.Cross(rotatedForward, right);
                                    actualUp = Normalize(actualUp);

                                    //---------------------------------------------------
                                    // bx / by 寫入（你的原格式）
                                    //---------------------------------------------------
                                    bw.Write(right.X); bw.Write(right.Y); bw.Write(right.Z);
                                    bw.Write(actualUp.X); bw.Write(actualUp.Y); bw.Write(actualUp.Z);

                                    //---------------------------------------------------
                                    // 計算 yaw（Pitch/Roll）
                                    //---------------------------------------------------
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
                                    Desc = "",
                                    Attributes = new Dictionary<string, string>(),
                                    Children = new List<PropertyNode>
                                    {
                                        new PropertyNode
                                        {
                                            Name = "camera",
                                            Desc = "",
                                            Attributes = new Dictionary<string, string>
                                            {
                                                { "far", "1000" }
                                            },
                                            Children = new List<PropertyNode>()
                                        },
                                        new PropertyNode
                                        {
                                            Name = "fog",
                                            Desc = "",
                                            Attributes = new Dictionary<string, string>
                                            {
                                                { "mode", "3" },
                                                { "r", "255" },
                                                { "g", "255" },
                                                { "b", "255" },
                                                { "start", "0.5" },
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
                                            Desc = "",
                                            Attributes = new Dictionary<string, string>(),
                                            Children = new List<PropertyNode>
                                            {
                                                new PropertyNode
                                                {
                                                    Name = "road",
                                                    Desc = "",
                                                    Attributes = new Dictionary<string, string>
                                                    {
                                                        // 自動獲取 RoadObj01名字
                                                        { "name",
                                                            objs.FirstOrDefault(m => m.Name.IndexOf("trackline", StringComparison.OrdinalIgnoreCase) >= 0)
                                                                ?.Name
                                                                ?.Split('_')[0]
                                                            ?? ""
                                                        },
                                                        { "start", "start" },
                                                        { "end", "end" },
                                                        { "final", "end" }, // 最後一圈可插入自定義終點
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
                                    Desc = "NiOptimizeKeep",
                                    Attributes = new Dictionary<string, string>(),
                                    Children = new List<PropertyNode>()
                                };
                                WriteProperty(Property, bw);

                                // ScaleBase (3 Vector3 = 9 floats)
                                bw.Write((float)1); bw.Write((float)0); bw.Write((float)0);
                                bw.Write((float)0); bw.Write((float)1); bw.Write((float)0);
                                bw.Write((float)0); bw.Write((float)0); bw.Write((float)1);

                                // Coord (3 floats)
                                bw.Write((float)98);
                                bw.Write((float)190);
                                bw.Write((float)20);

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
                var WriteTrackInfos = new[] { "ToRoad", "ToMinimap", "TrackObject", };
                bw.Write((int)WriteTrackInfos.Length);
                foreach (string name in WriteTrackInfos)
                {
                    trackInfos.First(t => t.Name == name).Writer(bw);
                }

                //最終寫入文件
                File.WriteAllBytes(outputPath, ms.ToArray());
            }
        }
        private static void WriteProperty(PropertyNode node, BinaryWriter writer)
        {
            // 写 Name：先写字符数（不是字节数！），再写 UTF-16 字节
            byte[] nameBytes = Encoding.Unicode.GetBytes(node.Name);
            writer.Write(nameBytes.Length / 2); // Unicode 每个字符 2 字节
            writer.Write(nameBytes);

            // 写 Desc：注意你 Parse 时是原始字符串，所以这里也写原始值（不要加引号）
            byte[] descBytes = Encoding.Unicode.GetBytes(node.Desc ?? "");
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
            {
                foreach (var child in node.Children)
                {
                    WriteProperty(child, writer); // 递归
                }
            }
        }
        private static byte[] Str2Hex(string hexString)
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
        private static void StructurePRS(ObjModel obj, BinaryWriter bw)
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
                {
                    endIndex = cpInfo[0].nearestIndex; // 連回 start 的位置
                }
                else
                {
                    endIndex = cpInfo[i + 1].nearestIndex;
                }

                string checkName = cpInfo[i].ObjName.ToLower();
                string[] parts = checkName.Split(new string[] { "_CheckPoint_" }, 2, StringSplitOptions.None);

                string prefix = parts[0]; // "RoadObj001"
                string suffix = parts.Length > 1 ? parts[1] : ""; // "4"（或 "lifein_warpnext"）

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
        public string Desc { get; set; }
        public List<PropertyNode> Children { get; set; } = new List<PropertyNode>();
        public Dictionary<string, string> Attributes { get; set; }
    }
    public class PartObj
    {
        public string Name { get; set; }
        public List<float[]> Vertices { get; set; }
        public List<float[]> Uvs { get; set; }
        public List<int[]> Indices { get; set; }
        public List<int[]> Uvindices { get; set; }
        public List<float[]> Normals { get; set; }
        public List<int> Normalindice { get; set; }
        public List<PartObj> Child { get; set; }
        public float[] Coord { get; set; }

        // Kart格式使用的属性
        public Vector3[] ScaleBase { get; set; }

        // Character格式使用的属性
        public float[] Scale { get; set; }      // Character格式的简单缩放

        // 通用属性
        public float[] Bbmax { get; set; }
        public float[] Bbmin { get; set; }
        //鍵值
        public Dictionary<string, string> Properties { get; set; }

        public PartObj()
        {
            Name = "";
            Vertices = new List<float[]>(); //v
            Uvs = new List<float[]>(); //vt
            Indices = new List<int[]>(); //f
            Uvindices = new List<int[]>(); //f vt
            Normals = new List<float[]>(); //vn
            Normalindice = new List<int>();
            Child = new List<PartObj>();
            Coord = new float[3];
            ScaleBase = new Vector3[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };
            Scale = new float[3] { 1, 1, 1 };

            Bbmax = new float[3];
            Bbmin = new float[3];

            Properties = new Dictionary<string, string>();
        }
    }
}
