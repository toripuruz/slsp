using Godot;

namespace TwinDragonsMod.TwinDragonsModCode.Duo;

/// <summary>
/// 戦闘画面に立つ兄妹を動かす。構えの絵と打つ絵(Strike)を、位置、傾き、伸び縮みで動かす。
/// 髪と布の揺れと呼吸は、scenes/combat.tres のシェーダーがいつも動かしている。
/// Godotだけに頼り、ゲーム本体を使わないので、tools/CombatPreview でも同じものが動く。
/// </summary>
public sealed class DuoStage
{
    /// <summary>倒れ終わるまでの秒数。</summary>
    public const float DeathTime = 1.1f;

    // 立つ場所。原点は二人の足元の真ん中で、敵は右にいる
    private static readonly Spot Front = new(new(20, 0), 1f, Colors.White);
    private static readonly Spot Back = new(new(-105, -24), 0.84f, new(0.6f, 0.6f, 0.72f));

    private static readonly Color SisterGlow = new("ff5a3c");
    private static readonly Color BrotherGlow = new("5aa8ff");

    private readonly Node2D _visuals;
    private readonly Actor _sister;
    private readonly Actor _brother;
    private bool _sisterInFront = true;
    private bool _down;

    public bool IsDown => _down;

    /// <param name="visuals">combat.tres の Visuals。妹が前に立った形で始まる。</param>
    public DuoStage(Node2D visuals)
    {
        _visuals = visuals;
        _sister = new Actor(visuals.GetNode<Node2D>("Sister"), SisterGlow, Front);
        _brother = new Actor(visuals.GetNode<Node2D>("Brother"), BrotherGlow, Back);
    }

    private Actor InFront => _sisterInFront ? _sister : _brother;
    private Actor Behind => _sisterInFront ? _brother : _sister;

    /// <summary>ゲーム本体が呼ぶ、名前の付いた動き。</summary>
    public void Play(string trigger)
    {
        switch (trigger)
        {
            case "Attack": Attack(InFront); break;
            case "Cast" or "PowerUp": Guard(InFront); break;
            case "Hit": Hurt(); break;
            case "Dead": Die(); break;
            case "Idle" or "Revive": Revive(); break;
        }
    }

    /// <summary>前に立つ方を替える。動いている途中でも、今いる所から動き直す。</summary>
    public void SetFront(bool sister)
    {
        if (_sisterInFront == sister) return;
        _sisterInFront = sister;
        if (_down) return;

        if (sister)
        {
            // 兄は守りの構えのまま滑って下がり、妹が勢いよく飛び出す
            var hold = _brother.Striking ? 0.11 : 0;
            _brother.MoveTo(Back, 0.34, hop: 0, Tween.TransitionType.Sine, hold);
            if (_brother.Striking) _brother.Act(new(hold, _brother.Now) { Strike = true }, new(0.2, default));
            _sister.MoveTo(Front, 0.3, hop: 6, Tween.TransitionType.Back);
            _sister.Act(new(0.12, new() { Skew = 0.16f, Stretch = 0.05f, Gust = -26 }), new(0.24, default));
            Ghosts(_sister, 3);
        }
        else
        {
            // 妹は軽く跳んで下がり、兄が静かに前へ出る
            // 突いたばかりなら、突ききった形を少し見せてから跳ぶ
            var hold = _sister.Striking ? 0.11 : 0.01;
            _sister.MoveTo(Back, 0.34, hop: 62, Tween.TransitionType.Sine, hold);
            _sister.Act(new(hold, _sister.Now) { Strike = _sister.Striking },
                new(0.14, new() { Skew = -0.1f, Stretch = 0.06f, Gust = 24 }), new(0.16, new() { Stretch = -0.07f, Gust = -8 }), new(0.14, default));
            _brother.MoveTo(Front, 0.36, hop: 0, Tween.TransitionType.Cubic);
            _brother.Act(new(0.16, new() { Skew = 0.05f, Gust = -16 }), new(0.26, default));
        }

        // すれ違う頃に、重なる順を入れ替える
        var front = InFront;
        front.Slot.CreateTween().TweenCallback(Callable.From(() =>
        {
            if (front == InFront) _visuals.MoveChild(front.Slot, -1);
        })).SetDelay(0.12);
    }

