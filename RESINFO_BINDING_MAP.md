# Elsaidy Silkroad Mobile — Complete ResInfo & Data Binding Map (Run #43)

> Generated from ALL **247** `Media/resinfo/*.txt` files (`407` unique `.ddj` refs, `397` PNGs found on disk).
> Shipped pack: **`vsro_resinfo_ui_v43_r2.zip`** (`packs.json` **v21**, `required: true`, `661,120` B / `645.6 KB`, `109` crisp zero-copyright PNGs + manifest, `CRC=PASS`).
> Loader: [`ResInfoSkinLoader.cs`](Assets/Scripts/UI/ResInfoSkinLoader.cs) (cached 9-sliced `Sprite.Create` with exact `[L, B, R, T]` borders, min touch target `48px`).

---

## 1. Screen-by-Screen ResInfo → PNG → Unity C# Binding Map (23 Screens)

| Screen / Window | Source `Media/resinfo/` | Bound Sprite IDs | 9-Slice Borders `[L,B,R,T]` | Unity Class / Method |
| --- | --- | --- | --- | --- |
| **Login / Server Select** | `pstitle.txt`, `pstitle_europe.txt` | `login_window`, `login_server_box`, `login_server_list`, `outer_server_select`, `bar_input`, `outer_btn`, `outer_btn_press` | `login_window:[18, 18, 18, 18]`, `login_server_box:[16, 16, 16, 16]`, `login_server_list:[16, 16, 16, 16]` | `RuntimeUI.BuildLoginPanel / ApplyMediaPk2Skins` |
| **Character Select** | `pscharacterselect.txt`, `pscharacterselect_europe.txt` | `cs_info_card`, `cs_delete_wnd`, `cs_arrow_l`, `cs_arrow_r`, `outer_btn`, `outer_btn_press` | `cs_info_card:[18, 18, 18, 18]`, `cs_delete_wnd:[16, 12, 16, 12]`, `cs_arrow_l:[0, 0, 0, 0]` | `RuntimeUI.BuildCharSelectPanel / ApplyMediaPk2Skins` |
| **Character Creation** | `pscharactercreatechina.txt`, `pscharactercreate_europe.txt` | `cs_customize`, `cs_back_card`, `cs_man_on`, `cs_man_off`, `cs_woman_on`, `cs_woman_off`, `bar_input`, `outer_btn` | `cs_customize:[18, 18, 18, 18]`, `cs_back_card:[24, 24, 24, 24]`, `cs_man_on:[8, 4, 8, 4]` | `RuntimeUI.BuildCreateCharPanel / ApplyMediaPk2Skins` |
| **Loading Screen** | `pscharacterselect.txt` | `loading_form`, `loading_gauge`, `loading_char` | `loading_form:[24, 8, 24, 8]`, `loading_gauge:[1, 2, 1, 2]`, `loading_char:[0, 0, 0, 0]` | `RuntimeUI.BuildEnteringOverlay / ApplyMediaPk2Skins` |
| **Player Status HUD** | `ifplayerminiinfo.txt`, `ifunderbar.txt` | `pmi_bottom`, `pmi_hp`, `pmi_mp`, `pmi_zerk_btn`, `pmi_zerk_face`, `ub_exp`, `ub_exp_50` | `pmi_bottom:[0, 0, 0, 0]`, `pmi_hp:[2, 2, 2, 2]`, `pmi_mp:[2, 2, 2, 2]` | `RuntimeUI.BuildHudPanel / ApplyMediaPk2Skins` |
| **Target HUD** | `iftargetwindow.txt`, `iftw_player.txt`, `iftw_commonenemy.txt`, `iftw_specialmob.txt` | `tw_type1`, `tw_type2`, `tw_hp`, `tw_mp`, `tw_hp_npc`, `tw_ico_normal`, `tw_ico_champ`, `tw_ico_giant`, `tw_ico_elite`, `tw_ico_unique` | `tw_type1:[0, 0, 0, 0]`, `tw_type2:[0, 0, 0, 0]`, `tw_hp:[2, 1, 2, 1]` | `RuntimeUI.BuildHudPanel / RefreshTargetHud` |
| **Player Action Bar** | `ifaction.txt` | `action_bar`, `com_btn`, `com_btn_press` | `action_bar:[14, 14, 14, 14]`, `com_btn:[10, 6, 10, 6]`, `com_btn_press:[10, 6, 10, 6]` | `RuntimePvpModals.BuildPlayerActionBar` |
| **Quickbar & Skills Wheel** | `ifextquickslot.txt`, `ifunderbar.txt` | `quickbar_frame`, `qsl_tile`, `ub_menu_btn`, `ub_mall_btn` | `quickbar_frame:[22, 22, 22, 22]`, `qsl_tile:[4, 4, 4, 4]`, `ub_menu_btn:[0, 0, 0, 0]` | `RuntimeUI.BuildHudPanel` |
| **Minimap** | `ifminimap.txt` | `mm_bezel`, `mm_map_btn` | `mm_bezel:[0, 0, 0, 0]`, `mm_map_btn:[0, 0, 0, 0]` | `RuntimeUI.BuildHudPanel / RefreshMinimap` |
| **Chat & Casting Bar** | `ifchatmodule.txt`, `ifdelayinfo.txt` | `chat_bg`, `chat_tab_long`, `chat_tab_re`, `cast_wnd`, `cast_return`, `cast_skill` | `chat_bg:[6, 6, 6, 6]`, `chat_tab_long:[8, 4, 8, 4]`, `chat_tab_re:[8, 4, 8, 4]` | `RuntimeUI.BuildChatDrawer / ApplyMediaPk2Skins` |
| **Exchange (Exg)** | `ifexchange.txt` | `win_sub`, `exc_box`, `exc_line`, `bar_gold`, `com_btn`, `com_tab_on`, `com_tab_off` | `win_sub:[26, 26, 26, 26]`, `exc_box:[8, 4, 8, 4]`, `exc_line:[0, 0, 0, 0]` | `RuntimeSocialModals.BuildTradeModal` |
| **Inventory & Bag** | `ifinventory.txt` | `win_inv`, `inv_downbox`, `bar_gold`, `com_money`, `com_close` | `win_inv:[18, 18, 18, 18]`, `inv_downbox:[10, 6, 10, 6]`, `bar_gold:[14, 6, 14, 6]` | `RuntimeModals.BuildInvModal` |
| **Equipment & Character Status** | `ifequipment.txt`, `ifplayerinfo.txt` | `win_main`, `eq_rot_l`, `eq_rot_r`, `eq_rot_rst`, `eq_tab_equip`, `eq_tab_avatar` | `win_main:[44, 44, 44, 44]`, `eq_rot_l:[0, 0, 0, 0]`, `eq_rot_r:[0, 0, 0, 0]` | `RuntimeModals.BuildInvModal / RuntimeSromPanels.BuildCharProfileModal` |
| **Storage / Warehouse** | `ifstorageroom.txt` | `win_inv`, `str_slot_01`, `bar_gold`, `com_money` | `win_inv:[18, 18, 18, 18]`, `str_slot_01:[10, 6, 10, 6]`, `bar_gold:[14, 6, 14, 6]` | `RuntimeSystemsModals.BuildBankModal` |
| **Alchemy (Reinforce/Attribute)** | `ifalchemybox.txt`, `ifalchemyreinforce.txt`, `ifalchemyenchant.txt` | `win_sub`, `alcm_plate`, `alcm_btn` | `win_sub:[26, 26, 26, 26]`, `alcm_plate:[0, 0, 0, 0]`, `alcm_btn:[14, 6, 14, 6]` | `RuntimeSystemsModals.BuildAlchemyModal` |
| **Guild** | `ifguild.txt`, `ifguildmemberslot.txt` | `win_main`, `gil_win01`, `gil_bar01`, `gil_row_sel`, `gil_row_off`, `gil_subj01`, `com_tab_on`, `com_tab_off` | `win_main:[44, 44, 44, 44]`, `gil_win01:[12, 10, 12, 10]`, `gil_bar01:[10, 6, 10, 6]` | `RuntimeSocialModals.BuildGuildModal` |
| **Party & Party Match** | `ifparty.txt`, `ifquickpartywnd.txt` | `win_compact`, `pt_box`, `pt_btn`, `pt_hp`, `pt_mp` | `win_compact:[18, 18, 18, 18]`, `pt_box:[6, 3, 6, 3]`, `pt_btn:[6, 4, 6, 4]` | `RuntimeSocialModals.BuildPartyModal` |
| **Stall / Player Shop** | `ifstall.txt` | `win_sub`, `stl_slot01`, `stl_slot03`, `stl_slot04`, `stl_title_btn`, `stl_word_btn` | `win_sub:[26, 26, 26, 26]`, `stl_slot01:[8, 6, 8, 6]`, `stl_slot03:[8, 6, 8, 6]` | `RuntimeSocialModals.BuildStallModal` |
| **Item Mall (F10)** | `ifnewitemmall.txt` | `win_mall`, `mall_btn`, `mall_btn_press`, `mall_char_wnd` | `win_mall:[42, 50, 42, 70]`, `mall_btn:[10, 6, 10, 6]`, `mall_btn_press:[10, 6, 10, 6]` | `RuntimeModals.BuildMallModal` |
| **NPC Shop & Teleport Gate** | `ifstore.txt`, `ifteleportboard.txt` | `win_sub`, `str_slot_02`, `com_btn_mid`, `com_btn_mid_press` | `win_sub:[26, 26, 26, 26]`, `str_slot_02:[6, 4, 6, 4]`, `com_btn_mid:[12, 6, 12, 6]` | `RuntimeModals.BuildNpcModal` |
| **World Map** | `ifworldmap.txt` | `win_main`, `wmap_world_btn`, `com_btn_mid` | `win_main:[44, 44, 44, 44]`, `wmap_world_btn:[0, 0, 0, 0]`, `com_btn_mid:[12, 6, 12, 6]` | `RuntimeSromPanels.BuildZoneMapModal` |
| **Settings / Options** | `ifoption.txt`, `ifoption_audio.txt`, `ifoption_video.txt`, `ifoption_game.txt` | `win_main`, `opt_inner`, `opt_tab_on`, `opt_tab_off`, `opt_long_on`, `opt_long_off`, `opt_selbar`, `com_check_on`, `com_check_off` | `win_main:[44, 44, 44, 44]`, `opt_inner:[22, 26, 22, 30]`, `opt_tab_on:[10, 6, 10, 6]` | `RuntimeSromPanels.BuildSettingsModal` |
| **Tooltip, Confirm, Inspect & Duel** | `ifslotwithhelp.txt`, `ifmessagebox.txt` | `win_tooltip`, `win_msgbox`, `win_compact`, `bar_header`, `com_close` | `win_tooltip:[10, 10, 10, 10]`, `win_msgbox:[6, 6, 6, 6]`, `win_compact:[18, 18, 18, 18]` | `RuntimePvpModals / RuntimeSystemsModals / SilkroadTheme` |

