using ArcanumAscendant.Features.Spellcraft;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Vintagestory;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Construction;

public static partial class ConstructionPatches
{
    private static MethodInfo? payMethod;
    private static MethodInfo? gatheredMethod;
    private static MethodInfo? refuseMethod;
    private static FieldInfo? messageTextField;
    private static FieldInfo? releasePlayerField;
    private static FieldInfo? speechTalkField;
    private static FieldInfo? talkWordsField;

    private static void ApplyPaymentPatch(Type serverType)
    {
        Type stateType =
            AccessTools.Inner(serverType, "State")
            ?? throw new TypeLoadException(
                "Epic.Server.State");

        Type speechType =
            AccessTools.Inner(serverType, "Speech")
            ?? throw new TypeLoadException(
                "Epic.Server.Speech");

        speechTalkField =
            AccessTools.Field(speechType, "Talk")
            ?? throw new MissingFieldException(
                "Epic.Server.Speech.Talk");

        talkWordsField =
            AccessTools.Field(
                speechTalkField.FieldType,
                "said")
            ?? throw new MissingFieldException(
                "Epic.FreeTalk.said");

        if (!typeof(IEnumerable<string>).IsAssignableFrom(
            talkWordsField.FieldType))
        {
            throw new InvalidOperationException(
                "Unexpected FreeTalk speech storage type.");
        }

        MethodInfo releaseMethod =
            AccessTools.Method(
                serverType,
                "Release",
                new[] { stateType, speechType })
            ?? throw new MissingMethodException(
                "Epic.Server.Release(State, Speech)");

        payMethod =
            AccessTools.Method(
                serverType,
                "Pay",
                new[]
                {
            stateType,
            typeof(float),
            typeof(float),
            typeof(float?)
                })
            ?? throw new MissingMethodException(
                "Epic.Server.Pay");

        gatheredMethod =
            AccessTools.Method(
                serverType,
                "Gathered",
                new[]
                {
            stateType,
            typeof(int),
            typeof(Action)
                })
            ?? throw new MissingMethodException(
                "Epic.Server.Gathered");

        Type closureType =
            AccessTools.Inner(
                serverType,
                "<>c__DisplayClass398_0")
            ?? throw new TypeLoadException(
                "Release closure");

        refuseMethod =
            AccessTools.Method(
                closureType,
                "<Release>g__Refuse|5")
            ?? throw new MissingMethodException(
                "Release.Refuse");

        releasePlayerField =
            AccessTools.Field(closureType, "p")
            ?? throw new MissingFieldException(
                "Release.p");

        Type messageType =
            AccessTools.TypeByName("Epic.Message")
            ?? throw new TypeLoadException(
                "Epic.Message");

        messageTextField =
            AccessTools.Field(messageType, "Text")
            ?? throw new MissingFieldException(
                "Epic.Message.Text");

        harmony!.Patch(
            releaseMethod,
            transpiler: new HarmonyMethod(
                typeof(ConstructionPatches),
                nameof(ReleaseTranspiler)));

        serverApi?.Logger.Notification(
            "[Arcanum Ascendant] Construction payment patch applied.");
    }

    private static void RefuseConstruction(
        object closure,
        string reason)
    {
        Type messageType =
            messageTextField!.DeclaringType!;

        object message =
            Activator.CreateInstance(messageType, true)
            ?? throw new InvalidOperationException(
                "Could not create refusal message.");

        messageTextField.SetValue(message, reason);

        refuseMethod!.Invoke(
            closure,
            new[] { message });

        serverApi?.Logger.Notification(
            $"[Arcanum Ascendant] Construction refused: {reason}");
    }

