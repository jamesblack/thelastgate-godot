# Changelog

## [1.11.1](https://github.com/jamesblack/thelastgate-godot/compare/v1.11.0...v1.11.1) (2026-12-14)


### Bug Fixes

* **planner:** follow the server's new Ferocity formula ([2d4c472](https://github.com/jamesblack/thelastgate-godot/commit/2d4c47213ec22f881e932126059ecb32a6945442))
* **planner:** leave the spell multiplier off an unshifted Lycanthrope's Bless, Enhance and Protect ([2d4c472](https://github.com/jamesblack/thelastgate-godot/commit/2d4c47213ec22f881e932126059ecb32a6945442))
* **planner:** show Quicksilver's new movement speed step ([2d4c472](https://github.com/jamesblack/thelastgate-godot/commit/2d4c47213ec22f881e932126059ecb32a6945442))
* **windows:** stop a blacksmith stack change closing your other windows ([2d4c472](https://github.com/jamesblack/thelastgate-godot/commit/2d4c47213ec22f881e932126059ecb32a6945442))
* **windows:** update six corruptor descriptions in Help to the server's values ([2d4c472](https://github.com/jamesblack/thelastgate-godot/commit/2d4c47213ec22f881e932126059ecb32a6945442))

## [1.11.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.10.0...v1.11.0) (2026-12-09)


### Features

* **windows:** show an item's effects, such as its innate enchantment, on the Items page ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))
* **windows:** show the Items page 20 items at a time, with page buttons ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))


### Bug Fixes

