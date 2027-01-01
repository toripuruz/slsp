import { dotnet } from './engine/dotnet.js';

const $ = id => document.getElementById(id);
const esc = s => String(s).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);
// 説明文の [gold]…[/gold] を太字に、改行を <br> に
const rich = s => esc(s).replace(/\[gold\]/g, '<em>').replace(/\[\/gold\]/g, '</em>').replace(/\n/g, '<br>');
const costOf = c => c.cost + (c.redCost ? ` 赤${c.redCost}青${c.blueCost}` : '');
const MODES = { run: '連戦', blitz: 'ブリッツ' };
const SAVE = 'twin-dragons-v1';

let api, version, state, prev, picked = -1;
let log = null; // { set, deck, enemy, seed, acts:[[name,index]] } 同じ操作をたどれば同じ局面になる
let comment = '', practice = { deck: '赤龍', enemy: 'エリート' };
let set = '兄妹の版'; // これから始める戦いの版。戦いの途中の版は log.set

const store = {
  save() { try { localStorage.setItem(SAVE, JSON.stringify({ version, log, comment, practice, set })); } catch {} },
  load() { try { return JSON.parse(localStorage.getItem(SAVE)); } catch { return null; } },
};

const FOES = {
  雑魚: `<svg viewBox="0 0 150 130"><ellipse cx="78" cy="124" rx="40" ry="6" fill="#1d0a22" opacity=".6"/><path d="M71 62h16v62H71z" fill="#8a5a2c"/><path d="M71 62h6v62h-6z" fill="#6b4220"/><path d="M58 50Q79 40 100 50V92Q79 102 58 92Z" fill="#c78f4a"/><path d="M58 50Q66 45 72 44V96Q63 95 58 92Z" fill="#a26e33"/><path d="M58 62Q79 70 100 62M58 78Q79 86 100 78" stroke="#6b4220" stroke-width="4" fill="none"/><path d="M60 58L28 46M60 80L30 88" stroke="#8a5a2c" stroke-width="9" stroke-linecap="round"/><circle cx="79" cy="27" r="19" fill="#d9a55c"/><path d="M61 21Q79 13 97 21V28Q79 20 61 28Z" fill="#c2302c"/><path d="M68 31l8 3M82 34l8-3" stroke="#3b1a10" stroke-width="3" stroke-linecap="round"/></svg>`,
  エリート: `<svg viewBox="0 0 150 130"><ellipse cx="76" cy="124" rx="60" ry="6" fill="#1d0a22" opacity=".6"/><path d="M50 84Q92 62 126 84Q140 100 134 122H114L108 104H78L72 122H50Z" fill="#8f98a8"/><path d="M108 104H78L72 122H50V108Q80 92 134 108L134 122H114Z" fill="#6a7285"/><path d="M128 84Q150 74 140 52" stroke="#8f98a8" stroke-width="9" fill="none" stroke-linecap="round"/><circle cx="50" cy="60" r="36" fill="#6a7285"/><g fill="#a9b1bf"><circle cx="22" cy="48" r="11"/><circle cx="34" cy="30" r="12"/><circle cx="56" cy="25" r="12"/><circle cx="76" cy="38" r="12"/><circle cx="80" cy="60" r="11"/></g><circle cx="46" cy="60" r="23" fill="#b9c0cc"/><path d="M31 53l12 5M61 53l-10 5" stroke="#3a3f50" stroke-width="4" stroke-linecap="round"/><circle cx="38" cy="60" r="3" fill="#ffb03b"/><circle cx="55" cy="60" r="3" fill="#ffb03b"/><path d="M33 72H60L56 80H37Z" fill="#3a3f50"/><path d="M38 72l3 5 3-5M49 72l3 5 3-5" fill="#fff"/></svg>`,
  ボス: `<svg viewBox="0 0 150 130"><ellipse cx="76" cy="125" rx="66" ry="5" fill="#1d0a22" opacity=".7"/><path d="M46 90h22v34H42ZM84 90h22l4 34H84Z" fill="#35404a"/><path d="M34 38Q76 18 118 38L108 96H44Z" fill="#5c6b73"/><path d="M34 38Q48 31 60 29L62 96H44Z" fill="#46535b"/><circle cx="77" cy="64" r="13" fill="#ff8a3c"/><circle cx="77" cy="64" r="7" fill="#ffe2a8"/><path d="M34 42Q10 54 18 88" stroke="#5c6b73" stroke-width="17" fill="none" stroke-linecap="round"/><path d="M118 42Q142 54 134 88" stroke="#46535b" stroke-width="17" fill="none" stroke-linecap="round"/><circle cx="18" cy="94" r="13" fill="#7f9099"/><circle cx="134" cy="94" r="13" fill="#66757e"/><path d="M58 28Q58 4 76 4Q95 4 95 28Q76 36 58 28Z" fill="#7f9099"/><path d="M58 28Q58 8 68 5L70 32Q62 31 58 28Z" fill="#66757e"/><path d="M64 19h25" stroke="#ff8a3c" stroke-width="5"/></svg>`,
};

