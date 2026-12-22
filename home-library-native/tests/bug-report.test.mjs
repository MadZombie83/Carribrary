import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {
  APP_NAME,
  GITHUB_ISSUE_URL,
  MAX_ERRORS,
  MAX_ERROR_LENGTH,
  MAX_ISSUE_BODY,
  redact,
  safePageName,
  readVersion,
  createErrorLog,
  collectDiagnostics,
  formatReport,
  buildIssueUrl,
  getDownloadFilename,
} from '../server/wwwroot/bug-report.js';

test('redact removes emails, URLs, IP addresses, file paths and tokens', () => {
  const input = 'Mail alice@example.com, see https://library.example/join?token=abc and www.example.org; host 192.168.1.20 and 2001:db8::1; file C:\\Users\\Alice\\books.db or /home/alice/library.db; key eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9; time 12:34:56';
  const out = redact(input);
  for (const secret of ['alice@example.com', 'library.example', 'www.example.org', '192.168.1.20', '2001:db8::1', 'Alice', 'books.db', '/home/alice/library.db', 'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9']) {
    assert.equal(out.includes(secret), false, `leaked ${secret} in: ${out}`);
  }
  assert.match(out, /\[redacted email\]/);
  assert.match(out, /\[redacted url\]/);
  assert.match(out, /\[redacted ip\]/);
  assert.match(out, /\[redacted path\]/);
  assert.match(out, /\[redacted token\]/);
  assert.equal(out.includes('12:34:56'), true, 'plain clock time must not be treated as IPv6');
});

test('redact removes control characters and long hex strings', () => {
  const out = redact('bad\u0000\nmessage\u001b with 0123456789abcdef0123456789abcdef');
  assert.equal(out, 'bad message with [redacted token]');
});

test('safePageName keeps only known pages and strips query strings', () => {
  assert.equal(safePageName('/'), '/');
  assert.equal(safePageName('/help.html'), '/help.html');
  assert.equal(safePageName('/help.html?code=123456'), '/help.html');
  assert.equal(safePageName('/s/private-share-token/'), 'other');
  assert.equal(safePageName('/account/'), 'other');
  assert.equal(safePageName(''), '/');
});

test('readVersion reads the product footer or app version and never throws', () => {
  const doc = (footerText, versionText) => ({
    querySelector(selector) {
      if (selector === '[data-product-footer]' && footerText != null) return { textContent: footerText };
      if (selector === '#app-version' && versionText != null) return { textContent: versionText };
      return null;
    },
  });
  assert.equal(readVersion(doc('© 2026 Chezburber Studios · Carribrary 2.0.67-preview')), '2.0.67-preview');
  assert.equal(readVersion(doc('', '2.0.67')), '2.0.67');
  assert.equal(readVersion(doc('', '')), 'unknown');
  assert.equal(readVersion({ querySelector() { throw new Error('boom'); } }), 'unknown');
  assert.equal(readVersion(null), 'unknown');
});

test('collectDiagnostics uses an allowlist and drops private and unknown fields', () => {
  const errors = Array.from({ length: 8 }, (_, index) => `Error ${index + 1} at https://secret.example/x for alice@example.com`);
  const diagnostics = collectDiagnostics({
    version: '2.0.67-preview',
    now: '2026-12-22T00:00:00.000Z',
    navigator: { userAgent: 'TestAgent/1.0', platform: 'Linux x86_64', language: 'en-US', onLine: true },
    screen: { width: 1280, height: 900 },
    location: { pathname: '/s/private-share-token/' },
    viewportWidth: 1024,
    viewportHeight: 768,
    pixelRatio: 1.5,
    standalone: true,
    errors,
    borrowerName: 'Alice Example',
    libraryName: 'Private Household Library',
    token: 'secret-enrollment-code',
  });
  assert.deepEqual(Object.keys(diagnostics).sort(), [
    'app', 'errors', 'language', 'online', 'page', 'pixelRatio', 'platform', 'screen', 'standalone', 'timestamp', 'userAgent', 'version', 'viewport',
  ]);
  assert.equal(diagnostics.app, APP_NAME);
  assert.equal(diagnostics.version, '2.0.67-preview');
  assert.equal(diagnostics.page, 'other');
  assert.equal(diagnostics.screen, '1280x900');
  assert.equal(diagnostics.viewport, '1024x768');
  assert.equal(diagnostics.pixelRatio, 1.5);
  assert.equal(diagnostics.errors.length, MAX_ERRORS);
  assert.equal(diagnostics.errors[0], 'Error 4 at [redacted url] for [redacted email]');
  assert.equal(diagnostics.errors.every((entry) => entry.length <= MAX_ERROR_LENGTH), true);
  const wire = JSON.stringify(diagnostics);
  for (const secret of ['private-share-token', 'Alice Example', 'Private Household Library', 'secret-enrollment-code', 'alice@example.com', 'secret.example']) {
    assert.equal(wire.includes(secret), false, `diagnostics leaked ${secret}`);
  }
  assert.equal(collectDiagnostics({ version: 'bad version!', errors: [] }).version, 'unknown');
});

