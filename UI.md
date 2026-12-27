# How the screens look

One look for every screen, taken from the original dashboard, map, journal and pause menu (`Dashboard.cs`, `Menus.cs`). New screens follow it, and a change to a screen comes with a picture.

**Canvas.** 1280 x 720, scaled by the smaller of width/1280 and height/720. Square corners everywhere except the phone and the minimap frame.

| Colour | RGBA | For |
|---|---|---|
| Ink | .045 .092 .136 .95 | panels, text on gold |
| Glass | .025 .055 .082 .82 | small cards over the street |
| Milk | 1 .956 .838 | main text, button under the pointer |
| Gold | 1 .745 .234 | titles, prices, the one main button, the chosen row |
| Mint | .34 .906 .814 | the player, distances, keys, progress |
| Muted | .68 .765 .77 | explanations, close hint |
| Button | .16 .232 .26 | every other button |

No other colours in panels. Colours of things (paint, a station, a place on the map) appear as a small swatch or a 3 px line, never as a filled box behind text.

**Letters.** `yellowtail400` for the title of a full screen or a menu, 42 to 65 px, gold, once per screen. `barlow800` for buttons, names, numbers and headings. `barlow600` for sentences. Nothing below 11 px. Button text in capitals.

**A menu.** Ink panel in the middle over a dimmed street, script title at the top left, `ESC   CLOSE` at the top right in Muted, a 1 px line below, rows with 28 px side margin, the main button gold, `CLOSE` at the bottom right.

**A card over the street.** Glass, a 3 px gold line on the left, a small gold line of text above a milk one.

**Places on the screen.** Top left mission, top centre short notes, top right name, stars, cash and health, bottom left distance and minimap, bottom centre talk and prompts, bottom right street name, speed and keys, right side the phone. Two things never overlap: a menu or a question hides everything below it.

**Keys and buttons.** A prompt shows the control that is in use: a key while playing with the keyboard, the pad's button while playing with a pad, on every screen. A button of the pad is a Glass circle with a milk letter; no coloured dots without a word beside them. A wheel shows what each part does.

**Maps.** The minimap uses the colours of the big map: dark teal ground, grey-teal buildings, cream roads, muted green parks, gold route, mint player.