function act(name, index = 0) {
  prev = state;
  state = JSON.parse(api.Act(name, index));
  log.acts.push([name, index]);
  picked = -1;
  store.save();
  draw();
  animate(name);
}

function start(deck, enemy, version = set) {
  log = { set: version, deck, enemy, seed: Math.floor(Math.random() * 1e9), acts: [] };
  comment = '';
  prev = null;
  picked = -1;
  state = JSON.parse(api.Start(log.set, deck, enemy, log.seed));
  store.save();
  hide();
  draw();
}

const hide = () => { $('overlay').hidden = true; };
function show(html, handlers = {}) {
  $('overlay').innerHTML = `<div class="sheet" role="dialog" aria-modal="true">${html}</div>`;
  $('overlay').hidden = false;
  $('overlay').scrollTop = 0;
  for (const [sel, fn] of Object.entries(handlers))
    $('overlay').querySelectorAll(sel).forEach((el, i) => el.addEventListener('click', () => fn(i, el)));
}

function draw() {
  const s = state, e = s.enemy;
  $('progress').textContent = s.mode !== 'practice' ? `${MODES[s.mode]} ${s.fight + 1}/${s.fights} ・ ${s.turn}ターン目` : `練習 ・ ${s.turn}ターン目`;
  $('hpFill').style.width = `${100 * s.hp / s.maxHp}%`;
  $('hpText').textContent = `${s.hp}/${s.maxHp}` + (s.ownDoom ? ` 滅${s.ownDoom}` : '') + (s.block ? ` 盾${s.block}` : '');
  $('ownDoom').style.width = `${100 * Math.min(s.hp, s.ownDoom) / s.maxHp}%`;
  $('hpText').parentElement.classList.toggle('guard', s.block > 0);
  $('foeFill').style.width = `${100 * e.hp / e.maxHp}%`;
  $('foeText').textContent = `${e.name} ${e.hp}/${e.maxHp}` + (e.doom ? ` 滅${e.doom}` : '');
  $('foeDoom').style.width = `${100 * Math.min(e.hp, e.doom) / e.maxHp}%`;
  if ($('foeArt').dataset.k !== e.name) { $('foeArt').innerHTML = FOES[e.name]; $('foeArt').dataset.k = e.name; }
  $('intent').textContent = e.hits ? `攻撃 ${e.damage}${e.hits > 1 ? `×${e.hits}` : ''}` : '様子を見ている';
  $('energy').textContent = `${s.energy}/${s.maxEnergy}`;
  $('energy').classList.toggle('none', s.energy === 0);
  for (const [id, label, now] of [['redPips', '赤', s.red], ['bluePips', '青', s.blue]]) {
    const before = prev ? prev[id === 'redPips' ? 'red' : 'blue'] : now;
    $(id).innerHTML = `${label}の気 ${now}` + Array.from({ length: s.kiCap }, (_, i) =>
      `<i class="${i < now ? 'on' : ''} ${i >= before && i < now ? 'new' : ''}"></i>`).join('');
  }
  $('redPips').parentElement.hidden = !!(s.kata || s.front);
  $('front').hidden = !s.front;
  if (s.front) {
    const acts = { red: `敵${s.full ? '全体' : ''}に${s.blow}ダメージ`, blue: `${s.guard}ブロック${s.guardDooms ? `、破滅${s.guard}` : ''}` };
    $('front').innerHTML = `<b class="${s.front}">${s.front === 'red' ? '妹' : '兄'}が前</b><strong>ため${s.charge}</strong><span>交代すると：${s.both ? `${acts.red}、${acts.blue}` : acts[s.front]}</span>`;
  }
  $('us').dataset.front = s.front ?? '';
  $('kata').hidden = !s.kata;
  $('kata').innerHTML = (s.kata ?? []).map((k, i) => `<span class="${k.count ? 'on' : ''} ${k.stance ? 'stance' : ''} ${prev?.kata && k.count > prev.kata[i].count ? 'new' : ''}">${k.name}<b>${k.count > 1 ? `×${k.count}` : ''}</b></span>`).join('');
  $('cross').innerHTML = `${s.front ? '交代' : '交差'}<b>${s.crossings}</b>${s.kata ? `<small class="${s.lastColor ?? ''}">${{ red: '前は赤', blue: '前は青' }[s.lastColor] ?? '前は無'}</small>` : ''}`;
  $('hand').classList.toggle('many', s.hand.length > 7);
  $('hand').classList.toggle('mid', s.hand.length > 5 && s.hand.length < 8);
  $('hand').style.gridTemplateColumns = s.hand.length > 5 && s.hand.length < 8 ? `repeat(${s.hand.length},minmax(0,1fr))` : '';
  $('hand').innerHTML = s.hand.map((c, i) =>
    `<button class="${c.type} ${c.canPlay ? '' : 'off'} ${c.primed ? 'primed' : ''}" data-cost="${esc(c.redCost ? `${c.cost} 赤青` : c.cost)}" aria-pressed="${i === picked}" aria-label="${esc(`${c.name} コスト${costOf(c)}`)}">${c.owner ? `<span class="kata">${c.owner === '二人' ? '双' : c.owner}</span>` : ''}${c.kata ? `<span class="kata ${c.inherits ? 'inherits' : ''}">${c.kata}</span>` : ''}<span class="name ${c.name.length > 5 ? 'long xl' : c.name.length > 4 ? 'long' : ''}">${esc(c.name)}</span><span class="num">${esc(c.summary)}</span></button>`).join('');
  [...$('hand').children].forEach((el, i) => el.addEventListener('click', () => {
    if (picked === i && state.hand[i].canPlay) return act('play', i);
    picked = i;
    draw();
  }));
  const shown = s.powers;
  $('powers').innerHTML = shown.map(p => `<button class="${p.type}">${esc(p.name)}<b>${p.amount}</b></button>`).join('');
  $('powers').hidden = !shown.length;
  [...$('powers').children].forEach((el, i) => el.addEventListener('click', () => {
    picked = -1;
    draw();
    $('detail').innerHTML = `<div class="txt"><h2>${esc(shown[i].name)}</h2>${rich(shown[i].text)}</div>`;
  }));
  drawDetail();
  $('undoBtn').disabled = !s.canUndo;
  $('endBtn').textContent = s.doomed ? '終えると倒れる' : 'ターン終了';
  $('endBtn').classList.toggle('danger', s.doomed);
  $('deckBtn').textContent = `山${s.draw} 捨${s.discard}`;
  if (s.phase === 'draft') showDraft();
  if (s.phase === 'shop') showShop();
  if (s.phase === 'pickDeck') showPickDeck();
  if (s.phase === 'reward') showReward();
  if (s.phase === 'rest') showRest();
  if (s.phase === 'won' || s.phase === 'lost') showResult();
}

