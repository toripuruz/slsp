using Godot;
using TwinDragonsMod.TwinDragonsModCode.Duo;

/// <summary>MODの .pck を読み込み、戦闘中の動きを順に見せて終わる。</summary>
public partial class Main : Node2D
{
    private static readonly (double At, string Text, Action<DuoStage> Do)[] Script =
    [
        (0.0, "妹が前: 待機", _ => { }),
        (2.4, "妹が前: 攻撃", s => s.Play("Attack")),
        (3.1, "妹が前: 3連続の攻撃", s => s.Play("Attack")),
        (3.35, "", s => s.Play("Attack")),
        (3.6, "", s => s.Play("Attack")),
        (4.3, "妹が前: スキル", s => s.Play("Cast")),
        (4.7, "", s => s.Play("Cast")),
        (5.45, "妹が前: 被弾", s => s.Play("Hit")),
        (5.95, "", s => s.Play("Hit")),
        (6.1, "", s => s.Play("Hit")),
        (6.6, "交代: 妹が一撃を放って下がる", s => s.Play("Attack")),
        (6.75, "", s => s.SetFront(sister: false)),
        (7.4, "兄が前: 待機", _ => { }),
        (9.4, "兄が前: 攻撃", s => s.Play("Attack")),
        (10.1, "兄が前: 3連続の攻撃", s => s.Play("Attack")),
        (10.35, "", s => s.Play("Attack")),
        (10.6, "", s => s.Play("Attack")),
        (11.2, "兄が前: スキル", s => s.Play("Cast")),
        (11.6, "", s => s.Play("Cast")),
        (12.5, "兄が前: 被弾", s => s.Play("Hit")),
        (12.95, "", s => s.Play("Hit")),
        (13.1, "", s => s.Play("Hit")),
        (13.6, "交代: 兄が守って下がる", s => s.Play("Cast")),
        (13.6, "", s => s.SetFront(sister: true)),
        (14.4, "連続で交代しながら攻撃", s => { s.SetFront(false); s.Play("Attack"); }),
        (14.7, "", s => { s.SetFront(true); s.Play("Attack"); }),
        (15.0, "", s => { s.SetFront(false); s.Play("Attack"); }),
        (15.3, "", s => { s.SetFront(true); s.Play("Attack"); }),
        (16.0, "", s => s.SetFront(false)),
        (16.6, "交代しながら妹のスキル、すぐ交代", s => { s.SetFront(true); s.Play("Cast"); }),
        (16.85, "", s => s.SetFront(false)),
        (18.0, "倒れる", s => s.Play("Dead")),
        (19.8, "復活", s => s.Play("Revive")),
        (21.2, "", _ => { }),
    ];

    private DuoStage _stage = null!;
    private Label _label = null!;
    private double _time;
    private int _next;

    public override void _Ready()
    {
        var pck = OS.GetCmdlineUserArgs().FirstOrDefault() ?? throw new ArgumentException("-- の後に .pck のパスを付けてください");
        if (!ProjectSettings.LoadResourcePack(pck)) throw new FileNotFoundException(pck);

        // 本編の画面(1920×1080)の、左側だけを映す
        var creature = GD.Load<PackedScene>("res://TwinDragonsMod/scenes/combat.tres").Instantiate<Node2D>();
        creature.Position = new Vector2(400, 430);
        creature.Scale = Vector2.One * 1.15f;
        AddChild(creature);
        _stage = new DuoStage(creature.GetNode<Node2D>("Visuals"));

        _label = new Label { Position = new Vector2(24, 16) };
        _label.AddThemeFontSizeOverride("font_size", 26);
        _label.AddThemeFontOverride("font", new SystemFont { FontNames = ["Noto Sans CJK JP", "Yu Gothic UI", "IPAGothic", "WenQuanYi Zen Hei"] });
        AddChild(_label);
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, 960, 400), new Color("39414f"));
        DrawRect(new Rect2(0, 400, 960, 140), new Color("2a2f38"));
    }

    public override void _Process(double delta)
    {
        _time += delta;
        while (_next < Script.Length && _time >= Script[_next].At)
        {
            var (_, text, act) = Script[_next++];
            if (text != "") _label.Text = text;
            act(_stage);
        }
        if (_next == Script.Length) GetTree().Quit();
    }
}
