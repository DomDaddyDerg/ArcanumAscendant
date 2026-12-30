# Arcanum Ascendant Architecture

## Purpose

Arcanum Ascendant extends Arcanum: Epic Voice Spells through
runtime Harmony patches without replacing the original mod's
assemblies.

The architecture is designed to support additional spells,
shared magical mechanics, and advanced construction while
preserving Arcanum's existing casting system.

## Compatibility Baseline

- Vintage Story 1.22.7
- Arcanum: Epic Voice Spells 0.29.3
- .NET 10
- Harmony runtime patching

Arcanum Ascendant requires the original Arcanum mod and its
dependencies.

ArcanumLib is not directly referenced by Ascendant. Integration
with its services may be considered where appropriate, but is
not required by the current architecture.

## Architectural Principles

- Preserve native spellcasting behavior.
- Keep gameplay effects server-authoritative.
- Separate spell definitions, execution, and presentation.
- Reuse common mechanics across spells.
- Keep spell-specific behavior within its feature directory.
- Validate native reflection bindings.
- Preserve existing permissions and casting requirements.
- Avoid replacing or modifying third-party assemblies.
- Retain failed cleanup operations for retry where possible.

## Project Organization

    ArcanumAscendant/
        Features/
            Construction/
            Spellcraft/
            SpellFramework/
                Parameters/
                Registration/
                Targeting/
                Travel/
                Visuals/
            Utility/
                Ignition/
        Infrastructure/
            Lifecycle/
            Reflection/
        assets/
    ArcanumAscendant.Tests/

### Infrastructure

Infrastructure contains reusable technical components that
are independent of individual spells.

#### Reflection

NativeReflection centralizes the resolution and validation of
native types, methods, fields, and properties.

Bindings validate expected member types, return types,
parameter types, and static or instance membership.

Native bindings must be checked against the supported Arcanum
assembly when introducing new integrations.

#### Lifecycle

PatchOwners tracks patch ownership using reference identity.

CleanupScope manages cleanup actions in reverse registration
order. Failed actions are retained for retry, while successful
actions are not repeated.

CleanupScope rejects new actions after disposal begins.

These components support shared client and server patch
ownership and initialization rollback.

## Spell Framework

The spell framework provides common infrastructure for
introducing custom spells into Arcanum.

### Spell Registration

SpellMetadata defines:

- Spell identifier.
- Effect identifier.
- Definition name.
- Recognition rules.

SpellMetadataCatalog contains the canonical metadata for
registered Ascendant spells.

SpellRegistration associates metadata with a server effect
handler factory and optional traveling visual registration.

SpellRegistrations contains the runtime spell registrations.

The metadata and runtime registration catalogs must remain
consistent in membership, order, and metadata identity.

Registration validates identifiers, duplicate definitions,
effect identifiers, visual event names, and factory availability.

### Spell Definitions

Custom spell definitions are embedded JSON resources.

SpellDefinitionLoader loads and validates these definitions
using Arcanum's native spell representation.

SpellCatalogExtender appends custom definitions to the native
spell catalog while preserving existing spell order.

Spell identifiers and effect identifiers must match their
registered metadata.

Custom identifiers use the ascendant_ prefix.

Existing registration order should be preserved to avoid
unnecessary changes to spell catalog slots.

Client and server installations must use compatible catalogs.

### Spell Execution

SpellFrameworkPatches integrates custom effect dispatch into
Arcanum's native spell execution pipeline.

SpellEffectRegistry maintains registered server effect handlers.

SpellEffectDispatcher identifies custom effects and constructs
their execution context.

SpellExecutionContext provides the native server, casting
player, spell identifier, effect identifier, catalog slot,
session identifier, power, and maximum range.

Custom effect handlers implement ISpellEffectHandler.

Unrecognized custom effects must not fall through into
unsupported native execution.

Native spells continue through their existing execution path.

## Targeting and Traveling Effects

### Block Targeting

BlockSpellTargeting provides shared block-targeting operations:

- Caster aim calculation.
- Block ray tracing.
- Target position and hit position resolution.
- Range validation.
- Loaded chunk validation.
- Travel destination calculation.

SpellTravelValidator provides shared validation of:

- Caster availability.
- Target availability.
- Dimension restrictions.
- Travel distance.
- Obstruction checks.

Spell-specific target readiness and permission-sensitive
interactions remain the responsibility of the spell handler
and its native adapter.

### Traveling Block Spells

ITravelingBlockSpell defines the spell-specific behavior
required by the shared traveling execution pipeline.

Implementations provide:

- Spell name.
- Maximum range.
- Travel speed.
- Visual messaging.
- Target validity.
- Target readiness.
- Collision behavior.
- Effect application.
- Post-application behavior.

