ALTER TABLE kage_users DROP COLUMN IF EXISTS email_verified_at;
DROP TABLE IF EXISTS kage_email_verifications;