    private void Attack(Actor who)
    {
        if (_down) return;
        // 前へ出ながら打つ時も、下がる方に隠れないようにする
        _visuals.MoveChild(who.Slot, -1);
        if (who == _sister)
        {
            // 腰の拳をさらに引き、踏み込んで正拳突き。突ききった形で一瞬止める。当たるのはカードのダメージが出る0.15秒の頃
            who.Act(new(0.08, new() { X = -30, Skew = -0.15f, Stretch = -0.06f, Gust = 10 }),
                new(0.06, new() { X = 84, Skew = 0.05f, Stretch = -0.05f, Gust = -22 }, Tween.TransitionType.Expo) { Strike = true },
                new(0.05, new() { X = 92, Stretch = 0.02f, Gust = -12 }) { Strike = true },
                new(0.15, new() { X = 96, Gust = 4 }) { Strike = true },
                new(0.07, new() { X = 52, Skew = -0.05f, Stretch = -0.05f, Gust = 14 }),
                new(0.2, default, Tween.TransitionType.Cubic));
            Ghosts(who, 2);
            Burst(who, 0.13);
        }
        else
        {
            // 片手を背に隠したまま、前の足で横蹴り。蹴りきって静止し、静かに戻る
            who.Act(new(0.07, new() { X = -12, Skew = -0.05f, Stretch = -0.04f }),
                new(0.05, new() { X = 30, Skew = -0.03f, Stretch = 0.02f, Gust = -16 }, Tween.TransitionType.Expo) { Strike = true },
                new(0.05, new() { X = 34, Gust = -6 }) { Strike = true },
                new(0.18, new() { X = 35, Gust = 3 }) { Strike = true },
                new(0.08, new() { X = 18, Stretch = -0.03f, Gust = 8 }),
                new(0.24, default, Tween.TransitionType.Sine));
            Ghosts(who, 1);
            Burst(who, 0.12);
        }
    }

    private void Guard(Actor who)
    {
        if (_down) return;
        who.Flash(who.Glow, 0.5f, 0.45);
        if (who == _sister)
            who.Act(new(0.08, new() { Stretch = -0.07f }), new(0.12, new() { Y = -24, Stretch = 0.06f, Gust = 6 }),
                new(0.1, new() { Stretch = -0.04f, Gust = -6 }), new(0.14, default));
        else
            who.Act(new(0.12, new() { X = 8, Stretch = -0.05f, Gust = -8 }), new(0.16, new() { X = 8, Stretch = -0.05f }),
                new(0.24, default));
    }

    private void Hurt()
    {
        if (_down) return;
        InFront.Flash(Colors.White, 0.75f, 0.2);
        InFront.Act(new(0.05, new() { X = -30, Skew = -0.16f, Gust = 22 }), new(0.08, new() { X = -24, Skew = -0.1f, Gust = 10 }),
            new(0.24, default));
        Behind.Act(new(0.07, new() { X = -8, Skew = -0.04f, Gust = 8 }), new(0.24, default));
    }

    private void Die()
    {
        if (_down) return;
        _down = true;
        InFront.Flash(Colors.White, 0.75f, 0.3);
        Fall(InFront, 0);
        Fall(Behind, 0.22);

        // 倒れた絵がまだ無いので、のけぞって沈み、影になる。負けた後の画面にも映るので、消しはしない
        static void Fall(Actor who, double delay) => who.Act(
            new(0.01 + delay, who.Now),
            new(0.1, new() { X = -34, Skew = -0.17f, Gust = 24 }, Tween.TransitionType.Expo),
            new(0.22, new() { X = -40, Skew = -0.1f, Stretch = -0.03f, Fade = 0.15f }),
            new(0.5, new() { X = -48, Y = 6, Skew = -0.22f, Stretch = -0.2f, Gust = -12, Fade = 1 }, Tween.TransitionType.Sine, Tween.EaseType.In));
    }

