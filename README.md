# Arcanum Ascendant

_Shape the world through the power of your voice._

Arcanum Ascendant is an unofficial expansion for **Arcanum: Epic Voice Spells**, designed to extend its existing magic system with greater spellcasting flexibility, advanced magical construction, elemental utility spells, and expanded customization.

The project builds upon Arcanum's existing mechanics while preserving its core gameplay, progression, and magical identity.

## Release Status

**Version:** 0.2.0-pre.1 — Public Beta

**Release:** The Awakening of Utility Magic

Arcanum Ascendant is under active development. Features, balance, configuration options, and compatibility may change between releases.

## Requirements

|Dependency|Version|
|---|---|
|Vintage Story|1.22.7|
|Arcanum: Epic Voice Spells|0.29.3|

Arcanum Ascendant is an expansion, not a standalone magic mod. The original Arcanum mod must be installed separately, along with its required dependencies.

## Features

### Advanced Magical Construction

- Expanded fortress construction radius.

- Configurable automatic fortress scaling.

- Voice-controlled fortress radius.

- Voice-controlled fortress height.

- Voice-controlled wall thickness.

- Preservation of fortress entrances and battlements.

- Hollow fortress interiors.

- Compatibility with saved incantations.


### Construction Balance

- Configurable maximum construction dimensions.

- Geometry-based mana requirements.

- Configurable construction block limits.

- Integration with Arcanum's existing mana and debt casting mechanics.

- Validation of construction parameters before execution.


### Speech Recognition Improvements

- Normalization of numerical speech input.

- Protection against automatic corrections that alter construction measurements.

- Rejection of recognized incomplete or unsupported construction parameters.

- Protection of construction parameters during saved incantation recognition.


### Utility Magic

#### Ignition

An elementary fire spell that sends a small magical flame toward a targeted hearth.

|Property|Value|
|---|---|
|Element|Fire|
|Rank|Elementary|
|Base Mana Cost|10|
|Maximum Range|8 blocks|
|Flame Travel Speed|2 blocks per second|

**Incantation:**

> Sleeping embers, heed my call. Awaken with the breath of flame. Ignition!

Ignition supports compatible unlit torches, prepared firepits, and fueled forges.

The flame travels toward the selected target and performs the ignition interaction upon arrival. Invalid targets, obstructed paths, and interrupted flights prevent successful ignition.

The spell uses Arcanum's existing casting requirements, mana mechanics, and native ignition interactions. It does not function as an offensive projectile or unrestricted fire-starting spell.

Ignition is available through both the grimoire and Free Magic.

### Extensible Spell Framework

Arcanum Ascendant now includes an internal framework for introducing additional spells through Arcanum's existing spellcasting system.

The framework provides:

- Custom spell definitions and catalog integration.
- Custom spell effect registration and execution.
- Server-authoritative traveling spell effects.
- Target and obstruction validation.
- Integration with native magical visual effects.
- Spell lifecycle and cancellation management.

This framework provides the foundation for future utility and environmental magic.

Dedicated multiplayer qualification and localized incantation testing remain pending.


## Example Incantation

> Primordial earth, ancient stone beneath my feet, heed my call. With indomitable strength and the weight of the mountain, build a small castle upon me. Five paces outward. Eight paces high. Three paces thick. Let it rise with unshakable power. So be it!

This incantation requests a fortress with:

- Radius: 5 blocks

- Height parameter: 8 blocks

- Wall thickness: 3 blocks


Construction remains subject to server configuration, available mana, and Arcanum's existing spellcasting requirements.

Explicit dimensions are optional. Omitting them allows automatic construction dimensions to be selected.

## Server Configuration

The server configuration file is generated in the game's `ModConfig` directory:

`arcanumascendant-server.json`

### Default Configuration

