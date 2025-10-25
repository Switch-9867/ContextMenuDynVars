using Elements.Assets;
using Elements.Core;
using FrooxEngine;
using FrooxEngine.ProtoFlux;
using HarmonyLib;
using ResoniteHotReloadLib;
using ResoniteModLoader;
using System.Diagnostics.CodeAnalysis;
using ProtoFlux.Nodes.FrooxEngine;
using ProtoFlux.Runtimes.Execution.Nodes.Actions;

namespace ContextMenuDynVars
{
    public class ContextMenuDynVars : ResoniteMod
    {
        public override string Name => "ContextMenuDynVars";
        public override string Author => "Switch.lol";
        public override string Version => "1.0.0";

        [AutoRegisterConfigKey] private static ModConfigurationKey<bool> GLOBAL_ENABLE = new ModConfigurationKey<bool>("enabled", "Should ContextMenuDynVars be Enabled?", () => true);
        [AutoRegisterConfigKey] private static ModConfigurationKey<string> HOVEREDTEXTDV = new ModConfigurationKey<string>("Hovered Text", "The DynamicVariable<> for the Hovered Button Text", () => "World/switch.contextmenuhoveredtext");
        [AutoRegisterConfigKey] private static ModConfigurationKey<string> CTXMNUPRESSED = new ModConfigurationKey<string>("On Pressed", "The Label for the Dynamic Impulse that is triggered on menu pressed", () => "com.switchhd.contextmenupressedimpulse");
        [AutoRegisterConfigKey] private static ModConfigurationKey<string> CTXMNUCHANGED = new ModConfigurationKey<string>("On Change", "The Label for the Dynamic Impulse that is triggered on menu hover change", () => "com.switchhd.contextmenuitemchangedimpulse");

        private static Harmony HarmonyInstance;

        private static ModConfiguration _config;
        private static string HoveredTextDv => _config.GetValue(HOVEREDTEXTDV);
        private static string ContextMenuPressedImpulseLabel => _config.GetValue(CTXMNUPRESSED);
        private static string ContextMenuChangedImpulseLabel => _config.GetValue(CTXMNUCHANGED);
        private static readonly string HoveredTextSlotName = "Injected - ContextMenuHoveredDynVar";

        //private static DynamicImpulseHelper DynamicImpulseHelperInstance;

        public override void OnEngineInit()
        {
            HotReloader.RegisterForHotReload(this);
            Setup();
        }

        private void Setup()
        {
            _config = GetConfiguration();
            _config!.Save(true);

            //DynamicImpulseHelperInstance = new DynamicImpulseHelper();

            HarmonyInstance = new Harmony("com.switchhd.ContextMenuDynVars");
            HarmonyInstance.PatchAll();
        }

        [HarmonyPatch(typeof(ContextMenu))]
        private class ContextMenuPatch
        {
            private static Slot _dynVarSlot;

            [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Used by Harmony")]
            [HarmonyPrefix, HarmonyPatch("ItemSelected")]
            private static void ItemSelectedPatch(ContextMenuItem item)
            {
                if (!_config.GetValue(GLOBAL_ENABLE) || !item.Slot.ActiveUser.IsLocalUser) return;

                _dynVarSlot = item.LocalUser.Root.Slot.FindChildOrAdd(HoveredTextSlotName, false);
                if (_dynVarSlot == null) return;

                DynamicValueVariable<string> hoveredTextVar = _dynVarSlot.GetComponentOrAttach<DynamicValueVariable<string>>();
                hoveredTextVar.Persistent = false;
                hoveredTextVar.VariableName.Value = HoveredTextDv;
                hoveredTextVar.Value.Value = StripRTFTags(item.LabelText); //new StringRenderTree(item.LabelText, null, null, true).GetRawString();

                SendDynamicImpulse(ContextMenuChangedImpulseLabel, item.LocalUser.Root.Slot);
            }

            [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Used by Harmony")]
            [HarmonyPrefix, HarmonyPatch("ItemDeselected")]
            private static void ItemDeselectedPatch(ContextMenuItem item)
            {
                if (!_config.GetValue(GLOBAL_ENABLE) || !item.Slot.ActiveUser.IsLocalUser) return;

                _dynVarSlot = item.LocalUser.Root.Slot.FindChildOrAdd(HoveredTextSlotName, false);
                if (_dynVarSlot == null) return;

                DynamicValueVariable<string> hoveredTextVar = _dynVarSlot.GetComponentOrAttach<DynamicValueVariable<string>>();
                hoveredTextVar.Persistent = false;
                hoveredTextVar.VariableName.Value = HoveredTextDv;
                hoveredTextVar.Value.Value = "";

                SendDynamicImpulse(ContextMenuChangedImpulseLabel, item.Slot.ActiveUserRoot.Slot);
            }

            [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Used by Harmony")]
            [HarmonyPrefix, HarmonyPatch("ItemPressed")]
            private static void ItemPressedPatch(ContextMenuItem item)
            {
                if (!_config.GetValue(GLOBAL_ENABLE) || !item.Slot.ActiveUser.IsLocalUser) return;

                SendDynamicImpulse(ContextMenuPressedImpulseLabel, item.Slot.ActiveUserRoot.Slot);
            }

            static private void SendDynamicImpulse(string tag, Slot target, bool excludeDisabled = true)
            {
                if (!target.ActiveUser.IsLocalUser) return;
                if (string.IsNullOrWhiteSpace(tag)) return;

                //DynamicImpulseHelperInstance.TriggerDynamicImpulse(target, tag, excludeDisabled);
                //DynamicImpulseHelper.Singleton.TriggerDynamicImpulse(target, tag, excludeDisabled);
                ProtoFluxHelper.DynamicImpulseHandler.TriggerDynamicImpulse(target, tag, excludeDisabled, null);
            }

            static private string StripRTFTags(string str)
            {
                return new StringRenderTree(str).GetRawString();
            }


            // hot reload functions
            [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "ResoniteHotReloadLib")]

            static void BeforeHotReload()
            {
                HarmonyInstance.UnpatchAll();
            }

            [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "ResoniteHotReloadLib")]

            static void OnHotReload(ResoniteMod modInstance)
            {
                (modInstance as ContextMenuDynVars).Setup();
            }

        }

    }
}
