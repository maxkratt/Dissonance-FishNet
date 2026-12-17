using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEngine;

namespace Dissonance.Integrations.FishNet.Installer
{
    /// <summary>
    /// Adds the <c>DISSONANCE_FISHNET</c> scripting define while Dissonance and FishNet are both in the project, and removes it when either is not.
    /// </summary>
    /// <remarks>
    /// Both are imported into <c>Assets</c>, where a <c>versionDefines</c> entry cannot detect them, so this looks for their <c>DissonanceVoip</c> and <c>FishNet.Runtime</c> assemblies on every domain reload.
    /// The define is set on every installed build target.
    /// This assembly has no define constraint and no references, so it loads even when the rest of the integration is not compiled.
    /// </remarks>
    [InitializeOnLoad]
    public static class FishNetDissonanceDefineInstaller
    {
        /// <summary>
        /// The scripting define the package's assemblies are constrained on.
        /// </summary>
        public const string DefineSymbol = "DISSONANCE_FISHNET";

        /// <summary>
        /// The name of the assembly Dissonance compiles its runtime into.
        /// </summary>
        private const string DissonanceAssemblyName = "DissonanceVoip";
        /// <summary>
        /// The name of the assembly FishNet compiles its runtime into.
        /// </summary>
        private const string FishNetAssemblyName = "FishNet.Runtime";

        /// <summary>
        /// Updates the define when the editor loads or reloads, except on entering play mode.
        /// </summary>
        static FishNetDissonanceDefineInstaller()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Synchronize();
        }

        /// <summary>
        /// Adds or removes the define on every installed build target, and logs once when any of them changed.
        /// </summary>
        private static void Synchronize()
        {
            bool isInstalled = IsInstalled();
            uint changedTargetCount = 0;

            foreach (NamedBuildTarget namedBuildTarget in GetInstalledBuildTargets())
            {
                if (TrySetDefine(namedBuildTarget, isInstalled))
                    changedTargetCount++;
            }

            if (changedTargetCount == 0)
                return;

            if (isInstalled)
                Debug.Log($"[{nameof(FishNetDissonanceDefineInstaller)}] Dissonance and FishNet were found, so [{DefineSymbol}] was added to [{changedTargetCount}] build targets.");
            else
                Debug.Log($"[{nameof(FishNetDissonanceDefineInstaller)}] Dissonance or FishNet was not found, so [{DefineSymbol}] was removed from [{changedTargetCount}] build targets.");
        }

        /// <summary>
        /// Returns whether the project contains the Dissonance and FishNet runtime assemblies.
        /// </summary>
        /// <returns>True when the <c>DissonanceVoip</c> and <c>FishNet.Runtime</c> assemblies are both among the editor's assemblies.</returns>
        private static bool IsInstalled()
        {
            bool isDissonanceFound = false;
            bool isFishNetFound = false;

            foreach (Assembly assembly in CompilationPipeline.GetAssemblies())
            {
                isDissonanceFound |= assembly.name == DissonanceAssemblyName;
                isFishNetFound |= assembly.name == FishNetAssemblyName;
            }

            return isDissonanceFound && isFishNetFound;
        }

        /// <summary>
        /// Lists the build targets whose platform support is installed in this editor.
        /// </summary>
        /// <returns>The named build target of every installed platform, without repeats.</returns>
        private static HashSet<NamedBuildTarget> GetInstalledBuildTargets()
        {
            HashSet<NamedBuildTarget> namedBuildTargets = new();

            /* Several members of the enum share a value, so an obsolete alias can only be recognised by its field.
             * Unity warns when an obsolete target is used. */
            foreach (System.Reflection.FieldInfo field in typeof(BuildTarget).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (Attribute.IsDefined(field, typeof(ObsoleteAttribute)))
                    continue;

                BuildTarget buildTarget = (BuildTarget)field.GetValue(null);
                BuildTargetGroup buildTargetGroup = BuildPipeline.GetBuildTargetGroup(buildTarget);

                if (buildTargetGroup is BuildTargetGroup.Unknown || !BuildPipeline.IsBuildTargetSupported(buildTargetGroup, buildTarget))
                    continue;

                namedBuildTargets.Add(NamedBuildTarget.FromBuildTargetGroup(buildTargetGroup));
            }

            if (namedBuildTargets.Contains(NamedBuildTarget.Standalone))
                namedBuildTargets.Add(NamedBuildTarget.Server);

            return namedBuildTargets;
        }

        /// <summary>
        /// Adds the define to one build target or removes it.
        /// </summary>
        /// <param name="namedBuildTarget">The build target to change.</param>
        /// <param name="isDefineWanted">True to add the define, false to remove it.</param>
        /// <returns>True when the list was changed.</returns>
        private static bool TrySetDefine(NamedBuildTarget namedBuildTarget, bool isDefineWanted)
        {
            List<string> defines = new(PlayerSettings.GetScriptingDefineSymbols(namedBuildTarget).Split(';', StringSplitOptions.RemoveEmptyEntries));

            if (defines.Contains(DefineSymbol) == isDefineWanted)
                return false;

            if (isDefineWanted)
                defines.Add(DefineSymbol);
            else
                defines.Remove(DefineSymbol);

            PlayerSettings.SetScriptingDefineSymbols(namedBuildTarget, string.Join(";", defines));

            return true;
        }
    }
}
