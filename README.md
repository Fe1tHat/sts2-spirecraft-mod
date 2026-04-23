# FeltHat Spirecraft (STS2 Mod)

A Slay the Spire 2 mod that adds a Minecraft-inspired enchantment system, enchanted books, and a custom backpack UI.

## Features

- Enchantment Table flow: pick a card first, then choose from random enchant offers with lapis costs.
- Anvil flow: consume an enchanted book to forge an enchant onto a card.
- Grindstone flow: remove enchantments from an enchanted card.
- Enchanted Book rewards from elite combats.
- Custom special event node: encounter a Spirecraft event to obtain key tools (Enchantment Table / Anvil / Grindstone).
- Backpack system with slots for books and utility tools.
- Custom UI theme support.

## Requirements

- Slay the Spire 2
- Godot 4.5.1
- .NET 9.0

## Assets / Localization

This mod loads its modded resources from `Assets/`:

- `Assets/Images/` UI, enchantment icons, powers, events, etc.
- `Assets/Audio/` SFX (enchant / forge / disenchant complete, etc.)
- `Assets/Localization/<lang>/<table>.json` localization tables (example: `Assets/Localization/zhs/powers.json`)

## Project Structure

- `Scripts/` mod logic (domain, use-cases, UI presenters, patches)
- `Assets/` mod resources (images/audio/localization)
- `libs/` external dependencies (game DLLs, etc.)