    public static bool PrepareConstruction(
        IEnumerable weaves,
        object closure,
        object speech,
        ref float originalCost,
        out ConstructionExecutionContext? context)
    {
        context = null;

        try
        {
            var fortresses = weaves
                .Cast<object>()
                .Where(w =>
                    planGetter!.Invoke(w, null)
                        as string == "fort")
                .ToList();

            if (fortresses.Count == 0)
            {
                return true;
            }

            if (fortresses.Count != 1)
            {
                RefuseConstruction(
                    closure,
                    "Only one fortress may be constructed per cast.");

                return false;
            }

            object weave = fortresses[0];

            var player =
                releasePlayerField!.GetValue(closure)
                    as IServerPlayer
                ?? throw new InvalidOperationException(
                    "Could not identify casting player.");

            float level = Convert.ToSingle(
                levelGetter!.Invoke(weave, null));

            float size = Convert.ToSingle(
                sizeGetter!.Invoke(weave, null));

            string? requestedRadius =
                dialGetter!.Invoke(
                    weave,
                    new object[] { "ascendant_radius" })
                as string;

            string? requestedHeight =
                dialGetter!.Invoke(
                    weave,
                    new object[] { "ascendant_height" })
                as string;

            string? requestedThickness =
                dialGetter!.Invoke(
                    weave,
                    new object[] { "ascendant_thickness" })
                as string;
            object talk =
                speechTalkField!.GetValue(speech)
                ?? throw new InvalidOperationException(
                    "Could not retrieve casting speech.");

            var words =
                talkWordsField!.GetValue(talk)
                    as IEnumerable<string>
                ?? throw new InvalidOperationException(
                    "Could not retrieve assembled incantation.");

            string? integrityError =
                ConstructionParameterRecognition
                    .FindIncompleteParameter(words);

            if (integrityError != null)
            {
                RefuseConstruction(
                    closure,
                    integrityError);

                return false;
            }
            FortressConstructionPlan plan =
                FortressConstructionPlanner.Create(
                    level,
                    size,
                    requestedRadius,
                    originalCost,
                    config,
                    requestedHeight,
                    requestedThickness);

            if (!plan.Allowed)
            {
                RefuseConstruction(
                    closure,
                    plan.RejectionReason
                        ?? "Invalid fortress construction.");

                return false;
            }

            var approval =
                new FortressConstructionApproval(
                    player.PlayerUID,
                    level,
                    size,
                    requestedRadius,
                    plan,
                    requestedHeight,
                    requestedThickness);

            context = new ConstructionExecutionContext(
                new[] { approval });

            originalCost = (float)plan.RequiredManaCost;

            serverApi?.Logger.Notification(
                $"[Arcanum Ascendant] Construction prepared: " +
                $"Player={player.PlayerUID}, " +
                $"Requested radius={requestedRadius ?? "automatic"}, " +
                $"Requested height={requestedHeight ?? "automatic"}, " +
                $"Requested thickness={requestedThickness ?? "default"}, " +
                $"Radius={plan.Radius}, " +
                $"Height={plan.Height}, " +
                $"Thickness={plan.Thickness}, " +
                $"Blocks={plan.BlockCount}, " +
                $"Original mana={plan.OriginalManaCost:F2}, " +
                $"Required mana={plan.RequiredManaCost:F2}");

            return true;
        }
        catch (Exception ex)
        {
            context = null;

            serverApi?.Logger.Error(
                $"[Arcanum Ascendant] Construction preparation failed: {ex}");

            RefuseConstruction(
                closure,
                "Construction preparation failed.");

            return false;
        }
    }

    public static Action WrapConstructionAction(
        Action action,
        ConstructionExecutionContext? context)
    {
        if (context == null)
        {
            return action;
        }

        return () => context.Execute(action);
    }

