# Changelog

All notable changes to Arcanum Ascendant will be documented in this file.

## [Unreleased]

### Utility Magic

- Implemented Extinguish as an elementary water utility spell.
- Added traveling water visuals, droplets, and arrival feedback.
- Added native extinguishing interactions for supported hearths.
- Added English, Russian, and Ukrainian spell definitions.
- Integrated Extinguish into the shared spell registration catalog.
- In-game qualification remains pending.

### Development Infrastructure

- Introduced ArcanumAscendant.Core for game-independent logic.
- Replaced manually linked C# test sources with project references.
- Introduced catalog-driven metadata and recognition tests.
- Added automated validation of registered spell JSON definitions.
- Consolidated 27 test source files into 13 functional files.
- Organized tests into Construction, Infrastructure, Spellcraft,
  and SpellFramework directories.
- Organized linked spell resources under Resources/Spells.
- Added Validate.ps1 for consolidated build and test validation.
- Added configurable Cake release output directories.
- Included the shared Core assembly in release packages.
- Passed Release compilation and 643 automated test cases.
- Passed isolated ZIP packaging qualification.
- Verified that both existing local release archives remained unchanged.
- Passed final post-organization Release validation:
  643 tests passed, with no failures or skips.
- Reviewed consolidated regression scenarios against
  the original construction tests.
- Packaged runtime loading and Extinguish gameplay
  qualification remain pending.

### Architecture

- Centralized native reflection resolution and signature validation.
- Introduced reusable block targeting and travel validation.
- Introduced a shared traveling block spell execution pipeline.
- Generalized traveling spell visual messaging and decoding.
- Introduced shared visual routing and animation management.
- Separated spell metadata, recognition rules, runtime registration,
  effect handlers, and visual renderers.
- Added metadata and runtime registration consistency validation.
- Introduced reusable numerical speech and integer parameter handling.
- Consolidated native fortress parameter extraction.
- Refactored Ignition to use the shared spell framework.
- Removed superseded Ignition-specific infrastructure.

### Reliability

- Added reference-based patch ownership tracking.
- Added initialization rollback and ordered cleanup management.
- Added retryable cleanup actions.
- Improved server traveling effect lifecycle management.
- Improved animation ownership and dead-flight pruning.
- Retained failed visual cleanup operations for retry where possible.
- Tracked failed framework cleanup owners independently.
- Added safeguards against initialization with unresolved cleanup.

### Documentation

- Added an architecture and spell development guide.
- Documented shared framework responsibilities and extension points.
- Documented native compatibility and lifecycle requirements.
- Documented remaining architectural limitations.

### Validation

- Added 104 automated tests.
- All 589 automated tests passed.
- Verified native animation, rendering, and ignition signatures.
- Verified matching client and server spell catalogs.
- Preserved all 99 native spells and Ignition's existing catalog slot.
- Passed five focused runtime qualification checks covering
  initialization, Ignition, failure feedback, fortress construction,
  and world exit and reentry.
- No Ascendant errors appeared in the supplied final qualification logs.

### Known Limitations

- Dedicated multiplayer qualification remains pending.
- Client/server catalog compatibility negotiation remains unimplemented.
- Native callback threading assumptions remain unqualified.
- Exceptional native cleanup recovery has not been comprehensively
  fault-injected.

### Development

- Completed milestone 139: reusable spell framework architecture.
- Prepared the framework for milestone 140: Extinguish.
- Milestone 139 introduced no new spell or public release.

## [0.2.0-pre.1] - 2026-12-29

The Awakening of Utility Magic.

Introduces the first elemental utility spell and establishes the extensible spellcasting framework for future Arcanum Ascendant expansions.

### Added

- Extensible spell registration and execution framework for Arcanum Ascendant.
- Custom spell definitions integrated into Arcanum's existing spell catalog and grimoire.
- Ignition, the first elemental utility spell.
- Targeted magical ignition of supported torches, firepits, forges, and other compatible hearths.
- Traveling flame effects with animated flame ribbons and embers.
- Server-side target, range, readiness, and obstruction validation.
- Native ignition interactions and sound effects.
- Visual dissipation feedback for unsuccessful or interrupted ignition attempts.
- Traveling spell lifecycle management and cancellation handling.

### Fixed

- Prevented unrelated partial Ignition incantation matches from interfering with native Free Magic construction spells.
- Preserved existing construction parameter recognition during custom spell recognition.

### Balance

- Ignition has a base mana cost of 10.
- Maximum ignition range is 8 blocks.
- Traveling flame speed is 2 blocks per second.
- Ignition does not damage entities or ignite arbitrary combustible blocks.
- Failed ignition attempts remain subject to Arcanum's native mana consumption mechanics.

### Validation

- All 485 automated tests passed.
- Live qualification covered ignition targets, range restrictions, indoor casting, obstructions, interrupted flights, visual feedback, and native fortress construction regression.

### Known Limitations

- Dedicated multiplayer server qualification remains pending.
- Client and server spell catalog compatibility negotiation is not yet implemented.
- Russian and Ukrainian incantations require live qualification.
- Extended multiplayer visual lifecycle testing remains pending.
- Additional automated coverage of the traveling spell framework is planned.


## [0.1.0-pre.1] - 2026-12-28

First public beta release.

### Added

- Expanded fortress construction radius.
- Configurable automatic fortress radius scaling.
- Spoken fortress radius parameters.
- Spoken fortress height parameters.
- Spoken fortress wall thickness parameters.
- Server-side construction configuration.
- Configurable maximum construction dimensions.
- Configurable construction block budget.
- Geometry-based construction mana requirements.
- Construction approval and execution validation.
- Numerical speech normalization.
- Construction parameter recognition and validation.
- Protection against automatic speech corrections that alter construction measurements.
- Construction parameter protection during saved incantation recognition.
- Automated tests covering construction geometry, configuration, mana calculation, and parameter recognition.

### Compatibility

- Vintage Story 1.22.7.
- Arcanum: Epic Voice Spells 0.29.3.
- Preserves native fortress entrances and battlements.
- Integrates with Arcanum's existing mana and debt casting mechanics.
- Extends the original mod through runtime Harmony patches without replacing its assemblies.

### Known Limitations

- Native speech recognition may occasionally omit or misinterpret words.
- Not all natural-language numerical expressions are supported.
- Exact mana deduction behavior requires further verification.
- Dedicated server compatibility is pending qualification.
- Compatibility with other Arcanum expansions is unverified.
- Compatibility with newer game and dependency versions is unverified.

### License

- Original Arcanum Ascendant code and documentation are licensed under the MIT License.