* **hud:** keep the skill and attribute columns a fixed width, so 4-digit values no longer stretch them ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))
* **hud:** show characters the chat font lacks as blood-red Stray letters, so they no longer stretch chat lines ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))
* **items:** stop item tooltips getting stuck on "Fetching item details..." after logging in or a lag spike ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))
* **windows:** keep the Help window the same size on every page ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))
* **windows:** stop the Items page search hitching the game, and search once you pause typing ([892583a](https://github.com/jamesblack/thelastgate-godot/commit/892583a68ffa2af572e21c9e1acd9bab9e17349e))

## [1.10.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.9.0...v1.10.0) (2026-12-07)


### Features

* **items:** keep a list of the identified, unmodified items you've seen, saved on your computer for each server ([b2b86d2](https://github.com/jamesblack/thelastgate-godot/commit/b2b86d29bf767f0e728d160f0ef8ebeb3f335f63))
* **items:** remember the sprite each seen item was seen with ([f171fec](https://github.com/jamesblack/thelastgate-godot/commit/f171fecadf951c8208e496c76610422338a28389))
* **items:** share the items you see with the shared item catalogue, as an option ([fb169ee](https://github.com/jamesblack/thelastgate-godot/commit/fb169eecb6ed3cbde166d029198aa6314c7c14f2))
* **items:** sort generated weapons and armor with their base item, in the server's prefix and suffix order ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))
* **items:** stop re-sending items already shared with the shared item catalogue each time you log in ([417a884](https://github.com/jamesblack/thelastgate-godot/commit/417a8840f12b44af9d643759a36f9598e13c8eb9))
* **items:** swap your gear set when a Lycanthrope shifts form, as a class helper option ([a59ece7](https://github.com/jamesblack/thelastgate-godot/commit/a59ece7da9eb1634fd4953ba852303d8f5942ad7))
* **launcher:** clear the list of seen items from the launcher ([b2b86d2](https://github.com/jamesblack/thelastgate-godot/commit/b2b86d29bf767f0e728d160f0ef8ebeb3f335f63))
* **windows:** add an Items page to the help window listing the items you've seen, with search, filters and sorting by stat ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))
* **windows:** let long dropdowns scroll after 10 choices ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))
* **windows:** mark the item versions on the Items page that only other players have seen ([417a884](https://github.com/jamesblack/thelastgate-godot/commit/417a8840f12b44af9d643759a36f9598e13c8eb9))
* **windows:** search a shared catalogue of the items other players have seen from the Items page, as an option ([fb169ee](https://github.com/jamesblack/thelastgate-godot/commit/fb169eecb6ed3cbde166d029198aa6314c7c14f2))
* **windows:** show an item's older versions, with the stats that changed in orange ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))
* **windows:** show on the Items page how sharing your items went, and when it last shared ([417a884](https://github.com/jamesblack/thelastgate-godot/commit/417a8840f12b44af9d643759a36f9598e13c8eb9))


### Bug Fixes

* **windows:** draw proper up and down arrows on dropdowns ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))
* **windows:** make buttons easier to read, with a teal fill, white text and lighter steps while hovered and pressed ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))
* **windows:** make unselected tabs easier to read ([8458e03](https://github.com/jamesblack/thelastgate-godot/commit/8458e0331553db704a9c7329124789f31b6bd181))

## [1.9.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.8.0...v1.9.0) (2026-12-04)


### Features

* **items:** add an option to label every gem with a short name of the gem (Options &gt; Accessibility) ([47068d8](https://github.com/jamesblack/thelastgate-godot/commit/47068d8cc2012db233ddef8ed271eb50fc5200d9))
* **items:** gems sit a little higher in their item cell ([47068d8](https://github.com/jamesblack/thelastgate-godot/commit/47068d8cc2012db233ddef8ed271eb50fc5200d9))
* **windows:** list the enchants that fit any gear or any armor piece from the help window's Any and Any armor entries ([484e064](https://github.com/jamesblack/thelastgate-godot/commit/484e0648304f1df34edaf808623412a05d30c245))


### Bug Fixes

* **windows:** escape closes only the window in front ([4395334](https://github.com/jamesblack/thelastgate-godot/commit/4395334af952b7e9ac21629c89d6e764e911334d))
* **windows:** escape closes the help window ([4395334](https://github.com/jamesblack/thelastgate-godot/commit/4395334af952b7e9ac21629c89d6e764e911334d))

## [1.8.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.7.1...v1.8.0) (2026-12-03)


### Features

* **hud:** open the help window from a Help quick option beside Options, or a keybind ([fe9c58a](https://github.com/jamesblack/thelastgate-godot/commit/fe9c58ae9fd6c4ab8b7a3288fa37e67ab2f7c537))
* **launcher:** only letters can be typed in a character name ([5bd1acc](https://github.com/jamesblack/thelastgate-godot/commit/5bd1acc3d3842c85e0dbee3e3aa119229384f993))
* **windows:** add a help window with every enchant recipe by gear slot, every tarot card and every corruptor ([fe9c58a](https://github.com/jamesblack/thelastgate-godot/commit/fe9c58ae9fd6c4ab8b7a3288fa37e67ab2f7c537))

## [1.7.1](https://github.com/jamesblack/thelastgate-godot/compare/v1.7.0...v1.7.1) (2026-12-02)


### Bug Fixes

* **windows:** show the right names and ranges for the gamma, volume and cursor size sliders ([f246a31](https://github.com/jamesblack/thelastgate-godot/commit/f246a31f71b265dcde7af693a7f645049d65460b))

## [1.7.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.6.0...v1.7.0) (2026-12-01)


### Features

* **display:** add Volter Goldfish to the font choices ([6b32f02](https://github.com/jamesblack/thelastgate-godot/commit/6b32f02e2b328dcf8c6934c15eda8367e6ba331a))
* **display:** open the game at the size it was closed at, maximised if it was ([641a167](https://github.com/jamesblack/thelastgate-godot/commit/641a16787aaf91f1b6c791c9cd76391b8b5cec86))
* **hud:** move the compass to the corner above the minimap ([56953b2](https://github.com/jamesblack/thelastgate-godot/commit/56953b22a2e9d962dd721760f5ca2065b496b531))
* **hud:** show the game time and moon beside the minimap, with a real-time countdown to the next full or new moon ([56953b2](https://github.com/jamesblack/thelastgate-godot/commit/56953b22a2e9d962dd721760f5ca2065b496b531))
* **items:** trash an inventory item or a whole stack by holding Ctrl+Shift+Alt, a key you can rebind ([7803948](https://github.com/jamesblack/thelastgate-godot/commit/78039485e1bd534f7a5a247bee1ae2143774d5bd))
* **options:** turn the game clock off under General &gt; Informational ([56953b2](https://github.com/jamesblack/thelastgate-godot/commit/56953b22a2e9d962dd721760f5ca2065b496b531))
* **windows:** keep separate macro lines for each character, with the keys shared by all of them ([c1c89bb](https://github.com/jamesblack/thelastgate-godot/commit/c1c89bb64502884e93c8c3fec661e2a3d34c4eca))
* **windows:** search depot pages and map notes by name ([09f9cac](https://github.com/jamesblack/thelastgate-godot/commit/09f9cac8a67edea23a06d2d4d2305630ec32af50))
* **windows:** type chat lines on a new Macros tab and send each one with its own key ([c1c89bb](https://github.com/jamesblack/thelastgate-godot/commit/c1c89bb64502884e93c8c3fec661e2a3d34c4eca))


### Bug Fixes

* **items:** wait for late look replies after a timeout so tooltips don't shift onto the next slot ([495cea5](https://github.com/jamesblack/thelastgate-godot/commit/495cea50d6c3234f2735bde9ab2fd1a2dbc3a0d4))
* **windows:** close the gap at an open tab's corners where its border meets the page ([0673cc9](https://github.com/jamesblack/thelastgate-godot/commit/0673cc978eea67ee823ee77d1cbecd711716d3d3))
* **windows:** stop settings rows staying highlighted after the pointer leaves them ([1306718](https://github.com/jamesblack/thelastgate-godot/commit/1306718d89c2fe1eb5ce24dfd1053a7377c13ff0))
* **world:** stop paths showing on tiles too dark to see ([5e61b55](https://github.com/jamesblack/thelastgate-godot/commit/5e61b5550221fb25cf39cc1dba9817faf2a8bd9d))
* **world:** stop the view jumping back and forth while spectating with smooth movement on ([cce2717](https://github.com/jamesblack/thelastgate-godot/commit/cce2717d4c5b65380c6278f5b2f6a834a03aee0f))

## [1.6.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.5.0...v1.6.0) (2026-11-28)


### Features

* **hud:** list your characters and their depot pages beside the depot window ([583c13a](https://github.com/jamesblack/thelastgate-godot/commit/583c13ad1b1dc6316d49947ae8b000d7e4dd6f49))
* **hud:** name depot pages and arrange them into your own categories by drag and drop ([583c13a](https://github.com/jamesblack/thelastgate-godot/commit/583c13ad1b1dc6316d49947ae8b000d7e4dd6f49))
* **hud:** open any of your characters' depots at any page with one click from the list ([583c13a](https://github.com/jamesblack/thelastgate-godot/commit/583c13ad1b1dc6316d49947ae8b000d7e4dd6f49))
* **hud:** press hide again to lower every wall and tall object, even in front of you ([9956a8b](https://github.com/jamesblack/thelastgate-godot/commit/9956a8be93b81d51b32d5e7a46dfad7b7ba81b32))
* **hud:** sort a character's depot from the list's right-click menu ([583c13a](https://github.com/jamesblack/thelastgate-godot/commit/583c13ad1b1dc6316d49947ae8b000d7e4dd6f49))
* **items:** refresh a held item's tooltip when you identify it ([7deeb66](https://github.com/jamesblack/thelastgate-godot/commit/7deeb66ad651e66fb36d3befe66ffa36f16c750e))
* **items:** refresh an item's tooltip when you right-click it ([7deeb66](https://github.com/jamesblack/thelastgate-godot/commit/7deeb66ad651e66fb36d3befe66ffa36f16c750e))
* **items:** update a god or Osiris weapon's kill count when you hover it ([7deeb66](https://github.com/jamesblack/thelastgate-godot/commit/7deeb66ad651e66fb36d3befe66ffa36f16c750e))
* **launcher:** keep every character you've loaded in the previous characters list, not just the last 20 ([583c13a](https://github.com/jamesblack/thelastgate-godot/commit/583c13ad1b1dc6316d49947ae8b000d7e4dd6f49))
* **world:** show only tree trunks and stumps when hide covers everything ([217ba44](https://github.com/jamesblack/thelastgate-godot/commit/217ba444e004cf9dd2bd11393f8b217d09937d53))


### Bug Fixes

* **items:** show the right tooltip after corrupting a tarot card ([7deeb66](https://github.com/jamesblack/thelastgate-godot/commit/7deeb66ad651e66fb36d3befe66ffa36f16c750e))
* **items:** show the right tooltip after merging soulstones or soul catalysts ([7deeb66](https://github.com/jamesblack/thelastgate-godot/commit/7deeb66ad651e66fb36d3befe66ffa36f16c750e))

## [1.5.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.4.0...v1.5.0) (2026-11-27)


### Features

* **hud:** draw the gear and smithing captions in a clearer pixel font ([72fc248](https://github.com/jamesblack/thelastgate-godot/commit/72fc2485bcf507e97bbb7aa918ab8cd2a0b3d413))
* **hud:** give the card slot the same border as the neck slot, so the gear sits symmetrically ([d51dac1](https://github.com/jamesblack/thelastgate-godot/commit/d51dac11b886413cb57cbc9b6f02c0bdc1827bf2))
* **hud:** join touching boxes on the HUD into a single border, as in the original art ([2fcc4b3](https://github.com/jamesblack/thelastgate-godot/commit/2fcc4b3cd353f794db5e7eab363e578f1cb6cc0c))
* **hud:** light up only the + or - sign when hovering a stat raise ([b4db3cf](https://github.com/jamesblack/thelastgate-godot/commit/b4db3cfa673dbd66329b4739586f4fe5b0ac6ff0))
* **hud:** light up the HUD's buttons when hovered and clicked ([b4db3cf](https://github.com/jamesblack/thelastgate-godot/commit/b4db3cfa673dbd66329b4739586f4fe5b0ac6ff0))
* **hud:** light up the skill tree button and the auto-walk squares on hover ([b4db3cf](https://github.com/jamesblack/thelastgate-godot/commit/b4db3cfa673dbd66329b4739586f4fe5b0ac6ff0))
* **hud:** mark the chosen stat list and quick options with a highlight ([b4db3cf](https://github.com/jamesblack/thelastgate-godot/commit/b4db3cfa673dbd66329b4739586f4fe5b0ac6ff0))
* **hud:** redraw the whole main screen HUD in the new window style ([b4db3cf](https://github.com/jamesblack/thelastgate-godot/commit/b4db3cfa673dbd66329b4739586f4fe5b0ac6ff0))
* **items:** add an Experimental class helper that holds your first tarot card while a Diviner Summoner casts Ghost Companion or Shadow Copy ([b21ca2e](https://github.com/jamesblack/thelastgate-godot/commit/b21ca2e57f6c53cd565c9173ae9608651a91df77))
* **launcher:** draw the update and rollback windows in the new window style ([a1b4256](https://github.com/jamesblack/thelastgate-godot/commit/a1b4256237a212c80d01c931af031e2eb3602939))
* **launcher:** list previous characters with their class, game mode and season, and load one with a click ([a1b4256](https://github.com/jamesblack/thelastgate-godot/commit/a1b4256237a212c80d01c931af031e2eb3602939))
* **launcher:** open the load and save pickers in the folder of the last character file you used ([f61ca8d](https://github.com/jamesblack/thelastgate-godot/commit/f61ca8d86b7cf4d9b7acb436b41ccbe4b7687ccc))
* **launcher:** redraw the launcher in the new window style, filling the screen ([a1b4256](https://github.com/jamesblack/thelastgate-godot/commit/a1b4256237a212c80d01c931af031e2eb3602939))
* **launcher:** show the update notes on the launcher ([a1b4256](https://github.com/jamesblack/thelastgate-godot/commit/a1b4256237a212c80d01c931af031e2eb3602939))
* **launcher:** show whether you're up to date in the launcher's footer, with an Update button only when there's an update ([a1b4256](https://github.com/jamesblack/thelastgate-godot/commit/a1b4256237a212c80d01c931af031e2eb3602939))
* **map:** choose to merge or rename a dropped category when its name is already taken ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **map:** drag notes and categories up and down the list, or onto a category to move them into it ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **map:** pan the world map by dragging with the middle mouse button ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **map:** redraw the world map in the new window style ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **planner:** close the Advanced window with Escape before the planner ([6671004](https://github.com/jamesblack/thelastgate-godot/commit/6671004ce53dca2a57f204d2a71391ef3d66943a))
* **planner:** leave a little room before the planner's scroll bars ([ad255e7](https://github.com/jamesblack/thelastgate-godot/commit/ad255e718c4dd2b92dab8fea0c4738655ca629a1))
* **planner:** redraw the planner in the new window style ([6671004](https://github.com/jamesblack/thelastgate-godot/commit/6671004ce53dca2a57f204d2a71391ef3d66943a))
* **planner:** redraw the planner's Advanced window in the new window style ([6671004](https://github.com/jamesblack/thelastgate-godot/commit/6671004ce53dca2a57f204d2a71391ef3d66943a))
* **windows:** group the General options into Chat, Informational, Networking and Miscellaneous, and move Cursor Size to Display ([b3125e4](https://github.com/jamesblack/thelastgate-godot/commit/b3125e4a035e5a2c3d09df66b93988f18c59cc65))
* **windows:** redraw the options window in the new window style ([b3125e4](https://github.com/jamesblack/thelastgate-godot/commit/b3125e4a035e5a2c3d09df66b93988f18c59cc65))
* **windows:** redraw the session stats window in the new window style ([43c0e4d](https://github.com/jamesblack/thelastgate-godot/commit/43c0e4dbaf9a0016805e6ba028c4428b95b33d36))
* **windows:** separate the options with faint rules, and hang linked settings from the option they belong to ([b3125e4](https://github.com/jamesblack/thelastgate-godot/commit/b3125e4a035e5a2c3d09df66b93988f18c59cc65))
* **world:** colour the ground under your world map paths, turned on with Show paths in the world on the world map ([491cdce](https://github.com/jamesblack/thelastgate-godot/commit/491cdce67ae369d10a6aa630fcea46ad65880b8a))
* **world:** queue items to take with Ctrl+Shift, as well as items to use ([b06e6d3](https://github.com/jamesblack/thelastgate-godot/commit/b06e6d3d48e1a8055d21ec51168b1f91de4a349c)), closes [#11](https://github.com/jamesblack/thelastgate-godot/issues/11)


### Bug Fixes

* **hud:** let the chat line take the server's full 119 letters ([451cf01](https://github.com/jamesblack/thelastgate-godot/commit/451cf019c2bfcd9e2d78ad777030877bcadd5bcd)), closes [#17](https://github.com/jamesblack/thelastgate-godot/issues/17)
* **hud:** list Light, Recall and Identify in the hotkey skill menu ([8b0b8af](https://github.com/jamesblack/thelastgate-godot/commit/8b0b8afd8286b3104fd54fe73de9f832d71c61f5))
* **items:** show the whole tooltip for long items and keep their text out of the chat ([83b703a](https://github.com/jamesblack/thelastgate-godot/commit/83b703a372aa1b3a607c405d34d0fb6a5adb7ccf))
* **items:** stop a tooltip showing details of an item that is no longer in that slot ([83b703a](https://github.com/jamesblack/thelastgate-godot/commit/83b703a372aa1b3a607c405d34d0fb6a5adb7ccf))
* **items:** stop asking for an item's details again after moving it ([83b703a](https://github.com/jamesblack/thelastgate-godot/commit/83b703a372aa1b3a607c405d34d0fb6a5adb7ccf))
* **launcher:** remove the Dark GUI checkbox, which no longer changed anything ([9a17bb8](https://github.com/jamesblack/thelastgate-godot/commit/9a17bb81e16a69663d8f06067025d099d4232c54))
* **map:** close the world map's help with Escape before closing the map ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **map:** keep clicks on the world map's prompts and menus from moving your character ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **map:** keep the world map's menus and prompts from showing over windows opened above it ([ad255e7](https://github.com/jamesblack/thelastgate-godot/commit/ad255e718c4dd2b92dab8fea0c4738655ca629a1))
* **planner:** show the planner's scroll bars ([b3125e4](https://github.com/jamesblack/thelastgate-godot/commit/b3125e4a035e5a2c3d09df66b93988f18c59cc65))
* **windows:** keep buttons, check boxes and key boxes lit while hovered after a click ([ad255e7](https://github.com/jamesblack/thelastgate-godot/commit/ad255e718c4dd2b92dab8fea0c4738655ca629a1))
* **windows:** let buttons, pickers and tabs take a click anywhere on their frame ([25d89f4](https://github.com/jamesblack/thelastgate-godot/commit/25d89f4a82bbd3cf6542fd34eea71e0b1fb69149))
* **windows:** stop a slider from moving on its own after the options window closes mid-drag ([31ba046](https://github.com/jamesblack/thelastgate-godot/commit/31ba046536e74b7f50fd07e289a4b5c78628771e))
* **windows:** stop clicks beside a window's close button from reaching the world ([ad255e7](https://github.com/jamesblack/thelastgate-godot/commit/ad255e718c4dd2b92dab8fea0c4738655ca629a1))
* **world:** clear queued uses when you attack ([62aa6ee](https://github.com/jamesblack/thelastgate-godot/commit/62aa6ee3970786c93319fbf345777e3822cc80b6))
* **world:** stop stubborn use retrying a pentagram that already activated ([62aa6ee](https://github.com/jamesblack/thelastgate-godot/commit/62aa6ee3970786c93319fbf345777e3822cc80b6)), closes [#39](https://github.com/jamesblack/thelastgate-godot/issues/39)


### Performance

* **map:** pan the world map smoothly, without stutters while exploring ([437fc67](https://github.com/jamesblack/thelastgate-godot/commit/437fc6782e11850344beac79fdad6a162ccffd2a))
* **net:** ask the server for buff numbers only when a buff is cast or appears ([c6acdfb](https://github.com/jamesblack/thelastgate-godot/commit/c6acdfb8abc7297574c8081824a11bcc5ed510fc))
* **net:** send short chat lines in fewer packets ([c6acdfb](https://github.com/jamesblack/thelastgate-godot/commit/c6acdfb8abc7297574c8081824a11bcc5ed510fc))
* **planner:** work out the planner's focus in the background, so it no longer stalls the game ([2015313](https://github.com/jamesblack/thelastgate-godot/commit/2015313bd2def21a7b98b50e1f6c4d2be959d73b)), closes [#18](https://github.com/jamesblack/thelastgate-godot/issues/18)
* **windows:** stop the options sliders doing work every frame ([31ba046](https://github.com/jamesblack/thelastgate-godot/commit/31ba046536e74b7f50fd07e289a4b5c78628771e))

## [1.4.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.3.0...v1.4.0) (2026-11-24)


### Features

* **display:** soften the infravision tint and keep the classic red for corrupted characters ([ff1464c](https://github.com/jamesblack/thelastgate-godot/commit/ff1464c4e230d55ae4d0b7e48bf9e8a08ed3aaba))
* **windows:** add an Experimental tab to the options window ([82c5701](https://github.com/jamesblack/thelastgate-godot/commit/82c5701f2b9c9e986c9c2d9fd5ebcdeb473a8c66))
* **windows:** fade only a window's background with the window background option, keeping its frame, lines and buttons solid ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **windows:** give the waypoint list a green scroll bar and scroll it with the wheel only over the list ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **windows:** keep the skill tree centred in a window wide enough for its longest description ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **windows:** label the smith's slots and its Smith, Grind, Hone and Sharpen buttons ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **windows:** light up window buttons and close buttons while the mouse is over them, and more while held ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **windows:** redraw the shop, depot, smith, waypoint, message and skill tree windows in a new dark style ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **windows:** show the depot's current page and the selected waypoint in steel blue ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **world:** keep retrying a use that doesn't go through, as an experimental option ([82c5701](https://github.com/jamesblack/thelastgate-godot/commit/82c5701f2b9c9e986c9c2d9fd5ebcdeb473a8c66))
* **world:** mark a use that is waiting to be retried in red ([82c5701](https://github.com/jamesblack/thelastgate-godot/commit/82c5701f2b9c9e986c9c2d9fd5ebcdeb473a8c66))


### Bug Fixes

* **hud:** keep label colours inside themed windows and the classic fonts intact after a font swap ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))
* **planner:** match the server's new Hermit, Strength Reversed and Hanged Man Reversed values ([e6b0ae8](https://github.com/jamesblack/thelastgate-godot/commit/e6b0ae8b59d86abc91936d2a6a0f29a1aef771a8)), closes [#41](https://github.com/jamesblack/thelastgate-godot/issues/41)
* **windows:** call waypoint 22 The Emerald Cavern, West, as the server does ([e6b0ae8](https://github.com/jamesblack/thelastgate-godot/commit/e6b0ae8b59d86abc91936d2a6a0f29a1aef771a8))
* **windows:** keep the new player welcome above a tutorial so its buttons do what they say ([68dbf13](https://github.com/jamesblack/thelastgate-godot/commit/68dbf1357cd0bb72882dbd4f29d5500858515974))

## [1.3.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.2.0...v1.3.0) (2026-11-21)


### Features

* **display:** add a Display Toggles section with a more obvious hole traps option ([42a3d46](https://github.com/jamesblack/thelastgate-godot/commit/42a3d4645894ca306be13b9eb0f5fdf7aa61b4ae))
* **display:** let each window's background be made see-through ([42a3d46](https://github.com/jamesblack/thelastgate-godot/commit/42a3d4645894ca306be13b9eb0f5fdf7aa61b4ae))
* **display:** option to draw infravision in normal colours instead of red ([3a32303](https://github.com/jamesblack/thelastgate-godot/commit/3a323032eece8ee5f2c689c6a63795fbbe361ccd))
* **windows:** drag the waypoint window's scrollbar, like the inventory and skill list ([ee08b98](https://github.com/jamesblack/thelastgate-godot/commit/ee08b98c8d8847a58bb6dcef90b1fc4d908d5418))
* **windows:** move through the waypoint list with the arrow keys and travel with Enter ([ee08b98](https://github.com/jamesblack/thelastgate-godot/commit/ee08b98c8d8847a58bb6dcef90b1fc4d908d5418))
* **windows:** reset each options tab to its defaults on its own ([62ab1f7](https://github.com/jamesblack/thelastgate-godot/commit/62ab1f75056ba967167f273ec50b2e7d0201e421))
* **windows:** restyle the options window to match the game's dark windows ([62ab1f7](https://github.com/jamesblack/thelastgate-godot/commit/62ab1f75056ba967167f273ec50b2e7d0201e421))
* **windows:** show what each currency earned and spent this session in a stats window ([1c70388](https://github.com/jamesblack/thelastgate-godot/commit/1c70388dd99dac516447120c37da4fa753de670b))
* **windows:** type in the waypoint window to find a waypoint ([ee08b98](https://github.com/jamesblack/thelastgate-godot/commit/ee08b98c8d8847a58bb6dcef90b1fc4d908d5418))
* **world:** queue every use and pickup in a dragged area with the Area Use hotkey ([f6035f7](https://github.com/jamesblack/thelastgate-godot/commit/f6035f771c65f6959ec28d85ad14414bf4bc6339))


### Bug Fixes

* **windows:** call the text window background setting Tutorial / MOTD ([68893e6](https://github.com/jamesblack/thelastgate-godot/commit/68893e6d800f8079447b9f3afa105469f206a958))
* **windows:** make the options window text brighter and easier to read ([68893e6](https://github.com/jamesblack/thelastgate-godot/commit/68893e6d800f8079447b9f3afa105469f206a958))
* **windows:** move through the waypoint search results with the arrow keys again ([c7dc1ac](https://github.com/jamesblack/thelastgate-godot/commit/c7dc1acd48479bf2f9361973fd9cda7261fe3921))
* **windows:** rename the Display Toggles section to Accessibility ([68893e6](https://github.com/jamesblack/thelastgate-godot/commit/68893e6d800f8079447b9f3afa105469f206a958))
* **windows:** reword the glide movement option ([68893e6](https://github.com/jamesblack/thelastgate-godot/commit/68893e6d800f8079447b9f3afa105469f206a958))

## [1.2.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.1.0...v1.2.0) (2026-11-19)


### Features

* **hud:** bring back the gamma key, now for world gamma only ([bb055b3](https://github.com/jamesblack/thelastgate-godot/commit/bb055b3af2195ab00872880ee3b8306e30919b82))
* **hud:** right-click an offense or defense stat to read what it does ([5fc31ce](https://github.com/jamesblack/thelastgate-godot/commit/5fc31cea97d583ca064f34f2a5a79b7f8f2083d3))
* **hud:** show offense and defense stats with the List Offenses and List Defenses buttons ([5fc31ce](https://github.com/jamesblack/thelastgate-godot/commit/5fc31cea97d583ca064f34f2a5a79b7f8f2083d3))
* **hud:** show the summary stats above the skills by clicking List Skills again ([5fc31ce](https://github.com/jamesblack/thelastgate-godot/commit/5fc31cea97d583ca064f34f2a5a79b7f8f2083d3))
* **windows:** warn when a hotkey would type into the chat line ([87dd248](https://github.com/jamesblack/thelastgate-godot/commit/87dd248259ef2092bfe029c6773387d809e1f6fb))


### Bug Fixes

* **hud:** hand typing back to chat when a window field is done ([87dd248](https://github.com/jamesblack/thelastgate-godot/commit/87dd248259ef2092bfe029c6773387d809e1f6fb))
* **hud:** let the skill list slider run the full height of its frame, without arrows ([5fc31ce](https://github.com/jamesblack/thelastgate-godot/commit/5fc31cea97d583ca064f34f2a5a79b7f8f2083d3))
* **hud:** scroll the chat log with page up and page down while typing ([87dd248](https://github.com/jamesblack/thelastgate-godot/commit/87dd248259ef2092bfe029c6773387d809e1f6fb))
* **launcher:** show the connection status in the launcher and stay there if it fails ([70f475a](https://github.com/jamesblack/thelastgate-godot/commit/70f475ab5cd4e4876a922ac2ef1ec1b39b28ed94))
* **planner:** show the Bless power that recasting settles at ([f7a5c5f](https://github.com/jamesblack/thelastgate-godot/commit/f7a5c5f4174097df59caa2e7a295411c4766026a))
* **planner:** stop a placeholder effect showing on spell rows and covering the warning ([f7a5c5f](https://github.com/jamesblack/thelastgate-godot/commit/f7a5c5f4174097df59caa2e7a295411c4766026a))

## [1.1.0](https://github.com/jamesblack/thelastgate-godot/compare/v1.0.1...v1.1.0) (2026-11-19)


### Features

* **launcher:** open the data and sprite overrides folders ([20f7830](https://github.com/jamesblack/thelastgate-godot/commit/20f78309d2a8d4d54d59f07ee8ffdca49789a682)), closes [#3](https://github.com/jamesblack/thelastgate-godot/issues/3)


### Bug Fixes

* **hud:** keep the hotbar menu text sharp and bright ([4624125](https://github.com/jamesblack/thelastgate-godot/commit/4624125222399b6b5d9c27aea7d1fbd157982c74))
* **hud:** send a recalled chat line with one Enter ([2d4b9e8](https://github.com/jamesblack/thelastgate-godot/commit/2d4b9e83d5060ce6d55da005d624a47164a0487b))
* **map:** keep right-click menu text sharp and bright ([4624125](https://github.com/jamesblack/thelastgate-godot/commit/4624125222399b6b5d9c27aea7d1fbd157982c74))

## [1.0.1](https://github.com/jamesblack/thelastgate-godot/compare/v1.0.0...v1.0.1) (2026-11-19)


### Bug Fixes

* **hud:** make hotkeys work while enter to talk is off ([f587d93](https://github.com/jamesblack/thelastgate-godot/commit/f587d9389af77e3b109b7889668b3a9bf2d2cb45))

## 1.0.0 (2026-11-19)


### Features

* install the game with Setup.exe on Windows or as an AppImage on Linux ([3636f95](https://github.com/jamesblack/thelastgate-godot/commit/3636f95b3bf4048fbda7957bc81f31e7013355a3))
* **launcher:** roll back to an earlier version by holding Ctrl ([3636f95](https://github.com/jamesblack/thelastgate-godot/commit/3636f95b3bf4048fbda7957bc81f31e7013355a3))
* **launcher:** show what each update changes before installing it ([3636f95](https://github.com/jamesblack/thelastgate-godot/commit/3636f95b3bf4048fbda7957bc81f31e7013355a3))
* **launcher:** tell players when an update is out and install it when they ask ([3636f95](https://github.com/jamesblack/thelastgate-godot/commit/3636f95b3bf4048fbda7957bc81f31e7013355a3))
* show the game's icon on its window and shortcuts ([3636f95](https://github.com/jamesblack/thelastgate-godot/commit/3636f95b3bf4048fbda7957bc81f31e7013355a3))


### Bug Fixes

* **display:** read a player's own sprite overrides from their user folder, so they work on Linux and survive updates ([52a8924](https://github.com/jamesblack/thelastgate-godot/commit/52a8924da70274c9aaf36d22b6f602bb9a74f91a))
* **launcher:** bring over the SDL client's characters, map and notes on Linux ([52a8924](https://github.com/jamesblack/thelastgate-godot/commit/52a8924da70274c9aaf36d22b6f602bb9a74f91a))
* **planner:** let spells be ticked in the Advanced window ([8375a80](https://github.com/jamesblack/thelastgate-godot/commit/8375a80cc0bb68f27076a7d763b188603d01c82a))
* **world:** keep walking when a corner button around the map is clicked ([ef71a56](https://github.com/jamesblack/thelastgate-godot/commit/ef71a5619f82c93f7b08c23a07f00883e292f225))
* **world:** stop dark specks appearing between floor tiles at some window sizes ([fe0a2b4](https://github.com/jamesblack/thelastgate-godot/commit/fe0a2b44657b5a3cc2b2e785e5aec86f39cf0658))


### Build

* release with Release Please ([0f18828](https://github.com/jamesblack/thelastgate-godot/commit/0f1882817b47ed06e48c8df97cee2b8f92f540d8))