    public static IEnumerable<CodeInstruction> ReleaseTranspiler(
        IEnumerable<CodeInstruction> instructions,
        ILGenerator generator,
        MethodBase original)
    {
        var codes = instructions.ToList();

        var locals =
            original.GetMethodBody()!.LocalVariables;

        if (locals.Count < 5
            || locals[4].LocalType != typeof(float)
            || !typeof(IEnumerable).IsAssignableFrom(
                locals[3].LocalType)
            || locals[0].LocalType.Name
                != "<>c__DisplayClass398_0")
        {
            throw new InvalidOperationException(
                "Unexpected Release local variable layout.");
        }

        var paymentMatches = Enumerable
            .Range(0, codes.Count)
            .Where(i => codes[i].Calls(payMethod!))
            .ToList();

        var gatherMatches = Enumerable
            .Range(0, codes.Count)
            .Where(i => codes[i].Calls(gatheredMethod!))
            .ToList();

        if (paymentMatches.Count != 1
            || gatherMatches.Count != 1)
        {
            throw new InvalidOperationException(
                "Unexpected Release payment or gathering layout.");
        }

        int paymentIndex = paymentMatches[0];
        int gatherIndex = gatherMatches[0];

        int preparationIndex = paymentIndex - 7;

        if (preparationIndex < 0
            || gatherIndex <= paymentIndex
            || codes[preparationIndex].opcode
                != OpCodes.Ldarg_0
            || codes[preparationIndex + 1].opcode
                != OpCodes.Ldloc_0
            || codes[preparationIndex + 2].opcode
                != OpCodes.Ldfld
            || codes[preparationIndex + 2].operand
                is not FieldInfo stateField
            || stateField.Name != "s"
            || !codes[preparationIndex + 3].LoadsConstant(1.0)
            || !codes[preparationIndex + 4].LoadsConstant(0.0)
            || codes[preparationIndex + 5].opcode
                != OpCodes.Ldloc_S
            || codes[preparationIndex + 6].opcode
                != OpCodes.Newobj)
        {
            throw new InvalidOperationException(
                "Unexpected Release payment argument sequence.");
        }

        LocalBuilder contextLocal =
            generator.DeclareLocal(
                typeof(ConstructionExecutionContext));

        MethodInfo prepareMethod =
            AccessTools.Method(
                typeof(ConstructionPatches),
                nameof(PrepareConstruction));

        MethodInfo wrapMethod =
            AccessTools.Method(
                typeof(ConstructionPatches),
                nameof(WrapConstructionAction));

        // Wrap the deferred Action before Gathered receives it.
        var loadContext = new CodeInstruction(
            OpCodes.Ldloc,
            contextLocal);

        loadContext.labels.AddRange(
            codes[gatherIndex].labels);

        loadContext.blocks.AddRange(
            codes[gatherIndex].blocks);

        codes[gatherIndex].labels.Clear();
        codes[gatherIndex].blocks.Clear();

        codes.InsertRange(
            gatherIndex,
            new[]
            {
                loadContext,
                new CodeInstruction(
                    OpCodes.Call,
                    wrapMethod)
            });

        // Prepare the construction before the original Pay call.
        Label continuePayment =
            generator.DefineLabel();

        var loadWeaves =
            new CodeInstruction(OpCodes.Ldloc_3);

        loadWeaves.labels.AddRange(
            codes[preparationIndex].labels);

        loadWeaves.blocks.AddRange(
            codes[preparationIndex].blocks);

        codes[preparationIndex].labels.Clear();
        codes[preparationIndex].blocks.Clear();

        codes[preparationIndex].labels.Add(
            continuePayment);

        codes.InsertRange(
            preparationIndex,
            new[]
            {
                loadWeaves,

                new CodeInstruction(
                    OpCodes.Ldloc_0),

                new CodeInstruction(
                    OpCodes.Ldarg_2),

                new CodeInstruction(
                    OpCodes.Ldloca_S,
                    (byte)4),

                new CodeInstruction(
                    OpCodes.Ldloca,
                    contextLocal),

                new CodeInstruction(
                    OpCodes.Call,
                    prepareMethod),

                new CodeInstruction(
                    OpCodes.Brtrue,
                    continuePayment),

                new CodeInstruction(
                    OpCodes.Ret)
            });

        ExpandShortBranches(codes);

        return codes;
    }
    private static void ExpandShortBranches(
    IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            instruction.opcode = instruction.opcode.Value switch
            {
                var v when v == OpCodes.Br_S.Value
                    => OpCodes.Br,

                var v when v == OpCodes.Brfalse_S.Value
                    => OpCodes.Brfalse,

                var v when v == OpCodes.Brtrue_S.Value
                    => OpCodes.Brtrue,

                var v when v == OpCodes.Beq_S.Value
                    => OpCodes.Beq,

                var v when v == OpCodes.Bne_Un_S.Value
                    => OpCodes.Bne_Un,

                var v when v == OpCodes.Bge_S.Value
                    => OpCodes.Bge,

                var v when v == OpCodes.Bge_Un_S.Value
                    => OpCodes.Bge_Un,

                var v when v == OpCodes.Bgt_S.Value
                    => OpCodes.Bgt,

                var v when v == OpCodes.Bgt_Un_S.Value
                    => OpCodes.Bgt_Un,

                var v when v == OpCodes.Ble_S.Value
                    => OpCodes.Ble,

                var v when v == OpCodes.Ble_Un_S.Value
                    => OpCodes.Ble_Un,

                var v when v == OpCodes.Blt_S.Value
                    => OpCodes.Blt,

                var v when v == OpCodes.Blt_Un_S.Value
                    => OpCodes.Blt_Un,

                var v when v == OpCodes.Leave_S.Value
                    => OpCodes.Leave,

                _ => instruction.opcode
            };
        }
    }
}