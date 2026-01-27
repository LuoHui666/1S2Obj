using Aspose.ThreeD;
using Aspose.ThreeD.Formats;
using System;
using System.Collections.Generic;

namespace Obj21S
{
    public static class FbxParser
    {
        public static List<ObjModel> LoadFbxModels(string fbxPath)
        {
            var scenes = new Scene();
            scenes.Open(fbxPath);
            foreach (var scene in scenes.RootNode.ChildNodes)
            {
                Console.WriteLine(scene.ToString());
            }

            return null;
        }
        private static void FBXLoadOptions()
        {
            //ExStart: FBXLoadOptions
            string dataDir = "";
            //This will output all properties defined in GlobalSettings in FBX file.
            Scene scene = new Scene();
            var opt = new FbxLoadOptions() { KeepBuiltinGlobalSettings = true };
            scene.Open(dataDir + "test.FBX", opt);
            foreach (Property property in scene.RootNode.AssetInfo.Properties)
            {
                Console.WriteLine(property);
            }
            //ExEnd: FBXLoadOptions
        }
    }
}
