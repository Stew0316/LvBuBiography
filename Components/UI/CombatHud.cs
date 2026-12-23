using Godot;
using H = LvBuBiography.CombatHudSettings;

namespace LvBuBiography;

// 可复用的 PC 端游实战战斗 HUD 总装组件（res://Components/UI/CombatHud.tscn）：统一协调左上武将、左下八角小地图、中下玄黑操作台与右上文本菜单。
public partial class CombatHud : Control
{
    public HeroStatusWidget HeroStatus { get; private set; }
    public BattleMinimapWidget BattleMinimap { get; private set; }
    public ActionBarWidget ActionBar { get; private set; }
    public TopRightMenuWidget TopRightMenu { get; private set; }

    public bool IsAnyPopupOpen => TopRightMenu != null && TopRightMenu.IsAnyPopupOpen;

    private CombatHudContext _ctx;

    // 装配四大端游 HUD 子组件并铺满视口，非交互区自动透传鼠标操作至 3D 战场。
    public override void _Ready()
    {
        Name = H.HudNodeName;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        HeroStatus = new HeroStatusWidget { Name = "HeroStatusWidget" };
        AddChild(HeroStatus);

        BattleMinimap = new BattleMinimapWidget { Name = "BattleMinimapWidget" };
        AddChild(BattleMinimap);

        ActionBar = new ActionBarWidget { Name = "ActionBarWidget" };
        AddChild(ActionBar);

        TopRightMenu = new TopRightMenuWidget { Name = "TopRightMenuWidget" };
        AddChild(TopRightMenu);
    }

    // 绑定任意关卡的战斗数据上下文，支持演武场与未来战役关卡零耦合复用。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        HeroStatus?.Bind(context);
        BattleMinimap?.Bind(context);
        ActionBar?.Bind(context);
        TopRightMenu?.Bind(context);
    }

    // 随战斗时钟推进快捷物品冷却、小地图战争阴影采样、头像翎羽动画与连击反馈。
    public void Advance(float delta)
    {
        if (_ctx == null) return;
        bool paused = _ctx.IsPaused?.Invoke() == true;
        if (!paused)
        {
            for (int i = 0; i < _ctx.QuickItems.Length; i++)
                _ctx.QuickItems[i].Advance(delta);
        }
        HeroStatus?.Advance(delta);
        BattleMinimap?.Advance(delta);
        ActionBar?.Advance(delta);
        TopRightMenu?.Advance(delta);
    }

    // 切换游戏语言后同步刷新全部 HUD 文案与小地图标注。
    public void RefreshLocalized()
    {
        BattleMinimap?.RefreshLocalized();
        TopRightMenu?.RefreshLocalized();
        HeroStatus?.QueueRedraw();
        ActionBar?.QueueRedraw();
    }

    // 复位演武或重开战役时恢复所有快捷消耗品补给与冷却。
    public void ResetQuickItems()
    {
        if (_ctx == null) return;
        for (int i = 0; i < _ctx.QuickItems.Length; i++)
            _ctx.QuickItems[i].Reset();
    }

    // 通过快捷键（1 / 2）尝试使用对应槽位的快捷消耗品。
    public bool TryUseQuickItem(int index)
    {
        if (_ctx == null || _ctx.IsPaused?.Invoke() == true || index < 0 || index >= _ctx.QuickItems.Length)
            return false;
        var actor = _ctx.GetActor?.Invoke();
        return _ctx.QuickItems[index].TryUse(actor);
    }

    // 切换右上角 War3 风格文本菜单。
    public void ToggleMenu() => TopRightMenu?.ToggleMenu();

    // 切换随身行囊快捷浮层。
    public void ToggleItemsPopup() => TopRightMenu?.ToggleItemsPopup();

    // 关闭右上角已展开的菜单或行囊浮层。
    public void ClosePopups() => TopRightMenu?.ClosePopups();
}
