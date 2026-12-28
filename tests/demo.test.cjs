"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const vm = require("node:vm");
const read = name => readFileSync(join(__dirname, "..", name), "utf8");
const page = read("docs/index.html");
const engine = page.match(/<script id="practice-engine">([\s\S]+?)<\/script>/)[1];
const { parseQuick, makeGate } = vm.runInNewContext(engine + "\n({ parseQuick, makeGate })", {}, { timeout: 1000 });
const core = read("src/Core.cs");

test("Telugu, English and transliterated examples preserve the requested text", () => {
  const examples = [
    ["type Hello from Astra!", "Hello from Astra!"],
    ["రేపు మీటింగ్ ఉంది అని టైప్ చేయి", "రేపు మీటింగ్ ఉంది"],
    ["టైప్ చేయి నమస్తే Astra!", "నమస్తే Astra!"],
    ["శుభోదయం ani type cheyyi", "శుభోదయం"],
    ["రాయి: నమస్కారం 🌿", "నమస్కారం 🌿"],
    ["type కొత్త లైన్", "కొత్త లైన్"],
    ["Write: ^c + % {ENTER}", "^c + % {ENTER}"],
    ["type <strong>literal</strong>", "<strong>literal</strong>"]
  ];
  for (const [value, expected] of examples) {
    assert.equal(parseQuick(value).kind,"type");
    assert.equal(parseQuick(value).text,expected);
  }
});

test("All newline aliases in the Windows source work in the demo", () => {
  const line = core.split("\n").find(value => value.includes('return new Step("line")'));
  const aliases = Array.from(line.matchAll(/case "([^"]+)":/g), m => m[1]);
  assert.ok(aliases.length >= 6);
  for (const alias of aliases) assert.equal(parseQuick(alias + "!").text,"\n");
});
test("Both typing patterns match the desktop source", () => {
  const expressions = [...core.matchAll(/Regex\.Match\(raw,@"([^"]+)"/g)];
  assert.equal(expressions.length,2);
  for (const [,expression] of expressions) assert.ok(engine.includes("/"+expression+"/iu"));
});
test("The desktop sample and each browser preset parse successfully", () => {
  const sample = read("src/App.cs").match(/command\.Text="([^"]+)";/)[1];
  assert.equal(parseQuick(sample).text,"నమస్తే! Hello from Astra.");
  const values = [...page.matchAll(/data-example="([^"]+)"/g)];
  assert.equal(values.length,4);
  for (const [,value] of values) assert.ok(parseQuick(value));
});
test("Block empty, multiline, hidden-direction and out-of-scope commands", () => {
  for (const v of ["", "  ", "type ", "open calculator", "click editor","new\nline",
    "type x\ry","type x\u202ey","type \nhi","type \u0000","type \ud800","type x\u2028y","type \u200d"]) {
    assert.throws(() => parseQuick(v));
  }
});
test("Limit literal text to 320 UTF-16 units", () => {
  assert.equal(parseQuick("type "+"🌿".repeat(160)).text.length,320);
  assert.throws(() => parseQuick("type "+"🌿".repeat(161)));
});
test("Every approval is consumed once", () => {
  const g = makeGate(); g.arm("type hi",100);
  assert.equal(g.take("type hi",750).text,"hi");
  assert.throws(() => g.take("type hi",800));
});
test("Discard and edits invalidate a pending review", () => {
  const g = makeGate(); g.arm("type hi",0); g.cancel();
  assert.throws(() => g.take("type hi",1000));
  g.arm("type hi",0);
  assert.throws(() => g.take("type bye",1000));
  assert.throws(() => g.take("type hi",1200));
});
test("Invalid replacement commands clear the previous review", () => {
  const g = makeGate(); g.arm("new line",0);
  assert.throws(() => g.arm("open calculator",1000));
  assert.throws(() => g.take("new line",2000));
});
test("Enforce timing boundaries even if the UI timer is suspended", () => {
  for (const age of [-100,0,649,45000,60000]) {
    const g = makeGate(); g.arm("new line",0);
    assert.throws(() => g.take("new line",age));
  }
  for (const age of [650,44999]) {
    const g = makeGate(); g.arm("new line",0);
    assert.equal(g.take("new line",age).kind,"line");
  }
});
test("Practice page has no external resources or persistent storage", () => {
  assert.match(page,/connect-src 'none'/);
  assert.doesNotMatch(page,/\b(?:fetch|localStorage|sessionStorage|XMLHttpRequest|navigator|innerHTML|eval)\b|\b(?:href|src)=/);
});

