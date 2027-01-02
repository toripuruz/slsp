using TwinDragons.Rules;
using static TwinDragons.Rules.DragonType;
using static TwinDragons.Rules.SpecKind;
using static TwinDragons.Rules.SpecRarity;
using Vars = System.Collections.Generic.Dictionary<string, TwinDragons.Rules.Num>;

namespace TwinDragons.Simulator;

/// <summary>
/// 前に作っていた「気の版」。今のMODでは使わず、比べるために残している。今のカードは TwinDragons.Rules/DuoCards.cs。
/// new(12, 15) は「通常12、強化後15」。
/// </summary>
public static class Balance
{
    public const int KiCap = KiRules.KiCap;
    public static int StartingHp => DuoCards.StartingHp;
    public static int StartingGold => DuoCards.StartingGold;
    public const int PendantKi = 2; // 対の龍佩
    public const int PearlKi = 3;   // 双龍の宝珠
    public const int HeavyCost = 2; // 「重いカード」とみなすコスト
    public const int EndlessComboHits = 10;

    /// <summary>剛勁。次に使う赤龍のアタックだけを重くする。連撃に何度も乗る活力の代わり。</summary>
    public static readonly PowerSpec CoiledForce = new("CoiledForcePower")
    {
        DamageBonus = (amount, card) => card is { Type: Red, IsAttack: true } ? amount : 0,
        AfterCard = (p, card) => card is { Type: Red, IsAttack: true } ? p.Lose(p.Amount) : Task.CompletedTask,
    };

    // ---- 初期デッキ ----

    public static readonly CardSpec Strike = new("StrikeTwinDragons", Red, Attack, Basic, 1,
        new Vars { [V.Damage] = new(6, 9) },
        c => c.Attack(c[V.Damage]));

    public static readonly CardSpec Defend = new("DefendTwinDragons", Blue, Skill, Basic, 1,
        new Vars { [V.Block] = new(5, 8) },
        c => c.GainBlock(c[V.Block]));

    /// <summary>崩拳</summary>
    public static readonly CardSpec CrushingFist = new("CrushingFist", Red, Attack, Common, 2,
        new Vars { [V.Damage] = new(12, 15), [V.Hakkei] = 2, [V.Bonus] = new(9, 12) },
        async c =>
        {
            var bonus = await c.Hakkei(KiColor.Red) ? c[V.Bonus] : 0;
            await c.Attack(c[V.Damage] + bonus);
        })
    { IsPrimed = s => s.Ki(KiColor.Red) >= s[V.Hakkei] };

