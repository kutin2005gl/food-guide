import { randomUUID } from 'node:crypto';
import { DatabaseSync } from 'node:sqlite';

export type SeedPoi = {
  name: string;
  province: string;
  category?: string;
  latitude: number;
  longitude: number;
  address?: string;
  openingHours?: string;
  description?: string;
  sourceUrls?: string[];
  warnings?: string[];
};

// The API can only create verified POIs, so rows waiting for review are inserted
// into the throwaway SQLite database the runner created (E2E_DB).
export function seedUnverifiedPois(pois: SeedPoi[]) {
  const db = new DatabaseSync(process.env.E2E_DB!);
  try {
    db.exec('PRAGMA busy_timeout = 5000');
    const insert = db.prepare(`
      INSERT INTO Pois (Name, Description, Latitude, Longitude, RadiusMeters, IsActive, IsVerified, Province, Category,
        Address, OpeningHours, SourceUrls, Warnings, DataSource, ExternalKey, CreatedAt)
      VALUES (?, ?, ?, ?, 80, 1, 0, ?, ?, ?, ?, ?, ?, 'e2e-import', ?, datetime('now'))`);
    for (const poi of pois) {
      insert.run(
        poi.name, poi.description ?? 'Mô tả thu thập tự động', poi.latitude, poi.longitude, poi.province,
        poi.category ?? 'pho_am_thuc', poi.address ?? null, poi.openingHours ?? null,
        poi.sourceUrls ? JSON.stringify(poi.sourceUrls) : null,
        poi.warnings ? JSON.stringify(poi.warnings) : null,
        `e2e-${randomUUID()}`,
      );
    }
  } finally {
    db.close();
  }
}