TravelingBlockSpellExecutor coordinates targeting, validation,
travel initialization, arrival validation, effect application,
and visual notifications.

The server revalidates the caster, target, and travel path
during flight.

The gameplay effect is applied only after successful arrival
and final validation.

### Traveling Effect Controller

TravelingEffectController manages active server-side traveling
effects through a registered game tick listener.

It supports:

- Bounded active effect counts.
- Travel progression.
- Arrival callbacks.
- Cancellation callbacks.
- Caster and target revalidation through supplied callbacks.
- Cleanup of outstanding effects.
- Retry of failed tick-listener removal.

The current controller supports up to 128 active effects and
uses a 50-millisecond tick interval.

Gameplay effect application remains server-authoritative.

## Visual Framework

Traveling spell presentation is separated from gameplay
effect execution.

### Visual Messaging

ITravelingSpellVisuals defines the shared visual notification
interface.

NativeTravelingSpellVisualAdapter sends notifications using
Arcanum's native server messaging infrastructure.

TravelingSpellVisualEvents defines four event identifiers:

- Launch.
- Arrival.
- Cancellation.
- Failure.

TravelingSpellVisualMessage represents decoded visual data.

TravelingSpellVisualMessageDecoder translates native messages
into the shared representation.

### Visual Routing

TravelingSpellVisualPatches intercepts registered custom
visual messages.

TravelingSpellVisualRouter routes messages to the appropriate
spell renderer and client-specific animation controller.

TravelingSpellVisualDispatcher translates visual event types
into animation controller operations.

Each traveling spell registers its own visual event names
and renderer factory.

### Animation Management

TravelingSpellAnimationController manages active client-side
spell animations.

Its responsibilities include:

- Flight identity tracking.
- Duplicate flight prevention.
- Animation lifetime management.
- Flight validation.
- Arrival and cancellation handling.
- Dead animation pruning.
- Cleanup of tracked animations.

TravelingSpellAnimationSettings defines configurable internal
animation limits.

TravelingSpellAnimationFrame provides position, velocity,
elapsed time, duration, and progress to spell renderers.

NativeAnimationAdapter integrates with Arcanum's native
animation stage and actor system.

### Spell Renderers

ITravelingSpellRenderer defines the presentation interface
for traveling spells.

Renderers provide:

- Launch preparation.
- Native stage access.
- Per-flight rendering.
- Arrival rendering.
- Cancellation rendering.
- Failure rendering.

Renderers must not apply server-side gameplay effects.

NativeFlameRenderer provides reusable access to native flame,
ember, ribbon, and dissipation effects.

IgnitionSpellRenderer defines Ignition's specific visual
appearance using these native rendering operations.

Future elemental renderers may introduce additional native
visual adapters without changing the traveling execution
pipeline.

## Speech Recognition

SpellRecognitionRules defines recognition anchors for
individual custom spells.

AscendantVerseRecognition uses registered spell metadata to
validate custom saved-verse recognition.

Unknown Ascendant spell identifiers are rejected by the
recognition guard.

Native spell recognition remains outside this custom
metadata guard.

NumericSpeech provides reusable numerical tokenization,
phrase matching, and measurement extraction.

IntegerSpellParameter provides reusable integer parameter
parsing and range validation.

Construction-specific recognition remains within the
construction and spellcraft features.

These systems preserve supported numerical parameters
without introducing a separate spellcasting language.

## Magical Construction

Construction remains integrated with Arcanum's native
Free Magic system.

Construction functionality includes:

- Explicit fortress radius.
- Explicit fortress height.
- Explicit wall thickness.
- Automatic dimension scaling.
- Geometry validation.
- Construction block budgets.
- Geometry-based mana requirements.

FortressDimensionResolver resolves and validates requested
dimensions.

FortressConstructionPlanner produces the approved construction
plan.

ConstructionManaCalculator calculates the required mana cost
from the planned geometry and configured balance settings.

ConstructionExecutionContext carries construction approval
through the native execution pipeline.

FortressConstructionParameters provides a shared representation
of native construction parameters.

ConstructionPatches coordinates native construction planning,
payment, and execution.

Construction must not proceed without matching approval.

The native mana and debt casting systems remain responsible
for payment behavior.

## Implementing a New Spell

Use the Ignition feature as the reference implementation
for additional traveling utility spells.

### Step 1: Define Spell Behavior

Determine:

- Element and rank.
- Mana cost.
- Incantation and recognition anchors.
- Target type.
- Maximum range.
- Travel speed, where applicable.
- Gameplay effect.
- Permission and readiness requirements.
- Failure behavior.
- Visual appearance.