    /// <summary>流水連打</summary>
    public static readonly CardSpec FlowingStrikes = new("FlowingStrikes", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(3, 4), [V.Hits] = 2, [V.Hakkei] = 2, [V.Bonus] = 3 },
        async c =>
        {
            var bonus = await c.Hakkei(KiColor.Blue) ? c[V.Bonus] : 0;
            await c.Attack(c[V.Damage], c[V.Hits] + bonus);
        })
    { IsPrimed = s => s.Ki(KiColor.Blue) >= s[V.Hakkei] };

    // ---- 赤龍 ----

    /// <summary>力溜め突き</summary>
    public static readonly CardSpec CoiledPunch = new("CoiledPunch", Red, Attack, Common, 2,
        new Vars { [V.Damage] = new(12, 15), [V.RetainGrowth] = new(5, 7) },
        c => c.Attack(c[V.Damage]))
    { Retain = true };

    /// <summary>剛気の構え</summary>
    public static readonly CardSpec IronStance = new("IronStance", Red, Skill, Common, 1,
        new Vars { [V.Block] = new(7, 10), [V.RedKi] = 2 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainKi(KiColor.Red, c[V.RedKi]);
        });

    /// <summary>赤龍・崩天</summary>
    public static readonly CardSpec RedDragonSkybreaker = new("RedDragonSkybreaker", Red, Attack, Uncommon, 3,
        new Vars { [V.Damage] = new(24, 32), [V.PerKi] = new(6, 8) },
        async c =>
        {
            var spent = await c.SpendAllKi(KiColor.Red);
            await c.Attack(c[V.Damage] + c[V.PerKi] * spent);
        });

    /// <summary>気合い一声</summary>
    public static readonly CardSpec BattleCry = new("BattleCry", Red, Skill, Common, 0,
        new Vars { [V.Force] = new(4, 7), [V.RedKi] = 1 },
        async c =>
        {
            await c.GainPower(CoiledForce, c[V.Force]);
            await c.GainKi(KiColor.Red, c[V.RedKi]);
        });

    /// <summary>溜め</summary>
    public static readonly CardSpec ChargeUp = new("ChargeUp", Red, Skill, Uncommon, 1,
        new Vars { [V.Force] = new(10, 15) },
        c => c.GainPower(CoiledForce, c[V.Force]))
    { Retain = true };

    /// <summary>透し勁</summary>
    public static readonly CardSpec PiercingForce = new("PiercingForce", Red, Attack, Uncommon, 2,
        new Vars { [V.Damage] = new(14, 18), [V.Hakkei] = 3 },
        async c =>
        {
            var times = await c.Hakkei(KiColor.Red) ? 2 : 1;
            await c.Attack(c[V.Damage] * times);
        })
    { IsPrimed = s => s.Ki(KiColor.Red) >= s[V.Hakkei] };

    /// <summary>山の構え</summary>
    public static readonly CardSpec MountainStance = PowerCard("MountainStance", Red, Uncommon, 1, new(4, 6),
        new("MountainStancePower")
        {
            TurnEnd = async p =>
            {
                if (p.AttacksThisTurn > 0) return;
                await p.GainBlock(p.Amount);
                await p.GainPower(CoiledForce, p.Amount);
            },
        });

    /// <summary>一撃の心得</summary>
    public static readonly CardSpec OneBlowCreed = PowerCard("OneBlowCreed", Red, Uncommon, 1, new(5, 8),
        new("OneBlowCreedPower")
        {
            DamageBonus = (amount, card) => card is { Type: Red, IsAttack: true, BaseCost: >= HeavyCost } ? amount : 0,
        });

    /// <summary>不屈</summary>
    public static readonly CardSpec Unyielding = PowerCard("Unyielding", Red, Rare, 2, new(7, 10),
        new("UnyieldingPower")
        {
            AfterCard = (p, card) => card.BaseCost >= HeavyCost ? p.GainBlock(p.Amount) : Task.CompletedTask,
        });

    /// <summary>赤龍・落日</summary>
    public static readonly CardSpec RedDragonSunset = new("RedDragonSunset", Red, Attack, Rare, 4,
        new Vars { [V.Damage] = new(38, 50), [V.RetainDiscount] = 1 },
        c => c.Attack(c[V.Damage]))
    { Retain = true };

    /// <summary>龍血</summary>
    public static readonly CardSpec DragonBlood = new("DragonBlood", Red, Skill, Rare, 0,
        new Vars { [V.HpLoss] = 3, [V.RedKi] = new(4, 6), [V.Energy] = 1 },
        async c =>
        {
            await c.LoseHp(c[V.HpLoss]);
            await c.GainKi(KiColor.Red, c[V.RedKi]);
            await c.GainEnergy(c[V.Energy]);
        })
    { Exhaust = true };

    // ---- 青龍 ----

    /// <summary>燕の三連</summary>
    public static readonly CardSpec SwallowTriple = new("SwallowTriple", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(3, 4), [V.Hits] = 3 },
        c => c.Attack(c[V.Damage], c[V.Hits]));

    /// <summary>受け流し</summary>
    public static readonly CardSpec FlowingParry = new("FlowingParry", Blue, Skill, Common, 1,
        new Vars { [V.Block] = new(3, 5), [V.Hits] = 2, [V.BlueKi] = 2 },
        async c =>
        {
            for (var i = 0; i < c[V.Hits]; i++) await c.GainBlock(c[V.Block]);
            await c.GainKi(KiColor.Blue, c[V.BlueKi]);
        });

    /// <summary>青龍・百裂</summary>
    public static readonly CardSpec BlueDragonFlurry = new("BlueDragonFlurry", Blue, Attack, Uncommon, 2,
        new Vars { [V.Damage] = new(5, 7), [V.Hits] = 2 },
        async c =>
        {
            var spent = await c.SpendAllKi(KiColor.Blue);
            await c.Attack(c[V.Damage], c[V.Hits] + spent);
        });

    /// <summary>双掌打</summary>
    public static readonly CardSpec DoublePalm = new("DoublePalm", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(4, 5), [V.Hits] = 2, [V.Draw] = 1, [V.BlueKi] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage], c[V.Hits]);
            await c.GainKi(KiColor.Blue, c[V.BlueKi]);
            await c.Draw(c[V.Draw]);
        });

    /// <summary>静心</summary>
    public static readonly CardSpec CalmMind = new("CalmMind", Blue, Skill, Common, 1,
        new Vars { [V.Block] = new(5, 8), [V.Draw] = 1, [V.Hakkei] = 1, [V.Bonus] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            var bonus = await c.Hakkei(KiColor.Blue) ? c[V.Bonus] : 0;
            await c.Draw(c[V.Draw] + bonus);
        })
    { IsPrimed = s => s.Ki(KiColor.Blue) >= s[V.Hakkei] };

    /// <summary>流水の型</summary>
    public static readonly CardSpec FlowingForm = PowerCard("FlowingForm", Blue, Uncommon, 1, 1,
        new("FlowingFormPower") { AfterHit = p => p.GainBlock(p.Amount) }, upgradeCostBy: -1);

    /// <summary>青の極意</summary>
    public static readonly CardSpec BlueMastery = PowerCard("BlueMastery", Blue, Uncommon, 1, new(2, 3),
        new("BlueMasteryPower")
        {
            DamageBonus = (amount, card) => card is { Type: Blue, IsAttack: true } ? amount : 0,
        });

    /// <summary>連撃の極致</summary>
    public static readonly CardSpec EndlessCombo = PowerCard("EndlessCombo", Blue, Rare, 1, new(12, 16),
        new("EndlessComboPower")
        {
            AfterHit = async p =>
            {
                if (++p.Counter < EndlessComboHits) return;
                p.Counter = 0;
                await p.DamageAllEnemies(p.Amount);
            },
        });

    /// <summary>青龍・無影</summary>
    public static readonly CardSpec BlueDragonShadowless = new("BlueDragonShadowless", Blue, Attack, Rare, 1,
        new Vars { [V.Damage] = new(2, 3), [V.Hits] = 3, [V.Bonus] = 2 },
        c => c.Attack(c[V.Damage], c[V.Hits] + c[V.Bonus] * c.OtherAttacksThisTurn));

    // ---- 紫龍 ----

    /// <summary>双龍掌</summary>
    public static readonly CardSpec TwinDragonPalm = new("TwinDragonPalm", Purple, Attack, Basic, 1,
        new Vars { [V.Damage] = new(6, 8), [V.Hits] = 3 },
        c => c.Attack(c[V.Damage], c[V.Hits]))
    { RedCost = 1, BlueCost = 1 };

    /// <summary>紅蒼連打</summary>
    public static readonly CardSpec CrimsonAzureCombo = new("CrimsonAzureCombo", Purple, Attack, Common, 1,
        new Vars { [V.Damage] = new(9, 11), [V.Hits] = 2, [V.RedKi] = 1, [V.BlueKi] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage], c[V.Hits]);
            if (c.CrossingsThisTurn == 0) return;
            await c.GainKi(KiColor.Red, c[V.RedKi]);
            await c.GainKi(KiColor.Blue, c[V.BlueKi]);
        })
    { RedCost = 1, BlueCost = 1, IsPrimed = s => s.CrossingsThisTurn > 0 };

    /// <summary>二龍の足並み。気が赤青同じ数なら、使った分がそのまま戻る。</summary>
    public static readonly CardSpec InStride = new("InStride", Purple, Skill, Common, 0,
        new Vars { [V.Block] = new(7, 10) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Harmony();
        })
    { RedCost = 1, BlueCost = 1 };

    /// <summary>螺旋突き。紫龍のカードを使うほど重くなる。</summary>
    public static readonly CardSpec SpiralThrust = new("SpiralThrust", Purple, Attack, Uncommon, 0,
        new Vars { [V.Damage] = new(4, 5), [V.Hits] = 3, [V.PerPurple] = 1 },
        c => c.Attack(c[V.Damage] + c[V.PerPurple] * c.OtherPurplesThisCombat, c[V.Hits]))
    { RedCost = 1, BlueCost = 1 };

    /// <summary>紫煙の呼吸</summary>
    public static readonly CardSpec VioletBreath = PowerCard("VioletBreath", Purple, Uncommon, 1, new(4, 6),
        new("VioletBreathPower")
        {
            AfterCard = (p, card) => card.Type == Purple ? p.GainBlock(p.Amount) : Task.CompletedTask,
        }, ki: 1);

    /// <summary>陰陽掌。戦闘が長引くほど重くなる。</summary>
    public static readonly CardSpec YinYangPalm = new("YinYangPalm", Purple, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(14, 17), [V.PerCross] = new(3, 4) },
        c => c.Attack(c[V.Damage] + c[V.PerCross] * c.CrossingsThisCombat))
    { RedCost = 1, BlueCost = 1 };

    /// <summary>高まり。共鳴で増え、戦闘が終わるまで残る。</summary>
    public static readonly PowerSpec RisingViolet = new("RisingVioletPower")
    {
        DamageBonus = (amount, card) => card is { Type: Purple, IsAttack: true } ? amount : 0,
    };

    private static readonly PowerSpec ResonancePower = new("ResonancePower")
    {
        AfterCard = (p, card) => card.Crossed ? p.GainPower(RisingViolet, p.Amount) : Task.CompletedTask,
    };

    /// <summary>共鳴。本編の戦闘は8ターン前後で終わるので、使ったターンから効くようにしてある。</summary>
    public static readonly CardSpec Resonance = new("Resonance", Purple, Power, Uncommon, 1,
        new Vars { [V.Bonus] = new(3, 5), [V.Power] = 1 },
        async c =>
        {
            await c.GainPower(RisingViolet, c[V.Bonus]);
            await c.GainPower(ResonancePower, c[V.Power]);
        })
    { Power = ResonancePower, RedCost = 1, BlueCost = 1 };

    /// <summary>紅蒼流転。紫龍のカードを増やすほど気が足りなくなるのを補う。</summary>
    public static readonly CardSpec CrimsonAzureFlow = PowerCard("CrimsonAzureFlow", Purple, Rare, 1, new(2, 3),
        new("CrimsonAzureFlowPower")
        {
            AfterCard = async (p, card) =>
            {
                if (card.Type != Purple || p.Counter >= p.Amount) return;
                p.Counter++;
                await p.GainKi(KiColor.Red, 1);
                await p.GainKi(KiColor.Blue, 1);
            },
            TurnEnd = p =>
            {
                p.Counter = 0;
                return Task.CompletedTask;
            },
        }, ki: 1);

    /// <summary>紫龍・天衝。紫龍に寄せたデッキの決め手。</summary>
    public static readonly CardSpec VioletDragonAscension = new("VioletDragonAscension", Purple, Attack, Rare, 3,
        new Vars { [V.Damage] = new(15, 19), [V.Hits] = 3, [V.PerPurple] = new(2, 3) },
        c => c.Attack(c[V.Damage] + c[V.PerPurple] * c.OtherPurplesThisCombat, c[V.Hits]))
    { RedCost = 2, BlueCost = 2, TargetsAll = true };

    // ---- 共通 ----

    /// <summary>息合わせ</summary>
    public static readonly CardSpec InSync = new("InSync", Neutral, Skill, Basic, 1,
        new Vars { [V.Block] = new(6, 9), [V.RedKi] = 1, [V.BlueKi] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainKi(KiColor.Red, c[V.RedKi]);
            await c.GainKi(KiColor.Blue, c[V.BlueKi]);
        });

    /// <summary>背中合わせ</summary>
    public static readonly CardSpec BackToBack = new("BackToBack", Neutral, Skill, Common, 1,
        new Vars { [V.Block] = new(8, 11) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Harmony();
        });

    /// <summary>阿吽。同じターンに両方の型を初めて使った時は、必ず1回目の交差になる。</summary>
    public static readonly CardSpec AUn = PowerCard("AUn", Neutral, Rare, 2, 1,
        new("AUnPower")
        {
            AfterCard = async (p, card) =>
            {
                if (!card.Crossed || p.CrossingsThisTurn != 1) return;
                await p.GainEnergy(p.Amount);
                await p.Draw(p.Amount);
            },
        }, upgradeCostBy: -1);

    // ---- 軸に関係ないカード。気も交差も使わず、どのデッキに入れても同じように働く ----

    /// <summary>正拳</summary>
    public static readonly CardSpec StraightPunch = new("StraightPunch", Neutral, Attack, Common, 1,
        new Vars { [V.Damage] = new(10, 14) },
        c => c.Attack(c[V.Damage]));

    /// <summary>回し蹴り</summary>
    public static readonly CardSpec RoundhouseKick = new("RoundhouseKick", Neutral, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 10) },
        c => c.Attack(c[V.Damage]))
    { TargetsAll = true };

    /// <summary>飛び退き</summary>
    public static readonly CardSpec LeapBack = new("LeapBack", Neutral, Skill, Common, 0,
        new Vars { [V.Block] = new(4, 7) },
        c => c.GainBlock(c[V.Block]));

    /// <summary>護身</summary>
    public static readonly CardSpec SelfDefense = new("SelfDefense", Neutral, Skill, Common, 2,
        new Vars { [V.Block] = new(16, 21) },
        c => c.GainBlock(c[V.Block]));

    /// <summary>深呼吸</summary>
    public static readonly CardSpec DeepBreath = new("DeepBreath", Neutral, Skill, Uncommon, 1,
        new Vars { [V.Draw] = new(3, 4) },
        c => c.Draw(c[V.Draw]));

    /// <summary>鉄布衫</summary>
    public static readonly CardSpec IronShirt = PowerCard("IronShirt", Neutral, Uncommon, 1, new(3, 4),
        new("IronShirtPower") { TurnEnd = p => p.GainBlock(p.Amount) });

    /// <summary>秘伝の丸薬</summary>
    public static readonly CardSpec SecretPill = new("SecretPill", Neutral, Skill, Rare, 0,
        new Vars { [V.Energy] = 2, [V.Draw] = new(1, 2) },
        async c =>
        {
            await c.GainEnergy(c[V.Energy]);
            await c.Draw(c[V.Draw]);
        })
    { Exhaust = true };

    /// <summary>震脚</summary>
    public static readonly CardSpec QuakeStomp = new("QuakeStomp", Red, Attack, Common, 2,
        new Vars { [V.Damage] = new(9, 13), [V.Vulnerable] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyVulnerable(c[V.Vulnerable]);
        })
    { TargetsAll = true };

    /// <summary>鉄山靠</summary>
    public static readonly CardSpec IronShoulder = new("IronShoulder", Red, Attack, Common, 2,
        new Vars { [V.Damage] = new(12, 15), [V.Block] = new(6, 8) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Attack(c[V.Damage]);
        });

    /// <summary>足払い</summary>
    public static readonly CardSpec LowSweep = new("LowSweep", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(6, 9), [V.Weak] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyWeak(c[V.Weak]);
        });

    /// <summary>急所突き</summary>
    public static readonly CardSpec PressurePoints = new("PressurePoints", Blue, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(3, 4), [V.Hits] = 2, [V.Weak] = new(1, 2), [V.Vulnerable] = new(1, 2) },
        async c =>
        {
            await c.Attack(c[V.Damage], c[V.Hits]);
            await c.ApplyWeak(c[V.Weak]);
            await c.ApplyVulnerable(c[V.Vulnerable]);
        });

    // ---- 守りと手札を整えるアンコモン ----

    /// <summary>鉄壁</summary>
    public static readonly CardSpec IronWall = new("IronWall", Red, Skill, Uncommon, 2,
        new Vars { [V.Block] = new(13, 17), [V.Hakkei] = 2, [V.Bonus] = new(7, 9) },
        async c =>
        {
            var bonus = await c.Hakkei(KiColor.Red) ? c[V.Bonus] : 0;
            await c.GainBlock(c[V.Block] + bonus);
        })
    { IsPrimed = s => s.Ki(KiColor.Red) >= s[V.Hakkei] };

    /// <summary>不動。必要なターンまで持っておける守り。</summary>
    public static readonly CardSpec Immovable = new("Immovable", Red, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(7, 10), [V.Force] = new(3, 5) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainPower(CoiledForce, c[V.Force]);
        })
    { Retain = true };

    /// <summary>流し足</summary>
    public static readonly CardSpec GlidingStep = new("GlidingStep", Blue, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(3, 4), [V.Hits] = 2, [V.Bonus] = 1 },
        async c =>
        {
            var times = c[V.Hits] + c[V.Bonus] * c.OtherAttacksThisTurn;
            for (var i = 0; i < times; i++) await c.GainBlock(c[V.Block]);
        });

    /// <summary>払い受け</summary>
    public static readonly CardSpec DeflectingPalms = new("DeflectingPalms", Blue, Attack, Uncommon, 1,
        new Vars { [V.Block] = new(6, 8), [V.Damage] = new(3, 4), [V.Hits] = 2 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Attack(c[V.Damage], c[V.Hits]);
        });

    /// <summary>双龍の守り</summary>
    public static readonly CardSpec TwinDragonGuard = new("TwinDragonGuard", Purple, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(13, 17), [V.Draw] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Draw(c[V.Draw]);
        })
    { RedCost = 1, BlueCost = 1 };

    /// <summary>円環の歩み。気を使わない紫龍のカード。</summary>
    public static readonly CardSpec CircleWalk = new("CircleWalk", Purple, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(6, 8), [V.Bonus] = new(4, 5) },
        c => c.GainBlock(c[V.Block] + c[V.Bonus] * c.CrossingsThisTurn))
    { IsPrimed = s => s.CrossingsThisTurn > 0 };

    /// <summary>見切り</summary>
    public static readonly CardSpec ReadTheFlow = new("ReadTheFlow", Neutral, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(5, 8), [V.Draw] = 2 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Draw(c[V.Draw]);
        });

    /// <summary>仕切り直し</summary>
    public static readonly CardSpec Regroup = new("Regroup", Neutral, Skill, Uncommon, 0,
        new Vars { [V.Draw] = new(2, 3) },
        async c =>
        {
            await c.Harmony();
            await c.Draw(c[V.Draw]);
        })
    { Exhaust = true };

    private static CardSpec PowerCard(string name, DragonType type, SpecRarity rarity, int cost, Num amount,
        PowerSpec power, int ki = 0, int upgradeCostBy = 0) =>
        new(name, type, Power, rarity, cost, new Vars { [V.Power] = amount }, c => c.GainPower(power, c[V.Power]))
        { Power = power, RedCost = ki, BlueCost = ki, UpgradeCostBy = upgradeCostBy };

    public static readonly IReadOnlyList<CardSpec> All =
    [
        Strike, Defend, CrushingFist, FlowingStrikes,
        CoiledPunch, IronStance, RedDragonSkybreaker, BattleCry, ChargeUp, PiercingForce,
        MountainStance, OneBlowCreed, Unyielding, RedDragonSunset, DragonBlood,
        SwallowTriple, FlowingParry, BlueDragonFlurry, DoublePalm, CalmMind,
        FlowingForm, BlueMastery, EndlessCombo, BlueDragonShadowless,
        TwinDragonPalm, CrimsonAzureCombo, InStride, SpiralThrust,
        YinYangPalm, Resonance, VioletBreath, CrimsonAzureFlow, VioletDragonAscension,
        InSync, BackToBack, AUn,
        StraightPunch, RoundhouseKick, LeapBack, SelfDefense, DeepBreath, IronShirt, SecretPill,
        QuakeStomp, IronShoulder, LowSweep, PressurePoints,
        IronWall, Immovable, GlidingStep, DeflectingPalms, TwinDragonGuard, CircleWalk, ReadTheFlow, Regroup,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, InSync, TwinDragonPalm];
}
