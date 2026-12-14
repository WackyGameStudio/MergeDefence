// Google Apps Script Web App bridge for Dice Pop Defense Leaderboard
// Deploy in Google Sheets -> Extensions -> Apps Script -> Deploy -> New deployment -> Web app
// Execute as: Me | Who has access: Anyone

const APP_KEY = "DICEPOP_V1";
const MAX_LIMIT = 50;

function doGet(e) {
  try {
    var params = (e && e.parameter) ? e.parameter : {};
    var limit = parseInt(params.limit || "20", 10);
    if (isNaN(limit) || limit < 1) limit = 20;
    if (limit > MAX_LIMIT) limit = MAX_LIMIT;

    var entries = readSortedEntries();
    var sliced = entries.slice(0, limit);
    return jsonResponse({
      ok: true,
      entries: sliced
    });
  } catch (err) {
    return jsonResponse({
      ok: false,
      error: String(err)
    });
  }
}

function doPost(e) {
  var lock = LockService.getScriptLock();
  lock.waitLock(8000);
  try {
    var raw = (e && e.postData && e.postData.contents) ? e.postData.contents : "{}";
    var body = JSON.parse(raw);

    if (!body || body.appKey !== APP_KEY) {
      return jsonResponse({ ok: false, error: "Invalid appKey" });
    }

    var nickname = sanitizeNickname(body.nickname);
    var clearedWave = clampInt(body.clearedWave, 0, 999);
    var remainingLives = clampInt(body.remainingLives, 0, 20);
    var maxPip = clampInt(body.maxPip, 1, 7);
    var totalSpEarned = Math.max(0, Math.floor(Number(body.totalSpEarned) || 0));
    var playTimeSec = Math.max(0, Math.round((Number(body.playTimeSec) || 0) * 10) / 10);
    var modeBadge = sanitizeBadge(body.modeBadge, clearedWave);

    var score = clearedWave * 100000 + remainingLives * 1000 + Math.min(999, Math.floor(totalSpEarned / 500));
    var entryId = (body.id && String(body.id).trim().length > 0)
      ? String(body.id).trim().slice(0, 48)
      : Utilities.getUuid();
    var createdAtUtc = new Date().toISOString();

    var sheet = SpreadsheetApp.getActiveSpreadsheet().getSheets()[0];
    ensureHeader(sheet);
    sheet.appendRow([
      entryId,
      nickname,
      score,
      clearedWave,
      modeBadge,
      remainingLives,
      maxPip,
      totalSpEarned,
      playTimeSec,
      createdAtUtc
    ]);

    var entries = readSortedEntries();
    var rank = -1;
    for (var i = 0; i < entries.length; i++) {
      if (entries[i].id === entryId) {
        rank = i + 1;
        break;
      }
    }

    return jsonResponse({
      ok: true,
      rank: rank,
      entryId: entryId,
      entries: entries.slice(0, MAX_LIMIT)
    });
  } catch (err) {
    return jsonResponse({
      ok: false,
      error: String(err)
    });
  } finally {
    lock.releaseLock();
  }
}

function readSortedEntries() {
  var sheet = SpreadsheetApp.getActiveSpreadsheet().getSheets()[0];
  var values = sheet.getDataRange().getValues();
  if (!values || values.length <= 1) {
    return [];
  }

  var list = [];
  for (var r = 1; r < values.length; r++) {
    var row = values[r];
    var id = String(row[0] || "").trim();
    var nick = String(row[1] || "").trim();
    if (!id && !nick) continue;

    list.push({
      id: id || ("row-" + r),
      nickname: sanitizeNickname(nick),
      score: Number(row[2]) || 0,
      clearedWave: Number(row[3]) || 0,
      modeBadge: String(row[4] || "DEFENSE"),
      remainingLives: Number(row[5]) || 0,
      maxPip: Number(row[6]) || 1,
      totalSpEarned: Number(row[7]) || 0,
      playTimeSec: Number(row[8]) || 0,
      createdAtUtc: String(row[9] || "")
    });
  }

  list.sort(function(a, b) {
    if (b.score !== a.score) return b.score - a.score;
    if (b.clearedWave !== a.clearedWave) return b.clearedWave - a.clearedWave;
    return a.playTimeSec - b.playTimeSec;
  });

  return list;
}

function ensureHeader(sheet) {
  if (sheet.getLastRow() > 0) return;
  sheet.appendRow([
    "id", "nickname", "score", "clearedWave", "modeBadge",
    "remainingLives", "maxPip", "totalSpEarned", "playTimeSec", "createdAtUtc"
  ]);
}

function sanitizeNickname(raw) {
  var s = String(raw || "").replace(/[\r\n\t,<>"]/g, "").trim();
  if (s.length < 2) return "PLAYER";
  if (s.length > 12) s = s.slice(0, 12);
  return s;
}

function sanitizeBadge(raw, clearedWave) {
  var s = String(raw || "").trim().toUpperCase();
  if (s === "DEFENSE" || s === "CLEAR" || s === "APEX" || s === "APEX MASTER" || s === "ENDLESS") {
    return s;
  }
  if (clearedWave >= 61) return "ENDLESS";
  if (clearedWave >= 60) return "APEX MASTER";
  if (clearedWave >= 51) return "APEX";
  if (clearedWave >= 50) return "CLEAR";
  return "DEFENSE";
}

function clampInt(val, minV, maxV) {
  var n = Math.floor(Number(val));
  if (isNaN(n)) return minV;
  if (n < minV) return minV;
  if (n > maxV) return maxV;
  return n;
}

function jsonResponse(obj) {
  return ContentService
    .createTextOutput(JSON.stringify(obj))
    .setMimeType(ContentService.MimeType.JSON);
}