|Setting|Default|Description|
|---|---|---|
|Enabled|true|Enables the construction expansion.|
|MaxFortressRadius|32|Maximum permitted fortress radius.|
|MaxFortressHeight|32|Maximum permitted fortress height parameter.|
|MaxFortressWallThickness|5|Maximum permitted wall thickness.|
|FortressRadiusMultiplier|1.5|Automatic fortress radius scaling multiplier.|
|MaxConstructionBlocks|6000|Maximum planned blocks per construction.|
|BaseConstructionMana|30.0|Base mana cost for construction.|
|ManaPerConstructionBlock|0.5|Additional mana cost per planned block.|

### Supported Explicit Dimensions

|Dimension|Supported Range|
|---|---|
|Radius|3–64|
|Height|3–64|
|Wall thickness|1–16|

Server configuration may impose lower limits. Wall thickness must also remain smaller than the fortress radius.

Construction mana requirements are calculated using the planned number of blocks. The expansion preserves the original spell cost when it exceeds the configured construction cost.

## Installation

1. Install the supported version of Vintage Story.

2. Install Arcanum: Epic Voice Spells and its required dependencies.

3. Download Arcanum Ascendant from the release page.

4. Place the Arcanum Ascendant ZIP file in your game's `Mods` directory.

5. Launch the game.


For multiplayer installations, Arcanum Ascendant is intended to be installed on both the server and connecting clients.

## Known Beta Limitations

- Native speech recognition may occasionally omit or misinterpret spoken words.

- Not all natural-language numerical expressions are supported.

- Exact mana deduction behavior requires further verification.

- Dedicated server compatibility is pending qualification.

- Compatibility with other mods that modify Arcanum's spellcasting internals is not guaranteed.

- Compatibility with newer versions of Arcanum or Vintage Story has not been established.


Back up important worlds before installing or updating beta versions.

## Development Direction

Arcanum Ascendant is expanding beyond magical construction into
practical utility and environmental magic.

The published public beta introduces Ignition and the initial
extensible spell framework.

Unreleased development has since expanded that framework with
shared targeting, traveling spell execution, visual routing,
animation management, spell metadata, numerical parameter
handling, and lifecycle infrastructure.

Extinguish has been implemented in unreleased development.
It introduces a traveling water effect intended to extinguish
supported burning torches, firepits, and forges.

Its automated validation and release packaging have passed.
In-game qualification remains pending.

Unreleased development also introduces a shared Core library,
catalog-driven spell tests, organized test categories, and a
consolidated development validation command.

Future development may include:

- Additional fire and extinguishing spells.
- Water conjuration and manipulation.
- Magical temperature regulation.
- Customizable magical lighting.
- Environmental and ritual magic.
- Expanded spell customization.
- Further improvements to magical construction.

Planned features are subject to change and are not included in
published releases unless explicitly documented.

### Developer Documentation

See [Architecture and Spell Development](docs/ARCHITECTURE.md)
for the internal architecture, spell implementation workflow,
native integration requirements, lifecycle management, and
development qualification results.



## Reporting Issues

Please report bugs through the [GitHub issue tracker](https://github.com/DomDaddyDerg/ArcanumAscendant/issues).

When reporting an issue, please include:

- Vintage Story version.

- Arcanum version.

- Arcanum Ascendant version.

- Relevant installed mods.

- Steps to reproduce the issue.

- The spoken incantation, if applicable.

- Relevant client or server logs.


Please remove personal or sensitive information from logs before submitting them.

## Credits and Attribution

**Arcanum Ascendant** is developed by DomDaddyDerg.

**Arcanum: Epic Voice Spells** belongs to its respective creators. This project is an independent, unofficial expansion and is not affiliated with or endorsed by the original developers.

Arcanum Ascendant uses runtime patches to extend existing functionality and is designed to operate alongside the original mod without replacing its assemblies.

The original Arcanum mod must be obtained separately from its official distribution page.

## License

Arcanum Ascendant's original code and documentation are licensed under the MIT License.

See [LICENSE](LICENSE) for details.

This license does not extend to Vintage Story, Arcanum: Epic Voice Spells, or other third-party code and assets.