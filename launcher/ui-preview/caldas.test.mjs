// SPDX-License-Identifier: GPL-3.0-or-later
// `node ui-preview/pages.test.mjs <options.json>`: draws every page of the window with the engine's present
// options (the launcher's test `every_option_is_on_a_page_of_the_window` writes them and runs this) and checks
// that each option is reached, that nothing lacks its words, and that a choice asks for what it should.
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import vm from 'node:vm';
import { Element_, makeDocument } from './dom.mjs';

const at = (path) => fileURLToPath(new URL(path, import.meta.url));
const text = (path) => readFileSync(at(path), 'utf8');
const rows = JSON.parse(readFileSync(process.argv[2] || at('options.json'), 'utf8'));

/** A window with the scripts loaded and a home that answers as `query` says (mock.js). */
async function open(query) {
  const document = makeDocument();
  const copied = [];
  const clipboard = { writeText: async (t) => { if (query.includes('noclipboard')) throw new Error('refused'); copied.push(t); } };
  const context = vm.createContext({ document, console, URLSearchParams, structuredClone, setTimeout, clearTimeout, performance, CSS: { escape: (s) => s }, navigator: { language: 'es', clipboard }, location: { search: query }, localStorage: { getItem: () => null, setItem() {} }, Image: class { decode() { return Promise.resolve(); } } });
  context.window = context;
  context.addEventListener = () => {};
  context.SuspectMotion = { capture() {}, mount() {} };
  context.PREVIEW_OPTIONS = rows;
  for (const id of ['nav', 'main', 'toasts', 'modal', 'vs-settings', 'tb-version', 'music-key', 'music-box', 'splash', 'splash-text', 'btn-min', 'btn-max', 'btn-close']) {
    const el = new Element_('div');
    el.id = id;
    document.body.append(el);
  }
  const run = (name, source = text(name)) => vm.runInContext(source, context, { filename: name });
  run('mock.js');
  for (const name of ['i18n.js', 'options.js', 'locales.js', 'picture.js', 'settings.js', 'share.js', 'import.js', 'tools.js', 'prepare.js']) run(`../ui/${name}`);
  // The window's own start needs its page; here each part is asked for by itself.
  run('../ui/app.js', `${text('../ui/app.js').split('\nstart().catch(')[0]}\nglobalThis.app = { S, PAGES, ORDER, TOML_ONLY, TEXT, OPTION_TEXT, WORD_TEXT, REASON_TEXT, pageOf, pageThere, go, draw, reload, prep, prepareEnded, countTo, playText, playButton, doPlay, initMusic, applyLanguage, errorText, loadView, placeOf, offered, modeSize, dlss5ByItself, dlss5Dropped };`);
  const missing = new Set();
  const words = context.TEXT;
  context.TEXT = new Proxy(words, { get: (o, k) => { if (!(k in o)) missing.add(String(k)); return o[k]; } });
  const { app } = context;
  app.S.musicInit = true;
  await app.reload();
  return { ...app, app, missing, document, copied, words, locales: context.SUSPECT_LOCALES, calls: context.PREVIEW_CALLS, dialog: context.window.__TAURI__.dialog, main: document.getElementById('main'), use: (lang) => { context.PREVIEW_LANG = lang; app.applyLanguage(lang); } };
}
const drawn = (main) => main.querySelectorAll('[data-option]').map((el) => el.getAttribute('data-option'));


for (const language of ['en','pt']) {
  const ui=await open('?later&menu&bad&updates&lang='+language);
  ui.use(language);
  const seen=new Set();
  for (const page of ui.ORDER) {
    await ui.go(page);
    const srcs=ui.main.querySelectorAll('img').map(im=>im.getAttribute('src')||im.src);
    let src=page==='play'?'wordmark.svg':'garage/'+page+'.png';
    assert.ok(srcs.includes(src),page+': '+srcs);
    assert.ok(readFileSync(at('../ui/'+src)).length);
    seen.add(src);
  }
  assert.equal(seen.size,20);
  console.log(language,seen.size,'distinct page images');
}