// Small in-memory DOM fixture for the page's real event handlers and a controllable clock.
// This exercises state changes. Use a browser separately to check layout and keyboard focus.
function fixture() {
  let now = 0;
  let tick = null;
  function element() {
    const events = Object.create(null);
    return {
      dataset: {}, textContent: "", value: "", disabled: false,
      setAttribute(name, value) { this[name] = value; },
      addEventListener(name, callback) { events[name] = callback; },
      emit(name, event) { events[name](event); },
      click() { if (!this.disabled) this.emit("click"); }
    };
  }
  const els = Object.fromEntries([...page.matchAll(/\sid="([^"]+)"/g)].map(m => [m[1], element()]));
  const presets = [...page.matchAll(/data-example="([^"]+)"/g)].map(m => {
    const e = element(); e.dataset.example = m[1]; return e;
  });
  els.command.value = presets[0].dataset.example;
  const document = Object.assign(element(), {
    getElementById: id => els[id],
    querySelectorAll: selector => selector === "[data-example]" ? presets : []
  });
  const logic = page.match(/<script>([\s\S]+?)<\/script>/)[1];
  vm.runInNewContext(engine + "\n" + logic, {
    document, performance:{ now:() => now },
    setInterval: cb => {tick=cb;return 1;}, clearInterval:() => {tick=null;}
  }, {timeout: 1000});
  return {els,presets,document,advance(ms){now+=ms;if(tick) tick();}};
}
test("Review, insert, add a newline, switch scripts and reset", () => {
  const {els:e, presets, advance} = fixture();
  assert.equal(e.approve.disabled,true);
  e.review.click(); e.approve.click(); assert.equal(e.pad.textContent,"");
  advance(700); e.approve.click(); e.approve.click();
  assert.equal(e.pad.textContent,"రేపు మీటింగ్ ఉంది");
  presets[3].click(); e.review.click(); advance(700); e.approve.click();
  presets[1].click(); e.review.click(); advance(700); e.approve.click();
  assert.equal(e.pad.textContent,"రేపు మీటింగ్ ఉంది\nHello from Astra!");
  assert.equal(e.edits.textContent,"3 edits");
  e.reset.click(); assert.equal(e.pad.textContent,"");
  assert.equal(e.approve.disabled,true);
  assert.equal(e.edits.textContent,"0 edits");
});
test("Escape, edits, timeout and Discard each revoke the displayed action", () => {
  const {els:e, advance, document} = fixture();
  for (const cancel of [() => document.emit("keydown",{key:"Escape"}), () => e.command.emit("input"),
                        () => advance(45000), () => e.discard.click()]) {
    e.review.click(); advance(700);
    assert.equal(e.approve.disabled,false); cancel();
    assert.equal(e.approve.disabled,true); e.approve.click();
    assert.equal(e.pad.textContent,"");
  }
});
test("Markup stays plain text, and a multiline edit never arms approval", () => {
  const {els:e, advance} = fixture();
  e.command.value="type <em>sample</em>"; e.command.emit("input"); e.review.click(); advance(700);
  assert.equal(e.explanation.textContent,"<em>sample</em>"); e.approve.click();
  e.command.value="type a\nb"; e.command.emit("input"); e.review.click(); advance(700);
  assert.equal(e.approve.disabled,true);
  assert.equal(e.pad.textContent,"<em>sample</em>");
});
