using static TwinDragons.Rules.DragonType;
using static TwinDragons.Rules.SpecKind;
using static TwinDragons.Rules.SpecRarity;
using Vars = System.Collections.Generic.Dictionary<string, TwinDragons.Rules.Num>;

namespace TwinDragons.Rules;

/// <summary>
/// 双龍の数値と効果の一覧。バランス調整はこのファイルだけを直す。new(12, 16) は「通常12、強化後16」。
/// 赤龍は妹、青龍は兄、紫龍は二人のカード。使ったカードの持ち主が前に立ち、紫龍を使うと必ず交代する。
/// 前にいる方のカードを続けて使うとためが増え、交代する時に、下がる方がためを放つ。ためと交代は、カードの効果より先に起きる。
/// 共通のカードはストライクと防御だけで、交代もためも起こさない。
/// 説明文は localization の cards.json と powers.json。
/// ここの数値は、カード調整ツールが起動時と保存時に上書きすることがある(MODのEditor)。
/// </summary>
public static class DuoCards
{
    public static int StartingHp = 74, StartingGold = 99;
    /// <summary>対の龍佩</summary>
    public static int StartBlow = 4, StartGuard = 3;
    /// <summary>双龍の宝珠(対の龍佩の強化版)</summary>
    public static int PearlBlow = 7, PearlGuard = 5;
    /// <summary>放つ時にこれだけためていれば、追加の効果が出る。妹の一撃は敵全体に当たり、兄の守りは破滅も与える。</summary>
    public static int FullCharge = 3;

    // ---- 初期レリック「対の龍佩」の2つの働き。阿吽の呼吸があれば、交代のたびに両方が働く ----

    /// <summary>妹の一撃。ため1つごとに、もう1回分強くなる。</summary>
    public static readonly PowerSpec SisterBlow = new("DuoSisterBlow")
    {
        SwitchOut = p => !Acts(p, Red) ? Task.CompletedTask
            : p.Charge >= FullCharge ? p.DamageAllEnemies(p.Amount * (1 + p.Charge))
            : p.DamageEnemy(p.Amount * (1 + p.Charge)),
    };

    /// <summary>兄の守り</summary>
    public static readonly PowerSpec BrotherGuard = new("DuoBrotherGuard")
    {
        SwitchOut = async p =>
        {
            if (!Acts(p, Blue)) return;
            var block = p.Amount * (1 + p.Charge);
            await p.GainBlock(block);
            if (p.Charge >= FullCharge || p.Has(Clarity!.Power!)) await p.DoomAllEnemies(block);
        },
    };

    // ---- カードが付ける、一時的なパワー ----

    /// <summary>活力。次のアタックの1発ごとに乗り、そのアタックで使い切る。</summary>
    public static readonly PowerSpec Vigor = new("DuoVigor")
    {
        DamageBonus = (amount, _) => amount,
        AfterCard = (p, card) => card.IsAttack ? p.Lose(p.Amount) : Task.CompletedTask,
    };
    /// <summary>筋力</summary>
    public static readonly PowerSpec Strength = new("DuoStrength") { DamageBonus = (amount, _) => amount };
    /// <summary>腹ごしらえ。次のターンだけエナジーが増える。</summary>
    public static readonly PowerSpec NextEnergy = new("DuoNextEnergy")
    {
        TurnStart = async p =>
        {
            await p.GainEnergy(p.Amount);
            await p.Lose(p.Amount);
        },
    };
    /// <summary>手料理。次のターンだけ、多く引く。</summary>
    public static readonly PowerSpec NextDraw = new("DuoNextDraw")
    {
        TurnStart = async p =>
        {
            await p.Draw(p.Amount);
            await p.Lose(p.Amount);
        },
    };
    /// <summary>残心</summary>
    public static readonly PowerSpec Lingering = new("DuoLingering") { KeepsHand = true };
    /// <summary>点穴。ターンの始めごとに1つずつ進み、最後に破滅になる。使ったターンが違えば、別々に数える。</summary>
    public static readonly PowerSpec Point1 = new("DuoPoint1") { TurnStart = async p => { await p.DoomAllEnemies(p.Amount); await p.Lose(p.Amount); } };
    public static readonly PowerSpec Point2 = new("DuoPoint2") { TurnStart = async p => { await p.GainPower(Point1, p.Amount); await p.Lose(p.Amount); } };
    public static readonly PowerSpec Point3 = new("DuoPoint3") { TurnStart = async p => { await p.GainPower(Point2, p.Amount); await p.Lose(p.Amount); } };
    /// <summary>水鏡</summary>
    public static readonly PowerSpec StillBlock = new("DuoStillBlock") { KeepsBlock = true };
    /// <summary>先の先</summary>
    public static readonly PowerSpec Encore = new("DuoEncore") { RepeatsNextCard = true };

    /// <summary>阿吽の霊薬。このターンだけ、阿吽の呼吸と同じ働きをする。</summary>
    public static readonly PowerSpec UnisonDraught = new("DuoUnisonDraught") { HasNoAmount = true, TurnEnd = p => p.Lose(p.Amount) };

