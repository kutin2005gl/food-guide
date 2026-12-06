import { DatabaseSync } from 'node:sqlite';

export type SeedListen = {
  /** Name of an already seeded POI (area or shop); the newest row with this name is used. */
  poi: string;
  session: string;
  seconds?: number;
  /** How many days ago the listen happened. Default 0 = now. */
  daysAgo?: number;
  count?: number;
};

// The API only stores events sent by the app, so listens are inserted into the throwaway
// SQLite database the runner created (E2E_DB), like review-seed.ts does for POIs.
export function seedListens(listens: SeedListen[]) {
  const db = new DatabaseSync(process.env.E2E_DB!);
  try {
    db.exec('PRAGMA busy_timeout = 5000');
    const insert = db.prepare(`
      INSERT INTO AnalyticsEvents (SessionId, EventType, PoiId, DurationSeconds, CreatedAt)
      VALUES (?, 'poi_listen', (SELECT Id FROM Pois WHERE Name = ? ORDER BY Id DESC LIMIT 1), ?,
        datetime('now', ?))`);
    for (const listen of listens) {
      for (let i = 0; i < (listen.count ?? 1); i++) {
        insert.run(listen.session, listen.poi, listen.seconds ?? 90, `-${listen.daysAgo ?? 0} days`);
      }
    }
  } finally {
    db.close();
  }
}
