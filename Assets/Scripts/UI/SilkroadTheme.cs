using UnityEngine;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Procedural high-craft Silkroad UI Theme Engine (SROM Arabia / JOB SRO style).
    /// Generates crisp, anti-aliased, 9-sliced ornate gold/obsidian/glossy UI sprites once at startup.
    /// Zero external shader dependencies, zero asset bloat, 100% Android IL2CPP safe.
    /// </summary>
    public static class SilkroadTheme
    {
        private static bool _initialized;

        // Authentic PC vSRO 1.188 Joymax Bronze / Charcoal / Gold palette (zero flat navy!)
        public static readonly Color GoldBright = new Color(1.00f, 0.843f, 0.439f, 1f);     // #FFD770
        public static readonly Color GoldMain = new Color(0.784f, 0.635f, 0.290f, 1f);       // #C8A24A
        public static readonly Color GoldAccent = new Color(0.902f, 0.765f, 0.416f, 1f);     // #E6C36A
        public static readonly Color GoldDark = new Color(0.42f, 0.31f, 0.14f, 1f);
        public static readonly Color ObsidianTop = new Color(0.110f, 0.090f, 0.067f, 0.96f); // #1C1711
        public static readonly Color ObsidianBot = new Color(0.078f, 0.067f, 0.051f, 0.97f); // #14110D
        public static readonly Color BronzePanelDeep = new Color(0.141f, 0.114f, 0.082f, 0.96f); // #241D15
        public static readonly Color CrimsonHp = new Color(0.84f, 0.15f, 0.14f, 1f);
        public static readonly Color SapphireMp = new Color(0.14f, 0.44f, 0.86f, 1f);
        public static readonly Color EmeraldExp = new Color(0.30f, 0.80f, 0.34f, 1f);
        public static readonly Color IvoryText = new Color(0.949f, 0.902f, 0.788f, 1f);      // #F2E6C9
        public static readonly Color MutedText = new Color(0.74f, 0.68f, 0.56f, 1f);
        public static readonly Color BlueMagicOpt = new Color(0.431f, 0.776f, 1.00f, 1f);    // #6EC6FF
        public static readonly Color SealGold = new Color(1.00f, 0.878f, 0.400f, 1f);        // #FFE066
        public static readonly Color CrimsonAlert = new Color(1.00f, 0.361f, 0.361f, 1f);    // #FF5C5C
        public static readonly Color NpcGreen = new Color(0.50f, 0.95f, 0.64f, 1f);
        public static readonly Color ShadowBlack = new Color(0.02f, 0.01f, 0f, 0.92f);

        // Cached sprites
        public static Sprite OrnatePanelSprite { get; private set; }
        public static Sprite OrnateHeaderSprite { get; private set; }
        public static Sprite GoldButtonSprite { get; private set; }
        public static Sprite GoldButtonPressSprite { get; private set; }
        public static Sprite DarkButtonSprite { get; private set; }
        public static Sprite RedButtonSprite { get; private set; }
        public static Sprite RedButtonPressSprite { get; private set; }
        public static Sprite TabActiveSprite { get; private set; }
        public static Sprite TabIdleSprite { get; private set; }
        public static Sprite InputBoxSprite { get; private set; }
        public static Sprite CloseButtonSprite { get; private set; }
        public static Sprite CloseButtonPressSprite { get; private set; }
        public static bool UsingMediaV30Skins { get; private set; }

        // Run #31 Unified v31 Media.pk2 UI sprites
        public static Sprite EquipBgSprite { get; private set; }
        public static Sprite AlchemyBgSprite { get; private set; }
        public static Sprite TooltipBgSprite { get; private set; }
        public static Sprite ChatBgSprite { get; private set; }
        public static Sprite ExpFillSprite { get; private set; }
        public static Sprite GoldBadgeSprite { get; private set; }
        public static Sprite TitleRibbonSprite { get; private set; }
        public static Sprite MallFrameSprite { get; private set; }
        public static bool UsingMediaV31Skins { get; private set; }

        // Run #32 Media.pk2 Social/Chat/Fortress/Macro sprites
        public static Sprite ChatDarkBgSprite { get; private set; }
        public static Sprite IcoGuildSprite { get; private set; }
        public static Sprite IcoPartySprite { get; private set; }
        public static Sprite IcoTradeSprite { get; private set; }
        public static Sprite IcoStallSprite { get; private set; }
        public static Sprite IcoQuestSprite { get; private set; }
        public static Sprite IcoFortressSprite { get; private set; }
        public static Sprite IcoMacroSprite { get; private set; }
        public static bool UsingMediaV32Skins { get; private set; }

        // Run #34 Complete PC vSRO 1.188 Media.pk2/interface/ Overhaul sprites
        public static Sprite PanelInnerSprite { get; private set; }
        public static Sprite SubboxSprite { get; private set; }
        public static Sprite DividerSprite { get; private set; }
        public static Sprite SlotEquipSprite { get; private set; }
        public static Sprite DarkButtonPressSprite { get; private set; }
        public static Sprite CharSheetBgSprite { get; private set; }
        public static Sprite InvGoldBarSprite { get; private set; }
        public static Sprite AlchemyPlateSprite { get; private set; }
        public static Sprite SkillTreeBgSprite { get; private set; }
        public static Sprite SkillSlotSprite { get; private set; }
        public static Sprite ExpBarFrameSprite { get; private set; }
        public static Sprite SkillWheelSlotSprite { get; private set; }
        public static Sprite LoginCardSprite { get; private set; }
        public static bool UsingMediaV34Skins { get; private set; }

        // Run #35 Raw Untouched Media.pk2/resinfo Authentic Joymax vSRO 1.188 UI sprites (Image.color = Color.white!)
        public static Sprite HeaderBronzeSprite { get; private set; }
        public static Sprite QuickSlotSprite { get; private set; }
        public static Sprite MoneyButtonSprite { get; private set; }
        public static Sprite AlchemyBtnSprite { get; private set; }
        public static Sprite AlchemySlotSprite { get; private set; }
        public static Sprite AlchemySlotClosedSprite { get; private set; }
        public static Sprite StallSlotSprite { get; private set; }
        public static Sprite StallSlotWideSprite { get; private set; }
        public static Sprite StallSlotPriceSprite { get; private set; }
        public static Sprite StallTitleBtnSprite { get; private set; }
        public static Sprite StallWordBtnSprite { get; private set; }
        public static Sprite StallTitleIconSprite { get; private set; }
        public static Sprite StallBannerSprite { get; private set; }
        public static Sprite StallBarBtnSprite { get; private set; }
        public static Sprite PartyBoxSprite { get; private set; }
        public static Sprite PartyHpSprite { get; private set; }
        public static Sprite PartyMpSprite { get; private set; }
        public static Sprite PartySlotSprite { get; private set; }
        public static Sprite GuildBarSprite { get; private set; }
        public static Sprite SkillSlotBarSprite { get; private set; }
        public static Sprite MallMarkSprite { get; private set; }
        public static Sprite MallItemWndSprite { get; private set; }
        public static Sprite MallBtnSprite { get; private set; }
        public static Sprite MallSilkIconSprite { get; private set; }
        public static Sprite ExpBar50Sprite { get; private set; }
        public static bool UsingMediaV35Skins { get; private set; }

        // Run #36 Final 1:1 Authentic vSRO 1.188 UI Closure sprites (crisp pre-tiled, zero blur, Color.white!)
        public static Sprite PanelTiledDarkSprite { get; private set; }
        public static Sprite PanelTiledInnerSprite { get; private set; }
        public static Sprite SubboxTiledSprite { get; private set; }
        public static Sprite OuterBtnSprite { get; private set; }
        public static Sprite OuterBtnPressSprite { get; private set; }
        public static Sprite OuterRotateSprite { get; private set; }
        public static Sprite ExpBarUnderFrameSprite { get; private set; }
        public static Sprite TargetFrameV36Sprite { get; private set; }
        public static Sprite TargetHpV36Sprite { get; private set; }
        public static Sprite TargetHpNpcV36Sprite { get; private set; }
        public static Sprite TargetIcoNormal { get; private set; }
        public static Sprite TargetIcoChampion { get; private set; }
        public static Sprite TargetIcoGiant { get; private set; }
        public static Sprite TargetIcoElite { get; private set; }
        public static Sprite TargetIcoUnique { get; private set; }
        public static Sprite HitcountCritSprite { get; private set; }
        public static Sprite HitcountBlockSprite { get; private set; }
        public static Sprite NoticeBgSprite { get; private set; }
        public static Sprite JanganWorldMapSprite { get; private set; }
        public static Sprite EqWeaponSil { get; private set; }
        public static Sprite EqShieldSil { get; private set; }
        public static Sprite EqHelmSil { get; private set; }
        public static Sprite EqShoulderSil { get; private set; }
        public static Sprite EqMailSil { get; private set; }
        public static Sprite EqGauntletSil { get; private set; }
        public static Sprite EqPantsSil { get; private set; }
        public static Sprite EqBootsSil { get; private set; }
        public static Sprite EqEarringSil { get; private set; }
        public static Sprite EqNecklaceSil { get; private set; }
        public static Sprite EqLRingSil { get; private set; }
        public static Sprite EqRRingSil { get; private set; }
        public static Sprite EqDressSil { get; private set; }
        public static Sprite ElsaidyTitleSprite { get; private set; }
        public static bool UsingMediaV36Skins { get; private set; }

        // Run #38 JOB SRO Mobile + Complete 5-PK2 Master Extract sprites
        public static Sprite CircleRingSprite { get; private set; }
        public static Sprite CircleRingGoldSprite { get; private set; }
        public static Sprite CircleRingBtnSprite { get; private set; }
        public static Sprite CircleDiscSprite { get; private set; }
        public static Sprite BlackSilverFrameSprite { get; private set; }
        public static Sprite SlotSilverSprite { get; private set; }
        public static Sprite SlotSilverSelSprite { get; private set; }
        public static Sprite NavyTooltipBgSprite { get; private set; }
        public static Sprite BtnGoldSlimSprite { get; private set; }
        public static Sprite ParchmentHeaderSprite { get; private set; }
        public static Sprite AtkSwordsSprite { get; private set; }
        public static Sprite ChatBubbleSprite { get; private set; }
        public static Sprite UniquePinSprite { get; private set; }
        public static Sprite AlcmWindowV38Sprite { get; private set; }
        public static Sprite AlcmLampV38Sprite { get; private set; }
        public static Sprite AlcmSlotOpenV38Sprite { get; private set; }
        public static Sprite AlcmSlotClosedV38Sprite { get; private set; }
        public static Sprite AlcmBtnV38Sprite { get; private set; }
        public static Sprite RotLeftSprite { get; private set; }
        public static Sprite RotRightSprite { get; private set; }
        public static Sprite RotResetSprite { get; private set; }
        public static Sprite TabAvatarV38Sprite { get; private set; }
        public static Sprite TabEquipV38Sprite { get; private set; }
        public static Sprite CosWindowV38Sprite { get; private set; }
        public static Sprite IcoCharV38 { get; private set; }
        public static Sprite IcoInvV38 { get; private set; }
        public static Sprite IcoSkillV38 { get; private set; }
        public static Sprite IcoQuestV38 { get; private set; }
        public static Sprite IcoPartyV38 { get; private set; }
        public static Sprite IcoActionV38 { get; private set; }
        public static Sprite IcoMallV38 { get; private set; }
        public static Sprite IcoMenuV38 { get; private set; }
        public static Sprite IcoAlchemyV38 { get; private set; }
        public static Sprite JoystickRingV40Sprite { get; private set; }
        public static Sprite JoystickEV40Sprite { get; private set; }
        public static bool UsingMediaV38Skins { get; private set; }

        // Run #43 Authentic ResInfo & Media/interface Engine sprites (vsro_resinfo_ui_v43_r2.zip)
        public static Sprite ResInfoWinMainSprite { get; private set; }
        public static Sprite ResInfoWinSubSprite { get; private set; }
        public static Sprite ResInfoWinCompactSprite { get; private set; }
        public static Sprite ResInfoWinMallSprite { get; private set; }
        public static Sprite ResInfoWinInvSprite { get; private set; }
        public static Sprite ResInfoWinTooltipSprite { get; private set; }
        public static Sprite ResInfoWinMsgboxSprite { get; private set; }
        public static Sprite ResInfoOptInnerSprite { get; private set; }
        public static Sprite ResInfoActionBarSprite { get; private set; }
        public static Sprite ResInfoQuickbarFrameSprite { get; private set; }
        public static Sprite ResInfoBarGoldSprite { get; private set; }
        public static Sprite ResInfoChatBgSprite { get; private set; }
        public static Sprite ResInfoLoadingFrameSprite { get; private set; }
        public static Sprite ResInfoLoadingFillSprite { get; private set; }
        public static Sprite ResInfoMinimapBezelSprite { get; private set; }
        public static Sprite ResInfoCsInfoCardSprite { get; private set; }
        public static bool UsingResInfoV43Skins { get; private set; }
        public static bool UsingResInfoV45Skins { get; private set; }
        public static Sprite GlossyBarSprite { get; private set; }
        public static Sprite GlossyBarTrackSprite { get; private set; }
        public static Sprite OrnateCircleMedallionSprite { get; private set; }
        public static Sprite OrnateCirclePlateSprite { get; private set; }
        public static Sprite OrnateSlotSprite { get; private set; }
        public static Sprite OrnateSlotSelectedSprite { get; private set; }
        public static Sprite ZerkOrbEmptySprite { get; private set; }
        public static Sprite ZerkOrbLitSprite { get; private set; }
        public static Sprite ChatFadeSprite { get; private set; }
        public static Sprite CrispCircleSprite { get; private set; }
        public static Sprite ThinRingSprite { get; private set; }
        public static Sprite PlayerArrowSprite { get; private set; }
        public static Sprite SpotlightBgSprite { get; private set; }
        public static Sprite TranslucentPillSprite { get; private set; }

        // Authentic Media.pk2 sprites (loaded async from ui/sro_ui/ with seamless procedural fallbacks)
        public static Sprite MediaPlayerFrameSprite { get; private set; }
        public static Sprite MediaTargetFrameSprite { get; private set; }
        public static Sprite MediaTargetHpSprite { get; private set; }
        public static Sprite MediaTargetHpNpcSprite { get; private set; }
        public static Sprite MediaPlayerHpSprite { get; private set; }
        public static Sprite MediaPlayerMpSprite { get; private set; }
        public static Sprite MediaZerkEmptySprite { get; private set; }
        public static Sprite MediaZerkLitSprite { get; private set; }
        public static Sprite MediaLoginBoxSprite { get; private set; }
        public static Sprite MediaLoginBtnSprite { get; private set; }

        // Run #27 authentic Media.pk2 ui/sro_menu/ sprites
        public static Sprite MenuCharacterSprite { get; private set; }
        public static Sprite MenuInventorySprite { get; private set; }
        public static Sprite MenuSkillSprite { get; private set; }
        public static Sprite MenuAlchemySprite { get; private set; }
        public static Sprite MenuStorageSprite { get; private set; }
        public static Sprite MenuPetsSprite { get; private set; }
        public static Sprite MenuHorseSprite { get; private set; }
        public static Sprite MenuUniqueSprite { get; private set; }
        public static Sprite MenuAutoSprite { get; private set; }
        public static Sprite MenuMallSprite { get; private set; }
        public static Sprite MenuMapSprite { get; private set; }
        public static Sprite MenuReturnSprite { get; private set; }
        public static Sprite MenuBerserkSprite { get; private set; }
        public static Sprite MenuNpcSprite { get; private set; }
        public static Sprite MenuSleepSprite { get; private set; }
        public static Sprite MenuSettingsSprite { get; private set; }
        public static Sprite MenuLogoutSprite { get; private set; }
        public static Sprite AlcmSlotOpenSprite { get; private set; }
        public static Sprite AlcmEffectSuccessSprite { get; private set; }
        public static Sprite AlcmEffectFailSprite { get; private set; }
        public static Sprite DeathBannerSprite { get; private set; }
        public static Sprite OuterArrowLeftSprite { get; private set; }
        public static Sprite OuterArrowRightSprite { get; private set; }
        public static Sprite OuterBlackbarUpSprite { get; private set; }
        public static Sprite OuterBlackbarDownSprite { get; private set; }
        public static Sprite ReturnGaugeSprite { get; private set; }
        public static Sprite ReturnGaugeBrightSprite { get; private set; }
        private static bool _mediaLoadStarted;

        public static async void LoadMediaPk2SpritesAsync(Elsaidy.Sro.World.AssetCacheManager cache, System.Action onLoaded = null, bool forceReload = false)
        {
            if (cache == null) return;
            if (!forceReload && _mediaLoadStarted && UsingResInfoV45Skins) return;
            _mediaLoadStarted = true;
            try
            {
                // Run #30 Global Media.pk2 9-slice window/header/button/tab/close/input skins
                var v30Win = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_window_frame.png", new Vector4(42, 42, 42, 42));
                var v30Hdr = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_header_bar.png", new Vector4(6, 4, 6, 4));
                var v30Slot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_slot_frame.png", new Vector4(6, 4, 6, 4));
                var v30SlotSel = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_slot_selected.png", new Vector4(6, 4, 6, 4));
                var v30Inp = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_input_box.png", new Vector4(6, 4, 6, 4));
                var v30BtnPri = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_btn_primary.png", new Vector4(10, 6, 10, 6));
                var v30BtnPriP = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_btn_primary_press.png", new Vector4(10, 6, 10, 6));
                var v30BtnDark = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_login_btn.png", new Vector4(8, 6, 8, 6));
                var v30BtnRed = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_btn_red.png", new Vector4(8, 6, 8, 6));
                var v30BtnRedP = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_btn_red_press.png", new Vector4(8, 6, 8, 6));
                var v30TabOn = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_tab_on.png", new Vector4(10, 6, 10, 6));
                var v30TabOff = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v30_tab_off.png", new Vector4(10, 6, 10, 6));
                var v30Close = await cache.LoadSpriteAsync("ui/sro_ui/v30_btn_close.png");
                var v30CloseP = await cache.LoadSpriteAsync("ui/sro_ui/v30_btn_close_press.png");

                if (v30Win != null) { OrnatePanelSprite = v30Win; UsingMediaV30Skins = true; }
                if (v30Hdr != null) OrnateHeaderSprite = v30Hdr;
                if (v30Slot != null) OrnateSlotSprite = v30Slot;
                if (v30SlotSel != null) OrnateSlotSelectedSprite = v30SlotSel;
                if (v30Inp != null) InputBoxSprite = v30Inp;
                if (v30BtnPri != null) GoldButtonSprite = v30BtnPri;
                if (v30BtnPriP != null) GoldButtonPressSprite = v30BtnPriP;
                if (v30BtnDark != null) DarkButtonSprite = v30BtnDark;
                if (v30BtnRed != null) RedButtonSprite = v30BtnRed;
                if (v30BtnRedP != null) RedButtonPressSprite = v30BtnRedP;
                if (v30TabOn != null) TabActiveSprite = v30TabOn;
                if (v30TabOff != null) TabIdleSprite = v30TabOff;
                if (v30Close != null) CloseButtonSprite = v30Close;
                if (v30CloseP != null) CloseButtonPressSprite = v30CloseP;

                var pmi = await cache.LoadSpriteAsync("ui/sro_ui/pmi_window.png");
                if (pmi != null) MediaPlayerFrameSprite = pmi;
                var php = await cache.LoadSpriteAsync("ui/sro_ui/pmi_hp.png");
                if (php != null) MediaPlayerHpSprite = php;
                var pmp = await cache.LoadSpriteAsync("ui/sro_ui/pmi_mp.png");
                if (pmp != null) MediaPlayerMpSprite = pmp;
                var zEmpty = await cache.LoadSpriteAsync("ui/sro_ui/pmi_jahwan.png");
                if (zEmpty != null) MediaZerkEmptySprite = zEmpty;
                var zLit = await cache.LoadSpriteAsync("ui/sro_ui/pmi_jahwan_orb_single.png");
                if (zLit == null) zLit = await cache.LoadSpriteAsync("ui/sro_ui/pmi_jahwan_glow_single.png");
                if (zLit != null) MediaZerkLitSprite = zLit;
                var tw = await cache.LoadSpriteAsync("ui/sro_ui/tw_type1.png");
                if (tw != null) MediaTargetFrameSprite = tw;
                var twhp = await cache.LoadSpriteAsync("ui/sro_ui/tw_hp.png");
                if (twhp != null) MediaTargetHpSprite = twhp;
                var twnpc = await cache.LoadSpriteAsync("ui/sro_ui/tw_hp_npc.png");
                if (twnpc != null) MediaTargetHpNpcSprite = twnpc;
                var lw = await cache.LoadSpriteAsync("ui/sro_ui/login_window.png");
                if (lw != null) MediaLoginBoxSprite = lw;
                var lb = await cache.LoadSpriteAsync("ui/sro_ui/login_btn.png");
                if (lb != null) MediaLoginBtnSprite = lb;

                // Run #27 ui/sro_menu/ icons & frames
                MenuCharacterSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_character.png") ?? MenuCharacterSprite;
                MenuInventorySprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_inventory.png") ?? MenuInventorySprite;
                MenuSkillSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_skill.png") ?? MenuSkillSprite;
                MenuAlchemySprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_alchemy.png") ?? MenuAlchemySprite;
                MenuStorageSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_storage.png") ?? MenuStorageSprite;
                MenuPetsSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_pets.png") ?? MenuPetsSprite;
                MenuHorseSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_horse.png") ?? MenuHorseSprite;
                MenuUniqueSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_unique.png") ?? MenuUniqueSprite;
                MenuAutoSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_auto.png") ?? MenuAutoSprite;
                MenuMallSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_mall.png") ?? MenuMallSprite;
                MenuMapSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_map.png") ?? MenuMapSprite;
                MenuReturnSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_return.png") ?? MenuReturnSprite;
                MenuBerserkSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_berserk.png") ?? MenuBerserkSprite;
                MenuNpcSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_npc.png") ?? MenuNpcSprite;
                MenuSleepSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_sleep.png") ?? MenuSleepSprite;
                MenuSettingsSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_settings.png") ?? MenuSettingsSprite;
                MenuLogoutSprite = await cache.LoadSpriteAsync("ui/sro_menu/menu_logout.png") ?? MenuLogoutSprite;
                AlcmSlotOpenSprite = await cache.LoadSpriteAsync("ui/sro_menu/alcm_slot_open.png") ?? AlcmSlotOpenSprite;
                AlcmEffectSuccessSprite = await cache.LoadSpriteAsync("ui/sro_menu/alcm_effect_success.png") ?? AlcmEffectSuccessSprite;
                AlcmEffectFailSprite = await cache.LoadSpriteAsync("ui/sro_menu/alcm_effect_fail.png") ?? AlcmEffectFailSprite;
                DeathBannerSprite = await cache.LoadSpriteAsync("ui/sro_menu/death_banner.png") ?? DeathBannerSprite;
                OuterArrowLeftSprite = await cache.LoadSpriteAsync("ui/sro_menu/outer_arrow_left.png") ?? OuterArrowLeftSprite;
                OuterArrowRightSprite = await cache.LoadSpriteAsync("ui/sro_menu/outer_arrow_right.png") ?? OuterArrowRightSprite;
                OuterBlackbarUpSprite = await cache.LoadSpriteAsync("ui/sro_menu/outer_blackbar_up.png") ?? OuterBlackbarUpSprite;
                OuterBlackbarDownSprite = await cache.LoadSpriteAsync("ui/sro_menu/outer_blackbar_down.png") ?? OuterBlackbarDownSprite;
                ReturnGaugeSprite = await cache.LoadSpriteAsync("ui/sro_menu/return_gauge.png") ?? ReturnGaugeSprite;
                ReturnGaugeBrightSprite = await cache.LoadSpriteAsync("ui/sro_menu/return_gauge_bright.png") ?? ReturnGaugeBrightSprite;

                // Run #31 Unified v31 Media.pk2 overrides (loaded LAST so circular Zerk orbs & golden arrows ALWAYS win!)
                var z31Empty = await cache.LoadSpriteAsync("ui/sro_ui/v31_zerk_orb_empty.png");
                var z31Full = await cache.LoadSpriteAsync("ui/sro_ui/v31_zerk_orb_full.png");
                if (z31Empty != null) { ZerkOrbEmptySprite = z31Empty; MediaZerkEmptySprite = z31Empty; }
                if (z31Full != null) { ZerkOrbLitSprite = z31Full; MediaZerkLitSprite = z31Full; UsingMediaV31Skins = true; }

                EquipBgSprite = await cache.LoadSpriteAsync("ui/sro_ui/v31_equip_bg.png") ?? EquipBgSprite;
                AlchemyBgSprite = await cache.LoadSpriteAsync("ui/sro_ui/v31_alchemy_bg.png") ?? AlchemyBgSprite;
                TooltipBgSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v31_tooltip_bg.png", new Vector4(12, 12, 12, 12)) ?? TooltipBgSprite;
                ChatBgSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v31_chat_bg.png", new Vector4(8, 8, 8, 8)) ?? ChatBgSprite;
                ExpFillSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v31_exp_fill.png", new Vector4(4, 2, 4, 2)) ?? ExpFillSprite;
                GoldBadgeSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v31_gold_badge.png", new Vector4(8, 4, 8, 4)) ?? GoldBadgeSprite;
                TitleRibbonSprite = await cache.LoadSpriteAsync("ui/sro_ui/v31_title_ribbon.png") ?? TitleRibbonSprite;
                MallFrameSprite = await cache.LoadSpriteAsync("ui/sro_ui/v31_mall_frame.png") ?? MallFrameSprite;
                var a31L = await cache.LoadSpriteAsync("ui/sro_ui/v31_arrow_left.png");
                var a31R = await cache.LoadSpriteAsync("ui/sro_ui/v31_arrow_right.png");
                if (a31L != null) OuterArrowLeftSprite = a31L;
                if (a31R != null) OuterArrowRightSprite = a31R;

                // Run #32 Dark PC vSRO chat frame & social/fortress/macro icons (overrides light-grey v31_chat_bg)
                var c32 = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v32_chat_bg.png", new Vector4(6, 6, 6, 6));
                if (c32 != null) { ChatDarkBgSprite = c32; ChatBgSprite = c32; UsingMediaV32Skins = true; }
                IcoGuildSprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_guild.png") ?? IcoGuildSprite;
                IcoPartySprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_party.png") ?? IcoPartySprite;
                IcoTradeSprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_trade.png") ?? IcoTradeSprite;
                IcoStallSprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_stall.png") ?? IcoStallSprite;
                IcoQuestSprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_quest.png") ?? IcoQuestSprite;
                IcoFortressSprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_fortress.png") ?? IcoFortressSprite;
                IcoMacroSprite = await cache.LoadSpriteAsync("ui/sro_ui/v32_ico_macro.png") ?? IcoMacroSprite;

                // Run #34/#35: keep ONLY sharp button/tab/icon/special-window sprites — NEVER load blurry small tile panels!
                // (Removed v34/v35 win_frame, panel_inner, subbox, and slot_empty so blurry stretched panels can NEVER appear!)
                var v34SlotSel = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v34_slot_selected.png", new Vector4(8, 8, 8, 8));
                var v34SlotEq = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v34_slot_equip.png", new Vector4(6, 6, 6, 6));
                var v34CharBg = await cache.LoadSpriteAsync("ui/sro_ui/v34_char_sheet_bg.png");
                var v34SklSlot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v34_skill_slot.png", new Vector4(6, 6, 6, 6));
                if (v34SlotSel != null) { OrnateSlotSelectedSprite = v34SlotSel; UsingMediaV34Skins = true; }
                if (v34SlotEq != null) SlotEquipSprite = v34SlotEq;
                if (v34CharBg != null) { CharSheetBgSprite = v34CharBg; EquipBgSprite = v34CharBg; }
                if (v34SklSlot != null) SkillSlotSprite = v34SklSlot;

                // Run #35 RAW Untouched Media.pk2/resinfo Buttons, Tabs, Close, Stall, Alchemy, Mall, Wheel (always Color.white!)
                var v35Hdr = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_win_header.png", new Vector4(12, 4, 12, 4));
                var v35HdrBr = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_header_bronze.png", new Vector4(18, 6, 18, 6));
                var v35Div = await cache.LoadSpriteAsync("ui/sro_ui/v35_divider.png");
                var v35QSlot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_quick_slot.png", new Vector4(6, 6, 6, 6));
                var v35Tip = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_tooltip_frame.png", new Vector4(8, 8, 8, 8));
                var v35BtnG = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_btn_gold.png", new Vector4(10, 6, 10, 6));
                var v35BtnGP = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_btn_gold_down.png", new Vector4(10, 6, 10, 6));
                var v35BtnD = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_btn_dark.png", new Vector4(10, 6, 10, 6));
                var v35BtnDP = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_btn_dark_down.png", new Vector4(10, 6, 10, 6));
                var v35BtnR = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_btn_red.png", new Vector4(8, 6, 8, 6));
                var v35BtnRP = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_btn_red_down.png", new Vector4(8, 6, 8, 6));
                var v35Close = await cache.LoadSpriteAsync("ui/sro_ui/v35_btn_close.png");
                var v35CloseP = await cache.LoadSpriteAsync("ui/sro_ui/v35_btn_close_down.png");
                var v35TabOn = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_tab_active.png", new Vector4(8, 6, 8, 6));
                var v35TabOff = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_tab_inactive.png", new Vector4(8, 6, 8, 6));
                var v35GoldBar = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_gold_bar.png", new Vector4(12, 6, 12, 6));
                var v35Money = await cache.LoadSpriteAsync("ui/sro_ui/v35_money_btn.png");
                var v35AlcmBg = await cache.LoadSpriteAsync("ui/sro_ui/v35_alcm_bg.png");
                var v35AlcmBtn = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_alcm_btn.png", new Vector4(18, 6, 18, 6));
                var v35AlcmSlot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_alcm_slot.png", new Vector4(8, 8, 8, 8));
                var v35AlcmClosed = await cache.LoadSpriteAsync("ui/sro_ui/v35_alcm_slot_closed.png");
                var v35StlSlot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_stall_slot.png", new Vector4(8, 6, 8, 6));
                var v35StlWide = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_stall_slot_wide.png", new Vector4(8, 6, 8, 6));
                var v35StlPrice = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_stall_slot_price.png", new Vector4(8, 4, 8, 4));
                var v35StlTBtn = await cache.LoadSpriteAsync("ui/sro_ui/v35_stall_title_btn.png");
                var v35StlWBtn = await cache.LoadSpriteAsync("ui/sro_ui/v35_stall_word_btn.png");
                var v35StlIcon = await cache.LoadSpriteAsync("ui/sro_ui/v35_stall_titleicon.png");
                var v35StlBanner = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_stall_banner.png", new Vector4(12, 8, 12, 8));
                var v35StlBar = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_stall_bar_btn.png", new Vector4(10, 4, 10, 4));
                var v35PtBox = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_party_box.png", new Vector4(6, 3, 6, 3));
                var v35PtHp = await cache.LoadSpriteAsync("ui/sro_ui/v35_party_hp.png");
                var v35PtMp = await cache.LoadSpriteAsync("ui/sro_ui/v35_party_mp.png");
                var v35PtSlot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_party_slot.png", new Vector4(8, 6, 8, 6));
                var v35GilBar = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_guild_bar.png", new Vector4(8, 6, 8, 6));
                var v35SklBar = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_skill_slot_bar.png", new Vector4(8, 6, 8, 6));
                var v35MallMark = await cache.LoadSpriteAsync("ui/sro_ui/v35_mall_mark.png");
                var v35MallWnd = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_mall_item_wnd.png", new Vector4(10, 8, 10, 8));
                var v35MallBtn = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_mall_btn.png", new Vector4(10, 6, 10, 6));
                var v35MallSilk = await cache.LoadSpriteAsync("ui/sro_ui/v35_mall_silk_icon.png");
                var v35Exp = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_exp_bar.png", new Vector4(4, 2, 4, 2));
                var v35Exp50 = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_exp_bar_50.png", new Vector4(4, 2, 4, 2));
                var v35Chat = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v35_chat_bg.png", new Vector4(8, 8, 8, 8));
                var v35Wheel = await cache.LoadSpriteAsync("ui/sro_ui/v35_skill_wheel_socket.png");

                if (v35Hdr != null) { OrnateHeaderSprite = v35Hdr; UsingMediaV35Skins = true; }
                if (v35HdrBr != null) HeaderBronzeSprite = v35HdrBr;
                if (v35Div != null) DividerSprite = v35Div;
                if (v35QSlot != null) QuickSlotSprite = v35QSlot;
                if (v35Tip != null) TooltipBgSprite = v35Tip;
                if (v35BtnG != null) GoldButtonSprite = v35BtnG;
                if (v35BtnGP != null) GoldButtonPressSprite = v35BtnGP;
                if (v35BtnD != null) DarkButtonSprite = v35BtnD;
                if (v35BtnDP != null) DarkButtonPressSprite = v35BtnDP;
                if (v35BtnR != null) RedButtonSprite = v35BtnR;
                if (v35BtnRP != null) RedButtonPressSprite = v35BtnRP;
                if (v35Close != null) CloseButtonSprite = v35Close;
                if (v35CloseP != null) CloseButtonPressSprite = v35CloseP;
                if (v35TabOn != null) TabActiveSprite = v35TabOn;
                if (v35TabOff != null) TabIdleSprite = v35TabOff;
                if (v35GoldBar != null) { InvGoldBarSprite = v35GoldBar; GoldBadgeSprite = v35GoldBar; }
                if (v35Money != null) MoneyButtonSprite = v35Money;
                if (v35AlcmBg != null) { AlchemyBgSprite = v35AlcmBg; AlchemyPlateSprite = v35AlcmBg; }
                if (v35AlcmBtn != null) AlchemyBtnSprite = v35AlcmBtn;
                if (v35AlcmSlot != null) AlchemySlotSprite = v35AlcmSlot;
                if (v35AlcmClosed != null) AlchemySlotClosedSprite = v35AlcmClosed;
                if (v35StlSlot != null) StallSlotSprite = v35StlSlot;
                if (v35StlWide != null) StallSlotWideSprite = v35StlWide;
                if (v35StlPrice != null) StallSlotPriceSprite = v35StlPrice;
                if (v35StlTBtn != null) StallTitleBtnSprite = v35StlTBtn;
                if (v35StlWBtn != null) StallWordBtnSprite = v35StlWBtn;
                if (v35StlIcon != null) StallTitleIconSprite = v35StlIcon;
                if (v35StlBanner != null) StallBannerSprite = v35StlBanner;
                if (v35StlBar != null) StallBarBtnSprite = v35StlBar;
                if (v35PtBox != null) PartyBoxSprite = v35PtBox;
                if (v35PtHp != null) PartyHpSprite = v35PtHp;
                if (v35PtMp != null) PartyMpSprite = v35PtMp;
                if (v35PtSlot != null) PartySlotSprite = v35PtSlot;
                if (v35GilBar != null) GuildBarSprite = v35GilBar;
                if (v35SklBar != null) SkillSlotBarSprite = v35SklBar;
                if (v35MallMark != null) MallMarkSprite = v35MallMark;
                if (v35MallWnd != null) MallItemWndSprite = v35MallWnd;
                if (v35MallBtn != null) MallBtnSprite = v35MallBtn;
                if (v35MallSilk != null) MallSilkIconSprite = v35MallSilk;
                if (v35Exp != null) ExpFillSprite = v35Exp;
                if (v35Exp50 != null) ExpBar50Sprite = v35Exp50;
                if (v35Chat != null) { ChatDarkBgSprite = v35Chat; ChatBgSprite = v35Chat; }
                if (v35Wheel != null) SkillWheelSlotSprite = v35Wheel;

                // Run #36 Crisp 1:1 pre-tiled panels, outer buttons/arrows, Target/EXP/Hitcount/Notice/WorldMap/Equipment
                var v36Dark = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_panel_tiled_dark.png", new Vector4(12, 12, 12, 12));
                var v36Inner = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_panel_tiled_inner.png", new Vector4(12, 12, 12, 12));
                var v36Sub = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_subbox_tiled.png", new Vector4(10, 10, 10, 10));
                var v36Win = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_win_frame.png", new Vector4(44, 44, 44, 44));
                var v36OBtn = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_outer_btn.png", new Vector4(10, 8, 10, 8));
                var v36OBtnP = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_outer_btn_press.png", new Vector4(10, 8, 10, 8));
                var v36ArrL = await cache.LoadSpriteAsync("ui/sro_ui/v36_outer_arrow_l.png");
                var v36ArrR = await cache.LoadSpriteAsync("ui/sro_ui/v36_outer_arrow_r.png");
                var v36Rot = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_outer_rotate.png", new Vector4(10, 8, 10, 8));
                var v36ExpFr = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_exp_frame.png", new Vector4(18, 8, 18, 8));
                var v36ExpFi = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_exp_fill.png", new Vector4(4, 2, 4, 2));
                var v36Tgt = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_frame.png");
                var v36TgtHp = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_hp.png");
                var v36TgtHpN = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_hp_npc.png");
                TargetIcoNormal = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_ico_normal.png") ?? TargetIcoNormal;
                TargetIcoChampion = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_ico_champion.png") ?? TargetIcoChampion;
                TargetIcoGiant = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_ico_giant.png") ?? TargetIcoGiant;
                TargetIcoElite = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_ico_elite.png") ?? TargetIcoElite;
                TargetIcoUnique = await cache.LoadSpriteAsync("ui/sro_ui/v36_target_ico_unique.png") ?? TargetIcoUnique;
                HitcountCritSprite = await cache.LoadSpriteAsync("ui/sro_ui/v36_hitcount_crit.png") ?? HitcountCritSprite;
                HitcountBlockSprite = await cache.LoadSpriteAsync("ui/sro_ui/v36_hitcount_block.png") ?? HitcountBlockSprite;
                NoticeBgSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v36_notice_bg.png", new Vector4(16, 8, 16, 8)) ?? NoticeBgSprite;
                JanganWorldMapSprite = await cache.LoadSpriteAsync("ui/sro_ui/v36_jangan_worldmap.jpg") ?? JanganWorldMapSprite;
                EqWeaponSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_weapon.png") ?? EqWeaponSil;
                EqShieldSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_shield.png") ?? EqShieldSil;
                EqHelmSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_helm.png") ?? EqHelmSil;
                EqShoulderSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_shoulder.png") ?? EqShoulderSil;
                EqMailSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_mail.png") ?? EqMailSil;
                EqGauntletSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_gauntlet.png") ?? EqGauntletSil;
                EqPantsSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_pants.png") ?? EqPantsSil;
                EqBootsSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_boots.png") ?? EqBootsSil;
                EqEarringSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_earring.png") ?? EqEarringSil;
                EqNecklaceSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_necklace.png") ?? EqNecklaceSil;
                EqLRingSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_l_ring.png") ?? EqLRingSil;
                EqRRingSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_r_ring.png") ?? EqRRingSil;
                EqDressSil = await cache.LoadSpriteAsync("ui/sro_ui/v36_eq_dress.png") ?? EqDressSil;

                ElsaidyTitleSprite = await cache.LoadSpriteAsync("ui/sro_ui/v36b_elsaidy_title.png") ?? ElsaidyTitleSprite;
                if (v36Dark != null) { PanelTiledDarkSprite = v36Dark; TooltipBgSprite = v36Dark; UsingMediaV36Skins = true; }
                if (v36Inner != null) { PanelTiledInnerSprite = v36Inner; SkillTreeBgSprite = v36Inner; }
                if (v36Sub != null) { SubboxTiledSprite = v36Sub; OrnateSlotSprite = v36Sub; InputBoxSprite = v36Dark ?? v36Sub; }
                if (v36Win != null) { OrnatePanelSprite = v36Win; LoginCardSprite = v36Win; MediaLoginBoxSprite = v36Win; }
                if (v36OBtn != null) OuterBtnSprite = v36OBtn;
                if (v36OBtnP != null) OuterBtnPressSprite = v36OBtnP;
                if (v36ArrL != null) OuterArrowLeftSprite = v36ArrL;
                if (v36ArrR != null) OuterArrowRightSprite = v36ArrR;
                if (v36Rot != null) OuterRotateSprite = v36Rot;
                if (v36ExpFr != null) { ExpBarUnderFrameSprite = v36ExpFr; ExpBarFrameSprite = v36ExpFr; }
                if (v36ExpFi != null) ExpFillSprite = v36ExpFi;
                if (v36Tgt != null) { TargetFrameV36Sprite = v36Tgt; MediaTargetFrameSprite = v36Tgt; }
                if (v36TgtHp != null) { TargetHpV36Sprite = v36TgtHp; MediaTargetHpSprite = v36TgtHp; }
                if (v36TgtHpN != null) { TargetHpNpcV36Sprite = v36TgtHpN; MediaTargetHpNpcSprite = v36TgtHpN; }

                // Run #38 JOB SRO Mobile + 5-PK2 Master Extract UI sprites
                CircleRingSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_circle_ring.png") ?? CircleRingSprite;
                CircleRingGoldSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_circle_ring_gold.png") ?? CircleRingGoldSprite;
                CircleRingBtnSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_circle_ring_btn.png") ?? CircleRingBtnSprite;
                CircleDiscSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_circle_disc.png") ?? CircleDiscSprite;
                BlackSilverFrameSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_black_silver_frame.png", new Vector4(6, 6, 6, 6)) ?? BlackSilverFrameSprite;
                SlotSilverSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_slot_silver.png", new Vector4(4, 4, 4, 4)) ?? SlotSilverSprite;
                SlotSilverSelSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_slot_silver_sel.png", new Vector4(4, 4, 4, 4)) ?? SlotSilverSelSprite;
                NavyTooltipBgSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_navy_tooltip_bg.png", new Vector4(6, 6, 6, 6)) ?? NavyTooltipBgSprite;
                BtnGoldSlimSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_btn_gold_slim.png", new Vector4(8, 6, 8, 6)) ?? BtnGoldSlimSprite;
                ParchmentHeaderSprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_parchment_header.png", new Vector4(12, 8, 12, 8)) ?? ParchmentHeaderSprite;
                AtkSwordsSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_atk_swords.png") ?? AtkSwordsSprite;
                ChatBubbleSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_chat_bubble.png") ?? ChatBubbleSprite;
                UniquePinSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_unique_pin.png") ?? UniquePinSprite;
                AlcmWindowV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_alcm_window.png") ?? AlcmWindowV38Sprite;
                AlcmLampV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_alcm_lamp.png") ?? AlcmLampV38Sprite;
                AlcmSlotOpenV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_alcm_slot_open.png") ?? AlcmSlotOpenV38Sprite;
                AlcmSlotClosedV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_alcm_slot_closed.png") ?? AlcmSlotClosedV38Sprite;
                AlcmBtnV38Sprite = await cache.LoadNineSliceSpriteAsync("ui/sro_ui/v38_alcm_btn.png", new Vector4(14, 6, 14, 6)) ?? AlcmBtnV38Sprite;
                RotLeftSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_rot_l.png") ?? RotLeftSprite;
                RotRightSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_rot_r.png") ?? RotRightSprite;
                RotResetSprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_rot_reset.png") ?? RotResetSprite;
                TabAvatarV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_tab_avatar.png") ?? TabAvatarV38Sprite;
                TabEquipV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_tab_equip.png") ?? TabEquipV38Sprite;
                CosWindowV38Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v38_cos_window.png") ?? CosWindowV38Sprite;
                IcoCharV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_char.png") ?? IcoCharV38;
                IcoInvV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_inv.png") ?? IcoInvV38;
                IcoSkillV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_skill.png") ?? IcoSkillV38;
                IcoQuestV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_quest.png") ?? IcoQuestV38;
                IcoPartyV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_party.png") ?? IcoPartyV38;
                IcoActionV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_action.png") ?? IcoActionV38;
                IcoMallV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_mall.png") ?? IcoMallV38;
                IcoMenuV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_menu.png") ?? IcoMenuV38;
                IcoAlchemyV38 = await cache.LoadSpriteAsync("ui/sro_ui/v38_ico_alchemy.png") ?? IcoAlchemyV38;
                JoystickRingV40Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v40_joystick_ring.png") ?? JoystickRingV40Sprite;
                JoystickEV40Sprite = await cache.LoadSpriteAsync("ui/sro_ui/v40_joystick_e.png") ?? JoystickEV40Sprite;
                // Run #40 Global Dark Obsidian + silver/gold metallic border unification across ALL modals
                if (BlackSilverFrameSprite != null) OrnatePanelSprite = BlackSilverFrameSprite;
                if (SlotSilverSprite != null) OrnateSlotSprite = SlotSilverSprite;
                if (SlotSilverSelSprite != null) OrnateSlotSelectedSprite = SlotSilverSelSprite;
                OrnateHeaderSprite = BuildObsidianHeader(64, 48);
                if (CircleRingSprite != null) UsingMediaV38Skins = true;

                // Run #43 Authentic ResInfo & Media/interface UI Skin Engine (9-sliced from manifest!)
                bool riOk = await ResInfoSkinLoader.EnsureLoadedAsync(cache, forceReload);
                if (riOk)
                {
                    ResInfoWinMainSprite = ResInfoSkinLoader.TryGet("win_main") ?? ResInfoWinMainSprite;
                    ResInfoWinSubSprite = ResInfoSkinLoader.TryGet("win_sub") ?? ResInfoWinSubSprite;
                    ResInfoWinCompactSprite = ResInfoSkinLoader.TryGet("win_compact") ?? ResInfoWinCompactSprite;
                    ResInfoWinMallSprite = ResInfoSkinLoader.TryGet("win_mall") ?? ResInfoWinMallSprite;
                    ResInfoWinInvSprite = ResInfoSkinLoader.TryGet("win_inv") ?? ResInfoWinInvSprite;
                    ResInfoWinTooltipSprite = ResInfoSkinLoader.TryGet("win_tooltip") ?? ResInfoWinTooltipSprite;
                    ResInfoWinMsgboxSprite = ResInfoSkinLoader.TryGet("win_msgbox") ?? ResInfoWinMsgboxSprite;
                    ResInfoOptInnerSprite = ResInfoSkinLoader.TryGet("opt_inner") ?? ResInfoOptInnerSprite;
                    ResInfoActionBarSprite = ResInfoSkinLoader.TryGet("action_bar") ?? ResInfoActionBarSprite;
                    ResInfoQuickbarFrameSprite = ResInfoSkinLoader.TryGet("quickbar_frame") ?? ResInfoQuickbarFrameSprite;
                    ResInfoBarGoldSprite = ResInfoSkinLoader.TryGet("bar_gold") ?? ResInfoBarGoldSprite;
                    ResInfoChatBgSprite = ResInfoSkinLoader.TryGet("chat_bg") ?? ResInfoChatBgSprite;
                    ResInfoLoadingFrameSprite = ResInfoSkinLoader.TryGet("loading_form") ?? ResInfoLoadingFrameSprite;
                    ResInfoLoadingFillSprite = ResInfoSkinLoader.TryGet("loading_gauge") ?? ResInfoLoadingFillSprite;
                    ResInfoMinimapBezelSprite = ResInfoSkinLoader.TryGet("mm_bezel") ?? ResInfoMinimapBezelSprite;
                    ResInfoCsInfoCardSprite = ResInfoSkinLoader.TryGet("cs_info_card") ?? ResInfoCsInfoCardSprite;

                    if (ResInfoWinMainSprite != null) { OrnatePanelSprite = ResInfoWinMainSprite; LoginCardSprite = ResInfoWinMainSprite; }
                    if (ResInfoWinTooltipSprite != null) TooltipBgSprite = ResInfoWinTooltipSprite;
                    if (ResInfoBarGoldSprite != null) { InvGoldBarSprite = ResInfoBarGoldSprite; GoldBadgeSprite = ResInfoBarGoldSprite; }
                    if (ResInfoChatBgSprite != null) { ChatDarkBgSprite = ResInfoChatBgSprite; ChatBgSprite = ResInfoChatBgSprite; }
                    OuterBtnSprite = ResInfoSkinLoader.Get("outer_btn", OuterBtnSprite);
                    OuterBtnPressSprite = ResInfoSkinLoader.Get("outer_btn_press", OuterBtnPressSprite);
                    OuterArrowLeftSprite = ResInfoSkinLoader.Get("cs_arrow_l", OuterArrowLeftSprite);
                    OuterArrowRightSprite = ResInfoSkinLoader.Get("cs_arrow_r", OuterArrowRightSprite);
                    DarkButtonSprite = ResInfoSkinLoader.Get("com_btn", DarkButtonSprite);
                    DarkButtonPressSprite = ResInfoSkinLoader.Get("com_btn_press", DarkButtonPressSprite);
                    TabActiveSprite = ResInfoSkinLoader.Get("com_tab_on", TabActiveSprite);
                    TabIdleSprite = ResInfoSkinLoader.Get("com_tab_off", TabIdleSprite);
                    CloseButtonSprite = ResInfoSkinLoader.Get("com_close", CloseButtonSprite);
                    CloseButtonPressSprite = ResInfoSkinLoader.Get("com_close_press", CloseButtonPressSprite);
                    MediaPlayerHpSprite = ResInfoSkinLoader.Get("pmi_hp", MediaPlayerHpSprite);
                    MediaPlayerMpSprite = ResInfoSkinLoader.Get("pmi_mp", MediaPlayerMpSprite);
                    MediaTargetFrameSprite = ResInfoSkinLoader.Get("tw_type1", MediaTargetFrameSprite);
                    MediaTargetHpSprite = ResInfoSkinLoader.Get("tw_hp", MediaTargetHpSprite);
                    MediaTargetHpNpcSprite = ResInfoSkinLoader.Get("tw_hp_npc", MediaTargetHpNpcSprite);
                    TargetIcoNormal = ResInfoSkinLoader.Get("tw_ico_normal", TargetIcoNormal);
                    TargetIcoChampion = ResInfoSkinLoader.Get("tw_ico_champ", TargetIcoChampion);
                    TargetIcoGiant = ResInfoSkinLoader.Get("tw_ico_giant", TargetIcoGiant);
                    TargetIcoElite = ResInfoSkinLoader.Get("tw_ico_elite", TargetIcoElite);
                    TargetIcoUnique = ResInfoSkinLoader.Get("tw_ico_unique", TargetIcoUnique);
                    ExpFillSprite = ResInfoSkinLoader.Get("ub_exp", ExpFillSprite);
                    PartyHpSprite = ResInfoSkinLoader.Get("pt_hp", PartyHpSprite);
                    PartyMpSprite = ResInfoSkinLoader.Get("pt_mp", PartyMpSprite);
                    AlcmBtnV38Sprite = ResInfoSkinLoader.Get("alcm_btn", AlcmBtnV38Sprite);
                    MallBtnSprite = ResInfoSkinLoader.Get("mall_btn", MallBtnSprite);
                    UsingResInfoV43Skins = true;
                }

                // Run #45 Bold Authentic Silkroad Client UI (calibrated for Image.pixelsPerUnitMultiplier = 0.40f!)
                bool v45Ok = await ResInfoSkinLoader.EnsureLoadedV45Async(cache, forceReload);
                if (v45Ok)
                {
                    ResInfoWinMainSprite = ResInfoSkinLoader.Get("win_main", ResInfoWinMainSprite);
                    ResInfoWinSubSprite = ResInfoSkinLoader.Get("win_sub", ResInfoWinSubSprite);
                    ResInfoWinCompactSprite = ResInfoSkinLoader.Get("win_compact", ResInfoWinCompactSprite);
                    ResInfoWinMallSprite = ResInfoSkinLoader.Get("win_mall", ResInfoWinMallSprite);
                    ResInfoWinInvSprite = ResInfoSkinLoader.Get("win_inv", ResInfoWinInvSprite);
                    ResInfoWinTooltipSprite = ResInfoSkinLoader.Get("win_tooltip", ResInfoWinTooltipSprite);
                    ResInfoWinMsgboxSprite = ResInfoSkinLoader.Get("win_msgbox", ResInfoWinMsgboxSprite);
                    ResInfoOptInnerSprite = ResInfoSkinLoader.Get("opt_inner", ResInfoOptInnerSprite);
                    ResInfoActionBarSprite = ResInfoSkinLoader.Get("action_bar", ResInfoActionBarSprite);
                    ResInfoBarGoldSprite = ResInfoSkinLoader.Get("gold_bar", ResInfoBarGoldSprite);
                    ResInfoChatBgSprite = ResInfoSkinLoader.Get("chat_bg", ResInfoChatBgSprite);
                    ResInfoCsInfoCardSprite = ResInfoSkinLoader.Get("cs_info_card", ResInfoCsInfoCardSprite);

                    OrnatePanelSprite = ResInfoWinMainSprite ?? OrnatePanelSprite;
                    LoginCardSprite = ResInfoWinMainSprite ?? LoginCardSprite;
                    OrnateHeaderSprite = ResInfoSkinLoader.Get("header_slate", ResInfoSkinLoader.Get("header_bronze", OrnateHeaderSprite));
                    OrnateSlotSprite = ResInfoSkinLoader.Get("slot_frame", OrnateSlotSprite);
                    OrnateSlotSelectedSprite = ResInfoSkinLoader.Get("slot_selected", OrnateSlotSelectedSprite);
                    InputBoxSprite = ResInfoSkinLoader.Get("input_bar", InputBoxSprite);
                    InvGoldBarSprite = ResInfoBarGoldSprite ?? InvGoldBarSprite;
                    GoldBadgeSprite = ResInfoBarGoldSprite ?? GoldBadgeSprite;
                    TooltipBgSprite = ResInfoWinTooltipSprite ?? TooltipBgSprite;
                    ChatDarkBgSprite = ResInfoChatBgSprite ?? ChatDarkBgSprite;
                    ChatBgSprite = ResInfoChatBgSprite ?? ChatBgSprite;

                    GoldButtonSprite = ResInfoSkinLoader.Get("btn_gold", GoldButtonSprite);
                    GoldButtonPressSprite = ResInfoSkinLoader.Get("btn_gold_press", GoldButtonPressSprite);
                    DarkButtonSprite = ResInfoSkinLoader.Get("btn_dark", DarkButtonSprite);
                    DarkButtonPressSprite = ResInfoSkinLoader.Get("btn_dark_press", DarkButtonPressSprite);
                    RedButtonSprite = ResInfoSkinLoader.Get("btn_red", RedButtonSprite);
                    RedButtonPressSprite = ResInfoSkinLoader.Get("btn_red_press", RedButtonPressSprite);
                    OuterBtnSprite = ResInfoSkinLoader.Get("outer_btn", OuterBtnSprite);
                    OuterBtnPressSprite = ResInfoSkinLoader.Get("outer_btn_press", OuterBtnPressSprite);
                    TabActiveSprite = ResInfoSkinLoader.Get("tab_on", TabActiveSprite);
                    TabIdleSprite = ResInfoSkinLoader.Get("tab_off", TabIdleSprite);
                    CloseButtonSprite = ResInfoSkinLoader.Get("btn_close", CloseButtonSprite);
                    CloseButtonPressSprite = ResInfoSkinLoader.Get("btn_close_press", CloseButtonPressSprite);
                    UsingResInfoV45Skins = true;
                }

                onLoaded?.Invoke();
            }
            catch { }
        }

        public static void EnsureInitialized()
        {
            if (_initialized && OrnatePanelSprite != null) return;
            _initialized = true;

            OrnatePanelSprite = BuildOrnatePanel(96, 96);
            OrnateHeaderSprite = BuildObsidianHeader(64, 48);
            GoldButtonSprite = BuildBevelButton(64, 48,
                new Color(0.95f, 0.81f, 0.44f, 1f),
                new Color(0.75f, 0.56f, 0.22f, 1f),
                new Color(0.47f, 0.33f, 0.12f, 1f),
                new Color(0.99f, 0.91f, 0.66f, 1f),
                new Color(0.32f, 0.21f, 0.06f, 1f));
            DarkButtonSprite = BuildBevelButton(64, 48,
                new Color(0.24f, 0.19f, 0.13f, 0.96f),
                new Color(0.15f, 0.12f, 0.08f, 0.96f),
                new Color(0.09f, 0.07f, 0.05f, 0.97f),
                new Color(0.84f, 0.67f, 0.34f, 0.95f),
                new Color(0.36f, 0.27f, 0.13f, 0.95f));
            RedButtonSprite = BuildBevelButton(64, 48,
                new Color(0.60f, 0.16f, 0.14f, 0.96f),
                new Color(0.40f, 0.09f, 0.08f, 0.96f),
                new Color(0.22f, 0.05f, 0.05f, 0.97f),
                new Color(0.92f, 0.62f, 0.44f, 0.95f),
                new Color(0.28f, 0.09f, 0.07f, 0.95f));
            TabActiveSprite = BuildBevelButton(64, 40,
                new Color(0.50f, 0.36f, 0.15f, 0.98f),
                new Color(0.31f, 0.22f, 0.09f, 0.98f),
                new Color(0.18f, 0.12f, 0.05f, 0.98f),
                new Color(1.00f, 0.84f, 0.44f, 1f),
                new Color(0.54f, 0.40f, 0.17f, 1f));
            TabIdleSprite = BuildBevelButton(64, 40,
                new Color(0.16f, 0.13f, 0.09f, 0.88f),
                new Color(0.11f, 0.09f, 0.06f, 0.88f),
                new Color(0.07f, 0.06f, 0.04f, 0.90f),
                new Color(0.54f, 0.42f, 0.22f, 0.78f),
                new Color(0.24f, 0.18f, 0.10f, 0.78f));
            GlossyBarSprite = BuildGlossyBar(32, 32);
            GlossyBarTrackSprite = BuildGlossyTrack(32, 32);
            OrnateCircleMedallionSprite = BuildCircleMedallion(256);
            OrnateCirclePlateSprite = BuildCirclePlate(128);
            OrnateSlotSprite = BuildOrnateSlot(64, false);
            OrnateSlotSelectedSprite = BuildOrnateSlot(64, true);
            ZerkOrbEmptySprite = BuildZerkOrb(64, false);
            ZerkOrbLitSprite = BuildZerkOrb(64, true);
            ChatFadeSprite = BuildChatFade(64, 64);
            CrispCircleSprite = BuildCrispCircle(64);
            ThinRingSprite = BuildThinRing(128, 0.048f);
            PlayerArrowSprite = BuildPlayerArrow(64);
            SpotlightBgSprite = BuildSpotlightBg(128);
            TranslucentPillSprite = BuildBevelButton(64, 36,
                new Color(0.14f, 0.11f, 0.08f, 0.82f),
                new Color(0.09f, 0.07f, 0.05f, 0.84f),
                new Color(0.06f, 0.05f, 0.03f, 0.86f),
                new Color(0.84f, 0.68f, 0.36f, 0.84f),
                new Color(0.42f, 0.31f, 0.14f, 0.84f));
        }

        public static void ApplyHudTextStyle(Text txt, bool withOutline = true)
        {
            if (txt == null) return;
            var sh = txt.GetComponent<Shadow>() ?? txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.01f, 0f, 0.94f);
            sh.effectDistance = new Vector2(1.25f, -1.25f);
            if (withOutline)
            {
                var ol = txt.GetComponent<Outline>() ?? txt.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.03f, 0.02f, 0.01f, 0.76f);
                ol.effectDistance = new Vector2(0.85f, -0.85f);
            }
        }

        public static void ApplyPcTextCrisp(Text txt, bool heavy = true)
        {
            ApplyHudTextStyle(txt, heavy);
        }

        private static Texture2D NewTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private static Sprite MakeSliced(Texture2D tex, int left, int bottom, int right, int top)
        {
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(left, bottom, right, top));
        }

        private static Sprite MakeFull(Texture2D tex)
        {
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        private static readonly System.Collections.Generic.Dictionary<int, Sprite> _circularSpriteCache =
            new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>
        /// Run #38B: Cached in-memory anti-aliased circular alpha mask (ZERO Unity Mask component, ZERO new shaders).
        /// Safely handles non-readable GPU textures via temporary RenderTexture + Graphics.Blit fallback.
        /// </summary>
        public static Sprite MakeCircularSprite(Sprite src)
        {
            if (src == null || src.texture == null) return src;
            int id = src.GetInstanceID();
            if (_circularSpriteCache.TryGetValue(id, out var cached) && cached != null)
                return cached;

            try
            {
                Texture2D srcTex = src.texture;
                Rect r = src.rect;
                int x0 = Mathf.Clamp(Mathf.RoundToInt(r.x), 0, Mathf.Max(0, srcTex.width - 1));
                int y0 = Mathf.Clamp(Mathf.RoundToInt(r.y), 0, Mathf.Max(0, srcTex.height - 1));
                int w = Mathf.Clamp(Mathf.RoundToInt(r.width), 1, srcTex.width - x0);
                int h = Mathf.Clamp(Mathf.RoundToInt(r.height), 1, srcTex.height - y0);
                int size = Mathf.Clamp(Mathf.Min(w, h), 16, 128);

                Color32[] pixels = null;
                Texture2D readable = null;
                bool createdTemp = false;
                if (srcTex.isReadable && w == srcTex.width && h == srcTex.height && w == h)
                {
                    pixels = srcTex.GetPixels32();
                    size = w;
                }
                else
                {
                    var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
                    var prev = RenderTexture.active;
                    Graphics.Blit(srcTex, rt);
                    RenderTexture.active = rt;
                    readable = new Texture2D(size, size, TextureFormat.RGBA32, false);
                    readable.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    readable.Apply(false, false);
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                    pixels = readable.GetPixels32();
                    createdTemp = true;
                }

                var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                float half = (size - 1) * 0.5f;
                float radius = half - 0.5f;
                var outPx = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    float dy = y - half;
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - half;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float maskA = Mathf.Clamp01((radius - dist) + 0.75f);
                        Color32 c = pixels[y * size + x];
                        c.a = (byte)Mathf.RoundToInt(c.a * maskA);
                        outPx[y * size + x] = c;
                    }
                }
                if (createdTemp && readable != null) UnityEngine.Object.Destroy(readable);
                outTex.SetPixels32(outPx);
                outTex.Apply(false, true);
                var sp = Sprite.Create(outTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                _circularSpriteCache[id] = sp;
                return sp;
            }
            catch (System.Exception)
            {
                return src;
            }
        }

        private static Sprite BuildOrnatePanel(int w, int h)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            Color goldTop = new Color(0.95f, 0.82f, 0.48f, 1f);
            Color goldMid = new Color(0.74f, 0.57f, 0.27f, 1f);
            Color goldBot = new Color(0.46f, 0.34f, 0.14f, 1f);
            Color darkGroove = new Color(0.05f, 0.035f, 0.02f, 0.98f);
            Color innerHair = new Color(0.54f, 0.42f, 0.21f, 0.72f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color rimCol = ny > 0.5f
                    ? Color.Lerp(goldMid, goldTop, (ny - 0.5f) * 2f)
                    : Color.Lerp(goldBot, goldMid, ny * 2f);
                Color body = Color.Lerp(ObsidianBot, ObsidianTop, ny);

                for (int x = 0; x < w; x++)
                {
                    int ex = Mathf.Min(x, w - 1 - x);
                    int ey = Mathf.Min(y, h - 1 - y);
                    int e = Mathf.Min(ex, ey);

                    // Subtle chamfer corner cut (2px)
                    if (ex + ey < 2)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c;
                    if (e == 0 || (ex + ey == 2))
                        c = new Color(0.04f, 0.03f, 0.02f, 0.95f); // crisp dark outer rim
                    else if (e == 1 || e == 2)
                        c = rimCol; // antique gold outer bevel
                    else if (e == 3 || e == 4)
                        c = darkGroove; // recessed channel
                    else if (e == 5)
                        c = innerHair; // fine bronze inner hairline
                    else
                    {
                        // Subtle top inner glass reflection
                        float glow = ny > 0.80f ? (ny - 0.80f) * 0.22f : 0f;
                        float edgeShade = e < 9 ? (9 - e) * 0.015f : 0f;
                        c = new Color(
                            Mathf.Clamp01(body.r + glow - edgeShade),
                            Mathf.Clamp01(body.g + glow - edgeShade),
                            Mathf.Clamp01(body.b + glow * 1.1f - edgeShade),
                            body.a);
                    }

                    // Carved antique-gold corner diamonds inside the 20px border zone
                    int cx = ex - 10;
                    int cy = ey - 10;
                    int manhattan = Mathf.Abs(cx) + Mathf.Abs(cy);
                    if (ex <= 17 && ey <= 17)
                    {
                        if (manhattan == 4 || manhattan == 5)
                            c = Color.Lerp(c, goldMid, 0.90f);
                        else if (manhattan == 3)
                            c = Color.Lerp(c, goldTop, 0.95f);
                        else if (manhattan <= 1)
                            c = new Color(1f, 0.93f, 0.68f, 1f);
                        else if (ex == 10 && ey >= 5 && ey <= 15)
                            c = Color.Lerp(c, rimCol, 0.45f);
                        else if (ey == 10 && ex >= 5 && ex <= 15)
                            c = Color.Lerp(c, rimCol, 0.45f);
                    }

                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 20, 20, 20, 20);
        }

        private static Sprite BuildOrnateHeader(int w, int h)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color grad = ny > 0.55f
                    ? Color.Lerp(new Color(0.24f, 0.17f, 0.08f, 0.97f), new Color(0.42f, 0.30f, 0.13f, 0.98f), (ny - 0.55f) / 0.45f)
                    : Color.Lerp(new Color(0.11f, 0.08f, 0.05f, 0.98f), new Color(0.24f, 0.17f, 0.08f, 0.97f), ny / 0.55f);

                for (int x = 0; x < w; x++)
                {
                    int ex = Mathf.Min(x, w - 1 - x);
                    Color c = grad;
                    if (y == 0 || y == 1) c = new Color(0.88f, 0.72f, 0.37f, 1f);
                    else if (y == 2) c = new Color(0.32f, 0.23f, 0.10f, 1f);
                    else if (y == h - 1) c = new Color(0.95f, 0.82f, 0.46f, 0.95f);
                    else if (ex <= 1) c = new Color(0.78f, 0.62f, 0.31f, 0.95f);
                    else if (ny > 0.68f && ny < 0.94f)
                        c = new Color(Mathf.Min(1f, c.r + 0.08f), Mathf.Min(1f, c.g + 0.07f), Mathf.Min(1f, c.b + 0.04f), c.a);

                    // Delicate diamond rivet at left & right edges
                    int dm = Mathf.Abs(ex - 8) + Mathf.Abs(y - h / 2);
                    if (dm <= 2) c = GoldBright;
                    else if (dm == 3) c = GoldDark;

                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 16, 10, 16, 10);
        }

        private static Sprite BuildBevelButton(int w, int h, Color topCol, Color midCol, Color botCol, Color rimTop, Color rimBot)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color body = ny > 0.50f
                    ? Color.Lerp(midCol, topCol, (ny - 0.50f) * 2f)
                    : Color.Lerp(botCol, midCol, ny * 2f);
                // Specular gloss band across upper 40%
                if (ny > 0.58f)
                {
                    float s = (ny - 0.58f) / 0.42f * 0.14f;
                    body = new Color(Mathf.Clamp01(body.r + s), Mathf.Clamp01(body.g + s), Mathf.Clamp01(body.b + s), body.a);
                }
                Color rim = Color.Lerp(rimBot, rimTop, ny);

                for (int x = 0; x < w; x++)
                {
                    int ex = Mathf.Min(x, w - 1 - x);
                    int ey = Mathf.Min(y, h - 1 - y);
                    int e = Mathf.Min(ex, ey);

                    if (ex + ey < 2)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c;
                    if (e == 0 || ex + ey == 2)
                        c = new Color(0.04f, 0.03f, 0.02f, 0.96f);
                    else if (e == 1)
                        c = rim;
                    else if (e == 2)
                        c = ny > 0.5f ? Color.Lerp(body, rimTop, 0.35f) : Color.Lerp(body, Color.black, 0.35f);
                    else
                        c = body;

                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 12, 10, 12, 10);
        }

        private static Sprite BuildGlossyBar(int w, int h)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float shade;
                if (ny > 0.88f) shade = 1.00f;
                else if (ny > 0.52f) shade = Mathf.Lerp(0.90f, 1.00f, (ny - 0.52f) / 0.36f);
                else if (ny > 0.45f) shade = 0.80f; // sharp mid glass crease
                else shade = Mathf.Lerp(0.52f, 0.78f, ny / 0.45f);

                // Subtle extra white highlight sheen on upper strip
                float addWhite = ny > 0.60f && ny < 0.90f ? 0.22f * Mathf.Sin(((ny - 0.60f) / 0.30f) * Mathf.PI) : 0f;
                Color c = new Color(
                    Mathf.Clamp01(shade + addWhite),
                    Mathf.Clamp01(shade + addWhite),
                    Mathf.Clamp01(shade + addWhite),
                    1f);
                for (int x = 0; x < w; x++)
                    px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 4, 4, 4, 4);
        }

        private static Sprite BuildGlossyTrack(int w, int h)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    int ex = Mathf.Min(x, w - 1 - x);
                    int ey = Mathf.Min(y, h - 1 - y);
                    int e = Mathf.Min(ex, ey);
                    Color c;
                    if (e == 0) c = new Color(0.66f, 0.52f, 0.26f, 0.94f);
                    else if (e == 1) c = new Color(0.04f, 0.03f, 0.02f, 0.96f);
                    else
                    {
                        float bg = Mathf.Lerp(0.07f, 0.03f, ny);
                        c = new Color(bg, bg, bg + 0.02f, 0.92f);
                    }
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 4, 4, 4, 4);
        }

        private static Sprite BuildCircleMedallion(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float outer = half - 1.5f;
            float inner = outer * 0.80f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    // Outer dark shadow halo & crisp ring edge
                    if (d > outer + 1.5f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Inner drop shadow onto portrait/minimap interior
                    if (d < inner)
                    {
                        float shDist = inner - d;
                        if (shDist < 12f)
                        {
                            float a = (1f - shDist / 12f) * 0.55f;
                            px[y * size + x] = new Color(0f, 0f, 0f, a);
                        }
                        else
                        {
                            px[y * size + x] = new Color32(0, 0, 0, 0);
                        }
                        continue;
                    }

                    float t = (d - inner) / (outer - inner); // 0 = inner lip, 1 = outer lip
                    float angle = Mathf.Atan2(dy, dx); // top-left metallic highlight
                    float light = 0.58f + 0.42f * Mathf.Cos(angle - 2.25f);

                    Color baseGold = Color.Lerp(new Color(0.42f, 0.30f, 0.12f, 1f), new Color(0.98f, 0.85f, 0.48f, 1f), light);
                    Color c;
                    if (t > 0.92f) c = new Color(0.06f, 0.04f, 0.02f, 1f); // outer dark rim
                    else if (t > 0.72f) c = Color.Lerp(baseGold, GoldBright, 0.30f); // outer bevel
                    else if (t > 0.50f && t <= 0.72f) c = Color.Lerp(GoldDark, new Color(0.14f, 0.10f, 0.04f, 1f), 0.72f); // recessed groove
                    else if (t > 0.16f) c = baseGold; // inner gold band
                    else if (t > 0.06f) c = GoldBright; // inner crisp specular lip
                    else c = new Color(0.05f, 0.04f, 0.02f, 1f);

                    // 4 cardinal small gold diamonds (N/E/S/W)
                    float rMid = (inner + outer) * 0.52f;
                    float cardD = Mathf.Min(
                        Mathf.Abs(dx) + Mathf.Abs(dy - rMid),
                        Mathf.Min(
                            Mathf.Abs(dx) + Mathf.Abs(dy + rMid),
                            Mathf.Min(
                                Mathf.Abs(dx - rMid) + Mathf.Abs(dy),
                                Mathf.Abs(dx + rMid) + Mathf.Abs(dy))));
                    if (cardD < 7f) c = new Color(1f, 0.94f, 0.68f, 1f);
                    else if (cardD < 10f) c = GoldDark;

                    // Anti-alias outer edge
                    float aa = Mathf.Clamp01((outer + 1.0f - d) * 1.1f);
                    c.a *= aa;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildCirclePlate(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float r = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float aa = Mathf.Clamp01((r - d) + 0.7f);
                    if (aa <= 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float nr = d / r;
                    float topSheen = dy > 0f ? (dy / r) * 0.14f : 0f;
                    float shade = Mathf.Lerp(0.14f, 0.05f, nr * nr);
                    Color c = new Color(shade + topSheen * 0.7f, shade + 0.02f + topSheen * 0.7f, shade + 0.06f + topSheen, 0.88f * aa);
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildOrnateSlot(int size, bool selected)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            Color rimOuter = selected ? new Color(1.0f, 0.88f, 0.48f, 1f) : new Color(0.56f, 0.44f, 0.23f, 0.90f);
            Color rimInner = selected ? new Color(0.78f, 0.58f, 0.22f, 1f) : new Color(0.24f, 0.19f, 0.11f, 0.88f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    int ex = Mathf.Min(x, size - 1 - x);
                    int ey = Mathf.Min(y, size - 1 - y);
                    int e = Mathf.Min(ex, ey);
                    if (ex + ey < 2) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    Color c;
                    if (e == 0) c = new Color(0.05f, 0.035f, 0.02f, 0.95f);
                    else if (e == 1 || (selected && e == 2)) c = Color.Lerp(rimInner, rimOuter, ny);
                    else if (e == (selected ? 3 : 2)) c = new Color(0.04f, 0.03f, 0.02f, 0.96f);
                    else
                    {
                        float innerShadow = e < 7 ? (7 - e) * 0.012f : 0f;
                        float bg = Mathf.Lerp(0.09f, 0.04f, ny) - innerShadow;
                        c = new Color(Mathf.Max(0.02f, bg), Mathf.Max(0.02f, bg + 0.01f), Mathf.Max(0.03f, bg + 0.03f), 0.92f);
                    }
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 10, 10, 10, 10);
        }

        private static Sprite BuildZerkOrb(int size, bool lit)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float outer = half - 1.5f;
            float coreR = outer * 0.78f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > outer + 1f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float aa = Mathf.Clamp01((outer - d) + 0.7f);

                    Color c;
                    if (d >= coreR)
                    {
                        c = lit ? Color.Lerp(GoldDark, GoldBright, (dy + outer) / (outer * 2f))
                                : new Color(0.32f, 0.26f, 0.16f, 0.92f);
                    }
                    else
                    {
                        float hdx = dx + coreR * 0.24f;
                        float hdy = dy - coreR * 0.24f;
                        float hd = Mathf.Clamp01(Mathf.Sqrt(hdx * hdx + hdy * hdy) / (coreR * 1.1f));
                        if (lit)
                        {
                            c = hd < 0.35f
                                ? Color.Lerp(new Color(1f, 0.95f, 0.98f, 1f), new Color(1f, 0.44f, 0.96f, 1f), hd / 0.35f)
                                : Color.Lerp(new Color(0.88f, 0.20f, 0.88f, 1f), new Color(0.38f, 0.06f, 0.38f, 1f), (hd - 0.35f) / 0.65f);
                        }
                        else
                        {
                            c = Color.Lerp(new Color(0.24f, 0.20f, 0.28f, 0.90f), new Color(0.06f, 0.05f, 0.09f, 0.94f), hd);
                        }
                    }
                    c.a *= aa;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildChatFade(int w, int h)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float vy = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((ny - 0.15f) / 0.85f));
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float hx = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nx / 0.10f)) *
                               Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((nx - 0.62f) / 0.38f));
                    float a = 0.56f * vy * hx;
                    px[y * w + x] = new Color(0.05f, 0.038f, 0.024f, a);
                }
            }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildCrispCircle(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float r = half - 1.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255,
                        (byte)(Mathf.Clamp01((r - Vector2.Distance(new Vector2(x, y), new Vector2(half, half))) + 0.6f) * 255f));
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildThinRing(int size, float thickness)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float outer = half - 1.5f;
            float inner = outer * (1f - Mathf.Clamp(thickness, 0.02f, 0.45f));
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float a = Mathf.Clamp01((outer - d) + 0.6f) * Mathf.Clamp01((d - inner) + 0.6f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildPlayerArrow(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half; // -1..1 (+1 = up/north)
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x - half) / half;
                    float width = Mathf.Lerp(0.68f, 0.0f, (ny + 0.72f) / 1.55f);
                    bool inside = ny <= 0.82f && ny >= -0.72f && nx <= width;
                    bool notch = ny < -0.25f && nx < (-(ny + 0.25f)) * 0.78f;
                    if (inside && !notch)
                    {
                        bool edge = nx > width - 0.14f || ny < -0.58f;
                        px[y * size + x] = edge
                            ? new Color(0.28f, 0.16f, 0.02f, 1f)
                            : new Color(1f, 0.88f, 0.36f, 1f);
                    }
                    else
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }

        private static Sprite BuildObsidianHeader(int w, int h)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / Mathf.Max(1, h - 1);
                for (int x = 0; x < w; x++)
                {
                    if (y == 0) px[y * w + x] = new Color32(204, 172, 96, 220); // subtle gold hairline
                    else if (y == 1) px[y * w + x] = new Color32(104, 112, 128, 170);
                    else if (y == h - 1) px[y * w + x] = new Color32(138, 148, 166, 175);
                    else
                    {
                        byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(10f, 22f, t));
                        byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(13f, 27f, t));
                        byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(18f, 36f, t));
                        px[y * w + x] = new Color32(r, g, b, 240);
                    }
                }
            }
            tex.SetPixels32(px);
            return MakeSliced(tex, 4, 4, 4, 4);
        }

        private static Sprite BuildSpotlightBg(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    float dx = (nx - 0.5f) * 1.4f;
                    float dy = (ny - 0.52f) * 1.15f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    Color c = Color.Lerp(new Color(0.20f, 0.16f, 0.11f, 1f), new Color(0.06f, 0.045f, 0.03f, 1f), d * d);
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            return MakeFull(tex);
        }
    }
}
