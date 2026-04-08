# FeltHat Spirecraft (STS2 Mod)

A Slay the Spire 2 mod that adds a Minecraft-inspired enchantment system, enchanted books, and a custom backpack UI.

## Features

- Enchantment Table flow: pick a card first, then choose from random enchant offers with lapis costs.
- Enchanted Book rewards from elite combats.
- Backpack system with slots for books and utility tools.
- Anvil flow: consume an enchanted book to forge an enchant onto a card.
- Grindstone flow: remove enchantments from an enchanted card.
- Custom UI theme support (9-slice panels, icons, hover styles).

## Requirements

- Slay the Spire 2
- Godot 4 (Mono / C#)
- .NET SDK (project currently builds with modern .NET SDK)

## Build

```bash
dotnet build FeltHat_Spirecraft.csproj -v minimal
```

## Project Structure

- `Scripts/` mod logic (enchantments, rewards, UI, patches)
- `images/` UI icons and theme textures
- `audio/` custom SFX assets
- `libs/` external dependencies

## Audio Asset Paths

Place custom completion SFX here:

- `audio/spirecraft/enchant_complete.ogg`
- `audio/spirecraft/forge_complete.ogg`
- `audio/spirecraft/disenchant_complete.ogg`

## UI Theme Asset Paths

Common hover frame (backpack / enchant lapis / anvil book):

- `images/ui/theme/backpack_hover/icon_tooltip_frame.png`

Optional fallback:

- `images/ui/theme/backpack_hover/panel_frame.png`

## Notes

- If an asset is missing, the mod falls back to default coded styles or skips optional playback gracefully.
- Keep text assets in UTF-8 to avoid mojibake/garbled characters.