function drawDetail() {
  const c = state.hand[picked];
  if (!c) {
    $('detail').innerHTML = '<p class="txt">カードを選ぶと、ここに効果が出ます。もう一度押すと使えます。</p>';
    return;
  }
  $('detail').innerHTML = `<div class="txt"><h2>${esc(c.name)}</h2><small>${esc(c.typeName)} ・ コスト${esc(costOf(c))}${esc(c.tags)}</small><br>${rich(c.text)}</div><button class="go ${c.type}" ${c.canPlay ? '' : 'disabled'}>${c.canPlay ? '使う' : '使えない'}</button>`;
  $('detail').querySelector('.go').addEventListener('click', () => act('play', picked));
}

function replay(el, name) {
  el.classList.remove(name);
  void el.getBoundingClientRect();
  el.classList.add(name);
}

function pop(text, cls, delay) {
  setTimeout(() => {
    const b = document.createElement('b');
    b.className = cls;
    b.textContent = text;
    b.style.marginRight = `${Math.random() * 40 - 20}px`;
    $('pops').append(b);
    if (!cls.includes('hurt')) replay($('foeArt'), 'hit');
    setTimeout(() => b.remove(), 850);
  }, delay);
}

function animate(name) {
  if (prev?.front && prev.front !== state.front) replay($('front'), 'swap');
  const line = name === 'play' && prev?.hand[log.acts.at(-1)[1]];
  if (line?.line) {
    $('say').textContent = line.line;
    $('say').className = line.type;
    replay($('say'), 'on');
  }
  if (name === 'play' && state.hits.length) {
    state.hits.forEach((h, i) => pop(h, h >= 12 ? 'heavy' : '', i * 90));
    const type = prev?.hand[log.acts.at(-1)[1]]?.type;
    if (type !== 'blue') replay($('redHero'), 'lunge');
    if (type === 'blue' || type === 'purple') replay($('blueHero'), 'lunge');
  }
  if (name === 'end' && prev) {
    const lost = prev.hp - state.hp;
    if (prev.enemy.hits) pop(lost > 0 ? `-${lost}` : '防いだ', 'hurt', 0);
  }
}

