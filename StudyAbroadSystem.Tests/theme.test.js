// Node-only unit check of theme state. This is not a browser/accessibility test.
'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '..', 'StudyAbroadSystem', 'wwwroot', 'js', 'theme.js'), 'utf8');
function environment(saved, systemDark, storageThrows) {
  let ready, click, savedValue = saved;
  const attributes = {};
  const button = { hidden: true, textContent: '', setAttribute: (key, value) => { attributes[key] = value; }, addEventListener: (event, callback) => { if (event === 'click') click = callback; } };
  const document = { documentElement: { dataset: {} }, addEventListener: (event, callback) => { if (event === 'DOMContentLoaded') ready = callback; }, getElementById: () => button };
  const localStorage = { getItem: () => { if (storageThrows) throw new Error('disabled'); return savedValue; }, setItem: (_, value) => { if (storageThrows) throw new Error('disabled'); savedValue = value; } };
  vm.runInNewContext(source, { document, localStorage, window: { matchMedia: () => ({ matches: systemDark }) } });
  assert.equal(typeof ready, 'function'); ready();
  return { document, button, attributes, click: () => click(), stored: () => savedValue };
}
const preferred = environment(null, true, false);
assert.equal(preferred.document.documentElement.dataset.theme, 'dark');
assert.equal(preferred.button.hidden, false);
assert.equal(preferred.attributes['aria-pressed'], 'true');
preferred.click();
assert.equal(preferred.document.documentElement.dataset.theme, 'light');
assert.equal(preferred.stored(), 'light');
assert.equal(preferred.attributes['aria-pressed'], 'false');
const remembered = environment('light', true, false);
assert.equal(remembered.document.documentElement.dataset.theme, 'light');
const blocked = environment(null, false, true);
blocked.click();
assert.equal(blocked.document.documentElement.dataset.theme, 'dark');
console.log('PASS: theme preference, toggle, persistence and unavailable-storage logic');
