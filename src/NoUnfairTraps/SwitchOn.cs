using System;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoUnfairTrapsMod
{
    /// <summary>A switched-off turret, landmine or spike trap can be switched back on two ways (her answer, Q38: "Both"):
    /// hold E at it, or type its code at the terminal. Both go through the game's own toggle, which every player
    /// hears and sees. Runs on every player who has the mod; a player without it can still use the terminal code
    /// (the game then switches the trap on when the code's cooldown ends, a few seconds later).
    /// The hold-E switch is added from TrapBlocker's Turret/Landmine/SpikeRoofTrap.Start postfixes (one patch each).</summary>
    [HarmonyPatch]
    internal static class SwitchOn
    {
        internal const string Prompt = "Switch on : [E]";
        const float HoldSeconds = 1f;
        const float CheckEverySeconds = 0.25f;           // how often a switch looks at its trap's state
        const float DefaultBoxSize = 0.8f, MaxBoxSize = 2.5f;
        const float MaxSpikePartSize = 6f;               // bigger meshes on a spike trap aren't the plate or the spikes
        static readonly Vector3 TurretBoxSize = new Vector3(1.3f, 1.6f, 1.3f);
        // the game's InteractTrigger expects these events to exist; made in code, they start out null
        static readonly string[] TriggerEvents = { "onInteract", "onInteractEarly", "onStopInteract", "onCancelAnimation", "onInteractEarlyOtherClients" };

        /// <summary>The game's on/off state of a trap object, or null if it has none we know.</summary>
        internal static bool? IsOn(GameObject go)
        {
            if (go == null) return null;
            var t = go.GetComponentInChildren<Turret>(true); if (t != null) return t.turretActive;
            var m = go.GetComponentInChildren<Landmine>(true); if (m != null) return m.hasExploded ? (bool?)null : m.mineActivated;
            var s = go.GetComponentInChildren<SpikeRoofTrap>(true); if (s != null) return s.trapActive;
            return null;
        }

        /// <summary>Switches a trap on or off through the game's toggle (synced). True if it changed.</summary>
        internal static bool SetOn(GameObject go, bool on)
        {
            var now = IsOn(go);
            if (now == null || now.Value == on) return false;
            var t = go.GetComponentInChildren<Turret>(true); if (t != null) { t.ToggleTurretEnabled(on); return true; }
            var m = go.GetComponentInChildren<Landmine>(true); if (m != null) { m.ToggleMine(on); return true; }
            var s = go.GetComponentInChildren<SpikeRoofTrap>(true); if (s != null) { s.ToggleSpikesEnabled(on); return true; }
            return false;
        }

        static GameObject Root(Component c) => c.GetComponentInParent<NetworkObject>()?.gameObject ?? c.gameObject;

        // ---- hold E ----

        internal static void Add(GameObject trap)
        {
            try
            {
                if (trap == null || !Plugin.On || Switch.For(trap) != null) return;
                // not a child of the trap: a landmine reacts to anything entering colliders on it
                var go = new GameObject("NoUnfairTraps.SwitchOn");
                go.layer = LayerMask.NameToLayer("InteractableObject");
                go.tag = "InteractTrigger";
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.enabled = false;
                var it = go.AddComponent<InteractTrigger>();
                it.hoverTip = Prompt; it.holdTip = Prompt; it.disabledHoverTip = "";
                it.holdInteraction = true; it.timeToHold = HoldSeconds; it.interactCooldown = false;
                it.oneHandedItemAllowed = true; it.twoHandedItemAllowed = true; it.interactable = false;
                it.holdingInteractEvent = it.holdingInteractEvent ?? new InteractEventFloat();
                foreach (var f in TriggerEvents)
                    if (Traverse.Create(it).Field(f).GetValue() == null) Traverse.Create(it).Field(f).SetValue(new InteractEvent());
                var sw = go.AddComponent<Switch>();
                sw.trap = trap; sw.box = box; sw.trigger = it;
                it.onInteract.AddListener(sw.Use);
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't add the switch-on prompt to a trap ({trap?.name}): {e.Message}"); }
        }

        internal class Switch : MonoBehaviour
        {
            internal static readonly List<Switch> All = new List<Switch>();
            internal GameObject trap;
            internal BoxCollider box;
            internal InteractTrigger trigger;
            float next;
            bool placed;

            internal static Switch For(GameObject trap) { All.RemoveAll(s => s == null); return All.FirstOrDefault(s => s.trap == trap); }

            void Awake() => All.Add(this);
            void OnDestroy() => All.Remove(this);

            internal void Use(PlayerControllerB who)
            {
                if (trap != null && SetOn(trap, true))
                    Plugin.Log.LogInfo($"{who?.playerUsername ?? "Someone"} switched a trap back on ({trap.name}).");
            }

            void Update()
            {
                if (Time.time < next) return;
                next = Time.time + CheckEverySeconds;
                if (trap == null) { Destroy(gameObject); return; }
                if (!placed) Place();
                bool off = Plugin.On && trap.activeInHierarchy && IsOn(trap) == false;
                box.enabled = off;
                trigger.interactable = off;
                if (trigger.hoverIcon == null) trigger.hoverIcon = trigger.disabledHoverIcon = Icon();
            }

            /// <summary>A box at the trap itself: the turret's head, the mine, the spike trap's plate and spikes (meshes only,
            /// at most 2.5 m across, so it never covers items lying nearby).</summary>
            void Place()
            {
                placed = true;
                Component part = (Component)trap.GetComponentInChildren<Turret>(true) ?? (Component)trap.GetComponentInChildren<Landmine>(true) ?? trap.GetComponentInChildren<SpikeRoofTrap>(true);
                Vector3 at = part != null ? part.transform.position : trap.transform.position;
                var b = new Bounds(at, Vector3.one * DefaultBoxSize);
                if (part is SpikeRoofTrap)
                {
                    foreach (var r in trap.GetComponentsInChildren<MeshRenderer>()) { if (r.enabled && r.bounds.size.magnitude < MaxSpikePartSize) b.Encapsulate(r.bounds); }
                }
                else if (part is Turret) b.size = TurretBoxSize;
                var size = Vector3.Min(b.size, Vector3.one * MaxBoxSize);
                transform.position = b.center;
                transform.rotation = Quaternion.identity;
                box.size = size;
            }

            static Sprite icon;
            static Sprite Icon()
            {
                if (icon != null) return icon;
                var t = Object.FindObjectsOfType<InteractTrigger>().FirstOrDefault(x => x != null && x.hoverIcon != null && x.GetComponent<Switch>() == null);
                return icon = t != null ? t.hoverIcon : null;
            }
        }

        // ---- the terminal code ----

        /// <summary>A trap that's off while its code isn't cooling down was switched off by this mod: the code switches it
        /// back on at once (the game would only switch it off again, then on after the cooldown).</summary>
        [HarmonyPatch(typeof(TerminalAccessibleObject), nameof(TerminalAccessibleObject.CallFunctionFromTerminal)), HarmonyPrefix]
        static bool FromTerminal(TerminalAccessibleObject __instance)
        {
            try
            {
                if (!Plugin.On || __instance.isBigDoor || __instance.inCooldown) return true;
                var trap = Root(__instance);
                if (IsOn(trap) != false) return true;
                SetOn(trap, true);
                Plugin.Log.LogInfo($"Switched a trap back on from the terminal ({trap.name}).");
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't switch a trap on from the terminal: " + e.Message); return true; }
        }
    }
}