const cardHtml = (c, tag = 'button', attrs = '', text = c.text) =>
  `<${tag} class="card ${c.type}" ${attrs}><strong>${esc(c.name)}</strong><small>${esc(c.typeName)} ・ コスト${esc(costOf(c))}${esc(c.tags)}</small><br>${rich(text)}${c.line ? `<q>${esc(c.line[0] === '「' ? c.line : `「${c.line}」`)}</q>` : ''}</${tag}>`;

function showReward() {
  const shopping = state.wares.length > 0;
  show(`<h1>${shopping ? esc(state.wareName) : '勝ち！'}</h1><p>${shopping ? '' : `残りHP ${state.hp}/${state.maxHp}。戦闘の後は回復しません。`}欲しいカードを選んでください（あと${state.picksLeft}回）。</p>
    <div class="list">${state.rewards.map(c => cardHtml(c, 'button', 'data-r')).join('')}</div>
    <button class="sub" data-deck>今のデッキを見る</button><button class="sub" data-skip>何ももらわない</button>`, {
    '[data-r]': i => { hide(); act('take', i); },
    '[data-skip]': () => { hide(); act('take', -1); },
    '[data-deck]': showDeck,
  });
}

const RARITY = { basic: '初期', common: 'コモン', uncommon: 'アンコモン', rare: 'レア', ancient: 'エンシェント（報酬には出ない）', multi: '協力プレイ用（1人の時は出ない）', token: 'カードの効果で加わる' };
let listed = 'red';

function showCards() {
  const all = JSON.parse(api.Cards(set));
  const axes = { red: '赤龍', blue: '青龍', purple: '紫龍', neutral: '共通' };
  const cards = all.filter(c => c.type === listed);
  const up = c => (c.upgradedCost !== c.cost ? `コスト${c.upgradedCost}。` : '') + (c.upgradedText !== c.text ? c.upgradedText : '');
  show(`<h1>カード一覧</h1><p>${set}の全${all.filter(c => c.rare !== 'token').length}枚。${axes[listed]}は${cards.length}枚です。</p>
    <div class="row">${Object.entries(axes).map(([k, v]) => `<button data-axis="${k}" aria-pressed="${k === listed}">${v}</button>`).join('')}</div>
    ${Object.entries(RARITY).map(([r, name]) => {
      const group = cards.filter(c => (c.multi ? 'multi' : c.rare) === r);
      return group.length ? `<h2>${name}</h2><div class="list">${group.map(c => cardHtml(c, 'div', '', `${c.text}\n[gold]強化後[/gold]：${up(c).replace(/\n/g, ' ')}`)).join('')}</div>` : '';
    }).join('')}
    <button class="big" data-back>メニューに戻る</button>`, {
    '[data-axis]': (_, el) => { listed = el.dataset.axis; showCards(); },
    '[data-back]': () => showMenu(),
  });
}

