# 01 Scenes, windows and HUD

Unless a row says otherwise:
- carried by: Scene (2), Regions (14), UiFrame (15); input by Pointer (3), Scroll (4), GameAction `back` (5)
- VR side: outside GameScene the whole surface is one panel in the lobby; inside, a window is a quad centred at 1.3 m
- test: `scene <SceneClass>` or open it from the game, then click every control and close it with B

## Scenes (`SPD/scenes`)

| Class | What the player does there | VR notes and test |
|---|---|---|
| WelcomeScene | first start, version notes, may show a timed WndHardNotification | shows a controller notice if a gamepad is connected (gap A8). Test with an empty save dir |
| TitleScene | play, rankings, journal, news, changes, settings, about, supporter, fade toggle | long press on play is a shortcut; additive glow is captured in the UI |
| StartScene | list of save slots, sorting, new game | WndGameInProgress to continue or erase |
| HeroSelectScene | pick a class, info, seed, daily, challenges, randomise | background fades after idle; first pointer event restores it. Options are hidden during the intro |
| InterlevelScene | loading, story page, error window | `inGame` transition; Continue must be clickable (gap A4). Modes: descend, ascend, continue, resurrect, return, fall, reset |
| GameScene | the dungeon | worldVisible = true; everything else in these docs |
| AlchemyScene | brew, energise, recipe guide, repeat | opened by a pot, AlchemistsToolkit or SpiritForm; full panel; bubbles are UI particles. Uses RadialMenu (gap A6). Test: `give AlchemistsToolkit` or walk to a pot |
| AmuletScene | end the run or stay | two buttons; staying returns through InterlevelScene. Test: `give Amulet`, use it |
| SurfaceScene | ending after the ascent | uses its own Camera viewport: check that UI capture includes cameras other than uiCamera. Back is disabled; only the button leaves |
| RankingsScene | past runs, dailies | WndRanking, WndDailies |
| JournalScene | badges, catalogue, bestiary, documents | scroll panes |
| ChangesScene | version history | long scroll panes, tabs |
| NewsScene | articles from the network | needs INTERNET permission or shows its offline text; openURI (gap C11) |
| AboutScene | credits with links | openURI |
| SupporterScene | supporter link | openURI |
| PixelScene | base class: scaling, fader, badge banners | Fader excluded from capture (gap B8) |
| CellSelector | not a scene: the input layer | see 02 |

## Windows (`SPD/windows`)

| Class | Opened from | Interaction beyond buttons |
|---|---|---|
| WndSettings | title, WndGame | 6 tabs: display, UI, input, data, audio, language; sliders need drag (phase 2) |
| WndBag | inventory button, all item pickers | tabs per bag, long press and right click on slots, keys for bags |
| WndQuickBag | holding inventory, using a Bag | long press |
| WndUseItem, WndInfoItem | clicking an item | action buttons (see 06) |
| WndTradeItem | shop goods, selling | buy, sell one, sell all, steal |
| WndHero | status pane | tabs: stats, talents, buffs; scrolls |
| WndHeroInfo | hero select, WndHero | tabs |
| WndJournal, WndJournalItem, WndDocument, WndStory | menu pane, guide pages | tabs, scroll; WndStory ignores Back briefly |
| WndRanking, WndScoreBreakdown, WndDailies, WndBadge | rankings, badges | tabs, scroll |
| WndGame, WndGameInProgress | menu, start scene | erase asks for confirmation |
| WndChallenges | hero select, menu pane, WndGame | checkboxes with info buttons |
| WndChooseSubclass, WndInfoSubclass | TengusMask | irreversible choice; confirm shown |
| WndChooseAbility, WndInfoArmorAbility | KingsCrown, ClassArmor | irreversible choice |
| WndInfoTalent | talent buttons | upgrade button |
| WndCombo, WndMonkAbilities, WndClericSpells | action indicator, HolyTome | leads to targeting; long press sets the quick spell |
| WndBlacksmith | Blacksmith | also nested WndReforge and WndSmith |
| WndSadGhost, WndWandmaker, WndImpOld, WndQuest | quest NPCs | reward choice |
| WndUpgrade | ScrollOfUpgrade, MagicalInfusion | comparison; may repeat |
| WndResurrect | death with an unblessed Ankh | choose two items; not dismissible |
| WndEnergizeItem | AlchemyScene | quantity buttons |
| WndTextInput | seed, notes | gap A7 |
| WndKeyBindings | settings | no VR meaning |
| WndInfoCell, WndInfoMob, WndInfoPlant, WndInfoTrap, WndInfoBuff | examine | the examine flow in 02 |
| WndMessage, WndTitledMessage, WndOptions, WndOptionsCondensed, WndList, WndError, WndHardNotification | everywhere | WndHardNotification has a countdown |
| WndSupportPrompt, WndVictoryCongrats | WornKey, after a first win | links |
| WndAndroidLocalBackupRestore | settings, data tab | needs a folder picker (gap C11) |
| WndTabbed, IconTitle | base and helper classes | |

