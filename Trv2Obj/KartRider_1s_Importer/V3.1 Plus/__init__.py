import bpy
from . import Operator

bl_info = {
    "name": "KartRider 1s Importer Plus",
    "author": "KartRey 唯一联系QQ:2327321972",
    "description": "支持车辆、人物、宠物、飞行宠物、地图、小屋和天空盒1S导入；已验证Blender 3.6、4.4与5.1",
    "blender": (3, 6, 0),
    "version": (3, 1, 0),
    "location": "",
    "warning": "",
    "category": "Import-Export"
}


# Only needed if you want to add into a dynamic menu
def menu_func_import(self, context):
    self.layout.operator(Operator.Import1s.bl_idname, text="Kartrider (.1s)")

def menu_func_export(self, context):
    self.layout.operator(Operator.ExportKTM.bl_idname, text="Kartrider (.ktm)")

def register():
    bpy.utils.register_class(Operator.Import1s)
    bpy.utils.register_class(Operator.ExportKTM)
    bpy.types.TOPBAR_MT_file_import.append(menu_func_import)
    bpy.types.TOPBAR_MT_file_export.append(menu_func_export)


def unregister():
    bpy.utils.unregister_class(Operator.Import1s)
    bpy.utils.unregister_class(Operator.ExportKTM)
    bpy.types.TOPBAR_MT_file_import.remove(menu_func_import)
    bpy.types.TOPBAR_MT_file_export.remove(menu_func_export)
