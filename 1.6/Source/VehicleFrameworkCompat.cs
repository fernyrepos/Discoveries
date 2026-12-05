using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;
namespace Discoveries
{
    public static class VehicleFrameworkCompat
    {
        private static bool resolved;
        private static System.Type vehicleDefType;
        private static MethodInfo drawVehicleDef;
        private static FieldInfo patternDataField;

        private static void Resolve()
        {
            if (resolved) return;
            resolved = true;
            vehicleDefType = AccessTools.TypeByName("Vehicles.VehicleDef");
            var guiType = AccessTools.TypeByName("Vehicles.Rendering.VehicleGui");
            var vehiclePawnType = AccessTools.TypeByName("Vehicles.VehiclePawn");
            if (vehicleDefType == null || guiType == null)
            {
                return;
            }
            drawVehicleDef = AccessTools.Method(guiType, "DrawVehicleDefOnGUI");
            patternDataField = vehiclePawnType == null ? null : AccessTools.Field(vehiclePawnType, "patternData");
        }

        public static bool IsVehicleDef(Def def)
        {
            Resolve();
            return drawVehicleDef != null && def != null && vehicleDefType.IsInstanceOfType(def);
        }

        public static bool TryDraw(Rect rect, Def def, Thing context)
        {
            if (!IsVehicleDef(def)) return false;
            var pattern = context != null && patternDataField != null && patternDataField.DeclaringType.IsInstanceOfType(context) ? patternDataField.GetValue(context) : null;
            var args = new object[drawVehicleDef.GetParameters().Length];
            args[0] = rect;
            args[1] = def;
            if (pattern != null && args.Length > 2 && drawVehicleDef.GetParameters()[2].ParameterType.IsInstanceOfType(pattern))
            {
                args[2] = pattern;
            }
            try
            {
                drawVehicleDef.Invoke(null, args);
                return true;
            }
            catch (System.Exception ex)
            {
                Log.ErrorOnce("[Discoveries] Could not draw a Vehicle Framework icon: " + ex.GetBaseException().Message, 51423877);
                drawVehicleDef = null;
                return false;
            }
        }
    }
}
