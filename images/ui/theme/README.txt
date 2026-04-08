Spirecraft UI Theme Asset Slots

Put your custom assets in this folder tree:

- fonts/ui_main.ttf
  Main UI font used by backpack and enchant overlay labels/buttons.

- panels/panel_frame.png
  9-slice panel frame texture for panel backgrounds.

- buttons/button_normal.png
- buttons/button_hover.png
- buttons/button_pressed.png
  9-slice button textures for normal/hover/pressed states.

Notes:
- All paths are resolved from: res://images/ui/theme/
- If any file is missing, the mod falls back to built-in colors/styles.
- Recommended source size for 9-slice textures: 64x64 or 128x128.
- Keep clear border corners; center area should be tile/flat friendly.
