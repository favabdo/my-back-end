#!/usr/bin/env node
/*
 * يطبع هاش كلمة مرور متوافق مع PasswordHasher<AdminAccount> بتاع ASP.NET Identity (v3).
 *
 * الاستخدام:
 *   node scripts/generate-admin-password-hash.mjs "MyPassword"
 *
 * بعدها حط الناتج في @PasswordHash داخل scripts/create-first-admin.sql.
 *
 * التنسيق: 0x01 | PRF(4) | iterations(4) | saltLen(4) | salt | subkey  (big-endian u32) ثم Base64
 * PRF = 2 (HMACSHA512)، iterations = 100000، salt = 16 بايت، subkey = 32 بايت.
 */
import crypto from "node:crypto";

const PRF_HMACSHA512 = 2;
const ITERATIONS = 100000;
const SALT_BYTES = 16;
const SUBKEY_BYTES = 32;

const u32 = (n) => {
  const b = Buffer.alloc(4);
  b.writeUInt32BE(n >>> 0, 0);
  return b;
};

function hashPassword(password) {
  const salt = crypto.randomBytes(SALT_BYTES);
  const subkey = crypto.pbkdf2Sync(Buffer.from(password, "utf8"), salt, ITERATIONS, SUBKEY_BYTES, "sha512");
  return Buffer.concat([
    Buffer.from([0x01]),
    u32(PRF_HMACSHA512),
    u32(ITERATIONS),
    u32(salt.length),
    salt,
    subkey,
  ]).toString("base64");
}

function verifyPassword(password, encoded) {
  const buf = Buffer.from(encoded, "base64");
  if (buf[0] !== 0x01) return false;
  const prf = buf.readUInt32BE(1);
  const iter = buf.readUInt32BE(5);
  const saltLen = buf.readUInt32BE(9);
  const salt = buf.subarray(13, 13 + saltLen);
  const expected = buf.subarray(13 + saltLen);
  if (prf !== PRF_HMACSHA512) return false;
  const actual = crypto.pbkdf2Sync(Buffer.from(password, "utf8"), salt, iter, expected.length, "sha512");
  return actual.length === expected.length && crypto.timingSafeEqual(actual, expected);
}

const password = process.argv[2];
if (!password) {
  console.error('الاستخدام: node scripts/generate-admin-password-hash.mjs "MyPassword"');
  process.exit(1);
}

const hash = hashPassword(password);
if (!verifyPassword(password, hash)) {
  console.error("فشل التحقق الذاتي من الهاش.");
  process.exit(1);
}
console.log(hash);