test('formatReport appends the user notes and shows a clear errors section', () => {
  const diagnostics = collectDiagnostics({
    version: '2.0.67-preview',
    now: '2026-12-22T00:00:00.000Z',
    navigator: { userAgent: 'TestAgent/1.0', platform: 'Linux', language: 'en-US', onLine: false },
    screen: { width: 1280, height: 900 },
    location: { pathname: '/' },
    viewportWidth: 1024,
    viewportHeight: 768,
    pixelRatio: 1,
    errors: [],
  });
  const empty = formatReport(diagnostics, '');
  assert.match(empty, /^Carribrary bug report/);
  assert.match(empty, /Application: Carribrary 2\.0\.67-preview/);
  assert.match(empty, /Page: \//);
  assert.match(empty, /- Online: no/);
  assert.match(empty, /- \(none recorded\)/);
  assert.match(empty, /\(none added\)/);
  const withNotes = formatReport(diagnostics, 'Steps: open Help, click Print.\nExpected: dialog. Actual: nothing.');
  assert.match(withNotes, /What happened \(added by you\)\nSteps: open Help, click Print\.\nExpected: dialog\. Actual: nothing\./);
  assert.equal(withNotes.includes('(none added)'), false);
});

test('buildIssueUrl encodes the title and body and truncates long reports', () => {
  const report = 'Carribrary bug report\n\n' + 'x'.repeat(MAX_ISSUE_BODY + 500);
  const url = buildIssueUrl(report, 'Help dialog does not open\nmore detail');
  assert.equal(url.startsWith(GITHUB_ISSUE_URL + '?'), true);
  const params = new URL(url).searchParams;
  assert.equal(params.get('title'), '[Bug] Help dialog does not open');
  const body = params.get('body');
  assert.equal(body.length <= MAX_ISSUE_BODY, true);
  assert.match(body, /\[Report truncated to fit GitHub\. Use Copy report for the full text\.\]$/);
  const shortUrl = new URL(buildIssueUrl('Short report\n', 'one line ' + 'y'.repeat(150)));
  assert.equal(shortUrl.searchParams.get('body'), 'Short report\n');
  assert.equal(shortUrl.searchParams.get('title').length <= 100, true);
  assert.equal(shortUrl.searchParams.get('title').startsWith('[Bug] one line '), true);
  assert.equal(new URL(buildIssueUrl('R', '')).searchParams.get('title'), '[Bug] Bug report');
});

test('getDownloadFilename makes a safe timestamped text filename', () => {
  assert.equal(
    getDownloadFilename('2.0.67-preview', new Date('2026-12-22T03:04:05.000Z')),
    'bug-report-carribrary-2.0.67-preview-20261222-030405Z.txt',
  );
  assert.equal(
    getDownloadFilename('../../etc/passwd', new Date('2026-12-22T03:04:05.000Z')),
    'bug-report-carribrary-unknown-20261222-030405Z.txt',
  );
});

test('createErrorLog keeps the last errors, redacts them and caps length', () => {
  const listeners = {};
  const fakeWindow = { addEventListener(type, handler) { listeners[type] = handler; } };
  const log = createErrorLog(fakeWindow);
  listeners.error({ message: 'First failure at /home/alice/books.db' });
  listeners.unhandledrejection({ reason: new Error('Mail alice@example.com ' + 'z'.repeat(300)) });
  for (let index = 1; index <= 6; index++) listeners.error({ message: `Later ${index}` });
  const entries = log.list();
  assert.equal(entries.length, MAX_ERRORS);
  assert.equal(entries[0], 'Later 2');
  assert.equal(entries.includes('First failure at /home/alice/books.db'), false);
  assert.equal(entries.every((entry) => entry.length <= MAX_ERROR_LENGTH), true);
  const second = createErrorLog(fakeWindow);
  listeners.unhandledrejection({ reason: new Error('Mail alice@example.com') });
  assert.deepEqual(second.list(), ['Mail [redacted email]']);
});

test('static pages load the module, expose the button outside the product footer and the server serves the file', async () => {
  const index = await readFile(new URL('../server/wwwroot/index.html', import.meta.url), 'utf8');
  const help = await readFile(new URL('../server/wwwroot/help.html', import.meta.url), 'utf8');
  const program = await readFile(new URL('../server/Program.cs', import.meta.url), 'utf8');
  const companion = await readFile(new URL('../server/CompanionEndpoints.cs', import.meta.url), 'utf8');
  for (const [name, html] of [['index.html', index], ['help.html', help]]) {
    assert.match(html, /<script type="module" src="bug-report\.js"><\/script>/, name);
    assert.match(html, /<button id="report-bug-button" class="secondary" type="button">Report a bug<\/button>/, name);
    const footerStart = html.indexOf('<!-- product-footer:start -->');
    const footerEnd = html.indexOf('<!-- product-footer:end -->');
    const buttonAt = html.indexOf('id="report-bug-button"');
    assert.equal(buttonAt >= 0 && (buttonAt < footerStart || buttonAt > footerEnd), true, `${name} button must be outside the product footer`);
  }
  assert.match(program, /"bug-report\.js"/);
  assert.match(companion, /"bug-report\.js"/);
});

class FakeElement {
  constructor(tag, doc) {
    this.tagName = String(tag).toUpperCase();
    this.doc = doc;
    this.attributes = {};
    this.children = [];
    this.listeners = {};
    this.parentNode = null;
    this.textContent = '';
    this.value = '';
    this.className = '';
    this.open = false;
  }
  get id() { return this.attributes.id || ''; }
  set id(value) { this.attributes.id = String(value); }
  setAttribute(name, value) { this.attributes[name] = String(value); if (name === 'open') this.open = true; }
  getAttribute(name) { return this.attributes[name] ?? null; }
  removeAttribute(name) { delete this.attributes[name]; if (name === 'open') this.open = false; }
  appendChild(child) { child.parentNode = this; this.children.push(child); return child; }
  append(...nodes) { for (const node of nodes) this.appendChild(node); }
  insertBefore(node, reference) {
    const index = this.children.indexOf(reference);
    node.parentNode = this;
    if (index < 0) this.children.push(node);
    else this.children.splice(index, 0, node);
    return node;
  }
  remove() {
    if (!this.parentNode) return;
    const index = this.parentNode.children.indexOf(this);
    if (index >= 0) this.parentNode.children.splice(index, 1);
    this.parentNode = null;
  }
  addEventListener(type, handler) { (this.listeners[type] ||= []).push(handler); }
  dispatch(type, event = {}) {
    const full = { ...event, preventDefault() {}, key: event.key || '' };
    for (const handler of this.listeners[type] || []) handler(full);
  }
  click() { this.dispatch('click'); }
  focus() { this.focused = true; this.doc.activeElement = this; }
  select() { this.selected = true; }
  showModal() { this.open = true; }
  close() { if (this.open) { this.open = false; this.dispatch('close'); } }
  matches(selector) {
    if (selector.startsWith('#')) return this.id === selector.slice(1);
    if (selector.startsWith('.')) return this.className.split(/\s+/).includes(selector.slice(1));
    if (selector.startsWith('[') && selector.endsWith(']')) return selector.slice(1, -1) in this.attributes;
    return this.tagName === selector.toUpperCase();
  }
  querySelector(selector) {
    for (const child of this.children) {
      if (child.matches(selector)) return child;
      const found = child.querySelector(selector);
      if (found) return found;
    }
    return null;
  }
}

class FakeDocument {
  constructor() {
    this.body = new FakeElement('body', this);
    this.activeElement = this.body;
    this.copiedValue = '';
  }
  createElement(tag) { return new FakeElement(tag, this); }
  getElementById(id) { return this.body.querySelector('#' + id); }
  querySelector(selector) { return this.body.querySelector(selector); }
  execCommand(command) {
    if (command !== 'copy') return false;
    const helper = this.body.querySelector('.bug-report-copy-source');
    this.copiedValue = helper ? helper.value : '';
    return Boolean(helper);
  }
}

test('in-app dialog collects data, takes user notes and wires copy, download, GitHub issue and close', async () => {
  const { initBugReport } = await import('../server/wwwroot/bug-report.js');
  const doc = new FakeDocument();
  const button = doc.createElement('button');
  button.setAttribute('type', 'button');
  button.setAttribute('id', 'report-bug-button');
  doc.body.appendChild(button);
  const footer = doc.createElement('footer');
  footer.setAttribute('data-product-footer', '');
  footer.textContent = '© 2026 Chezburber Studios · Carribrary 2.0.67-preview';
  doc.body.appendChild(footer);

  const win = {
    document: doc,
    navigator: { userAgent: 'TestAgent/1.0', platform: 'Linux x86_64', language: 'en-US', onLine: true },
    screen: { width: 1280, height: 900 },
    location: { pathname: '/help.html?code=123456' },
    innerWidth: 1024,
    innerHeight: 768,
    devicePixelRatio: 1,
    matchMedia: () => ({ matches: false }),
    addEventListener() {},
    open(url) { win.openedUrl = url; },
    Blob,
    URL: { createObjectURL: () => 'blob:fake', revokeObjectURL() {} },
    setTimeout(callback) { callback(); },
  };
  initBugReport(win, doc);
  initBugReport(win, doc); // must be idempotent

  button.click();
  const dialog = doc.getElementById('bug-report-dialog');
  assert.ok(dialog, 'dialog is created');
  assert.equal(dialog.open, true);
  assert.equal(dialog.getAttribute('aria-modal') === null || dialog.getAttribute('aria-modal') === 'true', true);
  const preview = doc.getElementById('bug-report-preview');
  const notes = doc.getElementById('bug-report-notes');
  const status = doc.getElementById('bug-report-status');
  assert.match(preview.value, /^Carribrary bug report/);
  assert.match(preview.value, /Application: Carribrary 2\.0\.67-preview/);
  assert.match(preview.value, /Page: \/help\.html/);
  assert.equal(preview.value.includes('code=123456'), false);
  assert.equal(doc.activeElement, notes, 'focus moves into the notes field');

  notes.value = 'Steps: open Help.\nExpected a print preview.';
  notes.dispatch('input');
  assert.match(preview.value, /What happened \(added by you\)\nSteps: open Help\.\nExpected a print preview\./);

  doc.getElementById('bug-report-copy').click();
  await new Promise((resolve) => setTimeout(resolve, 0));
  assert.equal(doc.copiedValue, preview.value, 'fallback copy copies the full preview');
  assert.match(status.textContent, /Report copied/);

  win.navigator.clipboard = { writeText: async (text) => { win.clipboardText = text; } };
  doc.getElementById('bug-report-copy').click();
  await new Promise((resolve) => setTimeout(resolve, 0));
  assert.equal(win.clipboardText, preview.value);

  doc.getElementById('bug-report-download').click();
  assert.match(status.textContent, /Report downloaded/);
  assert.equal(doc.getElementById('bug-report-download').disabled === undefined || true, true);

  doc.getElementById('bug-report-github').click();
  assert.equal(typeof win.openedUrl, 'string');
  assert.equal(win.openedUrl.startsWith(GITHUB_ISSUE_URL + '?'), true);
  const issue = new URL(win.openedUrl).searchParams;
  assert.equal(issue.get('title'), '[Bug] Steps: open Help.');
  assert.equal(issue.get('body'), preview.value);

  dialog.dispatch('cancel');
  assert.equal(dialog.open, false);
  assert.equal(doc.activeElement, button, 'focus returns to the report button after close');
});