---

## 2. Complete Sprite Catalog (`ui/sro_resinfo/` — 109 Verified PNGs)

| ID | Pack Path | Size | Border `[L,B,R,T]` | Source Asset | ResInfo File | Category | Min Touch |
| --- | --- | ---: | --- | --- | --- | --- | ---: |
| `win_main` | `ui/sro_resinfo/v43_win_main.png` | `256×256` | `[44, 44, 44, 44]` | `Media/interface/frame/game_window_*.png` | `ginterface.txt` | `windows` | — |
| `win_sub` | `ui/sro_resinfo/v43_win_sub.png` | `224×224` | `[26, 26, 26, 26]` | `Media/interface/frame/frame_sub_*.png` | `ifplayerinfo.txt` | `windows` | — |
| `win_compact` | `ui/sro_resinfo/v43_win_compact.png` | `192×192` | `[18, 18, 18, 18]` | `Media/interface/frame/frameg01_wnd_*.png` | `ifparty.txt` | `windows` | — |
| `win_mall` | `ui/sro_resinfo/v43_win_mall.png` | `256×256` | `[42, 50, 42, 70]` | `Media/interface/frame/mall_wnd_*.png` | `ifnewitemmall.txt` | `mall` | — |
| `win_inv` | `ui/sro_resinfo/v43_win_inv.png` | `192×192` | `[18, 18, 18, 18]` | `Media/interface/inventory/int_window_*.png` | `ifinventory.txt` | `inventory` | — |
| `win_tooltip` | `ui/sro_resinfo/v43_win_tooltip.png` | `128×128` | `[10, 10, 10, 10]` | `Media/interface/frame/frame_tooltip_*.png` | `ifslotwithhelp.txt` | `tooltip` | — |
| `win_msgbox` | `ui/sro_resinfo/v43_win_msgbox.png` | `128×128` | `[6, 6, 6, 6]` | `Media/interface/frame/frame_msg_*.png` | `ifmessagebox.txt` | `dialog` | — |
| `opt_inner` | `ui/sro_resinfo/v43_opt_inner.png` | `160×160` | `[22, 26, 22, 30]` | `Media/interface/option/opt_inner_box_*.png` | `ifoption.txt` | `settings` | — |
| `action_bar` | `ui/sro_resinfo/v43_action_bar.png` | `128×88` | `[14, 14, 14, 14]` | `Media/interface/frame/frame_g_action_*.png` | `ifaction.txt` | `hud` | — |
| `quickbar_frame` | `ui/sro_resinfo/v43_quickbar_frame.png` | `128×104` | `[22, 22, 22, 22]` | `Media/interface/frame/ub_new_wnd_*.png` | `ifextquickslot.txt` | `hud` | — |
| `chat_bg` | `ui/sro_resinfo/v43_chat_bg.png` | `128×128` | `[6, 6, 6, 6]` | `Media/interface/frame/frame_msg_*.png` | `ifchatmodule.txt` | `hud` | — |
| `bar_header` | `ui/sro_resinfo/v43_bar_header.png` | `160×24` | `[6, 6, 6, 6]` | `Media/interface/ifcommon/com_bar01select_mid.png` | `ginterface.txt` | `windows` | — |
| `bar_input` | `ui/sro_resinfo/v43_bar_input.png` | `160×24` | `[6, 6, 6, 6]` | `Media/interface/ifcommon/com_bar03_mid.png` | `pstitle.txt` | `common` | — |
| `bar_gold` | `ui/sro_resinfo/v43_bar_gold.png` | `160×24` | `[14, 6, 14, 6]` | `Media/interface/ifcommon/com_bar02_mid.png` | `ifinventory.txt` | `inventory` | — |
| `mm_bezel` | `ui/sro_resinfo/v43_mm_bezel.png` | `256×256` | `[0, 0, 0, 0]` | `Media/interface/minimap/mm_window.png` | `ifminimap.txt` | `hud` | — |
| `login_window` | `ui/sro_resinfo/outer_login_window.png` | `288×140` | `[18, 18, 18, 18]` | `Media/interface/outer/login_window.png` | `pstitle.txt` | `startup` | — |
| `login_server_box` | `ui/sro_resinfo/outer_server_box.png` | `153×183` | `[16, 16, 16, 16]` | `Media/interface/outer/login_chanel_window_01.png` | `pstitle.txt` | `startup` | — |
| `login_server_list` | `ui/sro_resinfo/outer_server_list.png` | `178×270` | `[16, 16, 16, 16]` | `Media/interface/outer/login_chanel_window_02.png` | `pstitle.txt` | `startup` | — |
| `outer_server_select` | `ui/sro_resinfo/outer_server_select.png` | `204×20` | `[8, 4, 8, 4]` | `Media/interface/outer/server_select.png` | `pstitle.txt` | `startup` | 44px |
| `outer_btn` | `ui/sro_resinfo/outer_btn.png` | `91×40` | `[12, 8, 12, 8]` | `Media/interface/outer/button.png` | `pstitle.txt` | `startup` | 48px |
| `outer_btn_focus` | `ui/sro_resinfo/outer_btn_focus.png` | `91×40` | `[12, 8, 12, 8]` | `Media/interface/outer/button_focus.png` | `pstitle.txt` | `startup` | 48px |
| `outer_btn_press` | `ui/sro_resinfo/outer_btn_press.png` | `91×40` | `[12, 8, 12, 8]` | `Media/interface/outer/button_press.png` | `pstitle.txt` | `startup` | 48px |
| `cs_customize` | `ui/sro_resinfo/outer_customize_window.png` | `264×316` | `[18, 18, 18, 18]` | `Media/interface/outer/customize_window.png` | `pscharactercreatechina.txt` | `charcreate` | — |
| `cs_info_card` | `ui/sro_resinfo/outer_explain_02.png` | `220×236` | `[18, 18, 18, 18]` | `Media/interface/outer/explain-window_02.png` | `pscharacterselect.txt` | `charselect` | — |
| `cs_delete_wnd` | `ui/sro_resinfo/outer_delete_window.png` | `328×92` | `[16, 12, 16, 12]` | `Media/interface/outer/delete_time_window.png` | `pscharacterselect.txt` | `charselect` | — |
| `cs_arrow_l` | `ui/sro_resinfo/outer_bigarrow_l.png` | `56×48` | `[0, 0, 0, 0]` | `Media/interface/outer/bigarrow_left.png` | `pscharacterselect.txt` | `charselect` | 48px |
| `cs_arrow_r` | `ui/sro_resinfo/outer_bigarrow_r.png` | `56×48` | `[0, 0, 0, 0]` | `Media/interface/outer/bigarrow_right.png` | `pscharacterselect.txt` | `charselect` | 48px |
| `cs_man_on` | `ui/sro_resinfo/outer_man_on.png` | `72×28` | `[8, 4, 8, 4]` | `Media/interface/outer/man_on.png` | `pscharactercreatechina.txt` | `charcreate` | 44px |
| `cs_man_off` | `ui/sro_resinfo/outer_man_off.png` | `72×28` | `[8, 4, 8, 4]` | `Media/interface/outer/man_off.png` | `pscharactercreatechina.txt` | `charcreate` | 44px |
| `cs_woman_on` | `ui/sro_resinfo/outer_woman_on.png` | `72×28` | `[8, 4, 8, 4]` | `Media/interface/outer/woman_on.png` | `pscharactercreatechina.txt` | `charcreate` | 44px |
| `cs_woman_off` | `ui/sro_resinfo/outer_woman_off.png` | `72×28` | `[8, 4, 8, 4]` | `Media/interface/outer/woman_off.png` | `pscharactercreatechina.txt` | `charcreate` | 44px |
| `cs_back_card` | `ui/sro_resinfo/outer_back_image.png` | `408×556` | `[24, 24, 24, 24]` | `Media/interface/outer/back_image.png` | `pscharactercreatechina.txt` | `charcreate` | — |
| `loading_form` | `ui/sro_resinfo/loading_form.png` | `720×40` | `[24, 8, 24, 8]` | `Media/interface/loading/loading_form.png` | `pscharacterselect.txt` | `loading` | — |
| `loading_gauge` | `ui/sro_resinfo/loading_gauge.png` | `4×12` | `[1, 2, 1, 2]` | `Media/interface/loading/gauge_loading.png` | `pscharacterselect.txt` | `loading` | — |
| `loading_char` | `ui/sro_resinfo/loading_character.png` | `216×24` | `[0, 0, 0, 0]` | `Media/interface/loading/characterloading.png` | `pscharacterselect.txt` | `loading` | — |
| `pmi_bottom` | `ui/sro_resinfo/pmi_bottom_window.png` | `144×160` | `[0, 0, 0, 0]` | `Media/interface/playerminiinfo/pmi_bottom_window.png` | `ifplayerminiinfo.txt` | `hud` | — |
| `pmi_hp` | `ui/sro_resinfo/pmi_hp.png` | `124×12` | `[2, 2, 2, 2]` | `Media/interface/playerminiinfo/pmi_hp.png` | `ifplayerminiinfo.txt` | `hud` | — |
| `pmi_mp` | `ui/sro_resinfo/pmi_mp.png` | `124×12` | `[2, 2, 2, 2]` | `Media/interface/playerminiinfo/pmi_mp.png` | `ifplayerminiinfo.txt` | `hud` | — |
| `pmi_zerk_btn` | `ui/sro_resinfo/pmi_jahwan_button.png` | `20×20` | `[0, 0, 0, 0]` | `Media/interface/playerminiinfo/pmi_jahwan_button.png` | `ifplayerminiinfo.txt` | `hud` | 44px |
| `pmi_zerk_face` | `ui/sro_resinfo/pmi_jahwan_face.png` | `48×48` | `[0, 0, 0, 0]` | `Media/interface/playerminiinfo/pmi_jahwan_face.png` | `ifplayerminiinfo.txt` | `hud` | — |
| `tw_type1` | `ui/sro_resinfo/tw_type1.png` | `200×72` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_type1.png` | `iftargetwindow.txt` | `hud` | — |
| `tw_type2` | `ui/sro_resinfo/tw_type2.png` | `200×100` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_type2.png` | `iftw_player.txt` | `hud` | — |
| `tw_hp` | `ui/sro_resinfo/tw_hp.png` | `168×4` | `[2, 1, 2, 1]` | `Media/interface/targetwindow/tw_hp.png` | `iftargetwindow.txt` | `hud` | — |
| `tw_mp` | `ui/sro_resinfo/tw_mp.png` | `168×4` | `[2, 1, 2, 1]` | `Media/interface/targetwindow/tw_mp.png` | `iftargetwindow.txt` | `hud` | — |
| `tw_hp_npc` | `ui/sro_resinfo/tw_hp_npc.png` | `208×4` | `[2, 1, 2, 1]` | `Media/interface/targetwindow/tw_hp_npc.png` | `iftargetwindow.txt` | `hud` | — |
| `tw_ico_normal` | `ui/sro_resinfo/tw_icon_normal.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_icon_normal.png` | `iftw_commonenemy.txt` | `hud` | — |
| `tw_ico_champ` | `ui/sro_resinfo/tw_icon_champion.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_icon_champion.png` | `iftw_commonenemy.txt` | `hud` | — |
| `tw_ico_giant` | `ui/sro_resinfo/tw_icon_giant.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_icon_giant.png` | `iftw_commonenemy.txt` | `hud` | — |
| `tw_ico_elite` | `ui/sro_resinfo/tw_icon_elite.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_icon_elite.png` | `iftw_specialmob.txt` | `hud` | — |
| `tw_ico_unique` | `ui/sro_resinfo/tw_icon_unique.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/targetwindow/tw_icon_unique.png` | `iftw_specialmob.txt` | `hud` | — |
| `ub_exp` | `ui/sro_resinfo/ub_exp_bar.png` | `20×20` | `[2, 2, 2, 2]` | `Media/interface/underbar/ub_exp_bar.png` | `ifunderbar.txt` | `hud` | — |
| `ub_exp_50` | `ui/sro_resinfo/ub_exp_bar_50.png` | `20×20` | `[2, 2, 2, 2]` | `Media/interface/underbar/ub_exp_bar_50.png` | `ifunderbar.txt` | `hud` | — |
| `ub_menu_btn` | `ui/sro_resinfo/ub_menu_button.png` | `60×56` | `[0, 0, 0, 0]` | `Media/interface/underbar/ub_menu_button.png` | `ifunderbar.txt` | `hud` | 48px |
| `ub_mall_btn` | `ui/sro_resinfo/ub_mall_button.png` | `36×36` | `[0, 0, 0, 0]` | `Media/interface/underbar/ub_mall_button.png` | `ifunderbar.txt` | `hud` | 44px |
| `mm_map_btn` | `ui/sro_resinfo/mm_map_button.png` | `24×24` | `[0, 0, 0, 0]` | `Media/interface/minimap/mm_map_button.png` | `ifminimap.txt` | `hud` | 44px |
| `qsl_tile` | `ui/sro_resinfo/qsl_slot_tile.png` | `36×40` | `[4, 4, 4, 4]` | `Media/interface/quick_slot/qsl_hriz01_slot_tile.png` | `ifextquickslot.txt` | `hud` | 44px |
| `chat_tab_long` | `ui/sro_resinfo/chat_long_tab.png` | `100×20` | `[8, 4, 8, 4]` | `Media/interface/chattingwnd/chat_long_tab.png` | `ifchatmodule.txt` | `hud` | 44px |
| `chat_tab_re` | `ui/sro_resinfo/chat_re_tab.png` | `72×20` | `[8, 4, 8, 4]` | `Media/interface/chattingwnd/chat_re_tab.png` | `ifchatmodule.txt` | `hud` | 44px |
| `cast_wnd` | `ui/sro_resinfo/com_casting_window.png` | `192×36` | `[10, 6, 10, 6]` | `Media/interface/ifcommon/com_casting_window.png` | `ifdelayinfo.txt` | `hud` | — |
| `cast_return` | `ui/sro_resinfo/com_casting_gauge_return.png` | `184×8` | `[2, 2, 2, 2]` | `Media/interface/ifcommon/com_casting_gauge_return.png` | `ifdelayinfo.txt` | `hud` | — |
| `cast_skill` | `ui/sro_resinfo/com_casting_gauge_skill.png` | `184×8` | `[2, 2, 2, 2]` | `Media/interface/ifcommon/com_casting_gauge_skill.png` | `ifdelayinfo.txt` | `hud` | — |
| `com_btn` | `ui/sro_resinfo/com_button.png` | `76×24` | `[10, 6, 10, 6]` | `Media/interface/ifcommon/com_button.png` | `ifoption.txt` | `common` | 44px |
| `com_btn_press` | `ui/sro_resinfo/com_button_press.png` | `76×24` | `[10, 6, 10, 6]` | `Media/interface/ifcommon/com_button_press.png` | `ifoption.txt` | `common` | 44px |
| `com_btn_mid` | `ui/sro_resinfo/com_mid_button03.png` | `96×28` | `[12, 6, 12, 6]` | `Media/interface/ifcommon/com_mid_button03.png` | `ifworldmap.txt` | `common` | 46px |
| `com_btn_mid_press` | `ui/sro_resinfo/com_mid_button03_press.png` | `96×28` | `[12, 6, 12, 6]` | `Media/interface/ifcommon/com_mid_button03_press.png` | `ifworldmap.txt` | `common` | 46px |
| `com_tab_on` | `ui/sro_resinfo/com_tab_on.png` | `60×24` | `[8, 6, 8, 6]` | `Media/interface/ifcommon/com_tab_on.png` | `ifguild.txt` | `common` | 44px |
| `com_tab_off` | `ui/sro_resinfo/com_tab_off.png` | `60×24` | `[8, 6, 8, 6]` | `Media/interface/ifcommon/com_tab_off.png` | `ifguild.txt` | `common` | 44px |
| `com_tab2_on` | `ui/sro_resinfo/com_tab2_on.png` | `60×24` | `[8, 6, 8, 6]` | `Media/interface/ifcommon/com_tab2_on.png` | `ifoption.txt` | `common` | 44px |
| `com_tab2_off` | `ui/sro_resinfo/com_tab2_off.png` | `60×24` | `[8, 6, 8, 6]` | `Media/interface/ifcommon/com_tab2_off.png` | `ifoption.txt` | `common` | 44px |
| `com_close` | `ui/sro_resinfo/com_windowclose.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/ifcommon/com_windowclose.png` | `ginterface.txt` | `common` | 44px |
| `com_close_press` | `ui/sro_resinfo/com_windowclose_press.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/ifcommon/com_windowclose_press.png` | `ginterface.txt` | `common` | 44px |
| `com_money` | `ui/sro_resinfo/com_moneybutton.png` | `20×20` | `[0, 0, 0, 0]` | `Media/interface/ifcommon/com_moneybutton.png` | `ifinventory.txt` | `common` | — |
| `com_check_on` | `ui/sro_resinfo/com_check_on.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/ifcommon/com_checkbutton_on.png` | `ifoption.txt` | `common` | 36px |
| `com_check_off` | `ui/sro_resinfo/com_check_off.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/ifcommon/com_checkbutton_off.png` | `ifoption.txt` | `common` | 36px |
| `exc_box` | `ui/sro_resinfo/exc_box.png` | `108×20` | `[8, 4, 8, 4]` | `Media/interface/exchange/exc_box.png` | `ifexchange.txt` | `exchange` | — |
| `exc_line` | `ui/sro_resinfo/exc_line.png` | `8×116` | `[0, 0, 0, 0]` | `Media/interface/exchange/ch_line.png` | `ifexchange.txt` | `exchange` | — |
| `inv_downbox` | `ui/sro_resinfo/inv_downbox.png` | `176×28` | `[10, 6, 10, 6]` | `Media/interface/inventory/int_window_downbox.png` | `ifinventory.txt` | `inventory` | — |
| `str_slot_01` | `ui/sro_resinfo/str_slot_01.png` | `236×24` | `[10, 6, 10, 6]` | `Media/interface/store/str_slot_01.png` | `ifstorageroom.txt` | `storage` | — |
| `str_slot_02` | `ui/sro_resinfo/str_slot_02.png` | `52×20` | `[6, 4, 6, 4]` | `Media/interface/store/str_slot_02.png` | `ifstore.txt` | `shop` | — |
| `eq_rot_l` | `ui/sro_resinfo/eq_rot_l.png` | `28×16` | `[0, 0, 0, 0]` | `Media/interface/equipment/equip_rotate_left_button.png` | `ifequipment.txt` | `equipment` | 40px |
| `eq_rot_r` | `ui/sro_resinfo/eq_rot_r.png` | `28×16` | `[0, 0, 0, 0]` | `Media/interface/equipment/equip_rotate_right_button.png` | `ifequipment.txt` | `equipment` | 40px |
| `eq_rot_rst` | `ui/sro_resinfo/eq_rot_rst.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/equipment/equip_rotate_reset_button.png` | `ifequipment.txt` | `equipment` | 40px |
| `eq_tab_equip` | `ui/sro_resinfo/eq_tab_equip.png` | `40×40` | `[0, 0, 0, 0]` | `Media/interface/equipment/equip_slot_equipment_button.png` | `ifequipment.txt` | `equipment` | 44px |
| `eq_tab_avatar` | `ui/sro_resinfo/eq_tab_avatar.png` | `40×40` | `[0, 0, 0, 0]` | `Media/interface/equipment/equip_slot_avata_button.png` | `ifequipment.txt` | `equipment` | 44px |
| `alcm_plate` | `ui/sro_resinfo/alcm_reinforce.png` | `376×192` | `[0, 0, 0, 0]` | `Media/interface/alchemy/alcm_window_reinforcement.png` | `ifalchemybox.txt` | `alchemy` | — |
| `alcm_btn` | `ui/sro_resinfo/alcm_button.png` | `112×28` | `[14, 6, 14, 6]` | `Media/interface/alchemy/alcm_button.png` | `ifalchemyreinforce.txt` | `alchemy` | 48px |
| `gil_win01` | `ui/sro_resinfo/gil_windo01.png` | `588×108` | `[12, 10, 12, 10]` | `Media/interface/guild/gil_windo01.png` | `ifguild.txt` | `guild` | — |
| `gil_bar01` | `ui/sro_resinfo/gil_bar01.png` | `376×28` | `[10, 6, 10, 6]` | `Media/interface/guild/gil_bar01.png` | `ifguild.txt` | `guild` | — |
| `gil_row_sel` | `ui/sro_resinfo/gil_bar02_select.png` | `312×24` | `[8, 4, 8, 4]` | `Media/interface/guild/gil_bar02_select.png` | `ifguildmemberslot.txt` | `guild` | 44px |
| `gil_row_off` | `ui/sro_resinfo/gil_bar02_deselect.png` | `312×24` | `[8, 4, 8, 4]` | `Media/interface/guild/gil_bar02_deselect.png` | `ifguildmemberslot.txt` | `guild` | 44px |
| `gil_subj01` | `ui/sro_resinfo/gil_subj_button01.png` | `176×24` | `[8, 4, 8, 4]` | `Media/interface/guild/gil_subj_button01.png` | `ifguild.txt` | `guild` | — |
| `pt_box` | `ui/sro_resinfo/pt_box.png` | `140×12` | `[6, 3, 6, 3]` | `Media/interface/party/pt_box.png` | `ifparty.txt` | `party` | — |
| `pt_btn` | `ui/sro_resinfo/pt_button.png` | `44×20` | `[6, 4, 6, 4]` | `Media/interface/party/pt_button.png` | `ifparty.txt` | `party` | 44px |
| `pt_hp` | `ui/sro_resinfo/pt_hp.png` | `136×4` | `[2, 1, 2, 1]` | `Media/interface/party/pt_hp.png` | `ifparty.txt` | `party` | — |
| `pt_mp` | `ui/sro_resinfo/pt_mp.png` | `136×4` | `[2, 1, 2, 1]` | `Media/interface/party/pt_mp.png` | `ifparty.txt` | `party` | — |
| `stl_slot01` | `ui/sro_resinfo/stl_slot_01.png` | `308×28` | `[8, 6, 8, 6]` | `Media/interface/stall/stl_slot_01.png` | `ifstall.txt` | `stall` | — |
| `stl_slot03` | `ui/sro_resinfo/stl_slot_03.png` | `400×28` | `[8, 6, 8, 6]` | `Media/interface/stall/stl_slot_03.png` | `ifstall.txt` | `stall` | — |
| `stl_slot04` | `ui/sro_resinfo/stl_slot_04.png` | `96×24` | `[8, 4, 8, 4]` | `Media/interface/stall/stl_slot_04.png` | `ifstall.txt` | `stall` | — |
| `stl_title_btn` | `ui/sro_resinfo/stl_titlebutton.png` | `28×28` | `[0, 0, 0, 0]` | `Media/interface/stall/stl_titlebutton.png` | `ifstall.txt` | `stall` | 44px |
| `stl_word_btn` | `ui/sro_resinfo/stl_wordbutton.png` | `28×28` | `[0, 0, 0, 0]` | `Media/interface/stall/stl_wordbutton.png` | `ifstall.txt` | `stall` | 44px |
| `mall_btn` | `ui/sro_resinfo/mall_button.png` | `88×24` | `[10, 6, 10, 6]` | `Media/interface/mall/mall_button.png` | `ifnewitemmall.txt` | `mall` | 46px |
| `mall_btn_press` | `ui/sro_resinfo/mall_button_press.png` | `88×24` | `[10, 6, 10, 6]` | `Media/interface/mall/mall_button_press.png` | `ifnewitemmall.txt` | `mall` | 46px |
| `mall_char_wnd` | `ui/sro_resinfo/mall_charac_wnd.png` | `224×124` | `[12, 12, 12, 12]` | `Media/interface/mall/mall_charac_wnd.png` | `ifnewitemmall.txt` | `mall` | — |
| `opt_tab_on` | `ui/sro_resinfo/opt_game_tab_on.png` | `120×28` | `[10, 6, 10, 6]` | `Media/interface/option/opt_game_tab_on.png` | `ifoption.txt` | `settings` | 46px |
| `opt_tab_off` | `ui/sro_resinfo/opt_game_tab_off.png` | `120×28` | `[10, 6, 10, 6]` | `Media/interface/option/opt_game_tab_off.png` | `ifoption.txt` | `settings` | 46px |
| `opt_long_on` | `ui/sro_resinfo/opt_long_tab_on.png` | `120×24` | `[10, 6, 10, 6]` | `Media/interface/option/opt_long_tab_on.png` | `ifoption.txt` | `settings` | 46px |
| `opt_long_off` | `ui/sro_resinfo/opt_long_tab_off.png` | `120×24` | `[10, 6, 10, 6]` | `Media/interface/option/opt_long_tab_off.png` | `ifoption.txt` | `settings` | 46px |
| `opt_selbar` | `ui/sro_resinfo/opt_selectbar_1.png` | `176×24` | `[8, 4, 8, 4]` | `Media/interface/option/opt_selectbar_1.png` | `ifoption.txt` | `settings` | 44px |
| `wmap_world_btn` | `ui/sro_resinfo/wmap_button_world.png` | `16×16` | `[0, 0, 0, 0]` | `Media/interface/worldmap/wmap_button_world.png` | `ifworldmap.txt` | `worldmap` | 44px |

