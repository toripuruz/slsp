using Godot;

namespace TwinDragonsMod.TwinDragonsModCode.Duo;

/// <summary>
/// 戦闘画面に立つ兄妹を動かす。構え、打つ(Strike)、スキル(Skill)、打たれる(Hurt)の絵を、位置、傾き、伸び縮みで動かす。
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
            var hold = HoldTime(_brother);
            _brother.MoveTo(Back, 0.34, hop: 0, Tween.TransitionType.Sine, hold);
            if (hold > 0) _brother.Act(new(hold, _brother.Now) { Look = _brother.Due }, new(0.2, default));
            _sister.MoveTo(Front, 0.3, hop: 6, Tween.TransitionType.Back);
            _sister.Act(new(0.12, new() { Skew = 0.16f, Stretch = 0.05f, Gust = -26 }), new(0.24, default));
            Ghosts(_sister, 3);
        }
        else
        {
            // 妹は軽く跳んで下がり、兄が静かに前へ出る
            // 突いたり踏み鳴らしたりしたばかりなら、その形を少し見せてから跳ぶ
            var hold = Math.Max(HoldTime(_sister), 0.01);
            _sister.MoveTo(Back, 0.34, hop: 62, Tween.TransitionType.Sine, hold);
            _sister.Act(new(hold, _sister.Now) { Look = _sister.Due },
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

    /// <summary>下がる前に、打つ絵やスキルの絵を見せておく秒数。まだ出ていない絵は、その分だけ長く見せる。</summary>
    private static double HoldTime(Actor who) => who.Due == Look.Stance ? 0 : who.Look == who.Due ? 0.11 : 0.2;

    private void Attack(Actor who)
    {
        if (_down) return;
        // 前へ出ながら打つ時も、下がる方に隠れないようにする
        _visuals.MoveChild(who.Slot, -1);
        if (who == _sister)
        {
            // 腰の拳をさらに引き、踏み込んで正拳突き。突ききった形で一瞬止める。当たるのはカードのダメージが出る0.15秒の頃
            who.Act(new(0.08, new() { X = -30, Skew = -0.15f, Stretch = -0.06f, Gust = 10 }),
                new(0.06, new() { X = 84, Skew = 0.05f, Stretch = -0.05f, Gust = -22 }, Tween.TransitionType.Expo) { Look = Look.Strike },
                new(0.05, new() { X = 92, Stretch = 0.02f, Gust = -12 }) { Look = Look.Strike },
                new(0.15, new() { X = 96, Gust = 4 }) { Look = Look.Strike },
                new(0.07, new() { X = 52, Skew = -0.05f, Stretch = -0.05f, Gust = 14 }),
                new(0.2, default, Tween.TransitionType.Cubic));
            Ghosts(who, 2);
            Burst(who, "Burst", 0.13, 0.36);
        }
        else
        {
            // 片手を背に隠したまま、前の足で横蹴り。蹴りきって静止し、静かに戻る
            who.Act(new(0.07, new() { X = -12, Skew = -0.05f, Stretch = -0.04f }),
                new(0.05, new() { X = 30, Skew = -0.03f, Stretch = 0.02f, Gust = -16 }, Tween.TransitionType.Expo) { Look = Look.Strike },
                new(0.05, new() { X = 34, Gust = -6 }) { Look = Look.Strike },
                new(0.18, new() { X = 35, Gust = 3 }) { Look = Look.Strike },
                new(0.08, new() { X = 18, Stretch = -0.03f, Gust = 8 }),
                new(0.24, default, Tween.TransitionType.Sine));
            Ghosts(who, 1);
            Burst(who, "Burst", 0.12, 0.36);
        }
    }

    private void Guard(Actor who)
    {
        if (_down) return;
        _visuals.MoveChild(who.Slot, -1);
        who.Flash(who.Glow, 0.28f, 0.45);
        if (who == _sister)
        {
            // 軽く伸び上がり、震脚で地面を踏み鳴らす。髪は一度沈んで跳ね上がり、足元から炎が上がる
            who.Act(new(0.09, new() { Y = -26, Stretch = 0.05f, Lift = 8 }),
                new(0.05, new() { Stretch = -0.1f, Lift = -34 }, Tween.TransitionType.Expo) { Look = Look.Skill },
                new(0.08, new() { Stretch = 0.03f, Lift = 16 }) { Look = Look.Skill },
                new(0.17, default) { Look = Look.Skill },
                new(0.06, new() { Stretch = -0.05f, Lift = 8 }),
                new(0.14, default));
            Burst(who, "SkillBurst", 0.11, 0.46, behind: true);
        }
        else
        {
            // 静かに腰を沈め、両手で大きな円を描く。手の間に光の輪が残る
            who.Act(new(0.09, new() { X = -6, Stretch = -0.03f, Gust = 4 }),
                new(0.1, new() { X = 4, Gust = -14, Lift = 5 }, Tween.TransitionType.Cubic) { Look = Look.Skill },
                new(0.26, new() { X = 9, Gust = 3 }) { Look = Look.Skill },
                new(0.07, new() { X = 4, Stretch = -0.03f, Gust = 6 }),
                new(0.2, default));
            Burst(who, "SkillBurst", 0.09, 0.5, behind: true);
        }
    }

    private void Hurt()
    {
        if (_down) return;
        InFront.Flash(Colors.White, 0.75f, 0.14);
        if (InFront == _sister)
            // 派手に弾かれ、のけぞったまま一瞬止まり、踏みとどまって戻る
            _sister.Act(new(0.04, new() { X = -34, Skew = -0.06f, Gust = 20 }, Tween.TransitionType.Expo) { Look = Look.Hurt },
                new(0.18, new() { X = -44, Gust = -3, Lift = 5 }) { Look = Look.Hurt },
                new(0.06, new() { X = -26, Skew = -0.06f, Stretch = -0.05f, Gust = -10 }),
                new(0.17, default));
        else
            // 腹に受けて押し込まれ、こらえて静かに構え直す
            _brother.Act(new(0.04, new() { X = -24, Gust = 16 }, Tween.TransitionType.Expo) { Look = Look.Hurt },
                new(0.2, new() { X = -40, Stretch = -0.02f, Gust = -2 }) { Look = Look.Hurt },
                new(0.06, new() { X = -22, Stretch = -0.03f, Gust = -6 }),
                new(0.18, default));
        Behind.Act(new(0.07, new() { X = -8, Skew = -0.04f, Gust = 8 }), new(0.24, default));
    }

    private void Die()
    {
        if (_down) return;
        _down = true;
        InFront.Flash(Colors.White, 0.75f, 0.3);
        Fall(InFront, 0);
        Fall(Behind, 0.22);

        // 倒れた絵がまだ無いので、打たれた絵のまま沈み、影になる。負けた後の画面にも映るので、消しはしない
        static void Fall(Actor who, double delay) => who.Act(
            new(0.01 + delay, who.Now),
            new(0.1, new() { X = -34, Gust = 20 }, Tween.TransitionType.Expo) { Look = Look.Hurt },
            new(0.22, new() { X = -44, Stretch = -0.03f, Fade = 0.15f }) { Look = Look.Hurt },
            new(0.5, new() { X = -50, Y = 6, Skew = -0.08f, Stretch = -0.2f, Gust = -8, Fade = 1 }, Tween.TransitionType.Sine, Tween.EaseType.In) { Look = Look.Hurt });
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
    /// 拳や足の先、足元で、衝撃や炎が弾ける。打つのはいつも前なので、前に立った時の位置に出す。
    /// 打ってすぐ下がっても付いていかないよう、本人とは別に置く。
    /// </summary>
    private void Burst(Actor who, string name, double delay, double time, bool behind = false)
    {
        if (who.Slot.GetNodeOrNull<Sprite2D>(name) is not { } model) return;
        var tween = _visuals.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() =>
        {
            var burst = (Sprite2D)model.Duplicate();
            var material = (ShaderMaterial)model.Material.Duplicate();
            material.SetShaderParameter("seed", GD.Randf() * 10);
            burst.Material = material;
            _visuals.AddChild(burst);
            if (behind) _visuals.MoveChild(burst, who.Slot.GetIndex());
            burst.Transform = new Transform2D(0, Vector2.One * Front.Scale, 0, Front.Position) * model.Transform;
            burst.Visible = true;
            var play = burst.CreateTween();
            play.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("progress", t)), 0.04f, 1f, time);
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
        /// <summary>髪と布の跳ね上がり。負で沈む。</summary>
        public float Lift { get; init; }
        /// <summary>1で、倒れた時の暗さになる。</summary>
        public float Fade { get; init; }

        public static Pose Lerp(Pose a, Pose b, float t) => new()
        {
            X = Mathf.Lerp(a.X, b.X, t), Y = Mathf.Lerp(a.Y, b.Y, t),
            Skew = Mathf.Lerp(a.Skew, b.Skew, t), Stretch = Mathf.Lerp(a.Stretch, b.Stretch, t), Gust = Mathf.Lerp(a.Gust, b.Gust, t),
            Lift = Mathf.Lerp(a.Lift, b.Lift, t), Fade = Mathf.Lerp(a.Fade, b.Fade, t),
        };
    }

    private enum Look { Stance, Strike, Skill, Hurt }

    private readonly record struct Key(double Time, Pose Pose,
        Tween.TransitionType Trans = Tween.TransitionType.Sine, Tween.EaseType Ease = Tween.EaseType.Out)
    {
        /// <summary>見せる絵。その絵が無ければ構えのまま。</summary>
        public Look Look { get; init; }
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
        // Look の順
        private readonly Sprite2D?[] _arts =
            [slot.GetNode<Sprite2D>("Pose/Art"), slot.GetNodeOrNull<Sprite2D>("Pose/Strike"), slot.GetNodeOrNull<Sprite2D>("Pose/Skill"),
             slot.GetNodeOrNull<Sprite2D>("Pose/Hurt")];

        public Look Look { get; private set; }
        /// <summary>今の動きで見せている、またはこれから見せる絵。見せ終わっていれば構え。</summary>
        public Look Due { get; private set; }
        /// <summary>今見えている絵。</summary>
        public Sprite2D Shown => _arts[(int)Look]!;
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
            Due = keys.FirstOrDefault(k => k.Look != Look.Stance).Look;
            foreach (var (key, i) in keys.Select((k, i) => (k, i)))
            {
                var start = from;
                var due = keys.Skip(i).FirstOrDefault(k => k.Look != Look.Stance).Look;
                _act.TweenMethod(Callable.From<float>(t =>
                    {
                        Show(key.Look);
                        Due = due;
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

        private void Show(Look look)
        {
            Look = _arts[(int)look] == null ? Look.Stance : look;
            foreach (var art in _arts)
                if (art != null) art.Visible = art == Shown;
        }

        private void SetShader(string name, Variant value)
        {
            foreach (var art in _arts)
                (art?.Material as ShaderMaterial)?.SetShaderParameter(name, value);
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
            SetShader("lift", pose.Lift);

            // 影は足元についていき、跳ぶと小さく薄くなる
            var lift = Mathf.Clamp((_hop - pose.Y) / 160, 0, 0.6f);
            _shadow.Position = new(pose.X, -8);
            _shadow.Scale = new Vector2(1, 0.16f) * (1 - lift);
            // スキルの時は、足元の光で影が薄れる
            _shadow.Modulate = new Color(Colors.White, (1 - lift) * (Look == Look.Skill ? 0.3f : 1));
        }
    }
}
