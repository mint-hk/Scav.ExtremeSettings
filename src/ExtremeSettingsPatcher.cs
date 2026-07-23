using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Scav.ExtremeSettings.Patcher
{
    /// <summary>
    /// BepInEx 5 preloader patcher. BepInEx discovers this exact static contract by reflection.
    /// The supplied AssemblyDefinition is rewritten in memory; the installed game DLL is never opened for writing.
    /// </summary>
    public static class ExtremeSettingsPatcher
    {
        private const string ConfigFileName = "Scav.ExtremeSettings.json";
        private static readonly ManualLogSource Log = Logger.CreateLogSource("Scav.ExtremeSettings.Patcher");

        public static IEnumerable<string> TargetDLLs => new[] { "Assembly-CSharp.dll" };

        public static void Patch(AssemblyDefinition assembly)
        {
            if (assembly == null)
            {
                Log.LogError("Patch failed: BepInEx supplied a null Assembly-CSharp definition; no IL was changed.");
                return;
            }

            try
            {
                PatchCore(assembly);
            }
            catch (Exception ex)
            {
                Log.LogError("Patch failed; Assembly-CSharp remains unchanged. " + ex.Message);
            }
        }

        private static void PatchCore(AssemblyDefinition assembly)
        {
            var path = Path.Combine(Paths.ConfigPath, ConfigFileName);
            PatchConfig config;
            try
            {
                if (!File.Exists(path))
                {
                    Directory.CreateDirectory(Paths.ConfigPath);
                    File.WriteAllText(path, PatchConfig.DefaultDocument, new System.Text.UTF8Encoding(false));
                    Log.LogInfo("Created default config: " + path);
                }
                config = PatchConfig.Load(path);
            }
            catch (Exception ex)
            {
                Log.LogError("Config rejected; Assembly-CSharp remains unchanged. " + ex.Message);
                return;
            }

            if (!config.Enabled)
            {
                Log.LogInfo("Disabled by config; Assembly-CSharp remains unchanged.");
                return;
            }

            var runSettings = assembly.MainModule.Types.FirstOrDefault(t => t.FullName == "RunSettings");
            var initializer = runSettings?.Methods.FirstOrDefault(m => m.IsConstructor && m.IsStatic && m.HasBody);
            if (initializer == null)
            {
                Log.LogError("Compatibility check failed: RunSettings..cctor was not found; no IL was changed.");
                return;
            }

            var definitions = FindFloatDefinitions(initializer);
            var changes = new List<StagedChange>();
            // Resolve and validate the complete document before changing any instruction.
            foreach (var range in config.Ranges.Values)
            {
                if (!definitions.TryGetValue(range.Key, out var definition))
                    throw new InvalidDataException("settings." + range.Key + ": no matching vanilla RunSettingFloat limits initializer was found.");
                range.VanillaMinimum = ReadFloat(definition.Minimum, range.Key);
                range.VanillaMaximum = ReadFloat(definition.Maximum, range.Key);
                if (float.IsNaN(range.VanillaMinimum) || float.IsInfinity(range.VanillaMinimum) ||
                    float.IsNaN(range.VanillaMaximum) || float.IsInfinity(range.VanillaMaximum) ||
                    range.VanillaMinimum > range.VanillaMaximum)
                    throw new InvalidDataException("settings." + range.Key + ": vanilla limits are invalid.");
                range.EffectiveMinimum = Math.Min(range.VanillaMinimum, range.RequestedMinimum);
                range.EffectiveMaximum = Math.Max(range.VanillaMaximum, range.RequestedMaximum);
                if (range.EffectiveMinimum > range.EffectiveMaximum)
                    throw new InvalidDataException("settings." + range.Key + ": effective limits are invalid.");
                changes.Add(new StagedChange(definition.Minimum, range.EffectiveMinimum,
                    definition.Maximum, range.EffectiveMaximum));
            }

            try
            {
                foreach (var change in changes)
                {
                    SetFloat(change.Minimum, change.EffectiveMinimum);
                    SetFloat(change.Maximum, change.EffectiveMaximum);
                }
            }
            catch
            {
                // Cecil instructions are mutable. Restore every staged instruction if an unexpected
                // mutation failure occurs, so this patch remains document-atomic.
                foreach (var change in changes) change.Rollback();
                throw;
            }

            foreach (var range in config.Ranges.Values)
            {
                Log.LogInfo(string.Format(CultureInfo.InvariantCulture,
                    "Patched '{0}' limits: vanilla [{1}, {2}], requested [{3}, {4}], effective [{5}, {6}].",
                    range.Key, range.VanillaMinimum, range.VanillaMaximum, range.RequestedMinimum,
                    range.RequestedMaximum, range.EffectiveMinimum, range.EffectiveMaximum));
            }

            Log.LogInfo("Patched " + config.Ranges.Count + " RunSettings definition(s) before game startup. Changes are memory-only.");
        }

        private static Dictionary<string, FloatDefinition> FindFloatDefinitions(MethodDefinition initializer)
        {
            var result = new Dictionary<string, FloatDefinition>(StringComparer.Ordinal);
            var instructions = initializer.Body.Instructions;
            for (var i = 0; i < instructions.Count; i++)
            {
                if (instructions[i].OpCode != OpCodes.Ldstr || !(instructions[i].Operand is string key)) continue;

                var floatCtor = FindNext(instructions, i + 1, 4, x => IsMethod(x, ".ctor", "RunSettingFloat"));
                if (floatCtor < 0) continue;

                var rangeCtor = FindNext(instructions, floatCtor + 1, 12, x => IsMethod(x, ".ctor", "RangeF"));
                if (rangeCtor < 2) continue;
                var storeLimits = FindNext(instructions, rangeCtor + 1, 3,
                    x => x.OpCode == OpCodes.Stfld && x.Operand is FieldReference f && f.Name == "limits" && f.DeclaringType.FullName == "RunSettingFloat");
                if (storeLimits < 0) continue;

                var minimum = instructions[rangeCtor - 2];
                var maximum = instructions[rangeCtor - 1];
                if (!IsFloatConstant(minimum) || !IsFloatConstant(maximum)) continue;
                if (result.ContainsKey(key))
                    throw new InvalidDataException("Compatibility check failed: duplicate RunSettingFloat limits initializer for '" + key + "'.");
                result.Add(key, new FloatDefinition(minimum, maximum));
            }
            return result;
        }

        private static int FindNext(Mono.Collections.Generic.Collection<Instruction> instructions, int start, int count, Func<Instruction, bool> predicate)
        {
            var end = Math.Min(instructions.Count, start + count);
            for (var i = start; i < end; i++) if (predicate(instructions[i])) return i;
            return -1;
        }

        private static bool IsMethod(Instruction instruction, string methodName, string declaringType)
        {
            return (instruction.OpCode == OpCodes.Newobj || instruction.OpCode == OpCodes.Call) &&
                   instruction.Operand is MethodReference method && method.Name == methodName &&
                   method.DeclaringType.FullName == declaringType;
        }

        private static bool IsFloatConstant(Instruction instruction) =>
            instruction.OpCode == OpCodes.Ldc_R4 || instruction.OpCode == OpCodes.Ldc_R8 ||
            instruction.OpCode.Code >= Code.Ldc_I4_M1 && instruction.OpCode.Code <= Code.Ldc_I4_8 ||
            instruction.OpCode == OpCodes.Ldc_I4 || instruction.OpCode == OpCodes.Ldc_I4_S;

        private static float ReadFloat(Instruction instruction, string key)
        {
            if (instruction.OpCode == OpCodes.Ldc_R4) return (float)instruction.Operand;
            if (instruction.OpCode == OpCodes.Ldc_R8) return (float)(double)instruction.Operand;
            if (instruction.OpCode == OpCodes.Ldc_I4) return (int)instruction.Operand;
            if (instruction.OpCode == OpCodes.Ldc_I4_S) return (sbyte)instruction.Operand;
            switch (instruction.OpCode.Code)
            {
                case Code.Ldc_I4_M1: return -1f;
                case Code.Ldc_I4_0: return 0f; case Code.Ldc_I4_1: return 1f; case Code.Ldc_I4_2: return 2f;
                case Code.Ldc_I4_3: return 3f; case Code.Ldc_I4_4: return 4f; case Code.Ldc_I4_5: return 5f;
                case Code.Ldc_I4_6: return 6f; case Code.Ldc_I4_7: return 7f; case Code.Ldc_I4_8: return 8f;
                default: throw new InvalidDataException("Unexpected limits IL for '" + key + "'.");
            }
        }

        private static void SetFloat(Instruction instruction, float value)
        {
            instruction.OpCode = OpCodes.Ldc_R4;
            instruction.Operand = value;
        }

        private sealed class FloatDefinition
        {
            public FloatDefinition(Instruction minimum, Instruction maximum) { Minimum = minimum; Maximum = maximum; }
            public Instruction Minimum { get; }
            public Instruction Maximum { get; }
        }

        private sealed class StagedChange
        {
            public StagedChange(Instruction minimum, float minimumValue, Instruction maximum, float maximumValue)
            {
                Minimum = minimum;
                EffectiveMinimum = minimumValue;
                Maximum = maximum;
                EffectiveMaximum = maximumValue;
                OriginalMinimumOpCode = minimum.OpCode;
                OriginalMinimumOperand = minimum.Operand;
                OriginalMaximumOpCode = maximum.OpCode;
                OriginalMaximumOperand = maximum.Operand;
            }

            public Instruction Minimum { get; }
            public float EffectiveMinimum { get; }
            public Instruction Maximum { get; }
            public float EffectiveMaximum { get; }
            private OpCode OriginalMinimumOpCode { get; }
            private object OriginalMinimumOperand { get; }
            private OpCode OriginalMaximumOpCode { get; }
            private object OriginalMaximumOperand { get; }

            public void Rollback()
            {
                Minimum.OpCode = OriginalMinimumOpCode;
                Minimum.Operand = OriginalMinimumOperand;
                Maximum.OpCode = OriginalMaximumOpCode;
                Maximum.Operand = OriginalMaximumOperand;
            }
        }
    }
}