    private void Revive()
    {
        if (!_down) return;
        _down = false;
        _visuals.MoveChild(InFront.Slot, -1);
        InFront.MoveTo(Front, 0.3, 0, Tween.TransitionType.Sine);
        Behind.MoveTo(Back, 0.3, 0, Tween.TransitionType.Sine);
        foreach (var who in new[] { InFront, Behind })
        {
            who.Flash(Colors.White, 0.8f, 0.6);
            who.Act(new Key(0.4, default, Tween.TransitionType.Cubic));
        }
    }

    /// <summary>
    /// 拳や足の先で衝撃が弾ける。打つのはいつも前なので、前に立った時の位置に出す。
    /// 打ってすぐ下がっても付いていかないよう、本人とは別に置く。
    /// </summary>
    private void Burst(Actor who, double delay)
    {
        if (who.Slot.GetNodeOrNull<Sprite2D>("Burst") is not { } model) return;
        var tween = _visuals.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() =>
        {
            var burst = (Sprite2D)model.Duplicate();
            var material = (ShaderMaterial)model.Material.Duplicate();
            material.SetShaderParameter("seed", GD.Randf() * 10);
            burst.Material = material;
            _visuals.AddChild(burst);
            burst.Transform = new Transform2D(0, Vector2.One * Front.Scale, 0, Front.Position) * model.Transform;
            burst.Visible = true;
            var play = burst.CreateTween();
            play.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("progress", t)), 0.04f, 1f, 0.36);
            play.TweenCallback(Callable.From(burst.QueueFree));
        }));
    }

    /// <summary>速い動きの後ろに、薄い残像を残す。</summary>
    private void Ghosts(Actor who, int count)
    {
        var tween = who.Slot.CreateTween();
        for (var i = 0; i < count; i++)
        {
            tween.TweenInterval(i == 0 ? 0.06 : 0.035);
            tween.TweenCallback(Callable.From(() =>
            {
                var ghost = new Sprite2D
                {
                    Texture = who.Shown.Texture, Centered = false, Offset = who.Shown.Offset,
                    Modulate = new Color(who.Glow, 0.38f),
                };
                _visuals.AddChild(ghost);
                _visuals.MoveChild(ghost, 0);
                ghost.GlobalTransform = who.Shown.GlobalTransform;
                var fade = ghost.CreateTween();
                fade.TweenProperty(ghost, "modulate:a", 0f, 0.22);
                fade.TweenCallback(Callable.From(ghost.QueueFree));
            }));
        }
    }

    private readonly record struct Spot(Vector2 Position, float Scale, Color Tint);

    /// <summary>構えからのずれ。全部0なら、絵のまま。</summary>
    private readonly record struct Pose
    {
        public float X { get; init; }
        public float Y { get; init; }
        /// <summary>足を残した上半身の傾き。正で敵の方へ。</summary>
        public float Skew { get; init; }
        /// <summary>縦の伸び。その分、横は縮む。</summary>
        public float Stretch { get; init; }
        /// <summary>髪と布のなびき。負で後ろへ。</summary>
        public float Gust { get; init; }
        /// <summary>1で、倒れた時の暗さになる。</summary>
        public float Fade { get; init; }

        public static Pose Lerp(Pose a, Pose b, float t) => new()
        {
            X = Mathf.Lerp(a.X, b.X, t), Y = Mathf.Lerp(a.Y, b.Y, t),
            Skew = Mathf.Lerp(a.Skew, b.Skew, t), Stretch = Mathf.Lerp(a.Stretch, b.Stretch, t), Gust = Mathf.Lerp(a.Gust, b.Gust, t),
            Fade = Mathf.Lerp(a.Fade, b.Fade, t),
        };
    }

    private readonly record struct Key(double Time, Pose Pose,
        Tween.TransitionType Trans = Tween.TransitionType.Sine, Tween.EaseType Ease = Tween.EaseType.Out)
    {
        /// <summary>打つ絵に替える。絵が無ければ構えのまま。</summary>
        public bool Strike { get; init; }
    }

    /// <summary>兄か妹の一人。立つ場所(Slot)と、その場での動き(Pose)は別々に動くので、前へ出ながら打てる。</summary>
    private sealed class Actor(Node2D slot, Color glow, Spot start)
    {
        private readonly Node2D _pose = slot.GetNode<Node2D>("Pose");
        private readonly Node2D _shadow = slot.GetNode<Node2D>("Shadow");
        private Tween? _move, _act, _flash;
        // 跳んだ分は影に付けないので、立つ場所とは別に持つ
        private float _hop;
        private Spot _spot = start;

        public Node2D Slot => slot;
        private readonly Sprite2D _art = slot.GetNode<Sprite2D>("Pose/Art");
        private readonly Sprite2D? _strike = slot.GetNodeOrNull<Sprite2D>("Pose/Strike");

        public bool Striking => _strike is { Visible: true };
        /// <summary>今見えている絵。</summary>
        public Sprite2D Shown => _strike is { Visible: true } ? _strike : _art;
        public Color Glow => glow;
        public Pose Now { get; private set; }

        public void MoveTo(Spot to, double time, float hop, Tween.TransitionType trans, double delay = 0)
        {
            var (from, fromHop) = (_spot, _hop);
            _move?.Kill();
            _move = slot.CreateTween().SetParallel();
            _move.TweenMethod(Callable.From<float>(t =>
            {
                _spot = new(from.Position.Lerp(to.Position, t), Mathf.Lerp(from.Scale, to.Scale, t),
                    from.Tint.Lerp(to.Tint, Mathf.Clamp(t, 0, 1)));
                slot.Position = _spot.Position;
                slot.Scale = Vector2.One * _spot.Scale;
                slot.Modulate = _spot.Tint;
            }), 0f, 1f, time).SetTrans(trans).SetEase(trans == Tween.TransitionType.Sine ? Tween.EaseType.InOut : Tween.EaseType.Out).SetDelay(delay);
            _move.TweenMethod(Callable.From<float>(t =>
            {
                _hop = Mathf.Lerp(fromHop, 0, t) + hop * 4 * t * (1 - t);
                Apply(Now);
            }), 0f, 1f, time).SetDelay(delay);
        }

        public void Act(params Key[] keys)
        {
            _act?.Kill();
            _act = slot.CreateTween();
            var from = Now;
            foreach (var key in keys)
            {
                var start = from;
                _act.TweenMethod(Callable.From<float>(t =>
                    {
                        Show(key.Strike);
                        Apply(Pose.Lerp(start, key.Pose, t));
                    }), 0f, 1f, key.Time)
                    .SetTrans(key.Trans).SetEase(key.Ease);
                from = key.Pose;
            }
        }

        public void Flash(Color color, float strength, double time)
        {
            _flash?.Kill();
            _flash = slot.CreateTween();
            _flash.TweenMethod(Callable.From<float>(a => SetShader("flash", new Color(color, a))), strength, 0f, time);
        }

        private void Show(bool strike)
        {
            if (_strike == null) return;
            _strike.Visible = strike;
            _art.Visible = !strike;
        }

        private void SetShader(string name, Variant value)
        {
            ((ShaderMaterial)_art.Material).SetShaderParameter(name, value);
            (_strike?.Material as ShaderMaterial)?.SetShaderParameter(name, value);
        }

        private void Apply(Pose pose)
        {
            Now = pose;
            _pose.Position = new(pose.X, pose.Y - _hop);
            _pose.Skew = pose.Skew;
            _pose.Scale = new(1 - pose.Stretch * 0.6f, 1 + pose.Stretch);
            var light = 1 - 0.68f * pose.Fade;
            _pose.Modulate = new Color(light, light, light, 1 - 0.3f * pose.Fade);
            SetShader("gust", pose.Gust);

            // 影は足元についていき、跳ぶと小さく薄くなる
            var lift = Mathf.Clamp((_hop - pose.Y) / 160, 0, 0.6f);
            _shadow.Position = new(pose.X, -8);
            _shadow.Scale = new Vector2(1, 0.16f) * (1 - lift);
            _shadow.Modulate = new Color(Colors.White, 1 - lift);
        }
    }
}
