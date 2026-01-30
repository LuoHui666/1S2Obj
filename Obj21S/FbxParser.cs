using Aspose.ThreeD;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Formats;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;

namespace Obj21S
{
    public static class FbxParser
    {
        public static List<ObjModel> LoadFbxModels(string fbxPath)
        {
            License license = new License();
            license.SetLicense("Aspose._3D.lic");

            var scenes = new Scene();
            var opt = new FbxLoadOptions() { KeepBuiltinGlobalSettings = true };
            scenes.Open(fbxPath, opt);
            MaterialDemo(scenes);

            foreach (Property property in scenes.RootNode.AssetInfo.Properties)
            {
                Console.WriteLine(property);
            }

            foreach (var scene in scenes.RootNode.ChildNodes)
            {
                Console.WriteLine(scene.ToString());
            }

            return null;
        }
        public static void Write(Scene scene)
        {
            // ExStart:Save3DMeshesInCustomBinaryFormat

            /*
            * 3D format demonstration is simple
            * 
            * struct File {
            *   MeshBlock blocks[];
            * };
            *
            * struct Vertex {
            *   float x;
            *   float y;
            *   float z;
            * };
            * 
            * struct Triangle {
            *   int a;
            *   int b;
            *   int c;
            * };
            * 
            * struct MeshBlock {
            *   int numControlPoints;
            *   int numTriangles;
            *   Vertex vertices[numControlPoints];
            *   Triangle faces[numTriangles];
            * };
            */

            // open file for writing in binary mode
            using (var writer = new BinaryWriter(new FileStream(@"C:\Users\Administrator\Desktop\1\test.1s", FileMode.Open)))
            {
                // visit each descent nodes
                scene.RootNode.Accept(delegate (Node node)
                {
                    foreach (Entity entity in node.Entities)
                    {
                        // only convert meshes, lights/camera and other stuff will be ignored
                        if (!(entity is IMeshConvertible))
                            continue;
                        Mesh m = ((IMeshConvertible)entity).ToMesh();
                        var controlPoints = m.ControlPoints;
                        // triangulate the mesh, so triFaces will only store triangle indices
                        int[][] triFaces = PolygonModifier.Triangulate(controlPoints, m.Polygons);
                        // gets the global transform matrix
                        Matrix4 transform = node.GlobalTransform.TransformMatrix;

                        // write number of control points and triangle indices
                        writer.Write(controlPoints.Count);
                        writer.Write(triFaces.Length);
                        // write control points
                        for (int i = 0; i < controlPoints.Count; i++)
                        {
                            // calculate the control points in world space and save them to file
                            var cp = transform * controlPoints[i];
                            writer.Write((float)cp.X);
                            writer.Write((float)cp.Y);
                            writer.Write((float)cp.Z);
                        }
                        // write triangle indices
                        for (int i = 0; i < triFaces.Length; i++)
                        {
                            writer.Write(triFaces[i][0]);
                            writer.Write(triFaces[i][1]);
                            writer.Write(triFaces[i][2]);
                        }
                    }
                    return true;
                });
            }
            // ExEnd:Save3DMeshesInCustomBinaryFormat
        }
        public static void MaterialDemo(Scene scene)
        {
            var mat = (LambertMaterial)scene.RootNode.ChildNodes[0].Material;
            Console.WriteLine("Material {0}'s information:", mat.Name);
            Console.WriteLine("\tDiffuse color = {0}", mat.DiffuseColor);
            Console.WriteLine("\tAmbient color = {0}", mat.AmbientColor);
            Console.WriteLine("\tEmissive color = {0}", mat.EmissiveColor);
            Console.WriteLine("\tTransparency = {0}", mat.Transparency);
            Console.WriteLine("\tTransparent color = {0}", mat.TransparentColor);
            Console.WriteLine("\tCustom prop `MyProp` = {0}", mat.GetProperty("MyProp"));
            Console.WriteLine();
            //dump textures
            var tex = (Texture)mat.GetTexture(Material.MapDiffuse);
            Console.WriteLine("Texture {0}'s information:", tex.Name);
            Console.WriteLine("File name = {0}", tex.FileName);
            Console.WriteLine("Custom prop `TexProp` = {0}", tex.GetProperty("TexProp"));
            if (tex.Content != null)
                File.WriteAllBytes("texture.png", tex.Content);
        }
    }
}