function showDraft() {
  show(`<h1>ブリッツ</h1><p>最初に${state.picksLeft === 3 ? '3枚' : `あと${state.picksLeft}枚`}選びます。この後は、雑魚2戦、商人、エリート、休憩所、ボスと続きます。</p>
    <div class="list">${state.rewards.map(c => cardHtml(c, 'button', 'data-d')).join('')}</div>
    <button class="sub" data-deck>今のデッキを見る</button>`, {
    '[data-d]': i => { hide(); act('draft', i); },
    '[data-deck]': showDeck,
  });
}

function showShop() {
  show(`<h1>商人</h1><p>あと${state.waresLeft}つ、無料で選べます。残りHP ${state.hp}/${state.maxHp}。次はエリートです。</p>
    <div class="list">${state.wares.map(w => `<button class="card" data-w ${w.used ? 'disabled' : ''}><strong>${esc(w.name)}</strong><br>${esc(w.text)}${w.used ? '（選択済み）' : ''}</button>`).join('')}</div>
    <button class="sub" data-deck>今のデッキを見る</button><button class="sub" data-leave>選ばずに先へ進む</button>`, {
    '[data-w]': i => { hide(); act('ware', i); },
    '[data-deck]': showDeck,
    '[data-leave]': () => { hide(); act('leave'); },
  });
}

function showPickDeck() {
  const cards = state.deck.map((c, i) => ({ c, i })).filter(x => !state.wareUpgrades || !x.c.upgraded)
    .filter((x, n, all) => all.findIndex(y => y.c.name === x.c.name) === n);
  show(`<h1>${esc(state.wareName)}</h1><p>${esc(state.wareText)}${state.wareUpgrades ? '強化した後の効果を表示しています。' : ''}</p>
    <div class="list">${cards.map(x => cardHtml(x.c, 'button', 'data-u', state.wareUpgrades ? x.c.upgradedText : x.c.text)).join('')}</div>
    <button class="sub" data-back>商人に戻る</button>`, {
    '[data-u]': n => { hide(); act('deck', cards[n].i); },
    '[data-back]': () => { hide(); act('deck', -1); },
  });
}

function showRest() {
  const next = state.fight + 1 === state.fights - 1 ? 'ボス' : 'エリート';
  show(`<h1>休憩所</h1><p>残りHP ${state.hp}/${state.maxHp}。次は${next}です。どちらか1つを選びます。</p>
    <button class="big" data-rest>休む（HPを${state.restHeal}回復）</button>
    <button class="big" data-up>鍛える（カードを1枚強化）</button>
    <button class="sub" data-deck>今のデッキを見る</button>`, {
    '[data-rest]': () => { hide(); act('rest'); },
    '[data-up]': showUpgrade,
    '[data-deck]': showDeck,
  });
}

function showUpgrade() {
  const cards = state.deck.map((c, i) => ({ c, i })).filter(x => !x.c.upgraded)
    .filter((x, n, all) => all.findIndex(y => y.c.name === x.c.name) === n);
  show(`<h1>強化する</h1><p>強化した後の効果を表示しています。</p>
    <div class="list">${cards.map(x => cardHtml(x.c, 'button', 'data-u', x.c.upgradedText)).join('')}</div>
    <button class="sub" data-back>休憩所に戻る</button>`, {
    '[data-u]': n => { hide(); act('upgrade', cards[n].i); },
    '[data-back]': showRest,
  });
}

