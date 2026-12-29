# Changelog

All notable changes to Arcanum Ascendant will be documented in this file.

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