    // ---- 初期デッキ ----

    public static readonly CardSpec Strike = Hit("DuoStrike", Neutral, Basic, 1, new(6, 9));
    public static readonly CardSpec Defend = Guard("DuoDefend", Neutral, Basic, 1, new(5, 8));

    /// <summary>先駆け。後詰めと山札から呼び合い、初期デッキでも交代できるようにする。</summary>
    public static readonly CardSpec Vanguard = new("DuoVanguard", Red, Attack, Basic, 1,
        new Vars { [V.Damage] = new(6, 9) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.FetchFromDraw("DuoRearguard");
        });

    /// <summary>後詰め</summary>
    public static readonly CardSpec Rearguard = new("DuoRearguard", Blue, Skill, Basic, 1,
        new Vars { [V.Block] = new(5, 8) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.FetchFromDraw("DuoVanguard");
        });

    // ---- 赤龍: 妹で長くため、重い一撃を放つ ----

    /// <summary>勢いあまって。妹の捨身は、HPではなく自分への破滅で払う。</summary>
    public static readonly CardSpec DrivingPunch = new("DuoDrivingPunch", Red, Attack, Common, 1,
        new Vars { [V.Damage] = new(12, 16), [V.SelfDoom] = 4 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.DoomSelf(c[V.SelfDoom]);
        });
    /// <summary>踏み込み</summary>
    public static readonly CardSpec StepIn = Hit("DuoStepIn", Red, Common, 0, new(5, 8));

    /// <summary>震脚。妹の一撃が育つことを、コモンのうちから見せる。</summary>
    public static readonly CardSpec Stomp = new("DuoStomp", Red, Attack, Common, 1,
        new Vars { [V.Damage] = new(6, 8), [V.Blow] = new(1, 2) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.GainPower(SisterBlow, c[V.Blow]);
        });

    /// <summary>任せた！</summary>
    public static readonly CardSpec YourTurn = Hit("DuoYourTurn", Red, Common, 1, new(6, 9)) with { HandsOver = true };

    /// <summary>十八番</summary>
    public static readonly CardSpec Signature = Hit("DuoSignature", Red, Common, 2, new(8, 11),
        (V.PerDeck, new(3, 4)), s => s[V.PerDeck] * s.Deck.Reds);

    /// <summary>捨て身。自分の破滅を力に変える。</summary>
    public static readonly CardSpec AllOut = new("DuoAllOut", Red, Attack, Uncommon, 2,
        new Vars { [V.Damage] = new(16, 21), [V.SelfDoom] = 6 },
        async c =>
        {
            await c.Attack(c[V.Damage] + c.OwnDoom);
            await c.DoomSelf(c[V.SelfDoom]);
        })
    { Extra = s => s.OwnDoom };

    /// <summary>へこたれない</summary>
    public static readonly CardSpec Undaunted = Guard("DuoUndaunted", Red, Uncommon, 1, new(6, 8), (V.PerCharge, new(2, 3)), PerCharge);

    /// <summary>一意専心</summary>
    public static readonly CardSpec SingleMind = PowerCard("DuoSingleMind", Red, Uncommon, 1, new(2, 3),
        new("DuoSingleMindPower")
        {
            TurnEnd = p => p.Front == Red ? p.GainPower(SisterBlow, p.Amount) : Task.CompletedTask,
        });

    /// <summary>赤龍・落日。ためを使わずに、妹の一撃を重ねる。</summary>
    public static readonly CardSpec Sunset = Hit("DuoSunset", Red, Rare, 2, new(12, 18), null, BlowNow);

    /// <summary>力こぶ</summary>
    public static readonly CardSpec Flex = new("DuoFlex", Red, Skill, Common, 1,
        new Vars { [V.Block] = new(6, 9), [V.Charge] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainCharge(c[V.Charge]);
        });

    /// <summary>鉄山靠</summary>
    public static readonly CardSpec IronShoulder = new("DuoIronShoulder", Red, Attack, Uncommon, 2,
        new Vars { [V.Damage] = new(10, 13), [V.Block] = new(7, 10) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Attack(c[V.Damage]);
        });