function resultText() {
  const extra = state.added.join('、') || 'なし';
  const up = state.deck.filter(c => c.upgraded).map(c => c.name).join('、') || 'なし';
  return [`【双龍の稽古場】${log.set} ${state.mode !== 'practice' ? MODES[state.mode] : `練習 ${log.deck}デッキ`}`, ...state.notes, `足したカード: ${extra}`, ...(state.removed.length ? [`減ったカード: ${state.removed.join('、')}`] : []), `強化: ${up}`, `感想: ${comment || '(なし)'}`].join('\n');
}

function showResult() {
  const won = state.phase === 'won';
  show(`<h1>${won ? (state.mode !== 'practice' ? `${MODES[state.mode]}を制した！` : '勝ち！') : '負け'}</h1>
    <ul id="notes">${state.notes.map(n => `<li>${esc(n)}</li>`).join('')}</ul>
    <label for="comment"><h2>感想</h2></label>
    <textarea id="comment" placeholder="${log.set === '兄妹の版' ? 'いつ交代するか迷った、最初に取りたいカードがあった、このカードが楽しい、など' : log.set === '型の版' ? '重ねやすい、型がそろわない、このカードが楽しい、など' : '気が余る、発勁が出しにくい、このカードが楽しい、など'}">${esc(comment)}</textarea>
    <button class="sub" data-copy>結果と感想をコピー</button><p id="copied" role="status">コピーした文をチャットに貼ると、調整に使います。</p>
    <button class="big" data-again>もう一度</button><button class="sub" data-menu>メニューへ</button>`, {
    '[data-copy]': async () => {
      try { await navigator.clipboard.writeText(resultText()); $('copied').textContent = 'コピーしました。チャットに貼ってください。'; }
      catch { $('comment').value = resultText(); $('comment').select(); $('copied').textContent = 'コピーできなかったので、上の欄に全文を出しました。選んでコピーしてください。'; }
    },
    '[data-again]': () => start(log.deck, log.enemy, log.set),
    '[data-menu]': () => showMenu(),
  });
  $('comment').addEventListener('input', e => { comment = e.target.value; store.save(); });
}

function showMenu() {
  const going = state && log && !['won', 'lost'].includes(state.phase);
  const row = (key, items, cls) => `<div class="row ${cls}" data-row="${key}">${items.map(x => `<button data-pick="${key}" data-v="${x}" aria-pressed="${practice[key] === x}">${x}</button>`).join('')}</div>`;
  show(`<h1>双龍の稽古場</h1>
    <div class="row three">${Object.keys(SETS).map(v => `<button data-set="${v}" aria-pressed="${set === v}">${v}</button>`).join('')}</div>
    <p>${SETS[set]}</p>
    ${going ? '<button class="big" data-go>続きから（${log.set}）</button>' : ''}
    <button class="${going ? 'sub' : 'big'}" data-blitz>ブリッツを始める（4戦、短め）</button>
    <button class="sub" data-run>連戦を始める（5戦、長め）</button>
    <button class="sub" data-cards>カード一覧（${set}）</button>
    <h2>練習</h2>${row('deck', ['初期', '赤龍', '青龍', '紫龍'], '')}${row('enemy', ['雑魚', 'エリート', 'ボス'], 'three')}
    <button class="sub" data-train>この組み合わせで1戦</button>
    <p id="notes">敵の強さは本編の1層が目安で、固有の能力はありません。途中でやめても、続きから遊べます。</p>`, {
    '[data-go]': () => { hide(); draw(); },
    '[data-blitz]': () => start('blitz', ''),
    '[data-run]': () => start('', ''),
    '[data-cards]': () => showCards(),
    '[data-train]': () => start(practice.deck, practice.enemy),
    '[data-set]': (_, el) => { set = el.dataset.set; store.save(); showMenu(); },
    '[data-pick]': (_, el) => { practice[el.dataset.pick] = el.dataset.v; store.save(); showMenu(); },
  });
}

const closeHelp = { '[data-x]': () => state ? hide() : showMenu() };