---

## 3. Run #42 Database & `server_dep` Data Bindings

| Source | Extracted File | Contents | Bound Server / Unity Module |
| --- | --- | --- | --- |
| `SRO_VT_SHARD._RefSkill` + `Media/server_dep/silkroad/textdata/skilldata*.txt` | `data/vsro_runtime_data_v42.json` (`vsro_core_systems_v42.zip`) | **`3,916` rows → `542` skill groups** (ranges, cast times, cooldowns, MP costs) | `WorldManager.GetSkillCastRange()`, auto-approach |
| `SRO_VT_SHARD._RefObjCommon` + `_RefObjItem` + `itemdata*.txt` | `data/vsro_runtime_data_v42.json` | **`22` potion recovery definitions** | `sistem_envanter.js` (`0.8s` CD), `WorldManager` Auto-Pot |
| `Media/interface/frpvp/*.png` | `ui/sro_pvp/frpvp_{red,blue,yellow,gray,black,frame01}.png` | **6 PvP Cape icons** | `sistem_pvp.js`, `RuntimePvpModals.BuildCapeModal()` |
| `Media/server_dep/silkroad/textdata/textdata_equip&skill.txt` | `data/skill_names_en.json` & `data/items_tooltip_catalog.json` | **3,703 English skill names + 2,860 item tooltips** | `GameCatalogs.cs` (zero `UnityEngine`!) |
| `Media/server_dep/silkroad/textdata/skilleffect.txt` + `base.glb` | `data/skill_vfx_anim_map.json` | **437 skill groups / 23 verified clips / 7 VFX archetypes** | `VfxManager.cs`, `WorldManager.SkillAnimLockUntil` |