Windows declared elsewhere: Trinity.WndUseTrinity, WndItemtypeSelect and WndItemConfirm; DriedRose.WndGhostHero; TrinketCatalyst.WndTrinket and RewardWindow; StoneOfIntuition.WndGuess;
StoneOfAugmentation.WndAugment; ScrollOfDivination.WndDivination; ScrollOfEnchantment.WndEnchantSelect, WndGlyphSelect and WndConfirmCancel; InventoryScroll.WndConfirmCancel;
ScrollOfMetamorphosis.WndMetamorphChoose and WndMetamorphReplace; Alchemize.WndAlchemizeItem; CustomNoteButton's WndNoteTypeSelect, WndDepthSelect, WndItemtypeSelect and CustomNoteWindow; WndKeyBindings.WndChangeBinding; HeroSelectScene.WndRandomize; NewsScene.WndArticle;
WndChanges and WndChangesTabbed; WndRanking.WndVaultItems; RadialMenu.

## HUD widgets (`SPD/ui`)

| Class | Region kind | VR side |
|---|---|---|
| StatusPane, BuffIndicator, BuffIcon, HealthBar, BusyIndicator | 1 | left wrist. A click opens WndHero; a buff click opens WndInfoBuff |
| Toolbar, QuickSlotButton, InventorySlot, ItemSlot, ItemButton | 2 | low in front; the wheel mirrors slots from StatePlayer |
| GameLog | 3 | lower left; Log (21) also carries text |
| MenuPane, KeyDisplay | 4 | journal button flashes during the tutorial; key icons show held keys |
| BossHealthBar | 5 | above; also shows boss buffs; clicking gives WndInfoMob |
| Tag, AttackIndicator, ActionIndicator, LootIndicator, ResumeIndicator, DangerIndicator | 6 | right side; each is also a GameAction: tag_attack, tag_action, tag_loot, tag_resume, cycle |
| Window, RightClickMenu | 7 | gaps B11, C8 |
| InventoryPane | 8 | only with the large interface size |
| Toast | 9 | prompt during targeting; duplicated by Targeting (20) |
| Banner | 10 | boss slain, game over |
| Tooltip | 11 | hover text; follows the pointer |
| Compass | hide | gap C2 |
| TargetHealthIndicator, CharHealthIndicator | world | Visuals layer 13 and Chars hp; billboard above the mob |
| RadialMenu | 7 | gap A6 |
| CurrencyIndicator | 1 | gold and energy, appears on change |
| CustomNoteButton, ItemJournalButton | in windows | text input |
| BadgesGrid, BadgesList, TalentButton, TalentsPane, TalentIcon, HeroIcon, Icons, IconButton, StyledButton, RedButton, Button, CheckBox, OptionSlider, ScrollPane, ScrollingGridPane, ScrollingListPane, RenderedTextBlock, QuickRecipe, ExitButton, Archs, TitleBackground | in panels | building blocks; ScrollPane and OptionSlider need drag and Scroll |