    /// <summary>発勁。交代せずに、ためをその場で使い切る。</summary>
    public static readonly CardSpec ExplosiveForce = new("DuoExplosiveForce", Red, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(4, 6), [V.PerCharge] = new(6, 8) },
        async c =>
        {
            await c.Attack(c[V.Damage] + PerCharge(c));
            await c.LoseCharge();
        })
    { Extra = PerCharge };

    /// <summary>猛虎</summary>
    public static readonly CardSpec FierceTiger = PowerCard("DuoFierceTiger", Red, Uncommon, 1, new(3, 4),
        new("DuoFierceTigerPower") { AfterCard = (p, card) => card.Charged ? p.DamageAllEnemies(p.Amount) : Task.CompletedTask });

    /// <summary>溜め突き</summary>
    public static readonly CardSpec WindUp = Hit("DuoWindUp", Red, Uncommon, 2, new(12, 15), (V.RetainGrowth, new(6, 9))) with { Retain = true };

    /// <summary>全部のせ！</summary>
    public static readonly CardSpec Reckless = new("DuoReckless", Red, Attack, Uncommon, 1,
        new Vars { [V.PerHand] = new(6, 8) },
        async c =>
        {
            var damage = WholeHand(c);
            await c.DiscardHand();
            await c.Attack(damage);
        })
    { Extra = WholeHand };

    /// <summary>武者震い</summary>
    public static readonly CardSpec Thrill = new("DuoThrill", Red, Skill, Uncommon, 0,
        new Vars { [V.Charge] = new(2, 3) }, c => c.GainCharge(c[V.Charge])) { Exhaust = true };

    /// <summary>もう一発！</summary>
    public static readonly CardSpec OnceMore = new("DuoOnceMore", Red, Attack, Uncommon, 1,
        new Vars(), c => c.Attack(BlowNow(c))) { Exhaust = true, UpgradeCostBy = -1, Extra = BlowNow };

    /// <summary>赤龍・焔舞</summary>
    public static readonly CardSpec FlameDance = new("DuoFlameDance", Red, Attack, Rare, 0,
        new Vars { [V.Damage] = new(9, 12) }, c => c.Attack(c[V.Damage], c.EnergySpent)) { CostsAll = true };

    /// <summary>猪突猛進</summary>
    public static readonly CardSpec Headlong = new("DuoHeadlong", Red, Power, Rare, 2,
        new Vars { [V.Power] = 1 }, c => c.GainPower(Headlong!.Power!, c[V.Power]))
    { Power = new("DuoHeadlongPower") { AddsCharge = true }, UpgradeCostBy = -1 };

    /// <summary>百歩神拳。ためるほど撃ちやすくなり、撃つと空になる。</summary>
    public static readonly CardSpec HundredPaces = new("DuoHundredPaces", Red, Attack, Rare, 5,
        new Vars { [V.Damage] = new(32, 42) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.LoseCharge();
        })
    { TargetsAll = true, CheaperPerCharge = true };

    /// <summary>負けず嫌い</summary>
    public static readonly CardSpec SoreLoser = PowerCard("DuoSoreLoser", Red, Rare, 1, new(1, 2),
        new("DuoSoreLoserPower") { AfterOwnDoom = p => p.GainPower(Strength, p.Amount) });

    /// <summary>震天</summary>
    public static readonly CardSpec SkyShaker = new("DuoSkyShaker", Red, Skill, Rare, 1,
        new Vars(), c => c.GainCharge(c.Charge)) { Exhaust = true, UpgradeCostBy = -1 };

    /// <summary>倒れない！</summary>
    public static readonly CardSpec Guts = new("DuoGuts", Red, Skill, Rare, 1,
        new Vars(), c => c.GainPower(Guts!.Power!, 1))
    { Power = new("DuoGutsPower") { KeepsAlive = true, HasNoAmount = true }, Exhaust = true, UpgradeCostBy = -1 };

    /// <summary>総力戦</summary>
    public static readonly CardSpec AllHands = Hit("DuoAllHands", Red, Rare, 2, new(10, 12), (V.PerHand, new(8, 11)),
        s => s[V.PerHand] * s.OtherCardsInHandOf(Red)) with { TargetsAll = true };

    // ---- 青龍: 兄で守りながら、破滅で追い詰める ----

    /// <summary>掌打</summary>
    public static readonly CardSpec PalmStrike = new("DuoPalmStrike", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 9), [V.Doom] = new(5, 8) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyDoom(c[V.Doom]);
        });

    // 連撃は、元のダメージを小さくしすぎず、回数が増える効果は作らない

    /// <summary>旋脚</summary>
    public static readonly CardSpec WhirlKick = Combo("DuoWhirlKick", Common, 1, new(5, 7), 2);

    /// <summary>いなし。守りながら破滅を積むことを、コモンのうちから見せる。</summary>
    public static readonly CardSpec Parry = new("DuoParry", Blue, Skill, Common, 1,
        new Vars { [V.Block] = new(6, 9), [V.Doom] = new(4, 6) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.ApplyDoom(c[V.Doom]);
        });

    /// <summary>引き手</summary>
    public static readonly CardSpec PullingHand = Guard("DuoPullingHand", Blue, Common, 1, new(6, 9)) with { HandsOver = true };

    /// <summary>百花繚乱</summary>
    public static readonly CardSpec HundredFlowers = new("DuoHundredFlowers", Blue, Skill, Common, 2,
        new Vars { [V.Doom] = new(8, 14), [V.PerDeck] = 2 }, c => c.ApplyDoom(c[V.Doom] + PerName(c))) { Extra = PerName };

    /// <summary>連環掌</summary>
    public static readonly CardSpec LinkedPalms = Combo("DuoLinkedPalms", Uncommon, 1, new(4, 5), 3);

    /// <summary>円の歩法</summary>
    public static readonly CardSpec CircleStep = Guard("DuoCircleStep", Blue, Uncommon, 1, new(6, 8), (V.PerCharge, new(2, 3)), PerCharge);

    /// <summary>心眼</summary>
    public static readonly CardSpec MindsEye = new("DuoMindsEye", Blue, Power, Uncommon, 1,
        new Vars { [V.Power] = new(2, 3) }, c => c.GainPower(BrotherGuard, c[V.Power]));

    /// <summary>千変万化</summary>
    public static readonly CardSpec ThousandArts = PowerCard("DuoThousandArts", Blue, Uncommon, 1, new(1, 2),
        new("DuoThousandArtsPower")
        {
            AfterCard = (p, _) => p.DoomAllEnemies(p.Amount),
            TurnEnd = p => p.Front == Blue ? p.GainPower(ThousandArts!.Power!, 1) : Task.CompletedTask,
        });

    /// <summary>青龍・千手。積み上げたブロックを、そのまま決め手に変える。</summary>
    public static readonly CardSpec ThousandHands = new("DuoThousandHands", Blue, Skill, Rare, 2,
        new Vars { [V.Block] = new(10, 14) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.ApplyDoom(c.Block);
        })
    { TargetsAll = true };

    /// <summary>見極め</summary>
    public static readonly CardSpec Discern = new("DuoDiscern", Blue, Skill, Common, 0,
        new Vars { [V.Doom] = 3, [V.Draw] = new(1, 2) },
        async c =>
        {
            await c.ApplyDoom(c[V.Doom]);
            await c.Draw(c[V.Draw]);
        });

    /// <summary>虚実</summary>
    public static readonly CardSpec Feint = new("DuoFeint", Blue, Skill, Uncommon, 1,
        new Vars { [V.Doom] = new(7, 10), [V.Draw] = 2 },
        async c =>
        {
            await c.ApplyDoom(c[V.Doom]);
            await c.Draw(c[V.Draw]);
        });

    /// <summary>鶴の構え</summary>
    public static readonly CardSpec CraneStance = PowerCard("DuoCraneStance", Blue, Uncommon, 1, new(1, 2),
        new("DuoCraneStancePower") { TurnStart = p => p.Front == Blue ? p.Draw(p.Amount) : Task.CompletedTask });

    /// <summary>点穴。3ターン後に効く。</summary>
    public static readonly CardSpec PressurePoint = new("DuoPressurePoint", Blue, Skill, Uncommon, 1,
        new Vars { [V.Doom] = new(30, 40) }, c => c.DoomLater(Point3, c[V.Doom]));

    /// <summary>一手。多くは動かない兄らしく、最初の1枚に使うと2倍。</summary>
    public static readonly CardSpec OneMove = new("DuoOneMove", Blue, Skill, Uncommon, 2,
        new Vars { [V.Doom] = new(18, 24) }, c => c.ApplyDoom(c[V.Doom] + IfFirst(c)))
    { TargetsAll = true, Extra = IfFirst, IsPrimed = s => s.OtherCardsThisTurn == 0 };

    /// <summary>化勁</summary>
    public static readonly CardSpec Neutralize = new("DuoNeutralize", Blue, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(8, 10), [V.Doom] = new(8, 12) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            if (c.EnemyWillAttack) await c.ApplyDoom(c[V.Doom]);
        })
    { IsPrimed = s => s.EnemyWillAttack };

    /// <summary>流水</summary>
    public static readonly CardSpec FlowingWater = PowerCard("DuoFlowingWater", Blue, Uncommon, 1, new(2, 3),
        new("DuoFlowingWaterPower") { AfterBlock = p => p.DoomAllEnemies(p.Amount) });

    /// <summary>明鏡止水。ためが少ないまま何度も下がるデッキでも、破滅を積めるようになる。</summary>
    public static readonly CardSpec Clarity = new("DuoClarity", Blue, Power, Rare, 1,
        new Vars(), c => c.GainPower(Clarity!.Power!, 1))
    { Power = new("DuoClarityPower") { HasNoAmount = true }, UpgradeCostBy = -1 };

    /// <summary>無影脚</summary>
    public static readonly CardSpec ShadowlessKick = new("DuoShadowlessKick", Blue, Attack, Rare, 1,
        new Vars { [V.Damage] = new(7, 9), [V.Hits] = 2 },
        c => c.Attack(c[V.Damage], c[V.Hits] + (c.EnemyDoom > 0 ? 1 : 0))) { IsPrimed = s => s.EnemyDoom > 0 };

    /// <summary>先の先</summary>
    public static readonly CardSpec StrikeFirst = new("DuoStrikeFirst", Blue, Skill, Rare, 1,
        new Vars(), c => c.GainPower(Encore, 1)) { UpgradeCostBy = -1 };

    /// <summary>千里眼</summary>
    public static readonly CardSpec Clairvoyance = new("DuoClairvoyance", Blue, Skill, Rare, 1,
        new Vars { [V.Draw] = new(7, 9) }, c => c.Draw(Math.Max(0, c[V.Draw] - c.OtherCardsInHand)));

    /// <summary>秘孔</summary>
    public static readonly CardSpec HiddenPoint = new("DuoHiddenPoint", Blue, Skill, Rare, 1,
        new Vars(), c => c.ApplyDoom(DoomNow(c))) { Exhaust = true, UpgradeCostBy = -1, Extra = DoomNow, AimsAtEnemy = true };

    /// <summary>青龍・水鏡</summary>
    public static readonly CardSpec WaterMirror = new("DuoWaterMirror", Blue, Skill, Rare, 2,
        new Vars { [V.Block] = new(14, 19) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainPower(StillBlock, 1);
        });

    // ---- 紫龍: 何度も交代する ----

    /// <summary>早替わり</summary>
    public static readonly CardSpec QuickChange = Guard("DuoQuickChange", Purple, Common, 0, new(3, 6));

    /// <summary>双龍掌</summary>
    public static readonly CardSpec TwinDragonPalm = Hit("DuoTwinDragonPalm", Purple, Common, 1, new(5, 7),
        (V.PerTurnCross, new(2, 3)), PerSwitch);

    /// <summary>比翼連理</summary>
    public static readonly CardSpec PairedWings = Hit("DuoPairedWings", Purple, Common, 1, new(6, 8),
        (V.PerDeck, new(2, 3)), s => s[V.PerDeck] * s.Deck.Pairs);

    /// <summary>紅蒼脚</summary>
    public static readonly CardSpec CrimsonAzureKick = new("DuoCrimsonAzureKick", Purple, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Energy] = 1, [V.Kinds] = 2 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            if (Often(c)) await c.GainEnergy(c[V.Energy]);
        })
    { IsPrimed = Often };

    /// <summary>手料理。兄が作り、妹が食べて、次のターンに元気になる。</summary>
    public static readonly CardSpec HomeCooking = new("DuoHomeCooking", Purple, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(4, 7), [V.Energy] = 1, [V.Draw] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainPower(NextEnergy, c[V.Energy]);
            await c.GainPower(NextDraw, c[V.Draw]);
        });

    /// <summary>陰陽掌</summary>
    public static readonly CardSpec YinYangPalm = Hit("DuoYinYangPalm", Purple, Uncommon, 1, new(5, 9),
        (V.PerCross, 1), s => s[V.PerCross] * s.CrossingsThisCombat);

    /// <summary>共鳴</summary>
    public static readonly CardSpec Resonance = PowerCard("DuoResonance", Purple, Uncommon, 1, new(2, 3),
        new("DuoResonancePower")
        {
            SwitchOut = p => p.DamageAllEnemies(p.Amount),
            TurnEnd = p => p.CrossingsThisTurn >= 2 ? p.GainPower(Resonance!.Power!, 1) : Task.CompletedTask,
        });

    /// <summary>紫龍・天衝</summary>
    public static readonly CardSpec Ascension = Hit("DuoAscension", Purple, Rare, 2, new(12, 16),
        (V.PerTurnCross, new(6, 8)), PerSwitch);

    /// <summary>阿吽の呼吸</summary>
    public static readonly CardSpec Unison = new("DuoUnison", Purple, Power, Rare, 2,
        new Vars(), c => c.GainPower(Unison!.Power!, 1))
    { Power = new("DuoUnisonPower") { HasNoAmount = true }, UpgradeCostBy = -1 };

    /// <summary>二人三脚。先に1回、効果の後にもう1回交代するので、前にいる方は変わらない。</summary>
    public static readonly CardSpec ThreeLegged = new("DuoThreeLegged", Purple, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(3, 6), [V.Draw] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Draw(c[V.Draw]);
        })
    { HandsOver = true };

    /// <summary>お説教。妹の無茶を、兄が守りに変える。</summary>
    public static readonly CardSpec Scolding = new("DuoScolding", Purple, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(6, 9) },
        async c =>
        {
            var doom = c.OwnDoom;
            await c.LoseOwnDoom(doom);
            await c.GainBlock(c[V.Block] + doom);
        })
    { Extra = s => s.OwnDoom };

    /// <summary>以心伝心</summary>
    public static readonly CardSpec Telepathy = new("DuoTelepathy", Purple, Power, Uncommon, 2,
        new Vars { [V.Power] = 2 }, c => c.GainPower(Telepathy!.Power!, c[V.Power]))
    {
        Power = new("DuoTelepathyPower") { SwitchOut = p => p.CrossingsThisTurn == 1 ? p.Draw(p.Amount) : Task.CompletedTask },
        UpgradeCostBy = -1,
    };

    /// <summary>庇い合い</summary>
    public static readonly CardSpec CoverEachOther = PowerCard("DuoCoverEachOther", Purple, Uncommon, 1, new(2, 3),
        new("DuoCoverEachOtherPower") { SwitchOut = p => p.GainBlock(p.Amount) });

    /// <summary>双龍乱舞</summary>
    public static readonly CardSpec WildDance = new("DuoWildDance", Purple, Power, Rare, 3,
        new Vars { [V.Power] = 1 }, c => c.GainPower(WildDance!.Power!, c[V.Power]))
    { Power = new("DuoWildDancePower") { SwitchOut = p => p.GainPower(Strength, p.Amount) }, UpgradeCostBy = -1 };

    /// <summary>せーの！。ためるほど強い、二人の同時攻撃。</summary>
    public static readonly CardSpec Combination = Hit("DuoCombination", Purple, Rare, 2, new(12, 16)) with { ReleasesBoth = true };

    /// <summary>影拳。分身で手札に加わる。</summary>
    public static readonly CardSpec ShadowFist = Hit("DuoShadowFist", Purple, Token, 0, new(5, 8)) with { Exhaust = true };

    /// <summary>分身</summary>
    public static readonly CardSpec Doubles = new("DuoDoubles", Purple, Skill, Rare, 1,
        new Vars { [V.Bonus] = 2 }, c => c.AddToHand(ShadowFist, c[V.Bonus]));

    /// <summary>双龍の理</summary>
    public static readonly CardSpec DragonTruth = new("DuoDragonTruth", Purple, Skill, Rare, 0,
        new Vars { [V.Kinds] = 3, [V.Energy] = new(2, 3), [V.Draw] = 2 },
        async c =>
        {
            if (c.CrossingsThisTurn < c[V.Kinds]) return;
            await c.GainEnergy(c[V.Energy]);
            await c.Draw(c[V.Draw]);
        })
    { Exhaust = true, IsPrimed = s => s.CrossingsThisTurn >= s[V.Kinds] };

    /// <summary>兄妹喧嘩</summary>
    public static readonly CardSpec Quarrel = new("DuoQuarrel", Purple, Power, Rare, 1,
        new Vars(), c => c.GainPower(Quarrel!.Power!, 1))
    { Power = new("DuoQuarrelPower") { TurnStart = p => p.Switch(), HasNoAmount = true }, UpgradeCostBy = -1 };

    // ---- どのデッキでも使いやすい、仕組みに頼らないカード。色は持ち主に合わせて振り分けた ----

    /// <summary>回し蹴り</summary>
    public static readonly CardSpec Roundhouse = Hit("DuoRoundhouse", Red, Common, 1, new(8, 11)) with { TargetsAll = true };
    /// <summary>飛び退き</summary>
    public static readonly CardSpec LeapBack = Guard("DuoLeapBack", Blue, Common, 0, new(4, 7));
    /// <summary>腹ごしらえ</summary>
    public static readonly CardSpec FullStomach = new("DuoFullStomach", Red, Skill, Common, 2,
        new Vars { [V.Block] = new(10, 14), [V.Charge] = 1, [V.Energy] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainCharge(c[V.Charge]);
            await c.GainPower(NextEnergy, c[V.Energy]);
        });
    /// <summary>調息。妹を落ち着かせる。</summary>
    public static readonly CardSpec DeepBreath = new("DuoDeepBreath", Blue, Skill, Uncommon, 1,
        new Vars { [V.Draw] = new(3, 4), [V.Calm] = 5 },
        async c =>
        {
            await c.Draw(c[V.Draw]);
            await c.LoseOwnDoom(c[V.Calm]);
        });

    /// <summary>残心</summary>
    public static readonly CardSpec Composure = new("DuoComposure", Blue, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(7, 10) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainPower(Lingering, 1);
        });

    /// <summary>気合一閃</summary>
    public static readonly CardSpec Spirit = new("DuoSpirit", Red, Skill, Uncommon, 0,
        new Vars { [V.Energy] = new(2, 3) }, c => c.GainEnergy(c[V.Energy])) { Exhaust = true };

    /// <summary>兄妹稽古。初期デッキの8枚が、交代とために関わるようになる。</summary>
    public static readonly CardSpec SiblingPractice = new("DuoSiblingPractice", Purple, Power, Uncommon, 1,
        new Vars(), c => c.GainPower(SiblingPractice!.Power!, 1))
    {
        Power = new("DuoSiblingPracticePower") { HasNoAmount = true, Recolors = c => c.Name switch { "DuoStrike" => Red, "DuoDefend" => Blue, _ => null } },
        UpgradeCostBy = -1,
    };

    /// <summary>小手返し</summary>
    public static readonly CardSpec WristThrow = new("DuoWristThrow", Blue, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(8, 11), [V.Weak] = new(2, 3) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            if (c.EnemyWillAttack) await c.ApplyWeak(c[V.Weak]);
        })
    { IsPrimed = s => s.EnemyWillAttack };

    /// <summary>昔の仕事。破滅が届いた敵を、敵のターンを待たずに倒す。</summary>
    public static readonly CardSpec OldTrade = new("DuoOldTrade", Blue, Skill, Rare, 1,
        new Vars { [V.Doom] = new(14, 20) },
        async c =>
        {
            await c.ApplyDoom(c[V.Doom]);
            await c.FinishDoomed();
        })
    { IsPrimed = s => s.EnemyHp <= s.EnemyDoom + s[V.Doom] };

    private const int RampageDoom = 5;

    /// <summary>龍に呑まれて。兄が前にいる間は静まる。</summary>
    public static readonly CardSpec Rampage = new("DuoRampage", Red, Power, Rare, 1,
        new Vars { [V.Power] = new(3, 4), [V.SelfDoom] = RampageDoom }, c => c.GainPower(Rampage!.Power!, c[V.Power]))
    {
        Power = new("DuoRampagePower")
        {
            TurnStart = async p =>
            {
                if (p.Front != Red) return;
                await p.GainCharge(p.Amount);
                await p.DoomSelf(RampageDoom);
            },
        },
    };

    // ---- 赤と青を交互に使うデッキでも使いやすい、軽いカード ----

    /// <summary>足払い</summary>
    public static readonly CardSpec LegSweep = new("DuoLegSweep", Red, Attack, Common, 0,
        new Vars { [V.Damage] = new(3, 4), [V.Vulnerable] = new(1, 2) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyVulnerable(c[V.Vulnerable]);
        });

    /// <summary>払い手</summary>
    public static readonly CardSpec Brush = new("DuoBrush", Blue, Attack, Common, 0,
        new Vars { [V.Damage] = new(3, 4), [V.Weak] = new(1, 2) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyWeak(c[V.Weak]);
        });

    /// <summary>地ならし</summary>
    public static readonly CardSpec GroundStomp = new("DuoGroundStomp", Red, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Charge] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.GainCharge(c[V.Charge]);
        })
    { TargetsAll = true };

    /// <summary>燕返し</summary>
    public static readonly CardSpec SwallowReturn = Hit("DuoSwallowReturn", Blue, Uncommon, 2, new(11, 15)) with { CheaperPerSwitch = true };

    private const int FlowingFormsCards = 5;

    /// <summary>演武。枚数はターンをまたいで数える。</summary>
    public static readonly CardSpec FlowingForms = new("DuoFlowingForms", Blue, Power, Rare, 2,
        new Vars { [V.Power] = 1 }, c => c.GainPower(FlowingForms!.Power!, c[V.Power]))
    {
        Power = new("DuoFlowingFormsPower")
        {
            ShowsCounter = true,
            AfterCard = async (p, _) =>
            {
                if (++p.Counter < FlowingFormsCards) return;
                p.Counter = 0;
                await p.GainEnergy(p.Amount);
                await p.Draw(p.Amount);
            },
        },
        UpgradeCostBy = -1,
    };

    // ---- エンシェント: 初期カードの先駆けと後詰めが目覚めた姿。報酬には出ない ----

    /// <summary>紅龍覚醒</summary>
    public static readonly CardSpec RedAwakening = new("DuoRedAwakening", Red, Attack, Ancient, 1,
        new Vars { [V.Damage] = new(12, 16), [V.Blow] = new(3, 4) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.GainPower(SisterBlow, c[V.Blow]);
        });

    /// <summary>蒼龍覚醒</summary>
    public static readonly CardSpec BlueAwakening = new("DuoBlueAwakening", Blue, Skill, Ancient, 1,
        new Vars { [V.Block] = new(12, 16), [V.Power] = new(2, 3) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainPower(BrotherGuard, c[V.Power]);
        });

    // ---- 協力プレイ用: 1人の時は出ない。シミュレーターでは自分への効果だけが働く ----

    /// <summary>号令</summary>
    public static readonly CardSpec Rally = new("DuoRally", Red, Skill, Uncommon, 1,
        new Vars { [V.Force] = new(6, 9) }, c => c.GiveEveryone(Vigor, c[V.Force])) { MultiplayerOnly = true };

    /// <summary>ここは任せて</summary>
    public static readonly CardSpec LeaveItToMe = new("DuoLeaveItToMe", Blue, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(12, 16) }, c => c.BlockAlly(c[V.Block])) { MultiplayerOnly = true, HandsOver = true, AimsAtAlly = true };

    /// <summary>肩車</summary>
    public static readonly CardSpec Piggyback = new("DuoPiggyback", Purple, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(7, 10) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.BlockAlly(c[V.Block]);
        })
    { MultiplayerOnly = true, AimsAtAlly = true };

    /// <summary>門下生</summary>
    public static readonly CardSpec Disciples = PowerCard("DuoDisciples", Red, Rare, 2, new(1, 2),
        new("DuoDisciplesPower") { TurnStart = p => p.GiveEveryone(Strength, p.Amount) }) with { MultiplayerOnly = true };

    /// <summary>龍の宴</summary>
    public static readonly CardSpec DragonFeast = new("DuoDragonFeast", Purple, Skill, Rare, 1,
        new Vars { [V.Energy] = 1, [V.Draw] = new(2, 3) },
        async c =>
        {
            await c.EnergizeEveryone(c[V.Energy]);
            await c.EveryoneDraws(c[V.Draw]);
        })
    { MultiplayerOnly = true, Exhaust = true };

    public static readonly IReadOnlyList<CardSpec> All =
    [
        Strike, Defend, Vanguard, Rearguard,
        // 赤龍
        DrivingPunch, StepIn, Stomp, YourTurn, Signature, Flex, Roundhouse, FullStomach, LegSweep,
        AllOut, Undaunted, SingleMind, IronShoulder, ExplosiveForce, FierceTiger, WindUp, Reckless, Thrill, OnceMore, Spirit, GroundStomp,
        Sunset, FlameDance, Headlong, HundredPaces, SoreLoser, SkyShaker, Guts, AllHands, Rampage,
        // 青龍
        PalmStrike, WhirlKick, Parry, PullingHand, HundredFlowers, Discern, LeapBack, Brush,
        LinkedPalms, CircleStep, MindsEye, ThousandArts, Feint, CraneStance, PressurePoint, OneMove, Neutralize, FlowingWater, DeepBreath, Composure, WristThrow, SwallowReturn,
        ThousandHands, Clarity, ShadowlessKick, StrikeFirst, Clairvoyance, HiddenPoint, WaterMirror, OldTrade, FlowingForms,
        // 紫龍
        QuickChange, TwinDragonPalm, PairedWings,
        CrimsonAzureKick, HomeCooking, YinYangPalm, Resonance, ThreeLegged, Scolding, Telepathy, CoverEachOther, SiblingPractice,
        Ascension, Unison, WildDance, Combination, Doubles, DragonTruth, Quarrel,
        RedAwakening, BlueAwakening,
        Rally, LeaveItToMe, Piggyback, Disciples, DragonFeast,
        ShadowFist,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, Vanguard, Rearguard];

    /// <summary>初期デッキに足す8枚。レアは入れない。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [DrivingPunch, StepIn, Stomp, YourTurn, Signature, AllOut, Undaunted, SingleMind]),
        ("青龍", [PalmStrike, Parry, PullingHand, HundredFlowers, CircleStep, MindsEye, ThousandArts, FlowingWater]),
        ("紫龍", [QuickChange, TwinDragonPalm, ThreeLegged, PairedWings, CrimsonAzureKick, HomeCooking, YinYangPalm, Resonance]),
    ];

    private static bool Acts(IPowerContext p, DragonType side) => p.Front == side || p.ReleasesBoth || p.Has(Unison.Power!) || p.Has(UnisonDraught);
    private static bool Often(ICardState s) => s.CrossingsThisTurn >= 2;
    private static int PerCharge(ICardState s) => s[V.PerCharge] * s.Charge;
    private static int BlowNow(ICardState s) => s.AmountOf(SisterBlow) * (1 + s.Charge);
    private static int WholeHand(ICardState s) => s[V.PerHand] * s.OtherCardsInHand;
    private static int IfFirst(ICardState s) => s.OtherCardsThisTurn == 0 ? s[V.Doom] : 0;
    private static int PerName(ICardState s) => s[V.PerDeck] * s.Deck.Names;
    private static int DoomNow(ICardState s) => s.EnemyDoom;
    private static int PerSwitch(ICardState s) => s[V.PerTurnCross] * s.CrossingsThisTurn;

    private static CardSpec Hit(string name, DragonType type, SpecRarity rarity, int cost, Num damage,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null) =>
        new(name, type, Attack, rarity, cost, With(V.Damage, damage, grows), c => c.Attack(c[V.Damage] + (extra?.Invoke(c) ?? 0)))
        { Extra = extra };

    private static CardSpec Combo(string name, SpecRarity rarity, int cost, Num damage, int hits) =>
        new(name, Blue, Attack, rarity, cost, new Vars { [V.Damage] = damage, [V.Hits] = hits }, c => c.Attack(c[V.Damage], c[V.Hits]));

    private static CardSpec Guard(string name, DragonType type, SpecRarity rarity, int cost, Num block,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null) =>
        new(name, type, Skill, rarity, cost, With(V.Block, block, grows), c => c.GainBlock(c[V.Block] + (extra?.Invoke(c) ?? 0)))
        { Extra = extra };

    private static Vars With(string var, Num amount, (string Var, Num Amount)? grows)
    {
        var vars = new Vars { [var] = amount };
        if (grows is { } g) vars[g.Var] = g.Amount;
        return vars;
    }

    private static CardSpec PowerCard(string name, DragonType type, SpecRarity rarity, int cost, Num amount, PowerSpec power) =>
        new(name, type, Power, rarity, cost, new Vars { [V.Power] = amount }, c => c.GainPower(power, c[V.Power]))
        { Power = power };
}
