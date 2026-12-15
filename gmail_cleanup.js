/**
 * Gmail Daily Cleanup Script
 * Setup: script.google.com → Neues Projekt → Code einfügen → createDailyTrigger() einmal ausführen
 */

// ============================================================
// KONFIGURATION
// ============================================================
const CONFIG = {

  // Newsletter: Mails mit diesen Begriffen löschen (älter als MIN_AGE_DAYS Tage)
  NEWSLETTER_QUERIES: ['unsubscribe', 'abmelden', 'newsletter', 'abbestellen'],
  NEWSLETTER_MIN_AGE_DAYS: 1,
  NEWSLETTER_KEEP_LABELS: ['behalten'],   // Diese Labels schützen vor Löschung

  // Schutz: Mails von diesen Domains oder mit diesen Begriffen NIEMALS löschen
  // Ausnahme: SPECIAL_AGE_RULES können für geschützte Absender Teilregeln definieren
  PROTECTED_KEYWORDS: ['ranger', 'rangers', 'royal rangers'],
  PROTECTED_DOMAINS: ['rrcenter.de'],

  // Sonderregeln: Mails von geschützten Domains löschen, WENN Betreff/Body passt UND alt genug
  // (überschreibt den Domain-Schutz gezielt für diese Mail-Typen)
  SPECIAL_AGE_RULES: [
    { domains: ['rrcenter.de'], keywords: ['geburtstag', 'birthday', 'hat geburtstag'], minAgeDays: 4 },
  ],

  // Mingle: Alle Mails mit diesem Begriff löschen, die NICHT von heute sind
  MINGLE_KEYWORD: 'mingle',

  // Entwürfe: Alle löschen, die älter als heute sind
  DELETE_OLD_DRAFTS: true,

  // Spam-Analyse: Mails von diesen Domains als "SpamVerdacht" markieren statt löschen
  TRUSTED_DOMAINS: [
    'google.com', 'gmail.com', 'googlemail.com',
    'facebook.com', 'instagram.com', 'whatsapp.com',
    'amazon.de', 'amazon.com', 'paypal.com', 'paypal.de',
    'apple.com', 'icloud.com', 'microsoft.com',
    'linkedin.com', 'xing.com', 'dropbox.com',
    // Weitere vertrauenswürdige Domains hier ergänzen
  ],

  SPAM_VERDACHT_LABEL: 'SpamVerdacht',
  SEND_SUMMARY_EMAIL: true,
  SUMMARY_TO: 'olli.klein.1971@gmail.com',
  MAX_THREADS_PER_QUERY: 100,
};

// ============================================================
// HAUPTFUNKTION (Trigger-Einstiegspunkt)
// ============================================================
function dailyCleanup() {
  ensureLabel(CONFIG.SPAM_VERDACHT_LABEL);

  const stats = {
    newsletters: deleteNewsletters(),
    mingle:      deleteMingleMails(),
    drafts:      CONFIG.DELETE_OLD_DRAFTS ? deleteOldDrafts() : 0,
    spamReview:  reviewSpamFolder(),
  };

  if (CONFIG.SEND_SUMMARY_EMAIL) sendSummary(stats);
  Logger.log(JSON.stringify(stats));
}

// ============================================================
// NEWSLETTER
// ============================================================
function deleteNewsletters() {
  let count = 0;
  const cutoff = new Date();
  cutoff.setDate(cutoff.getDate() - CONFIG.NEWSLETTER_MIN_AGE_DAYS);
  const dateStr = formatDate(cutoff);

  for (const kw of CONFIG.NEWSLETTER_QUERIES) {
    const threads = GmailApp.search(
      `"${kw}" before:${dateStr} -in:sent -in:drafts`,
      0, CONFIG.MAX_THREADS_PER_QUERY
    );
    for (const t of threads) {
      if (shouldProtect(t)) continue;
      const labels = t.getLabels().map(l => l.getName().toLowerCase());
      const keep = CONFIG.NEWSLETTER_KEEP_LABELS.some(kl => labels.includes(kl.toLowerCase()));
      if (!keep && !matchesSpecialRule(t)) { t.moveToTrash(); count++; }
    }
    Utilities.sleep(100);
  }
  return count;
}

// ============================================================
// MINGLE
// ============================================================
function deleteMingleMails() {
  let count = 0;
  const today = formatDate(new Date());
  const threads = GmailApp.search(
    `${CONFIG.MINGLE_KEYWORD} before:${today}`,
    0, CONFIG.MAX_THREADS_PER_QUERY
  );
  for (const t of threads) { t.moveToTrash(); count++; }
  return count;
}

// ============================================================
// ALTE ENTWÜRFE
// ============================================================
function deleteOldDrafts() {
  let count = 0;
  const todayStart = new Date(); todayStart.setHours(0, 0, 0, 0);
  for (const d of GmailApp.getDrafts()) {
    if (d.getMessage().getDate() < todayStart) { d.deleteDraft(); count++; }
  }
  return count;
}