### Step 2: Create the Feature Directory

Place spell-specific implementation files in the appropriate
feature directory.

For example:

    Features/Utility/ExampleSpell/

Keep reusable infrastructure in SpellFramework or
Infrastructure only when genuinely shared.

### Step 3: Create Spell Metadata

Define stable spell and effect identifiers, the definition
name, and recognition rules.

Add the canonical metadata to SpellMetadataCatalog.

### Step 4: Create the Spell Definition

Add an embedded JSON definition following the existing
spell definition format.

Ensure its identifiers match the registered metadata.

Preserve native spellcasting and progression requirements.

### Step 5: Implement the Effect Handler

Implement ISpellEffectHandler.

For a traveling block spell, also implement
ITravelingBlockSpell and delegate common execution to
TravelingBlockSpellExecutor.

Keep target-specific interactions and native integrations
inside the spell feature.

Validate native methods before relying on them.

### Step 6: Implement Visuals

For traveling spells, define unique visual event identifiers.

Implement ITravelingSpellRenderer.

Reuse existing animation management and visual messaging.

Introduce element-specific rendering adapters only where
required.

### Step 7: Register the Spell

Create a SpellRegistration using the canonical metadata,
server handler factory, and optional visual registration.

Add it to SpellRegistrations in the same order as its
metadata entry.

### Step 8: Validate the Implementation

Add automated tests for game-independent behavior.

Verify native bindings against the supported assembly.

Perform a consolidated build and test run.

Conduct focused runtime qualification of:

- Spell recognition.
- Spell registration.
- Mana and casting behavior.
- Valid targets.
- Invalid targets.
- Permission-sensitive interactions.
- Obstructions and interrupted travel.
- Visual feedback.
- World lifecycle behavior.
- Relevant existing spell regressions.

Do not assume that a native interaction is safe or reversible
without inspecting its implementation.

## Lifecycle and Cleanup

ArcanumAscendantModSystem coordinates initialization and
cleanup of the feature subsystems.

Shared patches track their owners so that releasing one
owner does not prematurely remove patches required by
another.

Cleanup actions are registered before initialization
operations where appropriate to support rollback.

Server effect registration is released before outstanding
traveling effects are disposed.

Visual cleanup retains failed controller and animation
cleanup operations for retry where possible.

Failed framework cleanup owners are tracked independently.

New initialization is blocked where unresolved cleanup
would make reinitialization unsafe.

Cleanup retry does not guarantee recovery from every native
API failure. The game may not retry failed disposal calls.

## Development Workflow

From the repository root:

    dotnet build .\ArcanumAscendant\ArcanumAscendant.csproj

    dotnet test .\ArcanumAscendant.Tests\ArcanumAscendant.Tests.csproj --no-restore

Group related changes into functional development batches.

Build and test at meaningful integration milestones rather
than after every individual source edit.

Use focused runtime qualification when changes affect
native integrations or gameplay behavior.

Preserve the original Arcanum assemblies.

Do not publish a release solely because an internal
architecture milestone has been completed.

## Milestone 139 Qualification

The reusable architecture refactor was qualified against
Vintage Story 1.22.7 and Arcanum 0.29.3.

Results:

- Main project build succeeded.
- All 589 automated tests passed.
- No automated tests failed or were skipped.
- Native animation, flame rendering, and ignition reflection
  signatures were inspected and matched.
- Client and server initialization succeeded.
- All 99 native spell catalog entries were preserved.
- Ignition was appended at slot 99 on both sides.
- Both catalogs contained 100 spells.
- Server effect registration succeeded.
- Ignition gameplay and visual feedback passed.
- Invalid-target dissipation passed.
- Explicit fortress dimensions passed.
- World exit, reentry, and subsequent Ignition passed.
- No Ascendant errors appeared in the supplied final logs.

The automated test count increased from 485 to 589.

These results qualify the tested development build and
normal single-player integration paths. They do not
constitute a new published release.

## Known Architectural Limitations

- Dedicated multiplayer qualification remains pending.
- Client/server catalog compatibility negotiation is not
  implemented.
- Native callback threading assumptions have not been
  independently qualified.
- Exceptional Harmony and native rendering cleanup failures
  have not been comprehensively fault-injected.
- Cleanup retry is limited to resources that remain tracked.
- Localized incantations require additional live testing.
- Native speech recognition may omit or misinterpret words.
- Compatibility with newer dependency versions is unverified.
- Automated tests do not simulate the complete game runtime.

## Next Development Milestone

Milestone 140 introduces Extinguish as the next elemental
utility spell.

It should reuse the shared framework while independently
validating native extinguishing behavior, permissions,
target readiness, and visual presentation.