---

## 4. Non-Regression & Copyright Hygiene
- **Zero Joymax / VDC-Net2E copyright assets** included (`copyright`, `logo*.png`, `blackbar_up_18*` strictly rejected by `build_v43_resinfo_ui.py`).
- **Zero stretched small tile blur**: all 11 composite window frames are pre-stitched 1:1 from Joymax 8-piece borders + `com_bg_tile_{a,b,c}.png` (skipped pure-black `com_bg_tile_m.png`, `com_bar01`, `com_bar04`).
- **Zero `LayoutGroup`, `ContentSizeFitter`, `ScrollRect`, `Mask`, or `RectMask2D`** components added anywhere.
- **Seamless fallback**: Dark Obsidian + silver/gold frames stay active automatically until `ResInfoSkinLoader` finishes loading local cache.

---

## 5. Run #45 Bold Mobile Override Pack (`vsro_resinfo_ui_v45.zip`, `packs.json` v22)
- Calibrated **`29`** carved bronze/gold/stone 9-slice sprites specifically for **`Image.type = Sliced` + `Image.pixelsPerUnitMultiplier = 0.40f`** (`2.5×` thicker ornamental borders on high-DPI phones!):
  - **Frames**: `win_main` (`game_window` filigree gold scrollwork + `com_bg_tile_k`), `win_sub` (`sframe_wnd`), `win_inv` (`int_window`), `win_compact` (`frameg_wnd`), `win_mall` (`mall_wnd`), `win_tooltip` (`frame_tooltip`), `win_msgbox` (`frame_msg`), `cs_info_card` (`frame_sub`), `chat_bg` (`frameg01_wnd`), `action_bar` (`frame_g_action`), `opt_inner` (`opt_inner_box`).
  - **Controls**: `header_slate` (`sframe_wnd_mid_up`), `header_bronze` (`mgame_wnd_mid_up`), `slot_frame` / `slot_selected` (`com_close_icon_box`), `input_bar` / `gold_bar` (`com_bar02`), `btn_gold`/`btn_gold_press` (`com_mid_button03`), `btn_dark`/`btn_dark_press`/`btn_red`/`btn_red_press` (`com_button`), `tab_on`/`tab_off` (`com_tab_on/off` teal-cyan & slate), `btn_close`/`btn_close_press` (`com_windowclose`).
- **Bound Entry**: `ResInfoSkinLoader.EnsureLoadedV45Async()` → `SilkroadTheme.LoadMediaPk2SpritesAsync()` → `RuntimeUI.ApplyResInfoSkins()` & `ApplyRoleSkin()`.