// ============================================================
// SPAM-ORDNER PRÜFEN
// ============================================================
function reviewSpamFolder() {
  let marked = 0;
  const label = GmailApp.getUserLabelByName(CONFIG.SPAM_VERDACHT_LABEL);
  const threads = GmailApp.search('in:spam', 0, 50);

  for (const t of threads) {
    const from = t.getMessages()[0].getFrom().toLowerCase();
    const domainMatch = from.match(/@([\w.-]+)/);
    if (!domainMatch) continue;
    const domain = domainMatch[1];
    const trusted = CONFIG.TRUSTED_DOMAINS.some(td => domain === td || domain.endsWith('.' + td));
    if (trusted && label) { t.addLabel(label); marked++; }
  }
  return marked;
}

// ============================================================
// ZUSAMMENFASSUNG
// ============================================================
function sendSummary(stats) {
  const date = Utilities.formatDate(new Date(), Session.getScriptTimeZone(), 'dd.MM.yyyy HH:mm');
  GmailApp.sendEmail(
    CONFIG.SUMMARY_TO,
    `Gmail Cleanup – ${date}`,
    `Newsletter gelöscht:    ${stats.newsletters}
Mingle-Mails gelöscht:  ${stats.mingle}
Entwürfe gelöscht:      ${stats.drafts}
SpamVerdacht markiert:  ${stats.spamReview}

SpamVerdacht prüfen:
https://mail.google.com/mail/u/0/#search/label%3ASpamVerdacht`
  );
}

// ============================================================
// HILFSFUNKTIONEN
// ============================================================
function formatDate(date) {
  return Utilities.formatDate(date, Session.getScriptTimeZone(), 'yyyy/MM/dd');
}

function ensureLabel(name) {
  if (!GmailApp.getUserLabelByName(name)) GmailApp.createLabel(name);
}

// Gibt true zurück, wenn die Mail geschützt ist und NICHT durch eine Sonderregel freigegeben wird
function shouldProtect(thread) {
  const msg = thread.getMessages()[0];
  const from = msg.getFrom().toLowerCase();
  const text = (msg.getSubject() + ' ' + from + ' ' + msg.getPlainBody()).toLowerCase();

  const domainMatch = from.match(/@([\w.-]+)/);
  const domain = domainMatch ? domainMatch[1] : '';

  // Keyword-Schutz
  const protectedByKeyword = CONFIG.PROTECTED_KEYWORDS.some(kw => text.includes(kw.toLowerCase()));
  // Domain-Schutz
  const protectedByDomain = CONFIG.PROTECTED_DOMAINS.some(pd => domain === pd || domain.endsWith('.' + pd));

  if (!protectedByKeyword && !protectedByDomain) return false;

  // Geschützt — aber greift eine Sonderregel, die gezielt erlaubt zu löschen?
  return !matchesSpecialDeleteRule(thread, domain);
}

// Gibt true zurück, wenn eine Sonderregel AKTIV löschen erlaubt (Kriterien erfüllt + alt genug)
function matchesSpecialDeleteRule(thread, domain) {
  const msg = thread.getMessages()[0];
  const text = (msg.getSubject() + ' ' + msg.getPlainBody()).toLowerCase();
  const ageDays = (new Date() - msg.getDate()) / 86400000;

  for (const rule of CONFIG.SPECIAL_AGE_RULES) {
    const domainMatches = !rule.domains || rule.domains.some(rd => domain === rd || domain.endsWith('.' + rd));
    const keywordMatches = rule.keywords.some(kw => text.includes(kw.toLowerCase()));
    if (domainMatches && keywordMatches && ageDays >= rule.minAgeDays) return true;
  }
  return false;
}

// Gibt true zurück, wenn eine Sonderregel greift aber die Mail noch nicht alt genug ist (→ behalten)
function matchesSpecialRule(thread) {
  const msg = thread.getMessages()[0];
  const text = (msg.getSubject() + ' ' + msg.getPlainBody()).toLowerCase();
  const from = msg.getFrom().toLowerCase();
  const domainMatch = from.match(/@([\w.-]+)/);
  const domain = domainMatch ? domainMatch[1] : '';
  const ageDays = (new Date() - msg.getDate()) / 86400000;

  for (const rule of CONFIG.SPECIAL_AGE_RULES) {
    const domainMatches = !rule.domains || rule.domains.some(rd => domain === rd || domain.endsWith('.' + rd));
    const keywordMatches = rule.keywords.some(kw => text.includes(kw.toLowerCase()));
    if (domainMatches && keywordMatches && ageDays < rule.minAgeDays) return true;
  }
  return false;
}

// ============================================================
// TRIGGER EINRICHTEN (einmalig manuell ausführen)
// ============================================================
function createDailyTrigger() {
  // Bestehende Trigger für dailyCleanup entfernen
  ScriptApp.getProjectTriggers()
    .filter(t => t.getHandlerFunction() === 'dailyCleanup')
    .forEach(t => ScriptApp.deleteTrigger(t));

  // Täglich 07:00 Uhr (Zeitzone des Google-Accounts)
  ScriptApp.newTrigger('dailyCleanup')
    .timeBased()
    .everyDays(1)
    .atHour(7)
    .create();

  Logger.log('Trigger erstellt: dailyCleanup täglich um 07:00');
}
