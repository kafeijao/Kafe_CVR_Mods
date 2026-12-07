using ABI_RC.Systems.Movement;
using HarmonyLib;
using MelonLoader;

namespace Kafe.JustRun;

public class JustRun : MelonMod
{
    [HarmonyPatch]
    internal class HarmonyPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BetterBetterCharacterController), nameof(BetterBetterCharacterController.GetMaxSpeed))]
        public static void Before_BetterBetterCharacterController_GetMaxSpeed(BetterBetterCharacterController __instance)
        {
            try
            {
                __instance.useCrouchProneSpeedModifiers = false;
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error during the patched function {nameof(Before_BetterBetterCharacterController_GetMaxSpeed)}", e);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BetterBetterCharacterController), nameof(BetterBetterCharacterController.CanCrouch))]
        public static void After_BetterBetterCharacterController_CanCrouch(BetterBetterCharacterController __instance, ref bool __result)
        {
            try
            {
                __result = !__instance.IsFlying() && !__instance.IsSwimming() && !__instance.IsSitting() && !__instance.UseZeroGravityControls && !__instance.IsControllingCameraDrone;
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error during the patched function {nameof(After_BetterBetterCharacterController_CanCrouch)}", e);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BetterBetterCharacterController), nameof(BetterBetterCharacterController.CanProne))]
        public static void After_BetterBetterCharacterController_CanProne(BetterBetterCharacterController __instance, ref bool __result)
        {
            try
            {
                __result = !__instance.IsFlying() && !__instance.IsSwimming() && !__instance.IsSitting() && !__instance.UseZeroGravityControls && !__instance.IsControllingCameraDrone;
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error during the patched function {nameof(After_BetterBetterCharacterController_CanProne)}", e);
            }
        }
    }
}
