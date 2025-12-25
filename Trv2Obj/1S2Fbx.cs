using System;
using Aspose.ThreeD;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;

namespace _1S2Fbx
{
    class _1S2Fbx
    {
        public static void test()
        {
            string output = @"C:\Users\Administrator\Desktop\1\test.fbx";
            Scene scene = new Scene();

            // =========================
            // 創建父節點（Dummy/Point）
            // =========================
            Node parentNode = scene.RootNode.CreateChildNode("handle_dummy");
            parentNode.Entity = new Mesh(); // 關鍵在這行
            //P: "root", "KString", "", "U", "66666666666"
            parentNode.SetProperty("UDP3DSMAX", "66666666666");
            // Dummy/Point 不附加 Mesh，僅作為空節點
            // 可以設置位置、旋轉、縮放
            parentNode.Transform.Translation = new Vector3(0, 0, 0);
            parentNode.Transform.Rotation = Quaternion.Identity;
            parentNode.Transform.Scale = new Vector3(1, 1, 1);

            // =========================
            // 創建子節點 handle 並附上 Mesh
            // =========================
            Node childNode = parentNode.CreateChildNode("handle");
            Mesh mesh = CreateMeshFromObjWithRotation();
            childNode.Entity = mesh;

            // =========================
            // 創建材質並引用外部貼圖
            // =========================
            PhongMaterial mat = new PhongMaterial("handle_mat");
            Texture diffuse = new Texture();
            string textureFilePath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\1.png";
            diffuse.FileName = textureFilePath; // FBX 只引用文件，不嵌入
            //diffuse.Content = File.ReadAllBytes(textureFilePath); // 嵌入貼圖內容到 FBX
            mat.SetTexture("DiffuseColor", diffuse);
            mat.SpecularColor = new Vector3(1, 1, 1);
            mat.Shininess = 50;

            // 指派材質
            childNode.Material = mat;

            // =========================
            // 保存 FBX
            // =========================
            //scene.Save(output, FileFormat.FBX7400Binary);
            scene.Save(output, FileFormat.FBX7700ASCII);
            Console.WriteLine("FBX export success with parent dummy: " + output);
            Console.ReadKey();
        }

        static Mesh CreateMeshFromObjWithRotation()
        {
            Mesh mesh = new Mesh();

            Vector4[] originalVerts = new Vector4[]
            {
                new Vector4(0, -0.565932, -0.378950,1),
                new Vector4(-0.217003, -0.565932, -0.378950,1),
                new Vector4(-0.153444, -0.665467, -0.495731,1),
                new Vector4(-0.153444, -0.466396, -0.262169,1),
                new Vector4(0, -0.425168, -0.213796,1),
                new Vector4(0.153444, -0.466396, -0.262168,1),
                new Vector4(0.217003, -0.565932, -0.378950,1),
                new Vector4(0.153444, -0.665467, -0.495731,1),
                new Vector4(0, -0.706696, -0.544103,1)
            };

            foreach (var v in originalVerts)
            {
                // Z-Up → Y-Up + X 軸旋轉 -90°
                double x = v.x;
                double y = v.z;
                double z = -v.y;
                mesh.ControlPoints.Add(new Vector4(x, z, -y, 1));
            }

            // 三角形面
            int[][] faces = new int[][]
            {
                new[]{0,1,2},
                new[]{0,3,1},
                new[]{0,4,3},
                new[]{0,5,4},
                new[]{0,6,5},
                new[]{0,7,6},
                new[]{0,8,7},
                new[]{0,2,8},
            };

            foreach (var f in faces)
                mesh.CreatePolygon(f);

            // UV 坐標
            Vector4[] vt = new Vector4[]
            {
                new Vector4(0.652203, 0.529742,0,1),
                new Vector4(0.566265, 0.678179,0,1),
                new Vector4(0.652203, 0.678179,0,1)
            };

            int[][] vtIndex = new int[][]
            {
                new[]{0,1,2},
                new[]{0,2,1},
                new[]{0,1,2},
                new[]{0,2,1},
                new[]{0,1,2},
                new[]{0,2,1},
                new[]{0,1,2},
                new[]{0,2,1},
            };

            var uv = mesh.CreateElementUV(
                TextureMapping.Diffuse,
                MappingMode.PolygonVertex,
                ReferenceMode.IndexToDirect
            );

            int uvCursor = 0;
            for (int i = 0; i < faces.Length; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    uv.Data.Add(vt[vtIndex[i][j]]);
                    uv.Indices.Add(uvCursor++);
                }
            }

            return mesh;
        }
    }
}