const SETS = {
  兄妹の版: '試作中の新しい版。同じ方のカードを続けて使うと力がたまり、交代した時に放ちます。',
  型の版: '1つ前の試作。同じ型を重ねる赤龍、いろいろな型を使う青龍、赤と青を交互に使う紫龍。最後の型は次のターンに残ります。',
  気の版: '今のMODと同じ版。気を貯めて、重い一撃の赤龍、連撃の青龍、二つを合わせる紫龍で使います。',
};

const showDuoHelp = () => show(`<h1>遊び方（兄妹の版）</h1><ul>
  <li><b>エナジー</b>は毎ターン3。カードの左上の数だけ使います。</li>
  <li><b>前に立つ</b>：赤いカードを使うと妹が、青いカードを使うと兄が前に出ます。紫のカードは二人の技で、使うと必ず交代します。ストライクと防御では変わりません。</li>
  <li><b>ため</b>：前にいる方のカードを続けて使うと、1枚ごとに1つたまります。次のターンにも残ります。</li>
  <li><b>交代</b>すると、下がる方がためを放ちます。妹は<b>妹の一撃</b>で敵にダメージ、兄は<b>兄の守り</b>でブロック。ため1つごとに、もう1回分強くなります。</li>
  <li><b>ため3以上</b>で放つと、妹の一撃は敵全体に当たり、兄の守りは同じ量の<b>破滅</b>も与えます。</li>
  <li><b>破滅</b>：敵のターンの終わりに、敵のHPが破滅以下なら倒れます。減らずに積み重なり、HPの棒に紫で出ます。</li>
  <li><b>自分の破滅</b>：妹の捨て身の技は、自分にも破滅を与えます。自分のターンの終わりに、自分のHPが破滅以下だと倒れます。HPは減らず、戦闘が終われば消えます。兄が落ち着かせると減ります。</li>
  <li>放つのはカードの効果より先です。「交代する」と書かれたカードは、効果の後に交代します。</li>
  <li><b>筋力</b>：アタックのダメージが、1発ごとに増えます。戦闘が終わるまで残ります。<b>廃棄</b>：使うと、この戦闘ではもう出てきません。<b>保留</b>：ターンが終わっても手札に残ります。</li>
  <li><b>赤龍</b>はためた一撃を育てます。<b>青龍</b>は守りながら、破滅で追い詰めます。<b>紫龍</b>は交代するほど強くなります。戦闘は妹が前で始まります。</li>
  <li><b>金色の枠</b>：今使うと追加の効果が出るカード。手札の数字は、今使った時の値です。</li>
  <li><b>弱体</b>：受けるアタックのダメージが1.5倍になります。<b>脱力</b>：与えるアタックのダメージが0.75倍になります。</li>
  <li><b>盾</b>（ブロック）は敵の攻撃を防ぎ、次の自分のターンに消えます。</li>
  <li>手札は毎ターン5枚。使わなかったカードは捨て札に行きます。</li></ul>
  <button class="big" data-x>閉じる</button>`, closeHelp);

