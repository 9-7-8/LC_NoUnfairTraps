using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace NoUnfairTrapsMod
{
    /// <summary>Game test (Debug builds only; the Release build leaves this folder out). Runs only with --nut-test, next to
    /// Modpack Builder's smoke test (which hosts and lands). Without Company R&amp;D it sets Turrets and Landmines to SpawnOff
    /// and SpikeRoofTraps to SpawnOff (Landmines Hide), then once landed checks every turret and mine is off with a switch-on prompt, no spike
    /// trap is left, and that E (the prompt's action) and the terminal code each switch one back on. With Company R&amp;D it
    /// keeps the default (CompanyRnD, not researched): traps work as in the game and each trap is a research project.
    /// Lines start "NUT FACT" / "NUT PASS|FAIL".</summary>
    internal static class SelfTest
    {
        static bool crd, defaults;

        internal static void Start()
        {
            if (!Environment.GetCommandLineArgs().Contains("--nut-test")) return;
            crd = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(Traps.CrdGuid);
            // --nut-defaults (5hp): keep every Mode at its default (CompanyRnD) without Company R&D: 0.3's behaviour is expected
            defaults = !crd && Environment.GetCommandLineArgs().Contains("--nut-defaults");
            if (!crd && !defaults)
            {
                Plugin.Cfg.Bind("Trap: " + Traps.Turrets, "Mode", TrapMode.CompanyRnD).Value = TrapMode.SpawnOff;
                Plugin.Cfg.Bind("Trap: " + Traps.Landmines, "Mode", TrapMode.CompanyRnD).Value = TrapMode.Hide;
                Plugin.Cfg.Bind("Trap: " + Traps.Spikes, "Mode", TrapMode.CompanyRnD).Value = TrapMode.SpawnOff;
            }
            var go = new GameObject("NoUnfairTrapsSelfTest") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
            Plugin.Log.LogInfo($"NUT game test armed ({(crd ? "with" : "without")} Company R&D{(defaults ? ", default settings" : "")})");
        }

        static int facts, fails;
        static void Fact(string key, object value) { facts++; Plugin.Log.LogInfo($"NUT FACT {key} = {value}"); }
        static void Check(string key, bool ok, string detail)
        {
            if (!ok) fails++;
            Plugin.Log.LogInfo($"NUT {(ok ? "PASS" : "FAIL")} {key}: {detail}");
        }

        class Runner : MonoBehaviour
        {
            void Start() => StartCoroutine(Run());

            IEnumerator Run()
            {
                while (true)
                {
                    var sor = StartOfRound.Instance;
                    if (sor != null && GameNetworkManager.Instance?.localPlayerController != null && sor.shipHasLanded && !sor.inShipPhase) break;
                    yield return new WaitForSeconds(1f);
                }
                yield return new WaitForSeconds(5f);
                IEnumerator body = null;
                try { body = crd ? WithCrd() : Body(); }
                catch (Exception e) { Check("setup", false, e.ToString()); }
                if (body != null)
                    while (true)
                    {
                        bool more;
                        try { more = body.MoveNext(); }
                        catch (Exception e) { Check("run", false, e.ToString()); break; }
                        if (!more) break;
                        yield return body.Current;
                    }
                Plugin.Log.LogInfo($"NUT RESULT {(fails == 0 ? "PASSED" : "FAILED")}: {fails} failed checks, {facts} facts");
            }

            static GameObject Root(Component c) => c.GetComponentInParent<Unity.Netcode.NetworkObject>()?.gameObject ?? c.gameObject;

            IEnumerator Body()
            {
                Fact("moon", RoundManager.Instance.currentLevel?.PlanetName);
                var turrets = FindObjectsOfType<Turret>();
                var mines = FindObjectsOfType<Landmine>().Where(m => !m.hasExploded).ToArray();
                var spikes = FindObjectsOfType<SpikeRoofTrap>();
                bool host = Unity.Netcode.NetworkManager.Singleton.IsServer;
                Fact("is_host", host);
                if (!host) yield return new WaitForSeconds(12f);   // the host test switches up to 3 traps on first
                if (host && spikes.Length == 0 && turrets.Length > 0)
                {
                    // none rolled: spawn one the way another mod would (mid-round), next to a turret
                    var prefab = StartOfRound.Instance.levels.SelectMany(l => l.indoorMapHazards ?? new IndoorMapHazard[0])
                        .Select(h => h?.hazardType?.prefabToSpawn).FirstOrDefault(x => x != null && x.GetComponentInChildren<SpikeRoofTrap>(true) != null);
                    if (prefab != null)
                    {
                        var made = Instantiate(prefab, turrets[0].transform.position + turrets[0].transform.right * 3f, Quaternion.identity, RoundManager.Instance.mapPropsContainer.transform);
                        made.GetComponent<Unity.Netcode.NetworkObject>().Spawn(destroyWithScene: true);
                        Fact("spike_spawned", "one spike trap spawned mid-round by the test");
                        yield return new WaitForSeconds(3.5f);
                        spikes = FindObjectsOfType<SpikeRoofTrap>();
                    }
                }
                Fact("traps", $"{turrets.Length} turrets, {mines.Length} landmines, {spikes.Length} spike traps");
                Check("some_traps", turrets.Length + spikes.Length > 0, "the moon has turrets or spike traps to check");
                int allowedOn = host ? 0 : 3;
                // Titan sometimes rolls no turrets (041 run 1): then there's nothing to check, and spike traps carry the test (some_traps)
                if (turrets.Length == 0) Fact("turrets_off", "no turrets this landing: not checked");
                else Check("turrets_off", turrets.Count(t => t.turretActive) <= allowedOn, $"{turrets.Count(t => !t.turretActive)} of {turrets.Length} turrets off");
                if (defaults)
                {
                    Check("mines_as_in_game", mines.All(m => m.mineActivated), $"{mines.Count(m => m.mineActivated)} of {mines.Length} landmines on (CompanyRnD without Company R&D: as in the game)");
                    Check("modes_default", Traps.Mode(Traps.Turrets) == TrapMode.SpawnOff && Traps.Mode(Traps.Spikes) == TrapMode.CompanyRnD && Traps.Mode(Traps.Landmines) == TrapMode.CompanyRnD, "turrets on their default SpawnOff; spike traps and landmines on theirs, CompanyRnD");
                    Check("one_warning", Traps.WarnedNoCrd, "the log says once that Company R&D isn't installed");
                }
                else Check("mines_hidden", mines.Length == 0, $"{mines.Length} landmines (Hide)");
                Check("spikes_off", host ? spikes.Length > 0 && spikes.All(x => !x.trapActive) : spikes.Count(x => x.trapActive) <= allowedOn, $"{spikes.Count(x => !x.trapActive)} of {spikes.Length} spike traps off");
                yield return new WaitForSeconds(0.6f);
                var all = turrets.Select(t => Root(t)).Concat(spikes.Select(x => Root(x))).ToList();
                foreach (var g in new[] { all.FirstOrDefault(), spikes.Length > 0 ? Root(spikes[0]) : null }.Where(g => g != null)) { var b = SwitchOn.Switch.For(g); Fact("prompt_box_" + g.name, b == null ? "none" : $"{b.box.size} at {b.transform.position - g.transform.position}"); }
                var offNow = all.Where(g => SwitchOn.IsOn(g) == false).ToList();
                int prompts = offNow.Count(g => { var s = SwitchOn.Switch.For(g); return s != null && s.box.enabled && s.trigger.interactable && s.trigger.hoverTip == SwitchOn.Prompt; });
                Check("prompts", prompts == offNow.Count && offNow.Count > 0, $"{prompts} of {offNow.Count} switched-off traps show \"{SwitchOn.Prompt}\"");
                var sw = SwitchOn.Switch.For(offNow.FirstOrDefault());
                Fact("prompt_box", sw == null ? "none" : $"{sw.box.size} at {sw.transform.position - sw.trap.transform.position}");

                // hold E: the trigger's action
                if (sw != null)
                {
                    sw.trigger.onInteract.Invoke(GameNetworkManager.Instance.localPlayerController);
                    yield return new WaitForSeconds(0.6f);
                    Check("hold_e_on", SwitchOn.IsOn(sw.trap) == true && !sw.box.enabled, $"after E: on {SwitchOn.IsOn(sw.trap)}, prompt {(sw.box.enabled ? "still there" : "gone")}");
                }
                // the terminal code
                var other = offNow.Skip(1).FirstOrDefault(g => SwitchOn.IsOn(g) == false && g.GetComponentInChildren<TerminalAccessibleObject>() != null);
                if (other != null)
                {
                    other.GetComponentInChildren<TerminalAccessibleObject>().CallFunctionFromTerminal();
                    yield return new WaitForSeconds(0.6f);
                    Check("terminal_on", SwitchOn.IsOn(other) == true, $"after its code: on {SwitchOn.IsOn(other)} ({other.name})");
                }
                else Fact("terminal_on", "no second trap with a code to try");
                // vanilla still works on a trap that's on: its code switches it off for the cooldown
                var on = all.FirstOrDefault(g => SwitchOn.IsOn(g) == true && g.GetComponentInChildren<TerminalAccessibleObject>() != null);
                if (on != null)
                {
                    on.GetComponentInChildren<TerminalAccessibleObject>().CallFunctionFromTerminal();
                    yield return new WaitForSeconds(0.6f);
                    Check("terminal_vanilla", SwitchOn.IsOn(on) == false, $"a trap that's on still goes off with its code: on {SwitchOn.IsOn(on)}");
                }
            }

            IEnumerator WithCrd()
            {
                Fact("moon", RoundManager.Instance.currentLevel?.PlanetName);
                var turrets = FindObjectsOfType<Turret>();
                var mines = FindObjectsOfType<Landmine>().Where(m => !m.hasExploded).ToArray();
                Fact("traps", $"{turrets.Length} turrets, {mines.Length} landmines, {FindObjectsOfType<SpikeRoofTrap>().Length} spike traps");
                Check("not_researched_on", turrets.All(t => t.turretActive) && mines.All(m => m.mineActivated), "CompanyRnD, not researched: every trap as in the game");
                var get = AccessTools.Method(AccessTools.TypeByName("CompanyRnD.Catalog"), "Get");
                var ids = new[] { Traps.Turrets, Traps.Landmines, Traps.Spikes, Traps.Valves }.Select(Traps.ResearchId).ToList();
                int found = ids.Count(id => get?.Invoke(null, new object[] { id }) != null);
                Check("research_projects", found == ids.Count, $"{found} of {ids.Count} trap research projects in Company R&D ({string.Join(", ", ids)})");
                yield break;
            }
        }
    }
}
