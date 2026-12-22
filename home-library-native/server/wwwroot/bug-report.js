// In-app bug report collector. It collects only a small allowlist of
// non-personal diagnostics on this device, lets the user add their own notes,
// and never sends anything until the user chooses Copy, Download or GitHub.
// Nothing from the library, borrower records, URLs, tokens or storage is read.

export const APP_NAME = 'Carribrary';
export const GITHUB_ISSUE_URL = 'https://github.com/MadZombie83/Carribrary/issues/new';
export const MAX_ERRORS = 5;
export const MAX_ERROR_LENGTH = 200;
export const MAX_ISSUE_BODY = 6000;

const VERSION_PATTERN = /^\d+\.\d+\.\d+(?:-[A-Za-z0-9.]+)?$/;
const SAFE_PAGES = new Set([
  '/',
  '/index.html',
  '/help.html',
  '/quick-start.html',
  '/catalog.html',
  '/welcome.html',
  '/local-login.html',
]);

// Remove secrets and private data from automatic text such as error messages
// and environment strings. Never applied to the notes the user types.
export function redact(value) {
  let text = String(value ?? '');
  text = text.replace(/\b[a-z][a-z0-9+.-]*:\/\/[^\s<>"']+/gi, '[redacted url]');
  text = text.replace(/\bwww\.[^\s<>"']+/gi, '[redacted url]');
  text = text.replace(/[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}/gi, '[redacted email]');
  text = text.replace(/\b(?:\d{1,3}\.){3}\d{1,3}\b/g, '[redacted ip]');
  text = text.replace(/\b(?:[0-9a-f]{1,4}:){3,7}[0-9a-f]{1,4}\b/gi, '[redacted ip]');
  text = text.replace(/(^|[\s"'(=])(?:[0-9a-f]{1,4}:){1,6}:(?:[0-9a-f]{1,4})?(?![0-9a-f:])/gi, '$1[redacted ip]');
  text = text.replace(/\b[A-Za-z]:\\(?:[^\s\\]+\\)*[^\s\\]*/g, '[redacted path]');
  text = text.replace(/\\\\[^\s\\]+(?:\\[^\s\\]*)*/g, '[redacted path]');
  text = text.replace(/(^|[\s"'(=])\/(?:[A-Za-z0-9._-]+\/)+[A-Za-z0-9._-]*/g, '$1[redacted path]');
  text = text.replace(/\b[A-Za-z0-9_-]{24,}\b/g, '[redacted token]');
  text = text.replace(/\b[a-fA-F0-9]{24,}\b/g, '[redacted token]');
  return text.replace(/[\u0000-\u001f\u007f]+/g, ' ').replace(/\s+/g, ' ').trim();
}

// Only known page names are recorded. Share links such as /s/<token>/ and
// other unknown paths collapse to "other" so a token or name is never sent.
export function safePageName(pathname) {
  const page = String(pathname || '/').split('?')[0].split('#')[0];
  return SAFE_PAGES.has(page) ? page : 'other';
}

export function readVersion(doc) {
  try {
    const footer = doc && typeof doc.querySelector === 'function' ? doc.querySelector('[data-product-footer]') : null;
    const footerText = footer && footer.textContent ? footer.textContent : '';
    const fromFooter = footerText.match(/Carribrary\s+(\d+\.\d+\.\d+(?:-[A-Za-z0-9.]+)?)/);
    if (fromFooter) return fromFooter[1];
    const node = doc && typeof doc.querySelector === 'function' ? doc.querySelector('#app-version') : null;
    const nodeText = node && node.textContent ? node.textContent : '';
    const fromNode = nodeText.match(/\d+\.\d+\.\d+(?:-[A-Za-z0-9.]+)?/);
    if (fromNode) return fromNode[0];
  } catch {}
  return 'unknown';
}

// Keep the last few error messages in memory so a bug report can include them.
// Messages are redacted when captured and capped in length.
export function createErrorLog(win, max = MAX_ERRORS) {
  const items = [];
  const push = (value) => {
    const raw = typeof value === 'string' ? value : (value && value.message) || value;
    const text = redact(raw).slice(0, MAX_ERROR_LENGTH);
    if (!text) return;
    items.push(text);
    if (items.length > max) items.splice(0, items.length - max);
  };
  const onError = (event) => push(event && (event.message || event.error));
  const onRejection = (event) => push(event && event.reason);
  if (win && typeof win.addEventListener === 'function') {
    win.addEventListener('error', onError);
    win.addEventListener('unhandledrejection', onRejection);
  }
  return { push, list: () => items.slice() };
}

export function collectDiagnostics(env = {}) {
  const nav = env.navigator || {};
  const scr = env.screen || {};
  const loc = env.location || {};
  const errors = Array.isArray(env.errors) ? env.errors : [];
  const width = Number(scr.width);
  const height = Number(scr.height);
  const viewportWidth = Number(env.viewportWidth);
  const viewportHeight = Number(env.viewportHeight);
  const pixelRatio = Number(env.pixelRatio);
  return {
    app: APP_NAME,
    version: VERSION_PATTERN.test(String(env.version || '')) ? String(env.version) : 'unknown',
    timestamp: typeof env.now === 'string' && env.now ? env.now : new Date().toISOString(),
    userAgent: redact(nav.userAgent || 'unknown').slice(0, 200),
    platform: redact(nav.platform || 'unknown').slice(0, 80),
    language: redact(nav.language || 'unknown').slice(0, 40),
    online: typeof nav.onLine === 'boolean' ? nav.onLine : null,
    standalone: Boolean(env.standalone),
    screen: width > 0 && height > 0 ? `${Math.round(width)}x${Math.round(height)}` : 'unknown',
    viewport: viewportWidth > 0 && viewportHeight > 0 ? `${Math.round(viewportWidth)}x${Math.round(viewportHeight)}` : 'unknown',
    pixelRatio: Number.isFinite(pixelRatio) && pixelRatio > 0 ? Math.round(pixelRatio * 100) / 100 : null,
    page: safePageName(loc.pathname || '/'),
    errors: errors
      .slice(-MAX_ERRORS)
      .map((item) => redact(typeof item === 'string' ? item : (item && item.message) || item).slice(0, MAX_ERROR_LENGTH))
      .filter(Boolean),
  };
}

export function collectFromBrowser(win, errors = []) {
  const nav = win.navigator || {};
  let standalone = false;
  try {
    standalone = Boolean((win.matchMedia && win.matchMedia('(display-mode: standalone)').matches) || nav.standalone === true);
  } catch {}
  return collectDiagnostics({
    version: readVersion(win.document),
    now: new Date().toISOString(),
    navigator: nav,
    screen: win.screen || {},
    location: win.location || {},
    viewportWidth: win.innerWidth,
    viewportHeight: win.innerHeight,
    pixelRatio: win.devicePixelRatio,
    standalone,
    errors,
  });
}

export function formatReport(diagnostics, notes = '') {
  const d = diagnostics || {};
  const errors = Array.isArray(d.errors) ? d.errors : [];
  const lines = [
    `${APP_NAME} bug report`,
    '=====================',
    '',
    `Application: ${d.app || APP_NAME} ${d.version || 'unknown'}`,
    `Time (UTC): ${d.timestamp || 'unknown'}`,
    `Page: ${d.page || 'unknown'}`,
    `Display mode: ${d.standalone ? 'installed web app' : 'browser'}`,
    '',
    'Environment',
    `- User agent: ${d.userAgent || 'unknown'}`,
    `- Platform: ${d.platform || 'unknown'}`,
    `- Language: ${d.language || 'unknown'}`,
    `- Online: ${d.online === true ? 'yes' : d.online === false ? 'no' : 'unknown'}`,
    `- Screen: ${d.screen || 'unknown'}`,
    `- Viewport: ${d.viewport || 'unknown'}`,
    `- Pixel ratio: ${d.pixelRatio == null ? 'unknown' : d.pixelRatio}`,
    '',
    `Recent errors (last ${MAX_ERRORS}, collected on this device)`,
  ];
  if (errors.length === 0) lines.push('- (none recorded)');
  else for (const error of errors) lines.push(`- ${error}`);
  lines.push(
    '',
    'What happened (added by you)',
    String(notes || '').trim() || '(none added)',
    '',
    'Check this report before sharing. It is collected on this device and nothing is sent until you choose an action.',
  );
  return lines.join('\n') + '\n';
}

export function buildIssueUrl(report, notes = '') {
  let body = String(report || '');
  if (body.length > MAX_ISSUE_BODY) {
    const marker = '\n\n[Report truncated to fit GitHub. Use Copy report for the full text.]';
    body = body.slice(0, MAX_ISSUE_BODY - marker.length) + marker;
  }
  const firstLine = String(notes || '')
    .split(/\r?\n/)
    .map((line) => line.trim())
    .find(Boolean);
  const title = ('[Bug] ' + (firstLine || 'Bug report')).slice(0, 100);
  return `${GITHUB_ISSUE_URL}?title=${encodeURIComponent(title)}&body=${encodeURIComponent(body)}`;
}

export function getDownloadFilename(version, now = new Date()) {
  const safeVersion = VERSION_PATTERN.test(String(version || '')) ? String(version) : 'unknown';
  const date = now instanceof Date ? now : new Date(now);
  const stamp = date.toISOString().replace(/[-:]/g, '').replace(/\.\d+Z$/, 'Z').replace('T', '-');
  return `bug-report-carribrary-${safeVersion}-${stamp}.txt`;
}

function makeElement(doc, tag, attributes = {}, text) {
  const node = doc.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (name === 'className') node.className = value;
    else if (name === 'for') node.setAttribute('for', value);
    else node.setAttribute(name, value);
  }
  if (text != null) node.textContent = text;
  return node;
}

export function ensureReportButton(doc) {
  let button = typeof doc.getElementById === 'function' ? doc.getElementById('report-bug-button') : null;
  if (button) return button;
  button = makeElement(doc, 'button', { type: 'button', id: 'report-bug-button', className: 'secondary' }, 'Report a bug');
  const footer = typeof doc.querySelector === 'function' ? doc.querySelector('.product-footer') : null;
  if (footer && footer.parentNode) footer.parentNode.insertBefore(button, footer);
  else (doc.querySelector('main') || doc.body).appendChild(button);
  return button;
}

export function initBugReport(win, doc) {
  if (!win || !doc || win.__carribraryBugReportReady) return;
  win.__carribraryBugReportReady = true;
  const button = ensureReportButton(doc);
  const errorLog = createErrorLog(win);
  let lastFocus = null;

  const dialog = makeElement(doc, 'dialog', {
    id: 'bug-report-dialog',
    className: 'bug-report-dialog',
    'aria-modal': 'true',
    'aria-labelledby': 'bug-report-title',
    'aria-describedby': 'bug-report-privacy',
  });
  const head = makeElement(doc, 'div', { className: 'dialog-head' });
  head.append(
    makeElement(doc, 'h2', { id: 'bug-report-title' }, 'Report a bug'),
    makeElement(doc, 'button', { type: 'button', className: 'secondary', id: 'bug-report-close', 'aria-label': 'Close bug report' }, '✕'),
  );
  const privacy = makeElement(
    doc,
    'p',
    { id: 'bug-report-privacy', className: 'bug-report-privacy' },
    'This report is collected on this device. Nothing is sent until you choose Copy, Download or Open GitHub issue. Do not include passwords, API keys, enrollment or pairing codes, borrower details or private library information. Security problems: see SECURITY.md or email chezburbermerch@gmail.com.',
  );
  const previewLabel = makeElement(doc, 'label', { className: 'bug-report-field', for: 'bug-report-preview' }, 'Report preview (collected automatically on this device plus your notes)');
  const preview = makeElement(doc, 'textarea', { id: 'bug-report-preview', className: 'bug-report-preview', rows: '12', readonly: 'readonly' });
  const notesLabel = makeElement(doc, 'label', { className: 'bug-report-field', for: 'bug-report-notes' }, 'What happened? (optional)');
  const notes = makeElement(doc, 'textarea', {
    id: 'bug-report-notes',
    className: 'bug-report-notes',
    rows: '4',
    placeholder: 'Steps to reproduce, what you expected, what happened instead…',
  });
  const actions = makeElement(doc, 'div', { className: 'bug-report-actions' });
  const copyButton = makeElement(doc, 'button', { type: 'button', id: 'bug-report-copy' }, 'Copy report');
  const downloadButton = makeElement(doc, 'button', { type: 'button', id: 'bug-report-download', className: 'secondary' }, 'Download report');
  const githubButton = makeElement(doc, 'button', { type: 'button', id: 'bug-report-github', className: 'secondary' }, 'Open GitHub issue');
  actions.append(copyButton, downloadButton, githubButton);
  const status = makeElement(doc, 'p', { id: 'bug-report-status', className: 'bug-report-status', role: 'status', 'aria-live': 'polite' });
  dialog.append(head, privacy, previewLabel, preview, notesLabel, notes, actions, status);

  const refresh = () => {
    preview.value = formatReport(collectFromBrowser(win, errorLog.list()), notes.value);
  };
  const closeDialog = () => {
    if (typeof dialog.close === 'function' && dialog.open) dialog.close();
    else {
      dialog.removeAttribute('open');
      restoreFocus();
    }
  };
  const restoreFocus = () => {
    if (lastFocus && typeof lastFocus.focus === 'function') lastFocus.focus();
  };
  const openDialog = () => {
    lastFocus = doc.activeElement && doc.activeElement !== doc.body ? doc.activeElement : button;
    notes.value = '';
    status.textContent = '';
    refresh();
    if (typeof dialog.showModal === 'function') {
      if (!dialog.open) dialog.showModal();
    } else {
      dialog.setAttribute('open', '');
    }
    if (typeof notes.focus === 'function') notes.focus();
  };
  const copyReport = async () => {
    refresh();
    try {
      if (win.navigator && win.navigator.clipboard && typeof win.navigator.clipboard.writeText === 'function') {
        await win.navigator.clipboard.writeText(preview.value);
        status.textContent = 'Report copied. Paste it into a GitHub issue or email.';
        return;
      }
    } catch {}
    const helper = makeElement(doc, 'textarea', { className: 'bug-report-copy-source', readonly: 'readonly', 'aria-hidden': 'true', tabindex: '-1' });
    helper.value = preview.value;
    doc.body.appendChild(helper);
    let copied = false;
    try {
      helper.select();
      copied = typeof doc.execCommand === 'function' && doc.execCommand('copy');
    } catch {}
    helper.remove();
    status.textContent = copied ? 'Report copied. Paste it into a GitHub issue or email.' : 'Could not copy automatically. Select the report preview and copy it.';
  };
  const downloadReport = () => {
    refresh();
    const environment = collectFromBrowser(win, errorLog.list());
    const blob = new win.Blob([preview.value], { type: 'text/plain;charset=utf-8' });
    const url = win.URL.createObjectURL(blob);
    const link = makeElement(doc, 'a', { href: url, download: getDownloadFilename(environment.version), className: 'bug-report-copy-source', 'aria-hidden': 'true', tabindex: '-1' });
    doc.body.appendChild(link);
    link.click();
    link.remove();
    win.setTimeout(() => win.URL.revokeObjectURL(url), 1000);
    status.textContent = 'Report downloaded.';
  };
  const openGitHub = () => {
    refresh();
    const url = buildIssueUrl(preview.value, notes.value);
    win.open(url, '_blank', 'noopener,noreferrer');
    status.textContent = 'Opened the GitHub issue page in a new tab (allow pop-ups if it did not open). Review the text before you submit.';
  };

  button.addEventListener('click', openDialog);
  notes.addEventListener('input', refresh);
  copyButton.addEventListener('click', copyReport);
  downloadButton.addEventListener('click', downloadReport);
  githubButton.addEventListener('click', openGitHub);
  dialog.querySelector('#bug-report-close').addEventListener('click', closeDialog);
  dialog.addEventListener('cancel', (event) => {
    event.preventDefault();
    closeDialog();
  });
  dialog.addEventListener('close', restoreFocus);
  dialog.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') {
      event.preventDefault();
      closeDialog();
    }
  });
  doc.body.appendChild(dialog);
}

if (typeof document !== 'undefined' && typeof window !== 'undefined') {
  const start = () => initBugReport(window, document);
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start, { once: true });
  else start();
}