const helpSet = () => (state ? log?.set : null) ?? set;
const showHelp = () => helpSet() === '兄妹の版' ? showDuoHelp() : helpSet() === '型の版' ? show(`<h1>遊び方（型の版）</h1><ul>
  <li><b>エナジー</b>は毎ターン3。カードの左上の数だけ使います。</li>
  <li><b>型</b>：ストライクと防御のほかのカードには、拳・掌・脚・歩のどれか1つが付いています。そのターンに使った型は、画面の中ほどで光ります。</li>
  <li><b>構え</b>：最後に使ったカードの型と色は、次のターンに残ります。白い下線の型が今の構えです。ストライクと防御は構えを変えません。</li>
  <li><b>赤龍は重ね</b>：同じ型を先に使った枚数だけ、強くなるカードがあります。構えで残った型も1枚と数えます。</li>
  <li><b>直前の型を引き継ぐ</b>：「渾身の一撃」のようなカードは、最後に使ったカードと同じ型になります。点線の丸が、今使った時の型です。</li>
  <li><b>青龍は型の種類</b>：このターンに使った型の種類が多いほど強くなります。そのカード自身の型も数えます。</li>
  <li><b>紫龍は交差</b>：同じターンに赤龍の次に青龍、または青龍の次に赤龍を使うと1回です。</li>
  <li>型と交差の数は、ターンが終わると構えの1枚だけを残して0に戻ります。</li>
  <li><b>金色の枠</b>：今使うと追加の効果が出るカード。手札の数字は、今使った時の値です。</li>
  <li>手札は毎ターン5枚。使わなかったカードは捨て札に行きます。</li></ul>
  <button class="big" data-x>閉じる</button>`, closeHelp) : show(`<h1>遊び方（気の版）</h1><ul>
  <li><b>エナジー</b>は毎ターン3。カードの左上の数だけ使います。</li>
  <li><b>気</b>は「気を得る」と書かれたカードでだけ貯まります。上限は6で、ターンが終わっても残ります。</li>
  <li><b>発勁2</b>：同じ色の気が2以上あれば、2つ使って追加の効果が出ます。</li>
  <li><b>紫龍</b>のカードは、エナジーに加えて赤と青の気を払います。</li>
  <li><b>交差</b>：同じターンに赤龍の次に青龍、または青龍の次に赤龍を使うこと。</li>
  <li><b>調和</b>：少ない方の気を1得ます。同じ数なら両方です。</li>
  <li><b>剛勁</b>：次に使う赤龍のアタックのダメージが、書かれた数だけ増えます。使うまで残ります。</li>
  <li><b>パワー</b>：使うと戦闘が終わるまで効果が続きます。気の下に並ぶ名前を押すと説明が出ます。</li>
  <li><b>弱体</b>：受けるアタックのダメージが1.5倍になります。<b>脱力</b>：与えるアタックのダメージが0.75倍になります。</li>
  <li><b>廃棄</b>：使うと、この戦闘ではもう出てきません。</li>
  <li><b>保留</b>：ターンが終わっても手札に残ります。</li>
  <li><b>連戦</b>では、戦闘の後に回復しません。エリートとボスの前に休憩所があり、回復か強化のどちらかを選びます。</li>
  <li><b>盾</b>（ブロック）は敵の攻撃を防ぎ、次の自分のターンに消えます。</li>
  <li>金色に縁取られたカードは、追加の効果が出る状態です。</li></ul>
  <button class="big" data-x>閉じる</button>`, closeHelp);

const showDeck = () => show(`<h1>デッキ</h1><p>${state.deck.length}枚</p><div class="list">${state.deck
  .filter((c, i, a) => a.findIndex(y => y.name === c.name) === i)
  .map(c => cardHtml({ ...c, name: `${c.name} ×${state.deck.filter(y => y.name === c.name).length}` }, 'div')).join('')}</div>
  <button class="big" data-x>閉じる</button>`, { '[data-x]': () => { hide(); draw(); } });

$('menuBtn').addEventListener('click', showMenu);
$('helpBtn').addEventListener('click', showHelp);
$('deckBtn').addEventListener('click', showDeck);
$('endBtn').addEventListener('click', () => act('end'));
$('undoBtn').addEventListener('click', () => act('undo'));

try {
  const runtime = await dotnet.create();
  api = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Api;
  version = api.Version();
  const saved = store.load();
  if (saved?.practice) practice = saved.practice;
  if (saved?.set && saved.version === version) set = saved.set;
  if (saved?.log && saved.version === version) {
    log = saved.log;
    comment = saved.comment ?? '';
    state = JSON.parse(api.Start(log.set, log.deck, log.enemy, log.seed));
    for (const [name, index] of log.acts) state = JSON.parse(api.Act(name, index));
    draw();
  } else {
    // 後ろに最初の戦闘を見せておく
    state = JSON.parse(api.Start(set, '', '', 7));
    draw();
    state = null;
  }
  if (!state || state.phase === 'battle') showMenu();
} catch (e) {
  console.error(e);
  show('<h1>双龍の稽古場</h1><p>読み込めませんでした。ページを開き直してください。</p>');
}
